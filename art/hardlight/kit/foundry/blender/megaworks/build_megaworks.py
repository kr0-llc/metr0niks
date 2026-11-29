"""Build the Foundry megaworks exterior pieces (ASSET-106 package PF + ASSET-105 WP-D, one build under the ASSET-106 ids).

  blender -b -t 4 -P art/hardlight/kit/foundry/blender/megaworks/build_megaworks.py [-- --only stove-unit,chimney-thin-90] [--out DIR]

Refs (kinds and scale only, never copied; a 2D reference per kind is the gate): kr0's art/hardlight/refs/2026-11-24-megafactory-kr0/
01 (a sea of giant pipes under a smog skyline, domed stove rows, chimneys, a giant pipe in the foreground) for pipe-sea, giant pipes
and chimney; canon ASSET-090 (blast furnace, stoves, curved flues, chimney), ASSET-091 (pipe run on trestles), ASSET-095
(giant pipe set, pipe bridge). Gas holder and flare stack have no kept reference: skipped (see the report).

Pieces (all free-standing: metres, +X along, +Y up, +Z across, origin at the footprint centre on y 0):
  pipe-sea-16 / -turn / -riser   S   16 x 16, 6 / 6 / 14   six parallel pipes (1.5 to 3 m bores) on sleepers at staggered heights;
                                     every module shares one cross-section at its x = -8 edge, so they chain
  giant-pipe-16                  D   16 x 7 x 7     the long giant pipe, one flange pair, two saddle straps
  giant-pipe-tee                 D   8 x 8 x 7      main run plus a +z branch
  giant-pipe-riser-16            D   7 x 7 x 16     vertical module with a ladder, sits on giant-pipe-elbow-v (outlet y 8)
  pipe-pier-12                   S   3 x 6 x 12     portal pier with a saddle: pipe underside at 12 m over a street
  pipe-bridge-40                 S   40 x 6 x 20    two lines on a through truss, 32 m clear between the towers, underside 14
  stove-unit                     S   12 x 12 x 44   hot-blast stove: shell, dome, two ring platforms, ladder, burner box, two flue stubs
  stove-flue-arch                D   12 x 3.5 x 8   curved flue between two stove stubs (units on a 24 m pitch)
  chimney-thin-90                S   4 x 4 x 90     thin riveted stack, two platform rings, ladder, three amber lamps

Roles and strips as the r1 pipe set (ASSET-081 roles, the F atlas strips only: plated, plinth, trim, pipe, panel, glow). No new strip.
Hard normals except barrels and bands. Deterministic: no random. Exits 1 on a piece leaving its box, a GLB without COLOR_0,
TEXCOORD_0 or NORMAL, a GLB triangle count that differs from the built one, or a count over budget.

Writes <out>/<pkg>/ASSET-106/meshes/megaworks/kit-f-<id>-lod<n>.glb (default art/drafts/ASSET-106/meshes/megaworks) and megaworks-pieces.json.
"""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from megaworks_common import *

TABLE = os.path.join(HERE, 'megaworks-pieces.json')
SHEET = 'megaworks-sheet.png'
TITLE = 'ASSET-106 megaworks exterior (Blender, review)'
SLATE, RUST, OCHRE, STONE, GLASS, AMBER = '#7d8496', '#a8674a', '#d6a75c', '#cfcac2', '#3e4258', '#ffa940'
SOOT, GUN = '#643834', '#3b4048'
PAL_PIPE = (RUST, OCHRE, AMBER, GLASS)
PAL_WORKS = (SOOT, GUN, AMBER, '#23262e')
PAL_STEEL = (SLATE, RUST, AMBER, GLASS)
R_PIPE, R_FL, FL_W, AXIS_Y = 2.25, 2.6, 0.3, 4.0

# ---------------------------------------------------------------- pipe sea cross-section (shared by the three modules)
PS_R = [1.5, 0.9, 1.3, 0.75, 1.4, 1.0]
PS_SL = [0.8, 0.4, 1.2, 0.5, 1.0, 0.6]            # sleeper heights: tops of the pipes are 3.8, 2.2, 3.8, 2.0, 3.8, 2.6
PS_T, _c = [], 0.15
for _i, _r in enumerate(PS_R):
    _c += _r if _i == 0 else PS_R[_i - 1] + 0.4 + _r
    PS_T.append(_c)
PS_Z = [8.0 - t for t in PS_T]
PS_Y = [s + r for s, r in zip(PS_SL, PS_R)]


def ps_sides(r, lod):
    return ((8 if r >= 1.2 else 6), (6 if r >= 1.2 else 5), 4)[lod]


def sleeper(p, cx, cz, ang, a, b, h):
    prism(p, rect_poly(cx, cz, ang, a, b), 0.0, h, 'mass', 'plinth', top=False)


@piece('pipe-sea-16', w=16, depth=16, h=6, truth='S', budget=(1080, 310, 84), lods=[0, 1, 2], pal=PAL_PIPE, box=(-8, 8, 0, 6, -8, 8),
       size='16 x 16, 6',
       recipe='mass Rust (plated barrels, sleepers), trim Ochre (collars, straps, saddles on the trim and pipe strips), no glow',
       notes='Six parallel lines along x (bores 3.0, 1.8, 2.6, 1.5, 2.8, 2.0 m) on sleepers at staggered heights (tops 3.8, 2.2, 3.8, 2.0, 3.8, '
             '2.6), one 1.4 m crossing line along z at x 1.5 (underside 4.4) saddled on the three tallest lines. Every module of the '
             'family shares this cross-section at its x = -8 edge (line centres z 6.35, 3.55, 0.95, -1.5, -4.05, -6.85; axes y 2.3, 1.35, 2.5, 1.25, 2.4, 1.6) so '
             'modules chain end to end and a quarter turn of the straight module continues the turn. The mech walks over the top (voxel capsules + sleepers).')
