"""Build the ASSET-106 package PE pieces (pipe walls, fume ducts, fume hood) and ASSET-105 WP-C's wall duct stacks, in Blender, headless.

  blender -b -t 4 -P art/hardlight/kit/foundry/blender/ducts/build_ducts.py -- --out art/drafts/ASSET-106/meshes/ducts

Specs: art/specs/ASSET-106-foundry-megafactory-kit.md (PE) and art/specs/ASSET-105-foundry-megafactory-gaps.md (WP-C: wall-duct-stack,
wall-duct-header-8). Refs (kinds and scale only, never copied): kr0's art/hardlight/refs/2026-11-24-megafactory-kr0/ 02 (walls of ducts
and stacks inside an enclosed melt hall) and 03 (round extraction ducts and a furnace flue stack at human scale).

Frames
  wall pieces (duct-wall-8, pipe-bundle-8, wall-duct-stack, wall-duct-header-8): the ASSET-081 wall frame: +X along the face, +Y up,
    +Z out of the wall, origin at the lower-left corner on the wall plane, no vertex at z < 0, none past the relief.
  free-standing pieces (fume-duct-8, -elbow, -riser-16, fume-hood-12): origin at the footprint centre on y = 0, +X along the run,
    +Z across (elbow: inlet on -x heading +x, outlet on +z heading +z).
Roles in COLOR_0 and UVs on the F atlas strips only (plated, trim, pipe); no new strip, no material. Hard normals except pipe
barrels and collar bands (smooth). LODs are authored, never decimated. Deterministic: no random.

Exits 1 when a piece leaves its box, a GLB lacks COLOR_0, TEXCOORD_0 or NORMAL, the GLB's triangle count differs from the built one,
a count is over budget, or an S piece's voxels do not cover its mesh. Writes <out>/<id>-lod<n>.glb and ducts-pieces.json.
"""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.dirname(HERE)
sys.path.insert(0, KIT); sys.path.insert(0, os.path.join(KIT, 'pipes')); sys.path.insert(0, HERE)
import kit_common as K
from kit_common import Piece
import build_pipes as B                       # read-only: station, sweep, cap, box, beam, voxelise, walk_tops
from build_pipes import box, beam, sweep, cap, station, voxelise, walk_tops

TABLE = os.path.join(HERE, 'ducts-pieces.json')
SHEET = 'ducts-sheet.png'
TITLE = 'ASSET-106 PE + ASSET-105 WP-C: pipe walls, fume ducts, fume hood (Blender, review)'
PAL = ('#7c7f8c', '#5c6074', '#ffa940', '#22232e')    # works palette preview: duct grey mass, gunmetal trim, amber, recess
REG = {}
UP, X = (0.0, 1.0, 0.0), (1.0, 0.0, 0.0)


def reg(pid, **meta):
    def f(fn):
        REG[pid] = dict(fn=fn, **meta)
        return fn
    return f


# ---------------------------------------------------------------- helpers
def vcollar(p, cx, cz, y0, y1, r, dr, sides, grp, top=True, min_nz=-0.5):
    """A collar round a vertical wall pipe: smooth band y0..y1 plus the upward annulus (the underside faces down: nobody sees it)."""
    p.pipe('y', cx, cz, y0, y1, r + dr, 'trim', 'trim', sides, min_nz, group=grp)
    if not top: return
    for i in range(sides):
        a0 = 2 * math.pi * i / sides; a1 = 2 * math.pi * (i + 1) / sides
        if math.sin((a0 + a1) / 2) < min_nz: continue
        P = lambda a, rr: (cx + math.cos(a) * rr, y1, cz + math.sin(a) * rr)
        p.face([P(a0, r), P(a0, r + dr), P(a1, r + dr), P(a1, r)], 'trim', 'trim', hint=(0, 1, 0))


