"""Build the Foundry yard props (P6, ASSET-099) in headless Blender 5.3.

  blender -b -P art/hardlight/kit/foundry/blender/props/build_props.py [-- --out <dir>] [--only <id>]

Free-standing props: origin at the footprint centre on y = 0, +X along, +Z forward (the kit README frame), metres, roles in
COLOR_0 (mass, trim, glow, glass), F atlas strips only (plated, plinth, trim, panel, roof, pipe, glow, glazing). Two authored
LODs (LOD1 = the far ring's silhouette). Budgets per class below. The build exits 1 on a piece outside its box, a missing
COLOR_0 / TEXCOORD_0 / NORMAL, a GLB triangle count that differs from the built one, a count over budget, a gate leg in
the street clearance, a tank car or mast with a face the contract forbids, or a voxel box that does not cover its mesh.

Writes <out>/<id>-lod<n>.glb (default art/drafts/ASSET-099/meshes/props) and props-pieces.json beside this script.
"""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import props_common as C
import kit_common as K
from kit_common import Piece
from props_common import frustum, annulus, drum_x, ladder, rail_ring, abox, rect_n, disc_z, TAU

PIECES = {}


def prop(pid, w, h, d, budget, **meta):
    def reg(fn):
        PIECES[pid] = dict(fn=fn, w=w, h=h, d=d, budget=budget, **meta)
        return fn
    return reg


def new(pid, w, h, d): return Piece(pid, w, h, 0.0, 'prop', roof=True, depth=d)


# ------------------------------------------------------------------ tank farm tanks
def tank(pid, R, H, lod):
    p = new(pid, 2 * R, H, 2 * R)
    Hb = H - 1.0                                   # shell and deck; the rail stands on the deck
    S = 16 if lod == 0 else 8
    if lod == 0:
        frustum(p, 0, 0, R, 0, R, 0.6, S, 'mass', 'plinth')                       # plinth ring
        annulus(p, 0, 0, R - 0.3, R, 0.6, S, 'trim', 'trim')                       # its ledge
        n = max(2, round((Hb - 1.2) / 2.2)); y = 0.6
        for k in range(n):                                                         # shell rings, one plate row each
            y1 = 0.6 + (Hb - 1.2) * (k + 1) / n
            frustum(p, 0, 0, R - 0.3, y, R - 0.3, y1, S, 'mass', 'plated', u0=0.25 * k); y = y1
        frustum(p, 0, 0, R, Hb - 0.6, R, Hb, S, 'trim', 'trim', top=('trim', 'roof'))   # lip and the deck (walkable)
        # roof hatch, off centre
        hx = R * 0.3
        frustum(p, hx, -R * 0.2, 0.6, Hb, 0.6, Hb + 0.4, 6, 'trim', 'trim', top=('mass', 'panel'))
        a0 = math.pi / 16
        rail_ring(p, 0, 0, R - 0.15, Hb, Hb + 1.0, 16, a0, gap=(3,), post_extra=(3,))
        ladder(p, 'z', 1, 0.0, R - 0.3, 0.7, Hb + 1.0)
    else:
        frustum(p, 0, 0, R, 0, R, 0.6, S, 'mass', 'plinth')
        frustum(p, 0, 0, R - 0.3, 0.6, R - 0.3, Hb - 0.6, S, 'mass', 'plated')
        frustum(p, 0, 0, R, Hb - 0.6, R, Hb, S, 'trim', 'trim', top=('trim', 'roof'))
        frustum(p, 0, 0, R - 0.15, Hb + 0.85, R - 0.15, Hb + 1.0, S, 'trim', 'trim')
        rect_n(p, 'z', 1, R - 0.3, -0.25, 0.25, 0.7, Hb, 'trim', 'trim')
    return p


