"""Render the yard props (P6, ASSET-099), day and night, and compose art/hardlight/kit/foundry/preview/props-sheet.png.

  blender -b -P art/hardlight/kit/foundry/blender/props/preview_props.py -- --out <dir>
  python3 art/hardlight/kit/foundry/blender/props/preview_props.py --compose <dir>

preview.py's unlit role shader and Freestyle ink. Each tile: LOD0 and LOD1 side by side, a 2 m person, and an 8 m mech block
where the prop is tall enough to keep its size readable beside it. The yard shots put an 8 m mech and a 2 m person among the props.
Night turns the glow role up on a dark ground; no real light is cast (the unlit shader).
"""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.abspath(os.path.join(HERE, '..'))
REPO = os.path.abspath(os.path.join(KIT, '..', '..', '..', '..', '..'))
MODES = {   # mass, trim, glow, glass, ground, sky, figure
    'day': ('#5a6a8a', '#a8674a', '#ffa940', '#2a3150', '#cfc7b4', '#f4ecdc', '#6f6f80'),
    'night': ('#2c3558', '#6a4638', '#ffb347', '#0a0d1c', '#232845', '#10132a', '#7d8199'),
}


def render(out):
    import bpy, bmesh
    sys.path.insert(0, KIT); sys.path.insert(0, HERE)
    import kit_common as K
    import preview as V
    import build_props as B

    def mat_for(mode):
        m, t, g, s = MODES[mode][:4]
        V.MASS, V.TRIM, V.GLOW, V.GLASS = m, t, g, s
        return V.material()

    def cube(x0, x1, z0, z1, y0, y1, mat):
        me = bpy.data.meshes.new('c'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('c', me); bpy.context.scene.collection.objects.link(ob)
        ob.location = ((x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2); ob.scale = (x1 - x0, z1 - z0, y1 - y0); me.materials.append(mat)

    def figure(mat, kind, x, z):
        if kind == 'mech':   # 8 m: legs, hips, torso, head
            cube(x - 1.1, x - 0.1, z - 0.6, z + 0.6, 0, 4.0, mat); cube(x + 0.1, x + 1.1, z - 0.6, z + 0.6, 0, 4.0, mat)
            cube(x - 1.4, x + 1.4, z - 1.0, z + 1.0, 4.0, 7.0, mat); cube(x - 0.6, x + 0.6, z - 0.6, z + 0.6, 7.0, 8.0, mat)
        else:                # 2 m person
            cube(x - 0.2, x - 0.02, z - 0.12, z + 0.12, 0, 0.9, mat); cube(x + 0.02, x + 0.2, z - 0.12, z + 0.12, 0, 0.9, mat)
            cube(x - 0.25, x + 0.25, z - 0.15, z + 0.15, 0.9, 1.65, mat); cube(x - 0.13, x + 0.13, z - 0.13, z + 0.13, 1.65, 2.0, mat)

    def ground(mode, w, d, cx=0, cz=0):
        m = bpy.data.materials.new('g'); m.use_nodes = True
        m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = V.srgb(MODES[mode][4])
        m.node_tree.nodes['Principled BSDF'].inputs['Emission Color'].default_value = V.srgb(MODES[mode][4])
        m.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 1.0
        cube(cx - w / 2, cx + w / 2, cz - d / 2, cz + d / 2, -0.3, 0.01, m)

    for mode in MODES:
        mat = mat_for(mode)
        fig = bpy.data.materials.new('fig'); fig.use_nodes = True
        fig.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = V.srgb(MODES[mode][6])
        fig.node_tree.nodes['Principled BSDF'].inputs['Emission Color'].default_value = V.srgb(MODES[mode][6])
        fig.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 0.6
        sc = V.scene_setup((900, 450)); sc.render.line_thickness = 1.5
        sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = V.srgb(MODES[mode][5])
        for pid, m in B.PIECES.items():
            K.clear_scene()
            w, h, d = m['w'], m['h'], m['d']
            gap = max(1.5, 0.3 * w)
            xs = [0.0, w + gap]
            for lod in (0, 1):
                V.place(m['fn'](lod), xs[lod], 0, mat=mat)
            span = xs[1] + w / 2
            x_left = -w / 2
            tall = h >= 5
            if tall: figure(fig, 'mech', x_left - 3.0, 0)
            figure(fig, 'man', x_left - (7.0 if tall else 1.5), d / 2 + 0.5)
            lo = x_left - (7.5 if tall else 2.0); hi = span
            ground(mode, hi - lo + 4, max(d, 6) + 6, (lo + hi) / 2, 0)
            width = hi - lo; mid_x = (lo + hi) / 2
            size = max(width * 1.25, h * 2.4, 6.0)
            V.camera(sc, (mid_x, -d / 2, min(h, 16) * 0.42), 400, size, yaw=-24, pitch=16)
            sc.render.filepath = os.path.join(out, 'tile-%s-%s.png' % (mode, pid)); bpy.ops.render.render(write_still=True)
            print('tile', mode, pid)
        # the yard: tanks in a bund, a tank car, transformer, fans, bottles, sandbags, a mast, the gate over a street, mech + person
        K.clear_scene()
        sc = V.scene_setup((1500, 800)); sc.render.line_thickness = 1.5
        sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = V.srgb(MODES[mode][5])
        G = lambda pid, x, z, rot=0.0, lod=0: V.place(B.PIECES[pid]['fn'](lod), x, 0, oz=z, mat=mat, rotz=rot)
        ground(mode, 100, 56, 4, 6)
        for k in range(5): G('bund-wall', -26 + 8 * k, -16)                      # bund behind the tanks
        for k in range(3): G('bund-wall', -26, -12 + 8 * k, math.pi / 2); G('bund-wall', 10, -12 + 8 * k, math.pi / 2)
        G('tank-farm-tank-12', -17, -4); G('tank-farm-tank-8', -2, -4); G('tank-farm-tank-8', 5, 6)
        G('tank-car', 18, -8); G('tank-car', 36, -8)
        G('transformer', 26, 6); G('fan-unit', 32, 6); G('bottle-rack', 38, 8); G('bottle-rack', 40.5, 8)
        G('sandbags', 8, 14); G('sandbags', -12, 16, 0.3)
        G('yard-mast-20', -30, 8); G('yard-mast-16', 22, 14)
        G('height-gate', 8, 26)                                                 # over a 20 m street (x -2..18)
        figure(fig, 'mech', 14, 17); figure(fig, 'man', 11, 12)
        V.camera(sc, (4, -6, 8), 100, None, yaw=-24, pitch=20)
        sc.camera.data.lens = 32
        sc.render.filepath = os.path.join(out, 'yard-%s.png' % mode); bpy.ops.render.render(write_still=True)
        print('yard', mode)


def compose(src):
    from PIL import Image, ImageDraw, ImageFont
    T = json.load(open(os.path.join(HERE, 'props-pieces.json')))
    font = big = ImageFont.load_default()
    f0 = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
    if os.path.exists(f0): font = ImageFont.truetype(f0, 16); big = ImageFont.truetype(f0, 21)
    COLS, TW, TH, LAB = 3, 700, 350, 46
    W = COLS * TW
    yd = Image.open(os.path.join(src, 'yard-day.png')); yn = Image.open(os.path.join(src, 'yard-night.png'))
    half = W // 2; yd = yd.resize((half, half * yd.height // yd.width)); yn = yn.resize((half, half * yn.height // yn.width))
    ids = list(T)
    rows = (len(ids) + COLS - 1) // COLS
    cell = 2 * TH + LAB
    sheet = Image.new('RGB', (W, 44 + yd.height + rows * cell), (244, 236, 220))
    d = ImageDraw.Draw(sheet)
    d.text((12, 10), 'Foundry yard props (ASSET-099, review, Blender r1): day above night; LOD0 left, LOD1 right; 8 m mech and 2 m person for scale', fill=(20, 20, 30), font=big)
    sheet.paste(yd, (0, 44)); sheet.paste(yn, (half, 44))
    y0 = 44 + yd.height
    for i, pid in enumerate(ids):
        r, c = divmod(i, COLS); x, y = c * TW, y0 + r * cell
        for k, mode in enumerate(('day', 'night')):
            sheet.paste(Image.open(os.path.join(src, 'tile-%s-%s.png' % (mode, pid))).resize((TW, TH)), (x, y + k * TH))
        t = T[pid]
        d.text((x + 8, y + 2 * TH + 2), pid, fill=(20, 20, 30), font=font)
        d.text((x + 8, y + 2 * TH + 23), '%g x %g x %g   tri %d / %d' % (t['w'], t['d'], t['h'], t['tri0'], t['tri1']), fill=(70, 70, 80), font=font)
    out = os.path.join(REPO, 'art', 'hardlight', 'kit', 'foundry', 'preview', 'props-sheet.png')
    os.makedirs(os.path.dirname(out), exist_ok=True)
    sheet.save(out, optimize=True); print('wrote', out, sheet.size)


if __name__ == '__main__':
    if '--compose' in sys.argv:
        compose(sys.argv[sys.argv.index('--compose') + 1])
    else:
        argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
        out = argv[argv.index('--out') + 1] if '--out' in argv else '/tmp/propsprev'
        os.makedirs(out, exist_ok=True)
        render(out)