def hcollar(p, yc, zc, x0, x1, r, dr, sides, ann=('L', 'R'), min_nz=-0.5):
    """A collar round a wall pipe running along x: smooth band x0..x1 plus the end annuli named in ann ('L' at x0 facing -x, 'R' at x1)."""
    p.pipe('x', yc, zc, x0, x1, r + dr, 'trim', 'trim', sides, min_nz, group='hc%.3f_%.3f_%.3f' % (x0, yc, zc))
    for key, t, sgn in (('L', x0, -1), ('R', x1, 1)):
        if key not in ann: continue
        for i in range(sides):
            a0 = 2 * math.pi * i / sides; a1 = 2 * math.pi * (i + 1) / sides
            if math.sin((a0 + a1) / 2) < min_nz: continue
            P = lambda a, rr: (t, yc + math.cos(a) * rr, zc + math.sin(a) * rr)
            p.face([P(a0, r), P(a0, r + dr), P(a1, r + dr), P(a1, r)], 'trim', 'trim', hint=(sgn, 0, 0))


BAND = ('trim', 'trim', True, 'around', 1)
ANN = ('trim', 'trim', False, 'around', 1)
BAR = ('mass', 'plated', True, 'along', 2)


def run_stations(c0, T, ref, L, r, rf, fw, collars=(), cw=0.3, rc=None, flange=(True, True), ann=True, low_ann=True):
    """Stations of a straight duct from c0 along T, length L: half flanges (rf, width fw) at the ends, collars (rc, width cw) at the
    t positions in `collars`. Returns (stations, segs)."""
    rc = rc or rf
    A = ANN if ann else None
    LA = ANN if (ann and low_ann) else None      # a vertical collar's lower step faces down: low_ann=False drops it
    st, sg = [], []
    def add(t, rr, seg):
        st.append(station((c0[0] + T[0] * t, c0[1] + T[1] * t, c0[2] + T[2] * t), T, ref, rr, t)); sg.append(seg)
    if flange[0]:
        add(0.0, rf, None); add(fw, rf, BAND); add(fw, r, A)
    else:
        add(0.0, r, None)
    for t in collars:
        add(t - cw / 2, r, BAR); add(t - cw / 2, rc, LA); add(t + cw / 2, rc, BAND); add(t + cw / 2, r, A)
    if flange[1]:
        add(L - fw, r, BAR); add(L - fw, rf, A); add(L, rf, BAND)
    else:
        add(L, r, BAR)
    return st, sg[1:]


def poly_prism(p, poly, y0, y1, role, strip):
    """A vertical prism over a (possibly concave) CCW polygon [(x, z), ...]; side faces hard, one n-gon top."""
    n = len(poly)
    for i in range(n):
        (xa, za), (xb, zb) = poly[i], poly[(i + 1) % n]
        p.face([(xa, y0, za), (xb, y0, zb), (xb, y1, zb), (xa, y1, za)], role, strip, hint=((zb - za), 0.0, -(xb - xa)))
    p.face([(x, y1, z) for x, z in poly], role, strip, hint=(0, 1, 0), axes=(0, 2))


def check_box(p, bx):
    x0, x1, y0, y1, z0, z1 = bx
    e = 1e-4
    for f in p.faces:
        for x, y, z in f['pts']:
            if not (x0 - e <= x <= x1 + e and y0 - e <= y <= y1 + e and z0 - e <= z <= z1 + e):
                return ['vertex %s outside box %s' % (tuple(round(c, 3) for c in (x, y, z)), bx)]
    return []


def wall_piece(pid, w, h, relief):
    return Piece(pid, w, h, relief, 'duct')


def free_piece(pid, w, h, d):
    return Piece(pid, w, h, 0, 'duct', roof=True, depth=d)


# ================================================================ duct-wall-8 (S)
DW_PIPES = [(1.05, 0.90, (4.0, 12.0)), (3.10, 0.50, (8.0,)), (5.10, 1.00, (4.0, 12.0)), (7.20, 0.65, (8.0,))]   # x, radius, collar y
DW_HEADERS = (5.0, 11.0)
DW_HR, DW_HZ = 0.45, 2.5


