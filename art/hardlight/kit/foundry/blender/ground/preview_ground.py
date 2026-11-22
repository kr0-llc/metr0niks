"""Render the ASSET-094 preview: the 8 x 8 zone sampler (compose_ground.py layout) with the ground pieces, an 8 m mech
block and a 2 m person, at the gameplay camera (19 m back, 7.5 m up, 12 deg down, FOV 60 vertical) and top-down, day
and night; and one tile per piece.

  python3 art/hardlight/kit/foundry/blender/ground/compose_ground.py layout <dir>
  blender -b -P art/hardlight/kit/foundry/blender/ground/preview_ground.py -- --out <dir>
  python3 art/hardlight/kit/foundry/blender/ground/compose_ground.py sheet <dir>

Cycles CPU, unlit: the ground is an emission of the composited texture; pieces use the role shader (mass concrete,
trim Ochre for the hazard bands) times the F atlas, a fixed fake light, Freestyle ink on the pieces.
"""
import math, os, sys
import bpy
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE)); sys.path.insert(0, HERE)
import kit_common as K
import build_ground as B

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = argv[argv.index('--out') + 1]
MASS, TRIM, GLOW, GLASS = '#6d675f', '#d6a75c', '#ffa940', '#1d2740'


def srgb(h, a=1.0):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return (*[x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c], a)


def emit_mat(name, colour=None, image=None):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial'); em = nt.nodes.new('ShaderNodeEmission')
    if image:
        tex = nt.nodes.new('ShaderNodeTexImage'); tex.image = bpy.data.images.load(image); tex.interpolation = 'Cubic'
        tex.name = 'tex'
        nt.links.new(tex.outputs['Color'], em.inputs['Color'])
    else:
        em.inputs['Color'].default_value = srgb(colour)
    nt.links.new(em.outputs['Emission'], out.inputs['Surface'])
    return m


def role_mat():
    m = bpy.data.materials.new('roles'); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; Lk = nt.links.new
    out = N('ShaderNodeOutputMaterial'); em = N('ShaderNodeEmission')
    ca = N('ShaderNodeVertexColor'); ca.layer_name = 'Color'
    sep = N('ShaderNodeSeparateColor'); Lk(ca.outputs['Color'], sep.inputs['Color'])
    def rgb(h):
        n = N('ShaderNodeRGB'); n.outputs[0].default_value = srgb(h); return n.outputs[0]
    def mix(fac, a, b, blend='MIX'):
        n = N('ShaderNodeMix'); n.data_type = 'RGBA'; n.blend_type = blend
        if isinstance(fac, float): n.inputs['Factor'].default_value = fac
        else: Lk(fac, n.inputs['Factor'])
        Lk(a, n.inputs[6]); Lk(b, n.inputs[7]); return n.outputs[2]
    c = mix(sep.outputs['Red'], rgb(GLASS), rgb(MASS))
    c = mix(sep.outputs['Green'], c, rgb(TRIM))
    tex = N('ShaderNodeTexImage')
    tex.image = bpy.data.images.load(os.path.join(K.REPO, 'art', 'hardlight', 'kit', 'foundry', 'foundry-kit-f-trim.jpg'))
    uv = N('ShaderNodeUVMap'); uv.uv_map = 'UVMap'; Lk(uv.outputs['UV'], tex.inputs['Vector'])
    c = mix(1.0, c, tex.outputs['Color'], 'MULTIPLY')
    geo = N('ShaderNodeNewGeometry'); dot = N('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'
    Lk(geo.outputs['Normal'], dot.inputs[0]); dot.inputs[1].default_value = (-0.45, -0.6, 0.66)
    mr = N('ShaderNodeMapRange'); Lk(dot.outputs['Value'], mr.inputs['Value'])
    mr.inputs['From Min'].default_value = -1; mr.inputs['To Min'].default_value = 0.55; mr.inputs['To Max'].default_value = 1.08
    sh = N('ShaderNodeCombineColor')
    for k in ('Red', 'Green', 'Blue'): Lk(mr.outputs['Result'], sh.inputs[k])
    c = mix(1.0, c, sh.outputs['Color'], 'MULTIPLY')
    night = N('ShaderNodeRGB'); night.name = 'night'; night.outputs[0].default_value = (1, 1, 1, 1)
    c = mix(1.0, c, night.outputs[0], 'MULTIPLY')
    c = mix(geo.outputs['Backfacing'], c, rgb('#ff00ff'))
    Lk(c, em.inputs['Color']); Lk(em.outputs['Emission'], out.inputs['Surface'])
    return m


def setup(res):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 6; sc.cycles.use_denoising = False
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.view_settings.view_transform = 'Standard'
    sc.world = sc.world or bpy.data.worlds.new('w'); sc.world.use_nodes = True
    sc.render.use_freestyle = True; sc.render.line_thickness_mode = 'ABSOLUTE'; sc.render.line_thickness = 2.0
    vl = sc.view_layers[0]; vl.use_freestyle = True
    fs = vl.freestyle_settings; fs.crease_angle = math.radians(140)
    ls = fs.linesets[0] if fs.linesets else fs.linesets.new('ink')
    ls.select_silhouette = ls.select_border = ls.select_crease = True
    ls.select_by_collection = True
    ls.linestyle.color = (0.04, 0.04, 0.07); ls.linestyle.thickness = 2.0
    return sc, ls


def cam(sc):
    c = bpy.data.objects.get('cam')
    if c is None:
        c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(c)
    sc.camera = c; c.data.clip_end = 2000
    return c


def quad(name, x0, y0, x1, y1, z, mat, coll):
    me = bpy.data.meshes.new(name)
    me.from_pydata([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], [], [(0, 1, 2, 3)])
    uv = me.uv_layers.new(name='UVMap')
    for i, t in enumerate([(0, 0), (1, 0), (1, 1), (0, 1)]): uv.data[i].uv = t
    ob = bpy.data.objects.new(name, me); coll.objects.link(ob); me.materials.append(mat)
    return ob


def cube(name, x0, x1, y0, y1, z0, z1, mat, coll):
    import bmesh
    me = bpy.data.meshes.new(name); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); coll.objects.link(ob)
    ob.location = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); ob.scale = (x1 - x0, y1 - y0, z1 - z0)
    me.materials.append(mat)
    return ob


