# ASSET-050 m3: cut isolated 1K mesh refs from the kr0-starred r3 drafts (2026-11-18).
#   python3 crop.py  -> <name>-1k.png here (1024 square, paper background like the r2 crops)
# Boxes are the connected parts found on the paper (shadow included, like r2); paint() blanks bits to drop.
import os, numpy as np
from scipy import ndimage
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
R3 = os.path.normpath(os.path.join(HERE, '../../../../levels/megacity/canon'))  # the kept r3 refs are canon now (kr0 keep 2026-11-18)
BG = (250, 244, 232)
# name: (source, x0, x1, y0, y1)
CUTS = {
    'patrol':        ('street-kit-grime-vehicles-v1.jpg', 174, 1279, 53, 811),
    'ambulance':     ('street-kit-grime-ambulance-v1.jpg', 95, 1112, 119, 826),
    'metroliner-b':  ('street-kit-grime-metroliner-b-v1.jpg', 119, 1266, 127, 692),
    'metroliner-c':  ('street-kit-grime-metroliner-c-v1.jpg', 109, 1283, 119, 677),
    'mast':          ('street-kit-grime-furniture-v1.jpg', 82, 748, 69, 1481),
    'kiosk':         ('street-kit-grime-furniture-v1.jpg', 884, 1759, 137, 1004),
    'vending':       ('street-kit-grime-furniture-v1.jpg', 1944, 2556, 140, 997),
    'barricade':     ('street-kit-grime-furniture-v1.jpg', 1418, 2443, 968, 1491),
}
# megacorp magenta at least 40 degrees of hue from crew pink #ff4f9a (hue 334): hues 270-335 map onto 262-294
TINT = {'kiosk', 'vending', 'ambulance'}

def tint_magenta(o):
    f = o.astype(float) / 255; mx, mn = f.max(-1), f.min(-1); dl = mx - mn + 1e-8
    r, g, b = f[..., 0], f[..., 1], f[..., 2]
    h = np.where(mx == r, ((g - b) / dl) % 6, np.where(mx == g, (b - r) / dl + 2, (r - g) / dl + 4)) * 60
    s = dl / (mx + 1e-8)
    m = (h >= 270) & (h <= 335) & (s > 0.25) & (mx > 0.25)
    h2 = np.where(m, 262 + (h - 270) * (32 / 65), h)
    # back to rgb with the same value and saturation
    hh = (h2 / 60) % 6; i = np.floor(hh).astype(int); fr = hh - i
    p, q, t = mx * (1 - s), mx * (1 - s * fr), mx * (1 - s * (1 - fr))
    rgb = np.select([i[..., None] == k for k in range(6)],
                    [np.stack(v, -1) for v in [(mx, t, p), (q, mx, p), (p, mx, t), (p, q, mx), (t, p, mx), (mx, p, q)]])
    out = np.where(m[..., None], rgb, f)
    return (np.clip(out, 0, 1) * 255).astype(np.uint8), m, h

PAINT = {'patrol': [(834, 856, 196, 326)]}  # the thin whip aerial (critic: drop it, it melts in the mesh)

def cut(name, pad=24, size=1024):
    src, x0, x1, y0, y1 = CUTS[name]
    im = Image.open(os.path.join(R3, src)).convert('RGB')
    a = np.asarray(im).copy()
    bg = np.median(np.concatenate([a[:20].reshape(-1, 3), a[-20:].reshape(-1, 3)]), 0)
    d = np.abs(a.astype(int) - bg).sum(-1)
    if name == 'mast':  # drop the sodium glow wash on the paper (pale, low-saturation orange), keep the lamp
        f = a.astype(float) / 255; mx, mn = f.max(-1), f.min(-1); sat = (mx - mn) / (mx + 1e-6)
        glow = (f[..., 0] >= f[..., 1]) & (f[..., 1] >= f[..., 2]) & (sat < 0.42) & (mx > 0.86) & (d < 200)
        glow &= ~ndimage.binary_dilation(d > 330, iterations=3)
        d = np.where(glow, 0, d); a[glow] = BG
    m = ndimage.binary_dilation(d > 60, iterations=6)
    lab, _ = ndimage.label(m)
    ids, cnt = np.unique(lab[y0:y1, x0:x1][lab[y0:y1, x0:x1] > 0], return_counts=True)
    keep = lab == ids[np.argmax(cnt)]  # only this object: neighbours that reach into the box are blanked
    a = np.where(((d < 40) | ~keep)[..., None], np.array(BG, np.uint8), a)  # flatten paper grain
    c = a[max(0, y0 - pad):y1 + pad, max(0, x0 - pad):x1 + pad]
    h, w = c.shape[:2]; s = (size - 2 * 40) / max(h, w)
    ci = Image.fromarray(c).resize((max(1, round(w * s)), max(1, round(h * s))), Image.LANCZOS)
    out = Image.new('RGB', (size, size), BG); out.paste(ci, ((size - ci.width) // 2, (size - ci.height) // 2))
    o = np.asarray(out).copy()
    for bx0, bx1, by0, by1 in PAINT.get(name, []): o[by0:by1, bx0:bx1] = BG  # boxes in final 1024 pixels
    if name in TINT:
        o, m, h = tint_magenta(o)
        if m.any(): print(f'  {name}: tinted {int(m.sum())} px, hue median {np.median(h[m]):.0f}, max {h[m].max():.0f} -> max 294')
    return Image.fromarray(o)

if __name__ == '__main__':
    import sys
    for n in (sys.argv[1:] or CUTS):
        cut(n).save(os.path.join(HERE, f'{n}-1k.png')); print(n)
