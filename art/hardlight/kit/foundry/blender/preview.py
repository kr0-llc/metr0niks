"""Render the Foundry kit preview: one tile per piece (LOD0 left, LOD1 right) and one assembled hall face.

  blender -b -P art/hardlight/kit/foundry/blender/preview.py -- --out /tmp/kitprev
  python3 art/hardlight/kit/foundry/blender/compose_sheet.py /tmp/kitprev

Cycles on the CPU (runs headless), an unlit role shader: the atlas value times the role colour (sample Foundry hall
recipe: slate mass, rust trim, WinWarm glow (r4: the proposed kit amber #ffa940), dark slate glass), a fixed fake light so relief reads, Freestyle for the ink
line. Back faces render magenta, so a flipped face shows at once.
"""
import math, os, sys
import bpy
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit_common as K
import build_kit as B

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = argv[argv.index('--out') + 1] if '--out' in argv else '/tmp/kitprev'
os.makedirs(OUT, exist_ok=True)

MASS, TRIM, GLOW, GLASS = '#3b4f7a', '#9c4a2e', '#ffa940', '#1d2740'
PAPER = '#f4ecdc'


def srgb(h, a=1.0):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    lin = [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]
    return (*lin, a)


def material():
    m = bpy.data.materials.new('kit-preview'); m.use_nodes = True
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
    c = mix(sep.outputs['Blue'], c, rgb(GLOW))
    tex = N('ShaderNodeTexImage')
    tex.image = bpy.data.images.load(os.path.join(K.REPO, 'art', 'hardlight', 'kit', 'foundry', 'foundry-kit-f-trim.jpg'))
    tex.interpolation = 'Linear'
    uv = N('ShaderNodeUVMap'); uv.uv_map = 'UVMap'; Lk(uv.outputs['UV'], tex.inputs['Vector'])
    c = mix(1.0, c, tex.outputs['Color'], 'MULTIPLY')
    # fake light: N . L mapped to 0.6 .. 1.05, skipped on glow
    geo = N('ShaderNodeNewGeometry'); dot = N('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'
    Lk(geo.outputs['Normal'], dot.inputs[0]); dot.inputs[1].default_value = (-0.45, -0.6, 0.66)
    mr = N('ShaderNodeMapRange'); Lk(dot.outputs['Value'], mr.inputs['Value'])
    mr.inputs['From Min'].default_value = -1; mr.inputs['To Min'].default_value = 0.55; mr.inputs['To Max'].default_value = 1.08
    shade = N('ShaderNodeMix'); shade.data_type = 'RGBA'; Lk(sep.outputs['Blue'], shade.inputs['Factor'])
    sh = N('ShaderNodeCombineColor')
    for k in ('Red', 'Green', 'Blue'): Lk(mr.outputs['Result'], sh.inputs[k])
    Lk(sh.outputs['Color'], shade.inputs[6]); shade.inputs[7].default_value = (1.25, 1.25, 1.25, 1)
    c = mix(1.0, c, shade.outputs[2], 'MULTIPLY')
    c = mix(geo.outputs['Backfacing'], c, rgb('#ff00ff'))
    Lk(c, em.inputs['Color']); Lk(em.outputs['Emission'], out.inputs['Surface'])
    return m


def scene_setup(res):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 8; sc.cycles.use_denoising = False
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.view_settings.view_transform = 'Standard'
    sc.world = sc.world or bpy.data.worlds.new('w'); sc.world.use_nodes = True
    sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = srgb(PAPER)
    sc.render.film_transparent = False
    sc.render.use_freestyle = True; sc.render.line_thickness_mode = 'ABSOLUTE'; sc.render.line_thickness = 2.2
    vl = sc.view_layers[0]; vl.use_freestyle = True
    fs = vl.freestyle_settings; fs.crease_angle = math.radians(140)
    ls = fs.linesets[0] if fs.linesets else fs.linesets.new('ink')
    ls.select_silhouette = ls.select_border = ls.select_crease = True
    ls.linestyle.color = (0.04, 0.04, 0.07); ls.linestyle.thickness = 2.2
    return sc


def camera(sc, target, dist, ortho, yaw=-28, pitch=14):
    cam = bpy.data.objects.get('cam')
    if cam is None:
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    sc.camera = cam
    yaw, pitch = math.radians(yaw), math.radians(pitch)
    d = (math.sin(yaw) * math.cos(pitch), -math.cos(yaw) * math.cos(pitch), math.sin(pitch))
    cam.location = (target[0] + d[0] * dist, target[1] + d[1] * dist, target[2] + d[2] * dist)
    look = (target[0] - cam.location[0], target[1] - cam.location[1], target[2] - cam.location[2])
    from mathutils import Vector
    cam.rotation_euler = Vector(look).to_track_quat('-Z', 'Y').to_euler()
    if ortho:
        cam.data.type = 'ORTHO'; cam.data.ortho_scale = ortho
    else:
        cam.data.type = 'PERSP'; cam.data.lens = 28
    cam.data.clip_end = 1000
    return cam


def place(p, ox, oy, oz=0.0, sy=1.0, mat=None, rotz=0.0):
    ob = p.to_object(p.id)
    ob.location = (ox, -oz, oy); ob.scale = (1, 1, sy); ob.rotation_euler = (0, 0, rotz)
    ob.data.materials.append(mat)
    return ob


def tiles(mat):
    sc = scene_setup((560, 560))
    only = argv[argv.index('--only') + 1].split(',') if '--only' in argv else None
    for pid, fn in B.PIECES.items():
        if only and pid not in only: continue
        K.clear_scene()
        p0 = fn(0); p1 = fn(1)
        roof = p0.roof
        gap = 1.0 + 0.3 * p0.w
        place(p0, 0, 0, mat=mat)
        if p1: place(p1, p0.w + gap, 0, mat=mat)
        span = p0.w * (2 if p1 else 1) + (gap if p1 else 0)
        size = max(span, p0.h * (1.0 if not roof else 1.6), (p0.depth or 0) * 0.9)
        if p0.relief > 1.0 and not roof: size = max(size, p0.relief * 1.2, p0.h * 1.3)   # canopy-post: authored out under the canopy
        tgt = (span / 2, -(p0.depth or p0.relief) / 2, p0.h / 2)
        camera(sc, tgt, 60, size * 1.08, yaw=-24 if not roof else -30, pitch=14 if not roof else 34)
        sc.render.filepath = os.path.join(OUT, 'tile-%s.png' % pid)
        bpy.ops.render.render(write_still=True)
        print('tile', pid)


def assembly(mat):
    """A hall face: corner piers, base with roller door, personnel door and blank base, the furnace
    band over the doors, a mass-only floor, the top band with the cornice, a buttress, a downpipe stack, a canopy, and four rows of teeth behind."""
    sc = scene_setup((1600, 900))
    K.clear_scene()
    sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = srgb('#4a4f7e')
    P = B.PIECES
    H = 20.0                                       # base 8 + floor 4 + furnace floor 4 + top band 4
    for x in (0, 19):                              # corner-pier-3 at each end, stretched to 20 m
        place(P['corner-pier-3'](0), x, 0, sy=H / 16.0, mat=mat)
    place(P['door-metal-side'](0), 3, 0, mat=mat)                # round 3: the pack side door bay
    place(P['bay-loading-door'](0), 7, 0, mat=mat)
    place(P['bay-loading-door-4'](0), 15, 0, mat=mat)
    # round 2 hall recipe (a tall plain shed, concept A): the furnace band on the first middle floor, straight over the
    # doors; a mass-only floor above it; the top band; the cornice
    for i, pid in enumerate(('bay-blank', 'bay-plated', 'bay-blank', 'bay-window-deep')):
        place(P[pid](0), 3 + 4 * i, 12, mat=mat)
    for i in range(4):
        place(P['bay-furnace-band'](0), 3 + 4 * i, 8, mat=mat)
        place(P['bay-blank'](0), 3 + 4 * i, 16, sy=0.75, mat=mat)
        place(P['cornice'](0), 3 + 4 * i, 19, mat=mat)
    place(P['pier-buttress'](0), 6.5, 0, sy=H / 16.0, mat=mat)
    for k in range(5):
        place(P['pipe-run'](0), 14.5, 4 * k, mat=mat)
    place(P['canopy'](0), 15, 3.3, mat=mat)
    # round 3 pack clutter: posts under the canopy, a wall AC on a middle bay, a riser on the bay line at x 3, drain and manhole
    for x in (15, 18):
        place(P['canopy-post'](0), x, 0, sy=(3.3 + 0.62) / 3.0, mat=mat)
    place(P['wall-ac'](0), 12.5, 13.3, mat=mat)
    for k in range(3):
        place(P['pipe-stack'](0), 2.6, 8 + 4 * k, mat=mat)
    place(P['drain'](0), 9.5, 0, oz=1.2, mat=mat)
    place(P['manhole'](0), 12, 0, oz=4.0, mat=mat)
    # the hall's voxel mass behind the skins (what the kit sits on), flat slate, so the roof is not seen from below
    import bmesh
    me = bpy.data.meshes.new('hall'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
    hall = bpy.data.objects.new('hall', me); sc.collection.objects.link(hall)
    hall.location = (11, 18.0 + 0.01, H / 2 - 0.01); hall.scale = (21.98, 36, H - 0.02)
    hm = bpy.data.materials.new('hall'); hm.use_nodes = True
    hm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = srgb('#2a3756')
    hm.node_tree.nodes['Principled BSDF'].inputs['Emission Color'].default_value = srgb('#2a3756')
    hm.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 1.0
    me.materials.append(hm)
    # roof: a 4 m flat ring behind the cornice, then teeth with their glazing toward the street
    for row in range(3):
        for i in range(5):
            place(P['sawtooth-roof-segment'](0), 1 + 4 * i, H, oz=-(4 + 8 + 8 * row), mat=mat)
    place(P['roof-ac-cluster'](0), 2, H, oz=-3.5, mat=mat)
    camera(sc, (11, 6, 11), 46, None, yaw=-32, pitch=6)
    sc.render.filepath = os.path.join(OUT, 'assembly-street.png'); bpy.ops.render.render(write_still=True)
    camera(sc, (11, 14, 14), 70, None, yaw=-38, pitch=32)
    sc.render.filepath = os.path.join(OUT, 'assembly-high.png'); bpy.ops.render.render(write_still=True)
    print('assembly done')


if __name__ == '__main__':
    mat = material()
    if '--no-tiles' not in argv: tiles(mat)
    if '--no-assembly' not in argv: assembly(mat)
