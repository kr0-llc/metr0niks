# Industrial Zone pack: one flat-shaded still per object of a collection, with a red 4 m post beside it for the Breaker's height
# (plan K0). Workbench only, no textures. Stills are for kr0 and the crew; never send them to an image model (no AI use).
#
#   blender --background --disable-autoexec <file.blend> --python iz_sheet.py -- <out dir> <collection name> [min size m]
import bpy, os, sys
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
out, coll = argv[0], argv[1]
min_size = float(argv[2]) if len(argv) > 2 else 0.0
os.makedirs(out, exist_ok=True)
sc = bpy.context.scene
objs = [o for o in bpy.data.collections[coll].objects if o.type == "MESH"]
everything = [o for o in sc.objects]

def box(o):
    pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return (Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))),
            Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts))))

sc.render.engine = "BLENDER_WORKBENCH"
sh = sc.display.shading
sh.light = "STUDIO"; sh.color_type = "MATERIAL"; sh.show_cavity = True; sh.show_object_outline = True; sh.show_shadows = True
sc.render.resolution_x, sc.render.resolution_y = 1200, 900
cam = bpy.data.objects.new("iz_cam", bpy.data.cameras.new("iz_cam")); sc.collection.objects.link(cam); sc.camera = cam
red = bpy.data.materials.new("iz_scale"); red.diffuse_color = (1.0, 0.1, 0.35, 1.0)
bpy.ops.mesh.primitive_cube_add(size=1); post = bpy.context.active_object; post.data.materials.append(red)

for o in objs:
    lo, hi = box(o); ext = hi - lo
    if max(ext.x, ext.y, ext.z) < min_size:
        continue
    for e in everything:
        e.hide_render = e is not o
    post.hide_render = False
    post.scale = (1.5, 1.5, 4.0); post.location = (lo.x - 3.0, lo.y - 3.0, lo.z + 2.0)
    c = (lo + hi) / 2; r = max(ext.x, ext.y, ext.z * 1.3, 1.0)
    cam.data.clip_end = r * 20
    cam.location = c + Vector((-1, -1.2, 0.55)).normalized() * r * 1.55
    cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(out, o.name + ".png")
    bpy.ops.render.render(write_still=True)
    print("iz_sheet:", o.name, [round(v, 1) for v in ext])
