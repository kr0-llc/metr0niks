# ASSET-048 shield (2026-11-16): turn the two decimated Trellis plates into hinge-pivoted parts.
#   python3 shield_plates.py CENTRE_DECIMATED.glb SIDE_DECIMATED.glb OUT_DIR
# Inputs come from street-kit/fit/decimate.py (3000 tris, L0.40 centre, L0.34 side, yaw 0, 1024 px texture),
# so they lie flat: face +Y, long axis Z (centre, hinge at -Z) or X (side, hinge at -X).
# Output frame for every plate, in torso units: pivot = hinge knuckle centre, plate runs up +Y,
# face (and hinge axis) +Z, so a fan is a rotation about local +Z. Scaled x1.6 (centre 0.64 tall, side 0.54).
import sys, os, io, numpy as np, trimesh
from PIL import Image
cin, sin_, out = sys.argv[1:4]
os.makedirs(out, exist_ok=True)
SCALE = 1.6   # torso-tall wall (critic r12: the canon block is torso-tall slabs)
M = {'centre': np.array([[-1, 0, 0], [0, 0, 1], [0, 1, 0]], float),   # x->-x, z->y, y->z
     'side':   np.array([[0, 0, 1], [1, 0, 0], [0, 1, 0]], float)}    # z->x, x->y, y->z
for name, path in (('centre', cin), ('side', sin_)):
    sc = trimesh.load(path); node = sc.graph.nodes_geometry[0]; T, gn = sc.graph[node]
    g = sc.geometry[gn]; v = trimesh.transform_points(g.vertices, np.asarray(T)) @ M[name].T
    lo = v[v[:, 1] < v[:, 1].min() + 0.025]                     # the knuckle end
    hi = v[v[:, 1] > v[:, 1].max() - 0.025]; print(name, 'far end width %.3f' % np.ptp(hi[:, 0]))
    piv = np.array([(lo[:, 0].min() + lo[:, 0].max()) / 2, v[:, 1].min() + 0.012, np.median(lo[:, 2])])
    g.vertices = (v - piv) * SCALE
    if np.linalg.det(M[name]) < 0: g.invert()
    # ricochet glow: an emissive mask on the red armour face (red texels), off by default (emissiveFactor 0);
    # the game raises emissiveFactor toward State red when a bullet ricochets.
    mat = g.visual.material; tex = np.array(mat.baseColorTexture.convert('RGB')).astype(int)
    red = (tex[..., 0] > 120) & (tex[..., 0] > tex[..., 1] + 60) & (tex[..., 0] > tex[..., 2] + 50)
    glow = np.zeros_like(tex); glow[red] = (255, 255, 255)
    b = io.BytesIO(); Image.fromarray(glow.astype(np.uint8)).save(b, 'JPEG', quality=85); b.seek(0)
    mat.emissiveTexture = Image.open(b); mat.emissiveFactor = [0.0, 0.0, 0.0]
    print(name, 'glow texels %.0f%%' % (100 * red.mean()))
    s2 = trimesh.Scene(); s2.add_geometry(g, geom_name='juggernaut-shield-' + name)
    s2.export(os.path.join(out, 'juggernaut-shield-%s.glb' % name))
    e = g.vertices.max(0) - g.vertices.min(0)
    print(name, 'tris', len(g.faces), 'size x/y/z %.3f %.3f %.3f' % tuple(e), 'knuckle width %.3f' % (np.ptp(lo[:, 0]) * SCALE))
