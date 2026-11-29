"""Build the ASSET-106 hall package (S6: hall shell, runway, 16 m mech portal, mezzanines, overhead ladle crane) in Blender, headless.

  blender -b -t 4 -P art/hardlight/kit/foundry/blender/hall/build_hall.py [-- --out DIR] [--only ID]

Sources: ASSET-106 (PA, PB, PD) and ASSET-105 (WP-A, the crane, trolley and hung ladle of WP-B). Where both name the same piece
it is built once under the ASSET-106 id. Kept-reference basis (the ref gate): kr0's 2026-11-24 refs 02 (an enclosed melt hall:
columns, runway rails, overhead ladle cranes with a round drum hood, catwalk and gallery layers, stairs) and 03 (a casting floor:
hung ladle on a C-hook beam, grated floor, rails and stairs), and the canon ASSET-092 assembly bay (lattice columns and roof
trusses, a travelling bridge crane with a hung trolley and festoon, hazard-banded portal frames, a glazed roof, a mezzanine
gallery). They give the kind and scale of structure, never a model or a texture.

  Hall (40 m clear under the trusses; nave along Z, trusses span along X, one frame for every free piece)
  m-column-40          S  2 x 2 H column to y 40, stepped base, hazard guard ring, corbel (runway seat, top 23.4), knee brace
  m-truss-s32/40/48    -  Pratt roof truss, bottom chord at its origin (mount y 40 on the column tops), flat 12 m ridge for the monitor
  m-roof-deck-4x8      -  8 across x 4 along the ridge sheeting, purlins below, flat (tilt it to the roof pitch when placing)
  m-monitor-16         -  16 (ridge) x 12 x 6 skylight lantern: glazed long sides in the glow role, louvred gables, ridge cap
  m-runway-16          S  box girder with the crane rail (top at 26 when its origin is at y 23.4), an outboard service walk and rail
  m-runway-stop        D  end buffer with hazard bands
  m-portal-16x16       S  16 x 16 mech portal in the kit wall frame: hazard-banded jambs, lintel box girder, rolled-up door drum, pilot door
  Mezzanines (8 m rise per level, decks at 8 and 16)
  mezz-deck-8, mezz-leg-8, mezz-rail-8, mezz-stair-8 (switchback, 8 m rise), mezz-ladder-8 (caged)
  Overhead ladle crane (travels along Z on the runways, spans X; mounts in hall-pieces.json)
  ladle-crane-bridge-s32/40/48, ladle-crane-crab, ladle-crane-beam, ladle-crane-ropes, ladle-hung

Roles in COLOR_0, F atlas strips only (no new strip), hard normals except the portal drum, no material. Authored LODs, no decimation.
Deterministic: no random. Exits 1 on a vertex outside its box, a GLB without COLOR_0, TEXCOORD_0 or NORMAL, a GLB triangle count that
differs from the built one, or a count over budget. Writes art/drafts/ASSET-106/meshes/hall/<id>-lod<n>.glb and hall-pieces.json.
"""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from hall_common import (K, Piece, P, bx, cprism, hazard_side, hz_box, railing, ladder, stair, hook, check_box,
                         band, disc, cyl, h_section, festoon_x)
from hall_common import beam as _beam


def beam(p, a, b, t, role, strip, caps=(True, True), tw=None):
    """hall_common's beam, closed at both ends by default (an open end shows its back faces)."""
    _beam(p, a, b, t, role, strip, caps=caps, tw=tw)


PIECES = {}


def piece(pid, **meta):
    def reg(fn):
        PIECES[pid] = (fn, meta)
        return fn
    return reg


def Hn(p, a, b, t=0.4, tw=None, role='mass', strip='trim', caps=(True, True)):
    beam(p, a, b, t, role, strip, caps=caps, tw=tw)


# ================================================================ column
COL_H, CORBEL_TOP = 40.0, 23.4
HSEC = h_section()


@piece('m-column-40', budget=(300, 90, 28), box=((-1.8, 0, -1.8), (3.8, 40, 1.8)), truth='S',
       voxels=[[-1, 0, -1, 1, 40, 1]],
       ref='ref 02 (hall columns, runway rails), ASSET-092 (lattice and built-up hall columns with a travelling crane)',
       notes='Corbel faces +x (inboard for the -x row; turn it 180 degrees about Y for the +x row). Corbel top 23.4: the runway origin sits on it at x +3.0. '
             'Shaft top 40: a truss origin sits on the bearing plate at y 40. Columns stand 16 m apart along Z.')
def column(lod):
    p = P('m-column-40', ((-1.8, 0, -1.8), (3.8, 40, 1.8)))
    if lod == 2:
        bx(p, -1, 1, 1.6, 40, -1, 1, 'mass', 'plated', faces='FKLRT')
        bx(p, -1.8, 1.8, 0, 1.6, -1.8, 1.8, 'mass', 'plinth', faces='FKLRT')
        bx(p, 1, 3.8, 22.0, 23.4, -0.8, 0.8, 'mass', 'plated', faces='FKT')
        return p
    cprism(p, HSEC, 1.6, 39.7, 'mass', 'plated', top=(lod == 1))
    if lod == 1:
        bx(p, -1.8, 1.8, 0, 1.6, -1.8, 1.8, 'mass', 'plinth', faces='FKLRT')
        bx(p, 1, 3.8, 22.0, 23.4, -0.8, 0.8, 'mass', 'plated', faces='FKTRB')
        Hn(p, (1.0, 19.6, 0), (3.4, 22.0, 0), t=1.4, tw=0.5)
        Hn(p, (1.0, 35.6, 0), (3.2, 39.5, 0), t=1.4, tw=0.5)
        return p
    bx(p, -1.8, 1.8, 0, 0.8, -1.8, 1.8, 'mass', 'plinth', faces='FKLRT')          # stepped base
    bx(p, -1.4, 1.4, 0.8, 1.6, -1.4, 1.4, 'mass', 'plinth', faces='FKLRT')
    hz_box(p, -1.15, 1.15, 1.6, 3.6, -1.15, 1.15, 'FKLR', 'T', 'mass', 'plated', w=0.7)   # hazard guard ring at mech height
    for y in (8.0, 14.0, 20.0, 29.0, 35.0):                                         # collar straps
        bx(p, -1.12, 1.12, y, y + 0.25, -1.12, 1.12, 'mass', 'trim', faces='FKLRT')
    bx(p, -1.2, 1.2, 39.7, 40.0, -1.2, 1.2, 'mass', 'plated', faces='FKLRTB')       # bearing plate under the truss
    bx(p, 1.0, 3.8, 22.0, 23.4, -0.8, 0.8, 'mass', 'plated', faces='FKTRB')         # runway corbel
    Hn(p, (1.0, 19.6, 0), (3.4, 22.0, 0), t=1.4, tw=0.5)                            # corbel brace
    Hn(p, (1.0, 35.6, 0), (3.2, 39.5, 0), t=1.4, tw=0.5)                            # knee brace to the truss
    return p


