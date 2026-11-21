"""Build the Foundry city kit (set f) in Blender, headless.

  blender -b -P art/hardlight/kit/foundry/blender/build_kit.py -- --set f [--only bay-window] [--preview DIR]

One function per piece id (design/city-planning.md section 13; size variants add the size). Writes
  art/drafts/ASSET-081/meshes/f/kit-f-<id>-lod<n>.glb
  unity/Assets/Hardlight/Art/Meshes/FoundryKit/kit-f-<id>-lod<n>.glb (same bytes)
  art/hardlight/kit/foundry/pieces.json (measured triangles per LOD, read back from the GLBs)
Paint the atlas first: python3 art/hardlight/kit/foundry/blender/paint_atlas.py
"""
import json, os, shutil, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit_common as K
from kit_common import Piece

PIECES = {}


def piece(pid):
    def reg(fn):
        PIECES[pid] = fn
        return fn
    return reg


# ---------------------------------------------------------------- shared bay parts
# Round 2 rule (ASSET-081): trim marks structure, not storeys. The base top, the cornice, corners, window reveals and door
# jambs carry trim; a middle floor is mass only (no floor belt, no sill rail). Middle-floor mass maps to the clean 'panel'
# strip (flat value, no lines, constant in V so nothing repeats per storey); under a sill it maps to the 'streak' strip,
# whose rust streaks hang from the strip head, pinned to the sill.

def pilasters(p, w, y0, y1, depth=0.2, width=0.25):
    """Half pilasters on both bay lines: two neighbours make one 0.5 m pilaster, so every bay line reads.
    A plain step (front and inner side), mass role on the clean panel strip: one shadow line each side, no painted seams."""
    p.rect(0, width, y0, y1, depth, 'mass', 'panel')
    p.face([(width, y0, 0), (width, y1, 0), (width, y1, depth), (width, y0, depth)], 'mass', 'panel', hint=(1, 0, 0), axes=(2, 1))
    p.rect(w - width, w, y0, y1, depth, 'mass', 'panel')
    p.face([(w - width, y0, 0), (w - width, y1, 0), (w - width, y1, depth), (w - width, y0, depth)], 'mass', 'panel', hint=(-1, 0, 0), axes=(2, 1))


def streak_v(head):
    """V for a mass face under a sill: the streak strip's head (4 m of streaks) pinned at y = head."""
    return ('range', head - 4.0, head)


def mass_with_holes(p, x0, x1, y0, y1, holes, sill, uoff):
    """A middle-floor mass panel with window holes: the row under the windows takes the streak strip (pinned to the sill),
    the rest the clean panel strip."""
    lo = min(h[2] for h in holes)
    p.rect(x0, x1, y0, lo, 0, 'mass', 'streak', u=('phys', uoff), v=streak_v(sill))
    p.panel_holes(x0, x1, lo, y1, 0, holes, 'mass', 'panel', u=('phys', uoff))


# ---------------------------------------------------------------- middle bays (4 x 4): mass only
@piece('bay-blank')
def bay_blank(lod):
    """Plain mass between two half pilasters. Also the top band (the implementer may swap its V to the streak strip there,
    so streaks hang from the cornice; README)."""
    p = Piece('bay-blank', 4, 4, 0.3, 'bay')
    if lod:
        p.rect(0, 4, 0, 4, 0, 'mass', 'panel', u=('phys', 0.0)); return p
    pilasters(p, 4, 0, 4)
    p.rect(0.25, 3.75, 0, 4, 0, 'mass', 'panel', u=('phys', 0.0))
    return p


def window(p, x0, x1, y0, y1, seg_u, frame_w=0.18, zf=0.15, outer='LRT'):
    X0, X1, Y0, Y1 = p.frame(x0, x1, y0, y1, frame_w, zf, 'trim', 'trim', outer=outer)
    p.rect(X0, X1, Y0, Y1, 0, 'glass', 'glazing', u=('fit', seg_u[0], seg_u[1]))