def pipe_sea(lod):
    p = Piece('pipe-sea-16', 16, 6, 0, 'pipe', roof=True, depth=16)
    for z, y, r, sl in zip(PS_Z, PS_Y, PS_R, PS_SL):
        s = ps_sides(r, lod)
        if lod == 2:
            box(p, -8, 8, y - r, y + r, z - r, z + r, 'mass', 'plated', faces='FKTLR')
            continue
        for x in (-4.0, 4.0):
            if lod == 0:
                box(p, x - 0.5, x + 0.5, 0, y - r * 0.6, z - r * 0.8, z + r * 0.8, 'mass', 'plinth', faces='FKTLR')
            else:
                box(p, x - 0.5, x + 0.5, 0, y - r * 0.6, z - r * 0.8, z + r * 0.8, 'mass', 'plinth', faces='FKT')
        st = line_stations((-8.0, y, z), X_, UP, [(0.0, r), (16.0, r)])
        sweep(p, st, s, [BARREL])
        cap(p, st[0], s, -1); cap(p, st[1], s, 1)
        if lod == 0:
            collar(p, (-8.0, y, z), X_, UP, r, s, w=0.2, dr=0.12)
            collar(p, (8.0, y, z), X_, UP, r, s, w=0.2, dr=0.12, inward=False)
            for x in (-4.0, 4.0):
                strap(p, (x - 0.3, y, z), X_, UP, r, s, 0.0, 0.6, dr=0.1)
    # the crossing line, saddled on the tallest lines (tops 3.8)
    rc, yc, xc = 0.7, 5.1, 1.5
    if lod == 2:
        box(p, xc - rc, xc + rc, yc - rc, yc + rc, -8, 8, 'trim', 'pipe', faces='FKTLR')
        return p
    st = line_stations((xc, yc, -8.0), Z_, UP, [(0.0, rc), (16.0, rc)])
    sweep(p, st, 8 if lod == 0 else 6, [('trim', 'pipe', True, 'along', 2)])
    if lod == 0:
        for z in (-7.8, 7.8):
            strap(p, (xc, yc, z - 0.1), Z_, UP, rc, 8, 0.0, 0.2, dr=0.2)
    for i in (0, 2, 4):
        box(p, xc - 0.6, xc + 0.6, PS_Y[i] + PS_R[i] - 0.05, yc - rc, PS_Z[i] - 0.5, PS_Z[i] + 0.5, 'mass', 'plinth', faces='FKTLR' if lod == 0 else 'FKT')
    return p


def _arc_y(lod, R): return max(3, round(R * 0.45)) if lod == 0 else max(2, round(R * 0.3))


@piece('pipe-sea-16-turn', w=16, depth=16, h=6, truth='S', budget=(920, 300, 80), lods=[0, 1, 2], pal=PAL_PIPE, box=(-8, 8, 0, 6, -8, 8),
       size='16 x 16, 6',
       recipe='as pipe-sea-16', notes='The same six lines turn a quarter circle about the corner (x -8, z +8): every line enters at x = -8 as in pipe-sea-16 and '
             'leaves at z = +8 at x = -8 + R (R = 1.65, 4.45, 7.05, 9.5, 12.05, 14.85), heading +z; a pipe-sea-16 turned 90 degrees (yaw -90) about its centre '
             'continues it exactly. Sleepers under every arc. The mech walks over the top.')
def pipe_sea_turn(lod):
    p = Piece('pipe-sea-16-turn', 16, 6, 0, 'pipe', roof=True, depth=16)
    for y, r, sl, t in zip(PS_Y, PS_R, PS_SL, PS_T):
        R, s = t, ps_sides(r, lod)
        fn = lambda th, R=R, y=y: ((-8.0 + R * math.sin(th), y, 8.0 - R * math.cos(th)), (math.cos(th), 0.0, math.sin(th)))
        if lod == 2:
            n2 = 1 if R < 3 else 2
            st = path_stations(fn, 0.0, math.pi / 2, n2, r, UP)
            sweep(p, st, 3, [BARREL] * n2)
            cap(p, st[0], 3, -1); cap(p, st[-1], 3, 1)
            continue
        n = _arc_y(lod, R)
        st = path_stations(fn, 0.0, math.pi / 2, n, r, UP)
        sweep(p, st, s, [BARREL] * n)
        cap(p, st[0], s, -1); cap(p, st[-1], s, 1)
        for th in ((0.5, 1.15) if (lod == 0 and R > 3) else (0.8,)):
            sleeper(p, -8.0 + R * math.sin(th), 8.0 - R * math.cos(th), th, 0.45, min(r * 0.8, R * 0.3), y - r * 0.6)
        if lod == 0:
            collar(p, (-8.0, y, 8.0 - R), X_, UP, r, s, w=0.2, dr=0.12)
            collar(p, (-8.0 + R, y, 8.0), Z_, UP, r, s, w=0.2, dr=0.12, inward=False)
    return p


RISE_R, RISE_XS, RISE_TOP, RACK_X = 4.5, -1.5, 14.0, 5.25


@piece('pipe-sea-16-riser', w=16, depth=16, h=14, truth='S', budget=(920, 300, 80), lods=[0, 1, 2], pal=PAL_PIPE, box=(-8, 8, 0, 14, -8, 8),
       size='16 x 16, 14',
       recipe='as pipe-sea-16, plus Slate-free steel: trim Ochre rack (uprights, cross girders, brackets)',
       notes='The six lines enter at x = -8 as in pipe-sea-16, run to x -1.5, bend up (R 4.5) and rise to y 14 at x 3.0, each held to a rack of two uprights '
             '(x 5.25, z +-7.6) and three cross girders (y 5, 9, 13) by brackets. The tops end in dark-bore flanges. The mech walks the low run; the rise is solid.')