# ================================================================ roof truss
def _truss(span):
    hs = span / 2.0
    ye, rise = 2.4, (hs - 6.0) * 0.22
    yr = ye + rise

    def yt(x):
        ax = abs(x)
        return yr if ax <= 6.0 else yr - (ax - 6.0) * rise / (hs - 6.0)
    box = ((-hs - 1.0, 0, -0.5), (hs + 1.0, yr + 0.4, 0.5))

    def build(lod):
        p = P('m-truss-s%d' % span, box)
        if lod == 2:
            bx(p, -hs, hs, 0, 0.6, -0.5, 0.5, 'mass', 'plated', faces='FKTB')
            Hn(p, (-hs, ye, 0), (-6, yr, 0), t=1.0, tw=0.6, caps=(False, False))
            Hn(p, (6, yr, 0), (hs, ye, 0), t=1.0, tw=0.6, caps=(False, False))
            bx(p, -6, 6, yr - 0.3, yr + 0.3, -0.5, 0.5, 'mass', 'plated', faces='FKT')
            return p
        Hn(p, (-hs, 0.3, 0), (hs, 0.3, 0), t=1.0, tw=0.6, caps=(True, True))              # bottom chord
        Hn(p, (-hs, ye, 0), (-6, yr, 0), t=1.0, tw=0.6, caps=(True, True))               # top chord: eave to ridge plateau
        Hn(p, (-6, yr, 0), (6, yr, 0), t=1.0, tw=0.6)
        Hn(p, (6, yr, 0), (hs, ye, 0), t=1.0, tw=0.6, caps=(True, True))
        if lod == 1:                                                                       # silhouette web: 8 m panels, Pratt
            nodes = [-hs]
            while nodes[-1] + 8 < -1e-6:
                nodes.append(nodes[-1] + 8)
            nodes.append(0.0)
            for a, b in zip(nodes, nodes[1:]):
                Hn(p, (a, yt(a) - 0.3, 0), (b, 0.6, 0), t=0.6, tw=0.5, caps=(False, False))
                Hn(p, (-a, yt(-a) - 0.3, 0), (-b, 0.6, 0), t=0.6, tw=0.5, caps=(False, False))
            for x in (-hs, hs):
                Hn(p, (x, 0.6, 0), (x, yt(x) - 0.3, 0), t=0.6, tw=0.5, caps=(False, False))
            return p
        xs = [-hs + 4 * i for i in range(int(span / 4) + 1)]
        for x in xs:                                                                       # verticals every 4 m
            Hn(p, (x, 0.6, 0), (x, yt(x) - 0.3, 0), t=0.6, tw=0.4)
        for a, b in zip(xs, xs[1:]):                                                       # Pratt diagonals, down toward the middle
            if b <= 1e-6:
                Hn(p, (a, yt(a) - 0.3, 0), (b, 0.6, 0), t=0.5, tw=0.4)
            else:
                Hn(p, (b, yt(b) - 0.3, 0), (a, 0.6, 0), t=0.5, tw=0.4)
        for x in (-hs, hs):                                                                # bearing shoes on the column heads
            bx(p, x - 0.9, x + 0.9, 0.0, 0.3, -0.5, 0.5, 'mass', 'plated', faces='FKLRB')
        return p
    return build, box, yr


for _s in (32, 40, 48):
    _fn, _box, _yr = _truss(_s)
    piece('m-truss-s%d' % _s, budget=(420, 140, 48), box=_box, truth='-', span=_s, ridge_y=round(_yr, 3),
          ref='ref 02 and ASSET-092 (long-span roof trusses over crane runways)',
          notes='Origin: span centre, bottom chord underside at y 0 (mount at y 40 on the column tops, end verticals on the column centres, '
                'span %d between column centres). Top chord centre line at 2.4 at the eaves, %.2f on the 12 m ridge plateau (the monitor sits there, '
                'its base at y %.2f). Built at three spans from one function.' % (_s, _yr, _yr + 0.3))(_fn)


# ================================================================ roof deck and monitor
@piece('m-roof-deck-4x8', budget=(40, 12), box=((-4, 0, -2), (4, 0.45, 2)), truth='-',
       ref='ASSET-092 (roof sheeting and glazing seen from inside a hall)',
       notes='Flat piece: 8 across the slope (x) x 4 along the ridge (z); the roof strip on top, a dark recess underside with trim purlins. Tilt it to the '
             'truss pitch when placing (the kit frame of roof pieces has +x along the ridge; this one has +z along it so a hall needs no rotation).')
def roof_deck(lod):
    p = P('m-roof-deck-4x8', ((-4, 0, -2), (4, 0.45, 2)))
    bx(p, -4, 4, 0.3, 0.45, -2, 2, 'mass', 'roof', faces='FKLRT')
    if lod == 1:
        return p
    bx(p, -4, 4, 0.3, 0.45, -2, 2, 'glass', 'panel', faces='B')
    for x in (-2.0, 2.0):
        bx(p, x - 0.15, x + 0.15, 0, 0.3, -2, 2, 'trim', 'trim', faces='FKLRB')
    return p


@piece('m-monitor-16', budget=(320, 90, 28), box=((-6.2, 0, -8.2), (6.2, 6.4, 8.2)), truth='-',
       ref='ASSET-092 (a glazed roof over the work floor; the lantern profile itself is the ASSET-106 PA brief, no kept image shows a monitor roof: kr0 to confirm)',
       notes='Ridge lantern, 16 along Z (one column bay) x 12 across: sits on the truss ridge plateau (12 m wide). The glazing is the glow role, both sides '
             'of each pane so it reads from inside the hall; the gables are louvred with a dark recess inside; the lid overhangs 0.2.')
