"""Foundry kit overview (ASSET-081 r3 overview round): a piece diagram and example buildings made only from kit pieces.

kr0 on ASSET-081 (fix): "Its hard to judge piece by piece id want to see a diagram of the pieces and example buildings
etc using the pieces. So far I can't judge these".

Renders (Blender, headless, Cycles CPU):
  /snap/bin/blender -b --python art/hardlight/kit/foundry/render_overview.py -- overview --out /tmp/fkov
  /snap/bin/blender -b --python art/hardlight/kit/foundry/render_overview.py -- examples --out /tmp/fkov [--only hall,shed] [--light day|night]
Compose (system Python with PIL):
  python3 art/hardlight/kit/foundry/render_overview.py --compose /tmp/fkov

Writes art/drafts/ASSET-081/r3-overview-sheet.png, r3-overview-elevations.png, r3-example-<name>-day.png and -night.png
and r3-examples-contact.png.

Reads the set f GLBs from unity/Assets/Hardlight/Art/Meshes/FoundryKit/ (Pack/ and Landmarks/ too), the trim atlas
unity/Assets/Hardlight/Art/Meshes/Tex/foundry-kit-f-trim.jpg, and art/hardlight/kit/foundry/pieces.json. The housing set
(ASSET-086) is read from the housing worktree if it is there (HOUSING env var or ../Metr0niks-fk-housing).

Colour by role, as the game does: every vertex carries one role (COLOR_0: mass R, trim G, glow B, glass none); the
atlas is value and ink and multiplies the role colour. Hall: warm rust-brown mass #94775f, trim #5e4536 (kr0's pick);
the sawtooth slope (trim role) and the flat roof decks draw Rust #9a5b43 on the atlas roof strip; glow the kit amber
#ffb82a (working); glass dark. The only things placed that are not kit pieces: the hall's voxel mass behind the skins
(a plain box, as in game), flat roof decks for set f (code-built in game: a plane on the atlas roof strip), the ground,
the 069 street mast and street barricade, and a 1.8 m person for scale.
"""
import json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..'))
MESH = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Art', 'Meshes')
KIT = os.path.join(MESH, 'FoundryKit')
ATLAS_F = os.path.join(MESH, 'Tex', 'foundry-kit-f-trim.jpg')
HOUSING = os.environ.get('HOUSING', os.path.abspath(os.path.join(REPO, '..', 'Metr0niks-fk-housing')))
KIT_H = os.path.join(HOUSING, 'unity', 'Assets', 'Hardlight', 'Art', 'Meshes', 'FoundryKit', 'H')
ATLAS_H = os.path.join(HOUSING, 'unity', 'Assets', 'Hardlight', 'Art', 'Meshes', 'Tex', 'foundry-kit-h-trim.jpg')
PIECES = json.load(open(os.path.join(HERE, 'pieces.json')))
DRAFTS = os.path.join(REPO, 'art', 'drafts', 'ASSET-081')
HAVE_H = os.path.isdir(KIT_H) and os.path.exists(ATLAS_H)

# palettes: role colours (sRGB hex). Day/night only changes light and glow.
RUST, OCHRE, SLATE, SLATE_D, GOVRED, GUN = '#9a5b43', '#b58a4f', '#6c7392', '#474c66', '#e0283c', '#3e4258'
AMBER, GLASS, TEAL = '#ffb82a', '#1d2740', '#2f8f9c'
PAL = {
    'hall':      dict(MASS='#94775f', TRIM='#5e4536', GLOW=AMBER, GLASS=GLASS),
    'roof':      dict(MASS='#94775f', TRIM=RUST, GLOW=AMBER, GLASS=GLASS),        # sawtooth: trim role = the Rust roof
    'deck':      dict(MASS=RUST, TRIM=RUST, GLOW=AMBER, GLASS=GLASS),
    'shed':      dict(MASS=RUST, TRIM=OCHRE, GLOW=AMBER, GLASS=GLASS),
    'smelter':   dict(MASS=RUST, TRIM=OCHRE, GLOW=AMBER, GLASS=GLASS),
    'bridge':    dict(MASS=RUST, TRIM=OCHRE, GLOW=AMBER, GLASS=GLASS),
    'state':     dict(MASS=SLATE, TRIM=SLATE_D, GLOW=AMBER, GLASS=GUN),
    'stateband': dict(MASS=SLATE, TRIM=GOVRED, GLOW=GOVRED, GLASS=GUN),
    'tenement':  dict(MASS='#9a5b43', TRIM='#4e3a33', GLOW=AMBER, GLASS=GLASS),
    'workshop':  dict(MASS='#b58a4f', TRIM='#7a4632', GLOW=AMBER, GLASS=GLASS),
    'teal':      dict(MASS='#b58a4f', TRIM=TEAL, GLOW=AMBER, GLASS=GLASS),
    'tealT':     dict(MASS='#9a5b43', TRIM=TEAL, GLOW=AMBER, GLASS=GLASS),
}
SODIUM = '#ff9a2e'

ROWS = [
    ('base', 'BASE  (hall and shed base, 8 m: two floors, the mech\'s height)', 1.0,
     ['bay-blank-base', 'bay-loading-door', 'bay-loading-door-4', 'door-metal-side']),
    ('middle', 'MIDDLE  (4 m floors; bay-blank is also the 4 m top band)', 1.0,
     ['bay-blank', 'bay-window', 'bay-window-pair', 'bay-window-deep', 'bay-plated', 'bay-furnace-band']),
    ('top', 'TOP  (caps: cornice on halls and the smelter, parapet on the shed and scale house)', 1.0, ['cornice', 'parapet']),
    ('roof', 'ROOF  (sawtooth tooth 4 x 8, rise 3.2; roof plant)', 1.0, ['sawtooth-roof-segment', 'roof-ac-cluster']),
    ('trim', 'TRIM  (corner piers and buttress authored 16 m, stretched to the building; canopy; pipes)', 1.0,
     ['corner-pier-2', 'corner-pier-3', 'corner-pier-4', 'pier-buttress', 'canopy', 'pipe-run', 'pipe-run-h']),
    ('props', 'PROPS  (Quaternius Downtown, CC0, retextured; drawn at 2x scale, so a grid square is 2 m here)', 2.0,
     ['wall-ac', 'pipe-stack', 'canopy-post', 'drain', 'manhole']),
]

EXAMPLES = ['hall', 'shed', 'smelter', 'scalehouse', 'street'] + (['tenement', 'workshop'] if HAVE_H else [])
TITLES = {'hall': 'Foundry hall', 'shed': 'Flank shed', 'smelter': 'Smelter with the smelter stack',
          'scalehouse': 'Scale house', 'street': 'Street: two halls and the conveyor bridge',
          'tenement': 'Tenement (housing set, ASSET-086)', 'workshop': 'Workshop block (housing set, ASSET-086)'}


