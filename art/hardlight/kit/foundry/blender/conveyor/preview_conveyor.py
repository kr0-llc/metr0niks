"""Render the Foundry conveyor set (ASSET-096) and compose its preview sheet.

  blender -b -P art/hardlight/kit/foundry/blender/conveyor/preview_conveyor.py -- --out <dir>
  python3 art/hardlight/kit/foundry/blender/conveyor/preview_conveyor.py --compose <dir>

Uses preview.py's unlit role shader and Freestyle ink (Cycles CPU). Foundry recipe: Rust mass, Ochre trim, kit amber glow,
Vault glass (as conveyor-bridge, ASSET-085). Each tile: LOD0, LOD1, LOD2 left to right, an 8 m mech (blocky stand-in) and a
2 m person for scale. The yard shot: a transfer tower, a level gallery run on two 16 m trestles into a hall, a sloped run on
a 12 m trestle down to a hopper, a 4 m stair on a dock; at the gameplay camera (19 m behind the mech, 12 degrees down,
FOV 60) and a 3/4 view, day and night (night: dark masses, glow on).
Writes art/hardlight/kit/foundry/preview/conveyor-sheet.png and a copy in art/drafts/ASSET-096/r1/conveyor-sheet.png.
"""
import json, math, os, shutil, sys

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.dirname(HERE)
REPO = os.path.abspath(os.path.join(KIT, '..', '..', '..', '..', '..'))
DAY = ('#a8674a', '#d6a75c', '#ffa940', '#3e4258')
NIGHT = ('#6e4a46', '#97805f', '#ffa940', '#14162a')
FIG_DAY, FIG_NIGHT = ('#6f6f80', '#ff4f9a'), ('#3a3a4a', '#ff4f9a')