def pipe_sea_riser(lod):
    p = Piece('pipe-sea-16-riser', 16, 14, 0, 'pipe', roof=True, depth=16)
    xl = RISE_XS + RISE_R
    if lod == 2:
        box(p, -8, xl + 1.6, 0, 3.9, -8, 8, 'mass', 'plated', faces='FKTLR')
        box(p, xl - 1.6, xl + 1.6, 0, RISE_TOP, -8, 8, 'mass', 'plated', faces='FKTLR')
        return p
    for y, r, sl, z in zip(PS_Y, PS_R, PS_SL, PS_Z):
        s = ps_sides(r, lod)
        fn = lambda th, y=y, z=z: ((RISE_XS + RISE_R * math.sin(th), y + RISE_R * (1 - math.cos(th)), z), (math.cos(th), math.sin(th), 0.0))
        yb = y + RISE_R
        n = 2 if lod == 0 else 1
        st = [station((-8.0, y, z), X_, Z_, r, 0.0), station((RISE_XS, y, z), X_, Z_, r, RISE_XS + 8.0)]
        st += path_stations(fn, 0.0, math.pi / 2, n, r, Z_, s0=RISE_XS + 8.0)[1:]
        s_end = st[-1]['s']
        st.append(station((xl, RISE_TOP, z), UP, Z_, r, s_end + (RISE_TOP - yb)))
        sweep(p, st, s, [BARREL] * (len(st) - 1))
        cap(p, st[0], s, -1)
        if lod == 0:
            collar(p, (-8.0, y, z), X_, Z_, r, s, w=0.2, dr=0.12)
            collar(p, (xl, RISE_TOP, z), UP, Z_, r, s, w=0.2, dr=0.12, inward=False, outer_face=True)
        cap(p, station((xl, RISE_TOP, z), UP, Z_, r, 0.0), s, 1)
        for yy in ():
            if yy > yb:
                box(p, xl + r - 0.05, RACK_X - 0.3, yy - 0.15, yy + 0.15, z - 0.25, z + 0.25, 'trim', 'trim', faces='FKTB')
    for zz in (-7.6, 7.6):
        box(p, RACK_X - 0.3, RACK_X + 0.3, 0, 13.4, zz - 0.3, zz + 0.3, 'trim', 'trim', faces='FKLRT' if lod == 0 else 'FKT')
    for yy in ((5.0, 9.0, 13.0) if lod == 0 else ()):
        box(p, RACK_X - 0.3, RACK_X + 0.3, yy - 0.2, yy + 0.2, -7.9, 7.9, 'trim', 'trim', faces='FKTB')
    return p


# ---------------------------------------------------------------- giant pipes (the r1 pipe: axis y 4.0, bore 4.5, flange 5.2)
def giant_flange_prof(x0, x1, lod):
    prof, segs = B.pipe_prof(x0, x1, True, lod)
    return prof, segs


@piece('giant-pipe-16', w=16, depth=7, h=7, truth='D', budget=(420, 120, 28), lods=[0, 1, 2], pal=PAL_PIPE, box=(-8, 8, 0, 7, -3.5, 3.5),
       size='16 x 7 x 7', recipe='as giant-pipe: mass Rust (plated barrel), trim Ochre (flanges, straps, side lines), glass the dark bore at the ends',
       notes='A 16 m module of the r1 giant-pipe: axis y 4.0 along x, x -8 to 8, half flanges at the ends (a run reaches the r1 flange pairs), no mid flange, '
             'two saddle straps at x +-4 over cradles, the two side lines on the +z flank (brackets at +-5). Cradles go at x +-4 (pipe-cradle). D: no voxels.')
def giant_pipe_16(lod):
    p = Piece('giant-pipe-16', 16, 7, 0, 'pipe', roof=True, depth=7)
    sides = (14, 10, 8)[lod]
    if lod == 2:
        st = line_stations((-8.0, AXIS_Y, 0.0), X_, UP, [(0.0, 2.3), (16.0, 2.3)])
        sweep(p, st, sides, [BARREL]); cap(p, st[0], sides, -1); cap(p, st[1], sides, 1)
        return p
    prof, segs = B.pipe_prof(0.0, 16.0, True, lod)
    st = line_stations((-8.0, AXIS_Y, 0.0), X_, UP, prof)
    sweep(p, st, sides, segs)
    rc = R_PIPE if lod == 0 else R_FL
    cap(p, line_stations((-8.0, AXIS_Y, 0.0), X_, UP, [(0.0, rc)])[0], sides, -1)
    cap(p, line_stations((-8.0, AXIS_Y, 0.0), X_, UP, [(16.0, rc)])[0], sides, 1)
    if lod == 0:
        for x in (-4.0, 4.0):
            strap(p, (x - 0.3, AXIS_Y, 0.0), X_, UP, R_PIPE, sides, 0.0, 0.6, dr=0.12)
        for ang, rr, off in ((math.radians(58), 0.3, 3.0), (math.radians(-14), 0.4, 3.1)):
            cy, cz = AXIS_Y + off * math.sin(ang), off * math.cos(ang)
            tube(p, (-8.0, cy, cz), (8.0, cy, cz), rr, 8, 'trim', 'pipe')
            for bx in (-5.0, 5.0):
                a = (bx, AXIS_Y + (R_PIPE - 0.05) * math.sin(ang), (R_PIPE - 0.05) * math.cos(ang))
                b = (bx, cy - rr * 0.6 * math.sin(ang), cz - rr * 0.6 * math.cos(ang))
                beam(p, a, b, 0.22, 'trim', 'trim', tw=0.3)
    return p


@piece('giant-pipe-tee', w=8, depth=8, h=7, truth='D', budget=(420, 120, 32), lods=[0, 1, 2], pal=PAL_PIPE, box=(-4, 4, 0, 7, -4, 4),
       size='8 x 8 x 7', recipe='as giant-pipe',
       notes='The r1 giant-pipe module (axis y 4.0, x -4 to 4, half flanges) with a branch of the same bore toward +z from the axis (flange face at z 4.0), a saddle strap '
             'at the root. A giant-pipe-16 or giant-pipe turned 90 degrees joins the branch. D: no voxels.')
def giant_pipe_tee(lod):
    p = Piece('giant-pipe-tee', 8, 7, 0, 'pipe', roof=True, depth=8)
    sides = (14, 8, 5)[lod]
    if lod >= 1:
        if lod == 1:
            prof = [(0.0, R_FL), (0.3, R_FL), (0.3, R_PIPE), (7.7, R_PIPE), (7.7, R_FL), (8.0, R_FL)]
            st = line_stations((-4.0, AXIS_Y, 0.0), X_, UP, prof)
            sweep(p, st, sides, [BAND, ANN, BARREL, ANN, BAND])
            rc = R_FL
        else:
            st = line_stations((-4.0, AXIS_Y, 0.0), X_, UP, [(0.0, 2.3), (8.0, 2.3)])
            sweep(p, st, sides, [BARREL])
            rc = 2.3
        cap(p, line_stations((-4.0, AXIS_Y, 0.0), X_, UP, [(0.0, rc)])[0], sides, -1)
        cap(p, line_stations((-4.0, AXIS_Y, 0.0), X_, UP, [(8.0, rc)])[0], sides, 1)
        st = line_stations((0.0, AXIS_Y, 0.0), Z_, UP, [(0.0, 2.3), (4.0, 2.3)])
        sweep(p, st, sides, [BARREL]); cap(p, st[1], sides, 1)
        return p
    prof, segs = B.pipe_prof(0.0, 8.0, True, lod)
    st = line_stations((-4.0, AXIS_Y, 0.0), X_, UP, prof)
    sweep(p, st, sides, segs)
    rc = R_PIPE
    cap(p, line_stations((-4.0, AXIS_Y, 0.0), X_, UP, [(0.0, rc)])[0], sides, -1)
    cap(p, line_stations((-4.0, AXIS_Y, 0.0), X_, UP, [(8.0, rc)])[0], sides, 1)
    st = line_stations((0.0, AXIS_Y, 0.0), Z_, UP, [(0.0, R_PIPE), (3.7, R_PIPE)])
    sweep(p, st, sides, [BARREL])
    collar(p, (0.0, AXIS_Y, 4.0), Z_, UP, R_PIPE, sides, w=FL_W, dr=R_FL - R_PIPE, inward=False, outer_face=True)
    cap(p, line_stations((0.0, AXIS_Y, 4.0), Z_, UP, [(0.0, R_PIPE)])[0], sides, 1)
    strap(p, (0.0, AXIS_Y, 2.4), Z_, UP, R_PIPE, sides, 0.0, 0.5, dr=0.15)
    return p


