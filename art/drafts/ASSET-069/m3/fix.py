# ASSET-050 m3 after fit: turn meshes so their front faces +Z (the fit's r2 yaws do not suit the r3 refs),
# and repaint the vending screen that Trellis 2 baked blue-green back to the tinted megacorp violet.
#   python3 fix.py   (run once, after ../../../hardlight/meshes/street-kit/fit/decimate.py)
import os, sys, numpy as np, trimesh
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '../r3/derelict'))
from weather import texel_points, rgb2hsv
TURN = {'kiosk': -90, 'vending': 180, 'patrol-car': 180, 'ambulance': 180}

def load(name):
    sc = trimesh.load(os.path.join(HERE, f'street-{name}.glb'))
    node = sc.graph.nodes_geometry[0]; T, gn = sc.graph[node]
    return sc.geometry[gn].copy(), T

def save(name, m):
    trimesh.Scene(m).export(os.path.join(HERE, f'street-{name}.glb'))

def turn(name, deg):
    m, T = load(name)
    m.apply_transform(trimesh.transformations.rotation_matrix(np.radians(deg), [0, 1, 0]) @ T)
    save(name, m); print(name, 'turned', deg, 'extents', np.round(m.extents, 2))

def vending_screen():
    m, T = load('vending')
    mat = m.visual.material; tex = np.asarray(mat.baseColorTexture.convert('RGB')).astype(np.float32) / 255
    r, c, p, n = texel_points(m, np.eye(4), tex.shape[0])
    col = tex[r, c]; h, s, v = rgb2hsv(col)
    w = p[:, 0].max() - p[:, 0].min()
    front = (n[:, 2] > 0.6) & (np.abs(p[:, 0] - p[:, 0].mean()) < 0.32 * w)   # the face toward +Z, away from the side trim
    bad = front & (h > 140) & (h < 262) & (s > 0.25)
    # same value and saturation, hue 280 (the tinted megacorp violet, 54 degrees off crew pink)
    hh = 280 / 60.0; i = int(hh); f = hh - i
    vv, ss = v[bad], s[bad]
    pp, qq, tt = vv * (1 - ss), vv * (1 - ss * f), vv * (1 - ss * (1 - f))
    rgb = np.stack([tt, pp, vv], 1) if i == 4 else None
    col[bad] = rgb; out = tex.copy(); out[r, c] = col
    mat.baseColorTexture = Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8))
    m.apply_transform(T); save('vending', m); print('vending screen texels repainted', int(bad.sum()))


# Critic m3 fixes (feedback/synthetic/critic/2026-11-18-asset-050-m3-meshes.md), 0 CU, colour only:
#   python3 fix.py critic   (run once, after the turns above; it is not idempotent)
GUN_H = 212.0   # gunmetal: cool grey, low saturation

def hsv2rgb(h, s, v):
    h = (h % 360) / 60.0; i = np.floor(h).astype(int) % 6; f = h - np.floor(h)
    p, q, t = v * (1 - s), v * (1 - s * f), v * (1 - s * (1 - f))
    tab = [(v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q)]
    out = np.zeros(h.shape + (3,), np.float32)
    for k, (a, b, c) in enumerate(tab):
        sel = i == k; out[sel] = np.stack([a[sel], b[sel], c[sel]], 1)
    return out

def _tex(m):
    return np.asarray(m.visual.material.baseColorTexture.convert('RGB')).astype(np.float32) / 255

def _put(name, m, T, tex):
    m.visual.material.baseColorTexture = Image.fromarray((np.clip(tex, 0, 1) * 255).astype(np.uint8))
    m.apply_transform(T); save(name, m)

def _dilate(mask, k):
    out = mask.copy()
    for dy in range(-k, k + 1):
        for dx in range(-k, k + 1):
            out |= np.roll(np.roll(mask, dy, 0), dx, 1)
    return out

