"""Build the P4 cranes (ASSET-097) in Blender, headless.

  blender -b -P art/hardlight/kit/foundry/blender/cranes/build_cranes.py [-- --only slewing-crane]

Three cranes, each split into the part that stands (voxels under it, replace mode) and the parts a later view may turn:
  slewing-crane        stepped 10 x 10 plinth with stairs, pedestal, gallery, slew ring          (S)
  slewing-crane-jib    machinery house, counterweight, cab, A-frame, 40 m lattice jib, festoon   (pivot: slew axis)
  slewing-crane-frame  trolley, ropes, lifting frame with two hooks                              (pivot: trolley)
  portal-crane         16 m gauge portal on four legs and bogies, deck 14, pedestal               (S)
  portal-crane-jib     house, cab, A-frame, luffing lattice boom, hook                            (pivot: slew axis; top 30)
  yard-gantry          stop 5 plate store runway: four 2 x 2 legs at 28 x 38 centres, deck 14     (S)
  yard-gantry-bridge   double-girder bridge, end trucks, trolley, hook beam                       (pivot: runway top)

Frame (metr0niks-blender section 2, free-standing structures): metres, +X = world +x, +Z = world +z (forward, the
jib's rest heading), +Y up, origin at the footprint's centre on y = 0; a turning part's origin is its pivot (mount in the
table). Roles in COLOR_0, strips of the F atlas only (no new strip), hard normals, no material. Three authored LODs.

Writes art/drafts/ASSET-097/meshes/kit-f-<id>-lod<n>.glb and art/hardlight/kit/foundry/blender/cranes/cranes-pieces.json.
Exits 1 on a vertex outside its piece's box, a GLB without COLOR_0, TEXCOORD_0 or NORMAL, a GLB triangle count that
differs from the built one, or a count over its budget. Deterministic: no random anywhere.
"""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cranes_common import (K, Piece, cprism, bx, hazard, stair, stair_x, railing, ladder, lattice, festoon, hook, lamp,
                           check_box, hazard_side, hz_box, revolve, band, disc, prism, crect, cbox, ngon, beam)

PIECES = {}


def piece(pid, **meta):
    def reg(fn):
        PIECES[pid] = (fn, meta)
        return fn
    return reg


def P(pid, box):
    (x0, y0, z0), (x1, y1, z1) = box
    p = Piece(pid, x1 - x0, y1 - y0, 0.0, 'crane', roof=True, depth=z1 - z0)
    p.box_ = box
    return p


def octo(p, r, y0, y1, role, strip, top=True, bottom=False, top_role=None, top_strip=None, sides=8):
    prism(p, ngon(0, 0, r, sides, math.pi / sides), y0, y1, role, strip, top=top, bottom=bottom, top_role=top_role, top_strip=top_strip)


# ================================================================ slewing crane (ref-8: kinds of part and scale only)
SC_SLEW_Y = 12.0          # the bearing plane: the jib piece's origin
SC_RAIL_Y = 3.0           # the jib's bottom chord underside, in the jib's frame: the trolley's origin
SC_TROLLEY_Z = (8.0, 40.0)


@piece('slewing-crane', budget=(1400, 500, 150), box=((-5, 0, -5), (5, 12, 5)),
       truth='S', recipe='Plinth: Slate mass (concrete, plinth strip), Ochre trim (rails, stairs, slew ring, hazard), glass gunmetal, kit amber glow',
       voxels=[[-5, 0, -5, 5, 2, 5], [-4, 2, -4, 4, 4, 4], [-3, 4, -3, 3, 12, 3]],
       walkable=[{'rect': [-5, -5, 5, 5], 'y': 2, 'note': 'tier 1 ledge round tier 2'}, {'rect': [-4, -4, 4, 4], 'y': 4, 'note': 'tier 2 round the pedestal'}],
       notes='Stair channel (x 2.4-4, z -0.4..5) and gallery (y 8, r 4.4) are view-only scale cues: the voxels fill the channel; a 6 m mech does not fit a 1.6 m stair. The jib piece mounts at (0, 12, 0).')
