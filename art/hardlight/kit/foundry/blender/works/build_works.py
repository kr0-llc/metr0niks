"""Build the State war-machine works (ASSET-098, package P5 of design/plans/2026-11-22-foundry-industrial-floor.md) in
Blender, headless.

  blender -b -P art/hardlight/kit/foundry/blender/works/build_works.py [-- --only plate-rack]

Pieces: three giant limbs on cradles, an A-frame plate rack (both in play, S: cover the Gen slice writes as voxels), and,
view only past the edge: the test stand, a 16 m production-line module, the war-machine frame at three build stages,
the finished machine (standing and lying) and a 26 m well wagon. The machine is unnamed State dressing (kr0's open item 4
of the industrial scale plan); its silhouette is slice D's (unity/.../Dressing/Kit/FoundryHeroes.Bay.cs WarMachine: a 56 m
design drawn at 1.1, 61.6 m to the collar), read only here.

Frame: the landmark frame (art/hardlight/kit/foundry/README.md "Landmarks"): metres, +X = world +x, +Z = world +z, +Y
up, pivot at the footprint's lower-left (min x, min z) on the ground. A machine piece faces +Z. Roles in COLOR_0 (mass,
trim, glow, glass and recess), UVs on F atlas strips only (no new strip), hard normals except the joint balls, no material.
Each piece's colour recipe is in works-pieces.json: on the machine, its limbs and plates, trim is State red (GovRed bands
only) and glow is GovRed (lamps); on the equipment, trim is Ochre (hazard bands, stairs) and glow is GovRed (State lamps)
or Sodium (the line's work lights). Hazard bands are geometry (alternating trim and mass), never paint.

Writes (nothing else)
  art/drafts/ASSET-098/meshes/kit-f-<id>-lod<n>.glb
  art/hardlight/kit/foundry/blender/works/works-pieces.json

Exits 1 on a contract break: a vertex outside the piece box, an S piece's vertex outside its voxel boxes, a GLB without
COLOR_0, TEXCOORD_0 or NORMAL, a GLB triangle count that differs from the built one, or a count over budget.
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import works_common as W  # noqa: E402
from works_common import K, D, Xf, STAND, LIE_X, ALONG_X  # noqa: E402
Piece = K.Piece

MK = 1.1                      # slice D's MachineK: the 56 m design drawn at 1.1
IDENT = ((1, 0, 0), (0, 0, 1), (0, 1, 0))   # equipment: design (a, f, h) = piece (x, z, y)
PIECES = {}

MACHINE_RECIPE = {'mass': 'Gunmetal-light armour (Slate in the preview)', 'trim': 'GovRed (State bands only)',
                  'glow': 'GovRed lamps (always lit)', 'glass': 'dark Gunmetal (frame, feet, joints, fists)'}


def piece(pid, budget, truth='view', **meta):
    def reg(fn):
        PIECES[pid] = (fn, budget, truth, meta)
        return fn
    return reg


# ---------------------------------------------------------------- the war machine (slice D's silhouette)
def machine(d, stage, lod):
    """stage 1 skeleton (legs and pelvis), 2 plated legs and the open torso cage, 3 slice D (one arm, one chest plate,
    the lamp bar), 4 finished (closed chest, both arms, pauldrons, the head with red eyes, back pack)."""
    c = (lambda x: x) if lod == 0 else (lambda x: 0.0)
    bs, br = (8, 4) if lod == 0 else (6, 3)

    def ball(a, f, h, r, role='mass', strip='plated'):
        if lod == 2: d.box(a - 0.8 * r, a + 0.8 * r, f - 0.8 * r, f + 0.8 * r, h - 0.8 * r, h + 0.8 * r, role, strip)
        else: d.ball(a, f, h, r, bs, br, role, strip)

    for s in (-1, 1):
        v = s * 7.5
        d.box(v - 3.5, v + 3.5, -4, 9, 0, 4, 'glass', 'panel', c(0.8))                   # foot
        d.box(v - 3, v + 3, 9, 11, 0, 2.5, 'glass', 'panel', c(0.5))                      # toe cap
        if lod == 0:
            for dv in (-2.2, 0.0, 2.2): d.box(v + dv - 0.7, v + dv + 0.7, 11, 12.5, 0, 1.6, 'glass', 'panel')   # claws
        if stage == 1:
            d.box(v - 1.6, v + 1.6, -1.6, 1.6, 4, 21, 'glass', 'panel', c(0.4))           # bare shin strut
            if lod < 2:
                d.box(v - 2.4, v + 2.4, -2.4, 2.4, 4, 5.5, 'mass', 'plated')              # ankle collar
                d.box(v - 2.2, v + 2.2, -2.2, 2.2, 18.5, 20, 'mass', 'plated')            # knee collar
            ball(v, 0, 22.5, 3.6)
            d.box(v - 1.8, v + 1.8, -1.8, 1.8, 25, 31.5, 'glass', 'panel', c(0.4))       # thigh strut
            ball(s * 8, 0, 33.5, 4)
            continue
        d.box(v - 3, v + 3, -3.2, 3.2, 4, 21, 'mass', 'panel', c(0.8))                    # shin
        if lod < 2: d.box(v - 2.4, v + 2.4, 3.2, 4, 6, 20, 'mass', 'plated', c(0.3))      # its front guard
        for by in (9, 15): d.box(v - 3.3, v + 3.3, -3.5, 4.3, by, by + 2, 'trim', 'trim', c(0.9))   # State red bands
        ball(v, 0, 22.5, 3.6)                                                              # knee
        if lod < 2: d.box(v - 2, v + 2, 3, 4.4, 21, 24.5, 'mass', 'plated', c(0.4))       # knee cap
        d.box(v - 3.4, v + 3.4, -3.4, 3.4, 25, 31.5, 'mass', 'panel', c(0.9))             # thigh
        if lod < 2: d.box(v - 2.8, v + 2.8, 3.4, 4.1, 25.5, 30.5, 'mass', 'plated')       # thigh plate
        ball(s * 8, 0, 33.5, 4)                                                            # hip
        if lod == 0:
            d.bar((v + s * 3.6, -1.5, 9), (v + s * 3.8, -1.8, 28), 0.9, 'glass', 'panel')   # knee ram (outboard)
            d.bar((v + s * 3.2, -3.6, 1.2), (v + s * 3.2, -3.6, 8), 0.8, 'glass', 'panel')  # ankle ram (behind)

    if stage == 1:
        d.box(-11, 11, -4, 4, 31, 37, 'glass', 'panel', c(1.0))                           # pelvis frame
        d.box(-1.5, 1.5, -1.5, 1.5, 37, 45, 'glass', 'panel', c(0.4))                     # spine post
        if lod < 2: d.box(-4, 4, -2.5, 2.5, 44, 45.5, 'mass', 'plated')                   # its cap
        return
    d.box(-12, 12, -5, 5, 31, 38, 'mass', 'panel', c(1.2))                                # pelvis
    d.box(-12.4, 12.4, -5.4, 5.4, 31, 32.5, 'trim', 'trim', c(1.3))                       # its red band
    d.box(-4, 4, -3.5, 3.5, 38, 41, 'glass', 'panel')                                     # core
    cu, cv = 6.5, 11.0
    rings = (40, 47, 54)
    if stage in (2, 3):
        for sa in (-1, 1):
            for sf in (-1, 1): d.bar((sa * cv, sf * cu, rings[0]), (sa * cv, sf * cu, rings[2]), 1.2, 'mass', 'panel')
        for ry in (rings if lod < 2 else rings[2:]):
            d.bar((-cv, -cu, ry), (-cv, cu, ry), 1.0, 'mass', 'panel'); d.bar((cv, -cu, ry), (cv, cu, ry), 1.0, 'mass', 'panel')
            d.bar((-cv, -cu, ry), (cv, -cu, ry), 1.0, 'mass', 'panel'); d.bar((-cv, cu, ry), (cv, cu, ry), 1.0, 'mass', 'panel')
        if lod == 0:
            for sa in (-1, 1): d.bar((sa * cv, -cu, rings[0]), (sa * cv, cu, rings[2]), 0.8, 'mass', 'panel')
        d.box(-6, 6, -4, 2, 42, 51, 'glass', 'panel', c(0.5))                             # reactor block
        d.box(-3.5, 3.5, -3, 3, 54, 56, 'glass', 'panel')                                 # collar (no head)
    else:
        d.box(-cv, cv, -cu, cu, 40, 50, 'mass', 'panel', c(1.5))                          # chest
        for s in (-1, 1):
            a0, a1 = sorted((s * 4.5, s * cv))
            d.box(a0, a1, -cu, cu - 1, 50, 54, 'mass', 'panel', c(1.0))                   # upper chest beside the head
        d.box(-6, 6, -8.5, -cu, 42, 52, 'glass', 'panel', c(0.5))                         # back pack
        for s in (-1, 1):
            a0, a1 = sorted((s * 4.6, s * 6.4))
            d.box(a0, a1, -8.2, -6.4, 50, 56, 'glass', 'panel', c(0.3))                   # two exhaust stacks (top = the collar line)
            if lod < 2:
                a0, a1 = sorted((s * 1.0, s * 11.0))
                d.box(a0, a1, 5, 6, 29.5, 36.5, 'mass', 'plated', c(0.3))                 # hip skirt plates
                for la in (12.5, 16.5):                                                   # two small red eyes on each pauldron front
                    a0, a1 = sorted((s * (la - 0.5), s * (la + 0.5)))
                    d.face([(a0, 4.51, 52.2), (a1, 4.51, 52.2), (a1, 4.51, 53.0), (a0, 4.51, 53.0)], (0, 1, 0), 'glow', 'glow')
        if lod < 2:
            for hh in (44, 47, 50): d.box(-5, 5, -8.9, -8.5, hh, hh + 1.2, 'glass', 'panel')   # its vents
        # the head: a squat hood sunk between the shoulders, a dark visor and four small red eyes (top 56 = 61.6 m)
        d.box(-4, 4, -1, 6, 49, 56, 'mass', 'panel', c(1.0))
        d.box(-3.2, 3.2, 6, 6.4, 51.5, 53.5, 'glass', 'panel')
        if lod < 2:
            for ea in (-2.4, -0.8, 0.8, 2.4):
                d.face([(ea - 0.5, 6.41, 52.1), (ea + 0.5, 6.41, 52.1), (ea + 0.5, 6.41, 52.9), (ea - 0.5, 6.41, 52.9)], (0, 1, 0), 'glow', 'glow')
        else:
            d.face([(-3, 6.41, 52.1), (3, 6.41, 52.1), (3, 6.41, 52.9), (-3, 6.41, 52.9)], (0, 1, 0), 'glow', 'glow')
        for s in (-1, 1):                                                                  # chest plates under and over the lamp bar
            a0, a1 = sorted((s * 0.6, s * 10.4))
            d.box(a0, a1, cu, cu + 1, 41, 46.6, 'mass', 'plated', c(0.3))
            a0, a1 = sorted((s * 4.6, s * 10.4))
            if lod < 2: d.box(a0, a1, cu - 1, cu, 49, 53, 'mass', 'plated')
    if stage >= 3:
        # the lamp bar across the chest (a red band on the finished machine, a dark bar on the frame) and six red lamps
        if stage == 3:
            d.box(-cv - 0.5, 0.6, cu - 0.1, cu + 1.1, 46.8, 48.8, 'glass', 'panel')
            d.box(0.6, cv + 0.6, cu - 0.1, cu + 1.1, 41, 53.5, 'mass', 'plated', c(0.3))   # the one chest plate
        else:
            d.box(-cv - 0.3, cv + 0.3, cu - 0.1, cu + 1.2, 46.6, 48.9, 'trim', 'trim', c(0.4))
        lf = cu + 1.21 if stage == 4 else cu + 1.11
        lamps = (-9, -5.5, -2, 2.5, 6, 9.5) if stage == 4 else (-9, -5.5, -2)
        if lod == 2: lamps = lamps[::2]
        for la in lamps:
            d.face([(la - 0.8, lf, 47.2), (la + 0.8, lf, 47.2), (la + 0.8, lf, 48.4), (la - 0.8, lf, 48.4)], (0, 1, 0), 'glow', 'glow')
        if stage == 3 and lod == 0:
            for a0 in (-9, -6, -3.5):                                                     # loose cables from the top ring
                pts = [(a0, cu, 54), (a0 + 0.4, cu + 0.6, 50), (a0 + 0.8, cu - 0.8, 46.5)]
                for p0, p1 in zip(pts, pts[1:]): d.bar(p0, p1, 0.35, 'glass', 'panel')
        sides = (1,) if stage == 3 else (-1, 1)
        if stage == 3: d.box(-14.5 - 0.5, -cv - 0.5, -2.8, 2.8, 48, 53, 'glass', 'panel')   # the empty shoulder mount
        for s in sides:
            A = s * 14.5
            ball(A, 0, 50.5, 4)                                                            # shoulder
            d.box(A - 2.6, A + 2.6, -2.6, 2.6, 38, 47.5, 'mass', 'panel', c(0.7))         # upper arm
            ball(A, 0.6, 36.5, 2.8)                                                        # elbow
            d.box(A - 2.8, A + 2.8, -1.6, 4, 25, 35, 'mass', 'panel', c(0.8))             # forearm
            d.box(A - 3.1, A + 3.1, -1.9, 4.3, 29, 31, 'trim', 'trim', c(0.9))            # its red band
            d.box(A - 3.2, A + 3.2, -2, 4.5, 20, 25, 'glass', 'panel', c(0.8))            # fist
            if lod == 0:
                for fa in (-2.0, 0.0, 2.0): d.box(A + fa - 0.8, A + fa + 0.8, 2.0, 4.2, 17.5, 20, 'glass', 'panel')   # knuckles
            if lod == 0: d.bar((A + s * 2.9, -1.5, 49), (A + s * 3.1, -0.8, 37.5), 0.9, 'glass', 'panel')   # ram
            if stage == 4:
                a0, a1 = sorted((s * 10.5, s * 18.5))
                d.box(a0, a1, -4.5, 4.5, 50.5, 55, 'mass', 'plated', c(1.0))              # pauldron
                d.box(a0 - 0.2, a1 + 0.2, -4.7, 4.7, 49.5, 50.5, 'trim', 'trim', c(1.0))  # its red rim


def machine_piece(pid, stage, lod, lying=False):
    if lying:
        p = Piece(pid, 62, 24, 0.0, 'works', roof=True, depth=42)
        machine(D(p, Xf(LIE_X, MK, (0.0, 8.9 * MK, 21.0))), stage, lod)
    else:
        p = Piece(pid, 42, 56 * MK, 0.0, 'works', roof=True, depth=24)
        machine(D(p, Xf(STAND, MK, (21.0, 0.0, 10.0))), stage, lod)
    return p


MACHINE_META = dict(recipe=MACHINE_RECIPE,
                    pivot='footprint lower-left on the ground; the machine faces +Z; design axis (a, f) = (0, 0) at x 21, z 10',
                    world='past the edge (slice D bay, the line, the test stand): view only, merged into the hero mesh (F + glow)')


@piece('war-machine-finished', (6000, 2000, 600), **MACHINE_META)
def war_machine_finished(lod): return machine_piece('war-machine-finished', 4, lod)


@piece('war-machine-lying', (6000, 2000, 600), recipe=MACHINE_RECIPE,
       pivot='lower-left on the load bed; the head toward +X (sole at x 0, collar at x 61.6), the front up, the back pack on y 0',
       world='the finished machine on its back for the rail load: 61.6 m long, so it rides a rake of three well wagons (78 m) or the train sim box grows (open, plan item 2 row 4)')
def war_machine_lying(lod): return machine_piece('war-machine-lying', 4, lod, lying=True)


for _st in (1, 2, 3):
    def _mk(st):
        @piece('war-machine-stage-%d' % st, (6000, 2000, 600), **MACHINE_META)
        def fn(lod): return machine_piece('war-machine-stage-%d' % st, st, lod)
        return fn
    _mk(_st)


# ---------------------------------------------------------------- giant limbs on cradles (in play, S)
def cradle(d, x0, x1, depth, yc, half, lod):
    """A steel saddle cradle across the limb: a base sill, a saddle under the limb, two cheek posts hugging its sides."""
    zc = depth / 2.0
    if lod == 2:
        d.box(x0, x1, 0.3, depth - 0.3, 0, yc - half, 'glass', 'panel')
        return
    d.box(x0, x1, 0.3, depth - 0.3, 0, 0.6, 'glass', 'panel')
    d.box(x0, x1, zc - half, zc + half, 0.6, yc - half, 'mass', 'plated')
    for z0, z1 in ((0.3, zc - half), (zc + half, depth - 0.3)):
        d.box(x0, x1, z0, z1, 0.6, yc - 0.6, 'glass', 'panel')


def limb(pid, w, depth, h, kind, lod):
    """kind thigh, shin or forearm, lying along +X on two cradles; GovRed only on the bands."""
    p = Piece(pid, w, h, 0.0, 'works', roof=True, depth=depth)
    c = (lambda x: x) if lod == 0 else (lambda x: 0.0)
    yc, zc = h / 2.0 + 0.5, depth / 2.0
    L = D(p, Xf(ALONG_X, 1.0, (0.0, yc, zc)))                       # limb: h along X, a up, f toward +Z
    E = D(p, Xf(IDENT, 1.0, (0.0, 0.0, 0.0)))                       # cradles: piece axes
    bs, br = (8, 4) if lod == 0 else (6, 3)
    def ball(hh, r):
        if lod == 2: L.box(-0.8 * r, 0.8 * r, -0.8 * r, 0.8 * r, hh - 0.8 * r, hh + 0.8 * r, 'mass', 'plated')
        else: L.ball(0, 0, hh, r, bs, br, 'mass', 'plated')
    if kind == 'thigh':
        r = 2.7
        ball(3.0, 3.0)                                                                     # hip ball
        L.box(-r, r, -r, r, 4.0, 11.6, 'mass', 'panel', c(0.9))                            # thigh
        L.box(-2.2, 2.2, r, r + 0.6, 5.0, 10.6, 'mass', 'plated')                          # front plate (toward +Z)
        L.box(-3.0, 3.0, -3.0, 3.0, 8.0, 9.5, 'trim', 'trim', c(1.0))                      # State red band
        for f0, f1 in ((-r, -1.0), (1.0, r)): L.box(-r, r, f0, f1, 11.6, 14.0, 'mass', 'plated', c(0.4))   # knee clevis
        L.box(-1.6, 1.6, -1.0, 1.0, 12.2, 13.4, 'glass', 'panel')                          # pin
        cuts = ((5.0, 6.5), (9.5, 11.0))
    elif kind == 'shin':
        r = 2.7
        ball(2.8, 2.8)                                                                     # knee
        L.box(-r, r, -r, r, 2.5, 10.0, 'mass', 'panel', c(0.8))                            # shin
        L.box(-2.2, 2.2, r, r + 0.7, 3.5, 9.5, 'mass', 'plated')                           # front guard
        for hh in (4.5, 7.5): L.box(-3.0, 3.0, -3.0, 3.0, hh, hh + 1.2, 'trim', 'trim', c(1.0))
        L.box(-2.0, 2.0, -2.0, 2.0, 10.0, 12.0, 'glass', 'panel', c(0.5))                  # ankle stub
        cuts = ((3.5, 5.0), (7.5, 9.0))
    else:
        r = 2.2
        ball(2.3, 2.3)                                                                     # elbow
        L.box(-r, r, -r, r, 2.0, 7.2, 'mass', 'panel', c(0.7))                             # forearm
        L.box(-2.5, 2.5, -2.5, 2.5, 4.5, 5.6, 'trim', 'trim', c(0.8))                      # State red band
        L.box(-1.6, 1.6, -1.6, 1.6, 7.2, 9.0, 'glass', 'panel', c(0.4))                    # wrist stub
        cuts = ((2.5, 3.7), (6.0, 7.2))
    if lod == 0:
        L.bar((1.0, -(r + 0.45), 4.2 if kind != 'forearm' else 3.2), (1.0, -(r + 0.45), w - 3.0), 0.5, 'glass', 'panel')   # hydraulic line on the back
    for x0, x1 in cuts: cradle(E, x0, x1, depth, yc, r, lod)
    return p


LIMB_META = dict(recipe={'mass': 'Gunmetal-light armour', 'trim': 'GovRed (the State band only)', 'glow': '(none)',
                         'glass': 'dark Gunmetal (cradles, joints)'},
                 pivot='footprint lower-left on the ground; the limb along +X', world='parts yard: plate store (stop 5) and the second east hall apron (S cover); also past the edge on the bay quay (view)')


@piece('limb-cradle-thigh', (1200, 400, 120), truth='S', voxel_boxes=[[0, 1, 0, 14, 7, 8], [5, 0, 0, 7, 4, 8], [9, 0, 0, 11, 4, 8]],
       walkable=[{'x0': 0, 'x1': 14, 'z0': 0, 'z1': 8, 'y': 7, 'mesh': 'the thigh top, x 4-11.6, z 1.3-6.7 (hip ball and clevis below it)'}], **LIMB_META)
def limb_thigh(lod): return limb('limb-cradle-thigh', 14, 8, 7, 'thigh', lod)


@piece('limb-cradle-shin', (1200, 400, 120), truth='S', voxel_boxes=[[0, 1, 0, 12, 7, 8], [3, 0, 0, 5, 4, 8], [7, 0, 0, 9, 4, 8]],
       walkable=[{'x0': 0, 'x1': 12, 'z0': 0, 'z1': 8, 'y': 7, 'mesh': 'the shin top, x 2.5-10, z 1.3-6.7'}], **LIMB_META)
def limb_shin(lod): return limb('limb-cradle-shin', 12, 8, 7, 'shin', lod)


@piece('limb-cradle-forearm', (1200, 400, 120), truth='S', voxel_boxes=[[0, 1, 0, 9, 6, 7], [2, 0, 0, 4, 3, 7], [6, 0, 0, 8, 3, 7]],
       walkable=[{'x0': 0, 'x1': 9, 'z0': 0, 'z1': 7, 'y': 6, 'mesh': 'the forearm top, x 2-7.2, z 1.3-5.7'}], **LIMB_META)
def limb_forearm(lod): return limb('limb-cradle-forearm', 9, 7, 6, 'forearm', lod)


# ---------------------------------------------------------------- plate rack (in play, S)
def slab(p, x0, x1, zb, yb, zt, yt, t, side, role, strip):
    """A plate leaning on the A-frame: its inner face from (zb, yb) to (zt, yt), t thick outward in z (side -1 toward z 0)."""
    q = lambda zz, yy, xx: (xx, yy, zz)
    zob, zot = zb + side * t, zt + side * t
    dz, dy = zt - zb, yt - yb
    hn = (0, -dz * side, dy * side)                                                       # outward normal (x, y, z)
    p.face([q(zob, yb, x0), q(zob, yb, x1), q(zot, yt, x1), q(zot, yt, x0)], role, strip, hint=(0, hn[1], hn[2] * 1.0))
    p.face([q(zb, yb, x0), q(zb, yb, x1), q(zt, yt, x1), q(zt, yt, x0)], role, strip, hint=(0, -hn[1], -hn[2]))
    p.face([q(zt, yt, x0), q(zt, yt, x1), q(zot, yt, x1), q(zot, yt, x0)], role, strip, hint=(0, 1, 0))
    for x, sx in ((x0, -1), (x1, 1)):
        p.face([q(zb, yb, x), q(zob, yb, x), q(zot, yt, x), q(zt, yt, x)], role, strip, hint=(sx, 0, 0))


@piece('plate-rack', (600, 200, 60), truth='S', voxel_boxes=[[0, 0, 0, 8, 4, 4], [0, 4, 1, 8, 6, 3]],
       walkable=[{'x0': 0, 'x1': 8, 'z0': 1, 'z1': 3, 'y': 6, 'mesh': 'the ridge beam, 0.5 wide at y 6; the y 4 ledges are voxel steps under the sloped plates'}],
       recipe={'mass': 'Gunmetal-light armour plates', 'trim': 'GovRed (one State band per plate side)', 'glow': '(none)', 'glass': 'dark Gunmetal (A-frames, skids, ridge)'},
       pivot='footprint lower-left on the ground; the ridge along +X', world='parts yard: plate store (stop 5) and the second east hall apron (S cover); past the edge on the bay quay (view)')
def plate_rack(lod):
    p = Piece('plate-rack', 8, 6, 0.0, 'works', roof=True, depth=4)
    d = D(p, Xf(IDENT, 1.0, (0.0, 0.0, 0.0)))
    d.box(0, 8, 0.3, 0.9, 0, 0.4, 'glass', 'panel'); d.box(0, 8, 3.1, 3.7, 0, 0.4, 'glass', 'panel')     # skids
    d.box(0, 8, 1.75, 2.25, 5.6, 6.0, 'glass', 'panel', bottom=lod < 2)                    # ridge beam
    if lod < 2:
        for x in (0.4, 7.6):                                                              # A-frames
            d.bar((x, 0.6, 0.4), (x, 1.9, 5.8), 0.4, 'glass', 'panel')
            d.bar((x, 3.4, 0.4), (x, 2.1, 5.8), 0.4, 'glass', 'panel')
            if lod == 0: d.bar((x, 1.1, 2.6), (x, 2.9, 2.6), 0.3, 'glass', 'panel')
    plates = ((0.7, 2.9, 5.2), (3.0, 5.0, 4.6), (5.1, 7.3, 5.4)) if lod < 2 else ((0.7, 7.3, 5.2),)
    for side in (-1, 1):
        for i, (x0, x1, top) in enumerate(plates):
            zb = 2.0 + side * 1.55; zt = 2.0 + side * (1.55 - (top - 0.4) * 1.3 / 5.4)
            slab(p, x0, x1, zb, 0.4, zt, top, 0.3, side, 'mass', 'plated')
            if (i + (side > 0)) % 2 == 0 and lod == 0:                                     # a State band across every other plate
                hb0, hb1 = 2.4, 3.1
                zb0 = zb + (zt - zb) * (hb0 - 0.4) / (top - 0.4); zb1 = zb + (zt - zb) * (hb1 - 0.4) / (top - 0.4)
                slab(p, x0 + 0.1, x1 - 0.1, zb0 + side * 0.3, hb0, zb1 + side * 0.3, hb1, 0.12, side, 'trim', 'trim')
    return p


# ---------------------------------------------------------------- test stand (view only)
@piece('test-stand', (2500, 900, 250),
       recipe={'mass': 'Slate (legs, girders, decks)', 'trim': 'Ochre (hazard bands on the front girder, the stair)', 'glow': 'GovRed (State beacons and the clamp lamps)', 'glass': 'dark Gunmetal (bracing, clamps, cable looms)'},
       pivot='footprint lower-left on the ground; the open front (+Z) clamps the machine',
       world='past the edge beside the assembly bay (slice D site, x 640-830): view only. Place war-machine-finished with its z 0 at the stand z 18.6 and its x 21 on the stand x 10: the clamps close on its pelvis back')
def test_stand(lod):
    p = Piece('test-stand', 20, 40, 0.0, 'works', roof=True, depth=20)
    d = D(p, Xf(IDENT, 1.0, (0.0, 0.0, 0.0)))
    c = 0.3 if lod == 0 else 0.0
    legs = ((0.2, 2.0, 0.2, 2.0), (18.0, 19.8, 0.2, 2.0), (0.2, 2.0, 18.0, 19.8), (18.0, 19.8, 18.0, 19.8))
    for a0, a1, f0, f1 in legs:
        d.box(a0, a1, f0, f1, 0, 36, 'mass', 'panel', c)
        if lod < 2: d.box(a0 - 0.2, a1 + 0.2, f0 - 0.2, f1 + 0.2, 0, 1.2, 'mass', 'plinth')
    decks = (8, 16, 24, 32) if lod < 2 else (16, 32)
    for y in decks:                                                                       # perimeter decks: back and both sides
        d.box(0, 20, 0, 2.4, y - 0.4, y, 'mass', 'plated', bottom=True)
        d.box(0, 2.4, 2.4, 20, y - 0.4, y, 'mass', 'plated', bottom=True)
        d.box(17.6, 20, 2.4, 20, y - 0.4, y, 'mass', 'plated', bottom=True)
        if lod == 0:
            d.bar((2.4, 2.4, y + 1.1), (17.6, 2.4, y + 1.1), 0.12, 'glass', 'panel')     # rails on the inner edge
            d.bar((2.4, 2.4, y + 1.1), (2.4, 20, y + 1.1), 0.12, 'glass', 'panel')
            d.bar((17.6, 2.4, y + 1.1), (17.6, 20, y + 1.1), 0.12, 'glass', 'panel')
    levels = (0, 8, 16, 24, 32) if lod == 0 else ((0, 16) if lod == 1 else ())
    step = 8 if lod == 0 else 16
    for y0 in levels:                                                                     # X bracing on the back and both sides
        y1 = min(y0 + step, 36)
        for a, b in (((1.1, 1.1), (18.9, 1.1)), ((1.1, 1.1), (1.1, 18.9)), ((18.9, 1.1), (18.9, 18.9))):
            d.bar((a[0], a[1], y0 + 0.5), (b[0], b[1], y1 - 0.5), 0.45, 'glass', 'panel')
            d.bar((b[0], b[1], y0 + 0.5), (a[0], a[1], y1 - 0.5), 0.45, 'glass', 'panel')
    # the header: back and side girders, the front girder in Ochre hazard bands
    d.box(0, 20, 0, 2, 36, 39.2, 'mass', 'panel', bottom=True)
    d.box(0, 2, 2, 18, 36, 39.2, 'mass', 'panel', bottom=True)
    d.box(18, 20, 2, 18, 36, 39.2, 'mass', 'panel', bottom=True)
    if lod < 2: d.hazard(0, 20, 18, 20, 36, 39.2, 2.0, axis='a')
    else: d.box(0, 20, 18, 20, 36, 39.2, 'trim', 'trim')
    # two clamp arms down from the front girder and the clamp beam with its jaw pads (they close on the pelvis back)
    for x in (6, 14):
        d.box(x - 1.2, x + 1.2, 17.6, 20, 31, 36, 'glass', 'panel')
        if lod < 2: d.box(x - 1.6, x + 1.6, 19.2, 20, 31, 33, 'glass', 'panel')
    d.box(3, 17, 18.2, 19.4, 32, 33.6, 'mass', 'plated', bottom=True)
    # beacons (State red) on the four top corners, lamps under the front girder
    corners = ((0.6, 0.6), (18.6, 0.6), (0.6, 18.6), (18.6, 18.6)) if lod < 2 else ((0.6, 18.6), (18.6, 18.6))
    for a, f in corners: d.box(a, a + 0.8, f, f + 0.8, 39.2, 40, 'glow', 'glow')
    if lod < 2:
        for x in (3, 9, 11, 17):
            d.face([(x - 0.6, 18.4, 35.99), (x + 0.6, 18.4, 35.99), (x + 0.6, 19.6, 35.99), (x - 0.6, 19.6, 35.99)], (0, 0, -1), 'glow', 'glow')
    # the stair up the left bay (Ochre flights)
    if lod < 2:
        flights = range(4) if lod == 0 else range(0, 4, 2)
        for k in flights:
            z0, z1 = (4.0, 15.0) if k % 2 == 0 else (15.0, 4.0)
            d.bar((1.2, z0, 8 * k + 0.3), (1.2, z1, 8 * k + 7.7), 1.2, 'trim', 'trim', tw=0.3)
    # cable looms: three over the top from the back girder to the clamp beam, two down to floor boxes
    if lod < 2:
        for x in ((8, 10, 12) if lod == 0 else (10,)):
            pts = W.sag((x, 36, 2), (x, 33.6, 18.4), 5.0, 6 if lod == 0 else 3)
            for p0, p1 in zip(pts, pts[1:]): W.bar_piece(p, p0, p1, 0.6, 'glass', 'panel')
        for x, xb in ((6, 4.0), (14, 16.0)):
            pts = [(x, 31.0, 19.0), (x + (xb - x) * 0.3, 18.0, 19.2), (xb, 6.0, 19.0), (xb, 1.4, 18.6)]
            for p0, p1 in zip(pts, pts[1:]): W.bar_piece(p, p0, p1, 0.5, 'glass', 'panel')
            d.box(xb - 1.0, xb + 1.0, 17.4, 19.6, 0, 1.4, 'mass', 'plated')               # junction box
    return p


# ---------------------------------------------------------------- production-line module (view only)
@piece('line-module', (1500, 500, 150),
       recipe={'mass': 'Slate (track beds, girder, hoist)', 'trim': 'Ochre (hazard edges, hoist bands)', 'glow': 'Sodium (the line work lights)', 'glass': 'dark Gunmetal (rails, flange, trolley, hangers, festoon)'},
       pivot='footprint lower-left on the bay floor; the track along +X, 16 m a module; the overhead line hangs from the bay truss at y 72',
       world='inside the slice D bay along its axis (eave 73): view only, merged into the hero mesh. A frame stands on the two beds (its feet at z 5.75 and 22.25): turn war-machine-stage-n 90 degrees so it faces down the line (+X) and put its design axis (its x 21, z 10) on the line centre z 14 at the station, 0.4 up on the beds; stations every 32 m (two modules)')
def line_module(lod):
    p = Piece('line-module', 16, 72, 0.0, 'works', roof=True, depth=28)
    d = D(p, Xf(IDENT, 1.0, (0.0, 0.0, 0.0)))
    for zc in (14 - 8.25, 14 + 8.25):
        d.box(0, 16, zc - 4, zc + 4, 0, 0.4, 'mass', 'plinth', top_strip='plated')       # cast track bed
        if lod < 2:
            for zr in (zc - 3.4, zc + 3.4): d.box(0, 16, zr - 0.2, zr + 0.2, 0.4, 0.75, 'glass', 'panel')   # rails
        out = zc - 4.6 if zc < 14 else zc + 4.0                                           # hazard edge outside each bed
        n = 16 if lod == 0 else (8 if lod == 1 else 0)
        for k in range(n):
            x0, x1 = 16.0 * k / n, 16.0 * (k + 1) / n
            role = 'trim' if k % 2 == 0 else 'mass'
            d.face([(x0, out, 0.03), (x1, out, 0.03), (x1, out + 0.6, 0.03), (x0, out + 0.6, 0.03)], (0, 0, 1), role, 'trim' if role == 'trim' else 'plinth')
    if lod < 2: d.box(0, 16, 12.5, 15.5, 0, 0.15, 'glass', 'panel')                       # cable duct cover
    # the overhead line: a box girder with a bottom flange, hung from the truss
    d.box(0, 16, 12, 16, 63, 66, 'mass', 'plated', bottom=True)
    if lod < 2: d.box(0, 16, 13, 15, 62.4, 63, 'glass', 'panel', bottom=True)
    hangers = ((4, 13), (4, 15), (12, 13), (12, 15)) if lod < 2 else ((4, 14), (12, 14))
    for x, z in hangers: d.bar((x, z, 66), (x, z, 71.4), 0.4, 'glass', 'panel')
    d.box(0, 16, 13.4, 14.6, 71.4, 72, 'glass', 'panel', bottom=True)                     # truss bottom chord stub
    # a tool carrier: trolley, ropes, a hoist block in hazard bands, its hook
    d.box(6, 10, 12.6, 15.4, 61, 62.4, 'glass', 'panel', bottom=True)
    if lod < 2:
        for x in (7.5, 8.5): d.bar((x, 14, 58.5), (x, 14, 61), 0.2, 'glass', 'panel')
        d.hazard(7, 9, 13, 15, 56, 58.5, 0.5, axis='h')
        d.box(7.6, 8.4, 13.6, 14.4, 54.5, 56, 'glass', 'panel')
    else:
        d.box(7, 9, 13, 15, 56, 61, 'mass', 'plated')
    # Sodium work lights under the flange
    for x in ((2, 6, 10, 14) if lod < 2 else (4, 12)):
        y = 62.39 if lod < 2 else 62.99
        d.face([(x - 0.6, 13.6, y), (x + 0.6, 13.6, y), (x + 0.6, 14.4, y), (x - 0.6, 14.4, y)], (0, 0, -1), 'glow', 'glow')
    if lod == 0:                                                                          # a power festoon along the girder
        pts = W.sag((0.3, 64.6, 16.4), (15.7, 64.6, 16.4), 1.6, 8)
        for p0, p1 in zip(pts, pts[1:]): W.bar_piece(p, p0, p1, 0.3, 'glass', 'panel')
    return p


# ---------------------------------------------------------------- well wagon (view only)
@piece('well-wagon', (600, 200, 60),
       recipe={'mass': 'Slate (decks, well girders, saddles)', 'trim': 'Ochre (hazard buffer beams)', 'glow': 'GovRed (State marker lamps)', 'glass': 'dark Gunmetal (bogies, wheels, well floor, buffers)'},
       pivot='footprint lower-left on the rail head; +X along the track; couple wagons end to end at 26 m',
       world='the spur train at stop 3 (dressing on the sim train view, never hashed) and a second train past the south edge; war-machine-lying spans three wagons (saddles at x 10 and 16 of each)')
def well_wagon(lod):
    p = Piece('well-wagon', 26, 2, 0.0, 'works', roof=True, depth=4)
    d = D(p, Xf(IDENT, 1.0, (0.0, 0.0, 0.0)))
    Wd = D(p, Xf(((1, 0, 0), (0, 1, 0), (0, 0, 1)), 1.0, (0.0, 0.0, 0.0)))               # (a, f, h) = (x, y, z): prisms along Z
    for x0, x1 in ((1.5, 6.5), (19.5, 24.5)):
        d.box(x0, x1, 0.4, 3.6, 0.5, 1.1, 'glass', 'panel')                               # bogie frame
        if lod == 0:
            sides = 8
            for xc in (x0 + 1.2, x1 - 1.2):
                for z0, z1 in ((0.1, 0.4), (3.6, 3.9)):
                    poly = [(xc + 0.45 * W.math.cos(2 * W.math.pi * i / sides), 0.45 + 0.45 * W.math.sin(2 * W.math.pi * i / sides)) for i in range(sides)]
                    Wd.prism(poly, z0, z1, 'glass', 'panel', top=(z0 > 2), bottom=(z0 < 2))
    d.box(0.5, 7.5, 0.1, 3.9, 1.1, 1.8, 'mass', 'plated')                                 # end decks
    d.box(18.5, 25.5, 0.1, 3.9, 1.1, 1.8, 'mass', 'plated')
    if lod == 2:
        d.box(7.5, 18.5, 0.0, 4.0, 0.35, 1.8, 'mass', 'panel')                           # the well as one block
        return p
    for z0, z1 in ((0.0, 0.45), (3.55, 4.0)):                                             # fishbelly well girders
        Wd.prism([(7.5, 1.8), (8.8, 0.35), (17.2, 0.35), (18.5, 1.8)][::-1], z0, z1, 'mass', 'panel', top=True, bottom=True)
    d.box(8.5, 17.5, 0.45, 3.55, 0.35, 0.6, 'glass', 'panel')                             # well floor
    if lod < 2:
        for x in (10, 16): d.box(x - 0.8, x + 0.8, 0.6, 3.4, 0.6, 1.4, 'mass', 'plated')  # saddles
    for x0, x1 in ((0.0, 0.5), (25.5, 26.0)):                                             # buffer beams in hazard bands
        if lod == 0: d.hazard(x0, x1, 0.2, 3.8, 0.9, 1.4, 0.9, axis='f')
        else: d.box(x0, x1, 0.2, 3.8, 0.9, 1.4, 'trim', 'trim')
    if lod == 0:
        for xf, nx in ((0.49, -1), (25.51, 1)):                                           # marker lamps on the deck ends
            for z in (0.5, 3.1):
                d.face([(xf, z, 1.45), (xf, z + 0.4, 1.45), (xf, z + 0.4, 1.75), (xf, z, 1.75)], (nx, 0, 0), 'glow', 'glow')
    return p


# ---------------------------------------------------------------- run
def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    only = argv[argv.index('--only') + 1] if '--only' in argv else None
    out_art = os.path.join(K.REPO, 'art', 'drafts', 'ASSET-098', 'meshes')
    table_path = os.path.join(HERE, 'works-pieces.json')
    table = json.load(open(table_path)) if (only and os.path.exists(table_path)) else {}
    errors = []
    K.clear_scene()
    for pid, (fn, budget, truth, meta) in PIECES.items():
        if only and pid != only: continue
        row = {'kind': 'works', 'set': 'f', 'truth': truth, 'roof': True, 'dir': 'FoundryKit/Works', 'asset': 'ASSET-098'}
        for lod in (0, 1, 2):
            p = fn(lod)
            errs = p.check()
            if errs: errors.append('%s lod%d: %s' % (pid, lod, errs))
            if truth == 'S':
                bad = [pt for f in p.faces for pt in f['pts'] if not W.inside_boxes(pt, meta['voxel_boxes'])]
                if bad: errors.append('%s lod%d: %d vertices outside the voxel boxes, e.g. %s' % (pid, lod, len(bad), bad[0]))
            name = 'kit-f-%s-lod%d' % (pid, lod)
            ob = p.to_object(name)
            path = os.path.join(out_art, name + '.glb')
            K.export_glb(ob, path)
            st = K.glb_stats(path)
            for a in ('COLOR_0', 'TEXCOORD_0', 'NORMAL'):
                if a not in st['attrs']: errors.append('%s lod%d: no %s' % (pid, lod, a))
            if st['tris'] != p.tris(): errors.append('%s lod%d: GLB %d tris, built %d' % (pid, lod, st['tris'], p.tris()))
            if st['tris'] > budget[lod]: errors.append('%s lod%d: %d tris over %d' % (pid, lod, st['tris'], budget[lod]))
            row.update({'w': p.w, 'h': round(p.h, 3), 'depth': p.depth})
            row['tri%d' % lod] = st['tris']; row['budget%d' % lod] = budget[lod]
            row['bounds%d' % lod] = [[round(c, 3) for c in st['min']], [round(c, 3) for c in st['max']]]
        row['voxel_boxes'] = meta.get('voxel_boxes', [])
        row['walkable'] = meta.get('walkable', [])
        row.update({k: v for k, v in meta.items() if k not in ('voxel_boxes', 'walkable')})
        table[pid] = row
        print('%-22s tri %5d / %4d / %3d  %g x %g, %g high  %s' % (pid, row['tri0'], row['tri1'], row['tri2'], row['w'], row['depth'], row['h'], truth))
    json.dump(table, open(table_path, 'w'), indent=1, sort_keys=False)
    print('wrote', os.path.relpath(table_path, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