@piece('giant-pipe-riser-16', w=7, depth=7, h=16, truth='D', budget=(420, 120, 32), lods=[0, 1, 2], pal=PAL_PIPE, box=(-3.5, 3.5, 0, 16, -3.5, 3.5),
       size='7 x 7 x 16', recipe='as giant-pipe; trim Ochre ladder on the pipe strip',
       notes='A vertical module of the r1 pipe: axis x 0, z 0, y 0 to 16, half flanges at both ends (its foot sits on the outlet of giant-pipe-elbow-v, placed at y 8; '
             'the top takes an elbow or a lid), two straps at y 5.3 and 10.7, a fixed ladder on the +z side with a 1.2 m rung. D: no voxels.')
def giant_pipe_riser(lod):
    p = Piece('giant-pipe-riser-16', 7, 16, 0, 'pipe', roof=True, depth=7)
    sides = (14, 10, 8)[lod]
    if lod == 2:
        st = line_stations((0.0, 0.0, 0.0), UP, X_, [(0.0, 2.3), (16.0, 2.3)])
        sweep(p, st, sides, [BARREL]); cap(p, st[1], sides, 1)
        return p
    prof, segs = B.pipe_prof(0.0, 16.0, True, lod)
    st = line_stations((0.0, 0.0, 0.0), UP, X_, prof)
    sweep(p, st, sides, segs)
    rc = R_PIPE if lod == 0 else R_FL
    cap(p, line_stations((0.0, 0.0, 0.0), UP, X_, [(16.0, rc)])[0], sides, 1)
    cap(p, line_stations((0.0, 0.0, 0.0), UP, X_, [(0.0, rc)])[0], sides, -1)
    if lod == 0:
        for y in (5.3, 10.7):
            strap(p, (0.0, y - 0.3, 0.0), UP, X_, R_PIPE, sides, 0.0, 0.6, dr=0.14)
        ladder(p, 0.0, R_PIPE + 0.2, 0.6, 15.4, rung=1.2, w=0.7, lod=0)
    return p


@piece('pipe-pier-12', w=3, depth=6, h=12, truth='S', budget=(160, 40, 0), lods=[0, 1], pal=PAL_STEEL, box=(-1.5, 1.5, 0, 12, -3, 3),
       size='3 x 6 x 12', recipe='mass Slate concrete (legs, beam, saddle slab, plinth strip), trim Rust shoe plate and braces',
       notes='A portal pier across a street run: two 3 x 1.3 m legs at z +-2.35 on footings, a cross beam at y 8.5 to 10, a saddle slab to y 12.0 with a shoe plate (top 11.85 to 12.0 '
             'trim), so a pipe lies with its underside at 12 m (a giant pipe: axis y 14.25 and x along the run). 3 m along x, 6 m across. The legs and slab are solid, the opening between the legs (3.4 m) is not.')
def pier(lod):
    p = Piece('pipe-pier-12', 3, 12, 0, 'pier', roof=True, depth=6)
    c = 0.15 if lod == 0 else 0.0
    for sz in (-1, 1):
        z0, z1 = (1.7, 3.0) if sz > 0 else (-3.0, -1.7)
        cbox(p, -1.5, 1.5, 0.0, 8.5, z0, z1, c, 'mass', 'plinth', top=False)
        if lod == 0:
            box(p, -1.5, 1.5, 0.0, 0.6, z0 - 0.0, z1, 'mass', 'plinth', faces='')
    cbox(p, -1.5, 1.5, 8.5, 10.0, -3.0, 3.0, c, 'mass', 'plinth')
    cbox(p, -1.5, 1.5, 10.0, 11.85, -3.0, 3.0, c, 'mass', 'panel') if lod == 0 else box(p, -1.5, 1.5, 10.0, 11.85, -3.0, 3.0, 'mass', 'panel', faces='FKTLR')
    box(p, -1.2, 1.2, 11.85, 12.0, -1.5, 1.5, 'trim', 'trim', faces='FKTLR' if lod == 0 else 'T')
    if lod == 0:
        for sz in (-1, 1):
            beam(p, (0.0, 8.5, sz * 1.7), (0.0, 10.0, sz * 2.4), 0.35, 'trim', 'trim', tw=1.2)
    return p


# ---------------------------------------------------------------- the pipe bridge (40 m, two lines on a through truss)
BR_UNDER, BR_DECK, BR_TOP, BR_PIPE_R = 14.0, 15.0, 17.0, 1.3


@piece('pipe-bridge-40', w=40, depth=6, h=20, truth='S', budget=(900, 300, 70), lods=[0, 1, 2], pal=PAL_STEEL, box=(-20, 20, 0, 20, -3, 3),
       size='40 x 6 x 20, underside 14, 32 clear',
       recipe='mass Slate (towers, deck, braces), trim Rust (truss chords, posts, diagonals, the two lines on the pipe strip), glow three amber lamps on posts',
       notes='Two lattice towers (x 16 to 20 each end, legs 0.8 m at x +-16.4, +-19.6, z +-2.5) carry a 40 m through truss: lower chord 14.0 to 14.6 (nothing lower: 14 m clear over '
             'the 32 m between the towers), deck plate 14.6 to 15.0 (walk top 15), top chord 17.0 to 17.5, posts every 8 m, Warren diagonals. Two 2.6 m lines (axes y 16.55, z +-1.5) run '
             'the full length on sleepers with end flanges; they rise above the chords to 17.9. Three amber lamps on top. S towers and deck (voxels), the span between the towers is D.')