def monitor(lod):
    p = P('m-monitor-16', ((-6.2, 0, -8.2), (6.2, 6.4, 8.2)))
    ZM = (-7.75, -3.9, 0.0, 3.9, 7.75)
    bays = [(ZM[i] + 0.25, ZM[i + 1] - 0.25) for i in range(4)]
    if lod == 2:
        bx(p, -6, 6, 0, 0.8, -8, 8, 'mass', 'plated', faces='FKLRT')
        bx(p, -5.5, 5.5, 0.8, 4.0, -8, 8, 'glow', 'glazing', faces='LR')
        bx(p, -5.5, 5.5, 0.8, 4.0, -8, 8, 'mass', 'roller', faces='FKT')
        for s in (-1, 1):
            p.face([(s * 6, 4, -8), (0, 6, -8), (0, 6, 8), (s * 6, 4, 8)], 'mass', 'roof', hint=(s * 0.316, 0.949, 0))
        return p
    bx(p, -6, 6, 0, 0.8, -8, 8, 'mass', 'plated', faces='FKLRT')                      # curb
    for s in (-1, 1):                                                                 # lid: roof strip up, dark recess under
        p.face([(s * 6, 4, -8), (0, 6, -8), (0, 6, 8), (s * 6, 4, 8)], 'mass', 'roof', hint=(s * 0.316, 0.949, 0))
        if lod == 0:
            p.face([(s * 6, 3.97, -8), (0, 5.97, -8), (0, 5.97, 8), (s * 6, 3.97, 8)], 'glass', 'panel', hint=(-s * 0.316, -0.949, 0))
    for z in (-8, 8):                                                                 # louvred gables, dark inside
        gab = [(-6, 0.8, z), (6, 0.8, z), (6, 4, z), (0, 6, z), (-6, 4, z)]
        p.face(gab, 'mass', 'roller', hint=(0, 0, 1 if z > 0 else -1))
        if lod == 0:
            p.face([(x, y, z - 0.03 * (1 if z > 0 else -1)) for x, y, _ in gab], 'glass', 'panel', hint=(0, 0, -1 if z > 0 else 1))
    if lod == 1:
        for s in (-1, 1):
            p.face([(s * 5.5, 0.8, -8), (s * 5.5, 4, -8), (s * 5.5, 4, 8), (s * 5.5, 0.8, 8)], 'glow', 'glazing', hint=(s, 0, 0))
            for z in (-7.75, 0, 7.75):
                bx(p, s * 5.5 - 0.3, s * 5.5 + 0.3, 0.8, 4.0, z - 0.25, z + 0.25, 'mass', 'trim', faces='FKLR')
        return p
    for s in (-1, 1):
        for z0, z1 in bays:
            for hint, dx in ((s, 0.0), (-s, -s * 0.03)):
                p.face([(s * 5.5 + dx, 0.8, z0), (s * 5.5 + dx, 4, z0), (s * 5.5 + dx, 4, z1), (s * 5.5 + dx, 0.8, z1)], 'glow', 'glazing', hint=(hint, 0, 0))
        for z in ZM:
            bx(p, s * 5.5 - 0.3, s * 5.5 + 0.3, 0.8, 4.0, z - 0.25, z + 0.25, 'mass', 'trim', faces='FKLR')
    bx(p, -0.4, 0.4, 5.9, 6.3, -8, 8, 'mass', 'trim', faces='FKTLR')                  # ridge cap
    return p


# ================================================================ runway and stop
@piece('m-runway-16', budget=(200, 60, 16), box=((-1.8, 0, -8), (0.8, 2.6, 8)), truth='S',
       voxels=[[-1, 0, -8, 1, 3, 8]],
       ref='ref 02 and ASSET-092 (crane runway girders on corbels, a service walk with railing)',
       notes='Origin: girder centre, underside at y 0. On the column corbel at x +3.0 from the column centre (the -x row; mirror for +x), y 23.4: rail top y 26.0. '
             'The 1 m service walk and its railing are on the wall side (-x here), clear of the column flange. Runs 16 m between column stations. '
             'Voxels are 1 m cells (the 1.4 m girder rounds to 2).')
def runway(lod):
    p = P('m-runway-16', ((-1.8, 0, -8), (0.8, 2.6, 8)))
    bx(p, -0.7, 0.7, 0, 2.4, -8, 8, 'mass', 'plated', faces='FKTBLR' if lod < 2 else 'FKTLR')
    bx(p, -0.15, 0.15, 2.4, 2.6, -8, 8, 'trim', 'trim', faces='T' if lod == 2 else 'FKTLR')   # the crane rail
    if lod == 2:
        bx(p, -1.7, -0.7, 1.05, 1.2, -8, 8, 'mass', 'panel', faces='T')
        return p
    bx(p, -1.7, -0.7, 1.05, 1.2, -8, 8, 'mass', 'panel', faces='FKTBLR' if lod == 0 else 'FKT')   # service walk
    if lod == 1:
        beam(p, (-1.65, 2.3, -7.9), (-1.65, 2.3, 7.9), 0.15, 'trim', 'trim')
        return p
    for z in range(-7, 8, 2):                                                                   # stiffeners every 2 m
        bx(p, -0.8, 0.8, 0.3, 2.3, z - 0.15, z + 0.15, 'mass', 'trim', faces='LRT')
    railing(p, [(-1.65, -7.9), (-1.65, 7.9)], 1.2, h=1.1, spacing=2.0)
    return p


@piece('m-runway-stop', budget=(150,), box=((-1.0, 0, -1.5), (1.0, 2.0, 1.5)), truth='D',
       ref='ASSET-092 (hazard-banded steel at a crane and gantry)',
       notes='End buffer: origin on the girder top (y 2.4 of the runway) over the rail, centred on the stop position; the hazard face looks +z (turn it for the far end).')
def runway_stop(lod):
    p = P('m-runway-stop', ((-1.0, 0, -1.5), (1.0, 2.0, 1.5)))
    hz_box(p, -1.0, 1.0, 0, 2.0, -1.5, 1.5, 'F', 'TLRK', 'mass', 'plated', w=0.5)
    return p


# ================================================================ portal (kit wall frame)
def portal(lod):
    p = Piece('m-portal-16x16', 16, 16, 1.2, 'portal')
    p.panel_holes(0, 1.4, 0, 16, 1.0, [(0.2, 1.2, 0, 2.3)], 'mass', 'plated')                  # left jamb face with the pilot door cut
    p.face([(0.2, 0, 0.6), (0.2, 2.3, 0.6), (0.2, 2.3, 1.0), (0.2, 0, 1.0)], 'mass', 'plated', hint=(1, 0, 0))
    p.face([(1.2, 0, 0.6), (1.2, 2.3, 0.6), (1.2, 2.3, 1.0), (1.2, 0, 1.0)], 'mass', 'plated', hint=(-1, 0, 0))
    p.face([(0.2, 2.3, 0.6), (1.2, 2.3, 0.6), (1.2, 2.3, 1.0), (0.2, 2.3, 1.0)], 'mass', 'plated', hint=(0, -1, 0))
    p.rect(0.2, 1.2, 0, 2.3, 0.6, 'trim', 'door')                                              # the pilot door: the scale cue
    p.rect(14.6, 16, 0, 16, 1.0, 'mass', 'plated')                                            # right jamb face
    p.rect(1.4, 14.6, 14.4, 16, 1.0, 'mass', 'plated')                                        # lintel box girder face
    p.face([(2, 14.4, 0), (14, 14.4, 0), (14, 14.4, 1.0), (2, 14.4, 1.0)], 'mass', 'plated', hint=(0, -1, 0))
    p.face([(0, 16, 1.0), (16, 16, 1.0), (16, 16, 0), (0, 16, 0)], 'mass', 'plated', hint=(0, 1, 0))
    if lod == 1:
        p.rect(1.4, 2.0, 0, 14.4, 1.2, 'trim', 'trim')
        p.rect(14.0, 14.6, 0, 14.4, 1.2, 'trim', 'trim')
        p.face([(2, 0, 0), (2, 14.4, 0), (2, 14.4, 1.2), (2, 0, 1.2)], 'mass', 'plated', hint=(1, 0, 0))
        p.face([(14, 0, 0), (14, 14.4, 0), (14, 14.4, 1.2), (14, 0, 1.2)], 'mass', 'plated', hint=(-1, 0, 0))
        p.pipe('x', 13.7, 0.65, 2.0, 14.0, 0.5, role='trim', strip='pipe', sides=6, min_nz=-0.5)
        return p
    hz_box(p, 1.4, 2.0, 0, 14.4, 0, 1.2, 'F', 'LR', 'mass', 'plated', w=1.2)                    # hazard-banded jambs
    hz_box(p, 14.0, 14.6, 0, 14.4, 0, 1.2, 'F', 'LR', 'mass', 'plated', w=1.2)
    for x in (3.0, 5.4, 7.8, 10.2, 12.6):                                                       # lintel stiffeners
        bx(p, x - 0.15, x + 0.15, 14.7, 15.7, 1.0, 1.2, 'mass', 'trim', faces='FLRT')
    bx(p, 0, 16, 15.6, 16, 1.0, 1.2, 'trim', 'trim', faces='FTB')                              # cap course
    p.pipe('x', 13.7, 0.65, 2.0, 14.0, 0.5, role='trim', strip='pipe', sides=8, min_nz=-0.5)    # the rolled-up roller door drum
    for x in (4.5, 8.0, 11.5):
        p.ring('x', 13.7, 0.65, x - 0.15, x + 0.15, 0.5, 0.05)
    return p


