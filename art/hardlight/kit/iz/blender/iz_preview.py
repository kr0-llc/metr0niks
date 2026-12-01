# Flat-colour preview of an exported iz GLB (plan K2): one iso still next to a 4 m post for scale. Never send it to an image model (no AI use).
#   blender --background --python iz_preview.py -- <in.glb> <out.png>
import bpy, sys, mathutils
a = sys.argv[sys.argv.index("--") + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=a[0])
objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
pts = [o.matrix_world @ mathutils.Vector(c) for o in objs for c in o.bound_box]
lo = mathutils.Vector([min(p[i] for p in pts) for i in range(3)]); hi = mathutils.Vector([max(p[i] for p in pts) for i in range(3)])
c = (lo + hi) / 2; r = max((hi - lo)[i] for i in range(3))
bpy.ops.mesh.primitive_cube_add(size=1, location=(lo.x - 4, lo.y - 4, lo.z + 2)); post = bpy.context.active_object; post.scale = (1.5, 1.5, 4.0)
m = bpy.data.materials.new("p"); m.diffuse_color = (1, 0.1, 0.35, 1); post.data.materials.append(m)
sc = bpy.context.scene; sc.render.engine = "BLENDER_WORKBENCH"; sh = sc.display.shading
sh.light = "STUDIO"; sh.color_type = "VERTEX"; sh.show_cavity = True; sh.show_object_outline = True
sc.render.resolution_x, sc.render.resolution_y = 1400, 1000
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.clip_end = r * 20; cam.location = c + mathutils.Vector((-1, -1.2, 0.6)).normalized() * r * 1.6
cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
sc.render.filepath = a[1]; bpy.ops.render.render(write_still=True)
