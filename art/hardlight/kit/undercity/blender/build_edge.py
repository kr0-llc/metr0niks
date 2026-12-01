"""Build the Undercity edge kit (ASSET-114, task M2 of design/plans/2026-12-01-undercity-visual-plan.md) in Blender, headless.

  blender -b -P art/hardlight/kit/undercity/blender/build_edge.py [-- --only uc_edge_gantry_24]

Pieces (free-standing frame, as the cranes: metres, +X across the opening or along the piece, +Y up, +Z out toward the
street / the drop (the face a player sees), origin at the footprint's centre on y = 0). No new atlas strip: every face
maps onto an existing strip of the F atlas (foundry-kit-f-trim.jpg; panel, plated, plinth, roller, glazing, glow, trim).

Roles (COLOR_0, never baked colour): the game colours them per piece with the State recipe:
  mass  = State grey and off-white concrete and steel   trim = State red, ONLY on State marks (bands, boom stripes, hazard, plates)
  glass = gunmetal (steel frames, rails, dark recesses)  glow = sodium (lamp heads, signal strips)

Writes art/drafts/ASSET-114/meshes/edge/<id>-lod<n>.glb and art/hardlight/kit/undercity/blender/edge-pieces.json.
Exits 1 on a vertex outside the piece's box, a GLB without COLOR_0, TEXCOORD_0 or NORMAL, a GLB triangle count that
differs from the built one, or a count over budget. Deterministic: no random anywhere.
"""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
FOUNDRY = os.path.abspath(os.path.join(HERE, '..', '..', 'foundry', 'blender'))
sys.path.insert(0, os.path.join(FOUNDRY, 'cranes')); sys.path.insert(0, FOUNDRY)
from cranes_common import (K, Piece, bx, cprism, hazard, beam, check_box, cbox)          # noqa: E402

ASSET = 'ASSET-114'
PIECES = {}


def piece(pid, **meta):
    def reg(fn):
        PIECES[pid] = (fn, meta)
        return fn
    return reg


def P(pid, box):
    (x0, y0, z0), (x1, y1, z1) = box
    p = Piece(pid, x1 - x0, y1 - y0, 0.0, 'edge', roof=True, depth=z1 - z0)
    return p


def quad(p, pts, role, strip, hint, **kw):
    p.face(pts, role, strip, hint=hint, **kw)


def hazard_front(p, x0, x1, y0, y1, z, w=0.9, sign=1):
    """State red and gunmetal hazard stripes on a front (+z, sign 1) or back (-z) face."""
    if sign > 0: hazard(p, (x0, y0, z), (x1 - x0, 0, 0), (0, y1 - y0, 0), (0, 0, 1), w=w)
    else: hazard(p, (x1, y0, z), (x0 - x1, 0, 0), (0, y1 - y0, 0), (0, 0, -1), w=w)


def lamp_head(p, x, y, z, s=1.2, down=True):
    """A sodium lamp head hung at (x, y = its top, z): gunmetal housing, lit face down (glow role)."""
    h = 0.8
    bx(p, x - s / 2, x + s / 2, y - h, y, z - s / 2, z + s / 2, 'glass', 'panel', faces='FKLRT')
    quad(p, [(x - s / 2, y - h, z - s / 2), (x + s / 2, y - h, z - s / 2), (x + s / 2, y - h, z + s / 2), (x - s / 2, y - h, z + s / 2)],
         'glow', 'glow', (0, -1, 0))


def obox(p, c, ax, ay, az, role, strip, faces='FKTBLR'):
    """A box of any orientation: centre c, half-extent vectors ax, ay, az (the six faces; hints point away from c)."""
    def pt(i, j, k): return tuple(c[m] + i * ax[m] + j * ay[m] + k * az[m] for m in range(3))
    sides = {'R': ((1, -1, -1), (1, 1, -1), (1, 1, 1), (1, -1, 1), ax, 1), 'L': ((-1, -1, -1), (-1, 1, -1), (-1, 1, 1), (-1, -1, 1), ax, -1),
             'T': ((-1, 1, -1), (1, 1, -1), (1, 1, 1), (-1, 1, 1), ay, 1), 'B': ((-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1), ay, -1),
             'F': ((-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1), az, 1), 'K': ((-1, -1, -1), (1, -1, -1), (1, 1, -1), (-1, 1, -1), az, -1)}
    for k in faces:
        a, b, c2, d, v, s = sides[k]
        p.face([pt(*q) for q in (a, b, c2, d)], role, strip, hint=tuple(s * t for t in v))


