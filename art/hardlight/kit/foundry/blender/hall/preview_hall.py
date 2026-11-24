"""Render the ASSET-106 hall package and compose art/drafts/ASSET-106/r1/hall-sheet.png.

  blender -b -t 4 -P art/hardlight/kit/foundry/blender/hall/preview_hall.py -- --out <scratch dir> [--only tiles|scenes]
  python3 art/hardlight/kit/foundry/blender/hall/preview_hall.py --compose <scratch dir>

preview.py's unlit role shader and Freestyle ink (read-only, imported), Cycles CPU at 16 samples. Every piece LOD0, LOD1 and LOD2
as its own 3/4 ortho tile (id, size and triangles on the sheet), then one assembled melt-hall bay (40 m across the trusses, three
16 m bays long, 40 m clear under the trusses): columns, trusses, runways, monitors, a roof-deck cutaway over the first bay, the
portal in the south end, a two-level mezzanine with stair and ladder along the west wall, the overhead ladle crane with a hung
ladle at 18 m (16 m clear under its bottom), an 8 m mech block and a 1.8 m pilot in grey. Views: the gameplay chase camera
(19 m behind the mech, 12 degrees down, FOV 60 vertical) and a 3/4 from outside the south end.
"""
import json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.dirname(HERE)
REPO = os.path.abspath(os.path.join(KIT, '..', '..', '..', '..', '..'))
PAPER = '#f4ecdc'
SHELL = ('#8a6a60', '#d6a75c', '#ffa940', '#2c2f3c')       # mass soot rust (lifted for paper), trim Ochre, glow kit amber, glass gunmetal
CRANE = ('#5c6074', '#d6a75c', '#ffa940', '#2c2f3c')       # crane: gunmetal mass, Ochre steel (trim role)
RECIPE = {'ladle-hung': ('#6a6f84', '#d6a75c', '#ffa940', '#2c2f3c')}
for _k in ('ladle-crane-bridge-s32', 'ladle-crane-bridge-s40', 'ladle-crane-bridge-s48', 'ladle-crane-crab', 'ladle-crane-beam', 'ladle-crane-ropes'):
    RECIPE[_k] = CRANE


HIDE = set(sys.argv[sys.argv.index('--hide') + 1].split(',')) if '--hide' in sys.argv else set()