def slewing_crane(lod):
    p = P('slewing-crane', ((-5, 0, -5), (5, 12, 5)))
    if lod == 2:
        bx(p, -5, 5, 0, 2, -5, 5, 'mass', 'plinth', faces='FKLRT')
        bx(p, -4, 4, 2, 4, -4, 4, 'mass', 'plinth', faces='FKLRT')
        octo(p, 2.6, 4, 10.6, 'mass', 'plated', sides=6)
        octo(p, 3.0, 10.6, 12, 'trim', 'trim', sides=6, top_role='glass', top_strip='panel')
        return p
    # tier 1 and tier 2, the stair channel cut through both along the +x side (x 2.4-4, from the front to z -0.4)
    t1 = [(-5, -5), (5, -5), (5, 5), (4, 5), (4, -0.4), (2.4, -0.4), (2.4, 5), (-5, 5)]
    t2 = [(-4, -4), (4, -4), (4, -0.4), (2.4, -0.4), (2.4, 4), (-4, 4)]
    if lod == 1:
        cprism(p, t1, 0, 2, 'mass', 'plinth')
        cprism(p, t2, 2, 4, 'mass', 'plinth')
        stair(p, 2.4, 4, 5, -0.4, 0, 4, 4, 'mass', 'plinth')
        octo(p, 2.6, 4, 10, 'mass', 'plated')
        octo(p, 4.4, 7.6, 8, 'trim', 'trim', top_role='trim', top_strip='roof')
        octo(p, 3.2, 10, 11.2, 'mass', 'plated')
        octo(p, 2.8, 11.2, 12, 'glass', 'panel', top=False)
        return p
    # tiers 1 and 2, each with a hazard band at its top on the front face (left of the stair)
    cprism(p, t1, 0, 1.4, 'mass', 'plinth', top=False)
    cprism(p, t1, 1.4, 2, 'mass', 'plinth', skip=(6,))
    hazard(p, (2.4, 1.4, 5.0), (-7.4, 0, 0), (0, 0.6, 0), (0, 0, 1))
    cprism(p, t2, 2, 3.4, 'mass', 'plinth', top=False)
    cprism(p, t2, 3.4, 4, 'mass', 'plinth', skip=(4,))
    hazard(p, (2.4, 3.4, 4.0), (-6.4, 0, 0), (0, 0.6, 0), (0, 0, 1))
    # the stair in the channel: 16 steps of 0.25 from the ground at z 5 to tier 2 at z -0.4 (concrete, plinth strip)
    stair(p, 2.4, 4, 5, -0.4, 0, 4, 16, 'mass', 'plinth')
    railing(p, [(2.4, 4.0), (2.4, -0.4)], 4, spacing=2.2)                  # tier 2's edge over the channel
    railing(p, [(4.0, 4.9), (4.0, -0.4)], 2, spacing=2.7)                  # tier 1's ledge over the channel
    # pedestal: foot flange, column, gallery, collar, slew ring, the dark gap under the turntable
    octo(p, 3.0, 4, 4.8, 'trim', 'trim', top_role='trim', top_strip='trim')
    octo(p, 2.4, 4.8, 10, 'mass', 'plated', top=False)
    octo(p, 4.4, 7.6, 8, 'trim', 'trim', top_role='trim', top_strip='roof', bottom=True)
    r8 = [(4.25 * math.cos(math.pi / 8 + i * math.pi / 4), 4.25 * math.sin(math.pi / 8 + i * math.pi / 4)) for i in range(8)]
    railing(p, r8, 8, closed=True, spacing=3.5, mid=False)
    cprism(p, ngon(0, 0, 3.2, 8, math.pi / 8), 10, 11, 'mass', 'plated', top=True, bottom=True, skip=range(8))
    for i in range(8):                                                      # the collar's eight faces are hazard stripes
        a0 = math.pi / 8 + i * math.pi / 4; a1 = a0 + math.pi / 4
        A = (3.2 * math.cos(a0), 10.0, 3.2 * math.sin(a0)); B = (3.2 * math.cos(a1), 10.0, 3.2 * math.sin(a1))
        am = (a0 + a1) / 2; n = (math.cos(am), 0, math.sin(am))
        hazard(p, A, tuple(B[k] - A[k] for k in range(3)), (0, 1.0, 0), n, w=0.6)
    octo(p, 3.0, 11, 11.4, 'trim', 'trim', top_role='trim', top_strip='trim')
    octo(p, 2.7, 11.4, 12, 'glass', 'panel', top=False)
    # steel stair from tier 2 to the gallery on the -x side, rising toward -z
    stair(p, -3.9, -2.8, 3.9, -0.1, 4, 8, 10, 'trim', 'trim', stringers=0.22)
    # lamps on the column under the gallery, a ladder from tier 1 to tier 2 at the back
    lamp(p, 0, 7.2, 2.6, face='FB'); lamp(p, 0, 7.2, -2.6, face='KB')
    ladder(p, -1.5, -4.15, 2, 4.9, along='x')
    return p


@piece('slewing-crane-jib', budget=(2200, 800, 200), box=((-4.5, 0, -11.5), (4.5, 15.5, 45)),
       truth='D (turning part; rest-pose voxels in voxels_rest if Gen wants the house solid)',
       mount={'parent': 'slewing-crane', 'at': [0, SC_SLEW_Y, 0], 'turns': 'about +Y through its origin (slew)'},
       recipe='Jib: Rust mass (lattice, house, counterweight), Ochre trim (cab roof, railings, hazard, jib head), glass gunmetal (vents, cab glass, festoon cable), kit amber glow (floods)',
       voxels=[], voxels_rest=[[-4, 12, -12, 4, 20, 4]],
       walkable=[{'rect': [-3.5, -8, 3.5, 3], 'y': 7.8, 'note': 'house roof, jib frame (world y 19.8)'}],
       notes='Jib 40 m: lattice from z 3 (house front) to z 43, head to z 45; the bottom chords lie flat at y 3.0 (world 15), so the trolley rides level. Festoon cable under the jib, x 1.0, z 4-28.')
