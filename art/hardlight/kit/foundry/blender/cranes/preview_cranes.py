"""Render the P4 cranes (ASSET-097) and compose art/hardlight/kit/foundry/preview/cranes-sheet.png.

  blender -b -P art/hardlight/kit/foundry/blender/cranes/preview_cranes.py -- --out <dir>
  python3 art/hardlight/kit/foundry/blender/cranes/preview_cranes.py --compose <dir>

preview.py's unlit role shader and Freestyle ink (read-only, imported). Each crane is assembled from its parts at their
mounts (jib on the slew bearing, lifting frame parented to the jib at the trolley, bridge on the runway), with an 8 m
mech and a 2 m person in grey for scale. Per crane: LOD0, LOD1, LOD2 by day (3/4, ortho), LOD0 at night (glow on,
3/4) and LOD0 by day from the gameplay chase camera (19 m behind the mech, 12 degrees down, FOV 60).
"""
import json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.dirname(HERE)
REPO = os.path.abspath(os.path.join(KIT, '..', '..', '..', '..', '..'))
PAPER, NIGHT = '#f4ecdc', '#161a2c'
RUST = ('#a8674a', '#d6a75c', '#ffa940', '#3e4258')          # mass Rust, trim Ochre, glow kit amber, glass gunmetal
SLATE = ('#8a93a3', '#d6a75c', '#ffa940', '#3e4258')         # the slewing plinth: concrete Slate mass
RECIPE = {'slewing-crane': SLATE}

CRANES = {   # crane: [(piece id, parent piece or None, mount offset (x, y, z) in the parent's frame)]
    'slewing-crane': [('slewing-crane', None, (0, 0, 0)), ('slewing-crane-jib', 'slewing-crane', (0, 12.0, 0)),
                      ('slewing-crane-frame', 'slewing-crane-jib', (0, 3.0, 30.0))],
    'portal-crane': [('portal-crane', None, (0, 0, 0)), ('portal-crane-jib', 'portal-crane', (0, 16.0, 0))],
    'yard-gantry': [('yard-gantry', None, (0, 0, 0)), ('yard-gantry-bridge', 'yard-gantry', (0, 14.2, 6.0))],
}


def _hex_mix(a, b, t):
    a = [int(a[i:i + 2], 16) for i in (1, 3, 5)]; b = [int(b[i:i + 2], 16) for i in (1, 3, 5)]
    return '#%02x%02x%02x' % tuple(round(x + (y - x) * t) for x, y in zip(a, b))


def night(pal):
    m, t, g, s = pal
    return (_hex_mix(m, '#0e1118', 0.38), _hex_mix(t, '#0e1118', 0.3), g, _hex_mix(s, '#0e1118', 0.4))