PIECES['m-portal-16x16'] = (portal, dict(
    budget=(320, 60), box=((0, 0, 0), (16, 16, 1.2)), truth='S', wall=True,
    voxels=[[0, 0, 0, 2, 16, 1], [14, 0, 0, 16, 16, 1], [2, 14, 0, 14, 16, 1]],
    ref='ASSET-092 (hazard-banded portal frames and a pilot door beside a mech-size opening), ref 02 (hall wall at mech scale)',
    notes='Kit wall frame (+x along, +z out, lower-left origin). 16 x 16 outer: 2 m jambs, a 12 m clear opening under a 1.6 m lintel; the roller door is rolled up '
          'into the drum, whose underside is 13.2 m, so the clear opening is 12 x 13.2 m. The 1 x 2.3 m pilot door in the left jamb is the scale cue. '
          'The spec id is m-portal-16x20; the brief for this build asked for 16 x 16.'))


# ================================================================ mezzanines
@piece('mezz-deck-8', budget=(160, 32), box=((-4, 0, -4), (4, 1.0, 4)), truth='S', voxels=[[-4, 0, -4, 4, 1, 4]],
       walkable=[{'rect': [-4, -4, 4, 4], 'y': 1.0, 'note': 'grated top (mech-walkable), underside at y 0'}],
       ref='ref 02 and ref 03 (catwalk and grated deck layers), ASSET-092 (a mezzanine gallery along the wall)',
       notes='Origin: footprint centre, underside at y 0; set it on the leg caps (y 8 and 16). Grating bars 0.3 wide over a dark plate, a perimeter frame; chains in 8 m steps.')
def mezz_deck(lod):
    p = P('mezz-deck-8', ((-4, 0, -4), (4, 1.0, 4)))
    if lod == 1:
        bx(p, -4, 4, 0, 1.0, -4, 4, 'mass', 'plated', faces='FKLR')
        p.face([(-4, 1.0, -4), (4, 1.0, -4), (4, 1.0, 4), (-4, 1.0, 4)], 'mass', 'trim', hint=(0, 1, 0))
        return p
    bx(p, -4, 4, 0, 1.0, -4, -3.6, 'mass', 'plated', faces='FKTBLR')
    bx(p, -4, 4, 0, 1.0, 3.6, 4, 'mass', 'plated', faces='FKTBLR')
    bx(p, -4, -3.6, 0, 1.0, -3.6, 3.6, 'mass', 'plated', faces='FKLRTB')
    bx(p, 3.6, 4, 0, 1.0, -3.6, 3.6, 'mass', 'plated', faces='FKLRTB')
    for z in (-2.0, 0.0, 2.0):
        bx(p, -3.6, 3.6, 0, 0.6, z - 0.15, z + 0.15, 'mass', 'trim', faces='FKB')
    p.face([(-3.6, 0.8, -3.6), (3.6, 0.8, -3.6), (3.6, 0.8, 3.6), (-3.6, 0.8, 3.6)], 'glass', 'panel', hint=(0, 1, 0))
    p.face([(-3.6, 0.79, -3.6), (3.6, 0.79, -3.6), (3.6, 0.79, 3.6), (-3.6, 0.79, 3.6)], 'glass', 'panel', hint=(0, -1, 0))
    for k in range(8):
        z = -3.15 + 0.9 * k
        bx(p, -3.6, 3.6, 0.8, 1.0, z - 0.15, z + 0.15, 'mass', 'trim', faces='TFK')
    return p


@piece('mezz-leg-8', budget=(240, 80), box=((-1, 0, -1), (1, 8, 1)), truth='S', voxels=[[-1, 0, -1, 1, 8, 1]],
       ref='ref 02 and ref 03 (X-braced steel legs under catwalk decks)',
       notes='2 x 2 x 8 braced leg: four 0.4 posts, X braces in two 4 m bays, a tie ring at 4. Origin: footprint centre on the floor; stacks to 16 on the cap plate. '
             'The voxel is a solid 2 x 2 column; the mesh is open lattice (the mech is blocked either way).')
def mezz_leg(lod):
    p = P('mezz-leg-8', ((-1, 0, -1), (1, 8, 1)))
    c = 0.8
    for sx in (-1, 1):
        for sz in (-1, 1):
            bx(p, sx * c - 0.2, sx * c + 0.2, 0.3, 7.7, sz * c - 0.2, sz * c + 0.2, 'mass', 'plated', faces='FKLR')
    bx(p, -1, 1, 0, 0.3, -1, 1, 'mass', 'plinth', faces='FKLRT')
    bx(p, -1, 1, 7.7, 8, -1, 1, 'mass', 'plated', faces='FKLRBT')
    if lod == 1:
        return p
    for ya, yb in ((0.3, 4.0), (4.0, 7.7)):
        for sz in (-1, 1):
            Hn(p, (-c, ya, sz * c), (c, yb, sz * c), t=0.25, role='mass', strip='trim', caps=(False, False))
            Hn(p, (c, ya, sz * c), (-c, yb, sz * c), t=0.25, role='mass', strip='trim', caps=(False, False))
        for sx in (-1, 1):
            Hn(p, (sx * c, ya, -c), (sx * c, yb, c), t=0.25, role='mass', strip='trim', caps=(False, False))
            Hn(p, (sx * c, ya, c), (sx * c, yb, -c), t=0.25, role='mass', strip='trim', caps=(False, False))
    for z in (-c, c):
        Hn(p, (-c, 4.0, z), (c, 4.0, z), t=0.25, role='mass', strip='trim', caps=(False, False))
    for x in (-c, c):
        Hn(p, (x, 4.0, -c), (x, 4.0, c), t=0.25, role='mass', strip='trim', caps=(False, False))
    return p


@piece('mezz-rail-8', budget=(120, 24), box=((-4, 0, -0.15), (4, 1.2, 0.15)), truth='-',
       ref='ref 02 and ref 03 (railings and toe plates on every catwalk), ASSET-092',
       notes='8 m of guard rail 1.1 m high: posts at x -3, -1, 1, 3 (so runs chain with no double post), top and mid rail, a toe plate. Origin: run centre on the deck top, y 0.')
