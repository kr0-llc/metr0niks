"""Build the Undercity ad-screen frames (ASSET-117) in Blender, headless.

  blender -b -P art/hardlight/kit/undercity/blender/build_screens.py [-- --only uc_scr_wall_v] [--out DIR]

Ten pieces (spec art/specs/ASSET-117-undercity-screen-frames.md): four wall screens, two rooftop boards, two mast
screens, two corner wraps. Each piece is a frame (one mesh node named <id>-lod<n>) plus one screen quad node per face
(`screen`, or `screen_a` / `screen_b` for the corner wraps): a quad of 2 triangles at the exact aspect of the shape, flush
at the bezel's inner plane, uv 0..1 over the whole quad. The screen quad is the only face that does not map onto the F
atlas strips; the game feeds the ad image to Hardlight/Screen. No ad, text, colour or Neon Ads pack shape is baked in.

Roles (COLOR_0, never baked colour): mass = State grey steel and concrete (back box, truss, footing, bracket plates);
trim = State red, ONLY the 0.3 m inspection band and the footing bolt plates; glass = gunmetal (bezel, mast pole, truss
chords, the screen quad itself); glow = sodium (floodlight heads, one status strip on wall_u). Never cyan or pink.

Frames (glTF, metres): wall pieces: origin at the lower-left of the back box on the wall plane, +X along the face, +Y up,
+Z out, nothing at z < 0. Free-standing (roof, mast): origin at the footprint centre on y = 0, +Z toward the street.
Corner wraps: origin on the building's outer vertical edge at the mount's bottom, building at x <= 0 and z <= 0;
wing A along -X facing +Z, wing B along -Z facing +X.

Writes art/drafts/ASSET-117/meshes/screens/<id>-lod<n>.glb and art/hardlight/kit/undercity/blender/screens-pieces.json.
Exits 1 on a vertex outside the piece's box, a GLB without COLOR_0, TEXCOORD_0 or NORMAL, a GLB triangle count that
differs from the built one, a count over budget, a screen node that is not 2 triangles with uv 0..1 and the table's aspect,
a non-screen face off the atlas strips, trim over about 8 % of the faces, or a total over 300 000 bytes. Deterministic.
"""
import json, math, os, struct, sys
HERE = os.path.dirname(os.path.abspath(__file__))
FOUNDRY = os.path.abspath(os.path.join(HERE, '..', '..', 'foundry', 'blender'))
sys.path.insert(0, os.path.join(FOUNDRY, 'cranes')); sys.path.insert(0, FOUNDRY)
from cranes_common import K, Piece, bx, beam                                   # noqa: E402

ASSET = 'ASSET-117'
TOTAL_MAX = 300000
BZ = 0.4                                                                        # bezel width
PIECES = {}


def mk(name):
    return Piece(name, 1, 1, 0.0, 'screen', roof=True, depth=1)


# ---------------------------------------------------------------- shared builders
def ring(p, x0, x1, y0, y1, w, z, role, strip, band=None):
    """The mitred bezel front ring at z (facing +z). band: height of a State red band along the bottom edge."""
    X0, X1, Y0, Y1 = x0 + w, x1 - w, y0 + w, y1 - w
    f = lambda pts, r, s: p.face([(a, b, z) for a, b in pts], r, s, hint=(0, 0, 1))
    if band:
        f([(x0, y0), (x1, y0), (x1 - band, y0 + band), (x0 + band, y0 + band)], 'trim', 'trim')
        f([(x0 + band, y0 + band), (x1 - band, y0 + band), (X1, Y0), (X0, Y0)], role, strip)
    else:
        f([(x0, y0), (x1, y0), (X1, Y0), (X0, Y0)], role, strip)
    f([(x0, y1), (X0, Y1), (X1, Y1), (x1, y1)], role, strip)
    f([(x0, y0), (X0, Y0), (X0, Y1), (x0, y1)], role, strip)
    f([(x1, y0), (x1, y1), (X1, Y1), (X1, Y0)], role, strip)