for _R, _H, _id in ((4, 10, 'tank-farm-tank-8'), (6, 14, 'tank-farm-tank-12')):
    prop(_id, 2 * _R, _H, 2 * _R, (700, 150), cls='large', hide_cover=True,
         voxel_boxes=[dict(x0=-_R, x1=_R, y0=0, y1=_H - 1, z0=-_R, z1=_R)],
         walkable_tops=[dict(y=_H - 1.0, shape='disc', r=_R - 0.5, note='roof deck inside the rail; hatch 0.6 m off centre; ladder gap on +z')],
         note='8 and 12 m tanks; shell and deck to H-1, a 1 m rail on the deck')(lambda lod, _id=_id, _R=_R, _H=_H: tank(_id, _R, _H, lod))


# ------------------------------------------------------------------ bund wall
@prop('bund-wall', 8, 2.0, 1.2, (300, 40), cls='set', hide_cover=True,
      voxel_boxes=[dict(x0=-4, x1=4, y0=0, y1=2, z0=-0.5, z1=0.5)],
      walkable_tops=[dict(y=2.0, x0=-4, x1=4, z0=-0.5, z1=0.5, note='coping')], note='8 m low retaining wall round a tank')
def bund(lod):
    p = new('bund-wall', 8, 2.0, 1.2)
    if lod == 0:
        p.box(-4, 4, 0, 0.6, -0.6, 0.6, 'mass', 'plinth', faces='FKLRT')           # foot
        p.box(-4, 4, 0.6, 1.8, -0.4, 0.4, 'mass', 'plated', faces='FKLR')          # wall
        p.box(-4, 4, 1.8, 2.0, -0.5, 0.5, 'trim', 'trim', faces='FKLRT')           # coping
        for x in (-3, -1, 1, 3):                                                   # pilasters both sides
            for z0, z1, f in ((0.4, 0.6, 'FLRT'), (-0.6, -0.4, 'KLRT')):
                p.box(x - 0.25, x + 0.25, 0.6, 1.8, z0, z1, 'trim', 'trim', faces=f)
    else:
        p.box(-4, 4, 0, 1.8, -0.5, 0.5, 'mass', 'plated', faces='FKLR')
        p.box(-4, 4, 1.8, 2.0, -0.5, 0.5, 'trim', 'trim', faces='FKLRT')
    return p


# ------------------------------------------------------------------ tank car (no red: not State, K24)
@prop('tank-car', 16, 4.5, 3, (700, 150), cls='large', hide_cover=True,
      voxel_boxes=[dict(x0=-8, x1=8, y0=0, y1=4, z0=-1.5, z1=1.5)],
      walkable_tops=[dict(y=3.75, x0=-6, x1=6, z0=-0.4, z1=0.4, note='walkway over the barrel; dome at the middle')],
      no_red=True, note='16 x 3 x 4.5 rail tank car; mass and trim roles only (K24: never State red)')
def tankcar(lod):
    p = new('tank-car', 16, 4.5, 3)
    cy, r = 2.1, 1.5
    if lod == 0:
        drum_x(p, -7.0, 7.0, cy, 0, r, 12, 'mass', 'plated', caps=('mass', 'mass'), segs=4)
        p.box(-7.7, 7.7, 0.5, 0.8, -0.7, 0.7, 'trim', 'trim', faces='FKBT')       # underframe
        for sx in (-1, 1):
            p.box(min(sx * 7.55, sx * 7.8), max(sx * 7.55, sx * 7.8), 0.5, 1.0, -1.3, 1.3, 'trim', 'trim', faces='FKLRT')   # headstock
            for z in (-0.9, 0.9):                                                  # buffers
                p.box(min(sx * 7.8, sx * 8.0), max(sx * 7.8, sx * 8.0), 0.65, 1.35, z - 0.3, z + 0.3, 'trim', 'trim', faces='FKLRT')
        for bx in (-5.2, 5.2):                                                     # bogies
            p.box(bx - 1.5, bx + 1.5, 0.45, 0.75, -1.0, 1.0, 'trim', 'trim', faces='FKLRT')
            for z in (-1.35, 1.35):
                p.box(bx - 1.4, bx + 1.4, 0.2, 0.8, z - 0.15, z + 0.15, 'mass', 'plinth', faces='FKLRT')
                for wx in (-0.9, 0.9):
                    disc_z(p, bx + wx, 0.45, z + (0.15 if z > 0 else -0.15), 0.45, 8, 'trim', 'trim', 1 if z > 0 else -1)
        p.box(-6, 6, 3.6, 3.75, -0.4, 0.4, 'trim', 'trim', faces='FKLRT')          # walkway
        frustum(p, 0, 0, 0.7, 3.75, 0.7, 4.5, 8, 'mass', 'plated', a0=TAU / 16, top=('trim', 'roof'))   # dome
        for sx in (-1, 1):                                                         # an end ladder each
            ladder(p, 'x', sx, 0.0, sx * 7.0, 0.8, 3.7)
    else:
        drum_x(p, -7.0, 7.0, cy, 0, r, 8, 'mass', 'plated', caps=('mass', 'mass'), segs=1)
        p.box(-8, 8, 0.4, 1.0, -1.0, 1.0, 'trim', 'trim', faces='FKLRT')
        p.box(-6.6, -3.8, 0.0, 0.8, -1.5, 1.5, 'mass', 'plinth', faces='FKLRT')
        p.box(3.8, 6.6, 0.0, 0.8, -1.5, 1.5, 'mass', 'plinth', faces='FKLRT')
        p.box(-0.7, 0.7, 3.6, 4.5, -0.7, 0.7, 'trim', 'trim', faces='FKLRT')
    return p