def mezz_rail(lod):
    p = P('mezz-rail-8', ((-4, 0, -0.15), (4, 1.2, 0.15)))
    beam(p, (-4, 1.1, 0), (4, 1.1, 0), 0.15, 'trim', 'trim')
    bx(p, -4, 4, 0, 0.25, -0.15, 0.15, 'trim', 'trim', faces='FKTLR')
    if lod == 1:
        return p
    beam(p, (-4, 0.55, 0), (4, 0.55, 0), 0.12, 'trim', 'trim')
    for x in (-3, -1, 1, 3):
        beam(p, (x, 0.25, 0), (x, 1.1, 0), 0.15, 'trim', 'trim')
    return p


@piece('mezz-stair-8', budget=(480, 80), box=((-1.7, 0, -3.9), (1.7, 9.1, 3.9)), truth='-',
       ref='ref 02 and ref 03 (steel stairs between catwalk layers), ASSET-092 (stairs up the gallery)',
       notes='Switchback stair, 8 m rise: flight A up along +z from y 0 at z -3.9 to the landing (y 4, z 2.1 to 3.9), flight B back along -z to y 8 at z -3.9. '
             '1.4 m flights (pilot scale: a view piece, mech cannot climb it), 0.2 riser x 0.3 tread, Ochre stringers. Origin: footprint centre on the lower floor. '
             'The top lands on a deck edge at z -3.9 (turn it 180 degrees about Y for the other hand).')
def mezz_stair(lod):
    p = P('mezz-stair-8', ((-1.7, 0, -3.9), (1.7, 9.1, 3.9)))
    if lod == 1:
        for x0, x1, za, zb, ya, yb in ((-1.5, -0.1, -3.9, 2.1, 0.0, 4.0), (0.1, 1.5, 2.1, -3.9, 4.0, 8.0)):
            p.face([(x0, ya, za), (x1, ya, za), (x1, yb, zb), (x0, yb, zb)], 'mass', 'plated', hint=(0, 1, -0.4 if zb > za else 0.4))
            p.face([(x0, max(ya - 0.03, 0.0), za), (x1, max(ya - 0.03, 0.0), za), (x1, yb - 0.03, zb), (x0, yb - 0.03, zb)], 'mass', 'plated', hint=(0, -1, 0.4 if zb > za else -0.4))
            sl = (yb - ya) / (zb - za); z0 = za + (0.75 if ya == 0 else 0.0) * (1 if zb > za else -1)
            for x in (x0 + 0.15, x1 - 0.15):
                beam(p, (x, ya + 0.2 + sl * (z0 - za) - 0.45, z0), (x, yb - 0.25, zb + 0.2 * (1 if za > zb else -1)), 0.3, 'mass', 'plated')
        bx(p, -1.5, 1.5, 3.7, 4.0, 2.1, 3.9, 'mass', 'plated', faces='TFBLR')
        return p
    stair(p, -1.5, -0.1, -3.9, 2.1, 0.0, 4.0, 20, role='mass', strip='plated')
    stair(p, 0.1, 1.5, 2.1, -3.9, 4.0, 8.0, 20, role='mass', strip='plated')
    for x0, x1, za, zb, ya, yb in ((-1.5, -0.1, -3.9, 2.1, 0.0, 4.0), (0.1, 1.5, 2.1, -3.9, 4.0, 8.0)):   # close each flight: its two saw-tooth sides and the soffit
        n = 20
        prof = [(za, ya)]
        for k in range(n):
            zk = za + (zb - za) * k / n; zk1 = za + (zb - za) * (k + 1) / n
            yk1 = ya + (yb - ya) * (k + 1) / n
            prof += [(zk, yk1), (zk1, yk1)]
        for x, hx in ((x0, -1), (x1, 1)):
            p.face([(x, y, z) for z, y in prof], 'mass', 'plated', hint=(hx, 0, 0), axes=(2, 1))
        p.face([(x0, ya, za), (x1, ya, za), (x1, yb, zb), (x0, yb, zb)], 'mass', 'plated', hint=(0, -1, 0))
    for x0, x1, za, zb, ya, yb in ((-1.5, -0.1, -3.9, 2.1, 0.0, 4.0), (0.1, 1.5, 2.1, -3.9, 4.0, 8.0)):   # stringers under the nosing line (mass role)
        sl = (yb - ya) / (zb - za)
        z0 = za + (0.75 if ya == 0 else 0.0) * (1 if zb > za else -1)
        for x in (x0 + 0.15, x1 - 0.15):
            beam(p, (x, ya + 0.2 + sl * (z0 - za) - 0.45, z0), (x, yb - 0.25, zb + 0.2 * (1 if za > zb else -1)), 0.3, 'mass', 'plated')
    bx(p, -1.5, 1.5, 3.7, 4.0, 2.1, 3.9, 'mass', 'plated', faces='FKTBLR')
    for x in (-1.4, 1.4):
        beam(p, (x, 0, 3.8), (x, 3.7, 3.8), 0.2, 'trim', 'trim')
    for x, za, zb, ya, yb in ((-1.5, -3.9, 2.1, 0.0, 4.0), (1.5, 2.1, -3.9, 4.0, 8.0)):          # outer hand rails
        beam(p, (x, ya + 1.2, za + (0.1 if zb > za else -0.1)), (x, yb + 1.0, zb - (0.1 if zb > za else -0.1)), 0.15, 'trim', 'trim')
        d = 0.1 if zb > za else -0.1
        for z, y in ((za + d, ya + 0.2), (zb - d, yb)):
            beam(p, (x, y, z), (x, y + 1.0, z), 0.15, 'trim', 'trim')
    return p


@piece('mezz-ladder-8', budget=(180, 48), box=((-0.7, 0, -0.4), (0.7, 8, 0.8)), truth='-',
       ref='ref 02 and ref 03 (ladders between deck layers), ASSET-092',
       notes='Caged ladder, 8 m: two rails, 0.8 m rungs, two hoops and two cage straps from 2.4 m. Origin: footprint centre on the floor; the ladder is at z -0.3 (wall on its -z side), the cage opens to +z.')
def mezz_ladder(lod):
    p = P('mezz-ladder-8', ((-0.7, 0, -0.4), (0.7, 8, 0.8)))
    if lod == 1:
        for s in (-1, 1):
            beam(p, (s * 0.3, 0, -0.3), (s * 0.3, 8, -0.3), 0.2, 'trim', 'trim', caps=(False, False))
        beam(p, (-0.3, 4.0, -0.3), (0.3, 4.0, -0.3), 0.2, 'trim', 'trim', caps=(False, False))
        for s in (-1, 1):
            beam(p, (s * 0.55, 2.4, 0.7), (s * 0.55, 8, 0.7), 0.15, 'trim', 'trim', caps=(False, False))
        return p
    ladder(p, 0.0, -0.3, 0.0, 8.0, along='x', w=0.6, pitch=0.8)
    for y in (3.6, 6.4):
        beam(p, (-0.55, y, -0.3), (-0.55, y, 0.7), 0.15, 'trim', 'trim', caps=(False, False))
        beam(p, (0.55, y, -0.3), (0.55, y, 0.7), 0.15, 'trim', 'trim', caps=(False, False))
        beam(p, (-0.55, y, 0.7), (0.55, y, 0.7), 0.15, 'trim', 'trim', caps=(False, False))
    for s in (-1, 1):
        beam(p, (s * 0.55, 2.4, 0.7), (s * 0.55, 8, 0.7), 0.15, 'trim', 'trim', caps=(False, False))
    return p