def board(p, x0, x1, y0, y1, zb, zs, zf, lod, back=False, bottom=True, band=True):
    """Back box (zb..zs), bezel (zs..zf, 0.4 m wide), reveals and front ring. Returns the screen quad rectangle."""
    X0, X1, Y0, Y1 = x0 + BZ, x1 - BZ, y0 + BZ, y1 - BZ
    sides = 'TBLR' if bottom else ('TLR' if lod == 0 else 'LR')
    if lod == 1:
        bx(p, x0, x1, y0, y1, zb, zf, 'mass', 'panel', faces=sides)
        if back: p.face([(x0, y0, zb), (x0, y1, zb), (x1, y1, zb), (x1, y0, zb)], 'mass', 'panel', hint=(0, 0, -1))
        ring(p, x0, x1, y0, y1, BZ, zf, 'glass', 'panel')
        return (X0, X1, Y0, Y1, zf)                                             # LOD1 has no reveals: the screen sits flush with the ring
    bx(p, x0, x1, y0, y1, zb, zs, 'mass', 'panel', faces=sides)
    bx(p, x0, x1, y0, y1, zs, zf, 'glass', 'panel', faces=sides)
    if back: p.face([(x0, y0, zb), (x0, y1, zb), (x1, y1, zb), (x1, y0, zb)], 'mass', 'plated', hint=(0, 0, -1))
    ring(p, x0, x1, y0, y1, BZ, zf, 'glass', 'panel', band=0.3 if band else None)
    for pts, hint in (([(X0, Y0, zs), (X1, Y0, zs), (X1, Y0, zf), (X0, Y0, zf)], (0, 1, 0)),
                      ([(X0, Y1, zs), (X1, Y1, zs), (X1, Y1, zf), (X0, Y1, zf)], (0, -1, 0)),
                      ([(X0, Y0, zs), (X0, Y1, zs), (X0, Y1, zf), (X0, Y0, zf)], (1, 0, 0)),
                      ([(X1, Y0, zs), (X1, Y1, zs), (X1, Y1, zf), (X1, Y0, zf)], (-1, 0, 0))):
        p.face(pts, 'glass', 'panel', hint=hint)
    return (X0, X1, Y0, Y1, zs)


def screen_quad(name, rect):
    """A 2 triangle quad facing +z at the bezel's inner plane, uv 0..1, role glass."""
    X0, X1, Y0, Y1, z = rect
    s = mk(name)
    s.face([(X0, Y0, z), (X1, Y0, z), (X1, Y1, z), (X0, Y1, z)], 'glass', 'panel', hint=(0, 0, 1),
           uvs=[(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)])
    s.screen = True
    return s


def brackets(p, xs, y0, y1, zf, top, depth=0.2, wid=0.6):
    """Bracket plates on the bezel ring (top: the ring y1-0.4..y1; bottom: y0..y0+0.4), proud of the front by depth."""
    ya, yb = (y1 - BZ, y1) if top else (y0, y0 + BZ)
    for cx in xs:
        bx(p, cx - wid / 2, cx + wid / 2, ya, yb, zf, zf + depth, 'mass', 'plated', faces='FLR' + ('T' if top else 'B'))


def head(p, cx, y0, z0, z1, wx=0.9, hh=0.3):
    """A sodium floodlight head: gunmetal housing, glow face up toward the screen."""
    bx(p, cx - wx / 2, cx + wx / 2, y0, y0 + hh, z0, z1, 'glass', 'panel', faces='FKLRB')
    p.face([(cx - wx / 2, y0 + hh, z0), (cx + wx / 2, y0 + hh, z0), (cx + wx / 2, y0 + hh, z1), (cx - wx / 2, y0 + hh, z1)],
           'glow', 'glow', hint=(0, 1, 0))


