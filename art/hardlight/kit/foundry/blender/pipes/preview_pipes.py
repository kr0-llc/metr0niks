"""Render the giant pipe set (ASSET-095) and compose art/hardlight/kit/foundry/preview/pipes-sheet.png.

  blender -b -P art/hardlight/kit/foundry/blender/pipes/preview_pipes.py -- --out art/drafts/ASSET-095/r1
  python3 art/hardlight/kit/foundry/blender/pipes/preview_pipes.py --compose art/drafts/ASSET-095/r1

preview.py's unlit role shader (atlas value times the role colour, a fixed fake light, magenta back faces) and Freestyle
ink, one palette per piece from its recipe. Each tile: LOD0, LOD1, LOD2 left to right with an 8 m crew mech (salmon) and a
2 m person (grey) for scale. The yard shot: a ground run (end housing, modules on cradles, a bellows, the S-bend rising into
a hall), a rack line and a pipe bridge over a street, at the gameplay camera (19 m behind the mech, 12 degrees down, FOV 60)
and a 3/4 view, day and night (glow on, dark roles).
"""
import json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..', '..'))

RUST, OCHRE, SLATE, STONE, GLASS, AMBER = '#a8674a', '#d6a75c', '#7d8496', '#cfcac2', '#3e4258', '#ffa940'
PAL = {   # mass, trim, glow, glass
    'pipe': (RUST, OCHRE, AMBER, GLASS),
    'cradle': (STONE, SLATE, AMBER, GLASS),
    'housing': (SLATE, OCHRE, AMBER, GLASS),
    'rack': (SLATE, RUST, AMBER, GLASS),
}
KIND = {'giant-pipe': 'pipe', 'giant-pipe-bellows': 'pipe', 'giant-pipe-elbow': 'pipe', 'giant-pipe-elbow-v': 'pipe',
        'pipe-cradle': 'cradle', 'pipe-end-housing': 'housing', 'pipe-rack-2': 'rack', 'pipe-rack-3': 'rack',
        'pipe-bridge': 'rack', 'valve-cluster': 'housing'}


def night(h, k=0.42, tint=(0.85, 0.9, 1.15)):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) for i in (0, 2, 4)]
    return '#%02x%02x%02x' % tuple(min(255, int(v * k * t)) for v, t in zip(c, tint))