# ================================================================ overhead ladle crane
# Bridge frame: origin at the runway rail top (y 26 in the hall), x = 0 on the nave axis, z = 0 at the bridge centre; the rails are at x +- gauge/2.
RAIL_G = {32: 26, 40: 34, 48: 42}        # rail gauge = truss span - 6 (rail centre 3.0 inboard of the column centre)
CRAB_RAIL_Y = 5.8                        # crab rail top, in the bridge frame


def _bridge(span):
    g = RAIL_G[span]
    hx = g / 2.0
    box = ((-hx - 0.9, 0, -6), (hx + 0.9, 6.3, 6))

    def build(lod):
        p = P('ladle-crane-bridge-s%d' % span, box)
        for sx in (-1, 1):                                                       # end carriages on the runway rails
            xc = sx * hx
            if lod == 2:
                bx(p, xc - 0.8, xc + 0.8, 0, 2.6, -5, 5, 'mass', 'plated', faces='FKTLR')
                continue
            if lod == 0:
                hz_box(p, xc - 0.8, xc + 0.8, 1.0, 2.6, -5, 5, 'FK', 'TBLR', 'mass', 'plated', w=0.4)
            else:
                bx(p, xc - 0.8, xc + 0.8, 1.0, 2.6, -5, 5, 'mass', 'plated', faces='FKTLR')
            for zc in ((-4.0, -1.3, 1.3, 4.0) if lod == 0 else (-3.0, 3.0)):
                cyl(p, 'x', 0.6, zc, 0.6, xc - 0.3, xc + 0.3, 'glass', 'panel', sides=8 if lod == 0 else 6, caps=(True, True) if lod == 0 else (False, False))
        for sz in (-1, 1):
            zc = sz * 3.0
            bx(p, -hx, hx, 2.6, 5.6, zc - 0.7, zc + 0.7, 'mass', 'plated', faces='FKTBLR' if lod < 2 else 'FKTLR')
            bx(p, -hx + 1.0, hx - 1.0, 5.6, 5.8, zc - 0.15, zc + 0.15, 'trim', 'trim', faces='FKTLR' if lod < 2 else 'T')   # crab rails
            if lod == 0:
                x = -hx + 2.0
                while x <= hx - 2.0 + 1e-6:                                    # girder stiffeners, 4 m rhythm
                    bx(p, x - 0.15, x + 0.15, 2.8, 5.4, zc + sz * 0.7, zc + sz * 0.8, 'mass', 'trim', faces='FLRT')
                    x += 4.0
        if lod == 2:
            bx(p, -hx + 0.5, hx - 0.5, 4.85, 5.0, 3.7, 5.0, 'mass', 'panel', faces='T')
            bx(p, hx - 5.2, hx - 2.2, 0.5, 3.5, 3.85, 5.85, 'mass', 'plated', faces='FKTLR')
            return p
        for sx in (-1, 1):                                                       # end diaphragms between the girders
            xc = sx * (hx - 1.5)
            bx(p, xc - 0.5, xc + 0.5, 3.0, 4.2, -2.3, 2.3, 'mass', 'plated', faces='LRTB')
        bx(p, -hx + 0.5, hx - 0.5, 4.85, 5.0, 3.7, 5.0, 'mass', 'panel', faces='FKTBLR' if lod == 0 else 'FKT')   # walkway deck
        if lod == 1:
            beam(p, (-hx + 0.5, 6.1, 5.0), (hx - 0.5, 6.1, 5.0), 0.15, 'trim', 'trim')
            for x in (-hx + 0.5, 0.0, hx - 0.5):
                beam(p, (x, 5.0, 5.0), (x, 6.1, 5.0), 0.15, 'trim', 'trim')
        else:
            x = -hx + 2.0
            while x <= hx - 2.0 + 1e-6:                                         # walkway brackets
                beam(p, (x, 3.6, 3.7), (x, 4.85, 5.0), 0.2, 'mass', 'trim')
                x += 4.0
            railing(p, [(-hx + 0.5, 5.0), (hx - 0.5, 5.0)], 5.0, h=1.1, spacing=2.5)
            festoon_x(p, -3.8, 5.3, -hx + 2.0, hx - 2.0, 6, 0.9)
        cx0 = hx - 5.2                                                           # operator cab, hung under the +x end of the +z girder
        bx(p, cx0, cx0 + 3.0, 0.5, 3.5, 3.85, 5.85, 'mass', 'plated', faces='FKTBLR')
        p.rect(cx0 + 0.3, cx0 + 2.7, 1.5, 3.0, 5.87, 'glow', 'glow')
        p.face([(cx0 + 3.02, 1.5, 4.1), (cx0 + 3.02, 3.0, 4.1), (cx0 + 3.02, 3.0, 5.6), (cx0 + 3.02, 1.5, 5.6)], 'glow', 'glow', hint=(1, 0, 0))
        if lod == 0:
            for x in (cx0 + 0.4, cx0 + 2.6):
                beam(p, (x, 2.6, 3.7), (x, 3.5, 3.9), 0.2, 'mass', 'trim')
        return p
    return build, box, g


for _s in (32, 40, 48):
    _fn, _box, _g = _bridge(_s)
    piece('ladle-crane-bridge-s%d' % _s, budget=(1800, 600, 150), box=_box, truth='D', span=_s, gauge=_g,
          mount={'on': 'm-runway-16 rails', 'at': 'rail top, x = +- %d (runway girder centres, hall span %d)' % (_g / 2, _s), 'y': 26.0},
          travel={'axis': 'z', 'note': 'along the runways between the stops, stop faces 1.5 m inside each run end'},
          children={'ladle-crane-crab': {'at': [0.0, CRAB_RAIL_Y, 0.0], 'travel_x': [-(_g / 2 - 7.5), _g / 2 - 7.5],
                                         'note': 'crab origin on the crab rail tops; keep |x| <= %.1f so the ropes clear the end diaphragms' % (_g / 2 - 7.5)}},
          ref='ref 02 and ASSET-092 (overhead bridge cranes on runway rails, walkway with railing, festoon, hung operator cab)',
          notes='Twin 3 m box girders (z +-3, Ochre crane steel, trim role), end carriages with wheels on the runway rails, a walkway and railing on the +z side, crab rails, '
                'a festoon on the -z face and an operator cab with an amber window hung under the +x end. Hall span %d, rail gauge %d (rails 3 m inboard of the column centres). '
                'Origin: x 0, z 0, on the rail top. The cab and the walkway make it asymmetric: turn the bridge 180 degrees about Y for the other hand.' % (_s, _g))(_fn)


