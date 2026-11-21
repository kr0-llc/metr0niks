"""Build the Foundry city kit housing set (set h, ASSET-086) in Blender, headless.

  blender -b -P art/hardlight/kit/foundry/blender/build_housing.py [-- --only bay-window]

Tenements and workshop blocks (design/city-planning.md section 13, Recipes and Housing; plan section 3 naming). Pieces are rebuilt
from the measured layouts of the CC0 Quaternius Downtown City MegaKit (worn and white brick walls, brick corner columns, metal
and brick cornices, flat roof tiles, metal and worn-brick door frames, the plain awning, the fire escape), retextured onto our
roles and the H trim atlas (trim_layout_h.json, paint_atlas_h.py). The pack's walls are 0.2 m slabs with their windows sunk
behind the wall face and 0.02 to 0.1 m mouldings; our contract allows nothing behind the wall plane and draws ink only on steps of
0.15 m or more, so every piece keeps the pack's proportions (window and door outlines, sill and head heights, cornice profile,
awning pitch, fire escape deck and rail heights) and is rebuilt chunky; no pack vertex or texture ships.

Writes
  art/drafts/ASSET-086/meshes/h/kit-h-<id>-lod<n>.glb
  unity/Assets/Hardlight/Art/Meshes/FoundryKit/H/kit-h-<id>-lod<n>.glb (same bytes)
  rows "kit-h-<id>" in art/hardlight/kit/foundry/pieces.json (set h; every other row is kept)

Housing grid (section 13): bay 4 m, floor 3 m, base 4 m, top band 4 m. Middle bays are authored at 3 m (nominal_h 3), base bays at
4 m, corner piers at 16 m (foot and base belt kept below 4 m, so the hall rule "keep the foot to 8 m, stretch above" also holds).
"""
import json, os, shutil, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit_common as K
from kit_common import Piece

# the H strip table replaces set f's for every UV this script writes
K.LAYOUT = json.load(open(os.path.join(K.HERE, 'trim_layout_h.json')))
K.STRIPS = {s['name']: s for s in K.LAYOUT['strips']}

PIECES = {}
SOURCES = {}     # piece id -> the pack pieces whose layout it keeps


def piece(pid, *sources):
    def reg(fn):
        PIECES[pid] = fn; SOURCES[pid] = list(sources)
        return fn
    return reg


FLOOR, BASE = 3.0, 4.0
MID_V = ('range', 0.0, 3.0)          # a 3 m storey maps 1:1 onto the 3 m brick strip
BASE_V = ('range', 0.5, 3.5)         # the base's brick from the plinth top
# WhiteBrick_Window / Brick_Window_Square_Single: sill band 0.3 to 0.4, glass to the head band at 2.6; scaled to two tenement
# windows a bay (concept B tenements), 1.1 x 1.6 m, sill at 0.8 (a 2 m person's chest), head at 2.4
WIN = [(0.75, 1.85, 0.8, 2.4), (2.15, 3.25, 0.8, 2.4)]
SILL = [(0, 0.66), (0.24, 0.66), (0.24, 0.8), (0, 0.8)]
PLINTH = [(0, 0), (0.3, 0), (0.3, 0.38), (0.18, 0.5), (0, 0.5)]                 # WornBrick_Bottom: a 0.42 m dark band, made a step
BELT = [(0, 3.55), (0.3, 3.55), (0.3, 3.88), (0.2, 4.0), (0, 4.0)]              # the base top: trim marks structure, not storeys


def plinth(p, x0, x1, caps=(False, False)):
    p.extrude_x(PLINTH, x0, x1, 'trim', 'plinth', skip=(0,), caps=caps, cap_strip='plinth')


def belt(p, x0=0.0, x1=4.0):
    p.extrude_x(BELT, x0, x1, 'trim', 'trim')


# ---------------------------------------------------------------- middle bays (4 x 3)
@piece('bay-blank', 'WornBrick_Plain_3', 'WhiteBrick_Plain_3')
def bay_blank(lod):
    """The pack's plain 3 m brick wall, two modules to a bay: one brick face, V pinned to the storey. Also the top band (stretched
    by hgt / 3). The same quad at both LODs: the brick strip carries the wall."""
    p = Piece('bay-blank', 4, FLOOR, 0.3, 'bay')
    p.rect(0, 4, 0, FLOOR, 0, 'mass', 'mass', u=('phys', 0.0), v=MID_V)
    return p


