"""Paints the FRAME mech skins: colour-blocked armour plates plus graffiti, stencils or ad decals.

Reads the pack's plate bake (Plates_M_Khaki_Color.png) and plate-islands.png, a map of which mesh piece owns each pixel of that
texture (exported from the pack's meshes in Unity; the pieces are the UV islands). Writes Plate_<name>.jpg into the FrameMech skins
folder. The pack's own files are only read.

    python tools/frame-skins/make_skins.py [--only Breaker] [--preview dir]

Python 3.6, numpy and Pillow only.
"""
import argparse
import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
SRC = os.path.join(ROOT, 'unity', 'Assets', 'Frame_M_BW', 'Textures', 'Plates_M_Khaki_Color.png')
OUT = os.path.join(ROOT, 'unity', 'Assets', 'FrameMech', 'Skins')
N = 2048


def hexc(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def hash01(i, seed):
    return ((i * 2654435761 + seed * 40503 + 12345) % 4294967296) / 4294967296.0


# Each skin: three plate ramps (dark, light), the share of pieces that take the second and third, the colour of the pack's orange
# markings, and the decals: a style, how many large pieces get one, and the colours to use on each kind of ground.
SKINS = {
    'Breaker': dict(
        main=('9c4c6c', 'f27aa8'), alt=('4a5468', '8a93a3'), alt_frac=0.42, patch=('5f8c8a', 'bfeee6'), patch_frac=0.10,
        mark='7fe3dc', style='graffiti', density=0.7,
        colors={0: ['7fe3dc', '3a2a52', 'f4f0f0'], 1: ['ff5fa8', '7fe3dc'], 2: ['ff4f9a', 'b01c78']}),
    'KrewPink': dict(
        main=('8f2f58', 'ff6aa8'), alt=('272c3a', '566078'), alt_frac=0.30, patch=('168c9a', '5eeaf2'), patch_frac=0.12,
        mark='20d8e0', style='graffiti', density=0.6,
        colors={0: ['20d8e0', 'f5f5f5'], 1: ['ff6aa8', '20d8e0'], 2: ['ffffff', '1a1030']}),
    'KrewStolen': dict(
        main=('14171e', '3d4558'), alt=('4a4038', '8a7c6c'), alt_frac=0.30, patch=('a02a60', 'ff4f9a'), patch_frac=0.12,
        mark='ff4f9a', style='graffiti', density=0.75,
        colors={0: ['ff4f9a', '7fe3dc'], 1: ['ff4f9a', '20d8e0'], 2: ['1a1030', '20d8e0']}),
    'StateSecurity': dict(
        main=('6d0f16', 'd63a3f'), alt=('17181c', '4a4e58'), alt_frac=0.35, patch=None, patch_frac=0.0,
        mark='16161a', style='stencil', density=0.65,
        colors={0: ['f0eee8', '16161a'], 1: ['d63a3f', 'e8e8e8']}),
    'StateClinical': dict(
        main=('aab4c0', 'f6f9fc'), alt=('1c4a96', '5a8fe0'), alt_frac=0.25, patch=('b0600e', 'ffb04a'), patch_frac=0.08,
        mark='2f6fd6', style='clinical', density=0.55,
        colors={0: ['2f6fd6', 'f09a2a'], 1: ['f6f9fc', 'f09a2a'], 2: ['ffffff']}),
    'MegacorpGloss': dict(
        main=('0c7f8e', '52e8f4'), alt=('8e1670', 'ff5fd2'), alt_frac=0.30, patch=('b8c8d0', 'ffffff'), patch_frac=0.12,
        mark='ff2fb0', style='ad', density=0.6,
        colors={0: ['ff2fb0', 'ffffff'], 1: ['52e8f4', 'ffffff'], 2: ['ff2fb0', '0c7f8e']}),
}


# ---------------------------------------------------------------------------------------------- the atlas

def load_islands():
    a = np.asarray(Image.open(os.path.join(HERE, 'plate-islands.png')).convert('RGB')).astype(np.int32)
    ids = (a[..., 0] + a[..., 1] * 256 + a[..., 2] * 65536).astype(np.int32)
    info = {}
    for line in open(os.path.join(HERE, 'plate-islands.csv')):
        p = line.strip().split(',')
        if len(p) >= 6:
            info[int(p[0])] = dict(mesh=p[1], pos=tuple(float(v) for v in p[2:5]))
    return ids, info


def fill_gaps(ids):
    """Grow every piece into the empty pixels around it, so mip and edge bleed take the piece's colour."""
    ids = ids.copy()
    for _ in range(20):
        zero = ids == 0
        if not zero.any():
            break
        best = np.zeros_like(ids)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nb = np.roll(np.roll(ids, dy, 0), dx, 1)
            best = np.where((best == 0) & (nb != 0), nb, best)
        ids = np.where(zero & (best != 0), best, ids)
    return ids


def load_source():
    im = Image.open(SRC).convert('RGB').resize((N, N), Image.BOX)
    rgb = np.asarray(im).astype(np.float32) / 255.0
    luma = rgb @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
    mark = (rgb[..., 0] > 0.4) & (rgb[..., 0] > 1.35 * rgb[..., 1]) & (rgb[..., 0] > 1.6 * rgb[..., 2])
    mean = float(luma[~mark].mean())
    k = np.clip(luma / mean, 0.2, 1.7)
    return k, mark


def ramp(k, dark, light):
    t = np.clip((k - 0.2) / (1.5 - 0.2), 0, 1)[..., None]
    d = np.array(hexc(dark), np.float32); l = np.array(hexc(light), np.float32)
    return d + (l - d) * t


# ---------------------------------------------------------------------------------------------- decals

def seven_segment(draw, x, y, w, h, digit, col, th):
    segs = {'0': 'abcdef', '1': 'bc', '2': 'abged', '3': 'abgcd', '4': 'fgbc', '5': 'afgcd', '6': 'afgedc', '7': 'abc', '8': 'abcdefg', '9': 'abcdfg'}[digit]
    hw, hh = w, h
    pts = {'a': (x, y, x + hw, y), 'b': (x + hw, y, x + hw, y + hh / 2), 'c': (x + hw, y + hh / 2, x + hw, y + hh),
           'd': (x, y + hh, x + hw, y + hh), 'e': (x, y + hh / 2, x, y + hh), 'f': (x, y, x, y + hh / 2), 'g': (x, y + hh / 2, x + hw, y + hh / 2)}
    for s in segs:
        draw.line(pts[s], fill=col, width=th)


def stroke(draw, pts, col, w):
    draw.line(pts, fill=col, width=w)
    r = w / 2.0
    for px, py in pts:
        draw.ellipse((px - r, py - r, px + r, py + r), fill=col)


def draw_mark(kind, d, c, s, col, rng):
    """One mark in a crop of side 3s, centre (c, c), size s, colour col (an RGB tuple)."""
    if kind == 'x':
        w = max(4, int(s * 0.17)); r = s * 0.5
        stroke(d, [(c - r, c - r), (c + r, c + r)], col, w); stroke(d, [(c - r, c + r), (c + r, c - r)], col, w)
    elif kind == 'ring':
        w = max(4, int(s * 0.14)); r = s * 0.5
        d.ellipse((c - r, c - r, c + r, c + r), outline=col, width=w)
    elif kind == 'scribble':
        w = max(4, int(s * 0.11)); pts = []
        x, y = c - s * 0.7, c + rng.uniform(-0.3, 0.3) * s
        for i in range(rng.randint(8, 13)):
            x += s * rng.uniform(0.07, 0.22); y = c + rng.uniform(-0.55, 0.55) * s
            pts.append((x, y))
        stroke(d, pts, col, w)
        stroke(d, [(c - s * 0.7, c + s * 0.62), (pts[-1][0], c + s * 0.62 + rng.uniform(-6, 6))], col, max(3, w // 2))
    elif kind == 'blob':
        r = s * 0.5
        d.ellipse((c - r, c - r * 0.7, c + r, c + r * 0.7), fill=col)
        for i in range(rng.randint(2, 4)):
            x = c + rng.uniform(-0.8, 0.8) * r; ln = rng.uniform(0.3, 1.0) * s
            w = max(3, int(s * 0.06))
            stroke(d, [(x, c + r * 0.4), (x, c + r * 0.4 + ln)], col, w)
    elif kind == 'digits':
        n = rng.randint(3, 5); th = max(3, int(s * 0.07)); dw, dh = s * 0.30, s * 0.62
        x0 = c - n * dw * 0.65
        for i in range(n):
            seven_segment(d, x0 + i * dw * 1.3, c - dh / 2, dw, dh, str(rng.randint(0, 9)), col, th)
    elif kind == 'bars':
        w = max(5, int(s * 0.16))
        for i in range(3):
            y = c - s * 0.4 + i * s * 0.4
            d.rectangle((c - s * 0.6, y - w / 2, c + s * 0.6, y + w / 2), fill=col)
    elif kind == 'chevrons':
        w = max(5, int(s * 0.13))
        for i in range(3):
            x = c - s * 0.5 + i * s * 0.42
            stroke(d, [(x, c - s * 0.45), (x + s * 0.3, c), (x, c + s * 0.45)], col, w)
    elif kind == 'stripes':
        w = max(5, int(s * 0.14))
        for i in range(-3, 4):
            stroke(d, [(c + i * s * 0.3 - s * 0.5, c + s * 0.6), (c + i * s * 0.3 + s * 0.5, c - s * 0.6)], col, w)
    elif kind == 'plus':
        w = max(6, int(s * 0.22)); r = s * 0.5
        d.rectangle((c - r, c - w / 2, c + r, c + w / 2), fill=col); d.rectangle((c - w / 2, c - r, c + w / 2, c + r), fill=col)
    elif kind == 'concentric':
        for i, f in enumerate((1.0, 0.68, 0.36)):
            r = s * 0.5 * f
            d.ellipse((c - r, c - r, c + r, c + r), fill=col if i % 2 == 0 else None, outline=col, width=max(3, int(s * 0.06)))
    elif kind == 'dots':
        r = s * 0.1
        for i in range(3):
            for j in range(3):
                x, y = c + (i - 1) * s * 0.34, c + (j - 1) * s * 0.34
                d.ellipse((x - r, y - r, x + r, y + r), fill=col)
    elif kind == 'swoosh':
        w = max(6, int(s * 0.2)); pts = []
        for i in range(12):
            t = i / 11.0
            pts.append((c - s * 0.6 + t * s * 1.2, c + math.sin(t * math.pi) * -s * 0.45 + s * 0.2))
        stroke(d, pts, col, w)


KINDS = {
    'graffiti': ['x', 'ring', 'scribble', 'scribble', 'blob', 'digits'],
    'stencil': ['digits', 'digits', 'bars', 'chevrons', 'stripes'],
    'clinical': ['plus', 'bars', 'digits', 'stripes'],
    'ad': ['concentric', 'swoosh', 'dots', 'stripes', 'ring'],
}


def island_pixels(ids):
    flat = ids.ravel()
    order = np.argsort(flat, kind='mergesort')
    counts = np.bincount(flat)
    starts = np.concatenate(([0], np.cumsum(counts)))
    return order, starts, counts


def decals(canvas, ids, kind_of, k, cfg, rng, seed):
    order, starts, counts = island_pixels(ids)
    big = [i for i in range(1, len(counts)) if counts[i] >= 9000]
    for i in big:
        if hash01(i, seed + 7) > cfg['density']:
            continue
        pix = order[starts[i]:starts[i + 1]]
        area = counts[i]
        s = float(np.clip(math.sqrt(area) * 0.36, 36, 160))
        for _ in range(rng.randint(2, 4) if area > 40000 else rng.randint(1, 2)):
            for attempt in range(12):
                p = int(pix[rng.randint(0, len(pix) - 1)]); cy, cx = divmod(p, N)
                ok = True
                for a in range(10):
                    px = int(cx + math.cos(a * 0.628) * s * 0.78); py = int(cy + math.sin(a * 0.628) * s * 0.78)
                    if not (0 <= px < N and 0 <= py < N) or ids[py, px] != i:
                        ok = False
                        break
                if ok:
                    break
            else:
                continue
            kind = rng.choice(KINDS[cfg['style']])
            cols = cfg['colors'].get(int(kind_of[i]), cfg['colors'][0])
            col = hexc(rng.choice(cols))
            half = int(s * 1.5)
            x0, y0 = max(0, cx - half), max(0, cy - half); x1, y1 = min(N, cx + half), min(N, cy + half)
            tmp = Image.new('L', (2 * half, 2 * half), 0)
            draw_mark(kind, ImageDraw.Draw(tmp), half, s, 255, rng)
            tmp = tmp.rotate(rng.uniform(-18, 18), resample=Image.BICUBIC) if cfg['style'] in ('graffiti', 'stencil') else tmp
            a = np.asarray(tmp.filter(ImageFilter.GaussianBlur(1.1 if cfg['style'] == 'graffiti' else 0.7))).astype(np.float32) / 255.0
            a = a[y0 - (cy - half):y1 - (cy - half), x0 - (cx - half):x1 - (cx - half)]
            a = a * (ids[y0:y1, x0:x1] == i)
            wear = np.clip(0.72 + 0.34 * k[y0:y1, x0:x1], 0.5, 1.15)[..., None]
            tint = np.array(col, np.float32)[None, None, :] * wear
            alpha = (a * 0.93)[..., None]
            canvas[y0:y1, x0:x1] = canvas[y0:y1, x0:x1] * (1 - alpha) + tint * alpha


# ---------------------------------------------------------------------------------------------- one skin

def edge_band(ids, width):
    b = np.zeros(ids.shape, bool)
    b[1:] |= ids[1:] != ids[:-1]; b[:-1] |= ids[1:] != ids[:-1]
    b[:, 1:] |= ids[:, 1:] != ids[:, :-1]; b[:, :-1] |= ids[:, 1:] != ids[:, :-1]
    for _ in range(width):
        n = b.copy()
        n[1:] |= b[:-1]; n[:-1] |= b[1:]; n[:, 1:] |= b[:, :-1]; n[:, :-1] |= b[:, 1:]
        b = n
    return b


def make(name, cfg, ids, raw_ids, info, k, mark, preview):
    seed = sum(ord(ch) for ch in name) * 131
    rng = random.Random(seed)
    top = int(ids.max()) + 1
    kind_of = np.zeros(top, np.int32)
    counts = np.bincount(raw_ids.ravel(), minlength=top)
    for i in range(1, top):
        h = hash01(i, seed)
        weapon = info.get(i, {}).get('mesh', '').startswith('BW_')
        frac_alt = cfg['alt_frac'] * (0.7 if counts[i] < 2500 else 1.0)
        if cfg['patch'] and counts[i] >= 2500 and h < cfg['patch_frac']:
            kind_of[i] = 2
        elif h > 1 - frac_alt * (0.6 if weapon else 1.0) + 0.0 and counts[i] >= 0:
            kind_of[i] = 1
    kmap = kind_of[ids]
    img = ramp(k, *cfg['main'])
    img = np.where((kmap == 1)[..., None], ramp(k, *cfg['alt']), img)
    if cfg['patch']:
        img = np.where((kmap == 2)[..., None], ramp(k, *cfg['patch']), img)
    mcol = np.array(hexc(cfg['mark']), np.float32)
    img = np.where(mark[..., None], mcol * (0.55 + 0.45 * np.minimum(k, 1.2))[..., None], img)

    # paint chips along the piece edges, in the alt ramp's dark end, and a little overall mottling
    nrng = np.random.RandomState(seed % 100000)
    band = edge_band(ids, 10)
    chips = (nrng.rand(N, N) < 0.012) & band
    chips = np.asarray(Image.fromarray((chips * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.2))) > 30
    img = np.where(chips[..., None], np.array(hexc(cfg['alt'][0]), np.float32) * 0.9, img)
    mott = np.asarray(Image.fromarray((nrng.rand(64, 64) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC)).astype(np.float32) / 255.0
    img = img * (0.95 + 0.1 * mott)[..., None]

    decals(img, ids, kind_of, k, cfg, rng, seed)
    out = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8))
    path = os.path.join(OUT, 'Plate_%s.jpg' % name)
    out.save(path, quality=92)
    print('wrote', path, 'alt', int((kind_of == 1).sum()), 'patch', int((kind_of == 2).sum()))
    if preview:
        os.makedirs(preview, exist_ok=True)
        out.resize((1024, 1024), Image.LANCZOS).save(os.path.join(preview, '%s.png' % name))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--only')
    ap.add_argument('--preview')
    args = ap.parse_args()
    raw_ids, info = load_islands()
    ids = fill_gaps(raw_ids)
    k, mark = load_source()
    for name, cfg in SKINS.items():
        if args.only and args.only != name:
            continue
        make(name, cfg, ids, raw_ids, info, k, mark, args.preview)


if __name__ == '__main__':
    main()