# ------------------------------------------------------------------ bottle rack
@prop('bottle-rack', 2, 1.5, 1, (150, 40), cls='clutter', hide_cover=False, voxel_boxes=[], walkable_tops=[],
      note='2 x 1 x 1.5, eight gas bottles in a frame; clutter, no voxels')
def bottles(lod):
    p = new('bottle-rack', 2, 1.5, 1)
    if lod == 0:
        p.box(-1, 1, 0, 0.1, -0.5, 0.5, 'trim', 'trim', faces='FKLRT')
        for row, z in ((0, 0.25), (1, -0.25)):
            for k in range(4):
                x = -0.75 + 0.5 * k
                only = None if row == 0 else [i for i in range(5) if math.sin(TAU * (i + 0.5) / 5) > 0.05]
                frustum(p, x, z, 0.23, 0.1, 0.23, 1.1, 5, 'mass', 'plated', only=only, u0=0.5 * k)
                frustum(p, x, z, 0.23, 1.1, 0.07, 1.3, 5, 'mass', 'plated', only=only, top=('trim', 'trim') if row == 0 else None)
        p.box(-1, 1, 1.0, 1.1, 0.27, 0.35, 'trim', 'trim', faces='F')              # front chain rail
    else:
        p.box(-1, 1, 0, 1.3, -0.5, 0.5, 'mass', 'plated', faces='FKLRT')
    return p


# ------------------------------------------------------------------ transformer
@prop('transformer', 4, 4, 3, (300, 60), cls='set', hide_cover=True,
      voxel_boxes=[dict(x0=-2, x1=2, y0=0, y1=3, z0=-1.5, z1=1.5)], walkable_tops=[],
      note='4 x 3 x 4 oil transformer, three bushing insulators on the lid; the bushings are not walkable')
def transformer(lod):
    p = new('transformer', 4, 4, 3)
    if lod == 0:
        p.box(-1.6, 1.6, 0, 0.4, -1.1, 1.1, 'mass', 'plinth', faces='FKLR')
        p.box(-1.7, 1.7, 0.4, 2.6, -1.2, 1.2, 'mass', 'plated', faces='FKLRT')     # tank
        p.box(-1.8, 1.8, 2.6, 2.8, -1.3, 1.3, 'trim', 'trim', faces='FKLRT')       # lid flange
        for sx in (-1, 1):                                                         # radiator banks at the ends
            for k in range(3):
                zc = -0.9 + 0.9 * k
                p.box(sx * 1.7 + (0.0 if sx > 0 else -0.3), sx * 1.7 + (0.3 if sx > 0 else 0.0), 0.7, 2.5, zc - 0.3, zc + 0.3, 'trim', 'trim', faces='FKLRT' if sx > 0 else 'FKLRT')
        p.box(-1.2, 1.2, 2.8, 3.3, -0.5, -0.1, 'mass', 'plated', faces='FKLRT')    # conservator
        for x in (-1.0, 0.0, 1.0):                                                 # three bushings, stacked cones
            for k in range(3):
                y = 2.8 + 0.4 * k
                frustum(p, x, 0.5, 0.36, y, 0.18, y + 0.4, 6, 'trim', 'trim', top=('trim', 'trim') if k == 2 else None)
    else:
        p.box(-2.0, 2.0, 0, 2.8, -1.3, 1.3, 'mass', 'plated', faces='FKLRT')
        for x in (-1.0, 0.0, 1.0):
            frustum(p, x, 0.5, 0.3, 2.8, 0.15, 4.0, 4, 'trim', 'trim')
    return p