@reg('duct-wall-8', frame='wall', w=8, h=16, relief=3, truth='S', budget=(500, 176, 36), lods=[0, 1, 2],
     box=(0, 8, 0, 16, 0, 3), size='8 x 16, relief 3',
     recipe='mass duct grey (four vertical barrels on the plated strip), trim gunmetal (collars, two cross headers on the pipe strip)',
     notes='Four vertical pipes (bores 1.8, 1.0, 2.0, 1.3 m) 0.15 m off the wall, 0.3 m collars at y 4 and 12 on the fat pipes and at y 8 on the '
           'slim ones, half collars at y 0 and 16 so stacked tiles close into full collars, and two 0.9 m cross headers (y 5 and 11) in front, '
           'run to both x edges. Tiles side by side (no collar within 0.03 m of x 0 or 8) and stacked (pipes run flush to y 0 and 16). '
           'Inside or outside a hall face; keep 0.5 m clear of a catwalk. Ref 02, the walls of ducts on the left.')
def duct_wall(lod):
    p = wall_piece('duct-wall-8', 8, 16, 3)
    sides = (12, 8, 4)[lod]; cs = 8
    for i, (x, r, cys) in enumerate(DW_PIPES):
        zc = r + 0.15
        p.pipe('y', x, zc, 0.0, 16.0, r, 'mass', 'plated', sides, -0.5, group='v%d' % i)
        if lod == 0:
            for y in cys: vcollar(p, x, zc, y - 0.15, y + 0.15, r, 0.12, cs, 'c%d_%g' % (i, y))
            vcollar(p, x, zc, 0.0, 0.15, r, 0.12, cs, 'e%d_0' % i)                      # tile joint: this half plus the next tile's half
            vcollar(p, x, zc, 15.85, 16.0, r, 0.12, cs, 'e%d_16' % i, top=False)
        elif lod == 1:
            vcollar(p, x, zc, cys[0] - 0.15, cys[0] + 0.15, r, 0.12, 6, 'c%d_%g' % (i, cys[0]), top=False)
    for j, y in enumerate(DW_HEADERS):
        p.pipe('x', y, DW_HZ, 0.0, 8.0, DW_HR, 'trim', 'pipe', sides if lod < 2 else 4, -0.5, group='h%d' % j)
        if lod == 0: hcollar(p, y, DW_HZ, 3.85, 4.15, DW_HR, 0.05, 8, ann=())
    return p


# ================================================================ wall-duct-stack (D, ASSET-105 WP-C)
WS_X = (0.7, 2.0, 3.3)


@reg('wall-duct-stack', frame='wall', w=4, h=24, relief=3, truth='D', budget=(400, 110, 24), lods=[0, 1, 2],
     box=(0, 4, 0, 24, 0, 3), size='4 x 24, relief 3',
     recipe='mass duct grey (three vertical ducts, header on the plated strip), trim gunmetal (collars, wall brackets)',
     notes='Three 1.0 m ducts (x 0.7, 2.0, 3.3) rise 1.1 m off the wall on two bracket bars into a 1.8 m header at y 22 to 23.8: a T junction '
           'with a saddle collar on each duct, not a swept elbow (three elbows read as one header at the camera). The header runs to both x '
           'edges, so stacks side by side share one header line; wall-duct-header-8 continues it. ASSET-105 WP-C id, built as its own piece '
           'because duct-wall-8 is a different form (four mixed pipes, 8 x 16).')
def wall_stack(lod):
    p = wall_piece('wall-duct-stack', 4, 24, 3)
    sides = (12, 8, 4)[lod]
    r, zc, hr, hy, hz = 0.5, 1.6, 0.9, 22.9, 1.6
    for i, x in enumerate(WS_X):
        p.pipe('y', x, zc, 0.0, hy - 0.5, r, 'mass', 'plated', sides, -0.5, group='v%d' % i)
        if lod == 0:
            for y in (8.0, 15.0): vcollar(p, x, zc, y - 0.15, y + 0.15, r, 0.12, 8, 'c%d_%g' % (i, y))
            vcollar(p, x, zc, 21.2, 21.6, r, 0.14, 8, 'j%d' % i)                     # saddle collar where the duct meets the header
        elif lod == 1:
            vcollar(p, x, zc, 21.2, 21.6, r, 0.14, 6, 'j%d' % i, top=False)
    p.pipe('x', hy, hz, 0.0, 4.0, hr, 'mass', 'plated', sides, -0.5, group='hd')
    if lod == 0:
        hcollar(p, hy, hz, 0.0, 0.12, hr, 0.12, 8, ann=('R',)); hcollar(p, hy, hz, 3.88, 4.0, hr, 0.12, 8, ann=('L',))
        for y in (7.5, 14.5):                                                       # bracket bars wall to ducts, one under each collar line
            box(p, 0.1, 3.9, y - 0.2, y + 0.05, 0.0, 1.1, 'trim', 'trim', faces='FTLR')
    elif lod == 1:
        box(p, 0.1, 3.9, 11.5, 11.75, 0.0, 1.1, 'trim', 'trim', faces='FT')
    return p