def vending_body():
    """Body baked lavender: every purple-to-pink pixel outside the screen goes gunmetal; ink stays dark, screen stays violet."""
    m, T = load('vending'); tex = _tex(m); N = tex.shape[0]
    r, c, p, n = texel_points(m, np.eye(4), N)
    scr = (n[:, 2] > 0.5) & (p[:, 0] > -0.62) & (p[:, 0] < 0.32) & (p[:, 1] > 1.0) & (p[:, 1] < 2.31)
    keep = np.zeros((N, N), bool); keep[r[scr], c[scr]] = True; keep = _dilate(keep, 2)
    flat = tex.reshape(-1, 3); h, s, v = rgb2hsv(flat)
    body = (~keep.reshape(-1)) & (h > 180) & (h < 345)
    nv = v[body] * 0.62                                  # lavender is pale; gunmetal sits darker
    flat[body] = hsv2rgb(np.full(body.sum(), GUN_H), np.full(body.sum(), 0.13), nv)
    _put('vending', m, T, flat.reshape(tex.shape)); print('vending body pixels to gunmetal', int(body.sum()))

def kiosk_shutter():
    """White unbaked patch in the shutter opening: fill with dark interior shadow."""
    m, T = load('kiosk'); tex = _tex(m); N = tex.shape[0]
    r, c, p, n = texel_points(m, np.eye(4), N)
    col = tex[r, c]; h, s, v = rgb2hsv(col)
    box = (p[:, 0] > -1.25) & (p[:, 0] < 1.2) & (p[:, 1] > 1.0) & (p[:, 1] < 1.75) & (p[:, 2] > 0)
    bad = box & (v > 0.62) & (s < 0.22)
    rng = np.random.default_rng(50)
    shade = 0.07 + 0.05 * (p[bad, 1] - 1.0) / 0.75 + rng.normal(0, 0.012, bad.sum())   # a little lighter near the shutter lip
    col[bad] = np.stack([shade, shade * 0.98, shade * 1.08], 1)
    hole = np.zeros((N, N), bool); hole[r[bad], c[bad]] = True
    tex[r, c] = col
    ring = _dilate(hole, 2) & ~hole                                 # unmapped gutter pixels around the patch, so mips do not bleed white
    hh, ss, vv = rgb2hsv(tex[ring]); fix = (vv > 0.62) & (ss < 0.22)
    idx = np.argwhere(ring)[fix]; tex[idx[:, 0], idx[:, 1]] = [0.08, 0.078, 0.086]
    # The opening is a hole right through the shell (Trellis left no back wall), so the white is the sky behind it.
    # Close it with one shadow card (2 tris) inside the box, facing +Z, wider than the frame so its edges hide,
    # its UVs on an unused 8 x 8 texel block painted the same interior shadow.
    used = np.zeros((N, N), bool); used[r, c] = True; used = _dilate(used, 3)
    by, bx = next((y, x) for y in range(8, N - 16, 8) for x in range(8, N - 16, 8) if not used[y:y + 8, x:x + 8].any())
    tex[by:by + 8, bx:bx + 8] = [0.08, 0.078, 0.086]
    u, v = (bx + 4) / N, 1 - (by + 4) / N
    x0, x1, y0, y1, z = -1.5, 1.35, 0.9, 1.78, 0.2
    V = np.vstack([m.vertices, [[x0, y0, z], [x1, y0, z], [x1, y1, z], [x0, y1, z]]]); k = len(m.vertices)
    F = np.vstack([m.faces, [[k, k + 1, k + 2], [k, k + 2, k + 3]]])
    UV = np.vstack([m.visual.uv, [[u, v]] * 4])
    m = trimesh.Trimesh(V, F, visual=trimesh.visual.TextureVisuals(uv=UV, material=m.visual.material), process=False)
    _put('kiosk', m, T, tex); print('kiosk shutter texels filled', int(bad.sum()), 'gutter', int(fix.sum()), 'card uv block', (bx, by), 'tris', len(m.faces))

def patrol_pink():
    """State unit: no pink or magenta anywhere; desaturate to gunmetal, keep value. State red (hue > 345 or < 20) is untouched."""
    m, T = load('patrol-car'); tex = _tex(m)
    flat = tex.reshape(-1, 3); h, s, v = rgb2hsv(flat)
    bad = (h >= 285) & (h <= 345) & (s > 0.12)
    flat[bad] = hsv2rgb(np.full(bad.sum(), GUN_H), np.full(bad.sum(), 0.08), v[bad])
    _put('patrol-car', m, T, flat.reshape(tex.shape)); print('patrol-car pink pixels to gunmetal', int(bad.sum()))

if __name__ == '__main__':
    if sys.argv[1:] == ['critic']:
        vending_body(); kiosk_shutter(); patrol_pink()
    else:
        for k, d in TURN.items(): turn(k, d)
        vending_screen()