# ---------------------------------------------------------------- wall screens
def wall(pid, sw, sh, nbr_top, nbr_bot, status, lod):
    W, H = sw + 2 * BZ, sh + 2 * BZ
    p = mk(pid)
    rect = board(p, 0, W, 0, H, 0.0, 0.6, 1.2, lod, back=False)
    if lod == 0:
        brackets(p, [W * (i + 0.5) / nbr_top for i in range(nbr_top)], 0, H, 1.2, True)
        if nbr_bot: brackets(p, [W * (i + 0.5) / nbr_bot for i in range(nbr_bot)], 0, H, 1.2, False)
        if status:   # one small status strip on the right bezel, proud of the ring by 0.04 m
            p.face([(W - 0.3, H / 2 - 0.8, 1.24), (W - 0.1, H / 2 - 0.8, 1.24), (W - 0.1, H / 2 + 0.8, 1.24), (W - 0.3, H / 2 + 0.8, 1.24)],
                   'glow', 'glow', hint=(0, 0, 1))
    return p, [('screen', screen_quad('screen', rect))]


# ---------------------------------------------------------------- rooftop boards
def roof(pid, sw, sh, legs, nfl, lod):
    bw = sw + 2 * BZ                                                            # board width, bezel outer
    y0, y1 = 3.1, 3.1 + sh + 2 * BZ                                             # screen at y 3.5 .. 3.5 + sh
    p = mk(pid)
    rect = board(p, -bw / 2, bw / 2, y0, y1, -0.5, 0.1, 0.7, lod, back=True)
    lx = [-bw / 2 + 0.8 + i * (bw - 1.6) / (legs - 1) for i in range(legs)]      # truss leg centres
    for cx in lx:                                                               # legs: gunmetal chords on the pipe strip, standing on y = 0
        bx(p, cx - 0.3, cx + 0.3, 0, y1 - 0.5, -1.25, -0.5, 'glass', 'pipe', faces='FKLRT' if lod == 0 else 'FLR')
    if lod == 0:
        for a, b in zip(lx, lx[1:]):                                            # X braces between the legs
            beam(p, (a + 0.3, 0.5, -0.875), (b - 0.3, 5.0, -0.875), 0.25, 'mass', 'panel')
            beam(p, (a + 0.3, 5.0, -0.875), (b - 0.3, 0.5, -0.875), 0.25, 'mass', 'panel')
        bx(p, -bw / 2 + 0.3, bw / 2 - 0.3, 2.4, 2.55, 0.65, 1.25, 'mass', 'plated', faces='FTB')     # service catwalk plank
        for cx in (-bw / 2 + 0.6, bw / 2 - 0.6):                                                      # plank posts down to the roof
            bx(p, cx - 0.1, cx + 0.1, 0, 2.4, 1.0, 1.2, 'glass', 'pipe', faces='FKLR')
        fx = [(-bw / 2 + 1.5 + i * (bw - 3.0) / (nfl - 1)) if nfl > 1 else 0 for i in range(nfl)]
        for cx in fx:                                                                                 # floodlight heads on a boom post
            bx(p, cx - 0.1, cx + 0.1, 2.55, 2.85, 0.9, 1.1, 'glass', 'pipe', faces='FKLR')
            head(p, cx, 2.85, 0.75, 1.25)
    return p, [('screen', screen_quad('screen', rect))]