def slewing_crane_jib(lod):
    p = P('slewing-crane-jib', ((-4.5, 0, -11.5), (4.5, 15.5, 45)))
    def sec(t, w0=1.6, w1=1.1, top0=6.8, top1=5.6):
        z = 3.0 + 40.0 * t; w = w0 + (w1 - w0) * t; top = top0 + (top1 - top0) * t; yb = SC_RAIL_Y + 0.225
        return [(-1.6, yb, z), (1.6, yb, z), (w, top, z), (-w, top, z)]
    apex = (0.0, 15.0, -2.5)
    if lod == 2:
        octo(p, 3.0, 0, 0.8, 'trim', 'trim', sides=6, bottom=True)
        bx(p, -3.5, 3.5, 0.8, 7.8, -11, 3, 'mass', 'plated', faces='FKLRT', top_role='trim', top_strip='roof')
        bx(p, 1.6, 3.6, 2.4, 5.2, 3, 5.4, 'mass', 'plated', faces='FLRT', side={'F': ('glow', 'glow')})
        S0, S1 = sec(0), sec(1)
        quads = [(0, 1), (1, 2), (2, 3), (3, 0)]
        for i, j in quads:
            pts = [S0[i], S0[j], S1[j], S1[i]]
            c = tuple(sum(q[k] for q in S0) / 4 for k in range(3)); m = tuple((S0[i][k] + S0[j][k]) / 2 - c[k] for k in range(3))
            p.face(pts, 'mass', 'trim', hint=m)
        bx(p, -1.6, 1.6, 2.6, 6.4, 43, 45, 'trim', 'plated', faces='FKLRTB')
        beam(p, (0, 7.8, -6), apex, 0.5, 'mass', 'trim'); beam(p, (0, 7.8, 1.5), apex, 0.5, 'mass', 'trim')
        beam(p, apex, (0, 5.6, 27), 0.3, 'glass', 'panel')
        return p
    # turntable
    octo(p, 3.2, 0, 0.8, 'trim', 'trim', top=False, bottom=True)
    # house: plated walls with a vent band (dark louvres) on the sides and back, roof on the roof strip
    hb = (-3.5, 3.5, -8.0, 3.0)
    for (y0, y1, role, strip) in ((0.8, 4.4, 'mass', 'plated'), (4.4, 5.8, 'glass', 'roller'), (5.8, 7.8, 'mass', 'plated')):
        if lod == 1 and role == 'glass':
            bx(p, hb[0], hb[1], y0, y1, hb[2], hb[3], 'mass', 'plated', faces='FLRK', side={'L': (role, strip), 'R': (role, strip)})
        elif lod == 1 and y0 < 1:
            bx(p, hb[0], hb[1], y0, y1, hb[2], hb[3], 'mass', 'plated', faces='FLRKB')
        else:
            bx(p, hb[0], hb[1], y0, y1, hb[2], hb[3], 'mass', 'plated', faces='FLRK' + ('B' if y0 < 1 else ''),
               side={k: (role, strip) for k in 'LRK'})
    bx(p, hb[0] - 0.2, hb[1] + 0.2, 7.8, 8.2, hb[2] - 0.2, hb[3] + 0.2, 'trim', 'trim', faces='FKLRB', top_role='trim', top_strip='roof',
       side=None)
    p.face([(hb[0] - 0.2, 8.2, hb[2] - 0.2), (hb[1] + 0.2, 8.2, hb[2] - 0.2), (hb[1] + 0.2, 8.2, hb[3] + 0.2), (hb[0] - 0.2, 8.2, hb[3] + 0.2)],
           'mass', 'roof', hint=(0, 1, 0))
    if lod == 0:
        p.face([(3.52, 0.8, -3.0), (3.52, 0.8, -1.8), (3.52, 2.9, -1.8), (3.52, 2.9, -3.0)], 'trim', 'door', hint=(1, 0, 0))
        railing(p, [(-3.5, -8.0), (3.5, -8.0), (3.5, 3.0), (-3.5, 3.0)], 8.2, closed=True, spacing=3.6, mid=False)
    # counterweight behind the house, hazard on its back and sides
    bx(p, -3.8, 3.8, 0.4, 0.6, -11.0, -8.0, 'mass', 'plated', faces='KLRB')
    p.face([(-3.8, 0.4, -8.0), (3.8, 0.4, -8.0), (3.8, 0.8, -8.0), (-3.8, 0.8, -8.0)], 'mass', 'plated', hint=(0, 0, 1))
    for xa, xb in ((-3.8, -3.5), (3.5, 3.8)):
        p.face([(xa, 0.8, -8.0), (xb, 0.8, -8.0), (xb, 6.6, -8.0), (xa, 6.6, -8.0)], 'mass', 'plated', hint=(0, 0, 1))
    bx(p, -3.8, 3.8, 2.0, 6.6, -11.0, -8.0, 'mass', 'plated', faces='KLRT')
    if lod == 0:
        hz_box(p, -3.8, 3.8, 0.6, 2.0, -11.0, -8.0, 'KLR', '', 'mass', 'plated', w=0.8)
    else:
        bx(p, -3.8, 3.8, 0.6, 2.0, -11.0, -8.0, 'trim', 'trim', faces='KLR')
    # cab: plated box, big window toward the jib, a roof cap, a lamp under it
    bx(p, 1.6, 3.6, 2.4, 5.2, 3.0, 5.4, 'mass', 'plated', faces='LRB')
    bx(p, 1.6, 3.6, 2.4, 3.4, 3.0, 5.4, 'mass', 'plated', faces='F')
    p.face([(1.6, 3.4, 5.4), (3.6, 3.4, 5.4), (3.6, 5.2, 5.6), (1.6, 5.2, 5.6)], 'glow', 'glow', hint=(0, 0.1, 1))
    if lod == 0:
        p.face([(3.62, 3.4, 3.4), (3.62, 3.4, 5.1), (3.62, 4.9, 5.1), (3.62, 4.9, 3.4)], 'glass', 'glazing', hint=(1, 0, 0))
    p.face([(1.6, 5.2, 3.0), (3.6, 5.2, 3.0), (3.6, 5.2, 5.6), (1.6, 5.2, 5.6)], 'trim', 'trim', hint=(0, 1, 0))
    p.face([(1.6, 3.4, 5.4), (1.6, 5.2, 5.6), (1.6, 5.2, 5.4)], 'mass', 'plated', hint=(-1, 0, 0))
    p.face([(3.6, 3.4, 5.4), (3.6, 5.2, 5.4), (3.6, 5.2, 5.6)], 'mass', 'plated', hint=(1, 0, 0))
    # A-frame mast on the roof and the ties: apex to the jib (two pendants) and back to the counterweight
    legs = [(-3.0, -6.5), (3.0, -6.5), (-3.0, 1.5), (3.0, 1.5)] if lod == 0 else [(0.0, -6.5), (0.0, 1.5)]
    for x, z in legs:
        beam(p, (x, 8.2, z), (math.copysign(0.9, x) if x else 0.0, 14.6, apex[2]), 0.5, 'mass', 'trim')
    bx(p, -1.4, 1.4, 14.4, 15.4, apex[2] - 0.6, apex[2] + 0.6, 'trim', 'trim', faces='FKLRB')
    p.face([(-1.4, 15.4, apex[2] - 0.6), (1.4, 15.4, apex[2] - 0.6), (1.4, 15.4, apex[2] + 0.6), (-1.4, 15.4, apex[2] + 0.6)], 'trim', 'trim', hint=(0, 1, 0))
    xs = (-0.9, 0.9) if lod == 0 else (0.0,)
    for x in xs:
        beam(p, (x, 14.6, apex[2] + 0.4), (math.copysign(1.3, x) if x else 0.0, 6.0, 27.0), 0.28, 'glass', 'panel')
        beam(p, (x, 14.6, apex[2] - 0.4), (x, 6.6, -9.6), 0.28, 'glass', 'panel')
    # the jib
    if lod == 0:
        lattice(p, sec, 10, chord=0.45, member=0.28)
    else:
        lattice(p, sec, 5, chord=0.5, member=0.32, bottom=False, top=False, verticals=False)
    # jib head: sheave housing with a hazard band, a beacon post, lamps
    if lod == 1:
        bx(p, -1.7, 1.7, 2.6, 6.4, 42.6, 45.0, 'trim', 'plated', faces='FKLRTB')
    if lod == 0:
        bx(p, -1.7, 1.7, 2.6, 2.8, 42.6, 45.0, 'trim', 'plated', faces='FKLRB')
        hz_box(p, -1.7, 1.7, 2.8, 4.0, 42.6, 45.0, 'F', 'KLR', 'trim', 'plated', w=0.6)
        bx(p, -1.7, 1.7, 4.0, 6.4, 42.6, 45.0, 'trim', 'plated', faces='FKLRT')
        beam(p, (0, 6.4, 44.0), (0, 8.4, 44.0), 0.2, 'trim', 'trim')
        lamp(p, 0, 8.55, 44.0, face='T', s=0.5)
        for z in (14.0, 30.0):
            lamp(p, 0, 2.85, z, face='BLR', s=0.7)
        festoon(p, 1.0, 2.85, 4.0, 28.0, 8, 1.7)
    else:
        festoon(p, 1.0, 2.85, 4.0, 28.0, 3, 1.7, carriers=False)
        lamp(p, 0, 2.85, 30.0, face='B', s=0.8)
    return p