def put(pid, x, y, rotz=0.0, mat=None, coll=None):
    """Place a ground piece: its lower-left footprint corner at world (x, y); piece +x along world X, piece +z across
    to world -Y (kit_common maps piece (x, y, z) to Blender (x, -z, y)), then rotated by rotz about its origin."""
    p = B.PIECES[pid](0)
    ob = p.to_object(pid)
    for c in ob.users_collection: c.objects.unlink(ob)
    coll.objects.link(ob)
    ob.location = (x, y, 0); ob.rotation_euler = (0, 0, rotz); ob.data.materials.append(mat)
    return ob


def scene(mat):
    sc = bpy.context.scene
    ink = bpy.data.collections.new('inked'); sc.collection.children.link(ink)
    flat = bpy.data.collections.new('flat'); sc.collection.children.link(flat)
    gday = emit_mat('ground', image=os.path.join(OUT, 'ground-day.png'))
    quad('ground', 0, 0, 64, 64, 0, gday, flat)
    skirt = emit_mat('skirt', '#57524d')
    quad('skirtN', -40, 64, 104, 200, -0.01, skirt, flat); quad('skirtS', -40, -60, 104, 0, -0.01, skirt, flat)
    quad('skirtW', -40, 0, 0, 64, -0.01, skirt, flat)
    water = emit_mat('water', '#16202c'); quad('water', 64, 0, 104, 64, -0.6, water, flat)
    hall = emit_mat('hall', '#5a4038'); door = emit_mat('door', '#2a2a30')
    cube('hall', -16, 0, -8, 40, 0, 16, hall, ink)                       # a hall face on the west edge
    cube('door', -0.3, 0.05, 0.4, 7.6, 1.5, 7.5, door, flat)             # its loading door over the ramp
    mech = emit_mat('mech', '#e8a07e'); person = emit_mat('person', '#38e1ff')
    cube('mech', 34.0, 38.0, 20.5, 23.5, 0, 8.0, mech, ink)              # 8 m mech block, crew salmon
    cube('person', 40.2, 40.8, 22.0, 22.4, 0, 2.0, person, ink)          # 2 m person
    # pieces (rotations: the ramp's threshold side z = 0 on the hall face at X = 0, its foot at X = 8)
    put('loading-ramp', 0, 0, math.radians(90), mat, ink)
    put('trench-end', 4 + 1.2, 32.0 + 1.2, math.radians(-90), mat, ink)      # closes the wall trench at the apron
    put('plinth-4x8', 14, 24, 0, mat, ink)
    put('plinth-4x4', 18, 12, 0, mat, ink)
    for x, y in ((49.5, 6.5), (49.5, 14.5), (49.5, 22.5)): put('bolt-plate', x, y, 0, mat, ink)   # pipe-rack leg footings
    put('pump-stub', 50.5, 26.0, 0, mat, ink)
    put('buffer-stop', 52 - 1.3, 49.2, 0, mat, ink)   # the track along +Y ends here (row 5 top), its +z face toward the track
    for y in (50, 56, 62): put('bollard', 62.5, y, 0, mat, ink)
    return gday, flat


