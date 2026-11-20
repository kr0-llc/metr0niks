"""Render the Foundry landmarks (ASSET-082) and compose art/hardlight/kit/foundry/preview/landmarks-sheet.png.

  blender -b -P art/hardlight/kit/foundry/blender/preview_landmarks.py -- --out <dir>
  python3 art/hardlight/kit/foundry/blender/preview_landmarks.py --compose <dir>

preview.py's unlit role shader and Freestyle ink, one palette per landmark from its recipe (Ink colours of
unity/Assets/Hardlight/Gen/Ink.cs; GovRed #e0283c on the State pieces; the proposed kit amber #ffa940 for slag glow).
Each tile: LOD0, LOD1, LOD2 left to right, a grey 8 m post (the mech's height) for scale. The district shot puts the
landmarks at their FoundryGen positions relative to each other (shrunk gaps), with hall boxes and a spire box.
"""
import json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))

PAL = {   # mass, trim, glow, glass
    'smelter-stack': ('#a8674a', '#d6a75c', '#ffa940', '#3e4258'),
    'cooling-tower': ('#d9d6d0', '#8a93a3', '#ffa940', '#3e4258'),
    'ladle-gantry': ('#a8674a', '#d6a75c', '#ffa940', '#3e4258'),
    'state-booth': ('#8a93a3', '#e0283c', '#e0283c', '#3e4258'),
    'spire-top': ('#8a93a3', '#e0283c', '#e0283c', '#3e4258'),
    'conveyor-bridge': ('#a8674a', '#d6a75c', '#ffa940', '#3e4258'),
}