# ------------------------------------------------------------------ height gate
@prop('height-gate', 24, 16, 3, (700, 150), cls='large', hide_cover=True,
      voxel_boxes=[dict(x0=-12, x1=-10, y0=0, y1=14, z0=-1.5, z1=1.5), dict(x0=10, x1=12, y0=0, y1=14, z0=-1.5, z1=1.5),
                   dict(x0=-12, x1=12, y0=14, y1=16, z0=-1, z1=1)],
      walkable_tops=[dict(y=16, x0=-12, x1=12, z0=-1, z1=1, note='the beam; ladder on the west leg front')],
      street_clear=dict(width=20, height=14, note='nothing with |x| < 10 below y = 14: the legs stand off the street'),
      note='24 m gate, 14 m clear under the beam, hazard bands as geometry, glow warning lamps')
def gate(lod):
    p = new('height-gate', 24, 16, 3)
    legs = ((-12, -10.3), (10.3, 12))
    if lod == 0:
        for sx, (a, b) in zip((-1, 1), legs):
            ia, ib = (a + 0.3, b - 0.0) if sx < 0 else (a, b - 0.3)               # leg shaft inside the belts
            p.box(ia, ib, 0.6, 14, -1.3, 1.3, 'mass', 'plated', faces='FKLR')
            for y in (0.0, 4.2, 8.4, 12.2):                                        # plinth and belts
                p.box(sx * 12 if sx < 0 else 10, sx * 10 if sx < 0 else 12, y, y + (0.6 if y == 0 else 0.4), -1.5, 1.5, 'trim', 'trim', faces='FKLRT')
        for k in range(24):                                                        # the beam's hazard band, alternating
            x0 = -12 + k
            role, strip = ('trim', 'trim') if k % 2 == 0 else ('mass', 'panel')
            rect_n(p, 'z', 1, 1.0, x0, x0 + 1, 14, 15, role, strip)
            rect_n(p, 'z', -1, -1.0, x0, x0 + 1, 14, 15, role, strip)
        for k in range(20):                                                        # the hazard soffit over the street
            x0 = -10 + k
            role, strip = ('trim', 'trim') if k % 2 == 0 else ('mass', 'panel')
            p.face([(x0, 14, -1), (x0 + 1, 14, -1), (x0 + 1, 14, 1), (x0, 14, 1)], role, strip, hint=(0, -1, 0))
        p.box(-12, -10, 14, 16, -1, 1, 'mass', 'plated', faces='B')                # leg heads' undersides stay closed
        p.box(10, 12, 14, 16, -1, 1, 'mass', 'plated', faces='B')
        for sg in (-1, 1):                                                         # the band's end caps
            p.face([(sg * 12, 14, -1), (sg * 12, 15, -1), (sg * 12, 15, 1), (sg * 12, 14, 1)], 'trim', 'trim', hint=(sg, 0, 0))
        p.box(-12, 12, 15, 16, -1, 1, 'mass', 'panel', faces='FKLRT')              # upper beam
        for x in (-11.3, -10.3, 9.3, 10.3):                                        # glow warning lamps, both faces
            p.box(x, x + 0.7, 15.2, 15.8, 1.0, 1.25, 'glow', 'glow', faces='FLRT')
            p.box(x, x + 0.7, 15.2, 15.8, -1.25, -1.0, 'glow', 'glow', faces='KLRT')
        ladder(p, 'z', 1, -11.0, 1.3, 0.8, 16.0)
    else:
        for a, b in legs:
            p.box(a, b, 0, 14, -1.5, 1.5, 'mass', 'plated', faces='FKLR')
        p.box(-12, 12, 14, 16, -1, 1, 'trim', 'trim', faces='FKLRTB')
    return p