@piece('bay-window', 'WhiteBrick_Window', 'Brick_Window_Square_Single')
def bay_window(lod):
    """Two framed tenement windows on brick: frame and reveals proud (0.12), a head ledge, a deep sill each. Glass on two 1 m
    glazing segments, so an instance U shift by k x 4 m shows two other windows (16 patterns)."""
    p = Piece('bay-window', 4, FLOOR, 0.3, 'bay')
    p.panel_holes(0, 4, 0, FLOOR, 0, WIN, 'mass', 'mass', u=('phys', 0.0), v=MID_V)
    for i, (x0, x1, y0, y1) in enumerate(WIN):
        if lod:
            p.rect(x0, x1, y0, y1, 0, 'glass', 'glazing', u=('fit', float(i), i + 1.0))
            continue
        X0, X1, Y0, Y1 = p.frame(x0, x1, y0, y1, 0.14, 0.12, 'trim', 'trim', outer='T')
        p.rect(X0, X1, Y0, Y1, 0, 'glass', 'glazing', u=('fit', float(i), i + 1.0))
        p.extrude_x(SILL, x0 - 0.08, x1 + 0.08, 'trim', 'trim', caps=(True, True))
    return p


@piece('bay-plated', 'WhiteBrick_Window')
def bay_plated(lod):
    """Section 13's boarded variant: bay-window's openings boarded over, boards proud 0.08 m in the trim role (another colour from
    the wall), on two 1 m board segments of the plated strip; the sills stay."""
    p = Piece('bay-plated', 4, FLOOR, 0.3, 'bay')
    p.panel_holes(0, 4, 0, FLOOR, 0, WIN, 'mass', 'mass', u=('phys', 0.0), v=MID_V)
    for i, (x0, x1, y0, y1) in enumerate(WIN):
        seg = (0.0, 1.0) if i == 0 else (2.0, 3.0)
        if lod:
            p.rect(x0, x1, y0, y1, 0, 'trim', 'plated', u=('fit',) + seg)
            continue
        p.box(x0, x1, y0, y1, 0, 0.08, 'trim', 'plated', faces='FTBLR', u=('fit',) + seg)
        p.extrude_x(SILL, x0 - 0.08, x1 + 0.08, 'trim', 'trim', caps=(True, True))
    return p


# ---------------------------------------------------------------- base bays (4 x 4)
@piece('bay-blank-base', 'WornBrick_Plain_4', 'WornBrick_Bottom')
def bay_blank_base(lod):
    """The base-zone blank (set f's variant name, here 4 m): plinth, brick, the base top belt."""
    p = Piece('bay-blank-base', 4, BASE, 0.3, 'bay')
    if lod:
        p.rect(0, 4, 0, 0.5, 0, 'trim', 'plinth'); p.rect(0, 4, 0.5, 3.55, 0, 'mass', 'mass', v=BASE_V); p.rect(0, 4, 3.55, 4, 0, 'trim', 'trim')
        return p
    plinth(p, 0, 4)
    p.rect(0, 4, 0.5, 3.55, 0, 'mass', 'mass', u=('phys', 0.0), v=BASE_V)
    belt(p)
    return p


@piece('bay-shutter', 'DoorFrame_MetalBrick')
def bay_shutter(lod):
    """A lock-up: a 3.2 x 2.7 m roller shutter (curtain in the TRIM role on the roller strip: colour it AwnTeal on workshop blocks,
    section 13), steel guide jambs, a roller box under the base top belt, plinth either side."""
    p = Piece('bay-shutter', 4, BASE, 0.4, 'bay')
    if lod:
        p.rect(0, 0.25, 0, 0.5, 0, 'trim', 'plinth'); p.rect(3.75, 4, 0, 0.5, 0, 'trim', 'plinth')
        p.panel_holes(0, 4, 0.5, 3.55, 0, [(0.25, 3.75, 0, 3.3)], 'mass', 'mass', u=('phys', 0.0), v=BASE_V)
        p.rect(0.25, 3.75, 0, 2.7, 0, 'trim', 'roller', u=('fit', 0.0, 4.0))
        p.rect(0.25, 3.75, 2.7, 3.3, 0, 'trim', 'trim')
        p.rect(0, 4, 3.55, 4, 0, 'trim', 'trim')
        return p
    plinth(p, 0, 0.25, caps=(False, True)); plinth(p, 3.75, 4, caps=(True, False))
    p.panel_holes(0, 4, 0.5, 3.55, 0, [(0.25, 3.75, 0, 3.0)], 'mass', 'mass', u=('phys', 0.0), v=BASE_V)
    p.box(0.25, 0.4, 0, 2.7, 0, 0.2, 'trim', 'trim', faces='FLR')                                         # guide jambs
    p.box(3.6, 3.75, 0, 2.7, 0, 0.2, 'trim', 'trim', faces='FLR')
    p.rect(0.4, 3.6, 0, 2.7, 0.05, 'trim', 'roller', u=('fit', 0.0, 4.0))                                  # curtain
    p.extrude_x([(0, 2.7), (0.4, 2.7), (0.4, 3.15), (0.25, 3.3), (0, 3.3)], 0.2, 3.8, 'trim', 'trim', caps=(True, True))   # roller box
    belt(p)
    return p