# ================================================================ wall-duct-header-8 (S, ASSET-105 WP-C)
@reg('wall-duct-header-8', frame='wall', w=8, h=2.5, relief=2.5, truth='S', budget=(140, 30), lods=[0, 1],
     box=(0, 8, 0, 2.5, 0, 2.5), size='8 x 2.5, relief 2.5',
     recipe='mass duct grey (barrel on the plated strip), trim gunmetal (collars, two wall brackets)',
     notes='A 2.2 m horizontal duct, axis y 1.25 and 1.25 m off the wall plane, brackets at x 2 and 6, a collar at x 4 and half collars at both ends '
           'so tiles close into full collars. Runs end to end along a wall at 20 to 28 m up (ASSET-105). To continue wall-duct-stack\'s header '
           'place it with its axis on y 22.9 (origin y 21.65).')
def wall_header(lod):
    p = wall_piece('wall-duct-header-8', 8, 2.5, 2.5)
    r, yc, zc = 1.1, 1.25, 1.25
    p.pipe('x', yc, zc, 0.0, 8.0, r, 'mass', 'plated', 12 if lod == 0 else 8, -0.5, group='hd')
    if lod == 0:
        hcollar(p, yc, zc, 3.85, 4.15, r, 0.1, 8)
        hcollar(p, yc, zc, 0.0, 0.1, r, 0.1, 8, ann=('R',)); hcollar(p, yc, zc, 7.9, 8.0, r, 0.1, 8, ann=('L',))
        for x in (2.0, 6.0): box(p, x - 0.15, x + 0.15, 0.4, 2.0, 0.0, 0.5, 'trim', 'trim', faces='FL')
    return p


# ================================================================ pipe-bundle-8 (-)
PB_LINES = [(0.32, 0.53, 0.33), (0.97, 0.53, 0.33), (1.62, 0.53, 0.33), (0.645, 1.10, 0.33), (1.295, 1.10, 0.33), (0.97, 1.62, 0.33)]   # z, y, r


@reg('pipe-bundle-8', frame='wall', w=8, h=2, relief=2, truth='-', budget=(300, 90, 24), lods=[0, 1, 2],
     box=(0, 8, 0, 2, 0, 2), size='8 x 2, relief 2',
     recipe='trim gunmetal (six lines on the pipe strip, shelf and collars on the trim strip)',
     notes='Six 0.66 m lines in a 3 + 2 + 1 stack on a 0.2 m bracket shelf. The spec asks 0.6 to 1.2 m bores: six lines only fit its 2 x 2 m box at '
           '0.66 m, so the bundle reads as many small lines against the duct wall\'s fat ones. A collar band at x 4 on every line. Straight run, '
           'no bend (none specced); tiles end to end along x for wall runs and rack tops. Lines end open: the next tile closes them.')
def bundle(lod):
    p = wall_piece('pipe-bundle-8', 8, 2, 2)
    box(p, 0, 8, 0.0, 0.2, 0.0, 2.0, 'trim', 'trim', faces='FT' if lod < 2 else 'F')
    sides = (8, 6, 4)[lod]
    lines = PB_LINES if lod < 2 else PB_LINES[:3]
    for i, (z, y, r) in enumerate(lines):
        p.pipe('x', y, z, 0.0, 8.0, r, 'trim', 'pipe', sides, -0.45 if lod else -0.5, group='l%d' % i)
        if lod == 0: hcollar(p, y, z, 3.9, 4.1, r, 0.05, 8, ann=('R',))
    if lod == 1:
        for x in (2.0, 6.0): box(p, x - 0.1, x + 0.1, 0.2, 1.6, 0.0, 0.3, 'trim', 'trim', faces='F')
    if lod == 2:
        box(p, 0, 8, 0.2, 2.0, 0.0, 0.1, 'trim', 'pipe', faces='F')
    return p


