# Far LOD for the tick leg (H3 plan item 10): decimate tick-leg.glb (3,004 tris) to about 1,000 tris (about 1,100 verts: HardlightTripoTests wants every TripoPart over 1,000 verts) and write leg-lod1.glb.
# The mesh data stays in the GLB's own frame (Blender's glTF importer keeps node transforms on the objects, so the scene node
# and the mesh node round-trip; TripoKit mounts the raw mesh with the same Yaw and NodeScale as tick-leg). No material: the LOD
# shares tick-leg's baked texture through TripoKit (TripoPart.TickLegLod1), and the GLB stays small.
#   blender -b --python art/hardlight/meshes/tick-drone/fit/decimate_leg.py -- [target_tris, default 1000]
import bpy, sys, os

here = os.path.dirname(os.path.abspath(__file__))
src = os.path.join(here, "..", "tick-leg.glb")
dst = os.path.join(here, "..", "leg-lod1.glb")
target = int(sys.argv[sys.argv.index("--") + 1]) if "--" in sys.argv and len(sys.argv) > sys.argv.index("--") + 1 else 1000

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
meshes = [o for o in bpy.data.objects if o.type == "MESH"]
assert len(meshes) == 1, meshes
ob = meshes[0]
tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
print("source tris", tris, "verts", len(ob.data.vertices))
mod = ob.modifiers.new("lod", "DECIMATE")
mod.decimate_type = "COLLAPSE"
mod.ratio = target / tris
mod.use_collapse_triangulate = True
bpy.context.view_layer.objects.active = ob
bpy.ops.object.modifier_apply(modifier=mod.name)
out = sum(len(p.vertices) - 2 for p in ob.data.polygons)
print("lod tris", out, "verts", len(ob.data.vertices))
# drop the material (and its 4096 px texture) so the file is only geometry
ob.data.materials.clear()
for img in list(bpy.data.images): bpy.data.images.remove(img)
bpy.ops.export_scene.gltf(filepath=dst, export_format="GLB", export_materials="NONE", export_apply=False,
                          export_yup=True, export_texcoords=True, export_normals=True, export_skins=False, export_animations=False)
print("wrote", dst, os.path.getsize(dst), "bytes")