@piece('bay-workshop-front', 'DoorFrame_WornBrick', 'Metal_FirstFloor_Window', 'Door_3')
def bay_workshop_front(lod):
    """A shopfront: DoorFrame_WornBrick's door-and-sidelight outline and Metal_FirstFloor_Window's stall riser, rebuilt chunky.
    The display and transom are the GLOW role on the glow strip (lit at night: WinWarm, or the shop neon on the base, section 13);
    the door leaf is trim on the door strip; a blank sign board (trim) over the opening takes a picture-only sign or neon.
    No words anywhere."""
    p = Piece('bay-workshop-front', 4, BASE, 0.3, 'bay')
    if lod:
        p.rect(0, 0.3, 0, 3.55, 0, 'mass', 'mass', v=BASE_V); p.rect(3.7, 4, 0, 3.55, 0, 'mass', 'mass', v=BASE_V)
        p.rect(0.3, 2.45, 0, 0.6, 0, 'trim', 'plinth')
        p.rect(0.3, 2.45, 0.6, 2.3, 0, 'glow', 'glow', u=('fit', 0.0, 4.0))
        p.rect(2.45, 3.7, 0, 2.3, 0, 'trim', 'door', u=('fit', 0.0, 1.0))
        p.rect(0.3, 3.7, 2.3, 2.9, 0, 'glow', 'glow', u=('fit', 4.0, 8.0))
        p.rect(0.3, 3.7, 2.9, 3.55, 0, 'trim', 'trim')
        p.rect(0, 4, 3.55, 4, 0, 'trim', 'trim')
        return p
    plinth(p, 0, 0.3, caps=(False, True)); plinth(p, 3.7, 4, caps=(True, False))
    p.panel_holes(0, 4, 0.5, 3.55, 0, [(0.3, 3.7, 0, 2.9)], 'mass', 'mass', u=('phys', 0.0), v=BASE_V)
    p.box(0.3, 0.45, 0, 2.9, 0, 0.25, 'trim', 'trim', faces='FLR')                                        # jambs
    p.box(3.55, 3.7, 0, 2.9, 0, 0.25, 'trim', 'trim', faces='FLR')
    p.box(0.45, 2.45, 0, 0.6, 0, 0.1, 'trim', 'plinth', faces='FT')                                       # stall riser
    p.rect(0.45, 2.45, 0.6, 2.3, 0.04, 'glow', 'glow', u=('fit', 0.0, 4.0))                               # display
    p.box(2.45, 2.6, 0, 2.3, 0, 0.18, 'trim', 'trim', faces='FLR')                                        # mullion
    p.rect(2.6, 3.55, 0, 2.3, 0.04, 'trim', 'door', u=('fit', 0.0, 1.0))                                  # door leaf
    p.box(0.45, 3.55, 2.3, 2.42, 0, 0.18, 'trim', 'trim', faces='FTB')                                    # transom bar
    p.rect(0.45, 3.55, 2.42, 2.9, 0.04, 'glow', 'glow', u=('fit', 4.0, 8.0))                              # transom light
    p.box(0.2, 3.8, 2.95, 3.45, 0, 0.2, 'trim', 'trim', faces='FTBLR')                                    # sign board
    belt(p)
    return p


