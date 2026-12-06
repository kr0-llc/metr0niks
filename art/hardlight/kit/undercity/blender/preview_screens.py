"""Render the Undercity ad-screen frames (ASSET-117) and compose art/drafts/ASSET-117/r1/screens-sheet.png (960 px wide, 32 samples).

  blender -b -P art/hardlight/kit/undercity/blender/preview_screens.py -- --out <scratch dir>
  python3 art/hardlight/kit/undercity/blender/preview_screens.py --compose <scratch dir>

Same unlit role shader and Freestyle ink as preview_edge.py. State recipe on the roles: mass grey, trim State red, glow
sodium, glass gunmetal. Each piece LOD0 (left) and LOD1 (right) at 3/4 with a 1.8 m pilot. The screen quads carry an
ASSET-107 State or megacorp face (art/sailout/canon/ads) as a PREVIEW AID only: it is a flat emission image on the quad, never
in the GLBs. Then an assembled street: gameplay chase camera (19 m back, 12 degrees down, FOV 60) and a 3/4 night view.
"""
import json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
FOUNDRY = os.path.abspath(os.path.join(HERE, '..', '..', 'foundry', 'blender'))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
ASSET = 'ASSET-117'
PAPER, NIGHT = '#f4ecdc', '#161a2c'
STATE = ('#aab0bc', '#e0283c', '#ff9a2e', '#3b4048')            # mass grey, trim State red, glow sodium, glass gunmetal
SAMPLES = 32
ORDER = ['uc_scr_wall_v', 'uc_scr_wall_w', 'uc_scr_wall_u', 'uc_scr_wall_s', 'uc_scr_roof_w', 'uc_scr_roof_u',
         'uc_scr_mast_v', 'uc_scr_mast_s', 'uc_scr_corner_v', 'uc_scr_corner_w']
ADS = os.path.join(REPO, 'art', 'sailout', 'canon', 'ads')
FACE = {'v': 'ASSET-107-v-state-labor.png', 'w': 'ASSET-107-w-state-report.png', 'u': 'ASSET-107-u-state-safety.png', 's': 'ASSET-107-s-state-tidy.png'}
FACE2 = {'v': 'ASSET-107-v-mega-doctor.png', 'w': 'ASSET-107-w-mega-family.png', 'u': 'ASSET-107-u-mega-camera.png', 's': 'ASSET-107-s-mega-grin.png'}


def _mix(a, b, t):
    a = [int(a[i:i + 2], 16) for i in (1, 3, 5)]; b = [int(b[i:i + 2], 16) for i in (1, 3, 5)]
    return '#%02x%02x%02x' % tuple(round(x + (y - x) * t) for x, y in zip(a, b))


def night(pal):
    m, t, g, s = pal
    return (_mix(m, '#0e1118', 0.4), _mix(t, '#0e1118', 0.3), g, _mix(s, '#0e1118', 0.4))