def render(out):
    import bpy, bmesh
    sys.argv = [a for a in sys.argv if a != '--out']                  # preview.py reads its own --out at import
    sys.path.insert(0, KIT); sys.path.insert(0, HERE)
    import kit_common as K
    import preview as V
    import build_conveyor as C

    def mat_for(pal):
        V.MASS, V.TRIM, V.GLOW, V.GLASS = pal
        return V.material()

    def flat(col):
        m = bpy.data.materials.new('flat'); m.use_nodes = True
        nt = m.node_tree; nt.nodes.clear()
        o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission')
        e.inputs['Color'].default_value = V.srgb(col); nt.links.new(e.outputs[0], o.inputs[0])
        return m

    def cube(x0, x1, y0, y1, z0, z1, m):
        """An axis box in piece space (x, y up, z)."""
        me = bpy.data.meshes.new('c'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('c', me); bpy.context.scene.collection.objects.link(ob)
        ob.location = ((x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2); ob.scale = (x1 - x0, z1 - z0, y1 - y0)
        me.materials.append(m)
        return ob

    def mech(x, z, figs):
        """A blocky 8 m mech stand-in: two legs, hips, torso, one crew-pink lens."""
        body, lens = figs
        for dx in (-1.0, 0.4):
            cube(x + dx, x + dx + 0.6 * 1.0, 0, 3.6, z - 0.5, z + 0.5, body)
        cube(x - 1.3, x + 1.3, 3.4, 4.2, z - 0.8, z + 0.8, body)
        cube(x - 1.6, x + 1.6, 4.2, 7.0, z - 1.2, z + 1.2, body)
        cube(x - 0.7, x + 0.7, 7.0, 8.0, z - 0.8, z + 0.8, body)
        cube(x - 0.25, x + 0.25, 7.3, 7.7, z + 0.8, z + 0.9, lens)
        for dx in (-2.2, 1.6):
            cube(x + dx, x + dx + 0.6, 3.6, 6.6, z - 0.4, z + 0.4, body)

    def person(x, z, figs, y=0.0):
        body = figs[0]
        cube(x - 0.25, x + 0.25, y, y + 1.65, z - 0.15, z + 0.15, body)
        cube(x - 0.14, x + 0.14, y + 1.68, y + 2.0, z - 0.14, z + 0.14, body)

    tiles = {'conveyor-gallery': (-8, 20), 'conveyor-trestle': (-20, 16), 'transfer-tower': (-28, 18), 'conveyor-stair': (-30, 24), 'hopper': (-28, 18)}
    sc = V.scene_setup((960, 760)); sc.cycles.samples = 8; sc.render.line_thickness = 1.5
    mday = mat_for(DAY); figd = (flat(FIG_DAY[0]), flat(FIG_DAY[1]))
    for pid, (fn, budget, meta) in C.PIECES.items():
        K.clear_scene()
        ps = [fn(l) for l in (0, 1, 2) if budget[l]]
        w, d, h = ps[0].w, ps[0].depth, ps[0].h
        gap = max(2.0, 0.3 * w)
        for i, p in enumerate(ps):
            V.place(p, i * (w + gap), 0, mat=mday)
        span = len(ps) * w + (len(ps) - 1) * gap
        mech(-3.5, d / 2, figd); person(-6.2, d / 2, figd)
        if pid == 'conveyor-gallery':
            person(1.2, 3.0, figd, y=0.6)                       # on the inner walkway
        if pid == 'conveyor-stair':
            person(5.5, 1.0, figd, y=4.0)
        yaw, pitch = tiles[pid]
        size = max(span + 10, h * 1.35, 12)
        V.camera(sc, (span / 2 - 3.5, -d / 2, max(h, 8) / 2), 300, size, yaw=yaw, pitch=pitch)
        sc.render.filepath = os.path.join(out, 'tile-%s.png' % pid); bpy.ops.render.render(write_still=True)
        print('tile', pid)

    def yard(pal, figs, bg):
        K.clear_scene()
        m = mat_for(pal)
        sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = V.srgb(bg)
        get = lambda pid, lod=0: C.PIECES[pid][0](lod)
        hall = flat('#3b4f7a' if bg != '#1c1e33' else '#1d2438')
        ground = flat('#8a8478' if bg != '#1c1e33' else '#3a3a4c')
        cube(-60, 90, -0.05, 0, -40, 60, ground)
        V.place(get('transfer-tower'), 0, 0, oz=0, mat=m)
        # level run from the x 10 face at y 16, z 3..7, 7 modules to a hall at x 38
        for i in range(7):
            V.place(get('conveyor-gallery'), 10 + 4 * i, 16, oz=3, mat=m)
        for x in (19, 29):
            V.place(get('conveyor-trestle'), x, 0, oz=2, mat=m)
        cube(38, 60, 0, 26, -6, 16, hall)
        # sloped run: from a hopper top (x -24, y 8) up to the x 0 face (y 16), six modules, a 12 m trestle under it
        V.place(get('hopper'), -30, 0, oz=2, mat=m)
        a = math.atan2(8, 24); L = math.hypot(8, 24); n = 6
        for i in range(n):
            x = -24 + i * (L / n) * math.cos(a); y = 8 + i * (L / n) * math.sin(a)
            ob = V.place(get('conveyor-gallery'), x, y, oz=3, mat=m)
            ob.rotation_euler = (0, -a, 0); ob.scale = (L / n / 4, 1, 1)
        t = V.place(get('conveyor-trestle'), -13, 0, oz=2, mat=m); t.scale = (1, 1, 11.4 / 16)
        # a dock with the 4 m stair
        cube(14, 22, 0, 4, 18, 26, hall)
        V.place(get('conveyor-stair'), 8, 0, oz=21, mat=m)
        mech(6, 30, figs); person(9.5, 22.5, figs); person(3.0, 12.5, figs)
        return m

    for tag, pal, figs, bg in (('day', DAY, figd, '#f4ecdc'), ('night', NIGHT, (flat(FIG_NIGHT[0]), flat(FIG_NIGHT[1])), '#1c1e33')):
        sc.render.resolution_x, sc.render.resolution_y = 1280, 720
        yard(pal, figs, bg)
        cam = V.camera(sc, (6, -30, 6.0), 19.5, None, yaw=8, pitch=12)        # behind the mech, looking at the tower
        cam.data.sensor_fit = 'HORIZONTAL'; cam.data.lens = 18 / math.tan(math.radians(30))
        sc.render.filepath = os.path.join(out, 'yard-%s-play.png' % tag); bpy.ops.render.render(write_still=True)
        cam = V.camera(sc, (8, -8, 10), 110, None, yaw=-38, pitch=20); cam.data.lens = 32
        sc.render.filepath = os.path.join(out, 'yard-%s-34.png' % tag); bpy.ops.render.render(write_still=True)
        print('yard', tag)


def compose(src):
    from PIL import Image, ImageDraw, ImageFont
    T = json.load(open(os.path.join(HERE, 'conveyor-pieces.json')))
    font = big = ImageFont.load_default()
    f = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
    if os.path.exists(f): font = ImageFont.truetype(f, 16); big = ImageFont.truetype(f, 20)
    W = 1920; HALF = W // 2
    yard = {k: Image.open(os.path.join(src, 'yard-%s.png' % k)).resize((HALF, HALF * 9 // 16)) for k in ('day-play', 'night-play', 'day-34', 'night-34')}
    YH = HALF * 9 // 16
    ids = list(T.keys())
    order = ['transfer-tower', 'conveyor-gallery', 'conveyor-trestle', 'hopper', 'conveyor-stair']
    ids = [i for i in order if i in ids]
    COLS = 3; TW = W // COLS; TH = TW * 760 // 960; LAB = 50
    rows = (len(ids) + COLS - 1) // COLS
    sheet = Image.new('RGB', (W, 44 + 2 * (YH + 30) + rows * (TH + LAB)), (244, 236, 220))
    d = ImageDraw.Draw(sheet)
    d.text((12, 10), 'Foundry conveyor set (ASSET-096, review, Blender r1): gameplay camera left, 3/4 right, day and night; tiles LOD0, LOD1, LOD2; 8 m mech, 2 m person', fill=(20, 20, 30), font=big)
    y = 44
    for row in (('day-play', 'day-34'), ('night-play', 'night-34')):
        for c, k in enumerate(row):
            sheet.paste(yard[k], (c * HALF, y))
            d.text((c * HALF + 8, y + YH + 4), k.replace('-play', ': gameplay camera (19 m back, 12 deg down, FOV 60)').replace('-34', ': 3/4 view'), fill=(20, 20, 30), font=font)
        y += YH + 30
    for i, pid in enumerate(ids):
        r, c = divmod(i, COLS); x, yy = c * TW, y + r * (TH + LAB)
        sheet.paste(Image.open(os.path.join(src, 'tile-%s.png' % pid)).resize((TW, TH)), (x, yy))
        t = T[pid]
        d.text((x + 8, yy + TH + 4), pid, fill=(20, 20, 30), font=font)
        tri = ' / '.join(str(t['tri%d' % l]) for l in (0, 1, 2) if 'tri%d' % l in t)
        d.text((x + 8, yy + TH + 26), '%g x %g, %g high   tri %s' % (t['w'], t['depth'], t['h'], tri), fill=(70, 70, 80), font=font)
    outp = os.path.join(os.path.dirname(KIT), 'preview', 'conveyor-sheet.png')
    sheet.save(outp, optimize=True)
    dr = os.path.join(REPO, 'art', 'drafts', 'ASSET-096', 'r1'); os.makedirs(dr, exist_ok=True)
    shutil.copyfile(outp, os.path.join(dr, 'conveyor-sheet.png'))
    print('wrote', outp, sheet.size)


if __name__ == '__main__':
    if '--compose' in sys.argv:
        compose(sys.argv[sys.argv.index('--compose') + 1])
    else:
        argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
        out = os.path.abspath(argv[argv.index('--out') + 1]) if '--out' in argv else '/tmp/convprev'
        os.makedirs(out, exist_ok=True)
        render(out)