def render(out):
    import bpy, bmesh
    sys.path.insert(0, HERE); sys.path.insert(0, KIT)
    import kit_common as K
    import preview as V
    import build_cranes as B

    mats = {}
    def mat(pid, is_night):
        key = (pid, is_night)
        if key not in mats:
            pal = RECIPE.get(pid, RUST)
            V.MASS, V.TRIM, V.GLOW, V.GLASS = night(pal) if is_night else pal
            mats[key] = V.material()
        return mats[key]

    def flat(col):
        m = bpy.data.materials.new('fig'); m.use_nodes = True
        nt = m.node_tree; nt.nodes.clear()
        o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission')
        e.inputs['Color'].default_value = V.srgb(col); nt.links.new(e.outputs[0], o.inputs[0])
        return m

    def cube(x0, x1, y0, y1, z0, z1, m):
        """A box in piece axes (y up)."""
        me = bpy.data.meshes.new('c'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('c', me); bpy.context.scene.collection.objects.link(ob)
        ob.location = ((x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2); ob.scale = (x1 - x0, z1 - z0, y1 - y0)
        me.materials.append(m)
        return ob

    def mech(x, z, m):
        """An 8 m mech silhouette: feet, legs, hips, torso, shoulders, cockpit head."""
        for s in (-1, 1):
            cube(x + s * 1.1 - 0.7, x + s * 1.1 + 0.7, 0, 0.6, z - 1.0, z + 1.2, m)
            cube(x + s * 1.1 - 0.5, x + s * 1.1 + 0.5, 0.6, 3.8, z - 0.5, z + 0.5, m)
            cube(x + s * 2.6 - 0.5, x + s * 2.6 + 0.5, 3.4, 6.4, z - 0.5, z + 0.5, m)       # arms
        cube(x - 1.6, x + 1.6, 3.6, 4.6, z - 1.0, z + 1.0, m)
        cube(x - 2.1, x + 2.1, 4.6, 7.0, z - 1.4, z + 1.4, m)
        cube(x - 0.8, x + 0.8, 7.0, 8.0, z - 0.6, z + 0.9, m)

    def person(x, z, m):
        for s in (-1, 1):
            cube(x + s * 0.12 - 0.09, x + s * 0.12 + 0.09, 0, 0.95, z - 0.1, z + 0.1, m)
        cube(x - 0.24, x + 0.24, 0.95, 1.65, z - 0.14, z + 0.14, m)
        cube(x - 0.13, x + 0.13, 1.7, 2.0, z - 0.13, z + 0.13, m)

    def assemble(cid, lod, ox, oz, is_night, slew=0.0):
        obs = {}
        for pid, parent, at in CRANES[cid]:
            p = B.PIECES[pid][0](lod)
            ob = p.to_object('%s-%d' % (pid, lod)); ob.data.materials.append(mat(pid, is_night))
            if parent is None:
                ob.location = (ox, -oz, 0.0)
            else:
                ob.parent = obs[parent]; ob.location = (at[0], -at[2], at[1])
                if pid.endswith('-jib'): ob.rotation_euler = (0, 0, slew)
            obs[pid] = ob
        return obs

    def scene(res, bg):
        K.clear_scene()
        sc = V.scene_setup(res); sc.render.line_thickness = 1.3
        sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = V.srgb(bg)
        return sc

    def shoot(sc, name):
        sc.render.filepath = os.path.join(out, name); bpy.ops.render.render(write_still=True); print('render', name)

    view = {   # cid: (LOD spacing, slew for the row, target height, ortho size, 3/4 dist size)
        'slewing-crane': (66.0, math.radians(90), 12.0, 205.0, 70.0),
        'portal-crane': (52.0, math.radians(90), 14.0, 165.0, 56.0),
        'yard-gantry': (40.0, 0.0, 8.0, 118.0, 60.0),
    }
    only = None
    if '--only' in sys.argv: only = sys.argv[sys.argv.index('--only') + 1].split(',')
    for cid, (gap, slew, ty, ortho, size34) in view.items():
        if only and cid not in only: continue
        # A: LOD0, LOD1, LOD2 by day
        sc = scene((1800, 620), PAPER)
        fig_day = flat('#5d6070')
        for lod in (0, 1, 2):
            assemble(cid, lod, lod * gap, 0, False, slew)
        mech(-14.0 if cid != 'yard-gantry' else -22.0, 6.0, fig_day); person(-7.5 if cid != 'yard-gantry' else -17.5, 8.0, fig_day)
        V.camera(sc, (gap + (16 if slew else 0) - 6, 0, ty), 400, ortho, yaw=-22, pitch=12)
        shoot(sc, '%s-lods.png' % cid)
        # B: LOD0 at night, 3/4
        sc = scene((900, 640), NIGHT)
        cube(-200, 200, -0.2, 0.0, -200, 200, flat('#1f2336'))
        assemble(cid, 0, 0, 0, True, slew * 0.5)
        fig_n = flat('#3a3f5c')
        mech(-11.0 if cid != 'yard-gantry' else -4.0, 9.0 if cid != 'yard-gantry' else 2.0, fig_n)
        person(-6.0 if cid != 'yard-gantry' else 2.0, 9.0 if cid != 'yard-gantry' else 3.0, fig_n)
        V.camera(sc, (6 if cid == 'slewing-crane' else 0, -6 if cid == 'slewing-crane' else 0, ty), 400, size34 * 1.25, yaw=-38, pitch=9)
        shoot(sc, '%s-night.png' % cid)
        # C: LOD0 by day from the chase camera behind a mech that walks toward the crane
        sc = scene((900, 640), '#9aa3bd')
        cube(-300, 300, -0.2, 0.0, -300, 300, flat('#6d7286'))
        assemble(cid, 0, 0, 0, False, slew * 0.5)
        mz = {'slewing-crane': 85.0, 'portal-crane': 80.0, 'yard-gantry': 70.0}[cid]
        mx = {'slewing-crane': -10.0, 'portal-crane': -9.0, 'yard-gantry': -7.0}[cid]
        mech(mx, mz, fig_day); person(mx + 6.0, mz - 8.0, fig_day)
        cam = V.camera(sc, (mx, -mz, 4.0), 30, None)
        pitch = math.radians(12)
        cam.location = (mx, -(mz + 19 * math.cos(pitch)), 6.0 + 19 * math.sin(pitch))
        from mathutils import Euler
        cam.rotation_euler = Euler((math.radians(90 - 12), 0, 0))
        cam.data.type = 'PERSP'; cam.data.sensor_fit = 'HORIZONTAL'; cam.data.sensor_width = 36
        cam.data.lens = 18.0 / math.tan(math.radians(30))
        shoot(sc, '%s-chase.png' % cid)


def compose(src):
    from PIL import Image, ImageDraw, ImageFont
    T = json.load(open(os.path.join(HERE, 'cranes-pieces.json')))
    font = big = ImageFont.load_default()
    f = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
    if os.path.exists(f): font = ImageFont.truetype(f, 17); big = ImageFont.truetype(f, 22)
    W = 1800; HEAD = 46; LAB = 30
    blocks = []
    for cid in CRANES:
        a = Image.open(os.path.join(src, '%s-lods.png' % cid))
        b = Image.open(os.path.join(src, '%s-night.png' % cid)); c = Image.open(os.path.join(src, '%s-chase.png' % cid))
        blocks.append((cid, a, b, c))
    H = HEAD + sum(LAB * (len(CRANES[cid]) + 1) + a.height + b.height + 8 for cid, a, b, c in blocks)
    sheet = Image.new('RGB', (W, H), (244, 236, 220)); d = ImageDraw.Draw(sheet)
    d.text((12, 12), 'Foundry cranes (ASSET-097, review, Blender r1): LOD0 / LOD1 / LOD2 by day; LOD0 at night; LOD0 from the chase camera (19 m, 12 deg, FOV 60). Grey: 8 m mech, 2 m person',
           fill=(20, 20, 30), font=big if W > 1700 else font)
    y = HEAD
    for cid, a, b, c in blocks:
        d.text((12, y + 4), cid + ' (pending id)', fill=(20, 20, 30), font=big); y += LAB
        for pid, parent, at in CRANES[cid]:
            t = T[pid]
            d.text((24, y + 4), '%-20s %g x %g x %g m   tri %d / %d / %d   budget %d / %d / %d   %s' % (
                pid, t['w'], t['depth'], t['h'], t['tri0'], t['tri1'], t['tri2'], t['budget0'], t['budget1'], t['budget2'],
                ('mount %s at %s' % (parent, list(at))) if parent else 'pivot footprint centre, truth ' + t['truth']), fill=(60, 60, 75), font=font)
            y += LAB
        sheet.paste(a, (0, y)); y += a.height
        sheet.paste(b, (0, y)); sheet.paste(c, (900, y)); y += b.height + 8
    out = os.path.join(os.path.dirname(KIT), 'preview', 'cranes-sheet.png')
    sheet.save(out, optimize=True)
    os.makedirs(os.path.join(REPO, 'art', 'drafts', 'ASSET-097', 'r1'), exist_ok=True)
    sheet.save(os.path.join(REPO, 'art', 'drafts', 'ASSET-097', 'r1', 'cranes-sheet.png'), optimize=True)
    print('wrote', out, sheet.size)


if __name__ == '__main__':
    if '--compose' in sys.argv:
        compose(sys.argv[sys.argv.index('--compose') + 1])
    else:
        argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
        out = argv[argv.index('--out') + 1] if '--out' in argv else '/tmp/cranesprev'
        os.makedirs(out, exist_ok=True)
        render(out)