def rot(yaw, pitch, roll):
    """Unit axes of a box turned by yaw (about y), pitch (about x) and roll (about z), degrees; returns (ex, ey, ez)."""
    cy, sy, cp, sp, cr, sr = (math.cos(math.radians(yaw)), math.sin(math.radians(yaw)), math.cos(math.radians(pitch)),
                              math.sin(math.radians(pitch)), math.cos(math.radians(roll)), math.sin(math.radians(roll)))
    def f(v):
        x, y, z = v
        x, y = x * cr - y * sr, x * sr + y * cr                # roll about z
        y, z = y * cp - z * sp, y * sp + z * cp                # pitch about x
        x, z = x * cy + z * sy, -x * sy + z * cy               # yaw about y
        return (x, y, z)
    return f((1, 0, 0)), f((0, 1, 0)), f((0, 0, 1))


# ================================================================ 1. shutter gate (modular, 4 m bay + 2 m jamb)
@piece('uc_edge_shutter_bay', budget=(80, 16), box=((-2, 0, -0.8), (2, 14, 0.8)),
       recipe='State: mass grey (curtain slats, lintel box), gunmetal (guides, foot rail, coping), State red band',
       use='West edge: 4 to 7 bays side by side plus a jamb at each end close a 20 to 30 m street mouth (4 bays + 2 jambs = 20 m, 7 + 2 = 32 m)',
       notes='4 x 14 x 1.2 m. Curtain y 0.6..12 on the roller strip (V stretched: three fat slats), 1 m guide column per seam, roller box 12..13.6 and coping to 14. Place with +Z toward the street.')
def shutter_bay(lod):
    p = P('uc_edge_shutter_bay', ((-2, 0, -0.8), (2, 14, 0.8)))
    if lod == 1:
        bx(p, -2, 2, 0, 14, -0.6, 0.6, 'mass', 'plated', faces='FTLR')
        bx(p, -1.5, 1.5, 6.0, 7.4, 0.6, 0.7, 'trim', 'trim', faces='F')
        return p
    for s in (-1, 1):                                                           # guide columns (half of the 1 m seam column)
        x0, x1 = (-2, -1.5) if s < 0 else (1.5, 2)
        bx(p, x0, x1, 0, 12, -0.6, 0.6, 'glass', 'panel', faces='FKLR')
    p.rect(-1.5, 1.5, 0.8, 12, 0.2, 'mass', 'roller', u=('fit', 0.0, 2.0))     # the curtain, both faces
    p.face([(-1.5, 0.8, -0.2), (-1.5, 12, -0.2), (1.5, 12, -0.2), (1.5, 0.8, -0.2)], 'mass', 'panel', hint=(0, 0, -1))
    bx(p, -1.5, 1.5, 0, 0.8, -0.4, 0.5, 'glass', 'panel', faces='FKT')       # the heavy foot rail
    bx(p, -1.5, 1.5, 6.0, 7.4, 0.2, 0.32, 'trim', 'trim', faces='FTB')                 # the State red band, proud of the curtain
    bx(p, -1.5, 1.5, 6.0, 7.4, -0.32, -0.2, 'trim', 'trim', faces='KTB')
    bx(p, -2, 2, 12, 13.6, -0.6, 0.6, 'mass', 'plated', faces='FKBLR')           # roller box
    bx(p, -2, 2, 13.6, 14, -0.8, 0.8, 'glass', 'panel', faces='FKTLR')         # coping
    return p


@piece('uc_edge_shutter_jamb', budget=(120, 24), box=((-1.2, 0, -1.0), (1.2, 14, 1.0)),
       recipe='State: mass grey pier, gunmetal coping, State red plate',
       use='West edge: one at each end of a run of shutter bays; may be buried in the megablock wall',
       notes='2 x 14 x 1.6 m pier (plinth 2.4 x 2.0), State plate on both faces at y 8..10. The bay seam column makes it a 3 m pier next to the bay guides.')