def render(out, only):
    import bpy, bmesh
    from mathutils import Matrix, Euler
    sys.path.insert(0, HERE); sys.path.insert(0, KIT)
    import kit_common as K
    import preview as V
    import build_hall as B

    mats = {}

    def mat(pid):
        pal = RECIPE.get(pid, SHELL)
        if pal not in mats:
            V.MASS, V.TRIM, V.GLOW, V.GLASS = pal
            mats[pal] = V.material()
        return mats[pal]

    def flat(col):
        m = bpy.data.materials.new('fig'); m.use_nodes = True
        nt = m.node_tree; nt.nodes.clear()
        o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission')
        e.inputs['Color'].default_value = V.srgb(col); nt.links.new(e.outputs[0], o.inputs[0])
        return m

    def cube(x0, x1, y0, y1, z0, z1, m):
        me = bpy.data.meshes.new('c'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('c', me); bpy.context.scene.collection.objects.link(ob)
        ob.location = ((x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2); ob.scale = (x1 - x0, z1 - z0, y1 - y0)
        me.materials.append(m)
        return ob

    def mech(x, z, m):
        for s in (-1, 1):
            cube(x + s * 1.1 - 0.7, x + s * 1.1 + 0.7, 0, 0.6, z - 1.0, z + 1.2, m)
            cube(x + s * 1.1 - 0.5, x + s * 1.1 + 0.5, 0.6, 3.8, z - 0.5, z + 0.5, m)
            cube(x + s * 2.6 - 0.5, x + s * 2.6 + 0.5, 3.4, 6.4, z - 0.5, z + 0.5, m)
        cube(x - 1.6, x + 1.6, 3.6, 4.6, z - 1.0, z + 1.0, m)
        cube(x - 2.1, x + 2.1, 4.6, 7.0, z - 1.4, z + 1.4, m)
        cube(x - 0.8, x + 0.8, 7.0, 8.0, z - 0.6, z + 0.9, m)

    def person(x, z, m):
        for s in (-1, 1):
            cube(x + s * 0.12 - 0.09, x + s * 0.12 + 0.09, 0, 0.9, z - 0.1, z + 0.1, m)
        cube(x - 0.24, x + 0.24, 0.9, 1.55, z - 0.14, z + 0.14, m)
        cube(x - 0.13, x + 0.13, 1.55, 1.8, z - 0.13, z + 0.13, m)

    C4 = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))        # piece (x, y, z) to Blender (x, -z, y)
    C4i = C4.inverted()

    def put(pid, lod, x, y, z, yaw=0.0, roll=0.0, sy=1.0, name=None):
        if pid in HIDE:
            return None
        p = B.PIECES[pid][0](lod)
        ob = p.to_object('%s-%d' % (name or pid, lod)); ob.data.materials.append(mat(pid))
        M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Rotation(roll, 4, 'Z') @ Matrix.Diagonal((1, sy, 1, 1))
        ob.matrix_world = C4 @ M @ C4i
        return ob

    def scene(res, bg=PAPER):
        K.clear_scene()
        sc = V.scene_setup(res); sc.render.line_thickness = 1.3; sc.cycles.samples = 16
        sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = V.srgb(bg)
        return sc

    def shoot(sc, name):
        sc.render.filepath = os.path.join(out, name); bpy.ops.render.render(write_still=True); print('render', name)

    # ---------------------------------------------------------------- tiles
    if only in (None, 'tiles'):
        sc = scene((360, 360))
        yaw, pitch = -28.0, 14.0
        for pid, (fn, meta) in B.PIECES.items():
            for lod in range(len(meta['budget'])):
                K.clear_scene()
                p = put(pid, lod, 0, 0, 0)
                (x0, y0, z0), (x1, y1, z1) = meta['box']
                dx, dy, dz = x1 - x0, y1 - y0, z1 - z0
                cy, sy_ = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
                hor = abs(dx * cy) + abs(dz * sy_)
                ver = dy * math.cos(math.radians(pitch)) + (abs(dx * sy_) + abs(dz * cy)) * math.sin(math.radians(pitch))
                size = max(hor, ver) * 1.12
                tgt = ((x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2)
                V.camera(sc, tgt, 400, size, yaw=yaw, pitch=pitch)
                shoot(sc, 'tile-%s-%d.png' % (pid, lod))

    if only not in (None, 'scenes', 'chase'):
        return

    # ---------------------------------------------------------------- the assembled bay
    S, HS = 40, 20
    YR = B.PIECES['m-truss-s40'][1]['ridge_y']
    ZS = (0, 16, 32, 48)
    TOP = 40.0
    G = RAIL_G = 34

    def hall(sc):
        figs = flat('#5d6070')
        cube(-30, 30, -0.3, 0.0, -14, 62, flat('#cfc7b8'))                                        # floor
        for z in ZS:
            put('m-column-40', 0, -HS, 0, z)
            put('m-column-40', 0, HS, 0, z, yaw=math.pi)
            put('m-truss-s40', 0, 0, TOP, z)
        for z in (8, 24, 40):
            put('m-runway-16', 0, -HS + 3.0, 23.4, z)
            put('m-runway-16', 0, HS - 3.0, 23.4, z, yaw=math.pi)
            put('m-monitor-16', 0, 0, TOP + YR + 0.3, z)
        th = math.atan((YR - 2.4) / 14.0)
        for zc in (2, 6, 10, 14):                                                                  # roof-deck cutaway over the first bay
            for xc in (10, 18):
                ys = TOP + YR + 0.3 - (xc - 6) * math.tan(th)
                put('m-roof-deck-4x8', 0, xc, ys, zc, roll=-th, name='deck')
                put('m-roof-deck-4x8', 0, -xc, ys, zc, roll=th, name='deck')
        put('m-runway-stop', 0, HS - 3.0, 25.8, 1.5)               # an end stop on the +x runway, hazard face along the run
        put('m-portal-16x16', 0, 8, 0, 0.0, yaw=math.pi)                                           # the portal, south end (wall frame, +z out is world -z)
        # two-level mezzanine on the west wall, between z 16 and 48
        for z in (20, 28, 36, 44):
            put('mezz-deck-8', 0, -15, 8, z)
            put('mezz-rail-8', 0, -11.2, 9, z, yaw=math.pi / 2)
        for z in (17, 24, 32, 40, 47):
            put('mezz-leg-8', 0, -12, 0, z)
        for z in (28, 36):
            put('mezz-deck-8', 0, -15, 16, z)
            put('mezz-rail-8', 0, -11.2, 17, z, yaw=math.pi / 2)
        for z in (24, 32, 40):
            put('mezz-leg-8', 0, -12, 8, z)
        put('mezz-stair-8', 0, -15, 0, 12.1, yaw=math.pi)
        put('mezz-ladder-8', 0, -17.5, 0, 15.4, sy=1.12)
        # the overhead ladle crane at z 40: bridge on the rails at y 26, crab at x 6, ropes, beam and the hung ladle (bottom at 12)
        CZ, CX = 40.0, 6.0
        put('ladle-crane-bridge-s40', 0, 0, 26.0, CZ)
        put('ladle-crane-crab', 0, CX, 26.0 + 5.8, CZ)
        pin_y = 12.0 + 6.4
        beam_y = pin_y + 1.9
        rope_top = 26.0 + 5.8 + 1.8
        put('ladle-crane-ropes', 0, CX, rope_top, CZ, sy=rope_top - beam_y)
        put('ladle-crane-beam', 0, CX, beam_y, CZ)
        put('ladle-hung', 0, CX, pin_y, CZ)
        return figs

    def chase(sc, figs, mx, mz):
        mech(mx, mz, figs); person(mx + 6.5, mz - 6.0, figs)
        cam = V.camera(sc, (mx, -mz, 4.0), 30, None)
        pitch = math.radians(12)
        cam.location = (mx, -(mz - 19 * math.cos(pitch)), 6.0 + 19 * math.sin(pitch))      # looks toward +z (into the hall)
        cam.rotation_euler = Euler((math.radians(90 - 12), 0, math.pi))
        cam.data.type = 'PERSP'; cam.data.sensor_fit = 'VERTICAL'; cam.data.sensor_height = 24
        cam.data.lens = 12.0 / math.tan(math.radians(30)); cam.data.clip_end = 1000

    sc = scene((960, 540), '#9aa3bd')
    figs = hall(sc)
    chase(sc, figs, 2.0, 27.0)
    shoot(sc, 'scene-chase.png')

    if only == 'chase': return
    sc = scene((960, 540), '#9aa3bd')
    figs = hall(sc)
    mech(2.0, 27.0, figs); person(8.5, 21.0, figs)
    V.camera(sc, (-2, -30, 22), 400, 118, yaw=146, pitch=24)       # from outside the south-east corner
    shoot(sc, 'scene-34.png')

    sc = scene((960, 540), '#9aa3bd')
    figs = hall(sc)
    mech(2.0, 27.0, figs); person(8.5, 21.0, figs)
    V.camera(sc, (0, -24, 18), 400, 80, yaw=90, pitch=0)       # a side elevation along the nave: columns, runway, crane, mezzanine
    shoot(sc, 'scene-side.png')


def compose(src):
    from PIL import Image, ImageDraw, ImageFont
    T = json.load(open(os.path.join(HERE, 'hall-pieces.json')))
    f = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
    font = big = ImageFont.load_default()
    if os.path.exists(f): font = ImageFont.truetype(f, 14); big = ImageFont.truetype(f, 20)
    W, TILE, LAB, HEAD = 1920, 320, 44, 52
    A = [Image.open(os.path.join(src, n)) for n in ('scene-chase.png', 'scene-34.png', 'scene-side.png')]
    ids = list(T.keys())
    rows = (len(ids) + 1) // 2
    H = HEAD + 540 * 2 + 30 + rows * (TILE + LAB) + 12
    sheet = Image.new('RGB', (W, H), (244, 236, 220)); d = ImageDraw.Draw(sheet)
    d.text((12, 8), 'Foundry hall (ASSET-106 S6, review, Blender r1): 40 m clear under the trusses, 16 m column grid; LOD0 / LOD1 / LOD2 tiles below. Grey: 8 m mech block, 1.8 m pilot.', fill=(20, 20, 30), font=big)
    d.text((12, 32), 'Assembled bay: 40 across (truss s40), 48 long, roof-deck cutaway over the first bay, portal at the south end, mezzanine with stair and ladder on the west wall, ladle crane at z 40.', fill=(60, 60, 75), font=font)
    sheet.paste(A[0], (0, HEAD)); sheet.paste(A[1], (960, HEAD)); sheet.paste(A[2], (0, HEAD + 540))
    d.text((970, HEAD + 560), 'left: gameplay chase camera (19 m behind the mech, 12 deg down, FOV 60 vertical), looking into the hall', fill=(20, 20, 30), font=font)
    d.text((970, HEAD + 584), 'top right: 3/4 from outside the south end (portal)', fill=(20, 20, 30), font=font)
    d.text((970, HEAD + 608), 'bottom left: side elevation along the nave (from the east, the west wall behind)', fill=(20, 20, 30), font=font)
    y0 = HEAD + 540 * 2 + 30
    for i, pid in enumerate(ids):
        r, c = divmod(i, 2)
        x, y = c * 960, y0 + r * (TILE + LAB)
        t = T[pid]
        for lod in range(t['lods']):
            pth = os.path.join(src, 'tile-%s-%d.png' % (pid, lod))
            if os.path.exists(pth):
                sheet.paste(Image.open(pth).resize((TILE, TILE)), (x + lod * TILE, y))
        tri = ' / '.join(str(t['tri%d' % k]) for k in range(t['lods']))
        bud = ' / '.join(str(t['budget%d' % k]) for k in range(t['lods']))
        d.text((x + 6, y + TILE + 2), '%s   %g x %g x %g m (x, y, z)   truth %s' % (pid, t['w'], t['h'], t['depth'], t['truth']), fill=(20, 20, 30), font=font)
        d.text((x + 6, y + TILE + 22), 'tri %s   budget %s' % (tri, bud), fill=(70, 70, 80), font=font)
    out = os.path.join(REPO, 'art', 'drafts', 'ASSET-106', 'r1', 'hall-sheet.png')
    os.makedirs(os.path.dirname(out), exist_ok=True)
    sheet.save(out, optimize=True)
    print('wrote', out, sheet.size)


if __name__ == '__main__':
    if '--compose' in sys.argv:
        compose(sys.argv[sys.argv.index('--compose') + 1])
    else:
        argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
        out = argv[argv.index('--out') + 1] if '--out' in argv else '/tmp/hallprev'
        only = argv[argv.index('--only') + 1] if '--only' in argv else None
        os.makedirs(out, exist_ok=True)
        render(out, only)
