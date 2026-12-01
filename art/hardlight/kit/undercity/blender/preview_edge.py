"""Render the Undercity edge kit (ASSET-114) and compose art/drafts/ASSET-114/r1/edge-sheet.png (960 px wide, 32 samples).

  blender -b -P art/hardlight/kit/undercity/blender/preview_edge.py -- --out <scratch dir>
  python3 art/hardlight/kit/undercity/blender/preview_edge.py --compose <scratch dir>

preview.py's unlit role shader and Freestyle ink (read-only, imported). State recipe on the roles: mass grey, trim State
red, glow sodium, glass gunmetal. Each piece: LOD0 (left) and LOD1 (right) at 3/4 with a 1.8 m pilot in grey. Then four
assembled scenes: a gantry over a 24 m street mouth with barriers and fences (gameplay chase camera, 19 m back, 12 degrees
down, FOV 60; and 3/4 at night), a shutter row plus a rubble plug, and a podium door with the parapet and its corner.
Grey figures: a 6.5 m mech block, an 8 m mech block (the older kit scale) and a 1.8 m pilot.
"""
import json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
FOUNDRY = os.path.abspath(os.path.join(HERE, '..', '..', 'foundry', 'blender'))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
ASSET = 'ASSET-114'
PAPER, NIGHT = '#f4ecdc', '#161a2c'
STATE = ('#aab0bc', '#e0283c', '#ff9a2e', '#3b4048')            # mass grey, trim State red, glow sodium, glass gunmetal
SAMPLES = 32
ORDER = ['uc_edge_shutter_bay', 'uc_edge_shutter_jamb', 'uc_edge_gantry_24', 'uc_edge_gantry_32', 'uc_edge_barrier', 'uc_edge_fence',
         'uc_edge_parapet', 'uc_edge_parapet_corner', 'uc_edge_rubble', 'uc_edge_podium_door']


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
    import build_edge as B
    from mathutils import Euler

    mats = {}
    def mat(is_night):
        if is_night not in mats:
            V.MASS, V.TRIM, V.GLOW, V.GLASS = night(STATE) if is_night else STATE
            mats[is_night] = V.material()
        return mats[is_night]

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
        """A mech block of height 8 m x k, facing +z: feet, legs, hips, torso, arms, cockpit."""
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

    def put(pid, lod, x, z, yaw=0.0, is_night=False, y=0.0):
        p = B.PIECES[pid][0](lod)
        ob = p.to_object('%s-%d' % (pid, lod)); ob.data.materials.append(mat(is_night))
        ob.location = (x, -z, y); ob.rotation_euler = (0, 0, -math.radians(yaw))   # yaw about +y (up), turning +z toward +x
        return ob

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
        from mathutils import Vector
        cam = bpy.data.objects.get('cam') or bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
        if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
        sc.camera = cam; cam.data.type = 'PERSP'; cam.data.lens = lens; cam.data.clip_end = 1000
        cam.location = (loc[0], -loc[2], loc[1])
        cam.rotation_euler = Vector((target[0] - loc[0], -target[2] + loc[2], target[1] - loc[1])).to_track_quat('-Z', 'Y').to_euler()

    # ---- tiles
    for pid in ORDER:
        fn, meta = B.PIECES[pid]
        p0 = fn(0); w, h = p0.w, p0.h
        gap = 1.0 + 0.25 * w
        view_w = 2 * w + gap + 3.0; view_h = h * 1.15
        H = 420 if h < 8 else 520
        sc = scene((960, H), PAPER)
        (x0, y0, z0), (x1, y1, z1) = meta['box']
        cx0 = -(x0 + x1) / 2
        put(pid, 0, cx0 - (w + gap) / 2, 0); put(pid, 1, cx0 + (w + gap) / 2, 0)
        pilot(-(w + gap) / 2 - w / 2 - 1.2, 1.0, flat('#5d6070'))
        V.camera(sc, (0, -(z0 + z1) / 2, h * 0.47), 400, max(view_w, view_h * 960 / H), yaw=-24, pitch=14)
        shoot(sc, 'tile-%s.png' % pid)

    # ---- assembled scene A: a gantry over a 24 m street mouth
    def checkpoint(sc, is_night, grey):
        blk = flat('#6c7284' if not is_night else '#262a40'); gnd = flat('#8a8fa3' if not is_night else '#1f2336')
        cube(-200, 200, -0.3, 0.0, -140, 140, gnd)
        cube(-70, -12.3, 0, 26, -80, 0.5, blk); cube(12.3, 70, 0, 26, -80, 0.5, blk)          # the megablock walls either side
        cube(-12.3, 12.3, 0, 26, -80, -60, blk)                                                  # the street goes on past the gantry
        put('uc_edge_gantry_24', 0, 0, 0, is_night=is_night)
        for x, z in ((-10, 10), (-6, 10), (-2, 10), (6, 14), (10, 14)): put('uc_edge_barrier', 0, x, z, is_night=is_night)
        for x in (-20, -16): put('uc_edge_fence', 0, x, 3.0, is_night=is_night)
        for x in (16, 20): put('uc_edge_fence', 0, x, 3.0, is_night=is_night)
        mech(-3.0, 30.0, grey, 6.5 / 8.0); mech(24.0, 30.0, grey, 1.0); pilot(-9.0, 18.0, grey)
    sc = scene((960, 540), '#9aa3bd'); grey = flat('#5d6070')
    checkpoint(sc, False, grey); chase(sc, -3.0, 38.0); shoot(sc, 'scene-a-chase.png')
    sc = scene((960, 540), NIGHT); grey = flat('#3a3f5c')
    checkpoint(sc, True, grey); persp(sc, (-34, 17, 36), (0, 6, 0), lens=24); shoot(sc, 'scene-a-night.png')

    # ---- scene B: a shutter run (6 bays + 2 jambs = 28 m) and a rubble plug
    sc = scene((960, 540), '#9aa3bd'); grey = flat('#5d6070')
    blk = flat('#6c7284'); cube(-200, 200, -0.3, 0.0, -140, 140, flat('#8a8fa3'))
    cube(-70, -14.2, 0, 30, -40, -0.8, blk); cube(14.2, 40, 0, 30, -40, -0.8, blk); cube(76, 120, 0, 30, -40, -0.8, blk)
    put('uc_edge_shutter_jamb', 0, -13.0, 0); put('uc_edge_shutter_jamb', 0, 13.0, 0)
    for i in range(6): put('uc_edge_shutter_bay', 0, -10 + 4 * i, 0)
    cube(40, 52, 0, 30, -40, -0.8, blk); cube(68, 76, 0, 30, -40, -0.8, blk)
    put('uc_edge_rubble', 0, 60.0, -1.0)
    mech(-6.0, 22.0, grey, 6.5 / 8.0); mech(42.0, 24.0, grey, 1.0); pilot(-14.0, 14.0, grey); pilot(49.0, 12.0, grey)
    persp(sc, (30, 22, 70), (24, 7, 0), lens=26); shoot(sc, 'scene-b-shutters.png')

    # ---- scene C: the podium door in its 20 m frame in the wall, a parapet run with a corner over the drop
    sc = scene((960, 540), '#9aa3bd'); grey = flat('#5d6070')
    cube(-200, 200, -0.3, 0.0, -140, 140, flat('#8a8fa3')); wallm = flat('#6c7284')
    cube(-60, -10, 0, 20, -4, -1.0, wallm); cube(10, 36, 0, 20, -4, -1.0, wallm)
    put('uc_edge_podium_door', 0, 0, 0)
    cube(14, 44.7, 0, 12, -4, 26.65, wallm)                                                      # a podium slab, 12 m up, with the street 12 m below its rim
    for i in range(2): put('uc_edge_parapet', 0, 20 + 8 * i + 4, 26, y=12.0)
    put('uc_edge_parapet_corner', 0, 44.0, 26.0, y=12.0)
    put('uc_edge_parapet', 0, 44.0, 26.0 - 8.0, yaw=90.0, y=12.0)
    cube(12.0, 45.0, 12.0, 12.05, 18.0, 26.0, flat('#7c8294'))
    mech(-6.0, 22.0, grey, 6.5 / 8.0); mech(2.0, 34.0, grey, 1.0); pilot(-12.0, 14.0, grey); pilot(27.0, 22.0, grey)
    persp(sc, (30, 30, 62), (24, 8, 4), lens=22); shoot(sc, 'scene-c-door-parapet.png')