# ------------------------------------------------------------------ yard masts
def mast(pid, H, lod):
    p = new(pid, 4, H, 2)
    S = 8 if lod == 0 else 4
    p.box(-1, 1, 0, 0.8, -1, 1, 'mass', 'plinth', faces='FKLRT')
    n = 3 if lod == 0 else 1
    for k in range(n):
        y0 = 0.8 + (H - 1.8) * k / n; y1 = 0.8 + (H - 1.8) * (k + 1) / n
        r0 = 0.45 - 0.2 * (y0 - 0.8) / (H - 1.8); r1 = 0.45 - 0.2 * (y1 - 0.8) / (H - 1.8)
        frustum(p, 0, 0, r0, y0, r1, y1, S, 'mass', 'plated', a0=TAU / (2 * S), u0=0.25 * k)
    frustum(p, 0, 0, 0.25, H - 1.0, 0.12, H, S, 'trim', 'trim', a0=TAU / (2 * S), top=('trim', 'trim'))   # crown and rod
    p.box(-1.8, 1.8, H - 1.0, H - 0.8, -0.1, 0.1, 'trim', 'trim', faces='FKLRTB')                       # arm
    for x in (-1.3, 1.3):                                                      # sodium heads: glow underside and lens
        p.box(x - 0.5, x + 0.5, H - 1.45, H - 1.0, -0.35, 0.35, 'trim', 'trim', faces='FKLRT')
        p.face([(x - 0.4, H - 1.45, -0.25), (x + 0.4, H - 1.45, -0.25), (x + 0.4, H - 1.45, 0.25), (x - 0.4, H - 1.45, 0.25)], 'glow', 'glow', hint=(0, -1, 0))
        if lod == 0:
            rect_n(p, 'z', 1, 0.35, x - 0.35, x + 0.35, H - 1.4, H - 1.1, 'glow', 'glow')
    if lod == 0: ladder(p, 'z', 1, 0.0, 0.42, 0.9, H - 1.1, rung=0.8)
    return p


for _H in (16, 20):
    prop('yard-mast-%d' % _H, 4, _H, 2, (400, 100), cls='large', hide_cover=False, voxel_boxes=[], walkable_tops=[],
         note='%d m mast, two sodium heads (glow role underside and lens), ladder on +z; a pole: no cover, no voxels' % _H)(
        lambda lod, _H=_H: mast('yard-mast-%d' % _H, _H, lod))


# ------------------------------------------------------------------ fan unit
@prop('fan-unit', 3, 3, 3, (300, 60), cls='set', hide_cover=True,
      voxel_boxes=[dict(x0=-1.5, x1=1.5, y0=0, y1=3, z0=-1.5, z1=1.5)],
      walkable_tops=[dict(y=3.0, shape='disc', r=1.3, note='fan guard ring and spokes')], note='3 x 3 x 3 cooling fan on legs')
