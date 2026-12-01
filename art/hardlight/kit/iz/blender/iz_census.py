# Industrial Zone pack census (plan K0, design/plans/2026-12-01-foundry-overhaul.md).
# Lists every mesh object of one pack .blend: size in metres, triangles, materials, collection, and renders
# flat-shaded stills (workbench, no textures) of the whole file. Reads the pack, writes nothing into it.
# The raw pack lives outside git (~/Downloads/industrial-zone); only this script and its JSON are committed.
# Never send pack renders to an image model (the listing says no AI use): the stills are for kr0 and the crew.
#
#   blender --background --disable-autoexec <file.blend> --python iz_census.py -- <out.json> [<stills dir>]
import bpy, json, math, os, sys
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
out_json = argv[0]
stills = argv[1] if len(argv) > 1 else None

def world_box(o):
    pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi

rows = []
for o in bpy.data.objects:
    if o.type != "MESH":
        continue
    me = o.data
    me.calc_loop_triangles()
    lo, hi = world_box(o)
    rows.append({
        "name": o.name,
        "collection": o.users_collection[0].name if o.users_collection else "",
        "parent": o.parent.name if o.parent else "",
        "size": [round(hi.x - lo.x, 2), round(hi.y - lo.y, 2), round(hi.z - lo.z, 2)],   # x, y, z (Blender: z up)
        "min": [round(lo.x, 2), round(lo.y, 2), round(lo.z, 2)],
        "tris": len(me.loop_triangles),
        "mesh": me.name,
        "materials": [m.name for m in me.materials if m],
        "in_scene": o.name in bpy.context.scene.objects,
    })

def tree(c):
    return {"name": c.name, "objects": len(c.objects), "children": [tree(k) for k in c.children]}

unit = bpy.context.scene.unit_settings
doc = {
    "file": os.path.basename(bpy.data.filepath),
    "unit_scale": unit.scale_length, "unit_system": unit.system,
    "scenes": [s.name for s in bpy.data.scenes],
    "collections": tree(bpy.context.scene.collection),
    "objects": len(rows), "tris": sum(r["tris"] for r in rows),
    "unique_meshes": len({r["mesh"] for r in rows}),
    "materials": sorted({m for r in rows for m in r["materials"]}),
    "assets": sorted(o.name for o in bpy.data.objects if o.asset_data) + sorted("collection:" + c.name for c in bpy.data.collections if c.asset_data),
    "rows": sorted(rows, key=lambda r: -r["size"][0] * r["size"][1] * r["size"][2]),
}
os.makedirs(os.path.dirname(os.path.abspath(out_json)), exist_ok=True)
with open(out_json, "w") as f:
    json.dump(doc, f, indent=1)
print("iz_census:", doc["file"], doc["objects"], "objects", doc["tris"], "tris")

if stills and rows:
    sc = bpy.context.scene
    vis = [o for o in sc.objects if o.type == "MESH" and o.visible_get()]
    if vis:
        lo = Vector((1e9, 1e9, 1e9)); hi = Vector((-1e9, -1e9, -1e9))
        for o in vis:
            a, b = world_box(o)
            lo = Vector((min(lo.x, a.x), min(lo.y, a.y), min(lo.z, a.z))); hi = Vector((max(hi.x, b.x), max(hi.y, b.y), max(hi.z, b.z)))
        c = (lo + hi) / 2; ext = hi - lo; r = max(ext.x, ext.y, ext.z, 1.0)
        sc.render.engine = "BLENDER_WORKBENCH"
        sh = sc.display.shading
        sh.light = "STUDIO"; sh.color_type = "MATERIAL"; sh.show_cavity = True; sh.show_object_outline = True
        sc.render.resolution_x, sc.render.resolution_y = 1600, 1000
        sc.render.film_transparent = False
        cam = bpy.data.objects.new("iz_cam", bpy.data.cameras.new("iz_cam")); sc.collection.objects.link(cam); sc.camera = cam
        cam.data.clip_end = r * 20; cam.data.clip_start = 0.1
        os.makedirs(stills, exist_ok=True)
        base = os.path.splitext(doc["file"])[0]
        views = {"iso": Vector((1, -1, 0.7)), "top": Vector((0, -0.001, 1)), "front": Vector((0, -1, 0.15))}
        for name, d in views.items():
            d = d.normalized()
            cam.data.type = "ORTHO" if name == "top" else "PERSP"
            if name == "top":
                cam.data.ortho_scale = max(ext.x, ext.y * 1.6) * 1.05
            cam.location = c + d * r * (1.5 if name != "top" else 2)
            cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
            sc.render.filepath = os.path.join(stills, base + "-" + name + ".png")
            bpy.ops.render.render(write_still=True)
            print("iz_census: still", sc.render.filepath)