@piece('bay-window')
def bay_window(lod):
    """One framed window: trim on the frame, its reveals and the sill only; the lintel is gone (the frame head marks it)."""
    p = Piece('bay-window', 4, 4, 0.3, 'bay')
    wx0, wx1, wy0, wy1 = 0.75, 3.25, 1.05, 3.4
    if lod:
        mass_with_holes(p, 0, 4, 0, 4, [(wx0, wx1, wy0, wy1)], wy0, 4.0)
        p.rect(wx0, wx1, wy0, wy1, 0, 'glass', 'glazing', u=('fit', 0.0, 4.0))
        return p
    pilasters(p, 4, 0, 4)
    mass_with_holes(p, 0.25, 3.75, 0, 4, [(wx0, wx1, wy0, wy1)], wy0, 4.0)
    window(p, wx0, wx1, wy0, wy1, (0.0, 4.0))
    p.extrude_x([(0, 0.85), (0.3, 0.85), (0.3, 1.05), (0, 1.05)], 0.55, 3.45, 'trim', 'trim', caps=(True, True))   # chunky sill
    return p


@piece('bay-window-pair')
def bay_window_pair(lod):
    p = Piece('bay-window-pair', 4, 4, 0.3, 'bay')
    wins = [(0.55, 1.85, 1.05, 3.45), (2.15, 3.45, 1.05, 3.45)]
    if lod:
        mass_with_holes(p, 0, 4, 0, 4, wins, 1.05, 8.0)
        for i, (a, b, c, d) in enumerate(wins): p.rect(a, b, c, d, 0, 'glass', 'glazing', u=('fit', 4.0 + 2 * i, 6.0 + 2 * i))
        return p
    pilasters(p, 4, 0, 4)
    mass_with_holes(p, 0.25, 3.75, 0, 4, wins, 1.05, 8.0)
    for i, (a, b, c, d) in enumerate(wins):
        X0, X1, Y0, Y1 = p.frame(a, b, c, d, 0.16, 0.14, 'trim', 'trim', outer='')
        p.rect(X0, X1, Y0, Y1, 0, 'glass', 'glazing', u=('fit', 4.0 + 2 * i, 6.0 + 2 * i))
    p.extrude_x([(0, 0.85), (0.3, 0.85), (0.3, 1.05), (0, 1.05)], 0.4, 3.6, 'trim', 'trim', caps=(True, True))     # one shared sill
    return p


@piece('bay-window-deep')
def bay_window_deep(lod):
    """Round 3: bay-window with a deep reveal for the night street. The frame stands 0.4 m proud (bay-window: 0.15) with 0.24 m
    reveals and a deep sill, so a lit instance (glass role, the implementer's per-instance Lit swap) reads as a thick warm box at
    mech height. Glazing segment 2 (2 x 2 grid), so it never shows bay-window's pattern on a neighbour. Pending id."""
    p = Piece('bay-window-deep', 4, 4, 0.45, 'bay')
    wx0, wx1, wy0, wy1 = 0.8, 3.2, 1.05, 3.4
    if lod:
        mass_with_holes(p, 0, 4, 0, 4, [(wx0, wx1, wy0, wy1)], wy0, 8.0)
        p.rect(wx0, wx1, wy0, wy1, 0, 'glass', 'glazing', u=('fit', 8.0, 12.0))
        return p
    pilasters(p, 4, 0, 4)
    mass_with_holes(p, 0.25, 3.75, 0, 4, [(wx0, wx1, wy0, wy1)], wy0, 8.0)
    X0, X1, Y0, Y1 = p.frame(wx0, wx1, wy0, wy1, 0.24, 0.4, 'trim', 'trim', outer='LRT')
    p.rect(X0, X1, Y0, Y1, 0, 'glass', 'glazing', u=('fit', 8.0, 12.0))
    p.extrude_x([(0, 0.8), (0.45, 0.8), (0.45, 0.95), (0.35, 1.05), (0, 1.05)], 0.6, 3.4, 'trim', 'trim', caps=(True, True))   # deep sill
    return p