# ---------------------------------------------------------------- corner piers (2, 3, 4 wide; 16 m, stretched above the base)
PIER_H = 16.0
SECTIONS = [(0.5, 3.55, 0.5), (4.0, 7.0, 4.0), (7.0, 10.0, 7.0), (10.0, 13.0, 10.0), (13.0, 15.6, 13.0)]   # (y0, y1, V foot)


def hpier(pid, w):
    """Brick_CornerColumn (a plain brick column with a base and a cap) as a face pier: a chamfered brick shaft 0.4 proud, the
    plinth, a belt at the 4 m base top, a capping band; the shaft in storey sections so the brick keeps its course size."""
    def build(lod):
        p = Piece(pid, w, PIER_H, 0.5, 'pier')
        c = 0.15
        shaft = [(0, 0), (0, 0.25), (c, 0.4), (w - c, 0.4), (w, 0.25), (w, 0)]       # (x, z)
        for k, (y0, y1, vf) in enumerate(SECTIONS):
            v = ('range', vf, vf + 3.0)
            uo = 4.0 * k + 1.3                                    # each storey section reads another 4 m of brick, so worn patches do not stack
            pairs = [((0, 0.4), (w, 0.4))] if lod else list(zip(shaft[:-1], shaft[1:]))
            for a, b in pairs:
                mx, mz = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
                hint = (mx - w / 2, 0, mz + 0.05) if not lod else (0, 0, 1)
                axes = (0, 1) if abs(b[0] - a[0]) > 1e-6 else (2, 1)
                p.face([(a[0], y0, a[1]), (b[0], y0, b[1]), (b[0], y1, b[1]), (a[0], y1, a[1])], 'mass', 'mass', hint=hint, axes=axes, v=v, u=('phys', uo))
        if lod:
            for x in (0, w):                                      # the shaft's sides, one quad each (thin; V fitted)
                p.face([(x, 0.5, 0), (x, 15.6, 0), (x, 15.6, 0.4), (x, 0.5, 0.4)], 'mass', 'mass', hint=(-1 if x == 0 else 1, 0, 0), axes=(2, 1))
            p.rect(0, w, 0, 0.5, 0.5, 'trim', 'plinth'); p.rect(0, w, 3.55, 4.0, 0.5, 'trim', 'trim'); p.rect(0, w, 15.6, 16.0, 0.5, 'trim', 'trim')
            return p
        p.extrude_x([(0, 0), (0.5, 0), (0.5, 0.38), (0.4, 0.5), (0, 0.5)], 0, w, 'trim', 'plinth', skip=(0,), caps=(True, True))
        p.extrude_x([(0, 3.55), (0.5, 3.55), (0.5, 3.88), (0.4, 4.0), (0, 4.0)], 0, w, 'trim', 'trim', caps=(True, True))
        p.extrude_x([(0, 15.6), (0.5, 15.6), (0.5, 15.9), (0.4, 16.0), (0, 16.0)], 0, w, 'trim', 'trim', caps=(True, True))
        return p
    return build


for _w in (2, 3, 4):
    PIECES['corner-pier-%d' % _w] = hpier('corner-pier-%d' % _w, _w)
    SOURCES['corner-pier-%d' % _w] = ['Brick_CornerColumn_Bottom', 'Brick_CornerColumn_Center', 'Brick_CornerColumn_Top', 'WhiteBrick_Column']


# ---------------------------------------------------------------- top: parapet, cornice (4 x 1), and the parapet's roof deck
@piece('parapet', 'Cornice_WornBrick_Center', 'Cornice_Small_Metal_Center')
def parapet(lod):
    """Cornice_WornBrick's 1 m brick upstand with Cornice_Small_Metal's coping: a brick face, a course band at the roof line, a
    stepped coping, a scupper at x 3.5 (a downpipe's head). The housing cap (section 13: tenements and workshops)."""
    p = Piece('parapet', 4, 1, 0.4, 'roof')
    if lod:
        p.rect(0, 4, 0, 0.72, 0, 'mass', 'mass', v=MID_V); p.rect(0, 4, 0.72, 1.0, 0, 'trim', 'trim')
        return p
    p.rect(0, 4, 0.18, 0.72, 0, 'mass', 'mass', u=('phys', 0.0), v=MID_V)
    p.box(0, 4, 0, 0.18, 0, 0.15, 'mass', 'mass', faces='FT', v=MID_V)                                    # course band
    p.extrude_x([(0, 0.72), (0.3, 0.72), (0.3, 0.9), (0.2, 1.0), (0, 1.0)], 0, 4, 'trim', 'trim')           # coping
    p.box(3.3, 3.7, 0.25, 0.5, 0, 0.4, 'trim', 'trim', faces='FTBLR')                                     # scupper
    return p


