# ASSET-068 fix round a1: does anything poke through anything? The parts are not watertight, so this counts edge
# crossings: an edge of part A that passes through a triangle of part B. Reported by distance from A's own ball
# (in A's ball radii): crossings inside ~2 radii are the ball and neck inside the parent's bore (by design: a ball
# with ratio > 1 meets its bore wall); crossings further out are clipping.
#   python clipcheck.py assembled.glb rig.json
import sys, json, numpy as np, trimesh, warnings
warnings.filterwarnings('ignore')
glb, rigp = sys.argv[1], sys.argv[2]; rig = json.load(open(rigp)); g0 = rig['stance']['ground_y']
s = trimesh.load(glb, force='scene'); G = {}
for node in s.graph.nodes_geometry:
    T, gn = s.graph[node]; m = s.geometry[gn].copy(); m.apply_transform(T); G[node] = m
inst = {e['name']: e for e in rig['instances']}
def ball(n):
    e = inst[n]; return np.array(e['position']) - [0, g0, 0], rig['parts'][e['mesh'][7:-4]]['ball']['r'] * e['scale']
def crossings(a, b):
    m = G[a]; E = m.edges_unique; p, q = m.vertices[E[:, 0]], m.vertices[E[:, 1]]
    lo, hi = G[b].bounds; pad = 0.01
    keep = (np.minimum(p, q) < hi + pad).all(1) & (np.maximum(p, q) > lo - pad).all(1)
    p, q = p[keep], q[keep]; d = q - p; ln = np.linalg.norm(d, axis=1); ok = ln > 1e-7; p, d, ln = p[ok], d[ok] / ln[ok, None], ln[ok]
    if not len(p): return np.zeros(0)
    loc, ri, _ = trimesh.ray.ray_triangle.RayMeshIntersector(G[b]).intersects_location(p, d, multiple_hits=False)
    if not len(ri): return np.zeros(0)
    hit = np.linalg.norm(loc - p[ri], axis=1) <= ln[ri]
    c, r = ball(a); return np.linalg.norm(p[ri][hit] - c, axis=1) / r
pairs = []
for n, e in inst.items():
    pairs.append((n, e['parent']))
# neighbours that are not parent and child: legs vs claw arms, front vs rear legs, the two pincers of a palm
names = list(inst)
for a in names:
    for b in names:
        if a < b and inst[a]['parent'] != b and inst[b]['parent'] != a and a[-1] == b[-1]:
            pairs.append((a, b))
out = {}
for a, b in pairs:
    if b not in G: continue
    r = crossings(a, b)
    out['%s x %s' % (a, b)] = dict(near_ball=int((r < 2.2).sum()), beyond=int((r >= 2.2).sum()), max_r=round(float(r.max()), 2) if len(r) else 0)
bad = {k: v for k, v in out.items() if v['beyond']}
for k, v in out.items(): print(k, v)
print('CLIPPING beyond 2.2 ball radii:', bad if bad else 'none')