def bridge(lod):
    p = Piece('pipe-bridge-40', 40, 20, 0, 'bridge', roof=True, depth=6)
    ZC = 2.85
    legs = [(sx * 18.0 + o, sz * 2.5) for sx in (-1, 1) for o in (-1.5, 1.5) for sz in (-1, 1)]
    if lod == 2:
        for sx in (-1, 1):
            box(p, sx * 18.0 - 2.0, sx * 18.0 + 2.0, 0, BR_UNDER, -2.9, 2.9, 'mass', 'panel', faces='FKLRT')
        box(p, -20, 20, BR_UNDER, BR_DECK, -2.85, 2.85, 'mass', 'plated', faces='FKTBLR')
        for z in (-1.5, 1.5):
            box(p, -20, 20, BR_DECK, BR_DECK + 2.9, z - 1.2, z + 1.2, 'trim', 'pipe', faces='T')
        return p
    for x, z in legs:
        if lod == 0:
            cbox(p, x - 0.5, x + 0.5, 0, 0.5, z - 0.5, z + 0.5, 0.0, 'mass', 'plinth', top=False)
        box(p, x - 0.4, x + 0.4, 0.5 if lod == 0 else 0, BR_UNDER, z - 0.4, z + 0.4, 'mass', 'panel', faces='FKLR')
    for sx in (-1, 1):
        xc = sx * 18.0
        if lod == 0:
            for ya, yb in ((0.5, 7.0), (7.0, BR_UNDER)):
                beam(p, (xc - 1.5, ya + 0.3, -2.5), (xc + 1.5, yb - 0.3, -2.5), 0.3, 'mass', 'panel')   # one diagonal a panel on the z faces
                beam(p, (xc + 1.5, ya + 0.3, 2.5), (xc - 1.5, yb - 0.3, 2.5), 0.3, 'mass', 'panel')
            box(p, xc - 2.0, xc + 2.0, 7.0 - 0.15, 7.0 + 0.15, -2.5, 2.5, 'mass', 'panel', faces='TB')
        else:
            beam(p, (xc - 1.5, 0.5, -2.5), (xc + 1.5, BR_UNDER - 0.3, -2.5), 0.3, 'mass', 'panel')
        box(p, xc - 2.0, xc + 2.0, 13.4, BR_UNDER, -3.0, 3.0, 'mass', 'plated', faces='FKBLR')
    for z in (-ZC, ZC):
        box(p, -20, 20, BR_UNDER, 14.6, z - 0.15, z + 0.15, 'trim', 'trim', faces='FKTBLR')
        box(p, -20, 20, BR_TOP, BR_TOP + 0.5, z - 0.15, z + 0.15, 'trim', 'trim', faces='FKTBLR')
        posts = [-16.0, -8.0, 0.0, 8.0, 16.0]
        for x in posts:
            box(p, x - 0.2, x + 0.2, 14.6, BR_TOP, z - 0.15, z + 0.15, 'trim', 'trim', faces='FKLR')
        if lod == 0:
            for xa, xb in zip(posts, posts[1:]):
                xm = (xa + xb) / 2
                beam(p, (xa, 14.6, z), (xm, BR_TOP, z), 0.25, 'trim', 'trim')
                beam(p, (xm, BR_TOP, z), (xb, 14.6, z), 0.25, 'trim', 'trim')
    box(p, -20, 20, 14.6, BR_DECK, -2.85, 2.85, 'mass', 'plated', faces='TBFKLR' if lod == 0 else 'TFK')
    for z in (-1.5, 1.5):
        r = BR_PIPE_R
        yc = BR_DECK + 0.25 + r
        s = 8 if lod == 0 else 6
        st = line_stations((-20.0, yc, z), X_, UP, [(0.0, r), (40.0, r)])
        sweep(p, st, s, [BARREL])
        if lod == 0:
            collar(p, (-20.0, yc, z), X_, UP, r, s, w=0.2, dr=0.2)
            collar(p, (20.0, yc, z), X_, UP, r, s, w=0.2, dr=0.2, inward=False)
            for x in (-14.0, -4.0, 4.0, 14.0):
                box(p, x - 0.4, x + 0.4, BR_DECK, BR_DECK + 0.3, z - 0.7, z + 0.7, 'mass', 'plinth', faces='FKTLR')
    for x in (-18.0, 0.0, 18.0):
        if lod == 0:
            box(p, x - 0.25, x + 0.25, BR_TOP + 0.5, 19.2, -0.25, 0.25, 'trim', 'trim', faces='FKLR')
            box(p, x - 0.25, x + 0.25, 19.2, 20.0, -0.25, 0.25, 'glow', 'glow', faces='FKTLR')
    return p


# ---------------------------------------------------------------- the hot-blast stove
STV_R, STV_SHELL, STV_DOME = 5.0, 32.0, 12.0


@piece('stove-unit', w=12, depth=12, h=44, truth='S', budget=(1800, 600, 160), lods=[0, 1, 2], pal=PAL_WORKS, box=(-6, 6, 0, 44, -6, 6),
       size='12 x 12 x 44', recipe='mass Soot rust (plinth, shell, dome), trim Gunmetal (belts, platforms, rails, ladder, burner box, flue stubs), glow two burner slits',
       notes='A domed hot-blast stove: plinth R 5.6 (0 to 1.2), shell R 5.0 to y 32, ellipsoidal dome to 44, three belts, ring platforms at y 18 and 30 (R 6.0, rails), a fixed ladder '
             'on the +z side (1.2 m rungs), a burner box on the -z side with two amber slits, and two flue stubs (R 1.6, flanged) on the +-x faces at y 1.75, so a stove-flue-arch '
             'joins a row on a 24 m pitch. Rows of 4 to 8. S base: voxels are the plinth and lower shell to y 16; the rest is view only. The three code-built stoves stay as backdrop.')