@piece('bay-plated')
def bay_plated(lod):
    """Round 4 (tech-artist change 6): plating as courses, not stickers. Two whole-bay sheets in the MASS role (the wall colour; the
    plated strip sits a touch under the panel value, so they read one tone darker), the upper one lapped over the lower at
    y 1.9 to 2.0 (the lap's bottom edge is a normal break, so the ink pass draws the seam), and one trim batten on the lap seam,
    the bay's only trim. Sheet edges stop on the pilasters, so a run of plated neighbours reads as one course."""
    p = Piece('bay-plated', 4, 4, 0.3, 'bay')
    lap0, lap1 = 1.9, 2.0                              # the upper sheet's foot and the lower sheet's head
    if lod:
        p.rect(0, 4, 0, lap0, 0, 'mass', 'plated', u=('fit', 0.0, 4.0))
        p.rect(0, 4, lap0, 4, 0, 'mass', 'plated', u=('fit', 4.0, 8.0))
        p.rect(0, 4, lap0 - 0.04, lap1 + 0.06, 0.005, 'trim', 'trim', u=('phys', 0.0))
        return p
    pilasters(p, 4, 0, 4)
    p.rect(0.25, 3.75, 0, lap1, 0, 'mass', 'plated', u=('fit', 0.0, 4.0))                                   # lower sheet
    p.box(0.25, 3.75, lap0, 4, 0, 0.06, 'mass', 'plated', faces='FB', u=('fit', 4.0, 8.0))                  # upper sheet, lapped over
    p.box(0.25, 3.75, lap0 - 0.04, lap1 + 0.06, 0, 0.14, 'trim', 'trim', faces='FTB', u=('phys', 0.0))      # lap batten (rivet row)
    return p


@piece('bay-furnace-band')
def bay_furnace_band(lod):
    """The continuous glowing clerestory: sill and head run edge to edge, so a row of these is one unbroken strip.
    The sill and head are the band's frame (trim); the mass under it carries rust streaks from the sill."""
    p = Piece('bay-furnace-band', 4, 4, 0.4, 'bay')
    gy0, gy1 = 1.25, 3.15
    if lod:
        p.rect(0, 4, 0, gy0, 0, 'mass', 'streak', v=streak_v(gy0))
        p.rect(0, 4, gy0, gy1, 0, 'glow', 'glow')
        p.rect(0, 4, gy1, 3.7, 0, 'trim', 'trim')
        p.rect(0, 4, 3.7, 4, 0, 'mass', 'panel')
        return p
    p.rect(0, 4, 0, 0.9, 0, 'mass', 'streak', v=streak_v(0.9))
    p.extrude_x([(0, 0.9), (0.4, 0.9), (0.4, 1.15), (0.3, 1.25), (0, 1.25)], 0, 4, 'trim', 'trim')            # sill
    p.rect(0, 4, gy0, gy1, 0, 'glow', 'glow')
    p.extrude_x([(0, 3.15), (0.4, 3.15), (0.4, 3.55), (0.25, 3.7), (0, 3.7)], 0, 4, 'trim', 'trim')            # head beam
    p.rect(0, 4, 3.7, 4, 0, 'mass', 'panel')
    p.box(0, 0.05, gy0, gy1, 0, 0.12, 'trim', 'trim', faces='FR')                                              # thin half posts on the bay lines:
    p.box(3.95, 4, gy0, gy1, 0, 0.12, 'trim', 'trim', faces='FL')                                               # the band stays one strip
    return p


# ---------------------------------------------------------------- base bays (8 m tall: the hall base, two floors)
PLINTH = [(0, 0), (0.45, 0), (0.45, 0.9), (0.25, 1.1), (0, 1.1)]       # (z, y); bottom skipped (on the ground)
BASE_V = ('range', 1.1, 7.4)                                            # base mass: the mass strip from the plinth top to the base top
TOPBELT = [(0, 7.4), (0.4, 7.4), (0.4, 7.85), (0.3, 8.0), (0, 8.0)]


def plinth(p, x0, x1, caps=(False, False)):
    p.extrude_x(PLINTH, x0, x1, 'trim', 'plinth', skip=(0,), caps=caps, cap_strip='plinth')


@piece('bay-blank-base')
def bay_blank_base(lod):
    p = Piece('bay-blank-base', 4, 8, 0.45, 'bay')
    if lod:
        p.rect(0, 4, 0, 1.1, 0, 'trim', 'plinth')
        p.rect(0, 4, 1.1, 7.4, 0, 'mass', 'mass', v=BASE_V)
        p.rect(0, 4, 7.4, 8, 0, 'trim', 'trim')
        return p
    plinth(p, 0, 4)
    pilasters(p, 4, 1.1, 7.4, depth=0.3, width=0.3)
    p.rect(0.3, 3.7, 1.1, 7.4, 0, 'mass', 'mass', u=('phys', 0.0), v=BASE_V)   # round 2: no service rail (trim is the plinth and the base top)
    p.extrude_x(TOPBELT, 0, 4, 'trim', 'trim')
    return p