# ---------------------------------------------------------------- mast screens
def mast(pid, sw, sh, lod):
    bw = sw + 2 * BZ
    y0, y1 = 5.6, 6.0 + sh + BZ                                                 # screen at y 6 .. 6 + sh
    p = mk(pid)
    rect = board(p, -bw / 2, bw / 2, y0, y1, -0.1, 0.2, 0.8, lod, back=(lod == 0), bottom=(lod == 0))
    # footing: 1.6 x 1.6 x 0.6 plinth on y = 0 with four bolt plates
    bx(p, -0.8, 0.8, 0, 0.6, -0.8, 0.8, 'mass', 'plinth', faces='FKLRT' if lod == 0 else 'FLR')
    # pole: 0.5 m square, gunmetal on the pipe strip, behind the board
    bx(p, -0.25, 0.25, 0.6, y1 - 0.4, -0.7, -0.2, 'glass', 'pipe', faces='FKLRT' if lod == 0 else 'FLR')
    if lod == 0:
        for px in (-0.55, 0.55):
            for pz in (-0.55, 0.55):
                p.face([(px - 0.15, 0.62, pz - 0.15), (px + 0.15, 0.62, pz - 0.15), (px + 0.15, 0.62, pz + 0.15), (px - 0.15, 0.62, pz + 0.15)],
                       'trim', 'trim', hint=(0, 1, 0))
        for yy in (y0 + 0.5, y1 - 1.0):                                         # yoke arms from the pole to the bezel
            bx(p, -bw / 2 + 0.6, bw / 2 - 0.6, yy, yy + 0.4, -0.7, -0.1, 'mass', 'plated', faces='KTBLR')
        rungs = int((y0 - 1.4) / 0.7)                                           # ladder rungs on the pole front (1.8 m pilot scale)
        for i in range(rungs):
            ry = 0.9 + i * 0.7
            bx(p, -0.2, 0.2, ry, ry + 0.12, -0.2, 0.0, 'glass', 'panel', faces='FTLR')
        bx(p, -0.1, 0.1, 4.9, 5.1, -0.2, 0.6, 'glass', 'pipe', faces='FLRTB')    # floodlight arm and head under the bezel
        head(p, 0.0, 5.1, 0.35, 0.8, wx=0.9, hh=0.3)
    return p, [('screen', screen_quad('screen', rect))]


# ---------------------------------------------------------------- corner wraps
def xf(p, fn):
    for f in p.faces: f['pts'] = [fn(*q) for q in f['pts']]


def wing(sw, sh, lod, top_x):
    W, H = sw + 2 * BZ, sh + 2 * BZ
    p = mk('wing')
    rect = board(p, 0, W, 0, H, 0.0, 0.4, 1.0, lod, back=False)
    if lod == 0:                                                                # one L-bracket plate at the top and at the bottom of each wing
        brackets(p, [top_x], 0, H, 1.0, True, wid=0.7)
        brackets(p, [top_x], 0, H, 1.0, False, wid=0.7)
    return p, rect


def corner(pid, sw, sh, lod):
    W, H = sw + 2 * BZ, sh + 2 * BZ
    p = mk(pid)
    sc = []
    for tag, fn in (('a', lambda x, y, z: (x - W, y, z)), ('b', lambda x, y, z: (z, y, -x))):
        w, rect = wing(sw, sh, lod, 0.9 if tag == 'a' else W - 0.9)
        # wing B reads left to right from outside: its outer-left end is the corner, so brackets mirror the first
        s = screen_quad('screen_' + tag, rect)
        xf(w, fn); xf(s, fn)
        p.faces += w.faces; sc.append(('screen_' + tag, s))
    bx(p, 0, 0.6, 0, H, 0, 0.6, 'mass', 'panel', faces='FRTB' if lod == 0 else 'FRT')      # the 0.6 m square corner post
    return p, sc


# ---------------------------------------------------------------- the table
def reg(pid, fn, budget, box, screen, shape, aspect, **meta):
    PIECES[pid] = (fn, dict(budget=budget, box=box, screen=screen, shape=shape, aspect=aspect, **meta))


def _b(w, h, d, z0=0.0, y0=0.0):
    return ((0.0, y0, z0), (w, h, d)) if z0 == 0.0 else ((-w / 2, y0, z0), (w / 2, h, d))


reg('uc_scr_wall_v', lambda lod: wall('uc_scr_wall_v', 4, 8, 2, 2, False, lod), (110, 20), ((0, 0, 0), (4.8, 8.8, 1.4)), [4, 8], 'Vertical 1:2', 0.5,
    use='A wall plane 8 to 14 m up: slab back box, bezel, two bracket plates at the top and two at the bottom, the red inspection band along the bottom bezel')