def stove(lod):
    p = Piece('stove-unit', 12, 44, 0, 'tower', roof=True, depth=12)
    sides = (16, 12, 8)[lod]
    a0 = 0.0 if lod != 1 else 0.0
    R = STV_R
    PL = ('mass', 'plinth', False, 'around', 1)
    FL = ('mass', 'plinth', False, 'around', 1)
    pl = [(0.0, 5.6), (1.2, 5.6), (1.2, R)]
    if lod == 2:
        prof = [(0.0, 5.6), (2.0, 5.6), (2.0, R), (STV_SHELL, R), (38.0, 3.6), (44.0, 0.5)]
        segs = [PL, FL, ('mass', 'plated', False, 'along', 2), ('mass', 'plated', False, 'along', 2), ('mass', 'plated', False, 'along', 2)]
        st = line_stations((0, 0, 0), UP, X_, prof)
        sweep(p, st, sides, segs)
        disc_up(p, 0.5, 44.0, sides, 'trim', 'trim')
        box(p, -1.5, 1.5, 0.0, 4.0, -6.0, -5.0, 'trim', 'plated', faces='FKTLR')
        return p
    prof, segs = list(pl), [PL, FL]
    barrel_seg = ('mass', 'plated', True, 'along', 2) if lod == 0 else ('mass', 'plated', False, 'along', 2)
    belts = (8.0, 16.0, 24.0)
    y = 1.2
    for b in belts:
        prof += [(b, R)]; segs += [barrel_seg]
        prof += [(b, R + 0.25), (b + 0.6, R + 0.25), (b + 0.6, R)]
        segs += [ANN, BAND, ANN] if lod == 0 else [None, BAND, None]
        y = b + 0.6
    prof += [(STV_SHELL, R)]; segs += [barrel_seg]
    ths = (0.0, 25.0, 50.0, 70.0, 85.0) if lod == 0 else (0.0, 40.0, 75.0)
    for i, th in enumerate(ths[1:]):
        t = math.radians(th)
        prof += [(STV_SHELL + STV_DOME * math.sin(t), R * math.cos(t))]
        segs += [('mass', 'plated', False, 'along', 2)]
    st = line_stations((0, 0, 0), UP, X_, prof)
    sweep(p, st, sides, segs)
    ytop, rtop = prof[-1]
    # the top nozzle, a 1.0 m collar and a lid
    disc_up(p, rtop, ytop, sides, 'trim', 'trim')
    # ring platforms
    for yp in (18.0, 30.0):
        platform_ring(p, R, 6.0, yp, 0.3, sides, lod=lod, rail=(lod == 0), posts=8)
    # ladder on the +z side up to the top platform
    ladder(p, 0.0, R + 0.35, 1.2, 31.0, rung=1.2, w=0.7, lod=lod if lod == 0 else 1)
    # burner box on the -z side, two glow slits
    box(p, -1.8, 1.8, 1.2, 5.6, -5.95, -R + 0.1, 'trim', 'plated', faces='FKTLR')
    if lod == 0:
        for sx in (-0.9, 0.9):
            box(p, sx - 0.3, sx + 0.3, 2.6, 4.2, -5.95 - 0.0, -5.9, 'glow', 'glow', faces='K')
        box(p, -1.8, 1.8, 5.6, 6.1, -5.95, -R + 0.1, 'trim', 'trim', faces='FKTLR')
    # flue stubs on the +-x faces at y 1.75
    for sx in (-1, 1):
        c = (sx * 5.0, 1.75, 0.0)
        T = (sx, 0.0, 0.0)
        st2 = line_stations(c, T, UP, [(0.0, 1.6), (0.7, 1.6)])
        sweep(p, st2, 10 if lod == 0 else 8, [('trim', 'pipe', True, 'along', 2)])
        collar(p, (sx * 6.0, 1.75, 0.0), T, UP, 1.6, 10 if lod == 0 else 8, w=0.3, dr=0.15, inward=False, outer_face=False)
        if lod < 2:
            cap(p, line_stations((sx * 6.0, 1.75, 0.0), T, UP, [(0.0, 1.6)])[0], 10, 1)
    return p


@piece('stove-flue-arch', w=12, depth=3.5, h=8, truth='D', budget=(430, 120, 32), lods=[0, 1, 2], pal=PAL_WORKS, box=(-6, 6, 0, 8, -1.75, 1.75),
       size='12 x 3.5 x 8', recipe='trim Gunmetal (flue barrel on the pipe strip, collars, strap), mass Soot rust (plated band at the crown)',
       notes='A curved flue of 3.2 m bore running along x from a flange at x -6 to one at x +6, both centred at y 1.75 (the stove-unit stub height), rising in a raised-cosine '
             'hump to a crown at y 6.25 (outer top 7.85). Joins two stove-units 24 m apart (their stub faces are 12 m apart). D: no voxels; the span is view only.')
def flue_arch(lod):
    p = Piece('stove-flue-arch', 12, 8, 0, 'pipe', roof=True, depth=3.5)
    sides = (12, 6, 4)[lod]
    n = (10, 5, 3)[lod]
    r = 1.6

    def fn(u):
        x = -6.0 + 12.0 * u
        y = 1.75 + 4.5 * (1 - math.cos(2 * math.pi * u)) / 2
        dy = 4.5 * math.pi * math.sin(2 * math.pi * u)
        return (x, y, 0.0), (12.0, dy, 0.0)
    st = path_stations(fn, 0.0, 1.0, n, r, Z_)
    sweep(p, st, sides, [('trim', 'pipe', True, 'along', 2)] * n)
    cap(p, st[0], sides, -1); cap(p, st[-1], sides, 1)
    if lod == 1:
        collar(p, (-6.0, 1.75, 0.0), X_, Z_, r, sides, w=0.3, dr=0.15) if False else None
    if lod == 0:
        collar(p, (-6.0, 1.75, 0.0), X_, Z_, r, sides, w=0.3, dr=0.15)
        collar(p, (6.0, 1.75, 0.0), X_, Z_, r, sides, w=0.3, dr=0.15, inward=False)
        mid = st[n // 2]
        sweep(p, [station(add_(mid['c'], (-0.5, 0, 0)), (1, 0, 0), Z_, r + 0.12, 0.0), station(add_(mid['c'], (0.5, 0, 0)), (1, 0, 0), Z_, r + 0.12, 1.0)],
              sides, [('mass', 'plated', True, 'around', 1)])
    return p


def add_(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])


