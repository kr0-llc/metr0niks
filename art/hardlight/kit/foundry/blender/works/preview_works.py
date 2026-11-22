"""Render the State war-machine works (ASSET-098) and compose art/hardlight/kit/foundry/preview/works-sheet.png.

  blender -b -P art/hardlight/kit/foundry/blender/works/preview_works.py -- --out <dir>
  python3 art/hardlight/kit/foundry/blender/works/preview_works.py --compose <dir>

preview.py's unlit role shader and Freestyle ink. One palette per recipe (works-pieces.json): the machine, limbs and
plates Slate-gunmetal mass, GovRed trim and glow, dark gunmetal glass; the equipment Slate mass, Ochre trim, GovRed or
Sodium glow. Day on paper; night darkens every role but glow on a night sky. Each tile: LOD0, LOD1, LOD2 left to right,
an 8 m mech and a 2 m person (grey) for scale. Two scenes: the works laid out (line with the three stages, the test
stand with the finished machine, the lying machine on three wagons, the parts yard) and the parts yard from the
gameplay chase camera (19 m back, 12 degrees down, FOV 60) behind the mech. Writes renders to --out and a copy of the
sheet to art/drafts/ASSET-098/r1/.
"""
import json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..', '..'))
BLENDER_DIR = os.path.dirname(HERE)

STATE = ('#6b7186', '#e0283c', '#ff3b4e', '#2e3242')      # mass, trim, glow, glass
EQUIP_RED = ('#8a93a3', '#d6a75c', '#ff3b4e', '#2e3242')
EQUIP_SODIUM = ('#8a93a3', '#d6a75c', '#ffa940', '#2e3242')
PAL = {'war-machine-finished': STATE, 'war-machine-lying': STATE, 'war-machine-stage-1': STATE, 'war-machine-stage-2': STATE,
       'war-machine-stage-3': STATE, 'limb-cradle-thigh': STATE, 'limb-cradle-shin': STATE, 'limb-cradle-forearm': STATE,
       'plate-rack': STATE, 'test-stand': EQUIP_RED, 'line-module': EQUIP_SODIUM, 'well-wagon': EQUIP_RED}
NIGHT_K = 0.55
SKY = {'day': '#f4ecdc', 'night': '#151a30'}
SCENE_SKY = {'day': '#8f95b8', 'night': '#151a30'}


def dim(h, k):
    h = h.lstrip('#'); return '#' + ''.join('%02x' % int(int(h[i:i + 2], 16) * k) for i in (0, 2, 4))