reg('uc_scr_wall_w', lambda lod: wall('uc_scr_wall_w', 8, 4, 3, 0, False, lod), (110, 20), ((0, 0, 0), (8.8, 4.8, 1.4)), [8, 4], 'Wide 2:1', 2.0,
    use='As the vertical wall screen, three bracket plates along the top')
reg('uc_scr_wall_u', lambda lod: wall('uc_scr_wall_u', 12, 3, 4, 0, True, lod), (130, 24), ((0, 0, 0), (12.8, 3.8, 1.4)), [12, 3], 'UltraWide 4:1', 4.0,
    use='As the vertical wall screen, four bracket plates along the top, one sodium status strip on the right bezel')
reg('uc_scr_wall_s', lambda lod: wall('uc_scr_wall_s', 5, 5, 2, 2, False, lod), (110, 20), ((0, 0, 0), (5.8, 5.8, 1.4)), [5, 5], 'Square 1:1', 1.0,
    use='As the vertical wall screen, two bracket plates top and bottom')
reg('uc_scr_roof_w', lambda lod: roof('uc_scr_roof_w', 10, 5, 2, 2, lod), (220, 40), ((-5.5, 0, -1.25), (5.5, 9, 1.25)), [10, 5], 'Wide 2:1', 2.0,
    use='A flat roof edge: two truss legs with X braces, catwalk plank, two sodium floodlight heads on boom posts; screen y 3.5..8.5')
reg('uc_scr_roof_u', lambda lod: roof('uc_scr_roof_u', 16, 4, 3, 3, lod), (240, 40), ((-8.5, 0, -1.25), (8.5, 8, 1.25)), [16, 4], 'UltraWide 4:1', 4.0,
    use='A long flat roof edge: three truss legs, catwalk, three floodlight heads; screen y 3.5..7.5')
reg('uc_scr_mast_v', lambda lod: mast('uc_scr_mast_v', 3, 6, lod), (170, 32), ((-1.9, 0, -0.8), (1.9, 12.6, 0.8)), [3, 6], 'Vertical 1:2', 0.5,
    use='A kerb point: 1.6 m plinth footing with four bolt plates, 0.5 m pole with rung strip, yoke arms to the bezel, one floodlight; screen y 6..12')
reg('uc_scr_mast_s', lambda lod: mast('uc_scr_mast_s', 4, 4, lod), (150, 28), ((-2.4, 0, -0.8), (2.4, 10.6, 0.8)), [4, 4], 'Square 1:1', 1.0,
    use='As the vertical mast; screen y 6..10')
reg('uc_scr_corner_v', lambda lod: corner('uc_scr_corner_v', 3, 6, lod), (240, 48), ((-3.8, 0, -3.8), (1.2, 6.8, 1.2)), [3, 6], 'Vertical 1:2 (x2)', 0.5,
    use='A building corner at a junction: wing A on the +Z wall, wing B on the +X wall, a 0.6 m corner post; two separate images')
reg('uc_scr_corner_w', lambda lod: corner('uc_scr_corner_w', 6, 3, lod), (240, 48), ((-6.8, 0, -6.8), (1.2, 3.8, 1.2)), [6, 3], 'Wide 2:1 (x2)', 2.0,
    use='As the vertical corner wrap, wide wings')


# ---------------------------------------------------------------- checks
def in_box(frame_pieces, box, pid):
    (x0, y0, z0), (x1, y1, z1) = box
    errs = []
    for p in frame_pieces:
        for f in p.faces:
            for x, y, z in f['pts']:
                if not (x0 - 1e-4 <= x <= x1 + 1e-4 and y0 - 1e-4 <= y <= y1 + 1e-4 and z0 - 1e-4 <= z <= z1 + 1e-4):
                    errs.append('outside box %s: %s' % (box, (round(x, 3), round(y, 3), round(z, 3)))); break
            if len(errs) >= 3: return errs
            if pid.startswith('uc_scr_corner') and any(x < -1e-4 and z < -1e-4 for x, y, z in f['pts']):
                errs.append('vertex in the building quadrant')
            if pid.startswith('uc_scr_wall') and any(z < -1e-4 for x, y, z in f['pts']): errs.append('wall piece behind the wall')
            if pid.startswith(('uc_scr_roof', 'uc_scr_mast')) and any(y < -1e-4 for x, y, z in f['pts']): errs.append('below y 0')
    return errs


