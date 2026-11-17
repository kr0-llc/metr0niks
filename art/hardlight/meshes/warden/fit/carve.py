# Local 0 CU fix for a cup that Trellis filled in (ASSET-068 claw arm wrist): subdivide the faces at the part's end
# and push the vertices inside radius R down the end axis to make an open bore of depth D with a steep wall.
#   python carve.py in.glb out.glb ax,ay,az cx,cy,cz R D
# axis = outward axis of the end (the way the bore opens), c = a point on the end's centre line. Units of the GLB.
# UVs ride along (the bore walls stretch the end texture, then the floor is darkened so it reads as a hole).
import sys, numpy as np, trimesh
from PIL import Image
src, dst = sys.argv[1], sys.argv[2]
a = np.array([float(t) for t in sys.argv[3].split(',')]); a /= np.linalg.norm(a)
c = np.array([float(t) for t in sys.argv[4].split(',')]); R, D = float(sys.argv[5]), float(sys.argv[6])
m = trimesh.load(src, force='scene').to_geometry()
V, F, UV = np.asarray(m.vertices), np.asarray(m.faces), np.asarray(m.visual.uv)
tex = m.visual.material.baseColorTexture
def frame(V):
    d = V - c; t = d @ a; rho = np.linalg.norm(d - np.outer(t, a), axis=1); return t, rho
t, rho = frame(V); tend = t.max()
for _ in range(int(__import__("os").environ.get("SUB", "2"))):
    t, rho = frame(V)
    near = (rho < R * 1.2) & (t > tend - 0.5 * D)
    fi = np.nonzero(near[F].any(1))[0]
    V, F, attr = trimesh.remesh.subdivide(V, F, face_index=fi, vertex_attributes={'uv': UV}); UV = attr['uv']
t, rho = frame(V)
lip = np.quantile(t[(rho > R) & (rho < R * 1.3) & (t > tend - 0.6 * D)], 0.9)   # rim height
inside = (rho < R) & (t > lip - 0.6 * D)
w = np.clip((R - rho[inside]) / (0.12 * R), 0, 1)        # 0 at the wall line, 1 a little inside: steep wall
newt = lip - D * w
V = V.copy(); V[inside] += np.outer(newt - t[inside], a)
# flatten any dome between the wall and the lip to the rim height
band = (rho >= R) & (rho < R * 1.15) & (t > lip)
V[band] += np.outer(lip - t[band], a)
out = trimesh.Trimesh(V, F, process=False)
# darken the texels used by the bore floor
img = np.asarray(tex.convert('RGB')).copy(); H, W_ = img.shape[:2]
fl = inside.copy(); fl[inside] = w > 0.5
for f in np.nonzero(fl[F].all(1))[0]:
    uv = UV[F[f]]; xs = (uv[:, 0] * W_).astype(int) % W_; ys = ((1 - uv[:, 1]) * H).astype(int) % H
    img[min(ys):max(ys) + 1, min(xs):max(xs) + 1] = (img[min(ys):max(ys) + 1, min(xs):max(xs) + 1] * 0.35).astype(np.uint8)
out.visual = trimesh.visual.TextureVisuals(uv=UV, material=trimesh.visual.material.PBRMaterial(baseColorTexture=Image.fromarray(img), metallicFactor=0.0, roughnessFactor=1.0))
out.export(dst)
print('faces', len(F), 'moved', int(inside.sum()), 'lip t %.4f end t %.4f' % (lip, tend))