@piece('cornice', 'Cornice_Metal_Center')
def cornice(lod):
    """Cornice_Metal's 1 m profile (base lip, frieze, overhanging cap), scaled out to 0.45 m so it draws an ink line, two
    brackets. Housing caps take the parapet (section 13); this is the H-atlas cornice for any housing face a recipe crowns."""
    p = Piece('cornice', 4, 1, 0.45, 'roof')
    if lod:
        p.rect(0, 4, 0, 0.6, 0, 'trim', 'trim'); p.rect(0, 4, 0.6, 1.0, 0, 'trim', 'trim', u=('phys', 4.0))
        return p
    prof = [(0, 0), (0.12, 0), (0.12, 0.12), (0.06, 0.16), (0.06, 0.6), (0.3, 0.62), (0.45, 0.82), (0.45, 1.0), (0, 1.0)]
    p.extrude_x(prof, 0, 4, 'trim', 'trim')
    for x in (0.9, 2.9):
        p.box(x, x + 0.2, 0.16, 0.62, 0.06, 0.3, 'trim', 'trim', faces='FBLR')
    return p


@piece('parapet-deck', 'Roof_4x4')
def parapet_deck(lod):
    """The housing roof deck (section 13: a variant of the cap id `parapet`, Rust roof texture from the H atlas): a 4 x 4 m tile,
    roof frame (+x along, +z across, +y up, on y = 0), two 4 x 2 quads so the 2 m roof strip maps 1:1. The same at both LODs."""
    p = Piece('parapet-deck', 4, 0.0, 0.0, 'roof', roof=True, depth=4.0)
    for z0, uo in ((0.0, 0.0), (2.0, 8.0)):                       # the back half reads another 4 m segment, so a tile is not two copies
        p.face([(0, 0, z0), (4, 0, z0), (4, 0, z0 + 2), (0, 0, z0 + 2)], 'mass', 'roof', hint=(0, 1, 0), axes=(0, 2), u=('phys', uo))
    return p


# ---------------------------------------------------------------- clutter (LOD0 only)
@piece('canopy', 'Prop_Awning', 'Prop_Awning_Long')
def canopy(lod):
    """Prop_Awning's pitch and valance (0.65 m drop over 1.5 m out, 0.25 m valance) on a 4 m bay: cloth in the trim role on the
    awning strip (colour it AwnTeal; AwnRed only as cloth, section 4), underside on the same strip, closed cheeks, a head bar and
    two arms. Local y 0 is the valance foot: place it with its top (y 1.0) under the base top belt (y 3.55 on a 4 m base)."""
    if lod: return None
    p = Piece('canopy', 4, 1.0, 1.5, 'clutter')
    hy, fy, vy, out = 0.95, 0.3, 0.0, 1.5
    top = [(0, hy, 0.02), (4, hy, 0.02), (4, fy, out), (0, fy, out)]
    p.face(top, 'trim', 'awning', hint=(0, 0.9, 0.4), axes=(0, 2))
    p.face([(x, y - 0.03, z) for x, y, z in top[::-1]], 'trim', 'awning', hint=(0, -0.9, -0.4), axes=(0, 2))   # underside, 3 cm under (no coincident pair)
    val = [(0, vy, out), (4, vy, out), (4, fy, out), (0, fy, out)]
    p.face(val, 'trim', 'awning', hint=(0, 0, 1)); p.face([(x, y, z - 0.03) for x, y, z in val[::-1]], 'trim', 'awning', hint=(0, 0, -1))
    for x, s in ((0, -1), (4, 1)):
        cheek = [(x, hy, 0.02), (x, fy, out), (x, vy, out), (x, hy - 0.25, 0.02)]
        p.face(cheek, 'trim', 'awning', hint=(s, 0, 0), axes=(2, 1)); p.face([(xx - 0.03 * s, y, z) for xx, y, z in cheek[::-1]], 'trim', 'awning', hint=(-s, 0, 0), axes=(2, 1))
    p.box(0, 4, 0.88, 1.0, 0, 0.12, 'trim', 'trim', faces='FTB')                                          # head bar
    for x in (0.3, 3.62):                                                                                 # arms, wall to valance
        t = 0.08
        a0, a1 = (0.0, 0.45), (out - 0.05, fy + 0.02)                                                     # (z, y)
        p.face([(x, a0[1], a0[0]), (x + t, a0[1], a0[0]), (x + t, a1[1], a1[0]), (x, a1[1], a1[0])], 'trim', 'trim', hint=(0, -0.7, 0.7))
        p.face([(x, a0[1] + t, a0[0]), (x, a1[1] + t, a1[0]), (x + t, a1[1] + t, a1[0]), (x + t, a0[1] + t, a0[0])], 'trim', 'trim', hint=(0, 0.7, -0.7))
        for xx, s in ((x, -1), (x + t, 1)):
            p.face([(xx, a0[1], a0[0]), (xx, a1[1], a1[0]), (xx, a1[1] + t, a1[0]), (xx, a0[1] + t, a0[0])], 'trim', 'trim', hint=(s, 0, 0), axes=(2, 1))
    return p


