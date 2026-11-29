"""Render the ducts package (ASSET-106 PE, ASSET-105 WP-C) and compose art/drafts/ASSET-106/r1/ducts-sheet.png.

  blender -b -t 4 -P art/hardlight/kit/foundry/blender/ducts/preview_ducts.py -- --out <scratch dir>
  python3 art/hardlight/kit/foundry/blender/ducts/preview_ducts.py --compose <scratch dir> [--sheet art/drafts/ASSET-106/r1/ducts-sheet.png]

preview.py's unlit role shader and Freestyle ink (read-only, imported). One tile a piece (LOD0, LOD1, LOD2 left to right, an 8 m mech block
in salmon and a 1.8 m pilot in grey), then one assembled hall bay (duct walls stacked and side by side, wall duct stacks and header, pipe
bundles, a fume hood over an eaf stand-in with a riser, a floor run of fume duct with an elbow) at the gameplay camera (19 m behind the
mech, 12 degrees down, vertical FOV 60) and a 3/4 view, day and night.
"""
import json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.dirname(HERE)
REPO = os.path.abspath(os.path.join(KIT, '..', '..', '..', '..', '..'))
DEFAULT_SHEET = os.path.join(REPO, 'art', 'drafts', 'ASSET-106', 'r1', 'ducts-sheet.png')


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
    R = __import__('build_ducts')
    mats = {}

    def mat(dark):
        if dark not in mats:
            V.MASS, V.TRIM, V.GLOW, V.GLASS = night(R.PAL) if dark else R.PAL
            mats[dark] = V.material()
        return mats[dark]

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
        def mech(x, z, face=-1):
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
                S.cube(x + sx * 0.12 - 0.11, x + sx * 0.12 + 0.11, 0, 0.85, z - 0.11, z + 0.11, col)
            S.cube(x - 0.24, x + 0.24, 0.85, 1.5, z - 0.14, z + 0.14, col)
            S.cube(x - 0.14, x + 0.14, 1.55, 1.8, z - 0.14, z + 0.14, col)

        @staticmethod
        def put(pid, lod, x, y, z, yaw=0.0):
            p = R.build(pid, lod)
            ob = p.to_object('%s-%d' % (pid, lod))
            ob.location = (x, -z, y); ob.rotation_euler = (0, 0, math.radians(yaw))
            ob.data.materials.append(mat(S.dark))
            return ob

    # ---- tiles
    for pid, m in R.REG.items():
        K.clear_scene(); S.dark = False
        sc = V.scene_setup((600, 600)); sc.render.line_thickness = 1.3; sc.cycles.samples = 16
        x0, x1, y0, y1, z0, z1 = m['box']
        w = x1 - x0; gap = max(2.0, 0.25 * w)
        wall = m['frame'] == 'wall'
        nl = len(m['lods'])
        if wall:
            S.cube(-1, nl * (w + gap) + 1, -1, y1 + 1, -0.6, -0.02, '#4b3a3a' if not S.dark else '#241a1a')
        for i, l in enumerate(m['lods']):
            S.put(pid, l, i * (w + gap) - x0, 0, 0)
        S.cube(-6, nl * (w + gap) + 2, -0.05, 0.0, -8, 12, '#6b7083')
        mx = -3.5 - (0 if wall else w / 2)
        zz = (z0 + z1) / 2 if not wall else z1 + 3
        S.mech(mx, zz); S.person(mx - 3.2, zz + 1.0)
        a, b = mx - 4.0, (nl - 1) * (w + gap) + w
        size = max((b - a) * 1.12, y1 * 1.25, 12.0)
        V.camera(sc, ((a + b) / 2, -zz / 2 if wall else -(z0 + z1) / 2, max(y1, 8) / 2), 300, size, yaw=-24, pitch=20 if not wall else 16)
        sc.render.filepath = os.path.join(out, 'tile-%s.png' % pid); bpy.ops.render.render(write_still=True)
        print('tile', pid)

    # ---- the assembled hall bay, day and night
    def scene():
        d = S.dark
        S.cube(-12, 48, -0.05, 0.0, -1.0, 44, '#23263a' if d else '#6b7083')                      # floor
        S.cube(-2, 34, 0, 34, -1.0, -0.02, '#3a2220' if d else '#7a5248')                          # hall back wall (soot cladding)
        S.put('duct-wall-8', 0, 0, 0, 0); S.put('duct-wall-8', 0, 0, 16, 0); S.put('duct-wall-8', 0, 8, 0, 0)
        S.put('pipe-bundle-8', 0, 8, 16.5, 0)
        S.put('wall-duct-stack', 0, 16, 0, 0); S.put('wall-duct-stack', 0, 20, 0, 0)
        S.put('wall-duct-header-8', 0, 24, 21.65, 0.35)
        S.put('pipe-bundle-8', 0, 24, 6, 0); S.put('pipe-bundle-8', 0, 24, 8.2, 0); S.put('pipe-bundle-8', 0, 24, 10.4, 0)
        S.cube(12.5, 23.5, 0, 8.0, 10.5, 21.5, '#3b4048' if d else '#8b8f9c')                    # eaf stand-in
        S.put('fume-hood-12', 0, 18, 9.0, 16.0)
        S.put('fume-duct-riser-16', 0, 18, 15.0, 16.0)
        for x in (4.0, 12.0): S.put('fume-duct-8', 0, x, 0.0, 7.0)
        S.put('fume-duct-elbow', 0, 18.0, 0.0, 7.0)
        S.mech(6, 13.0); S.person(10.5, 11.0)

    for dark in (False, True):
        K.clear_scene(); S.dark = dark
        sc = V.scene_setup((1280, 720)); sc.render.line_thickness = 1.3; sc.cycles.samples = 32
        sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = V.srgb('#151827' if dark else '#9aa3c0')
        scene()
        tag = 'night' if dark else 'day'
        cam = V.camera(sc, (6, -13.0, 7.6), 19, None, yaw=0, pitch=12)
        cam.data.sensor_fit = 'VERTICAL'; cam.data.sensor_height = 24.0; cam.data.lens = 12.0 / math.tan(math.radians(30))
        sc.render.filepath = os.path.join(out, 'scene-game-%s.png' % tag); bpy.ops.render.render(write_still=True)
        cam = V.camera(sc, (14, 8, 11), 58, None, yaw=-36, pitch=22); cam.data.sensor_fit = 'AUTO'; cam.data.lens = 30
        sc.render.filepath = os.path.join(out, 'scene-34-%s.png' % tag); bpy.ops.render.render(write_still=True)
        print('scene', tag)