def render(out):
    import bpy, bmesh
    sys.path.insert(0, HERE); sys.path.insert(0, FOUNDRY)
    import kit_common as K
    import preview as V
    import build_screens as B
    from mathutils import Euler, Vector

    mats = {}
    def mat(is_night):
        if is_night not in mats:
            V.MASS, V.TRIM, V.GLOW, V.GLASS = night(STATE) if is_night else STATE
            mats[is_night] = V.material()
        return mats[is_night]

    imgs = {}
    def face_mat(fname, strength):
        key = (fname, strength)
        if key not in imgs:
            m = bpy.data.materials.new('ad'); m.use_nodes = True
            nt = m.node_tree; nt.nodes.clear()
            o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission')
            t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(ADS, fname))
            t.interpolation = 'Linear'; t.extension = 'EXTEND'
            e.inputs['Strength'].default_value = strength
            nt.links.new(t.outputs['Color'], e.inputs['Color']); nt.links.new(e.outputs[0], o.inputs[0])
            imgs[key] = m
        return imgs[key]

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

    def mech(x, z, m, k=1.0):
        for s in (-1, 1):
            cube(x + s * 1.1 * k - 0.7 * k, x + s * 1.1 * k + 0.7 * k, 0, 0.6 * k, z - k, z + 1.2 * k, m)
            cube(x + s * 1.1 * k - 0.5 * k, x + s * 1.1 * k + 0.5 * k, 0.6 * k, 3.8 * k, z - 0.5 * k, z + 0.5 * k, m)
            cube(x + s * 2.6 * k - 0.5 * k, x + s * 2.6 * k + 0.5 * k, 3.4 * k, 6.4 * k, z - 0.5 * k, z + 0.5 * k, m)
        cube(x - 1.6 * k, x + 1.6 * k, 3.6 * k, 4.6 * k, z - k, z + k, m)
        cube(x - 2.1 * k, x + 2.1 * k, 4.6 * k, 7.0 * k, z - 1.4 * k, z + 1.4 * k, m)
        cube(x - 0.8 * k, x + 0.8 * k, 7.0 * k, 8.0 * k, z - 0.6 * k, z + 0.9 * k, m)

    def pilot(x, z, m):
        for s in (-1, 1): cube(x + s * 0.12 - 0.09, x + s * 0.12 + 0.09, 0, 0.95, z - 0.1, z + 0.1, m)
        cube(x - 0.24, x + 0.24, 0.95, 1.65, z - 0.14, z + 0.14, m); cube(x - 0.13, x + 0.13, 1.7, 2.0, z - 0.13, z + 0.13, m)

    def put(pid, lod, x, z, y=0.0, yaw=0.0, is_night=False, alt=False):
        frame, screens = B.PIECES[pid][0](lod)
        shape = pid.split('_')[-1]
        ob = frame.to_object('%s-%d' % (pid, lod)); ob.data.materials.append(mat(is_night))
        obs = [ob]
        for i, (nm, s) in enumerate(screens):
            so = s.to_object(nm)
            so.data.materials.append(face_mat((FACE2 if (alt or i == 1) else FACE)[shape], 0.8 if is_night else 1.0))
            obs.append(so)
        for o in obs:
            o.location = (x, -z, y); o.rotation_euler = (0, 0, -math.radians(yaw))
        return obs

    def scene(res, bg):
        K.clear_scene()
        sc = V.scene_setup(res); sc.cycles.samples = SAMPLES; sc.render.line_thickness = 1.3
        sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = V.srgb(bg)
        return sc

    def shoot(sc, name):
        sc.render.filepath = os.path.join(out, name); bpy.ops.render.render(write_still=True); print('render', name)

    def chase(sc, mx, mz, h=6.0):
        cam = V.camera(sc, (mx, -mz, 4.0), 30, None)
        cam.location = (mx, -(mz + 19 * math.cos(math.radians(12))), h + 19 * math.sin(math.radians(12)))
        cam.rotation_euler = Euler((math.radians(90 - 12), 0, 0))
        cam.data.type = 'PERSP'; cam.data.sensor_fit = 'HORIZONTAL'; cam.data.sensor_width = 36
        cam.data.lens = 18.0 / math.tan(math.radians(30)); cam.data.clip_end = 1000

    def persp(sc, loc, target, lens=26):
        cam = bpy.data.objects.get('cam') or bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
        if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
        sc.camera = cam; cam.data.type = 'PERSP'; cam.data.lens = lens; cam.data.clip_end = 1000
        cam.location = (loc[0], -loc[2], loc[1])
        cam.rotation_euler = Vector((target[0] - loc[0], -target[2] + loc[2], target[1] - loc[1])).to_track_quat('-Z', 'Y').to_euler()

    # ---- tiles
    for pid in ORDER:
        fn, meta = B.PIECES[pid]
        (x0, y0, z0), (x1, y1, z1) = meta['box']
        w, h = max(x1 - x0, z1 - z0), y1 - y0
        gap = 1.0 + 0.2 * w + (6.0 if 'corner' in pid else 0.0)
        view_w = 2 * w + gap + 4.0; view_h = h * 1.15
        H = 420 if h < 8 else 560
        sc = scene((960, H), PAPER)
        cx = (x0 + x1) / 2; cz = (z0 + z1) / 2
        corner = 'corner' in pid
        for lod, dx in ((0, -(w + gap) / 2), (1, (w + gap) / 2)):
            for o in put(pid, lod, dx - cx, -cz): pass
        pilot(-(w + gap) / 2 - w / 2 - 1.5, 1.0, flat('#5d6070'))
        V.camera(sc, (0, -0.0, h * 0.5), 400, max(view_w, view_h * 960 / H), yaw=40 if corner else -24, pitch=14)
        shoot(sc, 'tile-%s.png' % pid)

    # ---- the street: buildings A (x -34..0, 24 m) and B (x 16..50, 14 m), the junction at x 0..16, pavement z 0..6
    def street(is_night):
        blk = flat('#6c7284' if not is_night else '#262a40'); gnd = flat('#8a8fa3' if not is_night else '#1f2336')
        pav = flat('#9a9fb0' if not is_night else '#2a2e44')
        cube(-200, 200, -0.3, 0.0, -140, 140, gnd)
        cube(-34, 0, 0, 24, -40, 0, blk); cube(16, 50, 0, 14, -40, 0, blk)
        cube(-34, 0, 0, 0.05, 0, 6, pav); cube(16, 50, 0, 0.05, 0, 6, pav)
        cube(-60, -34, 0, 10, -40, 0, blk)
        n = is_night
        put('uc_scr_wall_v', 0, -32, 0, y=8, is_night=n); put('uc_scr_wall_w', 0, -24, 0, y=8, is_night=n, alt=True)
        put('uc_scr_wall_s', 0, -12, 0, y=8, is_night=n)
        put('uc_scr_corner_v', 0, 0, 0, y=8, is_night=n)
        put('uc_scr_wall_u', 0, 18, 0, y=8, is_night=n, alt=True)
        put('uc_scr_roof_u', 0, 26, -2.25, y=14, is_night=n)
        put('uc_scr_roof_w', 0, 41, -2.25, y=14, is_night=n, alt=True)
        put('uc_scr_mast_s', 0, 36, 4.4, is_night=n); put('uc_scr_mast_v', 0, 46, 4.4, is_night=n, alt=True)
        grey = flat('#5d6070' if not is_night else '#3a3f5c')
        mech(-10.0, 14.0, grey, 1.0); pilot(-17.0, 8.0, grey); mech(33.0, 14.0, grey, 1.0); pilot(28.0, 9.0, grey)
    sc = scene((960, 540), '#9aa3bd'); street(False); chase(sc, -8.0, 22.0); shoot(sc, 'scene-chase-a.png')
    sc = scene((960, 540), '#9aa3bd'); street(False); chase(sc, 33.0, 22.0); shoot(sc, 'scene-chase-b.png')
    sc = scene((960, 540), NIGHT); street(True); persp(sc, (58, 20, 46), (24, 9, 0), lens=22); shoot(sc, 'scene-night.png')
    sc = scene((960, 540), '#9aa3bd'); street(False); persp(sc, (30, 14, 34), (3, 12, 0), lens=26); shoot(sc, 'scene-corner.png')


