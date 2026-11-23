"""Contact sheet of the pass C whole kit buildings (headless Blender 5.3, Workbench, vertex colour, outline).

    blender -b --python art/hardlight/kit/kitbash/blender/shape_sheet.py -- <out.png> [--voxels]

Lays out every uc-kit-bldg-*.glb from shape-report.json in rows by role, an 8 m mech block (3 x 3 x 8, pink) beside each row for
scale, labels under each building. --voxels also stands the baked voxel proxy (UcKitShapes.g.cs runs) behind each mesh.
"""
import bpy, bmesh, os, sys, json, math, base64, re
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
MESH = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Art', 'Meshes', 'UndercityKit', 'bldg')
REPORT = os.path.join(REPO, 'art', 'hardlight', 'kit', 'kitbash', 'shape-report.json')
GCS = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Gen', 'Kit', 'UcKitShapes.g.cs')
INK = {2: 0xc8c2b4, 3: 0xf1e6d0, 4: 0xd9d6d0, 5: 0x5a5f8a, 6: 0x8a93a3, 7: 0xa8674a, 8: 0xd6a75c, 10: 0x4f8f8a, 11: 0xb8d4dc,
       12: 0xbcb6aa, 13: 0x6f6f80, 14: 0x4a4a5a, 27: 0xc24cd6}

argv = sys.argv[sys.argv.index('--') + 1:]
out = argv[0]; voxels = '--voxels' in argv
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
rep = json.load(open(REPORT))['shapes']
runs = dict(re.findall(r'Key = "([^"]+)".*?Runs = "([^"]*)"', open(GCS).read(), re.S))


def mat(name, rgb):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.diffuse_color = (*rgb, 1); return m


def box(x0, y0, z0, sx, sy, sz, m):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x0 + sx / 2, y0 + sy / 2, z0 + sz / 2))
    o = bpy.context.active_object; o.scale = (sx, sy, sz); o.data.materials.append(m); return o


