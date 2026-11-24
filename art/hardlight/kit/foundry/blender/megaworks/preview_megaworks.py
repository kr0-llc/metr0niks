"""Render the ASSET-106 megaworks pieces and compose art/drafts/ASSET-106/r1/megaworks-sheet.png.

  blender -b -t 4 -P art/hardlight/kit/foundry/blender/megaworks/preview_megaworks.py -- --out <scratch dir>
  python3 art/hardlight/kit/foundry/blender/megaworks/preview_megaworks.py --compose <scratch dir> --sheet art/drafts/ASSET-106/r1/megaworks-sheet.png

Adapted from preview_pipes_r2.py for the megaworks package.
preview.py's unlit role shader and Freestyle ink (read-only, imported). One tile a piece (LOD0, LOD1, LOD2 left to right,
an 8 m mech block in salmon and a 2 m person in grey), then the build module's scene at the gameplay camera (19 m behind
the mech, 12 degrees down, vertical FOV 60 as Unity's camera) and a 3/4 view, day and night (glow on, dark roles).
"""
import json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.dirname(HERE)  # blender/
REPO = os.path.abspath(os.path.join(KIT, '..', '..', '..', '..', '..'))
BUILD = 'build_megaworks'


def _hex_mix(a, b, t):
    a = [int(a[i:i + 2], 16) for i in (1, 3, 5)]; b = [int(b[i:i + 2], 16) for i in (1, 3, 5)]
    return '#%02x%02x%02x' % tuple(round(x + (y - x) * t) for x, y in zip(a, b))


def night(pal):
    m, t, g, s = pal
    return (_hex_mix(m, '#0e1118', 0.4), _hex_mix(t, '#0e1118', 0.32), g, _hex_mix(s, '#0e1118', 0.4))


