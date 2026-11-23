"""Build the Foundry conveyor set (ASSET-096, swarm package P3) in Blender, headless.

  blender -b -P art/hardlight/kit/foundry/blender/conveyor/build_conveyor.py [-- --only conveyor-gallery] [--out DIR]

Pieces (design/plans/2026-11-22-foundry-industrial-floor.md section 3, row P3):
  conveyor-gallery  4 m module of an open conveyor gallery, the conveyor-bridge section (4 x 4; ASSET-085), belt, inner
                    walkway with a handrail, flat roof as the walk
  conveyor-trestle  lattice A-frame bent, 2 x 6, 16 high (scale Y by h / 16 for 12 to 16); the gallery sits on its head
  transfer-tower    10 x 10 x 24: four legs with lattice, switchback stairs inside, a house 14 to 24 with two gallery
                    openings (y 16 to 20, z 3 to 7), a hopper chute under the house
  conveyor-stair    a 4 m rise flight with a top landing, 6 x 2
  hopper            6 x 6 x 8 bin on four braced legs, funnel and outlet gate

Frame (the ASSET-085 landmark frame, kit_common roof frame): metres, +X = world +x, +Z = world +z, +Y up; origin at the
footprint's lower-left (min x, min z) on the ground (the gallery: on its underside, as conveyor-bridge). Roles (COLOR_0)
and F atlas strips only (no new strip). Hard normals. Authored LODs, not decimation. Deterministic: no random.

Writes
  art/drafts/ASSET-096/meshes/kit-f-<id>-lod<n>.glb
  art/hardlight/kit/foundry/blender/conveyor/conveyor-pieces.json
Exit 1 on: a vertex outside the piece box, a GLB without COLOR_0, TEXCOORD_0 or NORMAL, a GLB triangle count that
differs from the built one, or a count over budget.
"""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
import kit_common as K
from kit_common import Piece

PIECES = {}


def piece(pid, budget, **meta):
    def reg(fn):
        PIECES[pid] = (fn, budget, meta)
        return fn
    return reg


# ---------------------------------------------------------------- shapes (own copies; kit_common stays read-only)
def beam(p, a, b, t, role, strip, caps=(False, False), tw=None):
    """A square bar (t x tw) from a to b."""
    tw = tw or t
    d = K._norm(K._sub(b, a))
    up = (0.0, 1.0, 0.0) if abs(d[1]) < 0.95 else (1.0, 0.0, 0.0)
    s = K._norm(K._cross(d, up)); w = K._cross(s, d)
    def off(p0, i, j): return tuple(p0[k] + s[k] * i * t / 2 + w[k] * j * tw / 2 for k in range(3))
    corners = [(1, 1), (-1, 1), (-1, -1), (1, -1)]
    for k in range(4):
        (i0, j0), (i1, j1) = corners[k], corners[(k + 1) % 4]
        hint = tuple(s[m] * (i0 + i1) + w[m] * (j0 + j1) for m in range(3))
        p.face([off(a, i0, j0), off(a, i1, j1), off(b, i1, j1), off(b, i0, j0)], role, strip, hint=hint)
    if caps[0]: p.face([off(a, i, j) for i, j in corners], role, strip, hint=tuple(-c for c in d))
    if caps[1]: p.face([off(b, i, j) for i, j in corners], role, strip, hint=d)


def prism(p, poly, y0, y1, role, strip, top=True, bottom=False, top_role=None, top_strip=None):
    cx = sum(q[0] for q in poly) / len(poly); cz = sum(q[1] for q in poly) / len(poly)
    for i in range(len(poly)):
        (xa, za), (xb, zb) = poly[i], poly[(i + 1) % len(poly)]
        p.face([(xa, y0, za), (xb, y0, zb), (xb, y1, zb), (xa, y1, za)], role, strip, hint=((xa + xb) / 2 - cx, 0.0, (za + zb) / 2 - cz))
    if top: p.face([(x, y1, z) for x, z in poly], top_role or role, top_strip or strip, hint=(0, 1, 0), axes=(0, 2))
    if bottom: p.face([(x, y0, z) for x, z in poly], role, strip, hint=(0, -1, 0), axes=(0, 2))