def shutter_jamb(lod):
    p = P('uc_edge_shutter_jamb', ((-1.2, 0, -1.0), (1.2, 14, 1.0)))
    if lod == 1:
        bx(p, -1, 1, 0, 14, -0.8, 0.8, 'mass', 'panel', faces='FKLRT')
        bx(p, -0.6, 0.6, 8.0, 10.0, 0.8, 0.9, 'trim', 'trim', faces='F')
        return p
    bx(p, -1.2, 1.2, 0, 1.2, -1.0, 1.0, 'mass', 'plinth', faces='FKLRT')
    bx(p, -1, 1, 1.2, 13.6, -0.8, 0.8, 'mass', 'panel', faces='FKLR')
    bx(p, -1.2, 1.2, 13.6, 14, -1.0, 1.0, 'glass', 'panel', faces='FKLRT')
    for z, k in ((0.8, 'F'), (-0.8, 'K')):                                       # State plates, both faces
        bx(p, -0.6, 0.6, 8.0, 10.0, z if k == 'F' else z - 0.1, z + 0.1 if k == 'F' else z, 'trim', 'trim', faces=k + 'T')
    hazard_front(p, -1, 1, 1.2, 3.2, 0.8, w=0.8)
    hazard_front(p, -1, 1, 1.2, 3.2, -0.8, w=0.8, sign=-1)
    return p


# ================================================================ 2. checkpoint gantry (24 and 32 m)
def gantry(W, lod, pid):
    H, LEG, DEP = 12.0, 3.0, 2.0                       # clear height 12 m, leg width 3 m, half depth 2 m
    p = P(pid, ((-W / 2 - 0.3, 0, -DEP - 0.3), (W / 2 + 0.3, 15, 4.1)))
    xi = W / 2 - LEG                                   # inner face of a leg
    lamps = [(-W / 2 + LEG + (W - 2 * LEG) * (i + 0.5) / (4 if W == 24 else 6)) for i in range(4 if W == 24 else 6)]
    if lod == 1:
        for s in (-1, 1):
            bx(p, min(s * xi, s * W / 2), max(s * xi, s * W / 2), 0, H, -DEP, DEP, 'mass', 'panel', faces='FKLR')
        bx(p, -W / 2, W / 2, H, 15, -DEP, DEP, 'mass', 'panel', faces='FKTBLR')
        bx(p, -W / 2 + LEG, W / 2 - LEG, 13.0, 14.2, DEP, DEP + 0.1, 'trim', 'trim', faces='F')
        bx(p, xi - 6, xi - 3, 0, 3.4, -1.5, 1.5, 'glass', 'panel', faces='FKLRT')               # booth
        bx(p, -xi, xi - 6.2, 2.2, 2.7, 3.0, 3.5, 'trim', 'trim', faces='FKT')                   # boom
        bx(p, -xi + 0.5, xi - 6.7, 11.8, 12, -0.2, 0.2, 'glow', 'glow', faces='B')
        return p
    for s in (-1, 1):
        xa, xb = (s * xi, s * W / 2) if s > 0 else (s * W / 2, s * xi)
        bx(p, xa - 0.3, xb + 0.3, 0, 1.2, -DEP - 0.3, DEP + 0.3, 'mass', 'plinth', faces='FKLRT')   # foot
        bx(p, xa, xb, 1.2, H, -DEP, DEP, 'mass', 'panel', faces='FKLR')                          # leg
        for z, sg in ((DEP, 1), (-DEP, -1)):
            hazard_front(p, xa, xb, 1.2, 3.2, z, w=1.0, sign=sg)                                  # hazard foot band
    bx(p, -W / 2, W / 2, H, 15, -DEP, DEP, 'mass', 'plated', faces='FKTBLR', side={'F': ('mass', 'panel'), 'K': ('mass', 'panel')})   # beam
    for z, sg in ((DEP, 1), (-DEP, -1)):                                                          # the State red band along the beam
        bx(p, -W / 2 + LEG + 1.0, W / 2 - LEG - 1.0, 13.0, 14.2, z if sg > 0 else z - 0.12, z + 0.12 if sg > 0 else z, 'trim', 'trim', faces=('F' if sg > 0 else 'K') + 'T')
    for s in (-1, 1):                                                                             # haunch gussets, the arch
        a = s * xi; b = a - s * 3.0
        tri_f = [(a, H, DEP), (b, H, DEP), (a, H - 3.0, DEP)]; tri_k = [(a, H, -DEP), (b, H, -DEP), (a, H - 3.0, -DEP)]
        quad(p, tri_f, 'mass', 'panel', (0, 0, 1)); quad(p, tri_k, 'mass', 'panel', (0, 0, -1))
        quad(p, [(b, H, DEP), (b, H, -DEP), (a, H - 3.0, -DEP), (a, H - 3.0, DEP)], 'mass', 'plated', (-s * 3.0, -3.0, 0))
    for x in lamps:                                                                               # sodium lamp heads under the beam
        lamp_head(p, x, H, 0.0)
    # boom barrier, closed across the opening at z 3.2: housing on the left leg, boom, rest post, in front of the legs
    hx0, hx1 = -xi, -xi + 2.0
    bx(p, hx0, hx1, 0, 2.8, 2.4, 4.0, 'mass', 'plated', faces='FKLRT')
    bx(p, hx0, hx1, 1.6, 2.2, 4.0, 4.1, 'trim', 'trim', faces='F')
    bex = xi - 6.6                                                                                # boom end, before the rest post and the booth
    n = max(1, int(round((bex - hx1) / 2.5))); seg = (bex - hx1) / n
    for i in range(n):
        bx(p, hx1 + i * seg, hx1 + (i + 1) * seg, 2.2, 2.8, 2.9, 3.5, 'trim' if i % 2 == 0 else 'mass', 'trim' if i % 2 == 0 else 'panel',
           faces='FKTB' + ('R' if i == n - 1 else ''))
    bx(p, bex, bex + 0.7, 0, 2.0, 2.8, 3.6, 'glass', 'panel', faces='FKLRT')                      # rest post
    # guard booth beside the right leg (inside the opening)
    bx(p, xi - 3.0, xi, 0, 0.3, -1.7, 1.7, 'mass', 'plinth', faces='FKLT')
    bx(p, xi - 2.8, xi, 0.3, 1.3, -1.5, 1.5, 'mass', 'plated', faces='FKL')
    bx(p, xi - 2.9, xi, 1.3, 1.6, -1.6, 1.6, 'trim', 'trim', faces='FKLT')                       # State band
    bx(p, xi - 2.7, xi, 1.6, 2.9, -1.4, 1.4, 'glass', 'glazing', faces='FKL', side={'F': ('glass', 'glazing'), 'K': ('glass', 'glazing'), 'L': ('glass', 'glazing')})
    bx(p, xi - 3.2, xi, 2.9, 3.3, -1.8, 1.8, 'glass', 'panel', faces='FKLTB')
    bx(p, xi - 2.0, xi - 1.4, 3.3, 3.7, -0.3, 0.3, 'glow', 'glow', faces='FKLRT')                 # beacon
    return p