# ================================================================ fume-duct-8, elbow, riser, hood (free-standing, '-')
R_D, R_F, FW = 1.5, 1.6, 0.15       # barrel, flange, half-flange width: 3.2 m over the flanges


@reg('fume-duct-8', frame='free', w=8, h=3.2, depth=3.2, truth='-', budget=(220, 72, 16), lods=[0, 1, 2],
     box=(-4, 4, 0, 3.2, -1.6, 1.6), size='8 x 3.2, 3.2 high',
     recipe='mass duct grey (3.0 m barrel on the plated strip), trim gunmetal (half flanges, seam band, two saddles), glass the dark bore at the ends',
     notes='3 m round extraction duct along x (x -4 to 4), axis y 1.6, half flanges 0.15 m at both ends (two neighbours make a 0.3 m flange), a '
           'seam band at x 0 and two saddle blocks at x +-2 under the barrel (the hangers: the 3.2 m box holds no room above). Hang it at any '
           'height by placing it at y; the saddles then read as cradles on a rack or girder.')
def fume_duct(lod):
    p = free_piece('fume-duct-8', 8, 3.2, 3.2)
    if lod == 2:
        box(p, -4, 4, 0.1, 3.1, -1.5, 1.5, 'mass', 'plated', faces='FKTLR')
        return p
    sides = (10, 8)[lod]
    st, sg = run_stations((-4.0, 1.6, 0.0), X, UP, 8.0, R_D, R_F, FW, collars=(4.0,) if lod == 0 else (), cw=0.24, rc=1.58, ann=(lod == 0))
    sweep(p, st, sides, sg)
    cap(p, st[0], sides, -1); cap(p, st[-1], sides, 1)
    if lod == 0:
        for x in (-2.0, 2.0): box(p, x - 0.4, x + 0.4, 0.0, 0.4, -0.9, 0.9, 'trim', 'trim', faces='FKLR')
    return p


def elbow_path(R=1.85, n=4):
    """(centre, tangent, s) points: the inlet stub on -x, n arc segments (centre at (-1.85, R) in x-z), the outlet stub to z = 2."""
    C = (-2.0 + FW, R)
    pts = [((-2.0, 1.6, 0.0), (1.0, 0.0, 0.0), 0.0)]
    for i in range(n + 1):
        phi = math.pi / 2 * i / n
        pts.append(((C[0] + R * math.sin(phi), 1.6, C[1] - R * math.cos(phi)), (math.cos(phi), 0.0, math.sin(phi)), FW + R * phi))
    pts.append(((0.0, 1.6, 2.0), (0.0, 0.0, 1.0), 2 * FW + R * math.pi / 2))
    return pts


@reg('fume-duct-elbow', frame='free', w=4, h=3.2, depth=4, truth='-', budget=(220, 60, 16), lods=[0, 1, 2],
     box=(-2, 2, 0, 3.2, -2, 2), size='4 x 4, 3.2 high',
     recipe='mass duct grey (3.0 m barrel on the plated strip), trim gunmetal (half flanges), glass the dark bore at the ends',
     notes='90 degree turn, centreline radius 1.85 plus 0.15 m flange stubs. Inlet on the -x face at z 0 heading +x, outlet on the +z face at x 0 '
           'heading +z, axis y 1.6: it joins fume-duct-8 (turned or not) with no gap. Mirror (scale z -1) for the other hand. LOD1 stops 0.15 m '
           'short of the ports (no flange stubs); LOD2 is a squared L block.')