@piece('bay-loading-door')
def bay_loading_door(lod):
    """8 x 8: plinth both sides, chunky jambs, a roller box header, the curtain, the base top belt."""
    p = Piece('bay-loading-door', 8, 8, 0.45, 'bay')
    if lod:
        for x0, x1 in ((0, 1.4), (6.6, 8)):
            p.rect(x0, x1, 0, 1.1, 0, 'trim', 'plinth'); p.rect(x0, x1, 1.1, 7.4, 0, 'mass', 'mass', v=BASE_V)
        p.rect(1.4, 6.6, 0, 6.2, 0, 'mass', 'roller', u=('fit', 0.0, 5.2))
        p.rect(1.4, 6.6, 6.2, 7.4, 0, 'trim', 'trim')
        p.rect(0, 8, 7.4, 8, 0, 'trim', 'trim')
        return p
    plinth(p, 0, 1.0, caps=(False, True)); plinth(p, 7.0, 8, caps=(True, False))
    p.extrude_y([(1.0, 0), (1.0, 0.45), (1.3, 0.45), (1.4, 0.35), (1.4, 0)], 0, 6.2, 'trim', 'trim')           # jambs
    p.extrude_y([(6.6, 0), (6.6, 0.35), (6.7, 0.45), (7.0, 0.45), (7.0, 0)], 0, 6.2, 'trim', 'trim')
    p.extrude_x([(0, 6.2), (0.45, 6.2), (0.45, 6.95), (0.3, 7.1), (0, 7.1)], 0.8, 7.2, 'trim', 'trim', caps=(True, True))  # roller box
    p.rect(1.4, 6.6, 0, 6.2, 0.05, 'mass', 'roller', u=('fit', 0.0, 5.2))
    p.panel_holes(0.25, 7.75, 1.1, 7.4, 0, [(1.0, 7.0, 1.1, 7.1)], 'mass', 'mass', u=('phys', 4.0), v=BASE_V)
    pilasters(p, 8, 1.1, 7.4, depth=0.3, width=0.25)
    p.extrude_x(TOPBELT, 0, 8, 'trim', 'trim')
    return p


@piece('bay-loading-door-4')
def bay_loading_door_4(lod):
    """4 x 8 personnel door bay: a 2.3 m door (the bible's 2 m scale cue) under a hood, plinth either side."""
    p = Piece('bay-loading-door-4', 4, 8, 0.5, 'bay')
    dx0, dx1, dy1 = 1.4, 2.6, 2.3
    if lod:
        for x0, x1 in ((0, dx0), (dx1, 4)):
            p.rect(x0, x1, 0, 1.1, 0, 'trim', 'plinth'); p.rect(x0, x1, 1.1, 7.4, 0, 'mass', 'mass', v=BASE_V)
        p.rect(dx0, dx1, 0, dy1, 0, 'trim', 'door', u=('fit', 0.0, 2.0))
        p.rect(dx0, dx1, dy1, 7.4, 0, 'mass', 'mass', v=BASE_V)
        p.rect(0, 4, 7.4, 8, 0, 'trim', 'trim')
        return p
    plinth(p, 0, 1.2, caps=(False, True)); plinth(p, 2.8, 4, caps=(True, False))
    X0, X1, Y0, Y1 = p.frame(1.2, 2.8, 0, 2.5, 0.2, 0.2, 'trim', 'trim', outer='LR', reveals='LRT')
    p.rect(X0, X1, 0, Y1, 0, 'trim', 'door', u=('fit', 0.0, 2.0))
    p.extrude_x([(0, 2.6), (0.5, 2.6), (0.5, 2.72), (0, 2.98)], 0.9, 3.1, 'trim', 'trim', caps=(True, True))     # hood
    p.panel_holes(0.25, 3.75, 1.1, 7.4, 0, [(1.2, 2.8, 0, 2.5)], 'mass', 'mass', u=('phys', 8.0), v=BASE_V)
    pilasters(p, 4, 1.1, 7.4, depth=0.3, width=0.25)
    p.extrude_x(TOPBELT, 0, 4, 'trim', 'trim')
    return p