@piece('slewing-crane-frame', budget=(400, 200, 50), box=((-4.6, -13, -1.6), (4.6, 0, 1.6)),
       truth='D', mount={'parent': 'slewing-crane-jib', 'at': [0, SC_RAIL_Y, 30.0], 'travel_z': list(SC_TROLLEY_Z),
                         'note': 'origin on the bottom chords\' underside; slides along the jib z 8-40 and turns with it'},
       recipe='Lifting frame: Ochre trim (trolley, spreader, side bars, hooks), glass gunmetal (ropes, wheels), hazard on the spreader',
       voxels=[], walkable=[],
       notes='At rest (trolley z 30) the hooks hang to world y 2.1: a scale cue at a mech\'s knee, dressing only.')
def slewing_crane_frame(lod):
    p = P('slewing-crane-frame', ((-4.6, -13, -1.6), (4.6, 0, 1.6)))
    if lod == 2:
        bx(p, -1.3, 1.3, -1.6, -0.2, -1.3, 1.3, 'trim', 'plated', faces='FKLRB')
        beam(p, (0, -1.6, 0), (0, -7.0, 0), 0.4, 'glass', 'panel')
        bx(p, -4.2, 4.2, -8.0, -7.0, -0.5, 0.5, 'trim', 'trim', faces='FKLRTB')
        for x in (-3.9, 3.9):
            bx(p, x - 0.25, x + 0.25, -12.0, -8.0, -0.25, 0.25, 'trim', 'trim', faces='FKLR')
        return p
    bx(p, -1.3, 1.3, -1.8, -0.4, -1.4, 1.4, 'trim', 'plated', faces='FKLRTB')
    if lod == 0:
        for x in (-1.6, 1.6):
            for z in (-1.0, 1.0):
                bx(p, x - 0.25, x + 0.25, -0.6, 0.0, z - 0.35, z + 0.35, 'glass', 'panel', faces='FKLRB')
    ropes = [(-0.6, -0.5), (0.6, -0.5), (-0.6, 0.5), (0.6, 0.5)] if lod == 0 else [(-0.6, 0.0), (0.6, 0.0)]
    for x, z in ropes:
        beam(p, (x, -1.8, z), (x * 1.2, -5.8, z), 0.18 if lod == 0 else 0.3, 'glass', 'panel')
    bx(p, -0.9, 0.9, -7.0, -5.8, -0.6, 0.6, 'trim', 'plated', faces='FKLRTB')
    bx(p, -4.2, 4.2, -8.0, -7.0, -0.5, 0.5, 'trim', 'trim', faces='KLRTB')
    if lod == 0:
        hazard(p, (-4.2, -8.0, 0.5), (8.4, 0, 0), (0, 1.0, 0), (0, 0, 1), w=0.7)
    else:
        bx(p, -4.2, 4.2, -8.0, -7.0, -0.5, 0.5, 'trim', 'trim', faces='F')
    for s in (-1, 1):
        x = s * 3.9
        bx(p, x - 0.25, x + 0.25, -11.0, -8.0, -0.3, 0.3, 'trim', 'trim', faces='FKLR')
        if lod == 0:
            beam(p, (x, -8.0, 0), (x - s * 1.6, -7.0, 0), 0.25, 'trim', 'trim')             # knee braces to the spreader
            hook(p, x, -11.0, 0.0, opens=-s, seg=4)
        else:
            hook(p, x, -11.0, 0.0, opens=-s, seg=2, t=0.4)
    return p


# ================================================================ portal crane (16 m gauge, 30 m to the A-frame)
PC_SLEW_Y = 16.0


@piece('portal-crane', budget=(3000, 1000, 300), box=((-9.2, 0, -7.2), (9.2, 16, 7.2)),
       truth='S', recipe='Portal: Rust mass (legs, deck girders), Ochre trim (bogies, deck plate, railings, hazard, ladder), glass gunmetal (deck underside, wheels), kit amber glow (floods under the deck)',
       voxels=[[-9, 0, -7, -7, 12, -3], [7, 0, -7, 9, 12, -3], [-9, 0, 3, -7, 12, 7], [7, 0, 3, 9, 12, 7], [-9, 12, -6, 9, 14, 6], [-3, 14, -3, 3, 16, 3]],
       walkable=[{'rect': [-9, -6, 9, 6], 'y': 14, 'note': 'portal deck, minus the pedestal (x, z -3..3)'}],
       gauge=16, clear_under=12,
       notes='Rails run along z at x +-8 (P1 rail-embed); the clear lane under the portal is x -7.1..7.1, 12 m high. Leg voxel columns are the bogie footprints (2 x 4). The jib piece mounts at (0, 16, 0).')