def render(out):
    import bpy, bmesh
    sys.path.insert(0, BLENDER_DIR); sys.path.insert(0, HERE)
    import kit_common as K
    import preview as V
    import build_works as B

    mats = {}
    for mode in ('day', 'night'):
        for pal in set(PAL.values()):
            m, t, g, s = pal
            k = 1.0 if mode == 'day' else NIGHT_K
            V.MASS, V.TRIM, V.GLOW, V.GLASS = dim(m, k), dim(t, k), g, dim(s, k)
            mats[(mode, pal)] = V.material()

    def flat(name, col):
        m = bpy.data.materials.new(name); m.use_nodes = True
        nt = m.node_tree; nt.nodes.clear()
        o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission')
        e.inputs['Color'].default_value = V.srgb(col); nt.links.new(e.outputs[0], o.inputs[0])
        return m
    fig = {'day': flat('fig-day', '#77778a'), 'night': flat('fig-night', '#3a3c4e')}
    ground = {'day': flat('gr-day', '#b9b2a4'), 'night': flat('gr-night', '#23283d')}

    def cube(x0, x1, y0, y1, z0, z1, mat):
        """A box in piece coords (x, y up, z) as Blender (x, -z, y)."""
        me = bpy.data.meshes.new('c'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('c', me); bpy.context.scene.collection.objects.link(ob)
        ob.location = ((x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2); ob.scale = (x1 - x0, z1 - z0, y1 - y0)
        me.materials.append(mat)

    def mech(x, z, mode, y=0.0):
        """An 8 m blocky mech (legs, hips, body, head, arms), centred on (x, z), facing -z."""
        m = fig[mode]
        for s in (-1, 1):
            cube(x + s * 1.1 - 0.5, x + s * 1.1 + 0.5, y, y + 3.4, z - 0.6, z + 0.6, m)          # legs
            cube(x + s * 2.4 - 0.45, x + s * 2.4 + 0.45, y + 3.2, y + 6.4, z - 0.5, z + 0.5, m)  # arms
        cube(x - 1.8, x + 1.8, y + 3.4, y + 4.2, z - 0.8, z + 0.8, m)                           # hips
        cube(x - 1.9, x + 1.9, y + 4.2, y + 7.2, z - 1.2, z + 1.2, m)                           # body
        cube(x - 0.6, x + 0.6, y + 7.2, y + 8.0, z - 0.6, z + 0.6, m)                           # head

    def person(x, z, mode, y=0.0):
        m = fig[mode]
        cube(x - 0.25, x + 0.25, y, y + 1.7, z - 0.15, z + 0.15, m)
        cube(x - 0.13, x + 0.13, y + 1.72, y + 2.0, z - 0.13, z + 0.13, m)

    def put(pid, lod, x, y, z, mode, rotz=0.0):
        p = B.PIECES[pid][0](lod)
        ob = V.place(p, x, y, oz=z, mat=mats[(mode, PAL[pid])], rotz=rotz)
        return p, ob

    def sky(sc, mode, scene=False):
        sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = V.srgb((SCENE_SKY if scene else SKY)[mode])
        ls = sc.view_layers[0].freestyle_settings.linesets[0]
        ls.linestyle.color = (0.04, 0.04, 0.07) if mode == 'day' else (0.01, 0.01, 0.02)

    # ---- tiles
    for pid in B.PIECES:
        for mode in ('day', 'night'):
            K.clear_scene()
            sc = V.scene_setup((1080, 640)); sc.render.line_thickness = 1.4
            sky(sc, mode)
            ps = [B.PIECES[pid][0](l) for l in (0, 1, 2)]
            w, d, h = ps[0].w, ps[0].depth, ps[0].h
            gap = max(3.0, 0.18 * w)
            for i in range(3): put(pid, i, i * (w + gap), 0, 0, mode)
            span = 3 * w + 2 * gap
            mech(-5.0, d * 0.6, mode); person(-9.0, d * 0.6, mode)
            size = max(span + 14, h * 2.0)
            V.camera(sc, (span / 2 - 6, -d / 2, h / 2), 600, size * 1.02, yaw=-24, pitch=16)
            sc.render.filepath = os.path.join(out, 'w-%s-%s.png' % (pid, mode)); bpy.ops.render.render(write_still=True)
            print('tile', pid, mode)

    # ---- scenes
    for mode in ('day', 'night'):
        K.clear_scene()
        sc = V.scene_setup((1600, 900)); sc.render.line_thickness = 1.2
        sky(sc, mode, scene=True)
        cube(-20, 190, -0.05, 0, -10, 120, ground[mode])
        # the line: six modules, the three stages at stations x 16, 48, 80, each turned to face down the line (+x)
        for i in range(6): put('line-module', 0, 16 * i, 0, 0, mode)
        for st, sx in ((1, 16), (2, 48), (3, 80)):
            put('war-machine-stage-%d' % st, 0, sx - 10, 0.4, 35, mode, rotz=math.radians(90))
        # the test stand, the finished machine clamped at its open front
        put('test-stand', 0, 120, 0, 0, mode)
        put('war-machine-finished', 0, 120 + 10 - 21, 0, 18.6, mode)
        # the lying machine on three well wagons
        for i in range(3): put('well-wagon', 0, 26 * i, 0, 72, mode)
        put('war-machine-lying', 0, 8, 1.4, 74 - 21, mode)
        # the parts yard: limbs on cradles and plate racks
        put('limb-cradle-thigh', 0, 100, 0, 80, mode); put('limb-cradle-shin', 0, 118, 0, 80, mode)
        put('limb-cradle-forearm', 0, 134, 0, 80, mode)
        for i in range(3): put('plate-rack', 0, 100 + 10 * i, 0, 94, mode)
        mech(146, 92, mode); person(142, 96, mode); person(97, 92, mode)
        V.camera(sc, (88, -50, 18), 230, None, yaw=-32, pitch=24)
        sc.camera.data.lens = 24; sc.camera.data.clip_end = 2000
        sc.render.filepath = os.path.join(out, 'scene-works-%s.png' % mode); bpy.ops.render.render(write_still=True)
        # gameplay chase camera behind the mech in the parts yard: 19 m back, 12 degrees down, FOV 60 (vertical)
        K.clear_scene()
        sc = V.scene_setup((1600, 900)); sc.render.line_thickness = 1.6
        sky(sc, mode, scene=True)
        cube(60, 200, -0.05, 0, 40, 160, ground[mode])
        put('limb-cradle-thigh', 0, 104, 0, 92, mode); put('limb-cradle-shin', 0, 124, 0, 98, mode)
        put('limb-cradle-forearm', 0, 112, 0, 108, mode)
        for i in range(3): put('plate-rack', 0, 92 + 10 * i, 0, 112, mode)
        put('test-stand', 0, 104, 0, 60, mode); put('war-machine-finished', 0, 104 + 10 - 21, 0, 78.6 - 60 + 60, mode)
        for i in range(2): put('well-wagon', 0, 132 + 26 * i, 0, 124, mode)
        mx, mz = 118, 140
        mech(mx, mz, mode); person(mx - 6, mz - 6, mode)
        cam = V.camera(sc, (mx, -(mz - 30), 6.0), 1, None)
        pitch = math.radians(12)
        cam.location = (mx, -(mz + 19 * math.cos(pitch)), 4.0 + 19 * math.sin(pitch) + 2.0)
        from mathutils import Euler
        cam.rotation_euler = Euler((math.radians(90 - 12), 0, 0), 'XYZ')
        cam.data.sensor_fit = 'VERTICAL'; cam.data.angle = math.radians(60); cam.data.clip_end = 2000
        sc.render.filepath = os.path.join(out, 'scene-yard-%s.png' % mode); bpy.ops.render.render(write_still=True)
        print('scenes', mode)


def compose(src):
    from PIL import Image, ImageDraw, ImageFont
    T = json.load(open(os.path.join(HERE, 'works-pieces.json')))
    font = big = ImageFont.load_default()
    f = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
    if os.path.exists(f): font = ImageFont.truetype(f, 17); big = ImageFont.truetype(f, 24)
    PAPER = (244, 236, 220)
    TW, TH, LAB, COLS = 720, 427, 52, 2          # one piece = day + night side by side; two pieces a row
    W = COLS * 2 * TW
    sw = W // 2
    scenes = [Image.open(os.path.join(src, 'scene-%s-%s.png' % (k, m))).resize((sw, sw * 9 // 16)) for k in ('works', 'yard') for m in ('day', 'night')]
    ids = list(T)
    rows = (len(ids) + COLS - 1) // COLS
    H = 50 + 2 * (scenes[0].height + 30) + rows * (TH + LAB)
    sheet = Image.new('RGB', (W, H), PAPER)
    d = ImageDraw.Draw(sheet)
    d.text((14, 12), 'ASSET-098 State war-machine works (review, Blender r1, 0 CU). Unnamed State dressing pending kr0. Day and night; LOD0, LOD1, LOD2 left to right; grey = 8 m mech and 2 m person.', fill=(20, 20, 30), font=big)
    y = 50
    labels = ('the works laid out, day', 'night', 'parts yard, gameplay chase camera, day', 'night')
    for i, im in enumerate(scenes):
        x = (i % 2) * sw
        if i == 2: y += scenes[0].height + 30
        sheet.paste(im, (x, y)); d.text((x + 10, y + im.height + 4), labels[i], fill=(20, 20, 30), font=font)
    y0 = y + scenes[0].height + 30
    for i, pid in enumerate(ids):
        r, c = divmod(i, COLS)
        x, y = c * 2 * TW, y0 + r * (TH + LAB)
        for k, mode in enumerate(('day', 'night')):
            sheet.paste(Image.open(os.path.join(src, 'w-%s-%s.png' % (pid, mode))).resize((TW, TH)), (x + k * TW, y))
        t = T[pid]
        d.text((x + 10, y + TH + 4), '%s  (%s)' % (pid, 'S, in play' if t['truth'] == 'S' else 'view only'), fill=(20, 20, 30), font=font)
        d.text((x + 10, y + TH + 26), '%g x %g, %g high   tri %d / %d / %d  (budget %d / %d / %d)' % (
            t['w'], t['depth'], t['h'], t['tri0'], t['tri1'], t['tri2'], t['budget0'], t['budget1'], t['budget2']), fill=(70, 70, 80), font=font)
    outs = [os.path.join(REPO, 'art', 'hardlight', 'kit', 'foundry', 'preview', 'works-sheet.png'),
            os.path.join(REPO, 'art', 'drafts', 'ASSET-098', 'r1', 'works-sheet.png')]
    for o in outs:
        os.makedirs(os.path.dirname(o), exist_ok=True); sheet.save(o, optimize=True)
        print('wrote', o, sheet.size)


if __name__ == '__main__':
    if '--compose' in sys.argv:
        compose(sys.argv[sys.argv.index('--compose') + 1])
    else:
        argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
        out = argv[argv.index('--out') + 1] if '--out' in argv else '/tmp/worksprev'
        os.makedirs(out, exist_ok=True)
        render(out)