# ---------------------------------------------------------------- piers (full height, authored at 16 m: base 8 + two floors)
PIER_H = 16.0


def pier(pid, w):
    def build(lod):
        p = Piece(pid, w, PIER_H, 0.5, 'pier')
        if lod:
            p.box(0, w, 0, 1.2, 0, 0.5, 'trim', 'plinth', faces='FLR')
            p.box(0, w, 1.2, 7.6, 0, 0.45, 'mass', 'panel', faces='FLR')
            p.box(0, w, 7.6, 8.2, 0, 0.5, 'trim', 'trim', faces='F')
            p.box(0, w, 8.2, 15.2, 0, 0.45, 'mass', 'panel', faces='FLR')
            p.box(0, w, 15.2, 16, 0, 0.5, 'trim', 'trim', faces='FT')
            return p
        c, g = 0.15, 0.15  # front chamfer, half the centre groove
        shaft = [(0, 0), (0, 0.3), (c, 0.45), (w / 2 - g, 0.45), (w / 2 - g, 0.33), (w / 2 + g, 0.33), (w / 2 + g, 0.45), (w - c, 0.45), (w, 0.3), (w, 0)]
        # the shaft is mass on the clean panel strip: trim only at the foot, the base top (8 m) and the cap, never per storey
        p.extrude_y(shaft, 1.2, 7.6, 'mass', 'panel')
        p.extrude_y(shaft, 8.2, 15.2, 'mass', 'panel')
        p.extrude_x([(0, 0), (0.5, 0), (0.5, 1.0), (0.3, 1.2), (0, 1.2)], 0, w, 'trim', 'plinth', skip=(0,), caps=(True, True))
        p.extrude_x([(0, 7.6), (0.5, 7.6), (0.5, 8.2), (0, 8.2)], 0, w, 'trim', 'trim', caps=(True, True))          # belt at the base top
        p.extrude_x([(0, 15.2), (0.5, 15.2), (0.5, 15.8), (0.3, 16.0), (0, 16.0)], 0, w, 'trim', 'trim', caps=(True, True))  # cap
        return p
    return build


for _w in (2, 3, 4):
    PIECES['corner-pier-%d' % _w] = pier('corner-pier-%d' % _w, _w)


@piece('pier-buttress')
def pier_buttress(lod):
    """1 m buttress on a bay line every 2 bays: deep at the foot, a weathered set-off at the base top, shallower above."""
    p = Piece('pier-buttress', 1, PIER_H, 0.5, 'bay')
    if lod:
        p.box(0, 1, 0, 8, 0, 0.5, 'mass', 'panel', faces='FLR')
        p.box(0, 1, 8, 16, 0, 0.3, 'mass', 'panel', faces='FLR')
        p.box(0, 1, 8, 16, 0, 0.3, 'trim', 'trim', faces='T')
        return p
    # round 2: a mass buttress; trim only on the set-off at the base top and on the cap
    prof = [(0, 0), (0.5, 0), (0.5, 7.4), (0.3, 8.2), (0.3, 15.6), (0.2, 16.0), (0, 16.0)]
    p.extrude_x(prof, 0, 1, 'mass', 'panel', skip=(0,), caps=(True, True), edge_roles={2: ('trim', 'trim'), 4: ('trim', 'trim'), 5: ('trim', 'trim')})
    return p


# ---------------------------------------------------------------- top: parapet and cornice (4 x 1)
@piece('parapet')
def parapet(lod):
    p = Piece('parapet', 4, 1, 0.45, 'roof')
    if lod:
        p.rect(0, 4, 0, 0.7, 0, 'mass', 'panel'); p.rect(0, 4, 0.7, 1.0, 0, 'trim', 'trim')
        return p
    p.rect(0, 4, 0, 0.7, 0, 'mass', 'panel')
    p.extrude_x([(0, 0.7), (0.35, 0.7), (0.35, 0.9), (0.2, 1.0), (0, 1.0)], 0, 4, 'trim', 'trim')
    p.box(3.3, 3.7, 0.15, 0.4, 0, 0.45, 'trim', 'trim', faces='FTBLR')   # scupper: the downpipe's head
    return p