def portal_crane(lod):
    p = P('portal-crane', ((-9.2, 0, -7.2), (9.2, 16, 7.2)))
    legs = [(-8, -5), (8, -5), (-8, 5), (8, 5)]
    if lod == 2:
        for x, z in legs:
            bx(p, x - 0.9, x + 0.9, 0, 12, z - 0.9, z + 0.9, 'mass', 'plated', faces='FKLR')
        bx(p, -9, 9, 12, 14, -6, 6, 'mass', 'plated', faces='FKLRB', top_role='trim', top_strip='roof', side={'B': ('glass', 'panel')})
        p.face([(-9, 14, -6), (9, 14, -6), (9, 14, 6), (-9, 14, 6)], 'trim', 'roof', hint=(0, 1, 0))
        octo(p, 3.0, 14, 16, 'mass', 'plated', sides=6, top_role='glass', top_strip='panel')
        return p
    c = 0.25 if lod == 0 else 0.0
    for x, z in legs:
        # bogie on the rail: Ochre carriage, dark wheels; a leg tapering from 1.8 at the deck to 1.6 at the bogie
        if lod == 0:
            hz_box(p, x - 0.8, x + 0.8, 0.6, 1.8, z - 2.2, z + 2.2, 'FK', 'LRTB', 'trim', 'plated', w=0.5)
            for zw in (z - 1.4, z + 1.4):
                bx(p, x - 0.5, x + 0.5, 0.0, 0.6, zw - 0.5, zw + 0.5, 'glass', 'panel', faces='FKLRB')
        else:
            bx(p, x - 0.8, x + 0.8, 0.6, 1.8, z - 2.2, z + 2.2, 'trim', 'plated', faces='FKLRTB')
            bx(p, x - 0.5, x + 0.5, 0.0, 0.6, z - 1.9, z + 1.9, 'glass', 'panel', faces='FKLRB')
        cbox(p, x - 0.8, x + 0.8, 1.8, 12.0, z - 0.8, z + 0.8, c, 'mass', 'plated', top=False)
    # portal deck: girders as one box, deck plate on the roof strip (Ochre), dark underside, hazard on the x faces
    if lod == 0:
        hz_box(p, -9, 9, 12, 12.7, -6, 6, 'FK', 'LR', 'mass', 'plated', w=0.9)
        bx(p, -9, 9, 12.7, 14, -6, 6, 'mass', 'plated', faces='FKLR')
    else:
        bx(p, -9, 9, 12, 14, -6, 6, 'mass', 'plated', faces='FKLR')
    p.face([(-9, 12, -6), (9, 12, -6), (9, 12, 6), (-9, 12, 6)], 'glass', 'panel', hint=(0, -1, 0))
    p.face([(-9, 14, -6), (9, 14, -6), (9, 14, 6), (-9, 14, 6)], 'trim', 'roof', hint=(0, 1, 0))
    # bracing: knee braces under the deck and an X on each rail side
    for x, z in legs:
        s = 1 if x < 0 else -1
        beam(p, (x + 0.8 * s, 8.0, z), (x + 4.5 * s, 12.0, z), 0.5, 'mass', 'trim')
    if lod == 0:
        for x in (-8, 8):
            beam(p, (x, 2.0, -4.2), (x, 11.6, 4.2), 0.45, 'mass', 'trim')
            beam(p, (x, 2.0, 4.2), (x, 11.6, -4.2), 0.45, 'mass', 'trim')
    else:
        for x in (-8, 8):
            beam(p, (x, 2.0, -4.2), (x, 11.6, 4.2), 0.5, 'mass', 'trim')
    # pedestal and slew ring on the deck
    octo(p, 3.0, 14, 15.0, 'mass', 'plated', top=False)
    octo(p, 3.2, 15.0, 15.4, 'trim', 'trim', top_role='trim', top_strip='trim', bottom=True)
    octo(p, 2.8, 15.4, 16.0, 'glass', 'panel', top=False)
    if lod == 0:
        railing(p, [(-8.85, -5.85), (8.85, -5.85), (8.85, 5.85), (-8.85, 5.85)], 14, closed=True, spacing=3.0)
        ladder(p, 9.05, -5.0, 1.8, 15.0, along='z')
        for x, z in legs:
            lamp(p, x * 0.75, 11.8, z * 0.8, face='BLR', s=0.8)
    else:
        for x, z in legs[:2]:
            lamp(p, x * 0.75, 11.8, 0, face='B', s=0.8)
    return p


@piece('portal-crane-jib', budget=(2000, 800, 200), box=((-3.6, -14, -9), (3.6, 14, 31)),
       truth='D', mount={'parent': 'portal-crane', 'at': [0, PC_SLEW_Y, 0], 'turns': 'about +Y (slew)', 'luff': 'boom heel (0, 2.5, 2.8), 18 degrees up'},
       recipe='Superstructure: Rust mass (house, boom), Ochre trim (A-frame cap, cab roof, hook block, railings, hazard), glass gunmetal (vents, glass, ropes), kit amber glow',
       voxels=[], voxels_rest=[[-3, 16, -9, 3, 23, 3]],
       walkable=[{'rect': [-3, -6, 3, 2.5], 'y': 6.3, 'note': 'house roof (world 22.3)'}],
       notes='Top of the A-frame at y 14 (world 30). Boom 28 m luffed 18 degrees: tip at z 29.4, world y 27.2; hook block at world 6, hook to world 3.5.')