for _W, _b in ((24, (420, 110)), (32, (480, 130))):
    def _mk(W=_W):
        return lambda lod: gantry(W, lod, 'uc_edge_gantry_%d' % W)
    PIECES['uc_edge_gantry_%d' % _W] = (_mk(), dict(
        budget=_b, box=((-_W / 2 - 0.3, 0, -2.3), (_W / 2 + 0.3, 15, 4.1)),
        recipe='State: mass grey legs and beam, gunmetal lamp housings and rest post, State red bands and boom stripes, sodium lamps',
        use='North and south edge: one per street mouth just past the edge, %d m wide leg to leg' % _W,
        notes='%d m outer width, legs 3 m wide x 4 m deep, clear height 12 m, clear span %d m (a 3 x 3 m booth narrows the lane on its right, +x, side to %d m); beam y 12..15 with 3 m haunch gussets; %d sodium heads under the beam (glow, face down); a closed boom barrier across the opening at z +3.2 (red and white segments, y 2.2..2.8) on the +z (street) side. Needs 2 m of z in front of the legs.' % (_W, _W - 6, _W - 9, 4 if _W == 24 else 6)))


# ================================================================ 3. barrier and fence
@piece('uc_edge_barrier', budget=(80, 16), box=((-2, 0, -0.8), (2, 2.0, 0.8)),
       recipe='State: mass grey concrete, State red top band',
       use='Checkpoint lanes (rows of them across the road), alley mouths, gaps between gantry and fence',
       notes='Jersey barrier 4 x 2 x 1.6 m (the real 0.8 m scaled up so a mech reads it as cover), faces both ways, bottom open.')