def fan(lod):
    p = new('fan-unit', 3, 3, 3)
    a0 = TAU / 16
    if lod == 0:
        for x in (-1.35, 1.35):
            for z in (-1.35, 1.35):
                p.box(x - 0.15, x + 0.15, 0, 0.8, z - 0.15, z + 0.15, 'trim', 'plinth', faces='FKLR')
        p.box(-1.4, 1.4, 0.8, 2.2, -1.4, 1.4, 'mass', 'plated', faces='FKLRTB')
        for y in (1.1, 1.5, 1.85):                                                 # louvres, front
            p.box(-1.2, 1.2, y, y + 0.15, 1.4, 1.5, 'trim', 'trim', faces='FT')
        frustum(p, 0, 0, 1.4, 2.2, 1.3, 3.0, 8, 'trim', 'trim', a0=a0)
        annulus(p, 0, 0, 1.0, 1.3, 3.0, 8, 'trim', 'trim', a0=a0)
        frustum(p, 0, 0, 1.0, 2.7, 1.0, 3.0, 8, 'trim', 'trim', a0=a0, inward=True)
        frustum(p, 0, 0, 1.0, 2.7, 1.0, 2.7, 8, 'glass', 'glazing', a0=a0, top=('glass', 'glazing'))
        p.box(-1.0, 1.0, 2.85, 2.97, -0.08, 0.08, 'trim', 'trim', faces='FKT')     # spokes
        p.box(-0.08, 0.08, 2.85, 2.97, -1.0, 1.0, 'trim', 'trim', faces='LRT')
        frustum(p, 0, 0, 0.3, 2.7, 0.3, 3.0, 6, 'trim', 'trim', top=('trim', 'trim'))   # hub
    else:
        p.box(-1.5, 1.5, 0, 2.2, -1.5, 1.5, 'mass', 'plated', faces='FKLRT')
        frustum(p, 0, 0, 1.4, 2.2, 1.3, 3.0, 8, 'trim', 'trim', a0=a0, top=('glass', 'glazing'))
    return p


# ------------------------------------------------------------------ sandbags
@prop('sandbags', 4, 1.2, 1, (150, 20), cls='clutter', hide_cover=False,
      voxel_boxes=[dict(x0=-2, x1=2, y0=0, y1=1, z0=-0.5, z1=0.5)],
      walkable_tops=[dict(y=1.2, x0=-1, x1=1, z0=-0.5, z1=0.5, note='top row, 2 m')], note='4 m stepped sandbag wall, bags alternate mass and trim')
def sandbags(lod):
    p = new('sandbags', 4, 1.2, 1)
    if lod == 0:
        rows = ((0.0, (-1.5, -0.5, 0.5, 1.5)), (0.4, (-1.0, 0.0, 1.0)), (0.8, (-0.5, 0.5)))
        for y, xs in rows:
            for k, x in enumerate(xs):
                role, strip = ('mass', 'panel') if (k + int(y * 5)) % 2 == 0 else ('trim', 'plinth')
                f = 'FKT' + ('L' if k == 0 else '') + ('R' if k == len(xs) - 1 else '')
                p.box(x - 0.5, x + 0.5, y, y + 0.4, -0.5, 0.5, role, strip, faces=f)
    else:
        for sgn in (1, -1):
            p.face([(-2, 0, sgn * 0.5), (2, 0, sgn * 0.5), (1, 1.2, sgn * 0.3), (-1, 1.2, sgn * 0.3)], 'mass', 'panel', hint=(0, 0.4, sgn))
        p.face([(-1, 1.2, -0.3), (1, 1.2, -0.3), (1, 1.2, 0.3), (-1, 1.2, 0.3)], 'trim', 'plinth', hint=(0, 1, 0))
        p.face([(-2, 0, -0.5), (-2, 0, 0.5), (-1, 1.2, 0.3), (-1, 1.2, -0.3)], 'mass', 'panel', hint=(-1, 0.4, 0))
        p.face([(2, 0, -0.5), (2, 0, 0.5), (1, 1.2, 0.3), (1, 1.2, -0.3)], 'mass', 'panel', hint=(1, 0.4, 0))
    return p