def portal_crane_jib(lod):
    p = P('portal-crane-jib', ((-3.6, -14, -9), (3.6, 14, 31)))
    a = math.radians(18.0); heel = (0.0, 2.5, 2.8); Lb = 28.0
    d = (0.0, math.sin(a), math.cos(a)); u = (0.0, math.cos(a), -math.sin(a))
    def at(t, ox, oy):
        return (ox, heel[1] + d[1] * Lb * t + u[1] * oy, heel[2] + d[2] * Lb * t + u[2] * oy)
    def sec(t):
        w = 1.2 + (0.6 - 1.2) * t; h = 0.9 + (0.5 - 0.9) * t
        return [at(t, -w, -h), at(t, w, -h), at(t, w, h), at(t, -w, h)]
    tip = at(1.0, 0, 0)
    apex_y, apex_z = 13.4, -1.5
    if lod == 2:
        octo(p, 3.0, 0, 0.8, 'trim', 'trim', sides=6, bottom=True)
        bx(p, -3, 3, 0.8, 6.3, -8.5, 2.5, 'mass', 'plated', faces='FKLRT')
        S0, S1 = sec(0), sec(1)
        for i, j in ((0, 1), (1, 2), (2, 3), (3, 0)):
            c = tuple(sum(q[k] for q in S0) / 4 for k in range(3)); m = tuple((S0[i][k] + S0[j][k]) / 2 - c[k] for k in range(3))
            p.face([S0[i], S0[j], S1[j], S1[i]], 'mass', 'trim', hint=m)
        beam(p, (0, 6.3, -5), (0, apex_y, apex_z), 0.6, 'mass', 'trim'); beam(p, (0, 6.3, 1.5), (0, apex_y, apex_z), 0.6, 'mass', 'trim')
        beam(p, (0, apex_y, apex_z), tip, 0.3, 'glass', 'panel')
        beam(p, tip, (0, -10.0, tip[2]), 0.3, 'glass', 'panel')
        bx(p, -0.7, 0.7, -11.0, -10.0, tip[2] - 0.5, tip[2] + 0.5, 'trim', 'trim', faces='FKLRB')
        return p
    octo(p, 3.0, 0, 0.8, 'trim', 'trim', top=False, bottom=True)
    for (y0, y1, role, strip) in ((0.8, 3.6, 'mass', 'plated'), (3.6, 4.8, 'glass', 'roller'), (4.8, 6.3, 'mass', 'plated')):
        bx(p, -3, 3, y0, y1, -6, 2.5, 'mass', 'plated', faces='FLRK' + ('B' if y0 < 1 else ''), side={k: (role, strip) for k in 'LRK'})
    p.face([(-3, 6.3, -6), (3, 6.3, -6), (3, 6.3, 2.5), (-3, 6.3, 2.5)], 'mass', 'roof', hint=(0, 1, 0))
    if lod == 0:
        bx(p, -3.3, 3.3, 0.5, 0.7, -8.6, -6.0, 'mass', 'plated', faces='KLRB')
        p.face([(-3.3, 0.5, -6.0), (3.3, 0.5, -6.0), (3.3, 0.8, -6.0), (-3.3, 0.8, -6.0)], 'mass', 'plated', hint=(0, 0, 1))
        for xa, xb in ((-3.3, -3.0), (3.0, 3.3)):
            p.face([(xa, 0.8, -6.0), (xb, 0.8, -6.0), (xb, 5.0, -6.0), (xa, 5.0, -6.0)], 'mass', 'plated', hint=(0, 0, 1))
        hz_box(p, -3.3, 3.3, 0.7, 1.9, -8.6, -6.0, 'K', 'LR', 'mass', 'plated', w=0.7)
        bx(p, -3.3, 3.3, 1.9, 5.0, -8.6, -6.0, 'mass', 'plated', faces='KLRT')
    else:
        bx(p, -3.3, 3.3, 0.5, 5.0, -8.6, -6.0, 'mass', 'plated', faces='KLRTB')
        p.face([(-3.3, 0.5, -6.0), (3.3, 0.5, -6.0), (3.3, 0.8, -6.0), (-3.3, 0.8, -6.0)], 'mass', 'plated', hint=(0, 0, 1))
        for xa, xb in ((-3.3, -3.0), (3.0, 3.3)):
            p.face([(xa, 0.8, -6.0), (xb, 0.8, -6.0), (xb, 5.0, -6.0), (xa, 5.0, -6.0)], 'mass', 'plated', hint=(0, 0, 1))
    if lod == 0:
        railing(p, [(-3, -6), (3, -6), (3, 2.5), (-3, 2.5)], 6.3, closed=True, spacing=3.0, mid=False)
        p.face([(3.02, 0.8, -4.0), (3.02, 0.8, -2.8), (3.02, 2.9, -2.8), (3.02, 2.9, -4.0)], 'trim', 'door', hint=(1, 0, 0))
    # cab on the front left, glass toward the boom
    bx(p, -3.2, -1.2, 1.6, 4.6, 2.5, 4.6, 'mass', 'plated', faces='LRB', top_role='trim', top_strip='trim')
    p.face([(-3.2, 4.6, 2.5), (-1.2, 4.6, 2.5), (-1.2, 4.6, 4.6), (-3.2, 4.6, 4.6)], 'trim', 'trim', hint=(0, 1, 0))
    bx(p, -3.2, -1.2, 1.6, 2.6, 2.5, 4.6, 'mass', 'plated', faces='F')
    p.face([(-3.2, 2.6, 4.6), (-1.2, 2.6, 4.6), (-1.2, 4.6, 4.6), (-3.2, 4.6, 4.6)], 'glow', 'glow', hint=(0, 0, 1))
    # A-frame and boom foot
    legs = [(-2.6, -5.0), (2.6, -5.0), (-2.6, 1.5), (2.6, 1.5)] if lod == 0 else [(0, -5.0), (0, 1.5)]
    for x, z in legs:
        beam(p, (x, 6.3, z), (math.copysign(1.2, x) if x else 0.0, apex_y, apex_z), 0.5, 'mass', 'trim')
    bx(p, -1.5, 1.5, apex_y - 0.4, 14.0, apex_z - 0.5, apex_z + 0.5, 'trim', 'trim', faces='FKLRTB')
    bx(p, -1.4, 1.4, 1.0, 3.2, 2.5, 3.4, 'mass', 'plated', faces='FLRT')                   # boom foot block
    if lod == 0:
        lattice(p, sec, 8, chord=0.4, member=0.24)
    else:
        lattice(p, sec, 4, chord=0.45, member=0.3, bottom=False, top=False, verticals=False)
    # tip head, luffing ropes, back stays, hoist rope and hook block
    tx, ty, tz = tip
    bx(p, -0.8, 0.8, ty - 0.9, ty + 0.9, tz - 0.6, tz + 1.0, 'trim', 'plated', faces='FKLRTB')
    xs = (-1.0, 1.0) if lod == 0 else (0.0,)
    for x in xs:
        beam(p, (x, apex_y, apex_z + 0.3), (x * 0.5, ty + 0.5, tz - 0.5), 0.22, 'glass', 'panel')
        beam(p, (x, apex_y, apex_z - 0.3), (x * 1.5, 5.0, -8.0), 0.22, 'glass', 'panel')
    beam(p, (0, ty - 0.9, tz + 0.2), (0, -9.5, tz + 0.2), 0.2, 'glass', 'panel')
    bx(p, -0.8, 0.8, -10.6, -9.5, tz - 0.4, tz + 0.8, 'trim', 'plated', faces='KLRTB')
    if lod == 0:
        hazard_side(p, -0.8, 0.8, -10.6, -9.5, tz - 0.4, tz + 0.8, 'F', w=0.4)
        hook(p, 0.0, -10.6, tz + 0.2, opens=1.0, seg=4, shank=0.8, r=0.5)
        lamp(p, 0, at(0.5, 0, -0.9)[1] - 0.2, at(0.5, 0, -0.9)[2], face='B', s=0.7)
        lamp(p, -2.2, 1.4, 4.6, face='F', s=0.5)
    else:
        bx(p, -0.8, 0.8, -10.6, -9.5, tz - 0.4, tz + 0.8, 'trim', 'plated', faces='F')
        hook(p, 0.0, -10.6, tz + 0.2, opens=1.0, seg=2, shank=0.8, r=0.5, t=0.4)
    return p