def fume_elbow(lod):
    p = free_piece('fume-duct-elbow', 4, 3.2, 4)
    if lod == 2:
        poly = [(-2.0, -1.5), (1.5, -1.5), (1.5, 2.0), (-1.5, 2.0), (-1.5, 1.5), (-2.0, 1.5)]
        poly_prism(p, poly, 0.1, 3.1, 'mass', 'plated')
        return p
    n = (4, 3)[lod]; sides = (12, 8)[lod]
    pts = elbow_path(n=n)
    S = lambda k, r: station(pts[k][0], pts[k][1], UP, r, pts[k][2])
    m = len(pts)
    if lod == 0:
        st = [S(0, R_F), S(1, R_F), S(1, R_D)] + [S(k, R_D) for k in range(2, m - 1)] + [S(m - 2, R_F), S(m - 1, R_F)]
        sg = [BAND, ANN] + [BAR] * (m - 3) + [ANN, BAND]
    else:
        st = [S(k, R_D) for k in range(1, m - 1)]
        sg = [BAR] * (len(st) - 1)
    sweep(p, st, sides, sg)
    cap(p, st[0], sides, -1); cap(p, st[-1], sides, 1)
    return p


@reg('fume-duct-riser-16', frame='free', w=3.2, h=16, depth=3.2, truth='-', budget=(220, 66, 16), lods=[0, 1, 2],
     box=(-1.6, 1.6, 0, 16, -1.6, 1.6), size='3.2 x 16, 3.2 deep',
     recipe='mass duct grey (3.0 m barrel on the plated strip), trim gunmetal (half flanges, two collars), glass the dark bore at the ends',
     notes='Vertical 3 m duct from y 0 to 16, half flanges at both ends, collars at y 5 and 11 (octagonal, so the budget holds). Stands on the floor, on a fume-duct-elbow turned '
           'on end, or on a hood neck (its base flange matches fume-hood-12\'s neck). Stacks end to end into a taller riser to the roof.')
def fume_riser(lod):
    p = free_piece('fume-duct-riser-16', 3.2, 16, 3.2)
    if lod == 2:
        box(p, -1.5, 1.5, 0.0, 16.0, -1.5, 1.5, 'mass', 'plated', faces='FKTLR')
        return p
    sides = 8
    st, sg = run_stations((0.0, 0.0, 0.0), UP, X, 16.0, R_D, R_F, FW, collars=(5.0, 11.0) if lod == 0 else (), cw=0.3, rc=R_F,
                          ann=(lod == 0), low_ann=False)
    sweep(p, st, sides, sg)
    cap(p, st[0], sides, -1); cap(p, st[-1], sides, 1)
    return p


@reg('fume-hood-12', frame='free', w=12, h=6, depth=12, truth='-', budget=(400, 120, 30), lods=[0, 1, 2],
     box=(-6, 6, 0, 6, -6, 6), size='12 x 12, 6 high',
     recipe='mass duct grey (skirt, sloped canopy, neck on the plated strip), trim gunmetal (lip, corner ribs, belt, hatch, flange), glass the dark recess under the canopy',
     notes='Square canopy over a furnace shell: a 0.8 m skirt at +-6, four slopes rising to a 3.6 m top plate at y 4.4, a round 3 m neck (axis x 0, z 0) '
           'to y 6 with a half flange that meets fume-duct-riser-16\'s base flange. Four corner ribs, a belt course, one hatch on +z. The underside is '
           'a dark panel at y 0.8, so the hood reads as a canopy from the gameplay camera above. Hang it 8 m or more above the shell it serves.')
