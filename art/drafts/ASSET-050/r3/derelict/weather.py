# ASSET-050 r3: derelict (rusted, ancient) variants of the r2 street-kit meshes, made locally at 0 CU.
#   python3 weather.py            -> writes street-<name>-derelict.glb into art/hardlight/meshes/street-kit/derelict/ (texture embedded)
# Geometry and UVs are untouched; only the baked ink texture is weathered. Every texel gets its 3D point and
# normal (rasterised from the UV atlas), so rust, streaks and sun-bleach follow the object, not the atlas.
# Effects: sun-bleached and faded paint, rust bloom (more low down and in patches), vertical grime streaks,
# dead lamps and dark broken glass by hue, grime at the base. Ink lines (dark texels) are kept.
# Needs: trimesh, numpy, scipy, Pillow.
import os, sys, numpy as np, trimesh
from scipy import ndimage
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.normpath(os.path.join(HERE, '../../../../hardlight/meshes/street-kit'))
OUT = os.path.normpath(os.path.join(HERE, '../../../../hardlight/meshes/street-kit/derelict'))  # kept variants live in the kit (kr0 keep 2026-11-18)

# per part: rust amount, hue windows (degrees) to kill as dead lamps / glass; optional fade (paint fade 0-1),
# ink (how much of the ink line is kept), broken (fBm threshold for dark broken panels, lower = more), age (overall brightness)
PARTS = {
    'patrol-car':     dict(rust=0.55, kill=[(340, 20, 'lamp'), (190, 250, 'glass')], seed=1),
    'ambulance':      dict(rust=0.75, kill=[(340, 20, 'lamp'), (200, 250, 'lamp')], seed=2),
    # the metroliner is the oldest hulk: heavier fade, faded ink, broken dark panels (critic 2026-11-18)
    'metroliner-car': dict(rust=0.72, kill=[(165, 215, 'glass')], seed=3, fade=0.88, ink=0.62, broken=0.54, age=0.70),
}
# kiosk and vending variants were retired after the critic (only bleached, added nothing): r3/derelict/_retired/