# ================================================================ yard gantry (stop 5 plate store, city-planning s12)
YG_DECK = 14.0


@piece('yard-gantry', budget=(2000, 700, 200), box=((-15, 0, -20), (15, 15.2, 20)),
       truth='S', recipe='Runway: Rust mass (legs, runway and end girders), Ochre trim (deck tops, rail, stops, railings, ladder, hazard), plinth concrete at the feet, glass gunmetal (girder undersides, festoon), kit amber glow (yard floods)',
       voxels=[[-15, 0, -20, -13, 14, -18], [13, 0, -20, 15, 14, -18], [-15, 0, 18, -13, 14, 20], [13, 0, 18, 15, 14, 20],
               [-15, 12, -20, -13, 14, 20], [13, 12, -20, 15, 14, 20], [-13, 12, -20, 13, 14, -18], [-13, 12, 18, 13, 14, 20]],
       walkable=[{'rect': [-15, -20, -13, 20], 'y': 14, 'note': 'west runway (crane rail 0.2 proud on its centreline)'},
                 {'rect': [13, -20, 15, 20], 'y': 14, 'note': 'east runway'},
                 {'rect': [-13, -20, 13, -18], 'y': 14, 'note': 'south end girder'}, {'rect': [-13, 18, 13, 20], 'y': 14, 'note': 'north end girder'}],
       world={'stop': 5, 'centre': [261, 305], 'legs': [[246, 285], [274, 285], [246, 323], [274, 323]], 'note': 'leg cells 2 x 2 from those corners: centres (247, 286) .. (275, 324) = pivot +-14, +-19'},
       notes='Legs 1.6 x 1.6 on 2 x 2 concrete feet; the plaza under the runway stays clear to 12 m (knee braces start at 9 m inside the leg lines only).')
def yard_gantry(lod):
    p = P('yard-gantry', ((-15, 0, -20), (15, 15.2, 20)))
    legs = [(-14, -19), (14, -19), (-14, 19), (14, 19)]
    if lod == 2:
        for x, z in legs:
            bx(p, x - 0.8, x + 0.8, 0, 12, z - 0.8, z + 0.8, 'mass', 'plated', faces='FKLR')
        for x in (-14, 14):
            bx(p, x - 1, x + 1, 12, 14, -20, 20, 'mass', 'plated', faces='FKLRB', top_role='trim', top_strip='roof', side={'B': ('glass', 'panel')})
            p.face([(x - 1, 14, -20), (x + 1, 14, -20), (x + 1, 14, 20), (x - 1, 14, 20)], 'trim', 'roof', hint=(0, 1, 0))
        for z in (-19, 19):
            bx(p, -13, 13, 12.5, 14, z - 0.8, z + 0.8, 'mass', 'plated', faces='FKBT')
        return p
    c = 0.2 if lod == 0 else 0.0
    for x, z in legs:
        bx(p, x - 1, x + 1, 0, 0.8, z - 1, z + 1, 'mass', 'plinth', faces='FKLRT')
        if lod == 0:
            hz_box(p, x - 0.8, x + 0.8, 0.8, 2.4, z - 0.8, z + 0.8, 'FKLR', '', 'mass', 'plated', w=0.5)
            cbox(p, x - 0.8, x + 0.8, 2.4, 12.0, z - 0.8, z + 0.8, c, 'mass', 'plated', top=False)
        else:
            cbox(p, x - 0.8, x + 0.8, 0.8, 12.0, z - 0.8, z + 0.8, c, 'mass', 'plated', top=False)
    for x in (-14, 14):
        bx(p, x - 1, x + 1, 12, 14, -20, 20, 'mass', 'plated', faces='FKLR')
        p.face([(x - 1, 12, -20), (x + 1, 12, -20), (x + 1, 12, 20), (x - 1, 12, 20)], 'glass', 'panel', hint=(0, -1, 0))
        p.face([(x - 1, 14, -20), (x + 1, 14, -20), (x + 1, 14, 20), (x - 1, 14, 20)], 'trim', 'roof', hint=(0, 1, 0))
        bx(p, x - 0.2, x + 0.2, 14, 14.2, -20, 20, 'trim', 'trim', faces='LRT')                     # crane rail
        for z in (-19.4, 19.4):
            bx(p, x - 0.5, x + 0.5, 14, 14.8, z - 0.3, z + 0.3, 'trim', 'trim', faces='FKLRT')     # end stops
    for z in (-19, 19):
        p.face([(-13, 14, z - 0.8), (13, 14, z - 0.8), (13, 14, z + 0.8), (-13, 14, z + 0.8)], 'trim', 'roof', hint=(0, 1, 0))
        if lod == 0:
            out = 'F' if z > 0 else 'K'; inn = 'K' if z > 0 else 'F'
            hz_box(p, -13, 13, 12.5, 13.1, z - 0.8, z + 0.8, out, inn + 'B', 'mass', 'plated', w=1.0)
            bx(p, -13, 13, 13.1, 14, z - 0.8, z + 0.8, 'mass', 'plated', faces='FK')
        else:
            bx(p, -13, 13, 12.5, 14, z - 0.8, z + 0.8, 'mass', 'plated', faces='FKB')
    # knee braces (leg to runway along z, leg to end girder along x)
    for x, z in legs:
        sz = -1 if z > 0 else 1; sx = -1 if x > 0 else 1
        beam(p, (x, 9.0, z + 0.8 * sz), (x, 12.0, z + 4.5 * sz), 0.45, 'mass', 'trim')
        if lod == 0: beam(p, (x + 0.8 * sx, 9.0, z), (x + 4.5 * sx, 12.5, z), 0.45, 'mass', 'trim')
    if lod == 0:
        ladder(p, 14.92, -16.5, 0.8, 14.0, along='z')
        railing(p, [(14.9, -19.9), (14.9, 19.9)], 14, spacing=4.0)
        railing(p, [(-14.9, -19.9), (-14.9, 19.9)], 14, spacing=4.0)
        festoon(p, 15.0 - 0.25, 11.8, -17.0, 3.0, 7, 1.4)
        for x in (-14, 14):
            for z in (-9, 9):
                lamp(p, x, 11.8, z, face='BFK', s=0.8)
    else:
        for x in (-14, 14):
            lamp(p, x, 11.8, 0, face='B', s=0.9)
    return p


