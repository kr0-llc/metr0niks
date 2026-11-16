# Street-kit mesh prep: decimate a Trellis 2 GLB (about 100k tris, baked texture) to a game budget and re-bake its texture.
#   python3 decimate.py in.glb out.glb TARGET_TRIS SIZE [YAW] [TEX_PX]
# SIZE: '14' scales to that height in metres; 'L10' scales the longest horizontal side to 10 m.
# YAW: degrees about +Y, or 'auto' (turn the longest horizontal axis onto X, by PCA of the footprint), plus an optional '+deg' after auto.
# 1. Plain quadric decimation of the geometry (pymeshlab), no UV constraints, so the shape stays clean.
# 2. New UV atlas (xatlas), then each texel takes the colour of the nearest point on the source surface
#    (dense surface samples coloured from the source texture, KD-tree lookup), with a few pixels of edge padding.
# 3. Normalise: base at y=0, centred on x/z, optional yaw (degrees, about +Y), scaled to HEIGHT_M metres. Pivot = base centre.
# Needs: trimesh, pymeshlab, xatlas, scipy, Pillow.
import sys, os, tempfile, numpy as np, trimesh, pymeshlab, xatlas
from scipy.spatial import cKDTree
from scipy import ndimage
from PIL import Image
src, dst, target, size = sys.argv[1], sys.argv[2], int(sys.argv[3]), sys.argv[4]
yaw = sys.argv[5] if len(sys.argv) > 5 else '0'
px = int(sys.argv[6]) if len(sys.argv) > 6 else 1024
sc = trimesh.load(src)
hi = list(sc.geometry.values())[0] if isinstance(sc, trimesh.Scene) else sc
if isinstance(sc, trimesh.Scene) and len(sc.geometry) == 1:
    node = sc.graph.nodes_geometry[0]; T, _ = sc.graph[node]; hi = hi.copy(); hi.apply_transform(T)
mat = hi.visual.material
tex = np.asarray((mat.baseColorTexture if getattr(mat, 'baseColorTexture', None) is not None else mat.image).convert('RGB'))
th, tw = tex.shape[:2]
# dense coloured samples of the source surface
n = 3_000_000
pts, fidx = trimesh.sample.sample_surface(hi, n)
bary = trimesh.triangles.points_to_barycentric(hi.triangles[fidx], pts)
uv = (hi.visual.uv[hi.faces[fidx]] * bary[:, :, None]).sum(1)
cols = tex[np.clip(((1 - uv[:, 1]) * th).astype(int), 0, th - 1), np.clip((uv[:, 0] * tw).astype(int), 0, tw - 1)]
tree = cKDTree(pts)
# decimate geometry
ms = pymeshlab.MeshSet(); ms.add_mesh(pymeshlab.Mesh(hi.vertices, hi.faces))
ms.meshing_remove_duplicate_vertices(); ms.meshing_merge_close_vertices()
ms.meshing_decimation_quadric_edge_collapse(targetfacenum=target, qualitythr=0.4, preservenormal=True, optimalplacement=True, planarquadric=True)
m = ms.current_mesh(); V, F = m.vertex_matrix(), m.face_matrix()
# drop the ground-shadow sheet Trellis sometimes adds under a prop: low faces (centroid under 12% of the height)
# lying outside the footprint of the body above them (the xz box of vertices over 15% of the height, grown 4%)
y0 = V[:, 1].min(); H = V[:, 1].max() - y0
body = V[V[:, 1] > y0 + 0.15 * H]; blo, bhi = body[:, [0, 2]].min(0), body[:, [0, 2]].max(0); pad = 0.04 * (bhi - blo)
cen = V[F].mean(1)
out_fp = ((cen[:, [0, 2]] < blo - pad) | (cen[:, [0, 2]] > bhi + pad)).any(1)
drop = out_fp & (cen[:, 1] < y0 + 0.12 * H)
if drop.any():
    print('dropped ground faces', int(drop.sum()))
    F = F[~drop]; used = np.unique(F); remap = -np.ones(len(V), int); remap[used] = np.arange(len(used)); V = V[used]; F = remap[F]
# new atlas
vmap, idx, uvs = xatlas.parametrize(V, F)
V2 = V[vmap]
# rasterise: texel centres -> 3D points via barycentric
img = np.zeros((px, px, 3), np.uint8); mask = np.zeros((px, px), bool)
P = uvs[idx] * px  # (f,3,2) in pixel coords, v up
qx, qy, qp = [], [], []
for f in range(len(idx)):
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
    tri = V2[idx[f]]
    w = np.stack([l1[ok], l2[ok], l3[ok]], 1)
    qp.append(w @ tri); qx.append(pp[ok, 0].astype(int)); qy.append(pp[ok, 1].astype(int))
qp = np.concatenate(qp); qx = np.clip(np.concatenate(qx), 0, px - 1); qy = np.clip(np.concatenate(qy), 0, px - 1)
_, nn = tree.query(qp, k=4)
c = cols[nn].mean(1).astype(np.uint8)
img[px - 1 - qy, qx] = c; mask[px - 1 - qy, qx] = True
# edge padding
for _ in range(6):
    grown = ndimage.binary_dilation(mask) & ~mask
    if not grown.any(): break
    for ch in range(3):
        s = ndimage.uniform_filter(np.where(mask, img[:, :, ch], 0).astype(float), 3)
        k = ndimage.uniform_filter(mask.astype(float), 3)
        img[:, :, ch][grown] = (s[grown] / np.maximum(k[grown], 1e-6)).astype(np.uint8)
    mask |= grown
# normalise
v = V2.copy()
deg = 0.0
if yaw.startswith('auto'):
    xz = v[:, [0, 2]] - v[:, [0, 2]].mean(0)
    w, e = np.linalg.eigh(np.cov(xz.T)); ax = e[:, np.argmax(w)]
    deg = np.degrees(np.arctan2(ax[1], ax[0]))  # rotating by +deg about Y maps this axis onto X
    if '+' in yaw: deg += float(yaw.split('+')[1])
else:
    deg = float(yaw)
if deg:
    r = np.radians(deg); R = np.array([[np.cos(r), 0, np.sin(r)], [0, 1, 0], [-np.sin(r), 0, np.cos(r)]]); v = v @ R.T
lo, hi_ = v.min(0), v.max(0)
v -= [(lo[0] + hi_[0]) / 2, lo[1], (lo[2] + hi_[2]) / 2]
ext = hi_ - lo
v *= (float(size[1:]) / max(ext[0], ext[2])) if size.startswith('L') else (float(size) / ext[1])
print('yaw deg %.1f' % deg)
out = trimesh.Trimesh(v, idx, process=False)
out.visual = trimesh.visual.TextureVisuals(uv=uvs, material=trimesh.visual.material.PBRMaterial(baseColorTexture=Image.fromarray(img), metallicFactor=0.0, roughnessFactor=1.0))
out.export(dst)
print(os.path.basename(dst), 'tris', len(idx), 'size m x/y/z %.2f %.2f %.2f' % tuple(out.extents), os.path.getsize(dst), 'bytes')
