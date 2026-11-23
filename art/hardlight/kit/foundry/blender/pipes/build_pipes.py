"""Build the Foundry giant pipe set (ASSET-095, swarm package P2) in Blender, headless.

  blender -b -P art/hardlight/kit/foundry/blender/pipes/build_pipes.py [-- --only giant-pipe] [--out DIR]

Plan: design/plans/2026-11-22-foundry-industrial-floor.md sections 2 and 3 (row P2). Refs (kinds and scale only, never
copied): art/hardlight/kit/foundry/refs-industrial/ref-6-giant-pipe-cradles.jpg, ref-3-pipe-run.png, and the r2 painting
art/drafts/ASSET-091/r2-ink/pipe-run-r2.jpg.

Frame (free-standing structures, metres): +X along the run, +Y up, +Z across; origin at the footprint's centre on y = 0.
The giant pipe's axis is at y 4.0 (it rests in a pipe-cradle); a pipe on another mount is lifted by (mount top + 1.75 - 0).
Roles in COLOR_0 and UVs on the F atlas strips only (pipe, plated, plinth, trim; panel and door on two small faces;
glow for lamps); no new strip, no material. Hard normals except pipe barrels, collars and bellows bands (smooth per band).
LODs are authored (fewer sides, fewer parts), never decimated.

In-play pieces (truth S) carry their voxel cells (1 m, cell-centre test on authored voxel shapes, relative to the
footprint's min corner) and their walkable tops in pipes-pieces.json, so the Gen slice writes the voxels the mesh replaces.

The build exits 1 when a piece leaves its box, a GLB lacks COLOR_0, TEXCOORD_0 or NORMAL, the GLB's triangle count differs
from the built one, or a count is over budget. Deterministic: no random anywhere; the same command writes the same bytes.

Writes
  art/drafts/ASSET-095/meshes/kit-f-<id>-lod<n>.glb
  art/hardlight/kit/foundry/blender/pipes/pipes-pieces.json
"""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
import kit_common as K
from kit_common import Piece

PIECES = {}
_G = [0]

R_PIPE, AXIS_Y = 2.25, 4.0           # 4.5 m bore, axis height on a cradle
R_FL, FL_W = 2.6, 0.3                # half flange at each module end (two neighbours make a 0.6 m double flange)


def piece(pid, **meta):
    def reg(fn):
        PIECES[pid] = (fn, meta)
        return fn
    return reg


def _grp():
    _G[0] += 1
    return 'pp%d' % _G[0]


# ---------------------------------------------------------------- vector helpers
def add(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def mul(a, s): return (a[0] * s, a[1] * s, a[2] * s)
def lin(a, b, t): return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t)


def frame(T, ref):
    T = K._norm(T)
    d = K._dot(ref, T)
    U = K._norm((ref[0] - d * T[0], ref[1] - d * T[1], ref[2] - d * T[2]))
    W = K._cross(T, U)
    return T, U, W


def station(c, T, ref, r, s):
    T, U, W = frame(T, ref)
    return {'c': c, 'T': T, 'U': U, 'W': W, 'r': r, 's': s}


def line_stations(c0, T, ref, prof):
    """Stations on a straight axis from c0 along T: prof [(t, r), ...] (t repeats for an annulus)."""
    T = K._norm(T)
    return [station(add(c0, mul(T, t)), T, ref, r, t) for t, r in prof]


# ---------------------------------------------------------------- the sweep: every round thing in the set
def sweep(p, st, sides, segs, a0=0.0):
    """Bands between consecutive stations. segs[i] = None (no face) or (role, strip, smooth, mode, k):
    mode 'along' (U runs along the path at 128 px/m, V wraps the strip every k facets: barrels) or 'around'
    (U runs round at 128 px/m, V fits across the band: rings, annuli, bellows)."""
    for i, sg in enumerate(segs):
        if sg is None: continue
        role, strip, smooth, mode, k = sg
        A, B = st[i], st[i + 1]
        dt, dr = B['s'] - A['s'], B['r'] - A['r']
        if abs(dt) < 1e-9 and abs(dr) < 1e-9: continue
        Tm = K._norm(add(A['T'], B['T']))
        g = _grp() if smooth else None
        v0, v1 = K.strip_v(strip)
        rm = max(A['r'], B['r'])

        def P(S, th): return add(S['c'], add(mul(S['U'], S['r'] * math.cos(th)), mul(S['W'], S['r'] * math.sin(th))))

        def rad(S, th): return add(mul(S['U'], math.cos(th)), mul(S['W'], math.sin(th)))

        def nrm(S, th): return K._norm(add(mul(S['T'], -dr), mul(rad(S, th), dt)))

        for j in range(sides):
            t0 = a0 + 2 * math.pi * j / sides; t1 = a0 + 2 * math.pi * (j + 1) / sides; tm = (t0 + t1) / 2
            pts = [P(A, t0), P(A, t1), P(B, t1), P(B, t0)]
            if mode == 'along':
                fa = (j % k) / k; fb = (j % k + 1) / k
                uvs = [(A['s'] / K.U_M, v0 + (v1 - v0) * fa), (A['s'] / K.U_M, v0 + (v1 - v0) * fb),
                       (B['s'] / K.U_M, v0 + (v1 - v0) * fb), (B['s'] / K.U_M, v0 + (v1 - v0) * fa)]
            else:
                ua = rm * (t0 - a0) / K.U_M; ub = rm * (t1 - a0) / K.U_M
                uvs = [(ua, v0), (ub, v0), (ub, v1), (ua, v1)]
            hint = K._norm(add(mul(Tm, -dr), mul(rad(A, tm), dt if abs(dt) > 1e-9 else 0.0)))
            nn = [nrm(A, t0), nrm(A, t1), nrm(B, t1), nrm(B, t0)] if smooth else None
            p.face(pts, role, strip, hint=hint, uvs=uvs, group=g, normals=nn)


def cap(p, S, sides, out, role='glass', strip='pipe', a0=0.0):
    """A flat disc closing a tube at station S, facing out (+1 along T or -1)."""
    pts = [add(S['c'], add(mul(S['U'], S['r'] * math.cos(a0 + 2 * math.pi * j / sides)),
                           mul(S['W'], S['r'] * math.sin(a0 + 2 * math.pi * j / sides)))) for j in range(sides)]
    T = S['T']
    p.face(pts, role, strip, hint=mul(T, out), axes=(2, 1) if abs(T[0]) > 0.7 else ((0, 2) if abs(T[1]) > 0.7 else (0, 1)))


def tube(p, a, b, r, sides, role='trim', strip='pipe', ref=(0.0, 1.0, 0.0), k=None, caps=(False, False)):
    """A plain straight smooth tube from a to b (side lines, stems, vent stacks)."""
    d = K._sub(b, a); L = math.sqrt(K._dot(d, d))
    st = line_stations(a, d, ref, [(0.0, r), (L, r)])
    sweep(p, st, sides, [(role, strip, True, 'along', k or sides)])
    if caps[0]: cap(p, st[0], sides, -1, role, strip)
    if caps[1]: cap(p, st[1], sides, 1, role, strip)


