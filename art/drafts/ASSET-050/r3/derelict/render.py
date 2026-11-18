# Preview: r2 meshes (top row) beside their derelict variants (bottom row), three-quarter view, flat unlit texture.
#   python3 render.py -> derelict-preview.jpg
import os, numpy as np, trimesh
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.normpath(os.path.join(HERE, '../../../../hardlight/meshes/street-kit'))
OUT = os.path.normpath(os.path.join(HERE, '../../../../hardlight/meshes/street-kit/derelict'))  # kept variants live in the kit (kr0 keep 2026-11-18)
NAMES = ['patrol-car', 'ambulance']  # the metroliner hulk is retired (critic 2026-11-18)

def render(path, W=420, Hh=320, yaw=145, pitch=-28):
    sc = trimesh.load(path); node = sc.graph.nodes_geometry[0]; T, gn = sc.graph[node]; g = sc.geometry[gn]
    V = trimesh.transform_points(g.vertices, T); F = g.faces; uv = g.visual.uv
    tex = np.asarray(g.visual.material.baseColorTexture.convert('RGB')); th, tw = tex.shape[:2]
    a, b = np.radians(yaw), np.radians(pitch)
    Ry = np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]])
    Rx = np.array([[1, 0, 0], [0, np.cos(b), -np.sin(b)], [0, np.sin(b), np.cos(b)]])
    Q = (V - V.mean(0)) @ Ry.T @ Rx.T
    s = 0.9 * min(W / np.ptp(Q[:, 0]), Hh / np.ptp(Q[:, 1]))
    X = Q[:, 0] * s + W / 2; Y = -Q[:, 1] * s + Hh / 2; Z = Q[:, 2]
    img = np.full((Hh, W, 3), 255, np.uint8); zb = np.full((Hh, W), np.inf)
    for f in range(len(F)):
        i = F[f]; xa, ya = X[i], Y[i]
        x0, x1 = max(int(xa.min()), 0), min(int(xa.max()) + 1, W - 1)
        y0, y1 = max(int(ya.min()), 0), min(int(ya.max()) + 1, Hh - 1)
        if x1 < x0 or y1 < y0: continue
        xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        d = (ya[1] - ya[2]) * (xa[0] - xa[2]) + (xa[2] - xa[1]) * (ya[0] - ya[2])
        if abs(d) < 1e-9: continue
        l1 = ((ya[1] - ya[2]) * (xs - xa[2]) + (xa[2] - xa[1]) * (ys - ya[2])) / d
        l2 = ((ya[2] - ya[0]) * (xs - xa[2]) + (xa[0] - xa[2]) * (ys - ya[2])) / d
        l3 = 1 - l1 - l2; m = (l1 >= 0) & (l2 >= 0) & (l3 >= 0)
        if not m.any(): continue
        z = l1 * Z[i[0]] + l2 * Z[i[1]] + l3 * Z[i[2]]
        yy, xx = np.nonzero(m); zz = z[m]
        closer = zz < zb[yy + y0, xx + x0]
        yy, xx, zz = yy[closer], xx[closer], zz[closer]
        L = np.stack([l1[m][closer], l2[m][closer], l3[m][closer]], 1)
        u = L @ uv[i]
        img[yy + y0, xx + x0] = tex[np.clip(((1 - u[:, 1]) * th).astype(int), 0, th - 1), np.clip((u[:, 0] * tw).astype(int), 0, tw - 1)]
        zb[yy + y0, xx + x0] = zz
    return Image.fromarray(img)

if __name__ == '__main__':
    W, Hh = 420, 320
    sheet = Image.new('RGB', (W * len(NAMES), Hh * 2 + 20), 'white'); dr = ImageDraw.Draw(sheet)
    for k, n in enumerate(NAMES):
        sheet.paste(render(os.path.join(KIT, f'street-{n}.glb')), (k * W, 20))
        sheet.paste(render(os.path.join(OUT, f'street-{n}-derelict.glb')), (k * W, 20 + Hh))
        dr.text((k * W + 6, 4), f'{n}: r2 (top) / derelict (bottom)', fill='black')
    sheet.save(os.path.join(HERE, 'derelict-preview.jpg'), quality=88)  # kept copy: art/levels/megacity/canon/street-kit-derelict-v1.jpg
    print('derelict-preview.jpg')