def compose(src):
    from PIL import Image, ImageDraw, ImageFont
    T = json.load(open(os.path.join(HERE, 'screens-pieces.json')))
    f = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
    font = big = ImageFont.load_default()
    if os.path.exists(f): font = ImageFont.truetype(f, 14); big = ImageFont.truetype(f, 17)
    W, LAB = 960, 22
    tiles = [(pid, Image.open(os.path.join(src, 'tile-%s.png' % pid))) for pid in ORDER]
    scenes = [('Street at the gameplay chase camera (19 m back, 12 deg down, FOV 60), building A: three wall screens and a corner wrap; 8 m mech block, 1.8 m pilot', 'scene-chase-a.png'),
              ('Same camera on building B: wall screen, ultrawide and wide rooftop boards on a 14 m roof, two kerb masts', 'scene-chase-b.png'),
              ('Night 3/4: sodium floodlight heads (glow role) under the rooftop boards and the mast', 'scene-night.png'),
              ('Corner wrap at the junction, 3/4 from the side street', 'scene-corner.png')]
    imgs = [(t, Image.open(os.path.join(src, n))) for t, n in scenes]
    H = 56 + sum(LAB + im.height for _, im in tiles) + sum(LAB + im.height for _, im in imgs)
    sheet = Image.new('RGB', (W, H), (244, 236, 220)); d = ImageDraw.Draw(sheet)
    d.text((10, 8), 'Undercity ad-screen frames (ASSET-117, review, Blender r1): LOD0 left, LOD1 right, 1.8 m pilot in grey. Roles: mass grey, trim State red, glow sodium, glass gunmetal',
           fill=(20, 20, 30), font=font)
    d.text((10, 30), 'Ad faces are ASSET-107 canon images on the screen quad, a preview aid only (not in the GLBs). Frames carry no cyan or pink.', fill=(60, 60, 75), font=font)
    y = 56
    for pid, im in tiles:
        t = T[pid]
        d.text((10, y + 3), '%s   box %g x %g x %g m   screen %g x %g m   tri %d / %d   (budget %d / %d)' % (pid, t['w'], t['h'], t['depth'], t['screen'][0], t['screen'][1], t['tri0'], t['tri1'], t['budget0'], t['budget1']),
               fill=(20, 20, 30), font=big)
        y += LAB; sheet.paste(im, (0, y)); y += im.height
    for title, im in imgs:
        d.text((10, y + 3), title, fill=(20, 20, 30), font=font)
        y += LAB; sheet.paste(im, (0, y)); y += im.height
    out = os.path.join(REPO, 'art', 'drafts', ASSET, 'r1'); os.makedirs(out, exist_ok=True)
    sheet.save(os.path.join(out, 'screens-sheet.png'), optimize=True)
    print('wrote', os.path.join(out, 'screens-sheet.png'), sheet.size)


if __name__ == '__main__':
    if '--compose' in sys.argv:
        compose(sys.argv[sys.argv.index('--compose') + 1])
    else:
        argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
        out = argv[argv.index('--out') + 1] if '--out' in argv else '/tmp/screensprev'
        os.makedirs(out, exist_ok=True)
        render(out)