@piece('ladle-crane-crab', budget=(1200, 400, 100), box=((-6.2, 0, -4.4), (6.2, 6.1, 4.4)), truth='D',
       mount={'on': 'ladle-crane-bridge', 'at': [0.0, 5.8, 0.0], 'note': 'origin on the crab rail tops; wheels at x +-4.5 on rails z +-3'},
       rope_mount=[0.0, 1.8, 0.0],
       ref='ref 02 (the crab with a round drum hood on twin girders), ASSET-092 (a hung trolley under a bridge)',
       notes='Trolley frame on the crab rails, a gunmetal machinery house and motors either side of the big round drum hood (ref 02: one readable disc, a ring port in the top), '
             'railing round the deck. The ropes hang from the hood underside through a 2.4 m slot at (0, 1.8, 0).')
def crab(lod):
    p = P('ladle-crane-crab', ((-6.2, 0, -4.4), (6.2, 6.1, 4.4)))
    for zc in (-3.0, 3.0):
        for xc in (-4.5, 4.5):
            if lod == 2:
                continue
            cyl(p, 'z', xc, 0.45, 0.45, zc - 0.2, zc + 0.2, 'glass', 'panel', sides=8 if lod == 0 else 6, caps=(True, True))
    f = 'FKTBLR' if lod < 2 else 'FKTLR'
    bx(p, -6, 6, 0.8, 1.8, -4.2, -1.2, 'mass', 'plated', faces=f)
    bx(p, -6, 6, 0.8, 1.8, 1.2, 4.2, 'mass', 'plated', faces=f)
    for sx in (-1, 1):
        bx(p, sx * 5.6 - 0.4, sx * 5.6 + 0.4, 0.8, 1.8, -1.2, 1.2, 'mass', 'plated', faces='FKTBLR' if lod < 2 else 'FKTLR')
    sides = 12 if lod == 0 else 8
    disc(p, 0, 0, 2.9, 1.8, sides, False, 'glass', 'panel')
    band(p, 0, 0, 2.9, 1.8, 2.9, 4.6, sides, 'mass', 'plated')                      # the drum hood
    band(p, 0, 0, 2.9, 4.6, 2.2, 5.2, sides, 'mass', 'plated')
    disc(p, 0, 0, 2.2, 5.2, sides, True, 'mass', 'plated')
    if lod == 1 or lod == 0:
        band(p, 0, 0, 1.7, 5.2, 1.7, 5.6, sides, 'trim', 'trim')                    # ring port
        band(p, 0, 0, 1.7, 5.6, 1.4, 5.6, sides, 'trim', 'trim')
        band(p, 0, 0, 1.4, 5.3, 1.4, 5.6, sides, 'trim', 'trim', inner=True)
        disc(p, 0, 0, 1.4, 5.3, sides, True, 'glass', 'panel')
    if lod == 0:
        band(p, 0, 0, 2.9, 3.1, 3.05, 3.1, sides, 'trim', 'trim')
        band(p, 0, 0, 3.05, 3.1, 3.05, 3.7, sides, 'trim', 'trim')
        band(p, 0, 0, 3.05, 3.7, 2.9, 3.7, sides, 'trim', 'trim')
    if lod == 2:
        bx(p, -5.8, -3.2, 1.8, 4.0, -3.6, 3.6, 'mass', 'plated', faces='FKTLR')
        return p
    bx(p, -5.8, -3.2, 1.8, 4.0, -3.6, 3.6, 'mass', 'plated', faces='FKTLR')            # machinery house
    bx(p, 3.2, 5.8, 1.8, 3.2, -3.0, 3.0, 'mass', 'plated', faces='FKTLR')              # motor house
    if lod == 0:
        bx(p, -5.2, -3.6, 4.0, 5.2, -2.8, -1.0, 'mass', 'plated', faces='FKTLR')       # motors on the house roof
        bx(p, -5.2, -3.6, 4.0, 5.2, 1.0, 2.8, 'mass', 'plated', faces='FKTLR')
        for z in (-3.62, 3.62):
            p.face([(-5.2, 2.2, z), (-3.8, 2.2, z), (-3.8, 3.6, z), (-5.2, 3.6, z)], 'mass', 'roller', hint=(0, 0, 1 if z > 0 else -1))
        railing(p, [(-6, -4.2), (6, -4.2), (6, 4.2), (-6, 4.2)], 1.8, h=1.1, spacing=3.0, closed=True)
    else:
        for x in (-6, 6):
            beam(p, (x, 2.9, -4.2), (x, 2.9, 4.2), 0.15, 'trim', 'trim')
    return p


@piece('ladle-crane-beam', budget=(500, 160, 40), box=((-5.2, -3, -1), (5.2, 0, 1)), truth='D',
       mount={'on': 'ladle-crane-ropes', 'at': [0.0, 0.0, 0.0], 'note': 'origin at the rope attach plane (the sheave tops); hangs to y -3'},
       hook_span=8.6, pin_height=-1.9,
       ref='ref 03 (a ladle hung on C hooks from a lifting beam), ref 02 (hook blocks under the crab), the ASSET-085 ladle gantry',
       notes='10 m lifting beam, long axis x (passes between the girders), hazard-banded ends, two sheave blocks at x +-2, two C hooks whose throats are at x +-4.3, y -1.9 '
             '(the ladle trunnion pins). Origin: the rope attach plane.')
def beam_piece(lod):
    p = P('ladle-crane-beam', ((-5.2, -3, -1), (5.2, 0, 1)))
    if lod == 2:
        bx(p, -5, 5, -1.9, -1.0, -1, 1, 'mass', 'plated', faces='FKTLR')
        for s in (-1, 1):
            bx(p, s * 4.85 - 0.2, s * 4.85 + 0.2, -2.5, -1.0, -0.2, 0.2, 'trim', 'trim', faces='FKLR')
        return p
    hz_box(p, -5, 5, -1.9, -1.0, -1, 1, 'LR', 'FKTB', 'mass', 'plated', w=0.6)
    for sx in (-1, 1):                                                       # backing under the hazard stripes
        p.face([(sx * 4.97, -1.9, -1), (sx * 4.97, -1.0, -1), (sx * 4.97, -1.0, 1), (sx * 4.97, -1.9, 1)], 'glass', 'panel', hint=(sx, 0, 0))
    for x in (-2.0, 2.0):
        bx(p, x - 0.6, x + 0.6, -1.0, 0.0, -0.9, 0.9, 'mass', 'plated', faces='FKTLR')
    for s in (-1, 1):
        hook(p, s * 4.85, -1.5, 0, opens=-s, t=0.35, seg=4 if lod == 0 else 3, shank=0.4, r=0.55)
    if lod == 0:
        for s in (-1, 1):
            bx(p, s * 4.85 - 0.3, s * 4.85 + 0.3, -1.9, -0.9, -0.5, 0.5, 'trim', 'trim', faces='FKBLR')
    return p


@piece('ladle-crane-ropes', budget=(48, 24), box=((-2.2, -1, -0.9), (2.2, 0, 0.9)), truth='D',
       mount={'on': 'ladle-crane-crab', 'at': [0.0, 1.8, 0.0], 'note': 'origin at the rope top; four falls hang 1 m to y -1, scale Y to the hook height'},
       ref='ref 02 and ref 03 (rope falls from the crab down to the hook block)',
       notes='Four rope falls at (x +-2.0, z +-0.7), 0.2 m, built 1 m tall: scale Y by the drop (from the crab slot to the sheave tops) so the hook height is free. LOD1 is two falls.')
