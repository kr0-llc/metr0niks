#!/usr/bin/env python3
"""Board atlases v0 (BOARD.md, Propaganda, billboards and street props, item 1).

Packs the canon ASSET-042 cuts the boards draw into two family atlases, State and Commerce, never on one sheet together.
The cuts go in whole, words and all: the drawn lettering is cropped off in engine by each cut's picture rect (BoardRefs.Cuts),
so `look boardwords on` can still show the cut as kr0 kept it. Each cut is flattened on its family's ground (State cream paper,
Commerce screen ink), given a 4 px edge bleed for the mips, shelf-packed into 2048 x 1024 and written as JPEG (under 2 MB).

Excluded (narrative-consistency 2026-11-16): a-not-ours (no lore source, crew pink in the State family), the Metro-Fuel cuts and
Titan-Flex (names with no lore entry), a-re-education (text only), f-torn-fist (crew), and every shop, underbelly and tag cut.
b-nutrient is out for now: its copy lines sit inside the picture, not in a band.

Run from the repo root: python3 tools/boards/pack_v0.py
"""
import colorsys, json, os, sys
import numpy as np
from scipy import ndimage as ndi
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
CUTS = os.path.join(ROOT, "art/levels/megacity/canon/kit/cuts")
OUT = os.path.join(ROOT, "unity/Assets/Hardlight/Art/Boards")
W, H, PAD = 2048, 1024, 4

FAMILIES = {
    "state": {"ground": (232, 226, 212), "cuts": ["a-eye-crowd", "a-brick-hands", "a-many-hands", "a-gear-heart", "a-labor-tower",
                                                  "a-officer-drones", "a-feeds-all", "f-eye-truss"]},
    "commerce": {"ground": (20, 18, 31), "cuts": ["b-exec-smile", "b-grin", "b-helper-bot", "b-holo-doctor", "b-pill-pack", "b-umbrella-family"]},
}


def flat(name, ground):
    im = Image.open(os.path.join(CUTS, name + ".png")).convert("RGBA")
    bg = Image.new("RGBA", im.size, ground + (255,))
    bg.alpha_composite(im)
    return bg.convert("RGB")


def ink_lines(im, thr=0.22):
    """Lines of lettering in a flattened cut, found from its pixels: six or more small dark connected components (letters) of one height on
    one baseline across at least 35 percent of the width. Returns [(top, bottom, letters)] in fractions of the cut, top down. The pictures'
    outlines are large components and never match; Chinese lines (red, lighter than the threshold) are not found, they sit under the English."""
    g = np.asarray(im.convert("L"), dtype=float) / 255
    H, W = g.shape
    lab, _ = ndi.label(g < thr)
    comps = []
    for s in ndi.find_objects(lab):
        h = s[0].stop - s[0].start; w = s[1].stop - s[1].start
        if 0.02 * H <= h <= 0.11 * H and 0.012 * W <= w <= 0.12 * W:
            comps.append((s[0].start, s[0].stop, s[1].start))
    comps.sort(key=lambda c: (c[0] + c[1]) / 2)
    out, used = [], set()
    for i, c in enumerate(comps):
        if i in used:
            continue
        cy, hh = (c[0] + c[1]) / 2, c[1] - c[0]
        grp = [j for j, d in enumerate(comps) if abs((d[0] + d[1]) / 2 - cy) <= 0.35 * hh and abs((d[1] - d[0]) - hh) <= 0.5 * hh]
        xs = sorted(comps[j][2] for j in grp)
        if len(grp) >= 6 and xs[-1] - xs[0] >= 0.35 * W:
            used.update(grp)
            out.append((round(min(comps[j][0] for j in grp) / H, 3), round(max(comps[j][1] for j in grp) / H, 3), len(grp)))
    return out


def pack(images, scale):
    """Shelf pack, tallest first. Returns {name: (x, y, w, h)} in pixels (y down) or None when it does not fit."""
    order = sorted(images, key=lambda n: -images[n].size[1])
    x = y = shelf = 0
    out = {}
    for n in order:
        w, h = (max(1, int(images[n].size[0] * scale)), max(1, int(images[n].size[1] * scale)))
        if x + w + 2 * PAD > W:
            x, y, shelf = 0, y + shelf, 0
        if y + h + 2 * PAD > H or w + 2 * PAD > W:
            return None
        out[n] = (x + PAD, y + PAD, w, h)
        x += w + 2 * PAD
        shelf = max(shelf, h + 2 * PAD)
    return out


def magenta(sheet):
    """The commerce family's magenta as drawn: the median hue colour of its saturated pinks (hue 290 to 350 degrees)."""
    small = sheet.resize((sheet.size[0] // 4, sheet.size[1] // 4))
    hits = []
    for r, g, b in small.getdata():
        h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        if 290 <= h * 360 <= 350 and s > 0.5 and v > 0.6:
            hits.append((h, (r, g, b)))
    if not hits:
        return None
    hits.sort()
    r, g, b = hits[len(hits) // 2][1]
    return "#%02x%02x%02x" % (r, g, b)


def main():
    os.makedirs(OUT, exist_ok=True)
    rects, atlases = [], {}
    for fam, spec in FAMILIES.items():
        images = {n: flat(n, spec["ground"]) for n in spec["cuts"]}
        scale, placed = 1.0, None
        while scale > 0.2:
            placed = pack(images, scale)
            if placed:
                break
            scale -= 0.02
        if not placed:
            sys.exit("cannot pack " + fam)
        sheet = Image.new("RGB", (W, H), spec["ground"])
        for n, (x, y, w, h) in placed.items():
            im = images[n].resize((w, h), Image.LANCZOS)
            sheet.paste(im.resize((w + 2 * PAD, h + 2 * PAD), Image.LANCZOS), (x - PAD, y - PAD))   # bleed
            sheet.paste(im, (x, y))
            rects.append({"id": n, "family": fam, "ink": [{"a": a, "b": b} for a, b, _ in ink_lines(images[n])], "x": x, "y": y, "w": w, "h": h,
                          "u0": round(x / W, 6), "v0": round(1 - (y + h) / H, 6), "u1": round((x + w) / W, 6), "v1": round(1 - y / H, 6)})
        fn = "boards-%s.jpg" % fam
        sheet.save(os.path.join(OUT, fn), quality=88, optimize=True)
        atlases[fam] = {"file": fn, "width": W, "height": H, "scale": round(scale, 2)}
        if fam == "commerce":
            atlases[fam]["magenta"] = magenta(sheet)
    rects.sort(key=lambda r: r["id"])
    doc = {"asset": "boards-v0", "source": "ASSET-042 canon cuts (art/levels/megacity/canon/kit/cuts)", "status": "canon art, repacked",
           "note": "v is Unity UV (0 at the bottom). Whole cuts, words drawn: BoardRefs.Cuts crops the lettering in engine.",
           "atlases": atlases, "rects": rects}
    with open(os.path.join(OUT, "boards-v0.json"), "w") as f:
        json.dump(doc, f, indent=1)
    for fam, a in atlases.items():
        print(fam, a, os.path.getsize(os.path.join(OUT, a["file"])), "bytes")


if __name__ == "__main__":
    main()