@piece('cornice')
def cornice(lod):
    """Oversized stepped cornice with two chunky brackets: the Overwatch trim the street reads first."""
    p = Piece('cornice', 4, 1, 0.5, 'roof')
    if lod:
        p.rect(0, 4, 0, 0.6, 0, 'trim', 'trim'); p.rect(0, 4, 0.6, 1.0, 0, 'trim', 'trim', u=('phys', 4.0))
        return p
    prof = [(0, 0), (0.15, 0), (0.15, 0.3), (0.3, 0.3), (0.3, 0.6), (0.5, 0.6), (0.5, 0.85), (0.35, 1.0), (0, 1.0)]
    p.extrude_x(prof, 0, 4, 'trim', 'trim')
    for x in (0.9, 2.9):
        p.box(x, x + 0.22, 0.0, 0.6, 0.15, 0.48, 'trim', 'trim', faces='FBLR')
    return p


# ---------------------------------------------------------------- roof: sawtooth tooth (4 along the ridge x 8 across, rise 3)
@piece('sawtooth-roof-segment')
def sawtooth(lod):
    """Slope rises from z 0 to the ridge at z 7.5 (y 3); the steep glazed face drops back to z 8. The glazing is glow,
    so a row of teeth is a row of lit north lights, the concept's sawtooth silhouette. Round 3: the slope is the trim role
    (Rust on a hall) on the rust roof strip, so the roof reads as weathered sheet, not a flat fill."""
    p = Piece('sawtooth-roof-segment', 4, 3.2, 0.0, 'roof', roof=True, depth=8.0)
    W = 4.0
    top, bot = (7.5, 3.0), (8.0, 0.0)            # (z, y) of the glazed face

    def g(t, recess=0.0):                        # a point on the glazed face at height t, pushed back by recess
        z = bot[0] + (top[0] - bot[0]) * t / 3.0; y = t
        nz, ny = 3.0 / 3.0414, 0.5 / 3.0414      # outward normal of the glazed face in (z, y)
        return (z - nz * recess, y - ny * recess)
    # slope: round 3, the trim role (a hall's Rust; section 13: "Slate mass, Rust trim, Rust roof texture") on the rust roof strip
    p.face([(0, 0, 0), (W, 0, 0), (W, 3.0, 7.5), (0, 3.0, 7.5)], 'trim', 'roof', hint=(0, 1, -0.4), axes=(0, 2))
    if lod:
        for t0, t1, role, strip in ((0, 0.5, 'trim', 'trim'), (0.5, 2.6, 'glow', 'glow'), (2.6, 3.0, 'trim', 'trim')):
            a, b = g(t0), g(t1)
            p.face([(0, a[1], a[0]), (W, a[1], a[0]), (W, b[1], b[0]), (0, b[1], b[0])], role, strip, hint=(0, 0.16, 1), axes=(0, 1))
        for x, s in ((0, -1), (W, 1)):
            p.face([(x, 0, 0), (x, 3.0, 7.5), (x, 0, 8.0)], 'mass', 'panel', hint=(s, 0, 0), axes=(2, 1))
        return p
    r = 0.14
    bands = [((0, 0), (0.5, 0), 'trim', 'trim'), ((0.5, r), (0.5, 0), 'trim', 'trim'), ((0.5, r), (2.6, r), 'glow', 'glow'),
             ((2.6, 0), (2.6, r), 'trim', 'trim'), ((2.6, 0), (3.0, 0), 'trim', 'trim')]
    for (t0, r0), (t1, r1), role, strip in bands:
        a, b = g(t0, r0), g(t1, r1)
        hint = (0, 0.16, 1) if r0 == r1 else ((0, 1, -0.16) if t0 == 0.5 else (0, -1, 0.16))
        p.face([(0, a[1], a[0]), (W, a[1], a[0]), (W, b[1], b[0]), (0, b[1], b[0])], role, strip, hint=hint, axes=(0, 1))
    # ridge cap over the top of the glazing, and a gutter at the valley (z 0, where the previous tooth's glazing stands)
    p.box(0, W, 2.85, 3.2, 7.2, 7.62, 'trim', 'trim', faces='TLR')
    p.face([(0, 2.85, 7.2), (W, 2.85, 7.2), (W, 3.2, 7.2), (0, 3.2, 7.2)], 'trim', 'trim', hint=(0, 0, -1))
    p.face([(0, 2.85, 7.62), (W, 2.85, 7.62), (W, 3.2, 7.62), (0, 3.2, 7.62)], 'trim', 'trim', hint=(0, 0, 1))
    p.box(0, W, 0, 0.32, 0, 0.3, 'trim', 'trim', faces='TK')
    p.face([(0, 0.12, 0.3), (W, 0.12, 0.3), (W, 0.32, 0.3), (0, 0.32, 0.3)], 'trim', 'trim', hint=(0, 0, 1))
    for x, s in ((0, -1), (W, 1)):   # gable triangles: a run's ends are closed; inside a run they meet back to back
        p.face([(x, 0, 0), (x, 3.0, 7.5), (x, 0, 8.0)], 'mass', 'panel', hint=(s, 0, 0), axes=(2, 1))
    return p