def barrier(lod):
    p = P('uc_edge_barrier', ((-2, 0, -0.8), (2, 2.0, 0.8)))
    if lod == 1:
        prof = [(-0.8, 0), (-0.35, 2.0), (0.35, 2.0), (0.8, 0)]
        p.extrude_x(prof, -2, 2, 'mass', 'panel', caps=(True, True))
        return p
    prof = [(-0.8, 0), (-0.8, 0.5), (-0.35, 1.4), (-0.35, 2.0), (0.35, 2.0), (0.35, 1.4), (0.8, 0.5), (0.8, 0)]
    # edges: 0 left foot, 1 left slope, 2 left top band, 3 top, 4 right top band, 5 right slope, 6 right foot
    p.extrude_x(prof, -2, 2, 'mass', 'plinth', caps=(True, True),
                edge_roles={2: ('trim', 'trim'), 3: ('trim', 'trim'), 4: ('trim', 'trim'), 1: ('mass', 'panel'), 5: ('mass', 'panel')})
    return p


@piece('uc_edge_fence', budget=(80, 16), box=((-2, 0, -0.4), (2, 6, 0.4)),
       recipe='State: gunmetal posts, rails and mesh, grey kerb, one red State plate',
       use='The five short alleys at the north and south edges; flanks of a gantry',
       notes='Mesh fence 4 x 6 x 0.8 m on a 0.5 m kerb; half posts (0.2 m) at each end so two panels make one 0.4 m post; the mesh is a double-sided glass-role face on the glazing strip (a dark grid). Not a collider: a 6 m wall of mesh for a mech to read as a hard stop.')
def fence(lod):
    p = P('uc_edge_fence', ((-2, 0, -0.4), (2, 6, 0.4)))
    if lod == 1:
        bx(p, -2, 2, 0, 6, -0.2, 0.2, 'glass', 'glazing', faces='FKLR', side={'F': ('glass', 'glazing'), 'K': ('glass', 'glazing')})
        return p
    bx(p, -2, 2, 0, 0.5, -0.4, 0.4, 'mass', 'plinth', faces='FKTLR')
    for x0, x1 in ((-2, -1.8), (1.8, 2)):
        bx(p, x0, x1, 0.5, 6, -0.2, 0.2, 'glass', 'panel', faces='FKLRT')
    bx(p, -1.8, 1.8, 5.7, 6, -0.15, 0.15, 'glass', 'panel', faces='FKTB')
    bx(p, -1.8, 1.8, 2.9, 3.1, -0.15, 0.15, 'glass', 'panel', faces='FKTB')
    quad(p, [(-1.8, 0.5, 0.03), (1.8, 0.5, 0.03), (1.8, 5.7, 0.03), (-1.8, 5.7, 0.03)], 'glass', 'glazing', (0, 0, 1), u=('fit', 4.0, 8.0))
    quad(p, [(-1.8, 0.5, -0.03), (1.8, 0.5, -0.03), (1.8, 5.7, -0.03), (-1.8, 5.7, -0.03)], 'glass', 'glazing', (0, 0, -1), u=('fit', 4.0, 8.0))
    bx(p, -0.6, 0.6, 3.9, 4.9, 0.15, 0.25, 'trim', 'trim', faces='F')                            # the State plate
    return p


# ================================================================ 4. parapet
@piece('uc_edge_parapet', budget=(120, 24), box=((-4, 0, -0.65), (4, 2.9, 0.65)),
       recipe='State: mass grey concrete, gunmetal posts and rails, State red band',
       use='East edge: along the podium rim at x 768 over the canyon drop; the drop is on +z',
       notes='8 m long, concrete body 1.4 m high x 0.9 m, coping to 1.7 m (1.3 m deep), handrail posts and two rails to 2.9 m; the red band is on the +z face only. Joins end to end; the corner piece follows.')
def parapet(lod):
    p = P('uc_edge_parapet', ((-4, 0, -0.65), (4, 2.9, 0.65)))
    if lod == 1:
        bx(p, -4, 4, 0, 1.7, -0.65, 0.65, 'mass', 'panel', faces='FKT')
        bx(p, -4, 4, 2.6, 2.9, -0.1, 0.1, 'glass', 'panel', faces='FT')
        for x in (-3.8, 0.0, 3.8): bx(p, x - 0.15, x + 0.15, 1.7, 2.6, -0.15, 0.15, 'glass', 'panel', faces='FT')
        return p
    bx(p, -4, 4, 0, 1.4, -0.45, 0.45, 'mass', 'panel', faces='FKT')
    bx(p, -4, 4, 1.4, 1.7, -0.65, 0.65, 'mass', 'plinth', faces='FKTB')
    bx(p, -3.6, 3.6, 0.5, 1.1, 0.45, 0.55, 'trim', 'trim', faces='F')
    for x in (-3.8, 0.0, 3.8):
        bx(p, x - 0.15, x + 0.15, 1.7, 2.8, -0.15, 0.15, 'glass', 'panel', faces='FKLRT')
    bx(p, -4, 4, 2.6, 2.85, -0.1, 0.1, 'glass', 'panel', faces='FKTB')
    bx(p, -4, 4, 2.1, 2.3, -0.1, 0.1, 'glass', 'panel', faces='FKTB')
    return p