def fume_hood(lod):
    p = free_piece('fume-hood-12', 12, 6, 12)
    H, S0, S1, YS, YT = 6.0, 5.8, 1.8, 0.8, 4.4         # top of neck, half widths at skirt and top plate, skirt top, top plate height
    sides4 = ((1, 0), (-1, 0), (0, 1), (0, -1))

    def face(sx, sz, y0, y1, h0, h1):
        """A skirt (h0 = h1) or sloped face of the frustum on side (sx, sz)."""
        if sz: a = [(-h0, y0, sz * h0), (h0, y0, sz * h0), (h1, y1, sz * h1), (-h1, y1, sz * h1)]
        else:  a = [(sx * h0, y0, -h0), (sx * h0, y0, h0), (sx * h1, y1, h1), (sx * h1, y1, -h1)]
        p.face(a, 'mass', 'plated', hint=(sx * (y1 - y0), h0 - h1, sz * (y1 - y0)) if h0 != h1 else (sx, 0.0, sz))

    for sx, sz in sides4:
        face(sx, sz, 0.0, YS, S0, S0)
        face(sx, sz, YS, YT, S0, S1)
    p.face([(-S1, YT, -S1), (-S1, YT, S1), (S1, YT, S1), (S1, YT, -S1)], 'mass', 'plated', hint=(0, 1, 0))
    p.face([(-S0, YS, -S0), (S0, YS, -S0), (S0, YS, S0), (-S0, YS, S0)], 'glass', 'plated', hint=(0, -1, 0))
    nsides = (12, 8, 4)[lod]
    st, sg = run_stations((0.0, YT, 0.0), UP, X, H - YT, R_D, R_F, FW, flange=(False, lod < 2), ann=(lod == 0))
    sweep(p, st, nsides, sg)
    cap(p, st[-1], nsides, 1)
    if lod == 0:
        for sx, sz in ((1, 1), (1, -1), (-1, 1), (-1, -1)):                                  # corner ribs along the slope arrises
            a = (sx * (S0 - 0.1), YS, sz * (S0 - 0.1)); b = (sx * (S1 - 0.1), YT, sz * (S1 - 0.1))
            beam(p, a, b, 0.4, 'trim', 'trim', caps=(True, False))
        yb = 2.6; hb = S0 + (S1 - S0) * (yb - YS) / (YT - YS)                                 # belt course round the slope
        box(p, -hb - 0.1, hb + 0.1, yb - 0.15, yb + 0.15, hb - 0.05, hb + 0.15, 'trim', 'trim', faces='F')
        box(p, -hb - 0.1, hb + 0.1, yb - 0.15, yb + 0.15, -hb - 0.15, -hb + 0.05, 'trim', 'trim', faces='K')
        box(p, hb - 0.05, hb + 0.15, yb - 0.15, yb + 0.15, -hb - 0.1, hb + 0.1, 'trim', 'trim', faces='R')
        box(p, -hb - 0.15, -hb + 0.05, yb - 0.15, yb + 0.15, -hb - 0.1, hb + 0.1, 'trim', 'trim', faces='L')
        e = S0 + 0.15                                                                       # lip on the skirt foot
        box(p, -e, e, 0.0, 0.3, S0 - 0.05, e, 'trim', 'trim', faces='F')
        box(p, -e, e, 0.0, 0.3, -e, -S0 + 0.05, 'trim', 'trim', faces='K')
        box(p, S0 - 0.05, e, 0.0, 0.3, -e, e, 'trim', 'trim', faces='R')
        box(p, -e, -S0 + 0.05, 0.0, 0.3, -e, e, 'trim', 'trim', faces='L')
        hb2 = S0 + (S1 - S0) * (3.2 - YS) / (YT - YS)                                        # access hatch on the +z slope
        box(p, -0.9, 0.9, 2.7, 3.7, hb2 - 0.1, hb2 + 0.25, 'trim', 'plated', faces='FTLR')
    return p


# ---------------------------------------------------------------- voxels (S pieces, wall frame, local metres from the lower-left on the wall)
def vox_spec(pid):
    if pid == 'duct-wall-8':
        sh = [('seg', (x, 0.0, r + 0.15), (x, 16.0, r + 0.15), r + 0.12) for x, r, _ in DW_PIPES]
        sh += [('seg', (0.0, y, DW_HZ), (8.0, y, DW_HZ), DW_HR) for y in DW_HEADERS]
        return (0, 0, 0), (8, 16, 3), sh
    if pid == 'wall-duct-header-8':
        return (0, 0, 0), (8, 3, 3), [('seg', (0.0, 1.25, 1.25), (8.0, 1.25, 1.25), 1.2)]
    return None