def strip_errs(p):
    """Every non-screen face must sit inside one atlas strip's V range."""
    ranges = {n: K.strip_v(n) for n in K.STRIPS}
    errs = []
    for f in p.faces:
        vs = [v for u, v in f['uvs']]
        if not any(r[0] - 1e-6 <= min(vs) and max(vs) <= r[1] + 1e-6 for r in ranges.values()): errs.append('face off the strips %s' % (f['uvs'],))
    return errs[:3]


def glb_nodes(path):
    """Read a GLB back: per node name -> {tris, uv min/max, position min/max}, plus the attribute set over all prims."""
    data = open(path, 'rb').read()
    jlen = struct.unpack_from('<I', data, 12)[0]
    js = json.loads(data[20:20 + jlen]); bin0 = 20 + jlen + 8
    def read(ai, n):
        a = js['accessors'][ai]; bv = js['bufferViews'][a['bufferView']]
        off = bin0 + bv.get('byteOffset', 0) + a.get('byteOffset', 0)
        return struct.unpack_from('<%df' % (a['count'] * n), data, off)
    out = {}
    for nd in js['nodes']:
        if 'mesh' not in nd: continue
        tris, uv, pos, attrs = 0, None, None, set()
        for pr in js['meshes'][nd['mesh']]['primitives']:
            attrs |= set(pr['attributes'])
            tris += js['accessors'][pr['indices']]['count'] // 3
            if 'TEXCOORD_0' in pr['attributes']: uv = read(pr['attributes']['TEXCOORD_0'], 2)
            a = js['accessors'][pr['attributes']['POSITION']]; pos = (a['min'], a['max'])
        out[nd['name']] = dict(tris=tris, uv=uv, pos=pos, attrs=attrs)
    return out