@piece('fire-escape', 'Prop_FireEscape_Bottom', 'Prop_FireEscape_Center', 'Prop_FireEscape_Top')
def fire_escape(lod):
    """Prop_FireEscape_Center (1424 tris a floor) cut to its reading parts: the grated deck at the floor line, a rail 1 m high
    (Center's 0.45 m mid rail and top rail, its 0.1 m balusters drawn by the grate strip, both faces), corner posts, one stair
    flight up to the next deck, two brackets. 1.5 m out (section 13), 4 m along, one 3 m storey: stack one a floor from floor 2;
    the top one's stair reaches the parapet."""
    if lod: return None
    p = Piece('fire-escape', 4, FLOOR, 1.5, 'clutter')
    D, T, R = 1.5, 0.1, 1.0
    p.box(0, 4, 0, T, 0, D, 'trim', 'trim', faces='FBLR')                                                # deck edge and soffit
    p.face([(0, T, 0), (4, T, 0), (4, T, D), (0, T, D)], 'trim', 'grate', hint=(0, 1, 0), axes=(0, 2))   # grating
    zr = D - 0.04
    front = [(0, T, zr), (4, T, zr), (4, R, zr), (0, R, zr)]                                              # rail panel, two faces
    p.face(front, 'trim', 'grate', hint=(0, 0, 1)); p.face([(x, y, z - 0.02) for x, y, z in front[::-1]], 'trim', 'grate', hint=(0, 0, -1))
    for x, s in ((0.02, -1), (3.98, 1)):
        side = [(x, T, 0), (x, T, zr), (x, R, zr), (x, R, 0)]
        p.face(side, 'trim', 'grate', hint=(s, 0, 0), axes=(2, 1)); p.face([(xx - 0.02 * s, y, z) for xx, y, z in side[::-1]], 'trim', 'grate', hint=(-s, 0, 0), axes=(2, 1))
    p.box(0, 4, R - 0.06, R + 0.04, D - 0.1, D, 'trim', 'trim', faces='FTBK')                           # top rail
    for x0 in (0.0, 3.92):                                                                                # corner posts
        p.box(x0, x0 + 0.08, T, R, D - 0.08, D, 'trim', 'trim', faces='FLR')
    # stair: from the deck at x 0.5 up to the next deck at x 3.6, between z 0.15 and 0.85 (inside the rail)
    za, zb, xa, xb = 0.15, 0.85, 0.5, 3.6
    lo, hi = (xa, T + 0.04), (xb, FLOOR - 0.1)
    p.face([(lo[0], lo[1], za), (hi[0], hi[1], za), (hi[0], hi[1], zb), (lo[0], lo[1], zb)], 'trim', 'grate', hint=(-0.68, 0.73, 0), axes=(0, 2))
    p.face([(lo[0], lo[1] - 0.12, zb), (hi[0], hi[1] - 0.12, zb), (hi[0], hi[1] - 0.12, za), (lo[0], lo[1] - 0.12, za)], 'trim', 'trim', hint=(0.68, -0.73, 0), axes=(0, 2))
    for z, s in ((zb, 1), (za, 1)):                                                                       # stringers, both turned to the street (the wall side is never seen)
        q = [(lo[0], lo[1] - 0.12, z), (hi[0], hi[1] - 0.12, z), (hi[0], hi[1] + 0.1, z), (lo[0], lo[1] + 0.1, z)]
        p.face(q, 'trim', 'trim', hint=(0, 0, s), axes=(0, 1))
    hr = [(lo[0], lo[1] + 0.85, zb), (hi[0] - 0.4, hi[1] - 0.1, zb), (hi[0] - 0.4, hi[1] - 0.02, zb), (lo[0], lo[1] + 0.93, zb)]   # handrail
    p.face(hr, 'trim', 'trim', hint=(0, 0, 1), axes=(0, 1)); p.face([(x, y, z - 0.03) for x, y, z in hr[::-1]], 'trim', 'trim', hint=(0, 0, -1), axes=(0, 1))
    p.box(0, 4, 0.5, 0.56, D - 0.08, D - 0.02, 'trim', 'trim', faces='FTK')                              # mid rail (Center's 0.45 m rail)
    return p