def rgb2hsv(c):
    r, g, b = c[..., 0], c[..., 1], c[..., 2]
    mx, mn = c.max(-1), c.min(-1); d = mx - mn + 1e-8
    h = np.where(mx == r, (g - b) / d % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    s = np.where(mx > 0, (mx - mn) / (mx + 1e-8), 0)
    return h, s, mx

def noise3(p, scale, rng, res=48):
    """Smooth value noise in 3D: a random grid, blurred, sampled trilinearly. p in metres."""
    g = ndimage.gaussian_filter(rng.random((res, res, res)), 1.0, mode='wrap')
    g = (g - g.min()) / (g.max() - g.min() + 1e-8)
    q = (p * scale) % (res - 1)
    return ndimage.map_coordinates(g, q.T, order=1, mode='wrap')

def fbm(p, scale, rng, octaves=3):
    v, a, tot = 0, 1.0, 0
    for o in range(octaves):
        v = v + a * noise3(p, scale * 2 ** o, rng); tot += a; a *= 0.5
    return v / tot

def smooth(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)

def texel_points(g, T, px):
    """Every covered texel -> (row, col, 3D point in scene space, face normal)."""
    V = trimesh.transform_points(g.vertices, T)
    F = g.faces; uv = g.visual.uv
    N = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-12
    P = np.stack([uv[F][:, :, 0] * px, (1 - uv[F][:, :, 1]) * px], -1)  # pixel coords, row down
    rows, cols, pts, nrm = [], [], [], []
    for f in range(len(F)):
        a, b, c = P[f]
        x0, x1 = int(np.floor(min(a[0], b[0], c[0]))), int(np.ceil(max(a[0], b[0], c[0])))
        y0, y1 = int(np.floor(min(a[1], b[1], c[1]))), int(np.ceil(max(a[1], b[1], c[1])))
        xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        pp = np.stack([xs.ravel(), ys.ravel()], 1)
        d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(d) < 1e-12: continue
        l1 = ((b[1] - c[1]) * (pp[:, 0] - c[0]) + (c[0] - b[0]) * (pp[:, 1] - c[1])) / d
        l2 = ((c[1] - a[1]) * (pp[:, 0] - c[0]) + (a[0] - c[0]) * (pp[:, 1] - c[1])) / d
        l3 = 1 - l1 - l2
        ok = (l1 >= -0.02) & (l2 >= -0.02) & (l3 >= -0.02)
        if not ok.any(): continue
        w = np.stack([l1[ok], l2[ok], l3[ok]], 1)
        rr = np.clip(pp[ok, 1].astype(int), 0, px - 1); cc = np.clip(pp[ok, 0].astype(int), 0, px - 1)
        rows.append(rr); cols.append(cc); pts.append(w @ V[F[f]]); nrm.append(np.repeat(N[f][None], ok.sum(), 0))
    return np.concatenate(rows), np.concatenate(cols), np.concatenate(pts), np.concatenate(nrm)

def weather(name, cfg):
    sc = trimesh.load(os.path.join(KIT, f'street-{name}.glb'))
    node = sc.graph.nodes_geometry[0]; T, gname = sc.graph[node]; g = sc.geometry[gname]
    mat = g.visual.material
    tex = np.asarray(mat.baseColorTexture.convert('RGB')).astype(np.float32) / 255
    px = tex.shape[0]
    r, c, p, n = texel_points(g, T, px)
    rng = np.random.default_rng(cfg['seed'])
    y0, y1 = p[:, 1].min(), p[:, 1].max(); h = (p[:, 1] - y0) / (y1 - y0 + 1e-8)
    col = tex[r, c].copy(); orig = col.copy()
    H, S, Vv = rgb2hsv(col)
    lum = col @ np.array([0.3, 0.59, 0.11])
    ink = smooth(0.28, 0.16, lum)                       # 1 on ink lines, kept at the end

    # 1. dead lamps, broken glass, dead screen (by hue window, saturated and lit)
    for lo, hi, kind in cfg['kill']:
        inwin = ((H >= lo) & (H <= hi)) if lo < hi else ((H >= lo) | (H <= hi))
        m = inwin & (S > 0.25) & (Vv > 0.35)
        if kind == 'glass':
            crack = fbm(p, 3.0, rng) > 0.62
            dark = np.array([0.16, 0.18, 0.20]) + 0.08 * crack[:, None]
        elif kind == 'screen':
            dark = np.array([0.22, 0.17, 0.23]) + 0.10 * (fbm(p, 2.0, rng)[:, None] - 0.5)
        else:
            dark = np.array([0.22, 0.16, 0.15])
        col[m] = dark if np.ndim(dark) == 1 else dark[m]
    # 2. faded, sun-bleached paint: drop saturation, lift toward a dusty cream-grey, more on up-facing faces
    up = np.clip(n[:, 1], 0, 1)
    grey = col @ np.array([0.3, 0.59, 0.11])
    fade = np.clip(cfg.get('fade', 0.55) + 0.25 * up, 0, 0.97)
    col = col * (1 - fade[:, None]) + (0.75 * grey[:, None] + 0.25 * np.array([0.78, 0.74, 0.66])) * fade[:, None]
    # 3. grime: darker toward the base, plus vertical streaks (noise squashed in y)
    streak = fbm(p * np.array([3.5, 0.18, 3.5]), 1.0, rng)
    grime = 0.45 * smooth(0.45, 0.0, h) + 0.55 * smooth(0.55, 0.85, streak) * (0.4 + 0.6 * (1 - up))
    col = col * (1 - 0.55 * grime[:, None]) + np.array([0.25, 0.21, 0.16]) * 0.55 * grime[:, None] * 0.5
    # 4. rust bloom: patches of fBm, biased low and on vertical faces, with streaks weeping down from them
    patch = fbm(p, 0.6, rng) + 0.35 * fbm(p, 2.5, rng)
    rust_t = 0.85 - cfg['rust'] * 0.25 - 0.12 * (1 - h) - 0.04 * (1 - up)
    rust = smooth(rust_t, rust_t + 0.08, patch / 1.35 + 0.12)
    rust = np.maximum(rust, 0.55 * smooth(0.70, 0.85, streak) * smooth(0.55, 0.8, patch / 1.35))
    print('  rust cover %.2f' % (rust > 0.5).mean())
    # rust colour: a dark, brown, mottled oxide (umber to dull brown), kept well away from Sodium #ff9a2e
    tone = 0.6 * fbm(p, 5.0, rng) + 0.4 * fbm(p, 14.0, rng)
    umber, brown, oxide = np.array([0.20, 0.13, 0.09]), np.array([0.33, 0.22, 0.15]), np.array([0.43, 0.28, 0.19])
    t1 = smooth(0.30, 0.50, tone)[:, None]; t2 = smooth(0.55, 0.75, tone)[:, None]
    rc = umber * (1 - t1) + brown * t1
    rc = rc * (1 - t2) + oxide * t2
    speck = (fbm(p, 30.0, rng) > 0.68)[:, None]
    rc = np.where(speck, rc * 0.6, rc)
    col = col * (1 - rust[:, None]) + rc * rust[:, None]
    # 4a. broken panels: dark holes and soot where plates are gone (metroliner)
    if 'broken' in cfg:
        hole = smooth(cfg['broken'], cfg['broken'] + 0.05, fbm(p * np.array([1.0, 1.6, 1.0]), 0.9, rng))
        col = col * (1 - 0.85 * hole[:, None]) + np.array([0.10, 0.09, 0.08]) * 0.85 * hole[:, None]
        print('  broken cover %.2f' % (hole > 0.5).mean())
    # 4b. overall age: a dusty brown-grey cast that varies in big blotches
    age = fbm(p, 0.35, rng)
    col = col * (cfg.get('age', 0.80) - 0.12 * age[:, None]) + np.array([0.10, 0.08, 0.05]) * (0.6 + 0.4 * age[:, None])
    # 5. keep the ink line
    k = cfg.get('ink', 0.85) * ink
    col = col * (1 - k[:, None]) + orig * k[:, None]
    out = tex.copy(); out[r, c] = np.clip(col, 0, 1)
    img = Image.fromarray((out * 255).astype(np.uint8))
    mat.baseColorTexture = img
    mat.name = f'{name}-derelict'
    dst = os.path.join(OUT, f'street-{name}-derelict.glb')
    sc.export(dst)
    print(name, 'texels', len(r), '->', os.path.relpath(dst, HERE))

if __name__ == '__main__':
    for name in (sys.argv[1:] or PARTS):
        weather(name, PARTS[name])
