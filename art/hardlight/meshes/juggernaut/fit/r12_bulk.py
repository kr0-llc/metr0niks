# r12 follow-ups from the r11 critic (feedback/synthetic/critic/2026-11-16-asset-048-r11-hump-assembly.md), all local, 0 CU.
# Every joint seat stays where it was: only vertices away from the balls and cups move, so the r11 rig entries still hold.
#   python3 r12_bulk.py MESH_DIR OUT_DIR
# 1. Super upper arm (r10): the shoulder pad dome shrinks about 28% toward the dome's own axis (critic issue 1; 15% was not enough).
# 2. Thigh: a mid-length bulge, up to +30% radius, ends untouched (issue 3: legs thin under the gorilla top).
# 3. Short shin: calf bulge, up to +25% radius, above the ankle and below the knee ball (issue 3).
# 4. Hump torso: panel seams and a hazard band painted on the red back (issue 5), texture only.
import sys, os, io, numpy as np, trimesh
from PIL import Image
src, dst = sys.argv[1], sys.argv[2]
os.makedirs(dst, exist_ok=True)

def load(name):
    sc = trimesh.load(os.path.join(src, name))
    node = sc.graph.nodes_geometry[0]; T, gname = sc.graph[node]
    return sc, gname, np.asarray(T)

def world(g, T): return trimesh.transform_points(g.vertices, T)
def local(v, T): return trimesh.transform_points(v, np.linalg.inv(T))
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def radial(v, p0, axis, f):
    """Scale each vertex's distance from the line (p0, axis) by f (per vertex)."""
    axis = axis / np.linalg.norm(axis); d = v - p0; t = d @ axis
    foot = p0 + np.outer(t, axis)
    return foot + (v - foot) * f[:, None], t

# 1. super upper arm pad
sc, gn, T = load('juggernaut-r10-super-upper-arm.glb'); g = sc.geometry[gn]; v = world(g, T)
up = -np.array([-0.042, -0.97, 0.238]); up /= np.linalg.norm(up)
ball = np.array([-0.1924, -0.0562, -0.0792]); cup = np.array([-0.0088, -0.1839, 0.2447])
t = (v - cup) @ up
tb = (ball - cup) @ up
dome = v[t > tb + 0.06]
p0 = dome.mean(0)
w = smooth(tb + 0.02, tb + 0.08, t) * (np.linalg.norm(v - ball, axis=1) > 0.09)
f = 1 - 0.28 * w
v2, tt = radial(v, p0, up, f)
g.vertices = local(v2, T); sc.export(os.path.join(dst, 'juggernaut-r12-super-upper-arm.glb'))
print('arm pad: moved', int((w > 0).sum()), 'verts; max shift %.4f' % np.linalg.norm(v2 - v, axis=1).max())

# 2. thigh
sc, gn, T = load('juggernaut-thigh.glb'); g = sc.geometry[gn]; v = world(g, T)
b = np.array([0.0231, 0.0769, -0.0483]); c = np.array([-0.0161, -0.0689, 0.0173]); ax = c - b; L = np.linalg.norm(ax)
u = ((v - b) @ ax) / L / L
f = 1 + 0.30 * np.sin(np.pi * np.clip((u - 0.12) / 0.76, 0, 1)) ** 1.5
v2, _ = radial(v, b, ax, f)
g.vertices = local(v2, T); sc.export(os.path.join(dst, 'juggernaut-r12-thigh.glb'))
print('thigh: bounds', np.round(v2.min(0), 3), np.round(v2.max(0), 3))

# 3. short shin (knee ball at top, foot at the sole)
sc, gn, T = load('juggernaut-shin-short.glb'); g = sc.geometry[gn]; v = world(g, T)
kb = np.array([0.0736, 0.1306, -0.1663]); kr = 0.0532
y = v[:, 1]; ytop = kb[1] - 1.6 * kr; ybot = y.min() + 0.16
calf = v[(y < ytop) & (y > ybot)]
p0 = np.array([calf[:, 0].mean(), 0, calf[:, 2].mean()])
s = np.clip((ytop - y) / (ytop - ybot), 0, 1)
f = 1 + 0.25 * np.sin(np.pi * s) ** 1.2 * (np.linalg.norm(v - kb, axis=1) > 1.4 * kr)
v2, _ = radial(v, p0, np.array([0, 1.0, 0]), f)
g.vertices = local(v2, T); sc.export(os.path.join(dst, 'juggernaut-r12-shin-short.glb'))
print('shin: bounds', np.round(v2.min(0), 3), np.round(v2.max(0), 3))