# ------------------------------------------------------------------ run
def piece_checks(pid, p, lod, m):
    errs = C.check_box(p, m['w'], m['h'], m['d'])
    if not any(f['role'] == 'mass' for f in p.faces): errs.append('no mass face')
    for f in p.faces:
        if f['role'] not in K.ROLE: errs.append('bad role %s' % f['role'])
        if f['uvs'] is None or len(f['uvs']) != len(f['pts']): errs.append('uv count')
    if pid == 'height-gate':
        for f in p.faces:
            for x, y, z in f['pts']:
                if abs(x) < 10 - 1e-6 and y < 14 - 1e-6: errs.append('gate: %s inside the street clearance' % ((x, y, z),)); break
    if pid.startswith('yard-mast') and not any(f['role'] == 'glow' for f in p.faces): errs.append('mast without glow heads')
    if m.get('no_red') and any(f['role'] not in ('mass', 'trim', 'glass') for f in p.faces): errs.append('tank car has a glow role face')
    bxs = m['voxel_boxes']
    if bxs:   # the voxel boxes' union must cover the mesh's footprint within one cell (a mech cannot hide in a gap)
        xs = [f for f in p.faces]
        mn = [min(c[i] for f in xs for c in f['pts']) for i in range(3)]
        mx = [max(c[i] for f in xs for c in f['pts']) for i in range(3)]
        bmn = [min(b[k] for b in bxs) for k in ('x0', 'y0', 'z0')]; bmx = [max(b[k] for b in bxs) for k in ('x1', 'y1', 'z1')]
        for i in range(3):
            if bmn[i] - mn[i] > 1.0 or mx[i] - bmx[i] > 1.0:
                errs.append('voxel box does not cover the mesh on axis %d (%s vs %s)' % (i, (bmn[i], bmx[i]), (mn[i], mx[i])))
    return errs


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = argv[argv.index('--out') + 1] if '--out' in argv else os.path.join(K.REPO, 'art', 'drafts', 'ASSET-099', 'meshes', 'props')
    only = argv[argv.index('--only') + 1] if '--only' in argv else None
    table, errors = {}, []
    K.clear_scene()
    for pid, m in PIECES.items():
        if only and pid != only: continue
        row = {k: m[k] for k in ('w', 'h', 'd', 'cls', 'hide_cover', 'voxel_boxes', 'walkable_tops', 'note')}
        for k in ('no_red', 'street_clear'):
            if k in m: row[k] = m[k]
        row.update({'frame': 'footprint centre on y = 0, +X along, +Z forward', 'strips': set()})
        for lod in (0, 1):
            p = m['fn'](lod)
            for e in piece_checks(pid, p, lod, m): errors.append('%s lod%d: %s' % (pid, lod, e))
            name = '%s-lod%d' % (pid, lod)
            ob = p.to_object(name)
            path = os.path.join(out, name + '.glb')
            K.export_glb(ob, path)
            st = K.glb_stats(path)
            for a in ('COLOR_0', 'TEXCOORD_0', 'NORMAL'):
                if a not in st['attrs']: errors.append('%s lod%d: no %s' % (pid, lod, a))
            if st['tris'] != p.tris(): errors.append('%s lod%d: GLB %d tris, built %d' % (pid, lod, st['tris'], p.tris()))
            if st['tris'] > m['budget'][lod]: errors.append('%s lod%d: %d tris over %d' % (pid, lod, st['tris'], m['budget'][lod]))
            for i, (lo, hi) in enumerate(zip(st['min'], st['max'])):
                lim = (m['w'] / 2, m['h'], m['d'] / 2)[i]; low = 0.0 if i == 1 else -lim
                if lo < low - 1e-3 or hi > lim + 1e-3: errors.append('%s lod%d: GLB bounds axis %d %.3f..%.3f' % (pid, lod, i, lo, hi))
            row['tri%d' % lod] = st['tris']; row['budget%d' % lod] = m['budget'][lod]
            row['bounds%d' % lod] = [[round(c, 3) for c in st['min']], [round(c, 3) for c in st['max']]]
            row['strips'] |= {f['strip'] if 'strip' in f else '' for f in p.faces}
            K.clear_scene()
        row.pop('strips')
        table[pid] = row
        print('%-18s tri %4d / %3d  %g x %g x %g' % (pid, row['tri0'], row['tri1'], m['w'], m['d'], m['h']))
    if not only:
        tp = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'props-pieces.json')
        if os.path.exists(tp):   # keep the r2 rows (build_props_r2.py writes them)
            for k, v in json.load(open(tp)).items():
                if v.get('round') == 'r2' and k not in table: table[k] = v
        json.dump(table, open(tp, 'w'), indent=1, sort_keys=True)
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