# ---------------------------------------------------------------- the 90 m chimney
@piece('chimney-thin-90', w=4, depth=4, h=90, truth='S', budget=(320, 90, 28), lods=[0, 1, 2], pal=PAL_WORKS, box=(-2, 2, 0, 90, -2, 2),
       size='4 x 4 x 90', recipe='mass Soot rust (plinth, riveted shaft on the plated strip), trim Gunmetal (belt, platform rings, ladder, lip), glass the dark throat, glow three obstruction lamps',
       notes='A thin riveted stack: plinth R 2.0 (0 to 3), shaft tapering R 1.6 to 1.15, one belt at y 46, platform rings (R 2.0) at y 58 and 78, a fixed ladder on the +z side '
             '(rungs 1.2 m up to 12 m, then every 6 m), a flared lip, a dark throat, three amber lamps (two on the top lip, one on the lower ring). S: a 3 x 3 voxel column.')
def chimney(lod):
    p = Piece('chimney-thin-90', 4, 90, 0, 'tower', roof=True, depth=4)
    sides = (10, 8, 4)[lod]
    PL = ('mass', 'plinth', False, 'around', 1)
    r = lambda y: 1.6 - 0.45 * (y - 3.0) / 85.0
    if lod == 2:
        prof = [(0.0, 2.0), (3.0, 1.8), (88.0, 1.15), (90.0, 1.5)]
        segs = [PL, ('mass', 'plated', False, 'along', 2), ('trim', 'trim', False, 'along', 1)]
        sweep(p, line_stations((0, 0, 0), UP, X_, prof), sides, segs)
        disc_up(p, 1.5, 90.0, sides, 'trim', 'trim')
        return p
    prof = [(0.0, 2.0), (3.0, 2.0), (3.0, r(3.0))]
    segs = [PL, PL]
    if lod == 0:
        prof += [(46.0, r(46.0)), (46.0, r(46.0) + 0.18), (46.5, r(46.5) + 0.18), (46.5, r(46.5)), (88.0, r(88.0))]
        segs += [('mass', 'plated', True, 'along', 2), None, BAND, ANN, ('mass', 'plated', True, 'along', 2)]
        prof += [(89.6, 1.5)]
        segs += [('trim', 'trim', False, 'along', 1)]
    else:
        prof += [(88.0, r(88.0)), (89.6, 1.5)]
        segs += [('mass', 'plated', False, 'along', 2), ('trim', 'trim', False, 'along', 1)]
    sweep(p, line_stations((0, 0, 0), UP, X_, prof), sides, segs)
    disc_up(p, 1.5 if False else 1.2, 89.6, sides, 'glass', 'trim')
    for yp in (58.0, 78.0):
        if lod == 0:
            platform_ring(p, r(yp), 2.0, yp, 0.25, sides, lod=1, rail=False, posts=0)
        else:
            disc_up(p, 2.0, yp, sides, 'trim', 'trim')
    if lod == 0:
        ladder(p, 0.0, r(3.0) + 0.3, 3.0, 78.0, rung=6.0, w=0.6, lod=1)
        for y in [3.0 + 1.2 * k for k in range(1, 11)]:
            box(p, -0.3, 0.3, y - 0.04, y + 0.04, r(y) + 0.26, r(y) + 0.34, 'trim', 'trim', faces='FT')
        box(p, 1.0, 1.4, 89.6, 90.0, -0.2, 0.2, 'glow', 'glow', faces='FKTLR')
        box(p, -1.4, -1.0, 89.6, 90.0, -0.2, 0.2, 'glow', 'glow', faces='FKTLR')
        box(p, -0.2, 0.2, 58.0 + 0.25, 58.0 + 0.65, 1.6, 2.0, 'glow', 'glow', faces='FKTLR')
    else:
        box(p, -0.3, 0.3, 89.6, 90.0, -0.3, 0.3, 'glow', 'glow', faces='T') if lod == 1 else None
    return p


# ---------------------------------------------------------------- voxels (S pieces)
def vox_spec(pid):
    if pid == 'pipe-sea-16':
        sh = [('seg', (-8.0, y, z), (8.0, y, z), r + 0.1) for y, z, r in zip(PS_Y, PS_Z, PS_R)]
        sh += [('box', x - 0.5, x + 0.5, 0, y, z - r * 0.8, z + r * 0.8) for y, z, r in zip(PS_Y, PS_Z, PS_R) for x in (-4.0, 4.0)]
        sh += [('seg', (1.5, 5.1, -8.0), (1.5, 5.1, 8.0), 0.8)]
        return (-8, 0, -8), (8, 6, 8), sh
    if pid == 'pipe-sea-16-turn':
        sh = []
        for y, r, t in zip(PS_Y, PS_R, PS_T):
            pts = [(-8.0 + t * math.sin(a), y, 8.0 - t * math.cos(a)) for a in [k * math.pi / 2 / 12 for k in range(13)]]
            sh += [('seg', a, b, r + 0.1) for a, b in zip(pts, pts[1:])]
        return (-8, 0, -8), (8, 6, 8), sh
    if pid == 'pipe-sea-16-riser':
        sh = []
        xl = RISE_XS + RISE_R
        for y, r, z in zip(PS_Y, PS_R, PS_Z):
            sh += [('seg', (-8.0, y, z), (RISE_XS, y, z), r + 0.1)]
            pts = [(RISE_XS + RISE_R * math.sin(a), y + RISE_R * (1 - math.cos(a)), z) for a in [k * math.pi / 2 / 6 for k in range(7)]]
            sh += [('seg', a, b, r + 0.1) for a, b in zip(pts, pts[1:])]
            sh += [('seg', (xl, y + RISE_R, z), (xl, RISE_TOP, z), r + 0.1)]
        sh += [('box', RACK_X - 0.3, RACK_X + 0.3, 0, 13.4, zz - 0.3, zz + 0.3) for zz in (-7.6, 7.6)]
        return (-8, 0, -8), (8, 14, 8), sh
    if pid == 'pipe-pier-12':
        return (-2, 0, -3), (2, 12, 3), [('box', -1.5, 1.5, 0, 8.5, -3.0, -1.7), ('box', -1.5, 1.5, 0, 8.5, 1.7, 3.0), ('box', -1.5, 1.5, 8.5, 12.0, -3.0, 3.0)]
    if pid == 'pipe-bridge-40':
        sh = [('box', sx * 18.0 + o - 0.4, sx * 18.0 + o + 0.4, 0, BR_UNDER, z - 0.4, z + 0.4) for sx in (-1, 1) for o in (-1.5, 1.5) for z in (-2.5, 2.5)]
        sh += [('box', sx * 18.0 - 2.0, sx * 18.0 + 2.0, 13.4, BR_DECK, -3.0, 3.0) for sx in (-1, 1)]
        sh += [('box', -20, 20, 14.6, BR_DECK, -2.85, 2.85)]
        return (-20, 0, -3), (20, 20, 3), sh
    if pid == 'stove-unit':
        return (-6, 0, -6), (6, 16, 6), [('seg', (0.0, 0.5, 0.0), (0.0, 15.5, 0.0), 5.2)]
    if pid == 'chimney-thin-90':
        return (-2, 0, -2), (2, 90, 2), [('box', -1.3, 1.3, 0, 90, -1.3, 1.3)]
    return None