# ---------------------------------------------------------------- clutter (LOD0 only)
@piece('pipe-run')
def pipe_run(lod):
    """Downpipe, one floor (4 m): pipe centre 0.5 m from the pivot, so put the pivot 0.5 m left of the bay line."""
    if lod: return None
    p = Piece('pipe-run', 1, 4, 0.5, 'clutter')
    p.pipe('y', 0.5, 0.3, 0, 4, 0.15)
    p.ring('y', 0.5, 0.3, 3.0, 3.14, 0.15, 0.04)                                  # strap
    p.ring('y', 0.5, 0.3, 0.0, 0.18, 0.15, 0.035)                                 # joint collar
    p.box(0.36, 0.64, 2.92, 3.22, 0, 0.12, 'trim', 'trim', faces='FTBLR')        # wall plate
    return p


@piece('pipe-run-h')
def pipe_run_h(lod):
    """Horizontal run, one bay (4 m), pipe centre 0.5 m up from the pivot."""
    if lod: return None
    p = Piece('pipe-run-h', 4, 1, 0.5, 'clutter')
    p.pipe('x', 0.5, 0.3, 0, 4, 0.15)
    for x in (1.0, 3.0):
        p.ring('x', 0.5, 0.3, x - 0.07, x + 0.07, 0.15, 0.04)
        p.box(x - 0.14, x + 0.14, 0.0, 0.34, 0, 0.12, 'trim', 'trim', faces='FBLR')  # bracket down to the wall
    return p


@piece('canopy')
def canopy(lod):
    """Steel canopy over a door: 4 wide, 2 out (section 13: D, 2 m out), two struts back to the wall."""
    if lod: return None
    p = Piece('canopy', 4, 1.1, 2.0, 'clutter')
    p.extrude_x([(0, 0.85), (1.85, 0.62), (1.85, 0.82), (0, 1.08)], 0, 4, 'trim', 'plated', caps=(True, True),
                cap_strip='trim', u=('phys', 4.0))
    p.box(0, 4, 0.42, 0.9, 1.85, 2.0, 'trim', 'trim', faces='FBTLR')               # fascia lip
    for x in (0.35, 3.55):                                                        # struts, a square bar on the diagonal
        t = 0.1
        P = lambda z, y, dx: (x + dx, y, z)
        p.face([P(0, 0, 0), P(1.55, 0.66, 0), P(1.55, 0.66, t), P(0, 0, t)], 'trim', 'trim', hint=(0, -0.4, 0.9))
        p.face([P(0, 0.14, 0), P(1.4, 0.73, 0), P(1.4, 0.73, t), P(0, 0.14, t)], 'trim', 'trim', hint=(0, 0.9, -0.4))
        p.face([P(0, 0, 0), P(1.55, 0.66, 0), P(1.4, 0.73, 0), P(0, 0.14, 0)], 'trim', 'trim', hint=(-1, 0, 0))
        p.face([P(0, 0, t), P(1.55, 0.66, t), P(1.4, 0.73, t), P(0, 0.14, t)], 'trim', 'trim', hint=(1, 0, 0))
    return p