# ---------------------------------------------------------------- run
def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    only = argv[argv.index('--only') + 1] if '--only' in argv else None
    out_art = os.path.join(K.REPO, 'art', 'drafts', 'ASSET-086', 'meshes', 'h')
    out_unity = os.path.join(K.REPO, 'unity', 'Assets', 'Hardlight', 'Art', 'Meshes', 'FoundryKit', 'H')
    os.makedirs(out_unity, exist_ok=True)
    table, errors = {}, []
    K.clear_scene()
    for pid, fn in PIECES.items():
        if only and pid != only: continue
        row = None
        for lod in (0, 1):
            p = fn(lod)
            if p is None: continue
            errs = p.check()
            if errs: errors.append('%s lod%d: %s' % (pid, lod, errs))
            name = 'kit-h-%s-lod%d' % (pid, lod)
            ob = p.to_object(name)
            path = os.path.join(out_art, name + '.glb')
            K.export_glb(ob, path)
            shutil.copyfile(path, os.path.join(out_unity, name + '.glb'))
            st = K.glb_stats(path)
            for a in ('COLOR_0', 'TEXCOORD_0', 'NORMAL'):
                if a not in st['attrs']: errors.append('%s lod%d: no %s in the GLB' % (pid, lod, a))
            b0, b1 = K.BUDGET[p.kind]
            if row is None:
                row = {'set': 'h', 'id': pid, 'dir': 'FoundryKit/H', 'atlas': 'foundry-kit-h-trim', 'w': p.w, 'h': p.h, 'relief': p.relief,
                       'nominal_h': p.nominal_h, 'kind': p.kind, 'tri0': 0, 'tri1': 0, 'budget0': b0, 'budget1': b1,
                       'source': 'Quaternius Downtown City MegaKit (CC0), rebuilt from ' + ', '.join(SOURCES[pid])}
                if p.roof: row.update({'roof': True, 'depth': p.depth})
                if pid == 'parapet-deck': row.update({'variant_of': 'parapet', 'variant': 'deck'})
                if pid == 'bay-blank-base': row.update({'variant_of': 'bay-blank', 'variant': 'base'})
            row['tri%d' % lod] = st['tris']
            row['bounds%d' % lod] = [[round(c, 3) for c in st['min']], [round(c, 3) for c in st['max']]]
            if st['tris'] != p.tris(): errors.append('%s lod%d: GLB has %d tris, built %d' % (pid, lod, st['tris'], p.tris()))
            if st['tris'] > (b0 if lod == 0 else b1): errors.append('%s lod%d: %d tris over the budget %d' % (pid, lod, st['tris'], b0 if lod == 0 else b1))
        table['kit-h-' + pid] = row
        print('%-22s tri0 %4d  tri1 %3d  %s x %s  relief %s' % (pid, row['tri0'], row['tri1'], row['w'], row['h'], row['relief']))
    if not only:
        out = os.path.join(K.REPO, 'art', 'hardlight', 'kit', 'foundry', 'pieces.json')
        old = json.load(open(out)) if os.path.exists(out) else {}
        merged = {k: v for k, v in old.items() if v.get('set') != 'h'}          # set f and the landmarks stay as they are
        merged.update(table)
        json.dump(merged, open(out, 'w'), indent=1)
        print('wrote', os.path.relpath(out, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