def compose(src):
    from PIL import Image, ImageDraw, ImageFont
    T = json.load(open(os.path.join(HERE, 'edge-pieces.json')))
    f = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
    font = big = ImageFont.load_default()
    if os.path.exists(f): font = ImageFont.truetype(f, 14); big = ImageFont.truetype(f, 17)
    W, LAB = 960, 22
    tiles = [(pid, Image.open(os.path.join(src, 'tile-%s.png' % pid))) for pid in ORDER]
    scenes = [('Gantry over a 24 m mouth, gameplay chase camera (19 m back, 12 deg down, FOV 60); 6.5 m and 8 m mech blocks, 1.8 m pilot', 'scene-a-chase.png'),
              ('Same scene at night, 3/4: sodium lamps (glow role)', 'scene-a-night.png'),
              ('West edge: 6 shutter bays + 2 jambs close a 28 m mouth; a rubble plug blocks the next', 'scene-b-shutters.png'),
              ('East edge: podium freight door in its 20 m frame; parapet run, corner and the drop', 'scene-c-door-parapet.png')]
    imgs = [(t, Image.open(os.path.join(src, n))) for t, n in scenes]
    H = 56 + sum(LAB + im.height for _, im in tiles) + sum(LAB + im.height for _, im in imgs)
    sheet = Image.new('RGB', (W, H), (244, 236, 220)); d = ImageDraw.Draw(sheet)
    d.text((10, 8), 'Undercity edge kit (ASSET-114, review, Blender r1): LOD0 left, LOD1 right, 1.8 m pilot in grey. Roles: mass grey, trim State red, glow sodium, glass gunmetal',
           fill=(20, 20, 30), font=font)
    d.text((10, 30), 'Pivot: footprint centre on y 0, +Z out toward the street or the drop. Budgets beyond kit_common defaults are listed in the spec.', fill=(60, 60, 75), font=font)
    y = 56
    for pid, im in tiles:
        t = T[pid]
        d.text((10, y + 3), '%s   %g x %g x %g m   tri %d / %d   (budget %d / %d)' % (pid, t['w'], t['h'], t['depth'], t['tri0'], t['tri1'], t['budget0'], t['budget1']),
               fill=(20, 20, 30), font=big)
        y += LAB; sheet.paste(im, (0, y)); y += im.height
    for title, im in imgs:
        d.text((10, y + 3), title, fill=(20, 20, 30), font=font)
        y += LAB; sheet.paste(im, (0, y)); y += im.height
    out = os.path.join(REPO, 'art', 'drafts', ASSET, 'r1'); os.makedirs(out, exist_ok=True)
    sheet.save(os.path.join(out, 'edge-sheet.png'), optimize=True)
    print('wrote', os.path.join(out, 'edge-sheet.png'), sheet.size)


if __name__ == '__main__':
    if '--compose' in sys.argv:
        compose(sys.argv[sys.argv.index('--compose') + 1])
    else:
        argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
        out = argv[argv.index('--out') + 1] if '--out' in argv else '/tmp/edgeprev'
        os.makedirs(out, exist_ok=True)
        render(out)