# 4. hump back panels (texture paint by 3D position of each texel; torso front is +Z)
sc, gn, T = load('juggernaut-torso-hump.glb'); g = sc.geometry[gn]; v = world(g, T)
mat = g.visual.material
img = np.array((mat.baseColorTexture if getattr(mat, 'baseColorTexture', None) is not None else mat.image).convert('RGB'))
H, W = img.shape[:2]; uv = g.visual.uv
P = np.stack([uv[:, 0] * W, (1 - uv[:, 1]) * H], 1)
pos = np.full((H, W, 3), np.nan)
for f3 in g.faces:
    a, b2, c2 = P[f3]
    x0, x1 = int(max(0, np.floor(min(a[0], b2[0], c2[0])))), int(min(W - 1, np.ceil(max(a[0], b2[0], c2[0]))))
    y0, y1 = int(max(0, np.floor(min(a[1], b2[1], c2[1])))), int(min(H - 1, np.ceil(max(a[1], b2[1], c2[1]))))
    if x1 < x0 or y1 < y0: continue
    xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
    d = (b2[1] - c2[1]) * (a[0] - c2[0]) + (c2[0] - b2[0]) * (a[1] - c2[1])
    if abs(d) < 1e-9: continue
    l1 = ((b2[1] - c2[1]) * (xs - c2[0]) + (c2[0] - b2[0]) * (ys - c2[1])) / d
    l2 = ((c2[1] - a[1]) * (xs - c2[0]) + (a[0] - c2[0]) * (ys - c2[1])) / d
    l3 = 1 - l1 - l2; ok = (l1 >= -0.01) & (l2 >= -0.01) & (l3 >= -0.01)
    if not ok.any(): continue
    p = l1[ok, None] * v[f3[0]] + l2[ok, None] * v[f3[1]] + l3[ok, None] * v[f3[2]]
    pos[(ys[ok] - 0.5).astype(int), (xs[ok] - 0.5).astype(int)] = p
X, Y, Z = pos[..., 0], pos[..., 1], pos[..., 2]
valid = ~np.isnan(X)
r, gch, bch = img[..., 0].astype(int), img[..., 1].astype(int), img[..., 2].astype(int)
red = (r > gch + 50) & (r > bch + 40)
back = valid & (Z < -0.02) & (Y > -0.2)
ink = np.array([38, 22, 28])
# panel seams: two vertical seams and one horizontal seam (critic r12: a fine grid read as a beach ball)
seam = (np.abs(np.abs(X) - 0.13) < 0.006) | (np.abs(Y - 0.03) < 0.006)
seam &= back & red & ~np.isnan(Y)
# hazard band: a diagonal yellow-black band across the upper back
band = back & (Y > 0.18) & (Y < 0.25) & red
stripe = (np.nan_to_num((X + Y) / 0.035).astype(int) % 2 == 0)
out = img.copy()
out[band & stripe] = [232, 186, 40]
out[band & ~stripe] = [30, 26, 28]
out[seam & ~band] = ink
edge = back & red & ((np.abs(Y - 0.18) < 0.004) | (np.abs(Y - 0.25) < 0.004))
out[edge] = ink
buf = io.BytesIO(); Image.fromarray(out).save(buf, 'JPEG', quality=90); buf.seek(0)
g.visual.material.baseColorTexture = Image.open(buf)  # keep JPEG so the glb stays near the r11 size
sc.export(os.path.join(dst, 'juggernaut-r12-torso-hump.glb'))
print('hump: painted seams', int((seam & ~band).sum()), 'band', int(band.sum()), 'texels of', int(valid.sum()))
