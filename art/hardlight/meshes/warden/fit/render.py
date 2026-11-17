# Software rasteriser (numpy z-buffer, textured, lambert) for GLB parts: no OpenGL needed.
#   python render.py in.glb out.png "yaw,pitch;yaw,pitch;..." [px] [markers.json]
# yaw about +Y (0 = looking at the model's front, +Z toward camera), pitch positive = camera above.
import sys, json, numpy as np, trimesh
from PIL import Image
src, dst, views = sys.argv[1], sys.argv[2], sys.argv[3]
px = int(sys.argv[4]) if len(sys.argv) > 4 else 640
markers = json.load(open(sys.argv[5])) if len(sys.argv) > 5 else []
sc = trimesh.load(src)
m = sc.dump(concatenate=True) if isinstance(sc, trimesh.Scene) else sc
V = np.asarray(m.vertices); F = np.asarray(m.faces)
uv = np.asarray(m.visual.uv) if hasattr(m.visual, 'uv') and m.visual.uv is not None else None
mat = m.visual.material
img = getattr(mat, 'baseColorTexture', None) or getattr(mat, 'image', None)
tex = np.asarray(img.convert('RGB')).astype(float) if img is not None else None
c0 = (V.min(0) + V.max(0)) / 2; rad = np.linalg.norm(V - c0, axis=1).max()
def rot(yaw, pitch):
    y, p = np.radians(yaw), np.radians(pitch)
    Ry = np.array([[np.cos(y), 0, -np.sin(y)], [0, 1, 0], [np.sin(y), 0, np.cos(y)]])
    Rx = np.array([[1, 0, 0], [0, np.cos(p), -np.sin(p)], [0, np.sin(p), np.cos(p)]])
    return Rx @ Ry
L = np.array([0.4, 0.7, 0.6]); L /= np.linalg.norm(L)
tiles = []
for vw in views.split(';'):
    yaw, pitch = [float(t) for t in vw.split(',')]
    R = rot(yaw, pitch)
    P = (V - c0) @ R.T
    s = px * 0.46 / rad
    X = P[:, 0] * s + px / 2; Y = px / 2 - P[:, 1] * s; Z = P[:, 2]
    zb = np.full((px, px), -np.inf); out = np.full((px, px, 3), 255.0)
    tri = P[F]; n = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12
    shade = 0.45 + 0.55 * np.abs(n @ L)
    for f in np.argsort(-tri[:, :, 2].mean(1)) if False else range(len(F)):
        ia, ib, ic = F[f]
        xa, xb, xc = X[ia], X[ib], X[ic]; ya, yb, yc = Y[ia], Y[ib], Y[ic]
        x0, x1 = int(max(min(xa, xb, xc), 0)), int(min(max(xa, xb, xc) + 1, px - 1)); y0, y1 = int(max(min(ya, yb, yc), 0)), int(min(max(ya, yb, yc) + 1, px - 1))
        if x1 < x0 or y1 < y0: continue
        d = (yb - yc) * (xa - xc) + (xc - xb) * (ya - yc)
        if abs(d) < 1e-9: continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        l1 = ((yb - yc) * (gx - xc) + (xc - xb) * (gy - yc)) / d; l2 = ((yc - ya) * (gx - xc) + (xa - xc) * (gy - yc)) / d; l3 = 1 - l1 - l2
        ok = (l1 >= 0) & (l2 >= 0) & (l3 >= 0)
        if not ok.any(): continue
        z = l1 * Z[ia] + l2 * Z[ib] + l3 * Z[ic]
        iy, ix = (gy[ok] - 0.5).astype(int), (gx[ok] - 0.5).astype(int); zz = z[ok]
        closer = zz > zb[iy, ix]
        if not closer.any(): continue
        iy, ix, zz = iy[closer], ix[closer], zz[closer]
        zb[iy, ix] = zz
        if tex is not None and uv is not None:
            w1, w2, w3 = l1[ok][closer], l2[ok][closer], l3[ok][closer]
            u = w1 * uv[ia, 0] + w2 * uv[ib, 0] + w3 * uv[ic, 0]; v = w1 * uv[ia, 1] + w2 * uv[ib, 1] + w3 * uv[ic, 1]
            th, tw = tex.shape[:2]
            col = tex[np.clip(((1 - v % 1.0) * th).astype(int), 0, th - 1), np.clip(((u % 1.0) * tw).astype(int), 0, tw - 1)]
        else:
            col = np.array([[150, 150, 160]])
        out[iy, ix] = col * shade[f]
    # markers: [[x,y,z,r,[R,G,B]]] drawn as circles outlines (in model frame)
    for mk in markers:
        c = (np.array(mk[:3]) - c0) @ R.T; cx, cy, rr = c[0] * s + px / 2, px / 2 - c[1] * s, mk[3] * s
        t = np.linspace(0, 2 * np.pi, 400)
        xs = np.clip((cx + rr * np.cos(t)).astype(int), 0, px - 1); ys = np.clip((cy + rr * np.sin(t)).astype(int), 0, px - 1)
        for dx in (-1, 0, 1):
            out[ys, np.clip(xs + dx, 0, px - 1)] = mk[4]
    import os
    if os.environ.get('DEPTH'):
        z = zb.copy(); okm = np.isfinite(z); lo, hi = z[okm].min(), z[okm].max()
        g = np.full((px, px), 255.0); g[okm] = 30 + 200 * (z[okm] - lo) / (hi - lo + 1e-9)
        out = np.repeat(g[:, :, None], 3, 2)
        np.save(dst + '.depth%d.npy' % len(tiles), np.where(okm, z / s, np.nan))
    tiles.append(out.astype(np.uint8))
Image.fromarray(np.concatenate(tiles, 1)).save(dst)
print('saved', dst, len(tiles), 'views')