def render(sc, path):
    sc.render.filepath = path; bpy.ops.render.render(write_still=True); print('rendered', path)


def set_night(on, gday, mat):
    tex = gday.node_tree.nodes['tex']
    tex.image = bpy.data.images.load(os.path.join(OUT, 'ground-night.png' if on else 'ground-day.png'))
    mat.node_tree.nodes['night'].outputs[0].default_value = (0.42, 0.40, 0.48, 1) if on else (1, 1, 1, 1)
    for n, d, nt in (('hall', '#5a4038', '#241c22'), ('skirt', '#57524d', '#1e1e26'), ('mech', '#e8a07e', '#7a5a52'),
                     ('water', '#16202c', '#0b0f16'), ('person', '#38e1ff', '#38e1ff')):
        bpy.data.materials[n].node_tree.nodes['Emission'].inputs['Color'].default_value = srgb(nt if on else d)
    bpy.context.scene.world.node_tree.nodes['Background'].inputs['Color'].default_value = srgb('#141826' if on else '#b9c0c8')


def main():
    K.clear_scene()
    sc, ls = setup((1600, 900))
    mat = role_mat()
    gday, flat = scene(mat)
    ls.collection = bpy.data.collections['inked']
    c = cam(sc)
    # gameplay camera: behind the mech (36, 22) looking +Y, 19 m back, 7.5 m up, pitch 12 down, FOV 60 vertical
    c.data.type = 'PERSP'; c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(60)
    c.location = (36, 22 - 19, 7.5); c.rotation_euler = (math.radians(90 - 12), 0, 0)
    for night in (False, True):
        set_night(night, gday, mat); render(sc, os.path.join(OUT, 'game-%s.png' % ('night' if night else 'day')))
    sc.render.resolution_x = sc.render.resolution_y = 1400
    c.data.type = 'ORTHO'; c.data.ortho_scale = 80; c.location = (28, 32, 120); c.rotation_euler = (0, 0, 0)
    for night in (False, True):
        set_night(night, gday, mat); render(sc, os.path.join(OUT, 'top-%s.png' % ('night' if night else 'day')))
    # piece tiles
    set_night(False, gday, mat)
    for ob in list(bpy.data.objects):
        if ob.name != 'cam': bpy.data.objects.remove(ob, do_unlink=True)
    sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = srgb('#f4ecdc')
    sc.render.resolution_x = sc.render.resolution_y = 560
    for pid in B.PIECES:
        for ob in list(bpy.data.objects):
            if ob.name != 'cam': bpy.data.objects.remove(ob, do_unlink=True)
        ob = put(pid, 0, 0, 0, mat, bpy.data.collections['inked'])
        p = B.PIECES[pid](0)
        tgt = Vector((p.w / 2, -p.depth / 2, p.h / 2)); size = max(p.w, p.depth, p.h * 1.6) * 1.35
        yaw, pitch = math.radians(-35), math.radians(32)
        d = Vector((math.sin(yaw) * math.cos(pitch), -math.cos(yaw) * math.cos(pitch), math.sin(pitch)))
        c.location = tgt + d * 60; c.rotation_euler = (tgt - c.location).to_track_quat('-Z', 'Y').to_euler()
        c.data.type = 'ORTHO'; c.data.ortho_scale = size
        render(sc, os.path.join(OUT, 'piece-%s.png' % pid))


main()