# ---------------------------------------------------------------- the scene for the sheet (a street, the works around it)
def build(pid, lod): return PIECES[pid]['fn'](lod)


EXTRA = {}


def scene(S):
    """A 24 m street along z; the stove row on the +x side with flue arches; the pipe sea on the -x side (a straight, a turn and a rise);
    a pipe bridge over the street; a giant pipe on piers over the street; the chimneys behind. The mech walks the street toward the bridge."""
    dk = S.dark
    S.cube(-120, 120, -0.05, 0.0, -140, 90, '#23263a' if dk else '#6b7083')
    S.cube(-12, 12, -0.04, 0.01, -140, 90, '#2b2f45' if dk else '#555a6c')
    for x in (-12.2, 11.8):
        S.cube(x, x + 0.4, 0.0, 0.2, -140, 90, '#3a3f57' if dk else '#8d92a3')
    for z in (32.0, 8.0, -16.0, -40.0):                           # the stove row, ladders toward the street (yaw -90: +x along z, +z toward -x)
        S.put('stove-unit', 0, 28.0, 0, z, yaw=-90)
    for z in (20.0, -4.0, -28.0):
        S.put('stove-flue-arch', 0, 28.0, 0, z, yaw=-90)
    S.put('pipe-bridge-40', 0, 0, 0, -8.0)                        # across the street, towers 4 m off the kerbs
    for x in (-8.0, 8.0):                                         # a giant pipe over the street on piers
        S.put('giant-pipe-16', 0, x, 10.25, -62.0)
    for x in (-14.0, 14.0):
        S.put('pipe-pier-12', 0, x, 0, -62.0)
    S.put('pipe-sea-16', 0, -52.0, 0, 24.0); S.put('pipe-sea-16', 0, -36.0, 0, 24.0); S.put('pipe-sea-16-riser', 0, -20.0, 0, 24.0)
    S.put('pipe-sea-16', 0, -52.0, 0, -32.0); S.put('pipe-sea-16-turn', 0, -36.0, 0, -32.0); S.put('pipe-sea-16', 0, -36.0, 0, -16.0, yaw=-90)
    S.put('giant-pipe-tee', 0, 30.0, 0, -62.0); S.put('giant-pipe-riser-16', 0, 30.0, 8.0, -62.0 + 4.0) if False else None
    for x, z, k in ((-28.0, -110.0, 1), (-8.0, -118.0, 1), (16.0, -112.0, 1), (44.0, -100.0, 1)):
        S.put('chimney-thin-90', 0, x, 0, z)
    S.mech(2, 46, face=-1)
    S.person(8, 50); S.person(-9, 20)
    return {'game': ((2, 6.0, 46), 0), '34': ((0, 12, -10), 150, 36, 22)}


# ---------------------------------------------------------------- seal
# Close every opening a camera can see (hall/seal_common.py, shared by the three ASSET-106 packages), so no back face shows from outside.
sys.path.insert(0, os.path.join(os.path.dirname(HERE), 'hall'))
import seal_common as SEAL
for _pid, _m in PIECES.items():
    _m['fn'] = SEAL.sealed(_m['fn'], _pid)


# ---------------------------------------------------------------- run
def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    only = argv[argv.index('--only') + 1].split(',') if '--only' in argv else None
    out = os.path.abspath(argv[argv.index('--out') + 1]) if '--out' in argv else os.path.join(K.REPO, 'art', 'drafts', 'ASSET-106', 'meshes', 'megaworks')
    table = json.load(open(TABLE)) if (only and os.path.exists(TABLE)) else {}
    errors = []
    K.clear_scene()
    for pid, m in PIECES.items():
        if only and pid not in only: continue
        row = {'asset': 'ASSET-106', 'kind': 'megaworks', 'truth': m['truth'], 'w': m['w'], 'depth': m['depth'], 'h': m['h'],
               'frame': 'free-standing: +x along, +y up, +z across; origin at the footprint centre on y 0',
               'atlas': 'foundry-kit-f-trim.jpg', 'dir': 'FoundryKit/Megaworks', 'round': 'r1', 'status': 'review'}
        files = []
        for lod in m['lods']:
            B._G[0] = 0
            p = m['fn'](lod)
            errs = check_box(p, m['box'])
            if errs: errors.append('%s lod%d: %s' % (pid, lod, errs))
            name = 'kit-f-%s-lod%d' % (pid, lod)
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
            if pid == 'pipe-bridge-40':
                ys = [v[1] for f in p.faces for v in f['pts'] if abs(v[0]) < 15.0]
                if ys and min(ys) < BR_UNDER - 1e-4: errors.append('%s lod%d: a vertex under the 14 m underside between the towers (y %.2f)' % (pid, lod, min(ys)))
            if pid == 'pipe-pier-12':
                if abs(max(v[1] for f in p.faces for v in f['pts']) - 12.0) > 1e-4: errors.append('pier top is not 12.0')
        row['files'] = files
        for k in ('recipe', 'notes'): row[k] = m[k]
        if m['truth'] == 'S':
            lo, hi, shapes = vox_spec(pid)
            size, layers = voxelise(shapes, lo, hi)
            n = sum(r.count('#') for rows in layers.values() for r in rows)
            if n == 0: errors.append('%s: no voxels' % pid)
            row['voxels'] = {'origin': list(lo), 'size': list(size), 'cells': n,
                             'layers_note': 'layers[y] = rows over z (from origin z), chars over x (from origin x); # solid', 'layers': layers}
            row['walkable'] = walk_tops(size, layers, lo)
        table[pid] = row
        print('%-22s %s tri %4s / %4s / %4s  %s' % (pid, m['truth'], row.get('tri0'), row.get('tri1', '-'), row.get('tri2', '-'), m['size']))
    json.dump(table, open(TABLE, 'w'), indent=1, sort_keys=False)
    print('wrote', os.path.relpath(TABLE, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