@piece('uc_edge_parapet_corner', budget=(120, 40), box=((-4, 0, -4), (0.65, 2.9, 0.65)),
       recipe='As uc_edge_parapet', use='East edge: where the podium rim turns (a 90 degree outside corner)',
       notes='Pivot is the corner post centre (the outer corner). Arms run 4 m toward -x and 4 m toward -z; the drop is on +z of the x arm and +x of the z arm. The straight piece at the end of the x arm sits at x -8..-4 with its pivot at x -8 (z 0); on the z arm rotate it 90 degrees (pivot at z -8, x 0).')
def parapet_corner(lod):
    p = P('uc_edge_parapet_corner', ((-4, 0, -4), (0.65, 2.9, 0.65)))
    body = [(-4, -0.45), (-0.45, -0.45), (-0.45, -4), (0.45, -4), (0.45, 0.45), (-4, 0.45)]
    cope = [(-4, -0.65), (-0.65, -0.65), (-0.65, -4), (0.65, -4), (0.65, 0.65), (-4, 0.65)]
    if lod == 1:
        cprism(p, cope, 0, 1.7, 'mass', 'panel')
        bx(p, -4, 0.15, 2.6, 2.9, -0.1, 0.1, 'glass', 'panel', faces='FT'); bx(p, -0.1, 0.1, 2.6, 2.9, -4, -0.15, 'glass', 'panel', faces='LRT')
        for x, z in ((-3.8, 0.0), (0.0, 0.0), (0.0, -3.8)): bx(p, x - 0.15, x + 0.15, 1.7, 2.6, z - 0.15, z + 0.15, 'glass', 'panel', faces='FT')
        return p
    cprism(p, body, 0, 1.4, 'mass', 'panel', top=False)
    cprism(p, cope, 1.4, 1.7, 'mass', 'plinth', top=True, bottom=True)
    bx(p, -3.6, 0.0, 0.5, 1.1, 0.45, 0.55, 'trim', 'trim', faces='F')
    bx(p, 0.45, 0.55, 0.5, 1.1, -3.6, 0.0, 'trim', 'trim', faces='R')
    for x, z in ((-3.8, 0.0), (0.0, 0.0), (0.0, -3.8)):
        bx(p, x - 0.15, x + 0.15, 1.7, 2.8, z - 0.15, z + 0.15, 'glass', 'panel', faces='FKLRT')
    for y, t in ((2.725, 0.25), (2.2, 0.2)):
        bx(p, -3.8, 0.15, y - t / 2, y + t / 2, -0.1, 0.1, 'glass', 'panel', faces='FKTB')
        bx(p, -0.1, 0.1, y - t / 2, y + t / 2, -3.8, -0.15, 'glass', 'panel', faces='LRTB')
    return p


# ================================================================ 5. rubble plug
SLABS = [   # (half x, half y, half z, centre x, y, z, yaw, pitch, roll): hand-placed, nothing random
    (3.0, 0.45, 2.0, -4.5, 2.1, 0.0, 10, 28, 0),
    (2.6, 0.40, 1.8, 0.5, 3.1, -0.6, -20, 0, 22),
    (3.2, 0.50, 2.1, 3.9, 1.7, 0.6, 25, -10, -8),
    (2.0, 0.40, 1.4, -1.6, 4.4, 0.8, 40, 18, 10),
    (2.1, 0.50, 1.5, 4.9, 3.7, -1.3, -30, 0, 30),
    (1.6, 0.40, 1.2, -5.9, 0.9, 2.3, 0, 12, 5),
    (1.8, 0.35, 1.3, 1.6, 0.9, 2.2, -15, 8, 0),
]
CHUNKS = [(-6.6, -2.4, 1.3, 1.2, 2.2), (6.8, 1.8, 1.2, 1.3, 2.0), (-0.8, 3.1, 1.4, 0.8, 1.5)]   # cx, cz, half x, half z, height
REBAR = [((3.0, 3.6, -2.2), (3.9, 5.7, -2.7)), ((-2.6, 3.8, -1.4), (-3.3, 5.5, -2.0)), ((-6.6, 1.7, -0.7), (-7.3, 3.2, -1.3)),
         ((6.4, 4.4, 0.4), (7.6, 5.7, 0.9)), ((0.8, 3.9, 1.4), (1.4, 5.8, 1.9)), ((-4.6, 2.5, 2.1), (-5.6, 3.9, 3.0))]