def export_objects(objs, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy = K.bpy
    bpy.ops.object.select_all(action='DESELECT')
    for ob in objs: ob.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_yup=True,
                              export_vertex_color='ACTIVE', export_all_vertex_colors=False, export_materials='NONE',
                              export_normals=True, export_tangents=False, export_apply=True, export_extras=False)


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    only = argv[argv.index('--only') + 1] if '--only' in argv else None
    out = argv[argv.index('--out') + 1] if '--out' in argv else os.path.join(K.REPO, 'art', 'drafts', ASSET, 'meshes', 'screens')
    table_path = os.path.join(HERE, 'screens-pieces.json')
    table = json.load(open(table_path)) if os.path.exists(table_path) else {}
    errors, total = [], 0
    K.clear_scene()
    for pid, (fn, meta) in PIECES.items():
        if only and pid != only: continue
        budget = meta['budget']
        row = {'kind': 'screen', 'asset': ASSET, 'pending_id': True}
        for lod in (0, 1):
            frame, screens = fn(lod)
            errs = in_box([frame] + [s for _, s in screens], meta['box'], pid)
            errs += strip_errs(frame)
            for e in errs: errors.append('%s lod%d: %s' % (pid, lod, e))
            built = frame.tris() + sum(s.tris() for _, s in screens)
            objs = [frame.to_object('%s-lod%d' % (pid, lod))] + [s.to_object(n) for n, s in screens]
            path = os.path.join(out, '%s-lod%d.glb' % (pid, lod))
            export_objects(objs, path)
            total_bytes = os.path.getsize(path); total += total_bytes
            nodes = glb_nodes(path)
            tris = sum(n['tris'] for n in nodes.values())
            for n in nodes.values():
                for a in ('COLOR_0', 'TEXCOORD_0', 'NORMAL'):
                    if a not in n['attrs']: errors.append('%s lod%d: no %s' % (pid, lod, a))
            if tris != built: errors.append('%s lod%d: GLB %d tris, built %d' % (pid, lod, tris, built))
            if tris > budget[lod]: errors.append('%s lod%d: %d tris over %d' % (pid, lod, tris, budget[lod]))
            want = ['screen_a', 'screen_b'] if pid.startswith('uc_scr_corner') else ['screen']
            for nm in want:
                n = nodes.get(nm)
                if not n: errors.append('%s lod%d: no node %s' % (pid, lod, nm)); continue
                if n['tris'] != 2: errors.append('%s lod%d: %s is %d tris' % (pid, lod, nm, n['tris']))
                us, vs = n['uv'][0::2], n['uv'][1::2]
                if min(us) != 0 or max(us) != 1 or min(vs) != 0 or max(vs) != 1: errors.append('%s lod%d: %s uv not 0..1' % (pid, lod, nm))
                (a0, b0, c0), (a1, b1, c1) = n['pos']
                dims = sorted([a1 - a0, b1 - b0, c1 - c0], reverse=True)
                if lod == 0 and abs(max(dims[0], 1e-9) / max(dims[1], 1e-9) - max(meta['aspect'], 1 / meta['aspect'])) > 1e-3:
                    errors.append('%s lod%d: %s aspect %.3f' % (pid, lod, nm, dims[0] / dims[1]))
            # roles: trim share, glow only on heads or the strip
            faces = frame.faces
            trim = sum(1 for f in faces if f['role'] == 'trim'); glow = sum(1 for f in faces if f['role'] == 'glow')
            if lod == 0 and trim / len(faces) > 0.08: errors.append('%s: trim %d of %d faces' % (pid, trim, len(faces)))
            ob_names = [o.name for o in objs]
            frame_st = nodes[ob_names[0]]
            row['tri%d' % lod] = tris; row['budget%d' % lod] = budget[lod]; row['bytes%d' % lod] = total_bytes
            row['trim_faces%d' % lod] = trim; row['glow_faces%d' % lod] = glow; row['faces%d' % lod] = len(faces)
            row['bounds%d' % lod] = [[round(c, 3) for c in frame_st['pos'][0]], [round(c, 3) for c in frame_st['pos'][1]]]
            for ob in objs:
                me = ob.data; K.bpy.data.objects.remove(ob, do_unlink=True); K.bpy.data.meshes.remove(me)
        (x0, y0, z0), (x1, y1, z1) = meta['box']
        row.update({'w': round(x1 - x0, 3), 'h': round(y1 - y0, 3), 'depth': round(z1 - z0, 3)})
        row.update({k: v for k, v in meta.items() if k != 'budget'})
        row['box'] = [list(meta['box'][0]), list(meta['box'][1])]
        row['pivot'] = ('lower-left of the back box on the wall plane' if pid.startswith('uc_scr_wall') else
                        "the building's outer vertical edge at the mount's bottom" if pid.startswith('uc_scr_corner') else
                        'footprint centre on y 0, +Z toward the street')
        table[pid] = row
        print('%-16s tri %4d / %3d (budget %d / %d)  bytes %d + %d' % (pid, row['tri0'], row['tri1'], budget[0], budget[1], row['bytes0'], row['bytes1']))
    table = {k: table[k] for k in PIECES if k in table}
    with open(table_path, 'w') as f:
        json.dump(table, f, indent=1, sort_keys=True); f.write('\n')
    full = not only
    if full:
        total = sum(r['bytes0'] + r['bytes1'] for r in table.values())
        print('total GLB bytes', total)
        if total > TOTAL_MAX: errors.append('total %d bytes over %d' % (total, TOTAL_MAX))
    print('wrote', os.path.relpath(table_path, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
