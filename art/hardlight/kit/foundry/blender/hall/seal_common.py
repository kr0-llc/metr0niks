"""Seal open tile ends (ASSET-106 hall, megaworks and ducts packages; the three build scripts import this file).

A kit piece is built from boxes and prisms that leave out the faces they hide against a neighbour. Where a leftover opening can be
seen from outside, the preview shows its back faces in magenta and the game shows the inside of a shell. This pass finds those
openings the way a camera does and closes them:

  1. cast rays at the piece from a ring of directions (ground-standing pieces from above only, wall pieces from the front only,
     overhead pieces from every side); a ray whose first hit is the back of a polygon has gone through an opening;
  2. for the polygon that was hit, take each of its open edges (an edge no other polygon shares), find the plane through that edge
     whose normal is perpendicular to both the polygon's normal and the edge, gather the open edges that lie in that plane and form
     one closed loop with it, and fill the loop with a face that looks outward (away from the polygon that was hit);
  3. repeat (at most four times) until no ray goes through.

Only openings that a ray reaches are closed, so hidden seats against a neighbour stay open and cost no triangles. No random
numbers: the ray ring is a fixed Fibonacci spiral, so the same piece gives the same bytes. Needs Blender (mathutils).
"""
import math
from collections import defaultdict

PLATE_MIN = 40     # back-face hits on a lone plate before it gets a back face
RING = 64          # ray directions
SPACING = 0.2      # metres between rays (a 0.4 m rib is hit twice); the grid is capped at GRID_MAX per side
GRID_MIN, GRID_MAX = 32, 200
ROLE_STRIP = {'mass': 'plated', 'trim': 'trim', 'glow': 'glow', 'glass': 'panel'}
# pieces that hang or stand high enough to be seen from underneath (the rest are seen from above, the gameplay and 3/4 cameras)
OVERHEAD = ('m-truss', 'm-roof-deck', 'm-monitor', 'm-runway', 'mezz-deck', 'ladle-', 'pipe-bridge', 'giant-pipe')


def overhead(pid, lod=0):
    """Seen from underneath too: the high pieces' LOD0 (far-ring LODs and the crab, which rides on the bridge deck, are seen from above)."""
    return lod == 0 and pid.startswith(OVERHEAD) and pid != 'ladle-crane-crab'


def _key(p):
    return (round(p[0], 3) + 0.0, round(p[1], 3) + 0.0, round(p[2], 3) + 0.0)


def _sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def _cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def _dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def _len(a): return math.sqrt(_dot(a, a))


def _unit(a):
    n = _len(a)
    return (a[0] / n, a[1] / n, a[2] / n) if n > 1e-12 else (0.0, 0.0, 0.0)


def _newell(pts):
    nx = ny = nz = 0.0
    for i in range(len(pts)):
        a, b = pts[i], pts[(i + 1) % len(pts)]
        nx += (a[1] - b[1]) * (a[2] + b[2]); ny += (a[2] - b[2]) * (a[0] + b[0]); nz += (a[0] - b[0]) * (a[1] + b[1])
    return _unit((nx, ny, nz))


def _ring():
    out = []
    for i in range(RING):
        y = 1 - 2 * (i + 0.5) / RING; r = math.sqrt(1 - y * y); a = i * math.pi * (3 - math.sqrt(5))
        out.append((r * math.cos(a), y, r * math.sin(a)))
    return out


def _hits(p, all_sides):
    """Counts of back-face hits per face index of p, and up to 600 sample rays (origin, direction, hit distance, face) that went through an opening."""
    from mathutils import Vector, geometry
    from mathutils.bvhtree import BVHTree
    verts, tris, owner = [], [], []
    for fi, f in enumerate(p.faces):
        base = len(verts)
        verts.extend(Vector(q) for q in f['pts'])
        if len(f['pts']) > 4:                  # concave faces (a stair stringer, an H section) need a real tessellation, not a fan
            nrm = Vector(_newell(f['pts']))
            ax = max(range(3), key=lambda i: abs(nrm[i]))
            i, j = [k for k in range(3) if k != ax]
            flat = [Vector((q[i], q[j], 0.0)) for q in f['pts']]
            for t in geometry.tessellate_polygon([flat]):
                tris.append((base + t[0], base + t[1], base + t[2])); owner.append(fi)
            continue
        for k in range(1, len(f['pts']) - 1):
            tris.append((base, base + k, base + k + 1)); owner.append(fi)
    if not tris:
        return {}, []
    bvh = BVHTree.FromPolygons([tuple(v) for v in verts], tris)
    mn = [min(v[i] for v in verts) for i in range(3)]; mx = [max(v[i] for v in verts) for i in range(3)]
    c = Vector([(mn[i] + mx[i]) / 2 for i in range(3)])
    rad = (Vector(mx) - Vector(mn)).length / 2 + 1.0
    wall = not p.roof
    GRID = int(min(GRID_MAX, max(GRID_MIN, math.ceil(2 * rad / SPACING))))
    out = defaultdict(int)
    rays = []
    seen_sets, twins = {}, set()
    for fi, f in enumerate(p.faces):               # a plate with a back face of its own (a coincident reversed copy) is double sided
        k = tuple(sorted(_key(q) for q in f['pts']))
        if k in seen_sets:
            twins.add(fi); twins.add(seen_sets[k])
        else:
            seen_sets[k] = fi
    for d in _ring():
        if not all_sides and d[1] > -0.05:
            continue
        if wall and d[2] > 0:
            continue
        dv = Vector(d)
        up = Vector((0, 1, 0)) if abs(d[1]) < 0.95 else Vector((1, 0, 0))
        u = dv.cross(up).normalized(); v = dv.cross(u).normalized()
        for i in range(GRID):
            for j in range(GRID):
                o = c - dv * (rad * 1.5) + u * ((i + 0.5) / GRID * 2 - 1) * rad + v * ((j + 0.5) / GRID * 2 - 1) * rad
                loc, nrm, idx, _dist = bvh.ray_cast(o, dv)
                if loc is not None and nrm.dot(dv) > 1e-6 and owner[idx] not in twins:
                    out[owner[idx]] += 1
                    if len(rays) < 600:
                        rays.append((tuple(o), d, _dist, owner[idx]))
    return out, rays