@piece('roof-ac-cluster')
def roof_ac(lod):
    """Two AC units and a duct on a skid, roof pivot (x 4 along, z 2 across, 1.5 tall)."""
    if lod: return None
    p = Piece('roof-ac-cluster', 4, 1.5, 0.0, 'clutter', roof=True, depth=2.0)
    p.box(0.1, 3.9, 0, 0.2, 0.1, 1.9, 'trim', 'plinth', faces='FTLRK')
    for x0 in (0.3, 2.1):
        p.box(x0, x0 + 1.6, 0.2, 1.3, 0.3, 1.7, 'trim', 'trim', faces='FTLRK', front_strip='plated', u=('fit', 8.0, 12.0))
        p.face([(x0 + 0.3, 1.31, 0.55), (x0 + 1.3, 1.31, 0.55), (x0 + 1.3, 1.31, 1.45), (x0 + 0.3, 1.31, 1.45)], 'glass', 'glazing',
               hint=(0, 1, 0), u=('fit', 8.0, 12.0))                                                   # fan grille, dark
    p.box(1.9, 2.1, 0.5, 1.5, 0.8, 1.2, 'trim', 'pipe', faces='FTLRK')            # duct between them
    return p


# ---------------------------------------------------------------- round 3: clutter from the Quaternius Downtown City MegaKit (CC0)
import pack_pieces
pack_pieces.register(PIECES)


# ---------------------------------------------------------------- run
def main():
    import bpy
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    kset = argv[argv.index('--set') + 1].lower() if '--set' in argv else 'f'
    only = argv[argv.index('--only') + 1] if '--only' in argv else None
    assert kset == 'f', 'only set f is authored so far'
    out_art = os.path.join(K.REPO, 'art', 'drafts', 'ASSET-081', 'meshes', kset)
    out_unity = os.path.join(K.REPO, 'unity', 'Assets', 'Hardlight', 'Art', 'Meshes', 'FoundryKit')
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
            name = 'kit-%s-%s-lod%d' % (kset, pid, lod)
            ob = p.to_object(name)
            sub = getattr(p, 'subdir', '')                     # 'pack': the imported clutter, in a Pack/ folder beside the set
            path = os.path.join(out_art, sub, name + '.glb')
            K.export_glb(ob, path)
            os.makedirs(os.path.join(out_unity, 'Pack' if sub else ''), exist_ok=True)
            shutil.copyfile(path, os.path.join(out_unity, 'Pack' if sub else '', name + '.glb'))
            st = K.glb_stats(path)
            for a in ('COLOR_0', 'TEXCOORD_0', 'NORMAL'):
                if a not in st['attrs']: errors.append('%s lod%d: no %s in the GLB' % (pid, lod, a))
            b0, b1 = K.BUDGET[p.kind]
            if row is None:
                row = {'w': p.w, 'h': p.h, 'relief': p.relief, 'nominal_h': p.nominal_h, 'kind': p.kind, 'tri0': 0, 'tri1': 0,
                       'budget0': b0, 'budget1': b1}
                if p.roof: row.update({'roof': True, 'depth': p.depth})
                if pid == 'bay-window-deep': row['pending_id'] = True
                if getattr(p, 'subdir', ''): row.update({'dir': 'FoundryKit/Pack', 'source': 'Quaternius Downtown City MegaKit (CC0)', 'pending_id': True})
            row['tri%d' % lod] = st['tris']
            row['bounds%d' % lod] = [[round(c, 3) for c in st['min']], [round(c, 3) for c in st['max']]]
            if st['tris'] != p.tris(): errors.append('%s lod%d: GLB has %d tris, built %d' % (pid, lod, st['tris'], p.tris()))
            if st['tris'] > (b0 if lod == 0 else b1): errors.append('%s lod%d: %d tris over the budget %d' % (pid, lod, st['tris'], b0 if lod == 0 else b1))
        table[pid] = row
        print('%-24s tri0 %4d  tri1 %3d  %s x %s  relief %s' % (pid, row['tri0'], row['tri1'], row['w'], row['h'], row['relief']))
    if not only:
        out = os.path.join(K.REPO, 'art', 'hardlight', 'kit', 'foundry', 'pieces.json')
        if os.path.exists(out):                                # keep the landmark rows (build_landmarks.py, ASSET-085) and set h
            for k, v in json.load(open(out)).items():
                if v.get('kind') == 'landmark' or v.get('set') == 'h': table[k] = v   # and the housing rows (build_housing.py, ASSET-086)
        json.dump(table, open(out, 'w'), indent=1)
        print('wrote', os.path.relpath(out, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