def render(out):
    import bpy
    sys.path.insert(0, HERE)
    import kit_common as K
    import preview as V
    import build_landmarks as L
    mats = {}
    for pid, (m, t, g, s) in PAL.items():
        V.MASS, V.TRIM, V.GLOW, V.GLASS = m, t, g, s
        mats[pid] = V.material()
    post = bpy.data.materials.new('post'); post.use_nodes = True
    post.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = V.srgb('#6f6f80')

    def mech(x, z, y=0.0):
        import bmesh
        me = bpy.data.meshes.new('mech'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('mech', me); bpy.context.scene.collection.objects.link(ob)
        ob.location = (x, -z, y + 4.0); ob.scale = (2.0, 2.0, 8.0); me.materials.append(post)

    def block(x0, x1, z0, z1, h, col):
        import bmesh
        me = bpy.data.meshes.new('blk'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('blk', me); bpy.context.scene.collection.objects.link(ob)
        ob.location = ((x0 + x1) / 2, -(z0 + z1) / 2, h / 2); ob.scale = (x1 - x0, z1 - z0, h)
        m = bpy.data.materials.new('blk'); m.use_nodes = True
        m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = V.srgb(col)
        me.materials.append(m)

    sc = V.scene_setup((900, 900))
    sc.render.line_thickness = 1.6
    for pid, (fn, meta) in L.LANDMARKS.items():
        K.clear_scene()
        ps = [fn(l) for l in (0, 1, 2)]
        w, d, h = ps[0].w, ps[0].depth, ps[0].h
        gap = max(2.0, 0.25 * w)
        for i, p in enumerate(ps):
            V.place(p, i * (w + gap), 0, mat=mats[pid])
        span = 3 * w + 2 * gap
        mech(-3.0, d / 2)
        size = max(span + 6, h * 1.25, d * 1.4)
        V.camera(sc, (span / 2 - 1.5, -d / 2, h / 2), 400, size * 1.05, yaw=-28, pitch=18 if pid != 'cooling-tower' else 22)
        sc.render.filepath = os.path.join(out, 'lm-%s.png' % pid); bpy.ops.render.render(write_still=True)
        print('tile', pid)
    # district shot: positions from FoundryGen (x, z), gaps pulled in so it fits one frame
    K.clear_scene()
    sc = V.scene_setup((1800, 1000)); sc.render.line_thickness = 1.4
    sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = V.srgb('#4a4f7e')
    get = lambda pid, lod=0: L.LANDMARKS[pid][0](lod)
    # smelter (92-132, 352-392, 28) with its stack at (132, 368)
    block(92, 132, 352, 392, 28, '#a8674a'); V.place(get('smelter-stack'), 132, 0, oz=368, mat=mats['smelter-stack'])
    # two cooling towers (of four), one scaled to D 32, H 44
    V.place(get('cooling-tower'), 218 - 17, 0, oz=350 - 17 - 40, mat=mats['cooling-tower'])
    t2 = V.place(get('cooling-tower'), 260 - 16, 0, oz=330 - 16 + 10, mat=mats['cooling-tower']); t2.scale = (32 / 34, 32 / 34, 44 / 50)
    # the ladle gantry over its apron, a hall behind it
    V.place(get('ladle-gantry'), 150, 0, oz=300, mat=mats['ladle-gantry'])
    block(150, 210, 316, 330, 26, '#3b4f7a')
    # a conveyor bridge, 20 m (5 modules), between two hall walls at deck 16
    block(214, 238, 290, 330, 26, '#3b4f7a'); block(258, 282, 290, 330, 26, '#3b4f7a')
    for i in range(5):
        V.place(get('conveyor-bridge'), 238 + 4 * i, 16, oz=300, mat=mats['conveyor-bridge'])
    # the control spire box (48) with its top, a State booth at its gate
    block(290, 330, 280, 320, 48, '#5a5f8a')
    V.place(get('spire-top'), 305, 48, oz=295, mat=mats['spire-top'])
    V.place(get('state-booth'), 284, 0, oz=272, mat=mats['state-booth'])
    mech(278, 276)
    V.camera(sc, (215, -330, 22), 270, None, yaw=-18, pitch=19)
    sc.camera.data.lens = 30
    sc.render.filepath = os.path.join(out, 'lm-district.png'); bpy.ops.render.render(write_still=True)
    print('district done')


def compose(src):
    from PIL import Image, ImageDraw, ImageFont
    T = json.load(open(os.path.join(REPO, 'art', 'hardlight', 'kit', 'foundry', 'pieces.json')))
    ids = [k for k, v in T.items() if v.get('kind') == 'landmark']
    font = big = ImageFont.load_default()
    for f in ('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',):
        if os.path.exists(f): font = ImageFont.truetype(f, 16); big = ImageFont.truetype(f, 21)
    COLS, TILE, LAB = 3, 600, 50
    W = COLS * TILE
    dist = Image.open(os.path.join(src, 'lm-district.png')); dist = dist.resize((W, W * dist.height // dist.width))
    rows = (len(ids) + COLS - 1) // COLS
    sheet = Image.new('RGB', (W, 44 + dist.height + rows * (TILE + LAB)), (244, 236, 220))
    d = ImageDraw.Draw(sheet)
    d.text((12, 10), 'Foundry landmarks (ASSET-082, review, Blender r1): LOD0, LOD1, LOD2 left to right; grey post = 8 m mech; * pending id', fill=(20, 20, 30), font=big)
    sheet.paste(dist, (0, 44))
    y0 = 44 + dist.height
    for i, pid in enumerate(ids):
        r, c = divmod(i, COLS); x, y = c * TILE, y0 + r * (TILE + LAB)
        sheet.paste(Image.open(os.path.join(src, 'lm-%s.png' % pid)).resize((TILE, TILE)), (x, y))
        t = T[pid]
        d.text((x + 8, y + TILE + 4), pid + (' *' if t.get('pending_id') else ''), fill=(20, 20, 30), font=font)
        d.text((x + 8, y + TILE + 26), '%g x %g, %g high   tri %d / %d / %d' % (t['w'], t['depth'], t['h'], t['tri0'], t['tri1'], t['tri2']), fill=(70, 70, 80), font=font)
    out = os.path.join(REPO, 'art', 'hardlight', 'kit', 'foundry', 'preview', 'landmarks-sheet.png')
    sheet.save(out, optimize=True)
    print('wrote', out, sheet.size)


if __name__ == '__main__':
    if '--compose' in sys.argv:
        compose(sys.argv[sys.argv.index('--compose') + 1])
    else:
        argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
        out = argv[argv.index('--out') + 1] if '--out' in argv else '/tmp/lmprev'
        os.makedirs(out, exist_ok=True)
        render(out)