def compose(src, sheet_path):
    from PIL import Image, ImageDraw, ImageFont
    sys.path.insert(0, HERE); sys.path.insert(0, KIT)
    import types
    sys.modules.setdefault('bpy', types.ModuleType('bpy'))
    T = json.load(open(os.path.join(HERE, 'ducts-pieces.json')))
    font = big = ImageFont.load_default()
    f = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
    if os.path.exists(f): font = ImageFont.truetype(f, 16); big = ImageFont.truetype(f, 20)
    W, COLS, TILE, LAB = 1800, 3, 600, 52
    shots = [('scene-game-day', 'gameplay camera, day'), ('scene-game-night', 'gameplay camera, night'),
             ('scene-34-day', '3/4, day'), ('scene-34-night', '3/4, night')]
    sw = W // 2; sh = sw * 720 // 1280
    ids = list(T.keys())
    rows = (len(ids) + COLS - 1) // COLS
    H = 48 + 2 * (sh + 30) + rows * (TILE + LAB)
    sheet = Image.new('RGB', (W, H), (244, 236, 220)); d = ImageDraw.Draw(sheet)
    d.text((12, 12), 'ducts: ASSET-106 PE + ASSET-105 WP-C, Blender, review  (salmon = 8 m mech, grey = 1.8 m pilot; tiles LOD0, LOD1, LOD2 left to right)',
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
        size = ('%g x %g, relief %g' % (t['w'], t['h'], t['relief'])) if 'relief' in t else ('%g x %g, %g high' % (t['w'], t['depth'], t['h']))
        d.text((x + 8, y + TILE + 4), '%s  (%s)' % (pid, t['truth']), fill=(20, 20, 30), font=font)
        d.text((x + 8, y + TILE + 26), '%s   tri %s' % (size, tri), fill=(70, 70, 80), font=font)
    os.makedirs(os.path.dirname(sheet_path), exist_ok=True)
    sheet.save(sheet_path, optimize=True)
    print('wrote', os.path.relpath(sheet_path, REPO), sheet.size)


if __name__ == '__main__':
    if '--compose' in sys.argv:
        sp = os.path.abspath(sys.argv[sys.argv.index('--sheet') + 1]) if '--sheet' in sys.argv else DEFAULT_SHEET
        compose(os.path.abspath(sys.argv[sys.argv.index('--compose') + 1]), sp)
    else:
        argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
        out = os.path.abspath(argv[argv.index('--out') + 1]) if '--out' in argv else '/tmp/ducts-prev'
        os.makedirs(out, exist_ok=True)
        render(out)