def render(out):
    import bpy, bmesh
    sys.path.insert(0, HERE); sys.path.insert(0, KIT)
    import kit_common as K
    import preview as V
    R = __import__(BUILD)
    mats = {}

    def mat(pid, dark):
        key = (pid, dark)
        if key not in mats:
            pal = R.PIECES[pid]['pal']
            V.MASS, V.TRIM, V.GLOW, V.GLASS = night(pal) if dark else pal
            mats[key] = V.material()
        return mats[key]

    def flat(col):
        m = bpy.data.materials.new('fig'); m.use_nodes = True
        nt = m.node_tree; nt.nodes.clear()
        o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission')
        e.inputs['Color'].default_value = V.srgb(col); nt.links.new(e.outputs[0], o.inputs[0])
        return m

    class S:
        dark = False

        @staticmethod
        def cube(x0, x1, y0, y1, z0, z1, col):
            me = bpy.data.meshes.new('c'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
            ob = bpy.data.objects.new('c', me); bpy.context.scene.collection.objects.link(ob)
            ob.location = ((x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2); ob.scale = (x1 - x0, z1 - z0, y1 - y0)
            me.materials.append(flat(col))
            return ob

        @staticmethod
        def mech(x, z, face=1):
            col = '#a0705a' if S.dark else '#e8a07e'
            c = S.cube
            for sx in (-1, 1):
                c(x + sx * 0.9 - 0.6, x + sx * 0.9 + 0.6, 0, 3.6, z - 0.7, z + 0.7, col)
                c(x + sx * 2.3 - 0.45, x + sx * 2.3 + 0.45, 3.6, 6.9, z - 0.45, z + 0.45, col)
            c(x - 1.5, x + 1.5, 3.6, 4.6, z - 1.0, z + 1.0, col)
            c(x - 1.8, x + 1.8, 4.6, 7.2, z - 1.4, z + 1.4, col)
            c(x - 0.6, x + 0.6, 7.2, 8.0, z - 0.6, z + 0.6, col)
            c(x - 0.25, x + 0.25, 7.45, 7.75, z + face * 0.6 - 0.04, z + face * 0.6 + 0.08 * face, '#5ef0ff')

        @staticmethod
        def person(x, z):
            col = '#6f6f80'
            for sx in (-1, 1):
                S.cube(x + sx * 0.12 - 0.12, x + sx * 0.12 + 0.12, 0, 0.9, z - 0.12, z + 0.12, col)
            S.cube(x - 0.25, x + 0.25, 0.9, 1.65, z - 0.15, z + 0.15, col)
            S.cube(x - 0.15, x + 0.15, 1.7, 2.0, z - 0.15, z + 0.15, col)

        @staticmethod
        def put(pid, lod, x, y, z, yaw=0.0, sx=1.0):
            p = R.build(pid, lod)
            ob = p.to_object('%s-%d' % (pid, lod))
            ob.location = (x, -z, y); ob.rotation_euler = (0, 0, math.radians(yaw)); ob.scale = (sx, 1, 1)
            ob.data.materials.append(mat(pid, S.dark))
            return ob

    # ---- tiles: every r2 piece, its LODs left to right
    for pid, m in R.PIECES.items():
        K.clear_scene(); S.dark = False
        sc = V.scene_setup((600, 600)); sc.render.line_thickness = 1.3; sc.cycles.samples = 16
        bb = m['box']
        if len(bb) == 2: bb = (bb[0][0], bb[1][0], bb[0][1], bb[1][1], bb[0][2], bb[1][2])   # ((x0, y0, z0), (x1, y1, z1))
        x0, x1, y0, y1, z0, z1 = bb
        w = x1 - x0; gap = max(2.0, 0.25 * w)
        for i, l in enumerate(m['lods']):
            S.put(pid, l, i * (w + gap), 0, 0)
        mx = x0 - 3.5
        S.mech(mx, (z0 + z1) / 2); S.person(mx - 3.2, (z0 + z1) / 2 + 1.0)
        a, b = mx - 4.0, (len(m['lods']) - 1) * (w + gap) + x1
        size = max((b - a) * 1.12, y1 * 1.25, 12.0)
        V.camera(sc, ((a + b) / 2, -(z0 + z1) / 2, max(y1, 8) / 2), 300, size, yaw=-24, pitch=20)
        sc.render.filepath = os.path.join(out, 'tile-%s.png' % pid); bpy.ops.render.render(write_still=True)
        print('tile', pid)

    # ---- the scene, day and night, gameplay camera and 3/4
    for dark in (False, True):
        K.clear_scene(); S.dark = dark
        sc = V.scene_setup((1280, 720)); sc.render.line_thickness = 1.3; sc.cycles.samples = 32
        sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = V.srgb('#151827' if dark else '#9aa3c0')
        shots = R.scene(S)
        tag = 'night' if dark else 'day'
        (gx, gy, gz), gyaw = shots['game']
        cam = V.camera(sc, (gx, -gz, gy), 19, None, yaw=gyaw, pitch=12)
        cam.data.sensor_fit = 'VERTICAL'; cam.data.sensor_height = 24.0; cam.data.lens = 12.0 / math.tan(math.radians(30))   # Unity's FOV 60 is vertical
        sc.render.filepath = os.path.join(out, 'scene-game-%s.png' % tag); bpy.ops.render.render(write_still=True)
        (tx, ty, tz), dist, yaw, pitch = shots['34']
        cam = V.camera(sc, (tx, -tz, ty), dist, None, yaw=yaw, pitch=pitch); cam.data.sensor_fit = 'AUTO'; cam.data.lens = 30
        sc.render.filepath = os.path.join(out, 'scene-34-%s.png' % tag); bpy.ops.render.render(write_still=True)
        print('scene', tag)


def compose(src):
    from PIL import Image, ImageDraw, ImageFont
    sys.path.insert(0, HERE); sys.path.insert(0, KIT)
    import types
    sys.modules.setdefault('bpy', types.ModuleType('bpy'))   # compose runs outside Blender: the build module only needs its tables
    R = __import__(BUILD)
    T = json.load(open(R.TABLE))
    font = big = ImageFont.load_default()
    f = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
    if os.path.exists(f): font = ImageFont.truetype(f, 16); big = ImageFont.truetype(f, 20)
    W, COLS, TILE, LAB = 1800, 3, 600, 52
    shots = [('scene-game-day', 'gameplay camera, day'), ('scene-game-night', 'gameplay camera, night'),
             ('scene-34-day', '3/4, day'), ('scene-34-night', '3/4, night')]
    sw = W // 2; sh = sw * 720 // 1280
    ids = list(R.PIECES.keys())
    rows = (len(ids) + COLS - 1) // COLS
    H = 48 + 2 * (sh + 30) + rows * (TILE + LAB)
    sheet = Image.new('RGB', (W, H), (244, 236, 220)); d = ImageDraw.Draw(sheet)
    d.text((12, 12), R.TITLE + '  (salmon block = 8 m mech, grey = 2 m person; tiles LOD0, LOD1, LOD2 left to right)', fill=(20, 20, 30), font=big)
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
        d.text((x + 8, y + TILE + 4), '%s  (%s)' % (pid, R.PIECES[pid]['truth'][:1]), fill=(20, 20, 30), font=font)
        d.text((x + 8, y + TILE + 26), '%s   tri %s' % (R.PIECES[pid]['size'], tri), fill=(70, 70, 80), font=font)
    out = os.path.abspath(sys.argv[sys.argv.index('--sheet') + 1]) if '--sheet' in sys.argv else os.path.join(os.path.dirname(os.path.abspath(src)), R.SHEET)
    os.makedirs(os.path.dirname(out), exist_ok=True)
    sheet.save(out, optimize=True)
    print('wrote', os.path.relpath(out, REPO), sheet.size)


if __name__ == '__main__':
    if '--compose' in sys.argv:
        compose(os.path.abspath(sys.argv[sys.argv.index('--compose') + 1]))
    else:
        argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
        out = os.path.abspath(argv[argv.index('--out') + 1]) if '--out' in argv else '/tmp/megaworks-renders'
        os.makedirs(out, exist_ok=True)
        render(out)