def _open_edges(p):
    cnt = defaultdict(int)
    where = defaultdict(list)
    for fi, f in enumerate(p.faces):
        pts = f['pts']
        for i in range(len(pts)):
            a, b = _key(pts[i]), _key(pts[(i + 1) % len(pts)])
            if a == b:
                continue
            e = (min(a, b), max(a, b)); cnt[e] += 1; where[e].append(fi)
    return {e: where[e][0] for e, c in cnt.items() if c % 2 == 1}


def _loop(edges, plane_n, plane_p, wall=False):
    """The closed loop (list of vertices) made by `edges` (all in the plane) that contains the first edge, or None."""
    adj = defaultdict(list)
    for a, b in edges:
        adj[a].append(b); adj[b].append(a)
    start = edges[0][0]
    comp, stack = {start}, [start]
    while stack:
        v = stack.pop()
        for w in adj[v]:
            if w not in comp:
                comp.add(w); stack.append(w)
    ends = sorted(v for v in comp if len(adj[v]) == 1)
    if any(len(adj[v]) not in (1, 2) for v in comp) or len(ends) not in (0, 2):
        return None
    if ends:                       # an open chain (a half pipe against a wall): the cap closes it with a straight chord (wall pieces only)
        if not wall:
            return None
        start = ends[0]
    loop, prev, cur = [start], None, start
    while True:
        nxt = [w for w in adj[cur] if w != prev]
        if not nxt:
            break
        nxt = nxt[0]
        if nxt == start:
            break
        loop.append(nxt); prev, cur = cur, nxt
        if len(loop) > len(comp) + 1:
            return None
    return loop if len(loop) >= 3 else None


def _candidates(p):
    """Every planar opening of the piece: closed (or chord-closed) loops of open edges, as (normal, loop, role)."""
    oe = _open_edges(p)
    cands, seen = [], set()
    for e in sorted(oe):
        f = p.faces[oe[e]]
        nc = _cross(_newell(f['pts']), _unit(_sub(e[1], e[0])))
        if _len(nc) < 0.5:
            continue
        nc = _unit(nc)
        inplane = [x for x in oe if all(abs(_dot(nc, _sub(v, e[0]))) < 2e-3 for v in x)]
        comp_edges, seen_e = [e], {e}
        grow = True
        while grow:
            grow = False
            vs = {v for x in comp_edges for v in x}
            for x in inplane:
                if x not in seen_e and (x[0] in vs or x[1] in vs):
                    seen_e.add(x); comp_edges.append(x); grow = True
        loop = _loop(comp_edges, nc, e[0], wall=not p.roof)
        if not loop:
            continue
        k = frozenset(loop)
        if k in seen:
            continue
        seen.add(k)
        cands.append((nc, loop, f['role']))
    # an annulus (a ring rail, a platform ring) shows up as two loops in one plane, the outer one around the inner: a disc over the
    # outer would cover the hole, so a loop with another loop of its plane inside it is not capped
    keep = []
    for i, (nc, loop, role) in enumerate(cands):
        nested = False
        for j, (nc2, loop2, _r2) in enumerate(cands):
            if i != j and abs(abs(_dot(nc, nc2)) - 1.0) < 1e-3 and abs(_dot(nc, _sub(loop2[0], loop[0]))) < 2e-3 and _inside(loop, nc, loop2[0]):
                nested = True
                break
        if not nested:
            keep.append((nc, loop, role))
    return keep


def _inside(loop, nc, q):
    """Point q (in the plane of loop) inside the loop polygon: even-odd test in the plane's best 2D projection."""
    ax = max(range(3), key=lambda i: abs(nc[i]))
    i, j = [k for k in range(3) if k != ax]
    x, y = q[i], q[j]
    ins = False
    for n in range(len(loop)):
        a, b = loop[n], loop[(n + 1) % len(loop)]
        if (a[j] > y) != (b[j] > y):
            xx = a[i] + (y - a[j]) / (b[j] - a[j]) * (b[i] - a[i])
            if x < xx:
                ins = not ins
    return ins