def ropes(lod):
    p = P('ladle-crane-ropes', ((-2.2, -1, -0.9), (2.2, 0, 0.9)))
    if lod == 1:
        for x in (-2.0, 2.0):
            beam(p, (x, 0, 0), (x, -1, 0), 0.3, 'glass', 'panel', caps=(False, False))
        return p
    for x in (-2.0, 2.0):
        for z in (-0.7, 0.7):
            beam(p, (x, 0, z), (x, -1, z), 0.2, 'glass', 'panel')
    return p


@piece('ladle-hung', budget=(600, 200, 56), box=((-4.6, -6.4, -4.3), (4.6, 1.6, 4.3)), truth='-',
       mount={'on': 'ladle-crane-beam', 'at': [0.0, -1.9, 0.0], 'note': 'origin at the trunnion axis: hooks at y -1.9 on the beam; bottom at -6.4, rim at +1.6'},
       ref='ref 03 (ladle hung on C hooks, glowing slag), ref 02 (a hung ladle under a crane), the ASSET-085 ladle gantry',
       notes='The ladle in its hung pose, 7 m across the shell and 8 m tall (about one mech): tapered riveted bowl, two strap bands, a thick lip, a spout toward +z, trunnion pins '
             'at x +-4.6 and a slag crust in the glow role. A standing ladle is the meltshop piece; this one carries no foot.')
def ladle_hung(lod):
    p = P('ladle-hung', ((-4.6, -6.4, -4.3), (4.6, 1.6, 4.3)))
    s = 12 if lod == 0 else 8 if lod == 1 else 6

    def r(y):
        return 2.5 + (y + 6.4) / 7.2
    if lod == 2:
        disc(p, 0, 0, 2.5, -6.4, s, False, 'mass', 'plated')
        band(p, 0, 0, 2.5, -6.4, 3.5, 0.8, s, 'mass', 'plated')
        band(p, 0, 0, 3.8, 0.8, 3.8, 1.6, s, 'trim', 'trim')
        disc(p, 0, 0, 3.8, 1.6, s, True, 'glow', 'glow')
        for sx in (-1, 1):
            bx(p, sx * 3.5 - (0 if sx > 0 else 1.1), sx * 3.5 + (1.1 if sx > 0 else 0), -0.35, 0.35, -0.35, 0.35, 'trim', 'trim', faces='FKTB')
        return p
    disc(p, 0, 0, 2.5, -6.4, s, False, 'mass', 'plated')
    band(p, 0, 0, 2.5, -6.4, 3.5, 0.8, s, 'mass', 'plated')
    band(p, 0, 0, 3.5, 0.8, 3.8, 0.8, s, 'trim', 'trim')                           # lip soffit
    band(p, 0, 0, 3.8, 0.8, 3.8, 1.6, s, 'trim', 'trim')
    band(p, 0, 0, 3.8, 1.6, 3.2, 1.6, s, 'trim', 'trim')                           # lip top
    band(p, 0, 0, 3.0, 0.9, 3.2, 1.6, s, 'mass', 'plated', inner=True)
    disc(p, 0, 0, 3.0, 0.9, s, True, 'glow', 'glow')                               # slag crust
    if lod == 0:
        for y0 in (-4.2, -1.8):                                                    # riveted strap bands
            y1 = y0 + 0.5
            band(p, 0, 0, r(y0), y0, r(y0) + 0.14, y0, s, 'trim', 'trim')
            band(p, 0, 0, r(y0) + 0.14, y0, r(y1) + 0.14, y1, s, 'trim', 'trim')
            band(p, 0, 0, r(y1) + 0.14, y1, r(y1), y1, s, 'trim', 'trim')
        for sx in (-1, 1):
            bx(p, sx * 3.3 - 0.2, sx * 3.3 + 0.2, -1.2, 1.2, -0.9, 0.9, 'mass', 'plated', faces='FKTB' + ('R' if sx > 0 else 'L'))
    for sx in (-1, 1):                                                             # trunnion pins
        x0, x1 = (3.3, 4.6) if sx > 0 else (-4.6, -3.3)
        bx(p, x0, x1, -0.35, 0.35, -0.35, 0.35, 'trim', 'trim', faces='FKTB' + ('R' if sx > 0 else 'L'))
    bx(p, -0.9, 0.9, 0.2, 1.6, 3.4, 4.3, 'mass', 'plated', faces='FKTLR')          # spout
    return p


# ================================================================ seal
# Close every opening a camera can see (hall/seal_common.py), so no back face shows from outside; the caps cost a few triangles.
import seal_common as SEAL
for _pid, (_fn, _meta) in list(PIECES.items()):
    PIECES[_pid] = (SEAL.sealed(_fn, _pid), _meta)


# ================================================================ build
def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = argv[argv.index('--out') + 1] if '--out' in argv else os.path.join(K.REPO, 'art', 'drafts', 'ASSET-106', 'meshes', 'hall')
    only = argv[argv.index('--only') + 1].split(',') if '--only' in argv else None
    table_path = os.path.join(HERE, 'hall-pieces.json')
    table = json.load(open(table_path)) if os.path.exists(table_path) else {}
    errors = []
    K.clear_scene()
    for pid, (fn, meta) in PIECES.items():
        if only and pid not in only:
            continue
        budget = meta['budget']
        row = {'set': 'm', 'asset': 'ASSET-106', 'package': 'hall', 'pending_id': True, 'round': 'r1', 'status': 'draft'}
        for lod in range(len(budget)):
            p = fn(lod)
            if meta.get('wall'):
                errs = p.check()
                bx0, bx1 = meta['box']
                if not errs and abs(p.w - (bx1[0] - bx0[0])) > 1e-6: errs = ['bad width']
            else:
                errs = check_box(p, meta['box'])
            if errs: errors.append('%s lod%d: %s' % (pid, lod, errs))
            name = '%s-lod%d' % (pid, lod)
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
        row.update({'w': round(x1 - x0, 3), 'h': round(y1 - y0, 3), 'depth': round(z1 - z0, 3), 'lods': len(budget),
                    'pivot': 'kit wall frame (lower-left corner on the wall plane)' if meta.get('wall') else 'see notes (footprint centre on y 0 unless a mount is named)',
                    'frame': 'wall' if meta.get('wall') else 'free'})
        row.update({k: v for k, v in meta.items() if k not in ('budget', 'wall')})
        row['box'] = [list(meta['box'][0]), list(meta['box'][1])]
        table[pid] = row
        print('%-26s tri %s   box %s' % (pid, ' / '.join(str(row['tri%d' % i]) for i in range(len(budget))), meta['box']))
        for ob in list(K.bpy.data.objects): K.bpy.data.objects.remove(ob, do_unlink=True)
    table = {k: table[k] for k in PIECES if k in table}
    with open(table_path, 'w') as f:
        json.dump(table, f, indent=1, sort_keys=True); f.write('\n')
    print('wrote', os.path.relpath(table_path, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