@piece('uc_edge_rubble', budget=(320, 72), box=((-8, 0, -4), (8, 6, 4)),
       recipe='State: mass grey broken concrete, gunmetal rebar, one State red plate',
       use='West edge: a blocked street mouth (instead of a shutter row); possible dressing where a street dead-ends',
       notes='16 x 8 x 6 m heap: a 1.6 m mound with seven tilted slabs and six rebar spikes, and a leaning State plate on the +z face (the street side). Solid silhouette, no gaps a mech could walk through.')
def rubble(lod):
    p = P('uc_edge_rubble', ((-8, 0, -4), (8, 6, 4)))
    mound = [(-7.6, -1.5), (-5, -3.6), (0, -3.9), (5.5, -3.4), (7.8, -0.6), (7.2, 2.8), (3, 3.9), (-3.5, 3.7), (-7, 2.2)]
    top = [(x * 0.72, z * 0.72) for x, z in mound]
    n = len(mound)
    for i in range(n):                                                                           # a sloped mound: loft, bottom y 0 to top y 2.0
        (xa, za), (xb, zb) = mound[i], mound[(i + 1) % n]; (ta, tza), (tb, tzb) = top[i], top[(i + 1) % n]
        p.face([(xa, 0, za), (xb, 0, zb), (tb, 2.0, tzb), (ta, 2.0, tza)], 'mass', 'plinth', hint=((xa + xb) / 2, 0.5, (za + zb) / 2))
    p.face([(x, 2.0, z) for x, z in top], 'mass', 'plinth', hint=(0, 1, 0), axes=(0, 2))
    for cx, cz, hx, hz, h in (CHUNKS if lod == 0 else CHUNKS[:1]):
        cbox(p, cx - hx, cx + hx, 0.0, h, cz - hz, cz + hz, 0.3, 'mass', 'panel')
    keep = SLABS if lod == 0 else [SLABS[0], SLABS[2]]
    for hx, hy, hz, cx, cy, cz, yaw, pitch, roll in keep:
        ex, ey, ez = rot(yaw, pitch, roll)
        ax = tuple(hx * c for c in ex); ay = tuple(hy * c for c in ey); az = tuple(hz * c for c in ez)
        obox(p, (cx, cy, cz), ax, ay, az, 'mass', 'panel', faces='FKTBLR' if lod == 0 else 'FKTLR')
    if lod == 0:
        for a, b in REBAR:
            beam(p, a, b, 0.3, 'glass', 'panel', caps=(False, True))
        bx(p, 4.4, 6.8, 2.7, 4.1, 3.55, 3.65, 'trim', 'trim', faces='FK')                     # the leaning State plate
        beam(p, (5.0, 1.4, 3.3), (5.0, 2.7, 3.55), 0.3, 'glass', 'panel'); beam(p, (6.2, 1.4, 3.3), (6.2, 2.7, 3.55), 0.3, 'glass', 'panel')
    return p


# ================================================================ 6. podium freight door
@piece('uc_edge_podium_door', budget=(220, 48), box=((-10, 0, -1), (10, 16, 1.15)),
       recipe='State: mass grey piers, header and leaves, gunmetal seam, State red bands and hazard, sodium signal lamps',
       use='East edge: where each E-W street (20 to 30 m wide) meets the 20 m podium wall at x 515; the wall continues either side of the 20 m frame',
       notes='20 m wall frame, 16 x 14 m closed leaf in two halves (seam at x 0), piers 2 m x 14 m, header y 14..16; the leaves sit 0.8 m behind the front face (reveal). +Z faces the street (west); rotate -90 degrees about Y for the east face. Lamps and a signal strip are glow role. Two leaves can be hidden or shifted for an open lift.')