# --------------------------------------------------------------------------------------------------------------------
# Blender side
# --------------------------------------------------------------------------------------------------------------------
def blender_main(argv):
    import bpy
    from mathutils import Vector
    from bpy_extras.object_utils import world_to_camera_view

    mode = argv[0]
    OUT = argv[argv.index('--out') + 1] if '--out' in argv else '/tmp/fkov'
    os.makedirs(OUT, exist_ok=True)
    ONLY = argv[argv.index('--only') + 1].split(',') if '--only' in argv else None
    LIGHTS = argv[argv.index('--light') + 1].split(',') if '--light' in argv else ['day', 'night']
    SAMPLES = int(argv[argv.index('--samples') + 1]) if '--samples' in argv else 48

    def srgb(h, a=1.0):
        h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
        return (*[x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c], a)

    sc = bpy.context.scene
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)

    # ---- piece library: import each GLB once, place linked copies ----
    LIB = {}

    def glb_path(pid, kset='f'):
        if kset == 'h':
            return os.path.join(KIT_H, 'kit-h-%s-lod0.glb' % pid)
        for sub in ('', 'Pack', 'Landmarks'):
            p = os.path.join(KIT, sub, 'kit-f-%s-lod0.glb' % pid)
            if os.path.exists(p): return p
        p = os.path.join(MESH, '%s.glb' % pid)                       # 069 street kit (mast, barricade)
        if os.path.exists(p): return p
        raise FileNotFoundError(pid)

    def lib(pid, kset='f'):
        key = (kset, pid)
        if key not in LIB:
            before = set(bpy.data.objects)
            bpy.ops.import_scene.gltf(filepath=glb_path(pid, kset))
            new = [o for o in bpy.data.objects if o not in before and o.type == 'MESH']
            assert len(new) == 1, (pid, new)
            ob = new[0]
            for c in list(ob.users_collection): c.objects.unlink(ob)
            for o in bpy.data.objects:
                if o not in before and o is not ob: bpy.data.objects.remove(o)
            ob.use_fake_user = True
            LIB[key] = ob
        return LIB[key]

    # ---- materials ----
    MATS = {}
    IMGS = {}

    def image(path):
        if path not in IMGS:
            IMGS[path] = bpy.data.images.load(path)
        return IMGS[path]

    def role_mat(pal, atlas='f', glow=0.0, lit=False, glow_dark=False):
        """pal: palette name; glow: emission strength of the glow role (0 = unlit amber paint);
        lit: the glass role glows too (a lit window); glow_dark: the glow role draws as dark glass (north lights by day)."""
        key = (pal, atlas, round(glow, 2), lit, glow_dark)
        if key in MATS: return MATS[key]
        P = dict(PAL[pal])
        if glow_dark: P['GLOW'] = P['GLASS']
        m = bpy.data.materials.new('m-%s-%s-%s-%s-%s' % key); m.use_nodes = True
        nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; Lk = nt.links.new
        out = N('ShaderNodeOutputMaterial'); bs = N('ShaderNodeBsdfPrincipled')
        Lk(bs.outputs['BSDF'], out.inputs['Surface'])
        ca = N('ShaderNodeVertexColor'); ca.layer_name = 'Color'
        sep = N('ShaderNodeSeparateColor'); Lk(ca.outputs['Color'], sep.inputs['Color'])

        def rgb(h):
            n = N('ShaderNodeRGB'); n.outputs[0].default_value = srgb(h); return n.outputs[0]

        def mix(fac, a, b, blend='MIX'):
            n = N('ShaderNodeMix'); n.data_type = 'RGBA'; n.blend_type = blend
            if isinstance(fac, float): n.inputs['Factor'].default_value = fac
            else: Lk(fac, n.inputs['Factor'])
            if isinstance(a, tuple): n.inputs[6].default_value = a
            else: Lk(a, n.inputs[6])
            if isinstance(b, tuple): n.inputs[7].default_value = b
            else: Lk(b, n.inputs[7])
            return n.outputs[2]

        def math(op, a, b=None):
            n = N('ShaderNodeMath'); n.operation = op
            for i, v in enumerate((a, b)):
                if v is None: continue
                if isinstance(v, float): n.inputs[i].default_value = v
                else: Lk(v, n.inputs[i])
            return n.outputs[0]

        c = mix(sep.outputs['Red'], rgb(P['GLASS']), rgb(P['MASS']))
        c = mix(sep.outputs['Green'], c, rgb(P['TRIM']))
        c = mix(sep.outputs['Blue'], c, rgb(P['GLOW']))
        tex = N('ShaderNodeTexImage'); tex.image = image(ATLAS_H if atlas == 'h' else ATLAS_F); tex.interpolation = 'Linear'
        uv = N('ShaderNodeUVMap'); uv.uv_map = 'UVMap'; Lk(uv.outputs['UV'], tex.inputs['Vector'])
        base = mix(1.0, c, tex.outputs['Color'], 'MULTIPLY')
        Lk(base, bs.inputs['Base Color'])
        bs.inputs['Roughness'].default_value = 0.82
        if 'Specular IOR Level' in bs.inputs: bs.inputs['Specular IOR Level'].default_value = 0.25
        # emission: glow role, plus the glass role on a lit window
        mask = sep.outputs['Blue']
        if lit:
            mx = math('MAXIMUM', math('MAXIMUM', sep.outputs['Red'], sep.outputs['Green']), sep.outputs['Blue'])
            mask = math('SUBTRACT', 1.0, math('SUBTRACT', mx, sep.outputs['Blue']))   # glow or glass
        strength = glow if not glow_dark else 0.0
        if strength > 0:
            ecol = mix(1.0, rgb(P['GLOW'] if not glow_dark else AMBER), tex.outputs['Color'], 'MULTIPLY')
            Lk(ecol, bs.inputs['Emission Color'])
            Lk(math('MULTIPLY', mask, strength), bs.inputs['Emission Strength'])
        MATS[key] = m
        return m

    def flat_mat(name, hexc, emit=0.0, rough=0.9):
        key = ('flat', name, hexc, emit)
        if key in MATS: return MATS[key]
        m = bpy.data.materials.new(name); m.use_nodes = True
        bs = m.node_tree.nodes['Principled BSDF']
        bs.inputs['Base Color'].default_value = srgb(hexc); bs.inputs['Roughness'].default_value = rough
        if emit:
            bs.inputs['Emission Color'].default_value = srgb(hexc); bs.inputs['Emission Strength'].default_value = emit
        MATS[key] = m
        return m

    def grid_mat(name, base, line, step=4.0, width=0.07, minor=None):
        key = ('grid', name)
        if key in MATS: return MATS[key]
        m = bpy.data.materials.new(name); m.use_nodes = True
        nt = m.node_tree; N = nt.nodes.new; Lk = nt.links.new
        bs = nt.nodes['Principled BSDF']; bs.inputs['Roughness'].default_value = 0.95
        geo = N('ShaderNodeNewGeometry'); sepx = N('ShaderNodeSeparateXYZ'); Lk(geo.outputs['Position'], sepx.inputs[0])

        def line_of(axis, st, w):
            d = N('ShaderNodeMath'); d.operation = 'DIVIDE'; Lk(sepx.outputs[axis], d.inputs[0]); d.inputs[1].default_value = st
            f = N('ShaderNodeMath'); f.operation = 'FRACT'; Lk(d.outputs[0], f.inputs[0])
            g = N('ShaderNodeMath'); g.operation = 'SUBTRACT'; g.inputs[0].default_value = 1.0; Lk(f.outputs[0], g.inputs[1])
            mn = N('ShaderNodeMath'); mn.operation = 'MINIMUM'; Lk(f.outputs[0], mn.inputs[0]); Lk(g.outputs[0], mn.inputs[1])
            lt = N('ShaderNodeMath'); lt.operation = 'LESS_THAN'; Lk(mn.outputs[0], lt.inputs[0]); lt.inputs[1].default_value = w / st
            return lt.outputs[0]

        axes = ('X', 'Y') if name != 'backdrop' else ('X', 'Z')
        mx = N('ShaderNodeMath'); mx.operation = 'MAXIMUM'
        Lk(line_of(axes[0], step, width), mx.inputs[0]); Lk(line_of(axes[1], step, width), mx.inputs[1])
        mixn = N('ShaderNodeMix'); mixn.data_type = 'RGBA'; Lk(mx.outputs[0], mixn.inputs['Factor'])
        mixn.inputs[6].default_value = srgb(base); mixn.inputs[7].default_value = srgb(line)
        out = mixn.outputs[2]
        if minor:
            mx2 = N('ShaderNodeMath'); mx2.operation = 'MAXIMUM'
            Lk(line_of(axes[0], 1.0, 0.025), mx2.inputs[0]); Lk(line_of(axes[1], 1.0, 0.025), mx2.inputs[1])
            m2 = N('ShaderNodeMix'); m2.data_type = 'RGBA'; Lk(mx2.outputs[0], m2.inputs['Factor'])
            m2.inputs[6].default_value = srgb(base); m2.inputs[7].default_value = srgb(minor)
            m3 = N('ShaderNodeMix'); m3.data_type = 'RGBA'; Lk(mx.outputs[0], m3.inputs['Factor'])
            Lk(m2.outputs[2], m3.inputs[6]); m3.inputs[7].default_value = srgb(line)
            out = m3.outputs[2]
        Lk(out, bs.inputs['Base Color'])
        MATS[key] = m
        return m

    # ---- scene helpers ----
    COUNT = {}
    STATE = {'night': False}

    def put(pid, x, y, z=0.0, rot=0.0, sx=1.0, sy=1.0, sz=1.0, pal='hall', kset='f', lit=None, glow=None, count=True, name=None):
        src = lib(pid, kset)
        ob = src.copy(); ob.use_fake_user = False
        ob.name = name or ('%s-%s' % (kset, pid))
        sc.collection.objects.link(ob)
        ob.rotation_mode = 'XYZ'                                     # the glTF importer leaves objects in QUATERNION mode
        ob.location = (x, y, z); ob.rotation_euler = (0, 0, math.radians(rot)); ob.scale = (sx, sy, sz)
        night = STATE['night']
        if glow is None:
            glow = 2.4 if night else 0.7
        glow_dark = False
        if pid == 'sawtooth-roof-segment' and not night: glow_dark = True          # north lights: dark glass by day
        if lit is None: lit = False
        m = role_mat(pal, 'h' if kset == 'h' else 'f', glow, lit and night, glow_dark)
        ob.material_slots[0].link = 'OBJECT'; ob.material_slots[0].material = m
        if count:
            k = ('h:' if kset == 'h' else '') + pid
            COUNT[k] = COUNT.get(k, 0) + 1
        return ob

    def box(name, x0, y0, z0, x1, y1, z1, mat):
        import bmesh
        me = bpy.data.meshes.new(name); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob)
        ob.location = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); ob.scale = (x1 - x0, y1 - y0, z1 - z0)
        me.materials.append(mat)
        return ob

    def plane(name, x0, y0, x1, y1, z, mat):
        me = bpy.data.meshes.new(name)
        me.from_pydata([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], [], [(0, 1, 2, 3)])
        ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob); me.materials.append(mat)
        return ob

    def roof_deck(name, x0, y0, x1, y1, z):
        """Set f flat roof (code-built in game): quads 2 m across, U along x at 128 px/m, V the atlas roof strip, trim role."""
        verts, faces, uvs = [], [], []
        v_top, v_bot = 1 - (1664 + 4) / 2048, 1 - (1920 - 4) / 2048
        y = y0
        while y < y1 - 1e-6:
            ya = min(y + 2.0, y1)
            i = len(verts)
            verts += [(x0, y, z), (x1, y, z), (x1, ya, z), (x0, ya, z)]
            faces.append((i, i + 1, i + 2, i + 3))
            uvs += [(x0 / 16, v_bot), (x1 / 16, v_bot), (x1 / 16, v_top), (x0 / 16, v_top)]
            y = ya
        me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces)
        uvl = me.uv_layers.new(name='UVMap')
        for li, loop in enumerate(me.loops): uvl.data[li].uv = uvs[loop.vertex_index]
        col = me.color_attributes.new('Color', 'BYTE_COLOR', 'CORNER')
        for d in col.data: d.color = (0, 1, 0, 1)
        ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob)
        me.materials.append(role_mat('deck', 'f', 0.0))
        return ob

    def person(x, y, mat):
        import bmesh
        me = bpy.data.meshes.new('person'); bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=0.25, radius2=0.22, depth=1.55,
                              matrix=__import__('mathutils').Matrix.Translation((0, 0, 0.775)))
        bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=0.14,
                                  matrix=__import__('mathutils').Matrix.Translation((0, 0, 1.66)))
        bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('person', me); sc.collection.objects.link(ob); ob.location = (x, y, 0); me.materials.append(mat)
        return ob

    def clear_scene():
        for o in list(sc.collection.objects): bpy.data.objects.remove(o)
        COUNT.clear()

    def setup_render(res, night, samples=SAMPLES, line=1.25, transparent=False):
        sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = samples
        sc.cycles.use_denoising = True
        try: sc.cycles.denoiser = 'OPENIMAGEDENOISE'
        except Exception: pass
        sc.cycles.max_bounces = 4; sc.cycles.diffuse_bounces = 2; sc.cycles.glossy_bounces = 1
        sc.render.resolution_x, sc.render.resolution_y = res; sc.render.resolution_percentage = 100
        sc.view_settings.view_transform = 'Standard'; sc.view_settings.look = 'None'
        sc.view_settings.exposure = 0.0
        sc.world = sc.world or bpy.data.worlds.new('w'); sc.world.use_nodes = True
        bg = sc.world.node_tree.nodes['Background']
        if night:
            bg.inputs['Color'].default_value = srgb('#1a1f3d'); bg.inputs['Strength'].default_value = 0.55
        else:
            bg.inputs['Color'].default_value = srgb('#cdd6e4'); bg.inputs['Strength'].default_value = 0.65
        sc.render.film_transparent = transparent
        sc.render.image_settings.color_mode = 'RGBA' if transparent else 'RGB'
        sc.render.use_freestyle = True; sc.render.line_thickness_mode = 'ABSOLUTE'; sc.render.line_thickness = line
        vl = sc.view_layers[0]; vl.use_freestyle = True
        fs = vl.freestyle_settings; fs.crease_angle = math.radians(140)
        ls = fs.linesets[0] if fs.linesets else fs.linesets.new('ink')
        ls.select_silhouette = ls.select_border = ls.select_crease = True
        ls.linestyle.color = (0.05, 0.04, 0.07) if not night else (0.02, 0.02, 0.04); ls.linestyle.thickness = line

    def sun(night):
        ld = bpy.data.lights.new('sun', 'SUN')
        ld.energy = 0.25 if night else 2.6
        ld.color = srgb('#8e98d0')[:3] if night else srgb('#fffaf2')[:3]
        ld.angle = math.radians(2.0)
        ob = bpy.data.objects.new('sun', ld); sc.collection.objects.link(ob)
        d = Vector((-0.55, -0.85, 1.05)).normalized()                  # light comes from the south-west, high
        ob.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()

    def lamp(x, y, rot=0.0, arms=(1, -1), count=True):
        """069 street mast (14 m, double arm along its local y) with sodium point lights at the heads at night."""
        put('street-mast', x, y, 0, rot=rot, pal='hall', count=False)
        if count: COUNT['069 street-mast'] = COUNT.get('069 street-mast', 0) + 1
        ob = sc.collection.objects[-1]
        if STATE['night']:
            r = math.radians(rot)
            for s in arms:
                dx, dy = -math.sin(r) * 2.7 * s, math.cos(r) * 2.7 * s
                ld = bpy.data.lights.new('sodium', 'POINT'); ld.energy = 2600; ld.color = srgb(SODIUM)[:3]
                ld.shadow_soft_size = 0.4
                lo = bpy.data.objects.new('sodium', ld); sc.collection.objects.link(lo); lo.location = (x + dx, y + dy, 12.6)
        return ob

    def mast_material_fix():
        """The 069 mast keeps its own embedded texture material (the kit role material is wrong for it)."""
        for o in sc.collection.objects:
            if o.name.startswith('f-street-mast') or o.name.startswith('f-street-barricade'):
                o.material_slots[0].link = 'DATA'

    def camera(target, dist, yaw, pitch, lens=None, ortho=None, name='cam'):
        cam = bpy.data.objects.get(name)
        if cam is None:
            cam = bpy.data.objects.new(name, bpy.data.cameras.new(name)); sc.collection.objects.link(cam)
        sc.camera = cam
        yr, pr = math.radians(yaw), math.radians(pitch)
        d = Vector((math.sin(yr) * math.cos(pr), -math.cos(yr) * math.cos(pr), math.sin(pr)))
        cam.location = Vector(target) + d * dist
        cam.rotation_euler = (Vector(target) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        if ortho:
            cam.data.type = 'ORTHO'; cam.data.ortho_scale = ortho
        else:
            cam.data.type = 'PERSP'; cam.data.lens = lens or 24
        cam.data.clip_start = 0.5; cam.data.clip_end = 3000
        return cam

    def render(path):
        mast_material_fix()
        sc.render.filepath = path
        bpy.ops.render.render(write_still=True)
        print('rendered', path, flush=True)

    # ---- building faces ----
    FACES = {'S': 0, 'E': 90, 'N': 180, 'W': 270}

    def face_frame(fp, f):
        x0, y0, W, D = fp
        if f == 'S': return (x0, y0), (1, 0), W
        if f == 'E': return (x0 + W, y0), (0, 1), D
        if f == 'N': return (x0 + W, y0 + D), (-1, 0), W
        return (x0, y0 + D), (0, -1), D

    def at(fp, f, s):
        (sx_, sy_), (tx, ty), L = face_frame(fp, f)
        return sx_ + tx * s, sy_ + ty * s

    def bays(L):
        n = int((L - 4) // 4); c = (L - 4 * n) / 2.0
        return n, c

    def wall(fp, f, z, s, pid, sy=1.0, sx=1.0, pal='hall', kset='f', lit=None):
        x, y = at(fp, f, s)
        return put(pid, x, y, z, rot=FACES[f], sx=sx, sz=sy, pal=pal, kset=kset, lit=lit)

    def corner_piers(fp, H, pal, kset='f'):
        for f in 'SENW':
            L = face_frame(fp, f)[2]; n, c = bays(L)
            pid = 'corner-pier-%d' % int(round(c))
            wall(fp, f, 0, 0, pid, sy=H / 16.0, pal=pal, kset=kset)
            wall(fp, f, 0, L - c, pid, sy=H / 16.0, pal=pal, kset=kset)

    def cap_run(fp, f, z, pid, pal, kset='f', full=False):
        L = face_frame(fp, f)[2]; n, c = bays(L)
        if full:
            k = 0; s = 0.0
            while s < L - 1e-6:
                w = min(4.0, L - s); wall(fp, f, z, s, pid, sx=w / 4.0, pal=pal, kset=kset); s += 4.0
        else:
            for i in range(n): wall(fp, f, z, c + 4 * i, pid, pal=pal, kset=kset)

    def lit_hash(*a):
        h = 0
        for v in a: h = (h * 131 + int(round(v * 10)) + 7) % 1000003
        return (h * 2654435761 % 2 ** 32) % 100

    def mass_box(name, fp, H, hexc):
        x0, y0, W, D = fp
        return box(name, x0 + 0.01, y0 + 0.01, 0, x0 + W - 0.01, y0 + D - 0.01, H - 0.01, flat_mat(name, hexc, rough=0.95))

    # ---- the buildings (design/city-planning.md section 13 recipes) ----
    def foundry_hall(fp, H=24.0, band_faces=('S', 'N'), doors=None, pipes=None, ac=None, bridge_skip=None, teeth_rows=3):
        """Base 8 (bay-blank-base, loading doors, a personnel door; buttress every 2 bays), the furnace band on the long
        faces at y 8-12, mass floors above (blank, plated courses, a few windows), top band (bay-blank), cornice, corner
        piers, sawtooth roof inside a 4 m flat ring, roof AC, downpipes, wall AC, a canopy over the personnel door."""
        x0, y0, W, D = fp
        mass_box('hall-mass', fp, H, '#6e5847')
        corner_piers(fp, H, 'hall')
        doors = doors or {}
        mids = int((H - 8 - 4) // 4)
        for f in 'SENW':
            L = face_frame(fp, f)[2]; n, c = bays(L)
            spec = doors.get(f, {})
            big = set(spec.get('big', [])); small = set(spec.get('small', []))
            skip = set((bridge_skip or {}).get(f, []))
            i = 0
            while i < n:
                if i in big:
                    wall(fp, f, 0, c + 4 * i, 'bay-loading-door'); i += 2; continue
                wall(fp, f, 0, c + 4 * i, 'bay-loading-door-4' if i in small else 'bay-blank-base'); i += 1
            # buttress on every 2nd bay line, not inside a double door
            inside = set(b + 1 for b in big)
            for k in range(2, n - 1, 2):
                if k in inside: continue
                wall(fp, f, 0, c + 4 * k - 0.5, 'pier-buttress', sy=(H - 1) / 16.0)
            # middles
            cyc = ['bay-blank', 'bay-window', 'bay-plated', 'bay-plated', 'bay-plated', 'bay-window-pair', 'bay-blank',
                   'bay-window-deep', 'bay-blank', 'bay-plated', 'bay-plated', 'bay-plated', 'bay-window']
            cyc2 = ['bay-plated', 'bay-blank', 'bay-window-pair', 'bay-blank', 'bay-plated', 'bay-plated', 'bay-plated',
                    'bay-blank', 'bay-window', 'bay-blank', 'bay-window-deep', 'bay-blank']
            for r in range(mids):
                z = 8 + 4 * r
                for i in range(n):
                    if r == 0 and f in band_faces:
                        pid = 'bay-furnace-band'
                    else:
                        seq = cyc if (r + 'SENW'.index(f)) % 2 == 0 else cyc2
                        pid = seq[(i + 3 * r) % len(seq)]
                    lit = pid.startswith('bay-window') and lit_hash(fp[0], i, r, 'SENW'.index(f)) < 55
                    wall(fp, f, z, c + 4 * i, pid, lit=lit)
            for i in range(n):
                if i in skip: continue
                wall(fp, f, H - 4, c + 4 * i, 'bay-blank')
                wall(fp, f, H - 1, c + 4 * i, 'cornice')
        # clutter: downpipes from the base top to the cornice on given bay lines, wall AC, canopy over a personnel door
        for f, k in (pipes or [('S', 1)]):
            L = face_frame(fp, f)[2]; n, c = bays(L)
            for zz in range(8, int(H) - 1, 4):
                wall(fp, f, zz, c + 4 * k - 0.5, 'pipe-run', sy=min(4.0, H - 1 - zz) / 4.0)
            wall(fp, f, 8.0, c + 4 * k + 0.5, 'pipe-stack')                     # a riser beside it, base top up one floor
        for f, i, zz in (ac or [('S', 0, 13.0), ('W', 2, 17.0)]):
            L = face_frame(fp, f)[2]; n, c = bays(L)
            wall(fp, f, zz, c + 4 * i + 1.5, 'wall-ac')
        for f, spec in doors.items():
            L = face_frame(fp, f)[2]; n, c = bays(L)
            for i in spec.get('small', [])[:1]:
                wall(fp, f, 3.3, c + 4 * i, 'canopy')
                wall(fp, f, 0.0, c + 4 * i, 'canopy-post', sy=3.92 / 3.0)
                wall(fp, f, 0.0, c + 4 * i + 3.0, 'canopy-post', sy=3.92 / 3.0)
            for i in spec.get('pipe_h', []):
                wall(fp, f, 16.4, c + 4 * i, 'pipe-run-h')
        # roof: deck ring + flat interior, sawtooth rows (glazing to the north, away from the main street), roof AC
        roof_deck('hall-deck', x0, y0, x0 + W, y0 + D, H + 0.005)
        tx0, tx1 = x0 + 4, x0 + W - 4
        for row in range(teeth_rows):
            ya = y0 + 4 + 8 * row
            x = tx0
            while x < tx1 - 1e-6:
                # glazed face (local -y) turned north: rot 180 puts the piece over [x - 4, x] x [ya, ya + 8]
                put('sawtooth-roof-segment', x + 4, ya, H, rot=180, pal='roof')
                x += 4
        ya = y0 + 4 + 8 * teeth_rows + 1
        if ya + 2 < y0 + D - 4:
            for k in range(2):
                put('roof-ac-cluster', x0 + 8 + 12 * k, ya + 2, H, pal='hall')

    def flank_shed(fp, H=16.0):
        x0, y0, W, D = fp
        mass_box('shed-mass', fp, H, '#6e3f30')
        corner_piers(fp, H, 'shed')
        for f in 'SENW':
            L = face_frame(fp, f)[2]; n, c = bays(L)
            i = 0
            while i < n:
                if f == 'S' and i == 1:
                    wall(fp, f, 0, c + 4 * i, 'door-metal-side', pal='shed'); i += 1; continue
                if f == 'E' and i == 1 and n >= 3:
                    wall(fp, f, 0, c + 4 * i, 'bay-loading-door', pal='shed'); i += 2; continue
                wall(fp, f, 0, c + 4 * i, 'bay-blank-base', pal='shed'); i += 1
            seq = ['bay-blank', 'bay-plated', 'bay-plated', 'bay-plated', 'bay-blank']
            for r in range(int((H - 12) // 4)):
                for i in range(n):
                    wall(fp, f, 8 + 4 * r, c + 4 * i, seq[(i + r + 'SENW'.index(f)) % len(seq)], pal='shed')
            for i in range(n):
                wall(fp, f, H - 4, c + 4 * i, 'bay-blank', pal='shed')
            cap_run(fp, f, H, 'parapet', 'shed', full=True)
        L = W; n, c = bays(L)
        for zz in (8, 12):
            wall(fp, 'S', zz, c + 4 * (n - 1) - 0.5, 'pipe-run', pal='shed')
        roof_deck('shed-deck', x0, y0, x0 + W, y0 + D, H + 0.005)
        put('roof-ac-cluster', x0 + 6, y0 + 8, H, pal='shed')

    def smelter(fp, H=28.0):
        x0, y0, W, D = fp
        mass_box('smelter-mass', fp, H, '#6e3f30')
        corner_piers(fp, H, 'smelter')
        # the stack stands against the east face (section 12: stack 132-140 beside the smelter 92-132), z 16-24 local
        sy0 = y0 + 16
        put('smelter-stack', x0 + W, sy0 + 8, 0, pal='smelter')
        for f in 'SENW':
            L = face_frame(fp, f)[2]; n, c = bays(L)
            hidden = set()
            if f == 'E':
                for i in range(n):
                    a = c + 4 * i
                    if a < 24 and a + 4 > 16: hidden.add(i)                     # bays behind the stack
            for i in range(n):
                if i in hidden: continue
                wall(fp, f, 0, c + 4 * i, 'bay-loading-door-4' if (f == 'S' and i == n // 2) else 'bay-blank-base', pal='smelter')
                for r in range(int((H - 12) // 4)):
                    pid = 'bay-window' if (i + r) % 3 == 1 else 'bay-blank'
                    wall(fp, f, 8 + 4 * r, c + 4 * i, pid, pal='smelter', lit=pid == 'bay-window')
                wall(fp, f, H - 4, c + 4 * i, 'bay-blank', pal='smelter')
                wall(fp, f, H - 1, c + 4 * i, 'cornice', pal='smelter')
        n, c = bays(W)
        for zz in range(8, int(H) - 1, 4):
            wall(fp, 'S', zz, c + 4 * 2 - 0.5, 'pipe-run', pal='smelter')
        roof_deck('smelter-deck', x0, y0, x0 + W, y0 + D, H + 0.005)

    def scale_house(fp, H=4.0):
        x0, y0, W, D = fp
        mass_box('scale-mass', fp, H, '#4c5270')
        corner_piers(fp, H, 'state')
        for f in 'SENW':
            L = face_frame(fp, f)[2]; n, c = bays(L)
            for i in range(n):
                pid = 'bay-window' if (i + 'SENW'.index(f)) % 2 == 0 else 'bay-blank'
                wall(fp, f, 0, c + 4 * i, pid, pal='state', lit=pid == 'bay-window')
            cap_run(fp, f, H, 'parapet', 'stateband', full=True)
        roof_deck('scale-deck', x0, y0, x0 + W, y0 + D, H + 0.005)

    def housing(fp, kind, floors):
        """Tenement or workshop block from the H set: 4 m base, floors of 3 m, parapet, parapet deck."""
        x0, y0, W, D = fp
        H = 4 + 3 * floors
        pal = 'tenement' if kind == 'tenement' else 'workshop'
        palT = 'tealT' if kind == 'tenement' else 'teal'
        mass_box(kind + '-mass', fp, H, '#5a3a33' if kind == 'tenement' else '#6b5338')
        corner_piers(fp, H, pal, kset='h')
        for f in 'SENW':
            L = face_frame(fp, f)[2]; n, c = bays(L)
            for i in range(n):
                if kind == 'workshop':
                    pid = 'bay-shutter' if i % 2 == 0 else 'bay-workshop-front'
                else:
                    pid = ('bay-workshop-front', 'bay-shutter', 'bay-blank-base')[i % 3] if f in 'SN' else 'bay-blank-base'
                wall(fp, f, 0, c + 4 * i, pid, pal=palT if pid == 'bay-shutter' else pal, kset='h',
                     lit=pid == 'bay-workshop-front')
                if f == 'S' and pid in ('bay-workshop-front', 'bay-shutter'):
                    wall(fp, f, 4.0 - 0.05, c + 4 * i, 'canopy', pal=palT, kset='h')
                for r in range(floors):
                    if kind == 'workshop': pp = 'bay-window' if (i + r) % 2 == 0 else 'bay-blank'
                    else: pp = 'bay-plated' if (i * 3 + r * 5) % 7 == 0 else 'bay-window'
                    wall(fp, f, 4 + 3 * r, c + 4 * i, pp, pal=pal, kset='h',
                         lit=pp == 'bay-window' and lit_hash(x0, i, r, 'SENW'.index(f)) < 50)
            cap_run(fp, f, H, 'parapet', pal, kset='h', full=True)
        # one fire escape a face (tenement only), from floor 2
        if kind == 'tenement':
            n, c = bays(W)
            for r in range(1, floors):
                wall(fp, 'S', 4 + 3 * r, c + 4 * (n - 1), 'fire-escape', pal=pal, kset='h')
        else:
            n, c = bays(W)
            wall(fp, 'S', 4.0, c + 4 * 1 - 0.5, 'pipe-run', pal='workshop')
        # roof: parapet deck tiles (4 x 4), roof AC
        x = x0
        while x < x0 + W - 1e-6:
            y = y0
            while y < y0 + D - 1e-6:
                put('parapet-deck', x, y + 4, H + 0.005, pal=pal, kset='h'); y += 4
            x += 4
        put('roof-ac-cluster', x0 + 4, y0 + D - 6, H, pal=pal)

    def ground(x0, y0, x1, y1, night):
        plane('ground', x0, y0, x1, y1, 0.0, grid_mat('ground', '#5a5c6c', '#4a4c5a', step=4.0, width=0.06))

    def scale_person(x, y):
        person(x, y, flat_mat('person', '#2a2d48'))

    # ---- example scenes: (builder, views) ----
    def ex_hall():
        fp = (0, 0, 48, 40)
        foundry_hall(fp, doors={'S': {'big': [1], 'small': [4, 9], 'pipe_h': [6]}, 'N': {'big': [6], 'small': [2]},
                                'E': {'small': [4]}},
                     pipes=[('S', 3), ('S', 8), ('E', 2)])
        ground(-60, -60, 110, 100, STATE['night']); scale_person(-3, -6)
        lamp(4, -14, rot=90); lamp(36, -14, rot=90)
        v = dict(street=((24, 0, 9), 62, -34, 8, 22), above=((24, 20, 10), 120, -38, 42, 28))
        if '--corner' in argv:                       # a close check of the south-west corner (not on the sheets)
            v = dict(cornertop=((0, 0, 22), 16, -45, 35, 35), cornerfoot=((0, 0, 2), 14, -45, 10, 30))
        return v

    def ex_shed():
        fp = (0, 0, 24, 16)
        flank_shed(fp)
        ground(-50, -50, 70, 60, STATE['night']); scale_person(-2, -5)
        lamp(10, -12, rot=90)
        return dict(street=((12, 0, 7), 40, -36, 9, 22), above=((12, 8, 6), 70, -40, 42, 28))

    def ex_smelter():
        fp = (0, 0, 40, 40)
        smelter(fp)
        ground(-60, -60, 110, 100, STATE['night']); scale_person(-3, -6)
        lamp(6, -14, rot=90); lamp(34, -14, rot=90)
        return dict(street=((26, 10, 22), 78, -32, 10, 22), above=((26, 20, 20), 140, -40, 38, 28))

    def ex_scalehouse():
        fp = (0, 0, 16, 10)
        scale_house(fp)
        put('state-booth', 20, 4, 0, pal='stateband'); COUNT['state-booth (ASSET-085)'] = COUNT.pop('state-booth')
        put('street-barricade', 30, -4, 0, rot=0, count=False); COUNT['069 street-barricade (state-barrier)'] = 1
        ground(-40, -40, 60, 50, STATE['night']); scale_person(-2, -4)
        lamp(10, -10, rot=90)
        return dict(street=((14, 0, 3), 32, -34, 9, 22), above=((14, 4, 2), 50, -40, 42, 28))

    def ex_street():
        A = (0, 0, 48, 40)       # south-row hall: its north face looks over the canyon
        B = (0, 64, 48, 40)      # north-row hall: its south face looks over the canyon
        n, c = bays(48)
        bx = c + 4 * 6           # bridge x 26-30: on bay 6 of both halls, so it replaces one top-band bay and its cornice
        skipA = [i for i in range(n) if c + 4 * i < bx + 4 and c + 4 * i + 4 > bx]
        foundry_hall(A, doors={'S': {'big': [1], 'small': [4]}, 'N': {'big': [2], 'small': [8], 'pipe_h': [5]}},
                     pipes=[('N', 6)], ac=[('N', 0, 13.0)], bridge_skip={'N': skipA})
        foundry_hall(B, doors={'S': {'big': [7], 'small': [3], 'pipe_h': [1]}, 'N': {'big': [1]}},
                     pipes=[('S', 5)], ac=[('S', 9, 13.0)], bridge_skip={'S': skipA})
        # the conveyor bridge: 4 m modules along the span, north-south, underside 20, walk top 24 = the roofs
        y = 40.0
        while y < 64 - 1e-6:
            put('conveyor-bridge', bx, y, 20.0, rot=90, pal='bridge'); y += 4
        COUNT['conveyor-bridge (ASSET-085)'] = COUNT.pop('conveyor-bridge')
        ground(-60, -60, 110, 160, STATE['night']); scale_person(10, 52)
        for x in (8, 40): lamp(x, 45, rot=90)
        for x in (20,): lamp(x, 59, rot=90)
        return dict(street=((40, 52, 12), 58, -102, 6, 22), above=((24, 52, 12), 150, -36, 46, 28))

    def ex_tenement():
        fp = (0, 0, 24, 20)
        housing(fp, 'tenement', 5)
        ground(-50, -50, 70, 70, STATE['night']); scale_person(-2, -5)
        lamp(12, -10, rot=90)
        return dict(street=((12, 0, 9), 46, -34, 9, 22), above=((12, 10, 8), 80, -40, 42, 28))

    def ex_workshop():
        fp = (0, 0, 16, 12)
        housing(fp, 'workshop', 2)
        ground(-40, -40, 60, 50, STATE['night']); scale_person(-2, -4)
        lamp(8, -9, rot=90)
        return dict(street=((8, 0, 5), 34, -34, 8, 22), above=((8, 6, 4), 55, -40, 42, 28))

    BUILD = {'hall': ex_hall, 'shed': ex_shed, 'smelter': ex_smelter, 'scalehouse': ex_scalehouse, 'street': ex_street,
             'tenement': ex_tenement, 'workshop': ex_workshop}

    def examples():
        meta = {}
        mp = os.path.join(OUT, 'examples.json')
        if os.path.exists(mp): meta = json.load(open(mp))
        for name in EXAMPLES:
            if ONLY and name not in ONLY: continue
            for light in LIGHTS:
                night = light == 'night'
                STATE['night'] = night
                clear_scene()
                setup_render((1500, 1000), night)
                sun(night)
                views = BUILD[name]()
                for vname, (tgt, dist, yaw, pitch, lens) in views.items():
                    camera(tgt, dist, yaw, pitch, lens=lens)
                    render(os.path.join(OUT, 'ex-%s-%s-%s.png' % (name, light, vname)))
                meta[name] = {'title': TITLES[name], 'pieces': dict(sorted(COUNT.items()))}
                json.dump(meta, open(mp, 'w'), indent=1)

    # ---- overview: one strip render per row, ortho at a fixed px per metre ----
    PXM = 50.0
    WIDTH = 3000

    def overview():
        anchors = {}
        for elev in (False, True):
            for rkey, title, scale, ids in ROWS:
                STATE['night'] = False
                clear_scene()
                setup_render((WIDTH, 400), False, samples=32, line=1.3, transparent=True)
                sun(False)
                x = 4.0; placed = []
                for pid in ids:
                    t = PIECES[pid]
                    w = t['w']
                    ob = put(pid, x, 0, 0, pal='roof' if pid == 'sawtooth-roof-segment' else 'hall', sx=scale, sy=scale, sz=scale,
                             glow=0.7)
                    placed.append((pid, x, w * scale, ob))
                    x = math.ceil((x + w * scale + 1.5 * scale) / 4.0) * 4.0
                rowlen = x
                if elev:
                    top = max(PIECES[p]['h'] for p in ids) * scale + 1.0
                    top = math.ceil(top)
                    bd = plane('backdrop', -2, 0.6, rowlen + 2, 0.6, 0, grid_mat('backdrop', '#ece4d4', '#b9ae98', 4.0, 0.05, minor='#ddd4c2'))
                    me = bd.data; me.vertices[2].co.z = top; me.vertices[3].co.z = top
                    me.vertices[0].co.y = me.vertices[1].co.y = me.vertices[2].co.y = me.vertices[3].co.y = 2.0
                plane('floor', -2, -(10 if rkey == 'roof' else 4) * (1 if scale == 1 else 1.5), rowlen + 2, 2.5, 0, grid_mat('floor', '#e8e0cf', '#a89c86', 4.0, 0.05))
                person(1.2, -1.5, flat_mat('person', '#2a2d48'))
                # camera: fixed angle, ortho width from px per metre; height from the projected bounds
                if elev: yaw, pitch = 0.0, 0.0
                else: yaw, pitch = -20.0, 20.0
                cam = camera((0, 0, 0), 300, yaw, pitch, ortho=WIDTH / PXM)
                bpy.context.view_layer.update()
                mw = cam.matrix_world.inverted()
                pts = []
                for pid, px, w, ob in placed:
                    for v in ob.bound_box:
                        pts.append(mw @ (ob.matrix_world @ Vector(v)))
                for v in ((-2, -(10 if rkey == 'roof' else 4) * (1 if scale == 1 else 1.5), 0), (rowlen + 2, 2.5, 0), (-2, 2.5, 0), (1.2, -1.5, 1.8)) + (((-2, 2, top), (rowlen + 2, 2, top)) if elev else ()):
                    pts.append(mw @ Vector(v))
                minx = min(p.x for p in pts); maxx = max(p.x for p in pts)
                miny = min(p.y for p in pts); maxy = max(p.y for p in pts)
                margin = 1.2
                hgt_m = (maxy - miny) + 2 * margin + 1.0
                res_y = int(round(hgt_m * PXM))
                sc.render.resolution_y = res_y
                ow = WIDTH / PXM
                # shift so the row's left edge sits at the image's left margin
                cx = minx - margin + ow / 2; cy = (maxy + miny) / 2 - 0.5
                cam.location = cam.matrix_world @ Vector((cx, cy, 0))
                bpy.context.view_layer.update()
                if (maxx - minx) + 2 * margin > ow: print('WARNING row too wide', rkey)
                row = []
                for pid, px, w, ob in placed:
                    t = PIECES[pid]
                    rel = t.get('relief', 0.3) if not t.get('roof') else 0.0
                    p = world_to_camera_view(sc, cam, Vector((px + w / 2, -0.6 * scale - (rel if rel < 1 else 0.5) * scale, 0)))
                    row.append([pid, p.x * WIDTH, (1 - p.y) * res_y])
                key = ('elev-' if elev else 'ov-') + rkey
                anchors[key] = {'title': title, 'h': res_y, 'pieces': row}
                render(os.path.join(OUT, key + '.png'))
                json.dump(anchors, open(os.path.join(OUT, 'overview.json'), 'w'), indent=1)

    if mode == 'overview': overview()
    elif mode == 'examples': examples()
    else: raise SystemExit('mode: overview | examples')


# --------------------------------------------------------------------------------------------------------------------
# Compose side (system Python with PIL)
# --------------------------------------------------------------------------------------------------------------------
def compose(src):
    from PIL import Image, ImageDraw, ImageFont
    os.makedirs(DRAFTS, exist_ok=True)
    ff = None
    for f in ('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', '/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf'):
        if os.path.exists(f): ff = f; break
    bold = ff.replace('DejaVuSans.ttf', 'DejaVuSans-Bold.ttf') if ff else None
    F = lambda s, b=False: ImageFont.truetype(bold if (b and bold and os.path.exists(bold)) else ff, s) if ff else ImageFont.load_default()
    INK, GREY, PAPER = (24, 22, 34), (90, 86, 100), (244, 236, 220)

    def label(t):
        pid = t
        p = PIECES[pid]
        tag = (' *' if p.get('pending_id') else '') + (' (P)' if p.get('source') else '')
        if p.get('roof') and p.get('depth') and p['h'] > 0.05: size = '%g x %g x %g m' % (p['w'], p['depth'], p['h'])
        elif p.get('roof') and p.get('depth'): size = '%g x %g m, flat' % (p['w'], p['depth'])
        else: size = '%g x %g m, %g out' % (p['w'], p['h'], p['relief'])
        tri = 'LOD0 %d tris' % p['tri0'] + (', LOD1 %d' % p['tri1'] if p.get('tri1') else '')
        return pid + tag, size, tri

    meta = json.load(open(os.path.join(src, 'overview.json')))
    for prefix, outname, head in (('ov-', 'r3-overview-sheet.png', '3/4 view'), ('elev-', 'r3-overview-elevations.png', 'front elevation, 1 m and 4 m grid behind')):
        blocks = []
        for rkey, title, scale, ids in ROWS:
            k = prefix + rkey
            if k not in meta: continue
            im0 = Image.open(os.path.join(src, k + '.png')).convert('RGBA')
            im = Image.new('RGBA', im0.size, PAPER + (255,)); im.alpha_composite(im0); im = im.convert('RGB')
            blocks.append((title, im, meta[k]['pieces']))
        W = max(b[1].width for b in blocks)
        LABEL_H, TITLE_H = 92, 54
        H = 150 + sum(TITLE_H + b[1].height + LABEL_H for b in blocks) + 70
        sheet = Image.new('RGB', (W, H), PAPER); d = ImageDraw.Draw(sheet)
        d.text((30, 24), 'Foundry Belt city kit, set f: every piece (ASSET-081, review, not canon)', fill=INK, font=F(46, True))
        d.text((30, 86), ('%s, plain daylight. Hall colours by role: walls warm rust-brown #94775f, trim #5e4536, roof Rust on the atlas roof strip, '
                          'glow amber #ffb82a (working), glass dark. Floor grid 4 m (the bay). Figure 1.8 m. * pending id, (P) Quaternius pack, CC0.') % head,
               fill=GREY, font=F(24))
        y = 150
        for title, im, pcs in blocks:
            d.text((30, y + 10), title, fill=INK, font=F(30, True)); y += TITLE_H
            sheet.paste(im, (0, y))
            last_right = -1e9
            for pid, ax, ay in pcs:
                a, b, c = label(pid)
                yy = y + im.height + 6
                x = int(ax)
                tw = max(d.textlength(a, font=F(22, True)), d.textlength(b, font=F(20)), d.textlength(c, font=F(20)))
                x = max(10, min(W - tw - 10, x - tw / 2), last_right + 18)
                last_right = x + tw
                d.line([(int(ax), int(y + ay) + 4), (int(ax), yy)], fill=(150, 140, 125), width=2)
                d.text((x, yy + 2), a, fill=INK, font=F(22, True))
                d.text((x, yy + 30), b, fill=GREY, font=F(20))
                d.text((x, yy + 56), c, fill=GREY, font=F(20))
            y += im.height + LABEL_H
        d.text((30, H - 50), 'Rendered from the GLBs in unity/Assets/Hardlight/Art/Meshes/FoundryKit/ by art/hardlight/kit/foundry/render_overview.py '
               '(Blender 5.3, Cycles, Freestyle ink). Landmarks (ASSET-085) have their own sheet; three appear in the examples.', fill=GREY, font=F(20))
        sheet.save(os.path.join(DRAFTS, outname), optimize=True)
        print('wrote', outname, sheet.size)

    # examples: one file per example and light, both views side by side
    em = json.load(open(os.path.join(src, 'examples.json')))
    thumbs = []
    for name in EXAMPLES:
        if name not in em: continue
        for light in ('day', 'night'):
            a = os.path.join(src, 'ex-%s-%s-street.png' % (name, light)); b = os.path.join(src, 'ex-%s-%s-above.png' % (name, light))
            if not (os.path.exists(a) and os.path.exists(b)): continue
            A, B = Image.open(a).convert('RGB'), Image.open(b).convert('RGB')
            top = 110
            sheet = Image.new('RGB', (A.width + B.width + 30, top + A.height + 20), PAPER); d = ImageDraw.Draw(sheet)
            d.text((24, 16), '%s, %s light (ASSET-081 kit, review)' % (em[name]['title'], 'day' if light == 'day' else 'night: amber windows, sodium street light'),
                   fill=INK, font=F(38, True))
            d.text((24, 66), 'left: 3/4 view at street-camera height     right: from above', fill=GREY, font=F(24))
            sheet.paste(A, (10, top)); sheet.paste(B, (A.width + 20, top))
            p = os.path.join(DRAFTS, 'r3-example-%s-%s.png' % (name, light))
            sheet.save(p, optimize=True); print('wrote', os.path.basename(p), sheet.size)
            thumbs.append((name, light, A, B))

    # contact sheet: rows of examples, day street | night street | day above, with piece lists
    names = [n for n in EXAMPLES if n in em]
    TW, TH = 720, 480
    LIST_W = 820
    rowh = TH + 20
    W = 3 * TW + 40 + LIST_W
    H = 130 + len(names) * (rowh + 10) + 20
    sheet = Image.new('RGB', (W, H), PAPER); d = ImageDraw.Draw(sheet)
    d.text((24, 20), 'Foundry kit examples, built only from kit pieces (ASSET-081 set f; housing ASSET-086; landmarks ASSET-085)', fill=INK, font=F(40, True))
    d.text((24, 76), 'Columns: day street view | night street view | day from above. Recipes: design/city-planning.md section 13. '
           'Grey box = the building\'s voxel mass behind the skins.', fill=GREY, font=F(22))
    y = 130
    for name in names:
        imgs = {}
        for light in ('day', 'night'):
            for v in ('street', 'above'):
                p = os.path.join(src, 'ex-%s-%s-%s.png' % (name, light, v))
                if os.path.exists(p): imgs[(light, v)] = Image.open(p).convert('RGB')
        x = 10
        for k in (('day', 'street'), ('night', 'street'), ('day', 'above')):
            if k in imgs:
                im = imgs[k]; im = im.resize((TW, int(TW * im.height / im.width)))
                sheet.paste(im.crop((0, 0, TW, TH)), (x, y))
            x += TW + 10
        tx = 3 * TW + 40
        d.text((tx, y + 4), em[name]['title'], fill=INK, font=F(28, True))
        lines = []
        for pid, n in em[name]['pieces'].items():
            lines.append('%s x%d' % (pid, n))
        # wrap the piece list into the column
        cur, yy = '', y + 46
        fnt = F(19)
        for part in lines:
            t = (cur + ',  ' + part) if cur else part
            if d.textlength(t, font=fnt) > LIST_W - 30:
                d.text((tx, yy), cur, fill=GREY, font=fnt); yy += 26; cur = part
            else: cur = t
        if cur: d.text((tx, yy), cur, fill=GREY, font=fnt)
        y += rowh + 10
    sheet.save(os.path.join(DRAFTS, 'r3-examples-contact.png'), optimize=True)
    print('wrote r3-examples-contact.png', sheet.size)


if __name__ == '__main__':
    if '--compose' in sys.argv:
        compose(sys.argv[sys.argv.index('--compose') + 1])
    else:
        blender_main(sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['overview'])