def render(out):
    import bpy, bmesh
    sys.path.insert(0, os.path.dirname(HERE)); sys.path.insert(0, HERE)
    import kit_common as K
    import preview as V
    import build_pipes as B

    def mats(dark):
        m = {}
        for kind, (ma, tr, gl, gs) in PAL.items():
            V.MASS, V.TRIM, V.GLOW, V.GLASS = (night(ma), night(tr), gl, night(gs, 0.6)) if dark else (ma, tr, gl, gs)
            m[kind] = V.material()
        return m

    def flat(col, name):
        m = bpy.data.materials.new(name); m.use_nodes = True
        nt = m.node_tree; nt.nodes.clear()
        o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission')
        e.inputs['Color'].default_value = V.srgb(col); nt.links.new(e.outputs[0], o.inputs[0])
        return m

    def cube(x0, x1, y0, y1, z0, z1, mat):
        """An axis box in piece coordinates (x, y up, z)."""
        me = bpy.data.meshes.new('c'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('c', me); bpy.context.scene.collection.objects.link(ob)
        ob.location = ((x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2); ob.scale = (x1 - x0, z1 - z0, y1 - y0)
        me.materials.append(mat)
        return ob

    def mech(x, z, mat, eye, face=1):
        for sx in (-1, 1):
            cube(x + sx * 0.9 - 0.6, x + sx * 0.9 + 0.6, 0, 3.6, z - 0.7, z + 0.7, mat)              # legs
            cube(x + sx * 2.3 - 0.45, x + sx * 2.3 + 0.45, 3.6, 6.9, z - 0.45, z + 0.45, mat)        # arms
        cube(x - 1.5, x + 1.5, 3.6, 4.6, z - 1.0, z + 1.0, mat)                                     # hips
        cube(x - 1.8, x + 1.8, 4.6, 7.2, z - 1.4, z + 1.4, mat)                                     # torso
        cube(x - 0.6, x + 0.6, 7.2, 8.0, z - 0.6, z + 0.6, mat)                                     # head
        cube(x - 0.25, x + 0.25, 7.45, 7.75, z + face * 0.6 - 0.04, z + face * 0.6 + 0.04 + face * 0.04, eye)                                # single eye

    def person(x, z, mat):
        for sx in (-1, 1):
            cube(x + sx * 0.12 - 0.12, x + sx * 0.12 + 0.12, 0, 0.9, z - 0.12, z + 0.12, mat)
        cube(x - 0.25, x + 0.25, 0.9, 1.65, z - 0.15, z + 0.15, mat)
        cube(x - 0.15, x + 0.15, 1.7, 2.0, z - 0.15, z + 0.15, mat)

    def put(pid, lod, x, y, z, mset, rot=(0.0, 0.0, 0.0)):
        p = B.PIECES[pid][0](lod)
        ob = p.to_object('%s-%d' % (pid, lod))
        ob.location = (x, -z, y); ob.rotation_euler = rot
        ob.data.materials.append(mset[KIND[pid]])
        return ob

    day = mats(False)
    salmon, grey, cyan = flat('#e8a07e', 'mech'), flat('#6f6f80', 'person'), flat('#5ef0ff', 'eye')

    # ---- tiles
    sc = V.scene_setup((600, 600)); sc.render.line_thickness = 1.4
    for pid, (fn, meta) in B.PIECES.items():
        K.clear_scene()
        lods = [l for l in range(3) if meta['budget'][l]]
        w, d, h = meta['w'], meta['depth'], meta['h']
        gap = max(2.0, 0.3 * w)
        for i, l in enumerate(lods):
            put(pid, l, i * (w + gap), 0, 0, day)
        mx = -w / 2 - 3.5
        mech(mx, 0, salmon, cyan); person(mx - 3.2, 1.0, grey)
        x0, x1 = mx - 4.0, (len(lods) - 1) * (w + gap) + w / 2
        span = x1 - x0
        size = max(span * 1.12, h * 1.6, 12.0)
        V.camera(sc, ((x0 + x1) / 2, 0, max(h, 8) / 2), 300, size, yaw=-24, pitch=20)
        sc.render.filepath = os.path.join(out, 'tile-%s.png' % pid); bpy.ops.render.render(write_still=True)
        print('tile', pid)

    # ---- the yard, day and night
    for dark in (False, True):
        K.clear_scene()
        ms = mats(dark) if dark else day
        sc = V.scene_setup((1280, 720)); sc.render.line_thickness = 1.3
        sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = V.srgb('#151827' if dark else '#9aa3c0')
        ground = flat('#23263a' if dark else '#6b7083', 'ground'); hall = flat('#1b2236' if dark else '#3b4f7a', 'hall')
        cube(-60, 60, -0.05, 0.0, -40, 50, ground)
        # run A: housing, modules on cradles, bellows, the S-bend into a hall
        put('pipe-end-housing', 0, 36, 0, 0, ms)
        for x, pid in ((28, 'giant-pipe'), (20, 'giant-pipe-bellows'), (12, 'giant-pipe'), (4, 'giant-pipe')):
            put(pid, 0, x, 0, 0, ms)
            if pid == 'giant-pipe': put('pipe-cradle', 0, x, 0, 0, ms)
        put('giant-pipe-elbow-v', 0, -4, 0, 0, ms, rot=(0, 0, math.pi))
        put('giant-pipe', 0, 0, 12, 0, ms, rot=(0, -math.pi / 2, 0))
        put('giant-pipe-elbow-v', 0, -4, 24, 0, ms, rot=(math.pi, 0, 0))
        cube(-32, -8, 0, 24, -12, 12, hall)
        put('valve-cluster', 0, 36, 0, 7.5, ms)
        # a ground run turning the corner (horizontal elbow) toward the camera
        put('giant-pipe', 0, 44, 0, -8, ms); put('pipe-cradle', 0, 44, 0, -8, ms)
        put('giant-pipe-elbow', 0, 52, 0, -8, ms)
        put('giant-pipe', 0, 52, 0, 0, ms, rot=(0, 0, math.pi / 2)); put('pipe-cradle', 0, 52, 0, 0, ms, rot=(0, 0, math.pi / 2))
        # run B: rack line
        for x in (4, 12, 20):
            put('pipe-rack-3', 0, x, 0, -18, ms)
        for x in (28, 36):
            put('pipe-rack-2', 0, x, 0, -18, ms)
        # the pipe bridge over a street (running along z), the mech under it, a person beside
        put('pipe-bridge', 0, 10, 0, 20, ms)
        mech(10, 22, salmon if not dark else flat('#a0705a', 'mechn'), cyan, face=-1)
        person(14, 23, grey)
        # gameplay camera: 19 m behind the mech, 12 degrees down, FOV 60, looking -z
        cam = V.camera(sc, (10, -22, 6.0), 19, None, yaw=0, pitch=12)
        cam.data.lens = 31.2
        tag = 'night' if dark else 'day'
        sc.render.filepath = os.path.join(out, 'yard-game-%s.png' % tag); bpy.ops.render.render(write_still=True)
        cam = V.camera(sc, (18, 6, 7), 100, None, yaw=34, pitch=28)
        cam.data.lens = 30
        sc.render.filepath = os.path.join(out, 'yard-34-%s.png' % tag); bpy.ops.render.render(write_still=True)
        print('yard', tag)


def compose(src):
    from PIL import Image, ImageDraw, ImageFont
    T = json.load(open(os.path.join(HERE, 'pipes-pieces.json')))
    font = big = ImageFont.load_default()
    f = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
    if os.path.exists(f): font = ImageFont.truetype(f, 16); big = ImageFont.truetype(f, 21)
    W, COLS, TILE, LAB = 1800, 3, 600, 52
    shots = [('yard-game-day', 'gameplay camera, day'), ('yard-game-night', 'gameplay camera, night'),
             ('yard-34-day', '3/4, day'), ('yard-34-night', '3/4, night')]
    sw = W // 2; sh = sw * 720 // 1280
    ids = list(T.keys())
    rows = (len(ids) + COLS - 1) // COLS
    H = 48 + 2 * (sh + 30) + rows * (TILE + LAB)
    sheet = Image.new('RGB', (W, H), (244, 236, 220)); d = ImageDraw.Draw(sheet)
    d.text((12, 12), 'ASSET-095 giant pipes and racks (review, Blender r1): salmon block = 8 m mech, grey = 2 m person; tiles LOD0, LOD1, LOD2 left to right; * pending id',
           fill=(20, 20, 30), font=big)
    for i, (name, lab) in enumerate(shots):
        r, c = divmod(i, 2); x, y = c * sw, 48 + r * (sh + 30)
        sheet.paste(Image.open(os.path.join(src, name + '.png')).resize((sw, sh)), (x, y))
        d.text((x + 8, y + sh + 5), lab, fill=(20, 20, 30), font=font)
    y0 = 48 + 2 * (sh + 30)
    for i, pid in enumerate(ids):
        r, c = divmod(i, COLS); x, y = c * TILE, y0 + r * (TILE + LAB)
        sheet.paste(Image.open(os.path.join(src, 'tile-%s.png' % pid)).resize((TILE, TILE)), (x, y))
        t = T[pid]
        tri = ' / '.join(str(t['tri%d' % l]) for l in range(3) if 'tri%d' % l in t)
        d.text((x + 8, y + TILE + 4), '%s%s  (%s)' % (pid, ' *' if t.get('pending_id') else '', t['truth']), fill=(20, 20, 30), font=font)
        d.text((x + 8, y + TILE + 26), '%g x %g, %g high   tri %s' % (t['w'], t['depth'], t['h'], tri), fill=(70, 70, 80), font=font)
    out = os.path.join(REPO, 'art', 'hardlight', 'kit', 'foundry', 'preview', 'pipes-sheet.png')
    sheet.save(out, optimize=True)
    print('wrote', out, sheet.size)


if __name__ == '__main__':
    if '--compose' in sys.argv:
        compose(sys.argv[sys.argv.index('--compose') + 1])
    else:
        argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
        out = argv[argv.index('--out') + 1] if '--out' in argv else os.path.join(REPO, 'art', 'drafts', 'ASSET-095', 'r1')
        out = os.path.abspath(out)
        os.makedirs(out, exist_ok=True)
        render(out)