# ---------------------------------------------------------------- boxes and bars (copied shapes, so kit_common stays read-only)
def prism(p, poly, y0, y1, role, strip, top=True, bottom=False, top_role=None, top_strip=None, side=None):
    """A vertical prism over a convex polygon [(x, z), ...]; side: {edge index: (role, strip) or None}."""
    cx = sum(q[0] for q in poly) / len(poly); cz = sum(q[1] for q in poly) / len(poly)
    for i in range(len(poly)):
        (xa, za), (xb, zb) = poly[i], poly[(i + 1) % len(poly)]
        hint = ((xa + xb) / 2 - cx, 0.0, (za + zb) / 2 - cz)
        rs = (side or {}).get(i, (role, strip))
        if rs is None: continue
        p.face([(xa, y0, za), (xb, y0, zb), (xb, y1, zb), (xa, y1, za)], rs[0], rs[1], hint=hint)
    if top: p.face([(x, y1, z) for x, z in poly], top_role or role, top_strip or strip, hint=(0, 1, 0), axes=(0, 2))
    if bottom: p.face([(x, y0, z) for x, z in poly], role, strip, hint=(0, -1, 0), axes=(0, 2))


def crect(x0, x1, z0, z1, c):
    if c <= 0: return [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
    return [(x0 + c, z0), (x1 - c, z0), (x1, z0 + c), (x1, z1 - c), (x1 - c, z1), (x0 + c, z1), (x0, z1 - c), (x0, z0 + c)]


def cbox(p, x0, x1, y0, y1, z0, z1, c, role, strip, **kw):
    prism(p, crect(x0, x1, z0, z1, c), y0, y1, role, strip, **kw)


def box(p, x0, x1, y0, y1, z0, z1, role, strip, faces='FKTBLR'):
    """Axis box; faces: F +z, K -z, T top, B bottom, L -x, R +x."""
    P = p.face
    if 'F' in faces: P([(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], role, strip, hint=(0, 0, 1))
    if 'K' in faces: P([(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0)], role, strip, hint=(0, 0, -1))
    if 'T' in faces: P([(x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)], role, strip, hint=(0, 1, 0))
    if 'B' in faces: P([(x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)], role, strip, hint=(0, -1, 0))
    if 'L' in faces: P([(x0, y0, z0), (x0, y1, z0), (x0, y1, z1), (x0, y0, z1)], role, strip, hint=(-1, 0, 0))
    if 'R' in faces: P([(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)], role, strip, hint=(1, 0, 0))


def beam(p, a, b, t, role, strip, tw=None, caps=(False, False)):
    """A square bar (t x tw) from a to b (4 sides, optional end caps)."""
    tw = tw or t
    d = K._norm(K._sub(b, a))
    up = (0.0, 1.0, 0.0) if abs(d[1]) < 0.95 else (1.0, 0.0, 0.0)
    s = K._norm(K._cross(d, up)); w = K._cross(s, d)
    def off(p0, i, j): return tuple(p0[m] + s[m] * i * t / 2 + w[m] * j * tw / 2 for m in range(3))
    corners = [(1, 1), (-1, 1), (-1, -1), (1, -1)]
    for q in range(4):
        (i0, j0), (i1, j1) = corners[q], corners[(q + 1) % 4]
        hint = tuple(s[m] * (i0 + i1) + w[m] * (j0 + j1) for m in range(3))
        p.face([off(a, i0, j0), off(a, i1, j1), off(b, i1, j1), off(b, i0, j0)], role, strip, hint=hint)
    if caps[0]: p.face([off(a, i, j) for i, j in corners], role, strip, hint=tuple(-c for c in d))
    if caps[1]: p.face([off(b, i, j) for i, j in corners], role, strip, hint=d)


# ---------------------------------------------------------------- voxels (authored shapes, cell-centre test)
def voxelise(shapes, lo, hi):
    """shapes: ('box', x0, x1, y0, y1, z0, z1) | ('seg', a, b, r) (a capsule round the segment a-b).
    lo, hi: the piece's voxel box in local metres (lo on the 1 m grid relative to the footprint's min corner).
    Returns (size, layers): layers {y index: [row strings over x, one per z]}."""
    nx, ny, nz = (int(round(hi[i] - lo[i])) for i in range(3))
    def inside(q):
        for s in shapes:
            if s[0] == 'box':
                if s[1] <= q[0] <= s[2] and s[3] <= q[1] <= s[4] and s[5] <= q[2] <= s[6]: return True
            else:
                a, b, r = s[1], s[2], s[3]
                d = K._sub(b, a); L2 = K._dot(d, d)
                t = min(1.0, max(0.0, K._dot(K._sub(q, a), d) / L2))   # a capsule; the voxel box clips the round ends
                c = add(a, mul(d, t)); e = K._sub(q, c)
                if K._dot(e, e) <= r * r: return True
        return False
    layers = {}
    for iy in range(ny):
        rows = []
        for iz in range(nz):
            rows.append(''.join('#' if inside((lo[0] + ix + 0.5, lo[1] + iy + 0.5, lo[2] + iz + 0.5)) else '.' for ix in range(nx)))
        if any('#' in r for r in rows): layers[str(iy)] = rows
    return (nx, ny, nz), layers


def walk_tops(size, layers, lo):
    """Exposed top faces (a solid cell with air above), merged greedily into rectangles: [{y, x: [a, b], z: [a, b]}] local metres."""
    nx, ny, nz = size
    solid = lambda x, y, z: str(y) in layers and layers[str(y)][z][x] == '#'
    out = []
    for y in range(ny):
        top = [[solid(x, y, z) and not solid(x, y + 1, z) for x in range(nx)] for z in range(nz)]
        used = [[False] * nx for _ in range(nz)]
        for z in range(nz):
            for x in range(nx):
                if not top[z][x] or used[z][x]: continue
                x1 = x
                while x1 + 1 < nx and top[z][x1 + 1] and not used[z][x1 + 1]: x1 += 1
                z1 = z
                while z1 + 1 < nz and all(top[z1 + 1][q] and not used[z1 + 1][q] for q in range(x, x1 + 1)): z1 += 1
                for zz in range(z, z1 + 1):
                    for xx in range(x, x1 + 1): used[zz][xx] = True
                out.append({'y': lo[1] + y + 1, 'x': [lo[0] + x, lo[0] + x1 + 1], 'z': [lo[2] + z, lo[2] + z1 + 1],
                            'cells': (x1 - x + 1) * (z1 - z + 1)})
    return out


# ---------------------------------------------------------------- giant pipe pieces
def pipe_prof(x0, x1, flanges=True, lod=0):
    """Profile along x of a straight giant pipe module: half flanges at both ends (end annulus, band, inner annulus)."""
    if not flanges:
        return [(x0, R_PIPE), (x1, R_PIPE)], [('mass', 'plated', True, 'along', 2)]
    if lod >= 1:   # LOD1: no outer end annuli (a neighbour hides them; far ring)
        prof = [(x0, R_FL), (x0 + FL_W, R_FL), (x0 + FL_W, R_PIPE), (x1 - FL_W, R_PIPE), (x1 - FL_W, R_FL), (x1, R_FL)]
        segs = [('trim', 'trim', True, 'around', 1), ('trim', 'trim', False, 'around', 1), ('mass', 'plated', True, 'along', 2),
                ('trim', 'trim', False, 'around', 1), ('trim', 'trim', True, 'around', 1)]
        return prof, segs
    prof = [(x0, R_PIPE), (x0, R_FL), (x0 + FL_W, R_FL), (x0 + FL_W, R_PIPE), (x1 - FL_W, R_PIPE), (x1 - FL_W, R_FL), (x1, R_FL), (x1, R_PIPE)]
    ann = ('trim', 'trim', False, 'around', 1); band = ('trim', 'trim', True, 'around', 1)
    segs = [ann, band, ann, ('mass', 'plated', True, 'along', 2), ann, band, ann]
    return prof, segs


SIDES = (16, 10, 8)
UP, ACROSS = (0.0, 1.0, 0.0), (0.0, 0.0, 1.0)


def side_lines(p, x0, x1, brackets=True):
    """Two small lines riding the giant pipe on its +z flank (D dressing): a 0.3 m line high, a 0.4 m line low."""
    for ang, rr, off in ((math.radians(58), 0.3, 3.0), (math.radians(-14), 0.4, 3.1)):
        cy, cz = AXIS_Y + off * math.sin(ang), off * math.cos(ang)
        tube(p, (x0, cy, cz), (x1, cy, cz), rr, 8, 'trim', 'pipe')
        if brackets:
            for bx in (-2.0, 2.0):
                a = (bx, AXIS_Y + (R_PIPE - 0.05) * math.sin(ang), (R_PIPE - 0.05) * math.cos(ang))
                b = (bx, cy - rr * 0.6 * math.sin(ang), cz - rr * 0.6 * math.cos(ang))
                beam(p, a, b, 0.22, 'trim', 'trim', tw=0.3)


@piece('giant-pipe', w=8, depth=7, h=7, truth='S', budget=(400, 120, 40),
       recipe='mass Rust (plated barrel), trim Ochre (flanges, hatch, side lines on the pipe strip), glass the dark bore at the ends',
       notes='Axis y 4.0 along x, x -4 to 4; tiles end to end (double flange 0.6 m at each joint). Rest it on a pipe-cradle '
             'centred under the module (x 0). Side lines (D) at the same height on every module so they join; a run ends in '
             'a pipe-end-housing or an elbow. Riser: this module turned 90 degrees about z.')
def giant_pipe(lod):
    p = Piece('giant-pipe', 8, 7, 0, 'pipe', roof=True, depth=7)
    sides = SIDES[lod]
    if lod == 2:
        st = line_stations((-4.0, AXIS_Y, 0.0), (1, 0, 0), UP, [(0.0, 2.3), (8.0, 2.3)])
        sweep(p, st, sides, [('mass', 'plated', True, 'along', 2)])
        cap(p, st[0], sides, -1); cap(p, st[1], sides, 1)
        return p
    prof, segs = pipe_prof(0.0, 8.0, True, lod)
    st = line_stations((-4.0, AXIS_Y, 0.0), (1, 0, 0), UP, prof)
    sweep(p, st, sides, segs)
    rc = R_PIPE if lod == 0 else R_FL      # LOD1 has no end annulus: the cap closes the flange too
    cap(p, line_stations((-4.0, AXIS_Y, 0.0), (1, 0, 0), UP, [(0.0, rc)])[0], sides, -1)
    cap(p, line_stations((-4.0, AXIS_Y, 0.0), (1, 0, 0), UP, [(8.0, rc)])[0], sides, 1)
    if lod == 0:
        side_lines(p, -4.0, 4.0)
        # manway hatch on the crown (a scale cue: 1.2 m)
        cbox(p, -0.6, 0.6, AXIS_Y + R_PIPE - 0.1, AXIS_Y + R_PIPE + 0.25, -0.6, 0.6, 0.2, 'trim', 'plated')
    return p


@piece('giant-pipe-bellows', w=8, depth=7, h=7.2, truth='S', budget=(400, 120, 40), pending_id=True,
       recipe='mass Rust (plated barrel), trim Ochre (joint plates, bellows, tie rods, side lines)',
       notes='The expansion-joint variant of giant-pipe: same axis and ends, no flanges of its own (it always sits between '
             'two plain modules, whose half flanges close the joint); two joint plates, two convolutions, two tie rods over the crown. '
             'Side lines pass through the plates.')
def giant_pipe_bellows(lod):
    p = Piece('giant-pipe-bellows', 8, 7.2, 0, 'pipe', roof=True, depth=7)
    sides = SIDES[lod]
    if lod == 2:
        st = line_stations((-4.0, AXIS_Y, 0.0), (1, 0, 0), UP, [(0.0, 2.3), (8.0, 2.3)])
        sweep(p, st, sides, [('mass', 'plated', True, 'along', 2)])
        cap(p, st[0], sides, -1); cap(p, st[1], sides, 1)
        return p
    RP, RV, RL = 2.95, 2.55, 2.95     # joint plate, bellows valley, bellows crest
    if lod == 1:
        prof = [(0.0, R_PIPE), (2.2, R_PIPE), (2.2, RP), (5.8, RP), (5.8, R_PIPE), (8.0, R_PIPE)]
        barrel = ('mass', 'plated', True, 'along', 2); ann = ('trim', 'trim', False, 'around', 1)
        segs = [barrel, ann, ('trim', 'trim', True, 'around', 1), ann, barrel]
    else:
        xs = [2.5, 3.25, 4.0, 4.75, 5.5]   # 2 convolutions between the plates
        prof = [(0.0, R_PIPE), (2.2, R_PIPE), (2.2, RP), (2.5, RP)]
        rs = [RP, RV, RL, RV, RP]
        prof += [(x, r) for x, r in zip(xs[1:], rs[1:])]
        prof += [(5.8, RP), (5.8, R_PIPE), (8.0, R_PIPE)]
        barrel = ('mass', 'plated', True, 'along', 2); ann = ('trim', 'trim', False, 'around', 1)
        band = ('trim', 'trim', True, 'around', 1)
        segs = [barrel, ann, band] + [band] * 4 + [band, ann, barrel]
    st = line_stations((-4.0, AXIS_Y, 0.0), (1, 0, 0), UP, prof)
    sweep(p, st, sides, segs)
    cap(p, st[0], sides, -1); cap(p, st[-1], sides, 1)
    if lod == 0:
        for k in (-1, 1):    # two tie rods over the crown (+-45 degrees), plate to plate: what the chase camera sees
            a = math.radians(45 * k); y, z = AXIS_Y + 3.1 * math.cos(a), 3.1 * math.sin(a)
            beam(p, (-2.1, y, z), (2.1, y, z), 0.22, 'trim', 'trim')
        side_lines(p, -4.0, 4.0, brackets=False)
    return p


def elbow_stations(plane, R=3.7, nseg=5, lod=0):
    """Stations of a 90 degree elbow from the inlet at (-4, 4, 0) heading +x. plane 'h': turns to +z, outlet at (0, 4, 4);
    plane 'v': turns up, outlet at (0, 8, 0). Straight 0.3 m stubs carry the half flanges at both ends."""
    if plane == 'h':
        C = (-4.0 + FL_W, AXIS_Y, R); ref = UP
        def at(phi): return (C[0] + R * math.sin(phi), AXIS_Y, C[2] - R * math.cos(phi)), (math.cos(phi), 0.0, math.sin(phi))
        end, Tend = (0.0, AXIS_Y, 4.0), (0.0, 0.0, 1.0)
    else:
        C = (-4.0 + FL_W, AXIS_Y + R, 0.0); ref = ACROSS
        def at(phi): return (C[0] + R * math.sin(phi), C[1] - R * math.cos(phi), 0.0), (math.cos(phi), math.sin(phi), 0.0)
        end, Tend = (0.0, AXIS_Y + R + FL_W, 0.0), (0.0, 1.0, 0.0)
    start, Tst = (-4.0, AXIS_Y, 0.0), (1.0, 0.0, 0.0)
    arc = R * math.pi / 2
    path = [(start, Tst, 0.0)]
    for i in range(nseg + 1):
        phi = math.pi / 2 * i / nseg
        c, T = at(phi)
        path.append((c, T, FL_W + arc * i / nseg))
    path.append((end, Tend, 2 * FL_W + arc))
    S = lambda k, r: station(path[k][0], path[k][1], ref, r, path[k][2])
    n = len(path)
    if lod == 2:
        sts = [S(k, 2.3) for k in (1, 1 + nseg // 2, n - 2)]
        return sts, [('mass', 'plated', True, 'along', 2)] * 2
    if lod == 1:
        sts = [S(0, R_FL), S(1, R_FL)] + [S(k, R_PIPE) for k in range(1, n - 1)] + [S(n - 2, R_FL), S(n - 1, R_FL)]
        segs = [('trim', 'trim', True, 'around', 1), None] + [('mass', 'plated', True, 'along', 2)] * (n - 3) + \
               [None, ('trim', 'trim', True, 'around', 1)]
        return sts, segs
    ann = ('trim', 'trim', False, 'around', 1); band = ('trim', 'trim', True, 'around', 1)
    sts = [S(0, R_PIPE), S(0, R_FL), S(1, R_FL), S(1, R_PIPE)] + [S(k, R_PIPE) for k in range(2, n - 1)] + \
          [S(n - 2, R_FL), S(n - 1, R_FL), S(n - 1, R_PIPE)]
    segs = [ann, band, ann] + [('mass', 'plated', True, 'along', 2)] * (n - 3) + [ann, band, ann]
    return sts, segs


def elbow(pid, plane, lod):
    h = 7.0 if plane == 'h' else 8.0
    p = Piece(pid, 8, h, 0, 'pipe', roof=True, depth=8)
    sides = (16, 10, 6)[lod]
    nseg = (5, 3, 2)[lod]
    sts, segs = elbow_stations(plane, nseg=nseg, lod=lod)
    sweep(p, sts, sides, segs)
    rc = {0: R_PIPE, 1: R_FL, 2: 2.3}[lod]
    first = dict(sts[0]); first['r'] = rc
    last = dict(sts[-1]); last['r'] = rc
    cap(p, first, sides, -1); cap(p, last, sides, 1)
    return p


@piece('giant-pipe-elbow', w=8, depth=8, h=7, truth='S', budget=(400, 120, 40),
       recipe='mass Rust (plated barrel), trim Ochre (half flanges)',
       notes='Horizontal 90 degree turn, centreline radius 4.0 (3.7 arc plus 0.3 flange stubs). Inlet at x -4 on the '
             'z 0 line heading +x, outlet at z +4 on the x 0 line heading +z; axis y 4.0. Mirror (scale z -1) for a left turn.')
def giant_pipe_elbow(lod):
    return elbow('giant-pipe-elbow', 'h', lod)


@piece('giant-pipe-elbow-v', w=8, depth=8, h=8, truth='S', budget=(400, 120, 40), pending_id=True,
       recipe='mass Rust (plated barrel), trim Ochre (half flanges)',
       notes='The rise: inlet at x -4 (axis y 4.0) heading +x, outlet at y 8.0 on the x 0 line heading up. A riser is '
             'giant-pipe turned 90 degrees about z; the top bend is this piece turned 180 degrees about z (enters from '
             'below at local (0, -8), leaves at (4, -4) heading +x). The S-bend of ref-3 and ASSET-091.')
def giant_pipe_elbow_v(lod):
    return elbow('giant-pipe-elbow-v', 'v', lod)


# ---------------------------------------------------------------- cradle
@piece('pipe-cradle', w=3, depth=6, h=2.5, truth='S', budget=(150, 40, 0),
       recipe='mass Stone (concrete, plinth strip), trim Slate (steel saddle plate, anchor plates)',
       notes='Concrete saddle, 3 m along the pipe (x) by 6 m across (z), horns to 2.5 m; the saddle arc (radius 2.3, '
             'steel liner) seats the giant pipe at axis y 4.0. One under the centre of every giant-pipe module.')
def pipe_cradle(lod):
    p = Piece('pipe-cradle', 3, 2.5, 0, 'cradle', roof=True, depth=6)
    RS, HT = R_PIPE + 0.05, 2.5
    zh = math.sqrt(RS * RS - (AXIS_Y - HT) ** 2)          # where the arc meets the horn tops
    narc = 8 if lod == 0 else 4
    a_h = math.asin(zh / RS)
    arc = [(RS * math.sin(a_h - 2 * a_h * i / narc), AXIS_Y - RS * math.cos(a_h - 2 * a_h * i / narc)) for i in range(narc + 1)]
    if lod == 0:
        prof = [(-3.0, 0.0), (3.0, 0.0), (3.0, 0.45), (2.7, 0.75), (2.7, HT)] + arc + [(-2.7, HT), (-2.7, 0.75), (-3.0, 0.45)]
    else:
        prof = [(-3.0, 0.0), (3.0, 0.0), (3.0, HT)] + arc + [(-3.0, HT)]
    # extrude the (z, y) profile along x from -1.5 to 1.5; the bottom edge (index 0) sits on the ground: no face
    n = len(prof)
    ia0 = prof.index(arc[0]); ia1 = prof.index(arc[-1])
    for i in range(n):
        if i == 0: continue
        (za, ya), (zb, yb) = prof[i], prof[(i + 1) % n]
        role, strip = ('trim', 'trim') if ia0 <= i < ia1 else ('mass', 'plinth')
        p.face([(-1.5, ya, za), (1.5, ya, za), (1.5, yb, zb), (-1.5, yb, zb)], role, strip, hint=_out(prof, i))
    for x, sg in ((-1.5, -1), (1.5, 1)):
        p.face([(x, y, z) for z, y in prof], 'mass', 'plinth', hint=(sg, 0, 0), axes=(2, 1))
    if lod == 0:   # four anchor plates on the footing step
        for z0 in (-2.95, 2.45):
            for x0 in (-1.2, 0.6):
                box(p, x0, x0 + 0.6, 0.45, 0.6, z0, z0 + 0.5, 'trim', 'trim', faces='FKTLR')
    return p


def _out(prof, i):
    """Outward normal (x 0) of profile edge i of a (z, y) polygon, from the polygon's signed area."""
    n = len(prof)
    area = sum(prof[k][0] * prof[(k + 1) % n][1] - prof[(k + 1) % n][0] * prof[k][1] for k in range(n))
    s = 1.0 if area > 0 else -1.0
    (za, ya), (zb, yb) = prof[i], prof[(i + 1) % n]
    dz, dy = zb - za, yb - ya
    return (0.0, -dz * s, dy * s)


# ---------------------------------------------------------------- end housing
@piece('pipe-end-housing', w=8, depth=8, h=10, truth='S', budget=(1200, 400, 120),
       recipe='mass Slate (plated housing, concrete plinth), trim Ochre (collar, bands, ribs, roof hood, door frame), glow the lamp over the door, glass the dark bore',
       notes='Where a giant-pipe run ends: the pipe meets the collar on the -x face at x -4, axis y 4.0. Door with steps on '
             '+z (2.2 m: the scale cue) under an amber lamp, ribs on every face, a stepped roof with a vent stack and hood.')
def pipe_end_housing(lod):
    p = Piece('pipe-end-housing', 8, 10, 0, 'housing', roof=True, depth=8)
    S = 3.4
    if lod == 2:
        box(p, -4, 4, 0, 1, -4, 4, 'mass', 'plinth', faces='FKTLR')
        box(p, -S, S, 1, 8.2, -S, S, 'mass', 'plated', faces='FKTLR')
        box(p, -2.8, 2.8, 8.2, 9.4, -2.8, 2.8, 'mass', 'plated', faces='FKTLR')
        st = line_stations((-4.0, AXIS_Y, 0.0), (1, 0, 0), UP, [(0.0, 2.9), (0.6, 2.9)])
        sweep(p, st, 8, [('trim', 'trim', True, 'around', 1)])
        cap(p, dict(st[0], r=2.9), 8, -1)
        return p
    c = 0.8 if lod == 0 else 0.0
    cbox(p, -4, 4, 0, 1, -4, 4, 0.4 if lod == 0 else 0.0, 'mass', 'plinth')
    cbox(p, -S, S, 1, 8.0, -S, S, c, 'mass', 'plated', top=False)
    if lod == 0:
        cbox(p, -S - 0.15, S + 0.15, 1.0, 1.5, -S - 0.15, S + 0.15, c + 0.06, 'trim', 'trim')   # base band
    cbox(p, -S - 0.2, S + 0.2, 7.6, 8.2, -S - 0.2, S + 0.2, c + 0.08 if lod == 0 else 0.0, 'trim', 'trim', bottom=True)
    cbox(p, -2.8, 2.8, 8.2, 9.2, -2.8, 2.8, 0.6 if lod == 0 else 0.0, 'mass', 'plated')
    cbox(p, -1.0, 1.0, 9.2, 10.0, -1.6, 0.4, 0.2 if lod == 0 else 0.0, 'trim', 'trim')            # roof hood
    if lod == 0:
        tube(p, (1.6, 9.2, 1.4), (1.6, 10.0, 1.4), 0.7, 12, 'trim', 'pipe', ref=ACROSS, caps=(False, True))   # vent stack
        # vertical ribs, two a face (0.3 proud), on the flat faces between the chamfers
        for k in (-1.6, 1.6):     # +z (either side of the door), -z, +x; the -x face carries the collar
            box(p, k - 0.2, k + 0.2, 1.5, 7.6, S, S + 0.3, 'trim', 'trim', faces='FLR')
            box(p, k - 0.2, k + 0.2, 1.5, 7.6, -S - 0.3, -S, 'trim', 'trim', faces='KLR')
            box(p, S, S + 0.3, 1.5, 7.6, k - 0.2, k + 0.2, 'trim', 'trim', faces='RFK')
        # small lines down the +x face into the plinth
        for z in (-1.0, 0.6):
            tube(p, (S + 0.3, 1.0, z), (S + 0.3, 7.6, z), 0.25, 8, 'trim', 'pipe', ref=ACROSS)
    # collar on the -x face: the giant pipe's flange meets it at x -4
    sides = 16 if lod == 0 else 10
    if lod == 0:
        prof = [(0.0, R_PIPE), (0.0, 2.9), (0.4, 2.9), (0.4, 3.0), (0.6, 3.0)]
        segs = [('trim', 'trim', False, 'around', 1), ('trim', 'trim', True, 'around', 1), ('trim', 'trim', False, 'around', 1),
                ('trim', 'trim', True, 'around', 1)]
    else:
        prof = [(0.0, R_PIPE), (0.0, 2.9), (0.6, 2.9)]
        segs = [('trim', 'trim', False, 'around', 1), ('trim', 'trim', True, 'around', 1)]
    st = line_stations((-4.0, AXIS_Y, 0.0), (1, 0, 0), UP, prof)
    sweep(p, st, sides, segs)
    cap(p, st[0], sides, -1)
    # door on +z (1.2 x 2.2, sill at the plinth top), frame, two steps, lamp
    p.face([(-0.6, 1.0, S + 0.01), (0.6, 1.0, S + 0.01), (0.6, 3.2, S + 0.01), (-0.6, 3.2, S + 0.01)], 'mass', 'door', hint=(0, 0, 1))
    if lod == 0:
        box(p, -0.85, -0.6, 1.0, 3.45, S, S + 0.2, 'trim', 'trim', faces='FLRT')
        box(p, 0.6, 0.85, 1.0, 3.45, S, S + 0.2, 'trim', 'trim', faces='FLRT')
        box(p, -0.6, 0.6, 3.2, 3.45, S, S + 0.2, 'trim', 'trim', faces='FB')
        box(p, -0.9, 0.9, 0.0, 0.5, S + 0.0, 4.0, 'mass', 'plinth', faces='FTLR')
        box(p, -0.9, 0.9, 0.5, 1.0, S + 0.0, S + 0.3, 'mass', 'plinth', faces='FTLR')
    box(p, -0.3, 0.3, 3.6, 3.9, S, S + 0.35, 'glow', 'glow', faces='FBLRT')
    return p


# ---------------------------------------------------------------- pipe rack
RACK_W = 6.0


def rack(pid, tiers, lod):
    top = tiers[-1]
    p = Piece(pid, 8, top + 0.6, 0, 'rack', roof=True, depth=RACK_W)
    LZ = 2.5                     # leg centres z +-2.5 (legs 1.0 x 0.8: x -0.5..0.5, z 2.1..2.9)
    if lod == 2:
        for sz in (-1, 1):
            box(p, -0.5, 0.5, 0, top - 0.2, sz * LZ - 0.4, sz * LZ + 0.4, 'mass', 'panel', faces='FKLR')
        box(p, -4, 4, top - 0.2, top, -3.0, 3.0, 'mass', 'plated', faces='TB')
        box(p, -4, 4, tiers[0], tiers[0] + 1.0, -2.0, 2.0, 'trim', 'pipe', faces='TF')
        return p
    for sz in (-1, 1):
        z0, z1 = sz * LZ - 0.4, sz * LZ + 0.4
        if lod == 0:
            cbox(p, -0.7, 0.7, 0, 0.5, min(sz * LZ - 0.5, sz * LZ + 0.5), max(sz * LZ - 0.5, sz * LZ + 0.5), 0.15, 'mass', 'plinth')
            box(p, -0.5, 0.5, 0.5, top - 0.2, z0, z1, 'mass', 'panel', faces='FKLR')
        else:
            box(p, -0.5, 0.5, 0, top - 0.2, z0, z1, 'mass', 'panel', faces='FKLR')
    for t in tiers:
        last = t == top
        y1 = t - 0.2 if last else t
        if lod == 0:
            box(p, -0.35, 0.35, y1 - 0.6, y1, -3.0, 3.0, 'mass', 'panel', faces='FKTBLR' if not last else 'FKBLR')
            if not last:
                for sz in (-1, 1):   # longitudinal stringers (ends open: bays tile)
                    box(p, -4, 4, y1 - 0.45, y1, sz * LZ - 0.2, sz * LZ + 0.2, 'mass', 'panel', faces='FKTB')
        else:
            box(p, -0.35, 0.35, y1 - 0.6, y1, -3.0, 3.0, 'mass', 'panel', faces='TBLR')
    # the top tier is a walkable deck (S): plate, kerbs
    box(p, -4, 4, top - 0.2, top, -3.0, 3.0, 'mass', 'plated', faces='FKTB')
    if lod == 0:
        for sz in (-1, 1):
            box(p, -4, 4, top, top + 0.3, sz * 2.85 - 0.15, sz * 2.85 + 0.15, 'trim', 'trim', faces='FKT')
        # knee braces under the top tier
        for sz in (-1, 1):
            beam(p, (0.0, top - 2.6, sz * (LZ - 0.4)), (0.0, top - 0.8, sz * (LZ - 2.0)), 0.35, 'mass', 'panel')
    # pipes on the lower tiers (D lines): [(z, r), ...] resting on the tier's top
    lines = {0: [(-1.6, 0.6), (-0.2, 0.45), (1.0, 0.35), (1.9, 0.35)], 1: [(-1.4, 0.5), (0.6, 0.6)]}
    for i, t in enumerate(tiers[:-1]):
        for z, r in lines[min(i, 1)]:
            if lod == 0:
                tube(p, (-4.0, t + r, z), (4.0, t + r, z), r, 8, 'trim', 'pipe')
        if lod == 1:
            zs = [z for z, _ in lines[min(i, 1)]]; rmax = max(r for _, r in lines[min(i, 1)])
            box(p, -4, 4, t, t + 2 * rmax, min(zs) - 0.5, max(zs) + 0.4, 'trim', 'pipe', faces='FKTLR')
    if lod == 0:   # one line on the deck edge
        tube(p, (-4.0, top + 0.3, -2.2), (4.0, top + 0.3, -2.2), 0.3, 8, 'trim', 'pipe')
    return p


@piece('pipe-rack-2', w=8, depth=6, h=9.6, truth='S', budget=(300, 80, 24), pending_id=True, tiers=[6, 9],
       recipe='mass Slate (portal, stringers, deck), trim Rust (lines on the pipe strip, deck kerbs), plinth pedestals in mass',
       notes='One 8 m bay, portal at x 0 (tiles every 8 m), tiers at 6 (pipe shelf) and 9 (walkable deck, top at 9.0). '
             'Lines and kerbs are D. Over a street only with 12 m clear: use pipe-rack-3 or pipe-bridge there.')
def pipe_rack_2(lod):
    return rack('pipe-rack-2', [6.0, 9.0], lod)


@piece('pipe-rack-3', w=8, depth=6, h=12.6, truth='S', budget=(300, 80, 24), pending_id=True, tiers=[6, 9, 12],
       recipe='mass Slate (portal, stringers, deck), trim Rust (lines on the pipe strip, deck kerbs), plinth pedestals in mass',
       notes='One 8 m bay, portal at x 0, pipe shelves at 6 and 9, walkable deck top at 12.0 (12 m clear under the deck).')
def pipe_rack_3(lod):
    return rack('pipe-rack-3', [6.0, 9.0, 12.0], lod)


# ---------------------------------------------------------------- pipe bridge
@piece('pipe-bridge', w=24, depth=6, h=16.4, truth='S', budget=(1500, 500, 150),
       recipe='mass Slate (towers, deck, cross girders), trim Rust (truss chords, posts, diagonals, lines), glow two amber tower lamps',
       notes='A 24 m through-truss span on two lattice towers (legs at x +-11.5, z +-2.5). Deck underside at 12.0 (12 m clear '
             'over a street), walkable deck top 13.0, top chords 15.5 to 16.0. Two lines (D) on the -z side of the deck, '
             'a 2.5 m walk on the +z side. A giant pipe can cross on two pipe-cradles on the deck (axis y 17.0).')
def pipe_bridge(lod):
    p = Piece('pipe-bridge', 24, 16.4, 0, 'bridge', roof=True, depth=6)
    X, LZ = 11.5, 2.5
    if lod == 2:
        box(p, -12, 12, 12.0, 13.0, -3.0, 3.0, 'mass', 'plated', faces='FKTB')
        for sz in (-1, 1):
            box(p, -12, 12, 13.0, 16.0, sz * 2.75 - 0.05, sz * 2.75 + 0.05, 'trim', 'trim', faces='FK')
            for sx in (-1, 1):
                box(p, sx * X - 0.4, sx * X + 0.4, 0, 12.0, sz * LZ - 0.4, sz * LZ + 0.4, 'mass', 'panel', faces='FKLR')
        return p
    # towers: four legs, footings, a cross brace pair in each tower plane, a lamp on each tower
    for sx in (-1, 1):
        for sz in (-1, 1):
            if lod == 0:
                cbox(p, sx * X - 0.5, sx * X + 0.5, 0, 0.6, sz * LZ - 0.5, sz * LZ + 0.5, 0.15, 'mass', 'plinth')
            box(p, sx * X - 0.4, sx * X + 0.4, 0.6 if lod == 0 else 0.0, 16.0, sz * LZ - 0.4, sz * LZ + 0.4, 'mass', 'panel', faces='FKLR')
        ys = (0.6, 6.3, 12.0) if lod == 0 else (0.0, 12.0)
        for ya, yb in zip(ys, ys[1:]):   # X braces across z in the tower plane
            beam(p, (sx * X, ya + 0.3, -LZ + 0.4), (sx * X, yb - 0.3, LZ - 0.4), 0.3, 'mass', 'panel')
            if lod == 0:
                beam(p, (sx * X, ya + 0.3, LZ - 0.4), (sx * X, yb - 0.3, -LZ + 0.4), 0.3, 'mass', 'panel')
        if lod == 0:
            box(p, sx * X - 0.4, sx * X + 0.4, 6.0, 6.6, -LZ + 0.4, LZ - 0.4, 'mass', 'panel', faces='TBLR')
        box(p, sx * X - 0.25, sx * X + 0.25, 16.0, 16.4, sx * 0 - 0.4, 0.4, 'glow', 'glow', faces='FKTLR')
    # deck: cross girders, deck plate (underside 12, top 13)
    if lod == 0:
        for k in range(7):
            x = -12 + 4 * k
            x = max(-11.1, min(11.1, x))
            box(p, x - 0.3, x + 0.3, 12.0, 12.6, -2.9, 2.9, 'mass', 'panel', faces='FKBLR')
    box(p, -12, 12, 12.6 if lod == 0 else 12.0, 13.0, -3.0, 3.0, 'mass', 'plated', faces='FKTB' if lod == 0 else 'FKTB')
    # truss sides: bottom chord on the deck edge, top chord, posts every 4 m, diagonals
    for sz in (-1, 1):
        zc = sz * 2.75
        box(p, -12, 12, 13.0, 13.5, zc - 0.25, zc + 0.25, 'trim', 'trim', faces='FKT')
        box(p, -12, 12, 15.5, 16.0, zc - 0.25, zc + 0.25, 'trim', 'trim', faces='FKTB')
        posts = [-8.0, -4.0, 0.0, 4.0, 8.0]
        for x in posts:
            box(p, x - 0.2, x + 0.2, 13.5, 15.5, zc - 0.2, zc + 0.2, 'trim', 'trim', faces='FKLR')
        if lod == 0:
            pts = [-11.1] + posts + [11.1]
            for i, (xa, xb) in enumerate(zip(pts, pts[1:])):
                a, b = ((xa, 13.5, zc), (xb, 15.5, zc)) if (i % 2 == 0) == (xa < 0) else ((xa, 15.5, zc), (xb, 13.5, zc))
                beam(p, a, b, 0.25, 'trim', 'trim')
    if lod == 0:   # two lines on the -z side of the deck, on sleepers
        for z, r in ((-1.9, 0.5), (-0.7, 0.35)):
            tube(p, (-12.0, 13.25 + r, z), (12.0, 13.25 + r, z), r, 8, 'trim', 'pipe')
        for k in range(5):
            x = -9.0 + 4.5 * k
            box(p, x - 0.2, x + 0.2, 13.0, 13.25, -2.5, 0.0, 'mass', 'plinth', faces='FKTLR')
    return p


# ---------------------------------------------------------------- valve wheel cluster (D)
@piece('valve-cluster', w=3, depth=2, h=2.4, truth='D', budget=(300, 60, 0), pending_id=True,
       recipe='mass Slate (skid, valve bodies), trim Ochre (header, stems, handwheels), glow the status lamp',
       notes='Ground dressing beside a housing or under a rack: a header line on a skid, two gate valves with horizontal '
             'handwheels (1.1 m across, read from above) and a small amber lamp. D: no voxels; trample or walk round.')
def valve_cluster(lod):
    p = Piece('valve-cluster', 3, 2.4, 0, 'clutter', roof=True, depth=2)
    if lod == 1:
        box(p, -1.5, 1.5, 0, 0.3, -1.0, 1.0, 'mass', 'plinth', faces='FKTLR')
        box(p, -1.4, 1.4, 0.3, 1.1, -0.35, 0.35, 'trim', 'pipe', faces='FKTLR')
        for x in (-0.7, 0.7):
            box(p, x - 0.35, x + 0.35, 1.1, 1.9, -0.3, 0.3, 'mass', 'plated', faces='FKLR')
            box(p, x - 0.55, x + 0.55, 1.9, 2.05, -0.55, 0.55, 'trim', 'trim', faces='TFKLR')
        return p
    cbox(p, -1.5, 1.5, 0.0, 0.3, -1.0, 1.0, 0.15, 'mass', 'plinth')
    tube(p, (-1.45, 0.75, 0.0), (1.45, 0.75, 0.0), 0.35, 8, 'trim', 'pipe', caps=(True, True))
    for x in (-0.7, 0.7):
        cbox(p, x - 0.35, x + 0.35, 0.55, 1.35, -0.3, 0.3, 0.12, 'mass', 'plated')
        tube(p, (x, 1.35, 0.0), (x, 1.9, 0.0), 0.08 + 0.05, 6, 'trim', 'trim', ref=ACROSS)
        # handwheel: a flat 8-sided ring (rim 0.15) and a cross bar
        R0, R1, y0, y1 = 0.4, 0.55, 1.9, 2.05
        st = [station((x, y0, 0.0), (0, 1, 0), ACROSS, R1, 0.0), station((x, y1, 0.0), (0, 1, 0), ACROSS, R1, 0.15),
              station((x, y1, 0.0), (0, 1, 0), ACROSS, R0, 0.15), station((x, y0, 0.0), (0, 1, 0), ACROSS, R0, 0.0)]
        sweep(p, st, 8, [('trim', 'trim', True, 'around', 1), ('trim', 'trim', False, 'around', 1), ('trim', 'trim', True, 'around', 1)])
        box(p, x - R0, x + R0, y0 + 0.02, y1 - 0.02, -0.07, 0.07, 'trim', 'trim', faces='TFK')
    box(p, 1.1, 1.35, 0.3, 0.6, 0.55, 0.8, 'glow', 'glow', faces='FTLRK')
    return p


# ---------------------------------------------------------------- voxel shapes per in-play piece (local metres)
def vox_spec(pid, meta):
    """(lo, hi, shapes) of an S piece's voxels; lo is the footprint's min corner (the cell grid's origin)."""
    rv = R_PIPE + 0.15
    if pid in ('giant-pipe', 'giant-pipe-bellows'):
        return (-4, 0, -4), (4, 8, 4), [('seg', (-4.0, AXIS_Y, 0.0), (4.0, AXIS_Y, 0.0), rv)]
    if pid in ('giant-pipe-elbow', 'giant-pipe-elbow-v'):
        sts, _ = elbow_stations('h' if pid == 'giant-pipe-elbow' else 'v', nseg=12, lod=0)
        cs = [s['c'] for s in sts]
        segs = [('seg', a, b, rv) for a, b in zip(cs, cs[1:]) if K._dot(K._sub(b, a), K._sub(b, a)) > 1e-6]
        hi = (4, 8, 4)
        return (-4, 0, -4), hi, segs
    if pid == 'pipe-cradle':
        return (-1.5, 0, -3), (1.5, 3, 3), [('box', -1.5, 1.5, 0, 1.6, -3, 3), ('box', -1.5, 1.5, 0, 2.5, -3, -2.0), ('box', -1.5, 1.5, 0, 2.5, 2.0, 3)]
    if pid == 'pipe-end-housing':
        return (-4, 0, -4), (4, 10, 4), [('box', -4, 4, 0, 1, -4, 4), ('box', -3.5, 3.5, 1, 8, -3.5, 3.5),
                                         ('box', -2.8, 2.8, 8, 9, -2.8, 2.8), ('box', -1, 1, 9, 10, -1.6, 0.4)]
    if pid in ('pipe-rack-2', 'pipe-rack-3'):
        top = meta['tiers'][-1]
        return (-4, 0, -3), (4, top + 1, 3), [('box', -1, 1, 0, top, 2, 3), ('box', -1, 1, 0, top, -3, -2), ('box', -4, 4, top - 1, top, -3, 3)]
    if pid == 'pipe-bridge':
        return (-12, 0, -3), (12, 17, 3), [('box', -12, -11, 0, 16, 2, 3), ('box', -12, -11, 0, 16, -3, -2),
                                           ('box', 11, 12, 0, 16, 2, 3), ('box', 11, 12, 0, 16, -3, -2),
                                           ('box', -12, 12, 12, 13, -3, 3), ('box', -12, 12, 15, 16, 2, 3), ('box', -12, 12, 15, 16, -3, -2)]
    return None


# ---------------------------------------------------------------- run
def piece_box(p):
    return (-p.w / 2, p.w / 2, 0.0, p.h, -p.depth / 2, p.depth / 2)


def check_box(p):
    x0, x1, y0, y1, z0, z1 = piece_box(p)
    e = 1e-4
    for f in p.faces:
        for x, y, z in f['pts']:
            if not (x0 - e <= x <= x1 + e and y0 - e <= y <= y1 + e and z0 - e <= z <= z1 + e):
                return ['vertex %s outside box %s' % (tuple(round(c, 3) for c in (x, y, z)), (x0, x1, y0, y1, z0, z1))]
    return []


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    only = argv[argv.index('--only') + 1].split(',') if '--only' in argv else None
    out = argv[argv.index('--out') + 1] if '--out' in argv else os.path.join(K.REPO, 'art', 'drafts', 'ASSET-095', 'meshes')
    table_path = os.path.join(HERE, 'pipes-pieces.json')
    table = json.load(open(table_path)) if (only and os.path.exists(table_path)) else {}
    errors = []
    K.clear_scene()
    for pid, (fn, meta) in PIECES.items():
        if only and pid not in only: continue
        budget = meta['budget']
        row = {'asset': 'ASSET-095', 'kind': 'pipes', 'truth': meta['truth'], 'w': meta['w'], 'depth': meta['depth'], 'h': meta['h'],
               'frame': 'free-standing: +x along, +y up, +z across; origin at the footprint centre on y 0',
               'atlas': 'foundry-kit-f-trim.jpg', 'dir': 'FoundryKit/Pipes'}
        files = []
        for lod in range(3):
            if budget[lod] == 0: continue
            _G[0] = 0
            p = fn(lod)
            assert (p.w, p.depth) == (meta['w'], meta['depth']), pid
            errs = check_box(p)
            if errs: errors.append('%s lod%d: %s' % (pid, lod, errs))
            name = 'kit-f-%s-lod%d' % (pid, lod)
            ob = p.to_object(name)
            path = os.path.join(out, name + '.glb')
            K.export_glb(ob, path)
            st = K.glb_stats(path)
            for a in ('COLOR_0', 'TEXCOORD_0', 'NORMAL'):
                if a not in st['attrs']: errors.append('%s lod%d: no %s' % (pid, lod, a))
            if st['tris'] != p.tris(): errors.append('%s lod%d: GLB %d tris, built %d' % (pid, lod, st['tris'], p.tris()))
            if st['tris'] > budget[lod]: errors.append('%s lod%d: %d tris over %d' % (pid, lod, st['tris'], budget[lod]))
            row['tri%d' % lod] = st['tris']; row['budget%d' % lod] = budget[lod]
            row['bounds%d' % lod] = [[round(c, 3) for c in st['min']], [round(c, 3) for c in st['max']]]
            files.append(os.path.relpath(path, K.REPO))
        row['files'] = files
        for k in ('recipe', 'notes', 'pending_id', 'tiers'):
            if k in meta: row[k] = meta[k]
        if meta['truth'] == 'S':
            lo, hi, shapes = vox_spec(pid, meta)
            size, layers = voxelise(shapes, lo, hi)
            n = sum(r.count('#') for rows in layers.values() for r in rows)
            if n == 0: errors.append('%s: no voxels' % pid)
            row['voxels'] = {'origin': list(lo), 'size': list(size), 'cells': n,
                             'layers_note': 'layers[y] = rows over z (from origin z), chars over x (from origin x); # solid',
                             'layers': layers}
            row['walkable'] = walk_tops(size, layers, lo)
        table[pid] = row
        print('%-20s %s tri %4s / %4s / %4s  %g x %g, %g high' % (pid, meta['truth'], row.get('tri0'), row.get('tri1', '-'),
                                                                 row.get('tri2', '-'), meta['w'], meta['depth'], meta['h']))
    if os.path.exists(table_path):   # keep the r2 rows (build_pipes_r2.py writes them) on a full rebuild
        for k, v in json.load(open(table_path)).items():
            if v.get('round') == 'r2' and k not in table: table[k] = v
    json.dump(table, open(table_path, 'w'), indent=1, sort_keys=False)
    print('wrote', os.path.relpath(table_path, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