def crect(x0, x1, z0, z1, c):
    if c <= 0: return [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
    return [(x0 + c, z0), (x1 - c, z0), (x1, z0 + c), (x1, z1 - c), (x1 - c, z1), (x0 + c, z1), (x0, z1 - c), (x0, z0 + c)]


def cbox(p, x0, x1, y0, y1, z0, z1, c, role, strip, **kw):
    prism(p, crect(x0, x1, z0, z1, c), y0, y1, role, strip, **kw)


def vrect(p, side, c, a0, a1, y0, y1, role, strip):
    """A vertical quad on the plane x = c (side 'x-' / 'x+', a runs along z) or z = c ('z-' / 'z+', a along x)."""
    if side[0] == 'x':
        pts = [(c, y0, a0), (c, y0, a1), (c, y1, a1), (c, y1, a0)]; hint = (1 if side[1] == '+' else -1, 0, 0)
    else:
        pts = [(a0, y0, c), (a1, y0, c), (a1, y1, c), (a0, y1, c)]; hint = (0, 0, 1 if side[1] == '+' else -1)
    p.face(pts, role, strip, hint=hint)


def hrect(p, x0, x1, z0, z1, y, up, role, strip):
    p.face([(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)], role, strip, hint=(0, 1 if up else -1, 0), axes=(0, 2))


def frustum(p, cx, cz, h0, y0, h1, y1, role, strip):
    """Four sloped faces of a square frustum, half widths h0 at y0 and h1 at y1 (a funnel when h0 > h1 going down)."""
    c = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    for i in range(4):
        (ax, az), (bx, bz) = c[i], c[(i + 1) % 4]
        pts = [(cx + ax * h0, y0, cz + az * h0), (cx + bx * h0, y0, cz + bz * h0), (cx + bx * h1, y1, cz + bz * h1), (cx + ax * h1, y1, cz + az * h1)]
        mx, mz = (ax + bx) / 2, (az + bz) / 2
        ny = (h0 - h1) / ((y1 - y0) or 1.0)          # funnel (h0 > h1, y0 > y1): faces lean down and out
        p.face(pts, role, strip, hint=(mx, -ny if y0 > y1 else ny, mz))


def lattice_panel(p, a, b, y0, y1, t, role, strip, x_brace=True):
    """Bracing between two vertical legs at points a, b (x, z): a strut at y0 and an X (or one diagonal)."""
    beam(p, (a[0], y0, a[1]), (b[0], y0, b[1]), t, role, strip)
    beam(p, (a[0], y0, a[1]), (b[0], y1, b[1]), t * 0.8, role, strip)
    if x_brace: beam(p, (b[0], y0, b[1]), (a[0], y1, a[1]), t * 0.8, role, strip)


def stair_flight(p, xa, xb, ya, yb, z0, z1, n, lod=0, rails=(True, True)):
    """A steel flight from (xa, ya) to (xb, yb) along x (xb < xa runs the other way), width z0..z1, n risers.
    Treads and risers (trim, plated), stringer plates with the step triangles (trim), soffit (mass), handrails."""
    sg = 1.0 if xb > xa else -1.0
    run, rise = abs(xb - xa), yb - ya
    dx, r = run / n, rise / n
    dep = 0.35; foot = xa + sg * dep * run / rise          # the stringer's foot lands on the floor at ya
    if lod == 0:
        for i in range(n):
            xi, xj = xa + sg * dx * i, xa + sg * dx * (i + 1); yt = ya + r * (i + 1)
            p.face([(xi, yt, z0), (xj, yt, z0), (xj, yt, z1), (xi, yt, z1)], 'trim', 'plated', hint=(0, 1, 0), axes=(0, 2))
            p.face([(xi, yt - r, z0), (xi, yt - r, z1), (xi, yt, z1), (xi, yt, z0)], 'trim', 'plated', hint=(-sg, 0, 0))
            for z, hz in ((z0, -1), (z1, 1)):
                p.face([(xi, yt - r, z), (xi, yt, z), (xj, yt, z)], 'trim', 'trim', hint=(0, 0, hz))
    else:
        p.face([(xa, ya, z0), (xb, yb, z0), (xb, yb, z1), (xa, ya, z1)], 'trim', 'plated', hint=(-sg * rise, run, 0))
    for z, hz in ((z0, -1), (z1, 1)):
        p.face([(xa, ya, z), (xb, yb, z), (xb, yb - dep, z), (foot, ya, z)], 'trim', 'trim', hint=(0, 0, hz))
    p.face([(foot, ya, z0), (xb, yb - dep, z0), (xb, yb - dep, z1), (foot, ya, z1)], 'mass', 'plated', hint=(sg * rise, -run, 0))
    for k, z in enumerate((z0 + 0.07, z1 - 0.07)):
        if not rails[k]: continue
        e = 0.1 / run                                                                            # keep the bars 0.1 m inside the flight's ends
        beam(p, (xa + sg * 0.1, ya + rise * e + 1.0, z), (xb - sg * 0.1, yb - rise * e + 1.0, z), 0.14, 'trim', 'trim')   # handrail, 1 m over the nosings
        if lod == 0:
            for t in (e, 0.5, 1.0 - e):
                x = xa + (xb - xa) * t; y = ya + rise * t
                beam(p, (x, y, z), (x, y + 1.0, z), 0.14, 'trim', 'trim')


def landing(p, x0, x1, z0, z1, y, rails='', t=0.25):
    """A grating landing (trim, plated) on a mass edge, handrail along the sides named in rails ('z-', 'z+', 'x-', 'x+')."""
    hrect(p, x0, x1, z0, z1, y, True, 'trim', 'plated')
    hrect(p, x0, x1, z0, z1, y - t, False, 'mass', 'plated')
    vrect(p, 'z-', z0, x0, x1, y - t, y, 'trim', 'trim'); vrect(p, 'z+', z1, x0, x1, y - t, y, 'trim', 'trim')
    vrect(p, 'x-', x0, z0, z1, y - t, y, 'trim', 'trim'); vrect(p, 'x+', x1, z0, z1, y - t, y, 'trim', 'trim')
    for side in rails.split():
        if side[0] == 'z':
            z = (z0 + 0.07) if side == 'z-' else (z1 - 0.07)
            beam(p, (x0, y + 1.0, z), (x1, y + 1.0, z), 0.14, 'trim', 'trim')
        else:
            x = (x0 + 0.07) if side == 'x-' else (x1 - 0.07)
            beam(p, (x, y + 1.0, z0), (x, y + 1.0, z1), 0.14, 'trim', 'trim')


def lamp(p, x, y, z, s=0.4):
    """A small amber lamp box hanging at (x, y, z), its top at y."""
    p.box(x - s / 2, x + s / 2, y - s / 2, y, z - s / 2, z + s / 2, 'glow', 'glow', faces='FKBLR')


# ---------------------------------------------------------------- conveyor-gallery
@piece('conveyor-gallery', (600, 120, 16), in_play=True,
       pivot="the module's lower-left on the gallery underside, as conveyor-bridge; +X along the run, Z across (0 to 4), Y up",
       scale='a 4 m module: lay n = round(span / 4) end to end and scale X by span / (4 n); a sloped run rotates each module about Z (at most 20 degrees)',
       recipe='Foundry: Rust mass (skirt, fascia, slab), Ochre trim (truss, belt frames, handrail, roof deck on the roof strip), glass the belt and the inside, glow the hanging lamps',
       voxel_boxes=[[[0, 0, 0], [4, 4, 4]]], walk_tops=[{'y': 4, 'x': [0, 4], 'z': [0, 4], 'note': 'the roof, same walk as conveyor-bridge'}],
       note='open-sided: the belt side (z 0) has a skirt to 1.6 m and a fascia from 2.8 m; the walk side (z 4) is open to the 2.9 m fascia with a handrail. LOD0 has no end caps (they would show as dark walls at every joint through the open side); LOD1 and LOD2 are closed tubes with dark caps: a run ends on a tower opening or a hall wall')
def conveyor_gallery(lod):
    p = Piece('conveyor-gallery', 4, 4, 0.0, 'conveyor', roof=True, depth=4)
    if lod == 2:
        p.box(0, 4, 0, 4, 0, 4, 'mass', 'plated', faces='FKB')
        hrect(p, 0, 4, 0, 4, 4, True, 'trim', 'roof')
        end_caps(p)
        return p
    if lod == 1:
        for zf, hz in ((0.0, -1), (4.0, 1)):
            q = lambda y0, y1, role, strip: p.face([(0, y0, zf), (4, y0, zf), (4, y1, zf), (0, y1, zf)], role, strip, hint=(0, 0, hz))
            if hz < 0:
                q(0, 0.6, 'trim', 'trim'); q(0.6, 1.6, 'mass', 'plated'); q(1.6, 2.8, 'glass', 'panel'); q(2.8, 3.45, 'mass', 'plated')
            else:
                q(0, 0.6, 'trim', 'trim'); q(0.6, 2.9, 'glass', 'panel'); q(2.9, 3.45, 'mass', 'plated')
            q(3.45, 4.0, 'trim', 'trim')
        hrect(p, 0, 4, 0, 4, 0, False, 'mass', 'plated')
        hrect(p, 0, 4, 0, 4, 4, True, 'trim', 'roof')
        beam(p, (0.1, 1.65, 4.0 - 0.07), (3.9, 1.65, 4.0 - 0.07), 0.14, 'trim', 'trim')        # the handrail stays in LOD1
        end_caps(p)
        return p
    hrect(p, 0, 4, 0.3, 3.7, 0, False, 'mass', 'plated')                                       # slab underside
    hrect(p, 0, 4, 0.3, 3.7, 0.6, True, 'mass', 'plated')                                      # deck
    for side in (0, 1):
        z0, z1 = (0.0, 0.3) if side == 0 else (3.7, 4.0)
        out = 'K' if side == 0 else 'F'; inn = 'F' if side == 0 else 'K'
        p.box(0, 4, 0, 0.6, z0, z1, 'trim', 'trim', faces=out + inn + 'TBLR')                   # bottom chord
        p.box(0, 4, 3.45, 4.0, z0, z1, 'trim', 'trim', faces=out + inn + 'BLR')                 # top chord (its top is the roof)
        for x in (0.0, 3.7):
            p.box(x, x + 0.3, 0.6, 3.45, z0, z1, 'trim', 'trim', faces=out + inn + 'LR')       # posts
        zc = (z0 + z1) / 2
        beam(p, (0.3, 0.6, zc), (3.7, 3.45, zc), 0.22, 'trim', 'trim')                          # diagonal
    # belt side (z 0): skirt and fascia set back behind the truss, each with an inside face
    for y0, y1 in ((0.6, 1.6), (2.8, 3.45)):
        vrect(p, 'z-', 0.3, 0.3, 3.7, y0, y1, 'mass', 'plated')
        vrect(p, 'z+', 0.32, 0.3, 3.7, y0, y1, 'mass', 'panel')
    # walk side (z 4): fascia only
    vrect(p, 'z+', 3.7, 0.3, 3.7, 2.9, 3.45, 'mass', 'plated')
    vrect(p, 'z-', 3.68, 0.3, 3.7, 2.9, 3.45, 'mass', 'panel')
    hrect(p, 0, 4, 0.3, 3.7, 3.45, False, 'glass', 'panel')                                    # soffit: dark inside
    # belt: idler stands every 2 m, the belt (glass role: dark rubber) and the ore on it (mass, plinth strip)
    for x in (0.9, 2.9):
        p.box(x, x + 0.2, 0.6, 1.15, 0.55, 2.25, 'trim', 'trim', faces='FKLR')
    p.box(0, 4, 1.15, 1.35, 0.6, 2.2, 'glass', 'panel', faces='TFK')
    p.extrude_x([(0.75, 1.35), (1.05, 1.62), (1.75, 1.62), (2.05, 1.35)], 0, 4, 'mass', 'plinth')
    # walkway handrail on the open side, inside the truss: top rail and knee rail
    for y in (1.65, 1.15):
        beam(p, (0.3, y, 3.6), (3.7, y, 3.6), 0.14, 'trim', 'trim')
    lamp(p, 2.0, 3.45, 2.9)
    hrect(p, 0, 4, 0, 4, 4, True, 'trim', 'roof')                                              # the walk: hall roof texture
    return p


def end_caps(p):
    """LOD1 and LOD2 only (closed tubes): dark end faces at x 0 and x 4, as conveyor-bridge. Between two modules each sits
    inside its neighbour's closed box; at a run's end they close the tube."""
    p.face([(0, 0, 0), (0, 0, 4), (0, 4, 4), (0, 4, 0)], 'glass', 'panel', hint=(-1, 0, 0))
    p.face([(4, 0, 0), (4, 0, 4), (4, 4, 4), (4, 4, 0)], 'glass', 'panel', hint=(1, 0, 0))


# ---------------------------------------------------------------- conveyor-trestle
@piece('conveyor-trestle', (800, 220, 60), in_play=True,
       pivot='the footprint lower-left on the ground; +X along the gallery run (2 m), Z across (0 to 6), Y up; a gallery module sits on the head at (x, 16, z + 1)',
       scale='authored 16 high; scale Y by h / 16 for a 12 to 16 m underside (only Y)',
       recipe='Foundry: Rust mass (legs), Ochre trim (struts, braces, head), plinth strip on the concrete feet',
       voxel_boxes=[[[0, 0, 0], [2, 16, 2]], [[0, 0, 4], [2, 16, 6]], [[0, 15, 0], [2, 16, 6]]],
       walk_tops=[{'y': 16, 'x': [0, 2], 'z': [0, 6], 'note': 'the head; under a gallery it is covered'}])
def conveyor_trestle(lod):
    H = 16.0
    p = Piece('conveyor-trestle', 2, H, 0.0, 'conveyor', roof=True, depth=6)
    feet = [(0.5, 0.75), (1.5, 0.75), (0.5, 5.25), (1.5, 5.25)]
    tops = [(0.5, 1.45), (1.5, 1.45), (0.5, 4.55), (1.5, 4.55)]
    zat = lambda zf, zt, y: zf + (zt - zf) * y / H
    if lod == 2:
        for (x, zf), (_, zt) in zip(feet[::3] + feet[1:3], tops[::3] + tops[1:3]):
            beam(p, (x, 0.05, zf), (x, H - 0.6, zt), 0.4, 'mass', 'plated')
        p.box(0, 2, H - 0.6, H, 0.6, 5.4, 'trim', 'trim', faces='FKTLR')
        return p
    for (x, zf), (_, zt) in zip(feet, tops):
        beam(p, (x, 0.6 if lod == 0 else 0.05, zf), (x, H - 0.6, zt), 0.4, 'mass', 'plated')
    levels = [0.6, 4.6, 8.6, 12.6, H - 0.6] if lod == 0 else [0.6, 8.6, H - 0.6]
    for i, (ya, yb) in enumerate(zip(levels, levels[1:])):
        for x in (0.5, 1.5):                                   # the bent faces (across the run): struts and an X
            a = (x, zat(0.75, 1.45, ya)); b = (x, zat(5.25, 4.55, ya)); a1 = zat(0.75, 1.45, yb); b1 = zat(5.25, 4.55, yb)
            if i > 0: beam(p, (x, ya, a[1]), (x, ya, b[1]), 0.24, 'trim', 'trim')
            if lod == 0 or i % 2 == 0: beam(p, (x, ya, a[1]), (x, yb, b1), 0.2, 'trim', 'trim')
            if lod == 0: beam(p, (x, ya, b[1]), (x, yb, a1), 0.2, 'trim', 'trim')
        if lod == 0:
            for zf, zt in ((0.75, 1.45), (5.25, 4.55)):        # along the run: one diagonal per panel
                z0, z1 = zat(zf, zt, ya), zat(zf, zt, yb)
                if i > 0: beam(p, (0.5, ya, z0), (1.5, ya, z0), 0.2, 'trim', 'trim')
                beam(p, (0.5, ya, z0), (1.5, yb, z1), 0.18, 'trim', 'trim')
    p.box(0, 2, H - 0.6, H, 0.6, 5.4, 'trim', 'trim', faces='FKTLRB')                         # the head
    if lod == 0:
        for z0, z1 in ((0.0, 1.5), (4.5, 6.0)):
            cbox(p, 0, 2, 0, 0.6, z0, z1, 0.15, 'mass', 'plinth', top_role='trim', top_strip='plinth')
    return p


# ---------------------------------------------------------------- transfer-tower
@piece('transfer-tower', (4000, 1500, 400), in_play=True,
       pivot='the footprint lower-left on the ground; +X = world +x, Z = world +z, Y up',
       scale='none (one size); galleries dock on the x 0 and x 10 faces at y 16 to 20, z 3 to 7',
       recipe='Foundry: Rust mass (legs, house sheets, chute), Ochre trim (lattice, belts, cornice, stairs, roof deck), glow the control-room band (z faces), glass the gallery openings and the x-face window band',
       voxel_boxes=[[[1, 0, 1], [2, 14, 2]], [[8, 0, 1], [9, 14, 2]], [[1, 0, 8], [2, 14, 9]], [[8, 0, 8], [9, 14, 9]], [[0, 14, 0], [10, 24, 10]]],
       walk_tops=[{'y': 24, 'x': [0, 10], 'z': [0, 10], 'note': 'the house roof'}],
       note='the stairs (y 0 to 14, z 6.6 to 8.5), the chute (to y 6) and the landings are view only, inside the leg frame')
def transfer_tower(lod):
    p = Piece('transfer-tower', 10, 24, 0.0, 'conveyor', roof=True, depth=10)
    legs = [(1.0, 1.0), (8.0, 1.0), (8.0, 8.0), (1.0, 8.0)]          # lower-left of each 1 x 1 leg
    HB, HT = 14.0, 24.0
    if lod == 2:
        for x, z in legs: p.box(x, x + 1, 0, HB, z, z + 1, 'mass', 'plated', faces='FKLR')
        frustum(p, 5, 5, 2.5, HB, 0.6, 9.0, 'mass', 'plated')
        p.box(0, 10, HB, HT, 0, 10, 'mass', 'plated', faces='LRB')
        for side, c in (('z-', 0.0), ('z+', 10.0)):
            vrect(p, side, c, 0, 10, HB, 20.6, 'mass', 'plated'); vrect(p, side, c, 0, 10, 21.8, HT, 'mass', 'plated')
            vrect(p, side, c, 0, 10, 20.6, 21.8, 'glow', 'glow')
        hrect(p, 0, 10, 0, 10, HT, True, 'trim', 'roof')
        return p
    # legs and feet
    for x, z in legs:
        if lod == 0:
            cbox(p, x, x + 1, 0.8, HB, z, z + 1, 0.15, 'mass', 'plated', top=False)
            cbox(p, x - 0.3, x + 1.3, 0, 0.8, z - 0.3, z + 1.3, 0.15, 'mass', 'plinth', top_role='trim', top_strip='plinth')
        else:
            p.box(x, x + 1, 0, HB, z, z + 1, 'mass', 'plated', faces='FKLR')
    # lattice on the four faces between the legs (centre lines of the legs' outer faces)
    faces = [((1.5, 1.0), (8.5, 1.0)), ((9.0, 1.5), (9.0, 8.5)), ((8.5, 9.0), (1.5, 9.0)), ((1.0, 8.5), (1.0, 1.5))]
    levels = [0.8, 5.2, 9.6, HB] if lod == 0 else [0.8, 7.4, HB]
    for a, b in faces:
        for i, (ya, yb) in enumerate(zip(levels, levels[1:])):
            if lod == 0:
                lattice_panel(p, a, b, ya, yb, 0.28, 'trim', 'trim')
            else:
                beam(p, (a[0], ya, a[1]), (b[0], ya, b[1]), 0.28, 'trim', 'trim')
                beam(p, (a[0], ya, a[1]), (b[0], yb, b[1]), 0.24, 'trim', 'trim')
    # the chute: a funnel under the house floor, a square spout, a collar
    frustum(p, 5, 5, 2.6, HB, 0.7, 10.0, 'mass', 'plated')
    if lod == 0:
        p.box(4.3, 5.7, 6.4, 10.0, 4.3, 5.7, 'mass', 'plated', faces='FKLR')
        p.box(4.15, 5.85, 9.4, 10.0, 4.15, 5.85, 'trim', 'trim', faces='FKLRB')
        p.box(4.15, 5.85, 6.0, 6.4, 4.15, 5.85, 'trim', 'trim', faces='FKLRB')                 # the gate at the spout
    else:
        p.box(4.3, 5.7, 6.0, 10.0, 4.3, 5.7, 'mass', 'plated', faces='FKLRB')
    # switchback stairs inside the leg frame: two strips (z 6.6 to 7.55 up, 7.55 to 8.5 down the other way)
    za, zb, zc = 6.6, 7.55, 8.5
    ys = [0.0, 3.5, 7.0, 10.5, HB]
    for k in range(4):
        y0, y1 = ys[k], ys[k + 1]
        if k % 2 == 0: stair_flight(p, 2.5, 6.5, y0, y1, za, zb, 14, lod, rails=(True, False))
        else: stair_flight(p, 6.5, 2.5, y0, y1, zb, zc, 14, lod, rails=(False, True))
        if lod == 0 and k < 3:
            xl = (6.5, 7.6) if k % 2 == 0 else (1.4, 2.5)
            landing(p, xl[0], xl[1], za, zc, y1, rails='x+' if k % 2 == 0 else 'x-')
    if lod == 0:
        p.box(1.6, 2.5, HB - 0.02, HB, za, zc, 'glass', 'panel', faces='B')                     # the hatch into the house
    # the house: belt, sheet walls inset 0.3, window band, cornice, roof deck
    I0, I1 = 0.3, 9.7
    p.box(0, 10, HB, HB + 0.6, 0, 10, 'trim', 'trim', faces='FKLRB')
    if lod == 0:
        hrect(p, 0, 10, 0, 10, HB + 0.6, True, 'trim', 'trim')
    p.box(0, 10, HT - 0.6, HT, 0, 10, 'trim', 'trim', faces='FKLRB')
    hrect(p, 0, 10, 0, 10, HT, True, 'trim', 'roof')
    bands = [(HB + 0.6, 17.6, 'mass', 'plated'), (17.6, 20.6, 'mass', 'plated'), (20.6, 21.8, None, None), (21.8, HT - 0.6, 'mass', 'plated')]
    for side, c in (('z-', I0), ('z+', I1), ('x-', I0), ('x+', I1)):
        for y0, y1, role, strip in bands:
            if role is None:
                role, strip = ('glow', 'glow') if side[0] == 'z' else ('glass', 'glazing')
            holes = []
            if side[0] == 'x' and y0 < 20.0 and y1 > 16.0:
                holes = [(3.0, 7.0)]
            a = I0
            for h0, h1 in holes:
                vrect(p, side, c, a, h0, y0, y1, role, strip)
                yb0, yb1 = max(y0, 16.0), min(y1, 20.0)
                if yb0 > y0: vrect(p, side, c, h0, h1, y0, yb0, role, strip)
                if yb1 < y1: vrect(p, side, c, h0, h1, yb1, y1, role, strip)
                a = h1
            vrect(p, side, c, a, I1, y0, y1, role, strip)
    if lod == 0:
        for x, z in ((0, 0), (9.6, 0), (9.6, 9.6), (0, 9.6)):
            p.box(x, x + 0.4, HB + 0.6, HT - 0.6, z, z + 0.4, 'trim', 'trim', faces='FKLR')     # corner angles
        for y in (17.6,):
            for side, c in (('z-', I0 - 0.12), ('z+', I1 + 0.12)):
                vrect(p, side, c, I0 + 0.1, I1 - 0.1, y - 0.15, y + 0.15, 'trim', 'trim')       # sheet course batten
    # the gallery openings on the x faces: dark recess 0.5 deep with trim reveals
    for side, c, d in (('x-', I0, 0.5), ('x+', I1, -0.5)):
        inner = 'x+' if side == 'x-' else 'x-'
        vrect(p, side, c + (d if lod == 0 else 0.0), 3.0, 7.0, 16.0, 20.0, 'glass', 'panel')    # LOD1: flush, no reveals
        if lod == 0:
            x0, x1 = sorted((c, c + d))
            hrect(p, x0, x1, 3.0, 7.0, 16.0, True, 'trim', 'trim'); hrect(p, x0, x1, 3.0, 7.0, 20.0, False, 'trim', 'trim')
            for z, sd in ((3.0, 'z+'), (7.0, 'z-')):
                vrect(p, sd, z, x0, x1, 16.0, 20.0, 'trim', 'trim')
    if lod == 0:
        lamp(p, 5.0, HB - 0.3, 8.0)
        lamp(p, 5.0, HT - 0.6, 9.8, 0.3)                                                          # door lamp under the cornice
    return p


# ---------------------------------------------------------------- conveyor-stair
@piece('conveyor-stair', (400, 80, 0), in_play=True,
       pivot='the footprint lower-left on the ground (the foot of the flight at x 0); +X up the flight, Z across (0 to 2), Y up',
       scale='none: a 4 m rise (one hall storey); stack flights with the landing for more',
       recipe='Foundry: Ochre trim (treads, stringers, rails, landing), Rust mass (soffit, landing edge)',
       voxel_boxes=[[[i, 0, 0], [i + 1, i + 1 if i < 4 else 4, 2]] for i in range(6)],
       walk_tops=[{'y': 4, 'x': [5, 6], 'z': [0, 2], 'note': 'the landing; the flight is a 4-cell voxel stair under the mesh'}])
def conveyor_stair(lod):
    p = Piece('conveyor-stair', 6, 5.1, 0.0, 'conveyor', roof=True, depth=2)
    z0, z1 = 0.4, 1.6
    stair_flight(p, 0.0, 5.0, 0.0, 4.0, z0, z1, 16, lod)
    if lod == 0:
        landing(p, 5.0, 6.0, z0, z1, 4.0, rails='x+ z- z+')
        for x, z in ((5.93, z0 + 0.07), (5.93, z1 - 0.07)):
            beam(p, (x, 0.0, z), (x, 4.0 - 0.25, z), 0.14, 'mass', 'plated')                     # landing posts
    else:
        hrect(p, 5.0, 6.0, z0, z1, 4.0, True, 'trim', 'plated')
        vrect(p, 'x+', 6.0, z0, z1, 3.75, 4.0, 'trim', 'trim')
    return p


# ---------------------------------------------------------------- hopper
@piece('hopper', (800, 220, 60), in_play=True,
       pivot='the footprint lower-left on the ground; +X = world +x, Z = world +z, Y up',
       scale='none',
       recipe='Foundry: Rust mass (bin sheets, funnel, legs), Ochre trim (belts, braces, gate, top deck on the roof strip), glow the lamp under the bin',
       voxel_boxes=[[[0, 0, 0], [1, 4, 1]], [[5, 0, 0], [6, 4, 1]], [[0, 0, 5], [1, 4, 6]], [[5, 0, 5], [6, 4, 6]], [[0, 4, 0], [6, 8, 6]]],
       walk_tops=[{'y': 8, 'x': [0, 6], 'z': [0, 6], 'note': 'the bin top (the dark grid in the middle is the intake, walkable)'}])
def hopper(lod):
    p = Piece('hopper', 6, 8, 0.0, 'conveyor', roof=True, depth=6)
    legs = [(0.2, 0.2), (5.2, 0.2), (5.2, 5.2), (0.2, 5.2)]
    Y0 = 4.6
    if lod == 2:
        for x, z in legs: p.box(x, x + 0.6, 0, Y0, z, z + 0.6, 'mass', 'plated', faces='FKLR')
        frustum(p, 3, 3, 2.8, Y0, 0.6, 2.2, 'mass', 'plated')
        p.box(0, 6, Y0, 8, 0, 6, 'mass', 'plated', faces='FKLR')
        hrect(p, 0, 6, 0, 6, 8, True, 'trim', 'roof')
        return p
    for x, z in legs:
        if lod == 0:
            cbox(p, x, x + 0.6, 0.4, Y0, z, z + 0.6, 0.15, 'mass', 'plated', top=False)
            p.box(x - 0.15, x + 0.75, 0, 0.4, z - 0.15, z + 0.75, 'mass', 'plinth', faces='FKLRT')
        else:
            p.box(x, x + 0.6, 0, Y0, z, z + 0.6, 'mass', 'plated', faces='FKLR')
    if lod == 0:
        for a, b in (((0.5, 0.5), (5.5, 0.5)), ((5.5, 0.5), (5.5, 5.5)), ((5.5, 5.5), (0.5, 5.5)), ((0.5, 5.5), (0.5, 0.5))):
            lattice_panel(p, a, b, 0.9, Y0, 0.2, 'trim', 'trim')
    else:
        for a, b in (((0.5, 0.5), (5.5, 0.5)), ((5.5, 0.5), (5.5, 5.5)), ((5.5, 5.5), (0.5, 5.5)), ((0.5, 5.5), (0.5, 0.5))):
            beam(p, (a[0], 1.4, a[1]), (b[0], 1.4, b[1]), 0.2, 'trim', 'trim')
    frustum(p, 3, 3, 2.8, Y0, 0.6, 2.2, 'mass', 'plated')
    p.box(2.4, 3.6, 1.5, 2.2, 2.4, 3.6, 'trim', 'trim', faces='FKLRB')                            # outlet gate
    # bin: belts top and bottom (trim), two sheet courses (mass) inset 0.15
    p.box(0, 6, Y0, Y0 + 0.4, 0, 6, 'trim', 'trim', faces='FKLRB')
    p.box(0, 6, 7.6, 8.0, 0, 6, 'trim', 'trim', faces='FKLR')
    for side, c in (('z-', 0.15), ('z+', 5.85), ('x-', 0.15), ('x+', 5.85)):
        vrect(p, side, c, 0.15, 5.85, Y0 + 0.4, 6.2, 'mass', 'plated')
        vrect(p, side, c, 0.15, 5.85, 6.2, 7.6, 'mass', 'plated')
        if lod == 0:
            d = -0.1 if side[1] == '-' else 0.1
            vrect(p, side, c + d, 0.3, 5.7, 6.05, 6.35, 'trim', 'trim')                          # the lap batten
    # top: deck ring (roof strip) round a dark intake grid
    if lod == 0:
        for x0, x1, z0, z1 in ((0, 6, 0, 1.2), (0, 6, 4.8, 6), (0, 1.2, 1.2, 4.8), (4.8, 6, 1.2, 4.8)):
            hrect(p, x0, x1, z0, z1, 8.0, True, 'trim', 'roof')
        hrect(p, 1.2, 4.8, 1.2, 4.8, 8.0, True, 'glass', 'panel')
        for x in (2.1, 3.0, 3.9):
            p.box(x - 0.1, x + 0.1, 7.85, 8.0, 1.2, 4.8, 'trim', 'trim', faces='FKLRT')          # grid bars
        lamp(p, 3.0, Y0, 0.6)
    else:
        hrect(p, 0, 6, 0, 6, 8.0, True, 'trim', 'roof')
    return p


# ---------------------------------------------------------------- run
def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    only = argv[argv.index('--only') + 1] if '--only' in argv else None
    out = argv[argv.index('--out') + 1] if '--out' in argv else os.path.join(K.REPO, 'art', 'drafts', 'ASSET-096', 'meshes')
    out = os.path.abspath(out)
    table_path = os.path.join(HERE, 'conveyor-pieces.json')
    table = json.load(open(table_path)) if os.path.exists(table_path) else {}
    errors = []
    K.clear_scene()
    for pid, (fn, budget, meta) in PIECES.items():
        if only and pid != only: continue
        row = {'set': 'f', 'kind': 'conveyor', 'asset': 'ASSET-096', 'roof': True, 'dir': 'FoundryKit/Conveyor'}
        for lod in (0, 1, 2):
            if budget[lod] == 0: continue
            p = fn(lod)
            errs = p.check()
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
            for k in range(3):
                lo, hi = st['min'][k], st['max'][k]
                lim = (p.w, p.h, p.depth)[k]
                if lo < -1e-3 or hi > lim + 1e-3: errors.append('%s lod%d: GLB bounds %s..%s outside 0..%g on axis %d' % (pid, lod, lo, hi, lim, k))
            row.update({'w': p.w, 'depth': p.depth, 'h': p.h})
            row['tri%d' % lod] = st['tris']; row['budget%d' % lod] = budget[lod]
            row['bounds%d' % lod] = [[round(c, 3) for c in st['min']], [round(c, 3) for c in st['max']]]
            row['file%d' % lod] = os.path.relpath(path, K.REPO)
        row.update(meta)
        table[pid] = row
        print('%-18s tri %5d / %4d / %3d  %g x %g, %g high' % (pid, row['tri0'], row['tri1'], row.get('tri2', 0), row['w'], row['depth'], row['h']))
    json.dump(table, open(table_path, 'w'), indent=1, sort_keys=True)
    print('wrote', os.path.relpath(table_path, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