@piece('yard-gantry-bridge', budget=(1000, 300, 100), box=((-15, -6.5, -2.6), (15, 4.8, 2.6)),
       truth='D', mount={'parent': 'yard-gantry', 'at': [0, YG_DECK + 0.2, 0], 'travel_z': [-17.0, 17.0], 'note': 'origin on the crane rails\' top at x 0; travels along z'},
       recipe='Bridge: Rust mass (girders), Ochre trim (end trucks, trolley, hook beam, hazard), glass gunmetal (wheels, ropes), kit amber glow',
       voxels=[], walkable=[],
       notes='The hook beam hangs to world y 8 (14.2 - 6.2): over a mech\'s head, dressing only. Trolley at x 4 by default (the mesh carries it; a later view may split it).')
def yard_gantry_bridge(lod):
    p = P('yard-gantry-bridge', ((-15, -6.5, -2.6), (15, 4.8, 2.6)))
    tx = 4.0
    if lod == 2:
        for x in (-14, 14):
            bx(p, x - 0.9, x + 0.9, 0.0, 1.4, -2.4, 2.4, 'trim', 'plated', faces='FKLRT')
        bx(p, -13.1, 13.1, 0.4, 2.8, -1.8, 1.8, 'mass', 'plated', faces='FKBTLR')
        bx(p, tx - 1.6, tx + 1.6, 2.8, 4.4, -2.0, 2.0, 'trim', 'plated', faces='FKLRT')
        return p
    for x in (-14, 14):
        if lod == 0:
            hz_box(p, x - 0.9, x + 0.9, 0.3, 1.6, -2.4, 2.4, 'FK', 'LRTB', 'trim', 'plated', w=0.45)
        else:
            bx(p, x - 0.9, x + 0.9, 0.3, 1.6, -2.4, 2.4, 'trim', 'plated', faces='FKLRT')
        bx(p, x - 0.4, x + 0.4, 0.0, 0.3, -1.8, 1.8, 'glass', 'panel', faces='FKLR')
    zs = ((-1.9, -0.7), (0.7, 1.9)) if lod == 0 else ((-1.9, 1.9),)
    for z0, z1 in zs:
        bx(p, -13.1, 13.1, 0.6, 2.8, z0, z1, 'mass', 'plated', faces='FKBLR', top_role='trim', top_strip='roof')
        p.face([(-13.1, 2.8, z0), (13.1, 2.8, z0), (13.1, 2.8, z1), (-13.1, 2.8, z1)], 'trim', 'roof', hint=(0, 1, 0))
    # trolley across the girders, ropes down between them, a hook beam with two hooks
    bx(p, tx - 1.6, tx + 1.6, 2.8, 4.4, -2.0, 2.0, 'trim', 'plated', faces='FKLRT')
    if lod == 0:
        bx(p, tx - 1.0, tx + 0.6, 4.4, 4.8, -1.2, 0.8, 'mass', 'plated', faces='FKLRT')                # hoist drum housing
        lamp(p, tx, 0.45, 0.0, face='B', s=0.6)
        lamp(p, -6.0, 0.45, 0.0, face='B', s=0.6)
    ropes = ((-0.35, -0.3), (0.35, -0.3), (-0.35, 0.3), (0.35, 0.3)) if lod == 0 else ((0.0, 0.0),)
    for x, z in ropes:
        beam(p, (tx + x, 2.8, z), (tx + x, -4.2, z), 0.16 if lod == 0 else 0.3, 'glass', 'panel')
    bx(p, tx - 0.7, tx + 0.7, -5.0, -4.2, -0.5, 0.5, 'trim', 'plated', faces='FKLRTB')
    bx(p, tx - 3.0, tx + 3.0, -5.6, -5.0, -0.4, 0.4, 'trim', 'trim', faces='KLRTB')
    if lod == 0:
        hazard_side(p, tx - 3.0, tx + 3.0, -5.6, -5.0, -0.4, 0.4, 'F', w=0.5)
        for s in (-1, 1):
            hook(p, tx + 2.6 * s, -5.6, 0.0, opens=-s, seg=3, shank=0.3, r=0.4, t=0.3)
    else:
        bx(p, tx - 3.0, tx + 3.0, -5.6, -5.0, -0.4, 0.4, 'trim', 'trim', faces='F')
    return p


# ---------------------------------------------------------------- run
def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    only = argv[argv.index('--only') + 1] if '--only' in argv else None
    out = os.path.join(K.REPO, 'art', 'drafts', 'ASSET-097', 'meshes')
    table_path = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'cranes-pieces.json')
    table = json.load(open(table_path)) if os.path.exists(table_path) else {}
    errors = []
    K.clear_scene()
    for pid, (fn, meta) in PIECES.items():
        if only and pid != only: continue
        budget = meta['budget']
        row = {'kind': 'crane', 'set': 'f', 'asset': 'ASSET-097', 'dir': 'FoundryKit/Cranes', 'pending_id': True}
        for lod in (0, 1, 2):
            p = fn(lod)
            errs = check_box(p, meta['box'])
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
        (x0, y0, z0), (x1, y1, z1) = meta['box']
        row.update({'w': x1 - x0, 'h': y1 - y0, 'depth': z1 - z0,
                    'pivot': 'footprint centre on y 0' if 'mount' not in meta else 'see mount'})
        row.update({k: v for k, v in meta.items() if k != 'budget'})
        table[pid] = row
        print('%-20s tri %5d / %4d / %3d   box %s' % (pid, row['tri0'], row['tri1'], row['tri2'], meta['box']))
        for ob in list(K.bpy.data.objects): K.bpy.data.objects.remove(ob, do_unlink=True)
    table = dict({k: table[k] for k in PIECES if k in table}, **{k: v for k, v in table.items() if v.get('round') == 'r2'})   # r2 rows: build_cranes_r2.py
    with open(table_path, 'w') as f:
        json.dump(table, f, indent=1, sort_keys=True); f.write('\n')
    print('wrote', os.path.relpath(table_path, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