def podium_door(lod):
    p = P('uc_edge_podium_door', ((-10, 0, -1), (10, 16, 1.15)))
    if lod == 1:
        for s in (-1, 1):
            bx(p, min(s * 8, s * 10), max(s * 8, s * 10), 0, 14, -1, 1, 'mass', 'panel', faces='FKLR')
        bx(p, -10, 10, 14, 16, -1, 1, 'mass', 'panel', faces='FKTBLR')
        p.rect(-8, 8, 0, 14, 0.2, 'mass', 'roller', u=('fit', 0.0, 2.0))
        bx(p, -8, 8, 8, 9.4, 0.2, 0.3, 'trim', 'trim', faces='F')
        return p
    for s in (-1, 1):
        xa, xb = (8, 10) if s > 0 else (-10, -8)
        bx(p, xa, xb, 0, 14, -1, 1, 'mass', 'panel', faces='FKLR')                                  # pier (outer side hides in the wall)
        hazard_front(p, xa + 0.2, xb - 0.2, 1.2, 3.4, 1.0, w=0.8)
    bx(p, -10, 10, 14, 16, -1, 1, 'mass', 'plated', faces='FKBTLR', side={'F': ('mass', 'panel'), 'K': ('mass', 'panel')})
    for s, (xa, xb) in ((-1, (-8, -0.3)), (1, (0.3, 8))):                                         # the two leaves
        p.rect(xa, xb, 0.3, 14, -0.2, 'mass', 'roller', u=('fit', 0.0, 4.0))
        p.face([(xa, 0.3, -0.5), (xa, 14, -0.5), (xb, 14, -0.5), (xb, 0.3, -0.5)], 'mass', 'panel', hint=(0, 0, -1))
        bx(p, xa, xb, 8.0, 9.4, -0.2, -0.08, 'trim', 'trim', faces='FT')
    bx(p, -0.3, 0.3, 0, 14, -0.3, -0.1, 'glass', 'panel', faces='FLR')                            # seam bar
    # a leaf holds a dark foot rail and a head rail
    bx(p, -8, 8, 0, 0.5, -0.3, -0.1, 'glass', 'panel', faces='FT')
    bx(p, -8, 8, 13.4, 14, -0.3, -0.1, 'glass', 'panel', faces='FB')
    bx(p, -7.0, 7.0, 14.6, 15.4, 1.0, 1.12, 'trim', 'trim', faces='F')                            # State band on the header
    quad(p, [(-3, 15.55, 1.01), (3, 15.55, 1.01), (3, 15.85, 1.01), (-3, 15.85, 1.01)], 'glow', 'glow', (0, 0, 1))  # signal strip
    return p


# ---------------------------------------------------------------- run
def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    only = argv[argv.index('--only') + 1] if '--only' in argv else None
    out = argv[argv.index('--out') + 1] if '--out' in argv else os.path.join(K.REPO, 'art', 'drafts', ASSET, 'meshes', 'edge')
    table_path = os.path.join(HERE, 'edge-pieces.json')
    table = json.load(open(table_path)) if os.path.exists(table_path) else {}
    errors = []
    K.clear_scene()
    for pid, (fn, meta) in PIECES.items():
        if only and pid != only: continue
        budget = meta['budget']
        row = {'kind': 'edge', 'asset': ASSET, 'pending_id': True}
        for lod in (0, 1):
            p = fn(lod)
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
        row.update({'w': round(x1 - x0, 3), 'h': round(y1 - y0, 3), 'depth': round(z1 - z0, 3), 'pivot': 'footprint centre on y 0 (corner post centre for the parapet corner)'})
        row.update({k: v for k, v in meta.items() if k not in ('budget',)})
        row['box'] = [list(meta['box'][0]), list(meta['box'][1])]
        table[pid] = row
        print('%-24s tri %4d / %3d  (budget %d / %d)  box %s' % (pid, row['tri0'], row['tri1'], budget[0], budget[1], meta['box']))
        for ob in list(K.bpy.data.objects): K.bpy.data.objects.remove(ob, do_unlink=True)
    table = {k: table[k] for k in PIECES if k in table}
    with open(table_path, 'w') as f:
        json.dump(table, f, indent=1, sort_keys=True); f.write('\n')
    print('wrote', os.path.relpath(table_path, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