# Close every opening a camera can see (hall/seal_common.py, shared by the three ASSET-106 packages), so no back face shows from outside.
sys.path.insert(0, os.path.join(os.path.dirname(HERE), 'hall'))
import seal_common as SEAL
for _pid, _m in REG.items():
    _m['fn'] = SEAL.sealed(_m['fn'], _pid)


def build(pid, lod):
    B._G[0] = 0
    return REG[pid]['fn'](lod)


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = os.path.abspath(argv[argv.index('--out') + 1]) if '--out' in argv else os.path.join(K.REPO, 'art', 'drafts', 'ASSET-106', 'meshes', 'ducts')
    table, errors = {}, []
    K.clear_scene()
    for pid, m in REG.items():
        row = {'asset': 'ASSET-105' if pid in ('wall-duct-stack', 'wall-duct-header-8') else 'ASSET-106', 'kind': 'ducts', 'truth': m['truth'],
               'w': m['w'], 'h': m['h'],
               'frame': ('wall: +x along the face, +y up, +z out of the wall; origin at the lower-left corner on the wall plane'
                         if m['frame'] == 'wall' else 'free-standing: origin at the footprint centre on y 0, +x along the run, +z across'),
               'box': list(m['box']), 'atlas': 'foundry-kit-f-trim.jpg', 'dir': 'FoundryKit/Ducts', 'round': 'r1', 'status': 'review'}
        if m['frame'] == 'wall': row['relief'] = m['relief']
        else: row['depth'] = m['depth']
        files = []
        for lod in m['lods']:
            p = build(pid, lod)
            errs = check_box(p, m['box'])
            if errs: errors.append('%s lod%d: %s' % (pid, lod, errs))
            name = '%s-lod%d' % (pid, lod)
            ob = p.to_object(name)
            path = os.path.join(out, name + '.glb')
            K.export_glb(ob, path)
            st = K.glb_stats(path)
            for a in ('COLOR_0', 'TEXCOORD_0', 'NORMAL'):
                if a not in st['attrs']: errors.append('%s lod%d: no %s' % (pid, lod, a))
            if st['tris'] != p.tris(): errors.append('%s lod%d: GLB %d tris, built %d' % (pid, lod, st['tris'], p.tris()))
            if st['tris'] > m['budget'][lod]: errors.append('%s lod%d: %d tris over %d' % (pid, lod, st['tris'], m['budget'][lod]))
            row['tri%d' % lod] = st['tris']; row['budget%d' % lod] = m['budget'][lod]
            row['bounds%d' % lod] = [[round(c, 3) for c in st['min']], [round(c, 3) for c in st['max']]]
            files.append(os.path.relpath(path, K.REPO))
            if lod == 0:
                allp = [v for f in p.faces for v in f['pts']]
                mesh_min = [min(v[i] for v in allp) for i in range(3)]; mesh_max = [max(v[i] for v in allp) for i in range(3)]
        row['files'] = files
        row['recipe'] = m['recipe']; row['notes'] = m['notes']
        vs = vox_spec(pid) if m['truth'] == 'S' else None
        if vs:
            lo, hi, shapes = vs
            size, layers = voxelise(shapes, lo, hi)
            n = sum(r.count('#') for rows in layers.values() for r in rows)
            if n == 0: errors.append('%s: no voxels' % pid)
            for i in range(3):          # the mesh stays inside its voxel box (within 1 m)
                if lo[i] - mesh_min[i] > 1.0 or mesh_max[i] - hi[i] > 1.0: errors.append('%s: voxels do not cover the mesh on axis %d' % (pid, i))
            row['voxels'] = {'origin': list(lo), 'size': list(size), 'cells': n,
                             'layers_note': 'layers[y] = rows over z (from origin z), chars over x (from origin x); # solid', 'layers': layers}
            row['walkable'] = walk_tops(size, layers, lo)
        table[pid] = row
        print('%-20s %s tri %4s / %4s / %4s  %s' % (pid, m['truth'], row.get('tri0'), row.get('tri1', '-'), row.get('tri2', '-'), m['size']))
    json.dump(table, open(TABLE, 'w'), indent=1)
    print('wrote', os.path.relpath(TABLE, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