def srgb_to_lin(u):
    c = [((u >> s) & 255) / 255.0 for s in (16, 8, 0)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def proxy(key, W, D, H, ox, oy):
    """The voxel runs as one mesh of exposed cell faces with vertex colour. Blender frame: Unity x = -X, Unity z = -Y."""
    raw = base64.b64decode(runs[key]); i = 0
    g = {}
    for lz in range(D):
        for lx in range(W):
            n = raw[i]; i += 1
            for _ in range(n):
                y0, y1, k = raw[i], raw[i + 1], raw[i + 2]; i += 3
                for yy in range(y0, y1): g[(lx, lz, yy)] = k
    bm = bmesh.new(); cl = bm.loops.layers.float_color.new('Col')
    F = (((1, 0, 0), [(1, 0, 0), (1, 1, 0), (1, 1, 1), (1, 0, 1)]), ((-1, 0, 0), [(0, 0, 0), (0, 0, 1), (0, 1, 1), (0, 1, 0)]),
         ((0, 1, 0), [(0, 1, 0), (0, 1, 1), (1, 1, 1), (1, 1, 0)]), ((0, -1, 0), [(0, 0, 0), (1, 0, 0), (1, 0, 1), (0, 0, 1)]),
         ((0, 0, 1), [(0, 0, 1), (1, 0, 1), (1, 1, 1), (0, 1, 1)]), ((0, 0, -1), [(0, 0, 0), (0, 1, 0), (1, 1, 0), (1, 0, 0)]))
    for (lx, lz, yy), k in g.items():
        c = (*srgb_to_lin(INK.get(k, 0xff00ff)), 1.0)
        for (dx, dy, dz), quad in F:   # grid axes: x = lx, y = lz, z = height
            if (lx + dx, lz + dy, yy + dz) in g: continue
            vs = [bm.verts.new((ox - (lx + qx - W / 2), oy - (lz + qy - D / 2), yy + qz)) for qx, qy, qz in quad]
            f = bm.faces.new(vs[::-1])
            for l in f.loops: l[cl] = c
    me = bpy.data.meshes.new('proxy'); bm.to_mesh(me); bm.free()
    me.color_attributes.active_color = me.color_attributes[0]; me.color_attributes.render_color_index = 0
    o = bpy.data.objects.new('proxy', me); sc.collection.objects.link(o)


rows = {}
for r in rep: rows.setdefault(r['role'], []).append(r)
ROLE = ['Shanty', 'Tenement', 'Megablock', 'Walled', 'Tower']
pink = mat('mech', srgb_to_lin(0xff4f9a))
txt = mat('txt', (0.02, 0.02, 0.03))
y = 0.0
for role in sorted(rows):
    items = sorted(rows[role], key=lambda r: r['id'])
    depth = max(r['D'] for r in items)
    x = 0.0
    box(x, y, 0, 3, 3, 8, pink); x += 8
    for r in items:
        name = r['mesh']
        bpy.ops.import_scene.gltf(filepath=os.path.join(MESH, name + '.glb'))
        objs = list(bpy.context.selected_objects)
        cx = x + r['W'] / 2
        for o in objs:
            if o.parent is None: o.location = (cx, y, 0)
        if voxels: proxy(r['key'], r['W'], r['D'], r['H'], cx, y + depth + 6)
        bpy.ops.object.text_add(location=(x, y - r['D'] / 2 - 6, 0))
        t = bpy.context.active_object; t.data.body = '%d %s\n%dx%dx%d' % (r['id'], name.replace('uc-kit-bldg-', ''), r['W'], r['D'], r['H'])
        t.data.size = 2.2; t.data.materials.append(txt)
        x += max(r['W'], 22) + 8
    y += (depth * 2 + 30 if voxels else depth + 30)

# camera: orthographic three-quarter from the front (-Y, the shopfront side)
objs = [o for o in sc.objects if o.type in ('MESH', 'FONT')]
lo = Vector((min(o.matrix_world.translation.x for o in objs) - 10, -40, 0))
pts = []
for o in objs:
    for c in o.bound_box: pts.append(o.matrix_world @ Vector(c))
mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
ctr = (mn + mx) / 2
cam = bpy.data.cameras.new('cam'); cam.type = 'ORTHO'
co = bpy.data.objects.new('cam', cam); sc.collection.objects.link(co); sc.camera = co
d = Vector((0.35, -1.0, 0.75)).normalized()
co.location = ctr + d * 600
co.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
bpy.context.view_layer.update()
inv = co.matrix_world.inverted()
cp = [inv @ p for p in pts]
cx0, cx1 = min(p.x for p in cp), max(p.x for p in cp); cy0, cy1 = min(p.y for p in cp), max(p.y for p in cp)
co.location = co.matrix_world @ Vector(((cx0 + cx1) / 2, (cy0 + cy1) / 2, 0))
aspect = (cx1 - cx0) / max(cy1 - cy0, 1)
cam.ortho_scale = max(cx1 - cx0, cy1 - cy0) * 1.03; cam.clip_end = 3000
sc.render.engine = 'BLENDER_WORKBENCH'
sh = sc.display.shading
sh.light = 'STUDIO'; sh.color_type = 'VERTEX'; sh.show_object_outline = True; sh.object_outline_color = (0, 0, 0)
sh.show_cavity = True; sh.cavity_type = 'WORLD'; sh.show_shadows = True
sh.background_type = 'VIEWPORT'; sh.background_color = (0.86, 0.82, 0.74)
sc.world = bpy.data.worlds.new('w'); sc.world.color = (0.86, 0.82, 0.74)
# The text and boxes have no vertex colour: material colour for them via a second pass is not possible in one Workbench render, so the
# proxies and labels get vertex colours from their material.
for o in sc.objects:
    if o.type == 'FONT':
        bpy.context.view_layer.objects.active = o; o.select_set(True)
for o in list(sc.objects):
    if o.type == 'FONT':
        for s in sc.objects: s.select_set(False)
        o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.object.convert(target='MESH')
for o in sc.objects:
    if o.type != 'MESH' or o.data.color_attributes: continue
    m = o.data.materials[0] if o.data.materials else None
    c = m.diffuse_color if m else (1, 1, 1, 1)
    a = o.data.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER')
    for v in a.data: v.color = c
sc.render.resolution_x = 2400 if aspect >= 1 else int(2400 * aspect); sc.render.resolution_y = int(2400 / aspect) if aspect >= 1 else 2400
sc.render.filepath = out
bpy.ops.render.render(write_still=True)
print('sheet', out)