def _close(p, hit_faces, rays):
    """Close the openings the sample rays went through (and give lone plates a back face); returns the number of caps added."""
    added = 0
    oe = _open_edges(p)
    plates = set()
    for fi in sorted(hit_faces):
        pts = p.faces[fi]['pts']
        if all((min(_key(pts[i]), _key(pts[(i + 1) % len(pts)])), max(_key(pts[i]), _key(pts[(i + 1) % len(pts)]))) in oe
               for i in range(len(pts))):
            plates.add(fi)
    for fi in sorted(plates):          # a lone plate (deck, walk, rail top) seen from its back: a back face 2 cm behind it (coplanar twins would z-fight)
        if hit_faces[fi] < PLATE_MIN:
            continue                   # grazing hits at an edge are not a plate seen from behind
        f = p.faces[fi]; nrm = f['normals']; n = _newell(f['pts'])
        pts = [(q[0] - n[0] * 0.02, q[1] - n[1] * 0.02, q[2] - n[2] * 0.02) for q in f['pts']]
        p.faces.append({'pts': pts[::-1], 'role': f['role'], 'uvs': f['uvs'][::-1], 'group': None,
                        'normals': [(-n[0], -n[1], -n[2])] * len(pts)})
        added += 1
    cands = _candidates(p) if len(plates) < len(hit_faces) else []
    use = {}
    for o, d, dist, fi in rays:
        if fi in plates:
            continue
        best = None
        for ci, (nc, loop, role) in enumerate(cands):
            den = _dot(nc, d)
            if abs(den) < 1e-6:
                continue
            t = _dot(nc, _sub(loop[0], o)) / den
            if t <= 1e-4 or t >= dist - 1e-4:
                continue
            q = (o[0] + d[0] * t, o[1] + d[1] * t, o[2] + d[2] * t)
            if _inside(loop, nc, q) and (best is None or t < best[0]):
                best = (t, ci, den)
        if best:
            use.setdefault(best[1], best[2])
    for ci in sorted(use):
        nc, loop, role = cands[ci]
        hint = nc if use[ci] < 0 else (-nc[0], -nc[1], -nc[2])      # facing the camera that looked through it
        p.face(loop, role, ROLE_STRIP.get(role, 'plated'), hint=hint)
        added += 1
    return added


def _cache_path(p, all_sides):
    import hashlib, os, tempfile
    me = hashlib.sha1(open(__file__, 'rb').read()).hexdigest()      # the cache dies with any edit of this file
    h = hashlib.sha1(repr((me, p.roof, all_sides, RING, SPACING, PLATE_MIN, [(f['pts'], f['role']) for f in p.faces])).encode()).hexdigest()
    d = os.path.join(os.environ.get('HL_SEAL_CACHE', os.path.join(tempfile.gettempdir(), 'hl-seal-cache')))
    os.makedirs(d, exist_ok=True)
    return os.path.join(d, h + '.json')


def seal(p, all_sides=False, rounds=4):
    """Close the openings a camera can see. Returns (caps added, back-face hits left).
    The result is cached on disk (HL_SEAL_CACHE, default the system temp folder) under a hash of the piece, so rebuilds and previews are quick;
    the cache never changes the output, only the time."""
    import json
    cp = _cache_path(p, all_sides)
    try:
        c = json.load(open(cp))
        for f in c['faces']:
            p.faces.append({'pts': [tuple(q) for q in f['pts']], 'role': f['role'], 'uvs': [tuple(u) for u in f['uvs']], 'group': None,
                            'normals': [tuple(n) for n in f['normals']] if f['normals'] else None})
        return c['caps'], c['left']
    except Exception:
        pass
    n0 = len(p.faces)
    caps, left = _seal(p, all_sides, rounds)
    try:
        json.dump({'caps': caps, 'left': left, 'faces': [{'pts': f['pts'], 'role': f['role'], 'uvs': f['uvs'], 'normals': f['normals']} for f in p.faces[n0:]]},
                  open(cp, 'w'))
    except Exception:
        pass
    return caps, left


def _seal(p, all_sides=False, rounds=4):
    total = 0
    left = 0
    for _ in range(rounds):
        h, rays = _hits(p, all_sides)
        left = sum(h.values())
        if not h:
            break
        n = _close(p, h, rays)
        total += n
        if n == 0:
            break
    else:
        left = sum(_hits(p, all_sides)[0].values())
    return total, left


def sealed(fn, pid, all_sides=None, log=None):
    """Wrap a piece builder fn(lod) so every call returns a sealed piece (cached per lod would break fresh objects, so each call seals its own)."""
    def wrapped(lod, *a, **k):
        p = fn(lod, *a, **k)
        n, left = seal(p, overhead(pid, lod) if all_sides is None else all_sides)
        if log is not None:
            log.append('%s lod%d: %d cap(s), %d back hits left' % (pid, lod, n, left))
        return p
    wrapped.__name__ = getattr(fn, '__name__', 'sealed')
    return wrapped
