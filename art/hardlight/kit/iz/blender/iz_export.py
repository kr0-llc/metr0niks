# Industrial Zone pack export (plan K2, design/plans/2026-12-01-foundry-overhaul.md): one pack object to a small flat-palette GLB for Foundry 2.
# The pack's materials become one of the Foundry palette's vertex colours (red, gunmetal, white, grey, sodium orange, dark trim) by the material's name,
# the mesh is cut down to a triangle budget (collapse decimate), every texture and material is dropped (one flat material), the origin goes to the
# footprint centre on the ground, and an optional uniform scale fits the 96 m height limit. The raw pack never goes to git and never to an image or 3D
# model (the listing says no AI use); the output is a decimated game mesh. Reads the pack, writes nothing into it.
#
#   blender --background --disable-autoexec <file.blend> --python iz_export.py -- <object name> <out.glb> <target triangles> [scale]
import bpy, os, sys
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
name, out, target = argv[0], argv[1], int(argv[2])
scale = float(argv[3]) if len(argv) > 3 else 1.0

# Foundry palette (art/bible.md, flat shader production look): red, gunmetal, white, grey, sodium orange
PALETTE = {
    "orange": (0.85, 0.50, 0.10), "sodium": (1.00, 0.69, 0.19), "red": (0.78, 0.14, 0.17), "gunmetal": (0.34, 0.38, 0.43),
    "grey": (0.67, 0.69, 0.71), "white": (0.93, 0.94, 0.95), "trim": (0.20, 0.23, 0.26),
}

def klass(mat):
    n = (mat.name if mat else "").lower()
    if "red" in n or "barrel_b" in n: return "red"
    if "yellow" in n: return "sodium"
    if "rust" in n: return "orange"
    if "trim" in n or "details" in n or "beams" in n: return "trim"
    if "concrete" in n or "ground" in n: return "grey"
    if "glass" in n or "white" in n: return "white"
    return "gunmetal"                                            # metal_panel, panel_large, panel_main, anything else

o = bpy.data.objects[name]
bpy.ops.object.select_all(action="DESELECT")
bpy.context.view_layer.objects.active = o; o.select_set(True)
for m in list(o.modifiers):
    try: bpy.ops.object.modifier_apply(modifier=m.name)
    except Exception as e: print("iz_export: modifier", m.name, e)
me = o.data
tris0 = sum(len(p.vertices) - 2 for p in me.polygons)

# materials to colour per corner, before any decimation (collapse keeps and blends corner colours)
npoly = len(me.polygons)
mat_col = np.array([PALETTE[klass(m)] + (1.0,) for m in (list(me.materials) or [None])], dtype=np.float32)
pm = np.empty(npoly, dtype=np.int32); me.polygons.foreach_get("material_index", pm)
pm = np.clip(pm, 0, len(mat_col) - 1)
totals = np.empty(npoly, dtype=np.int32); me.polygons.foreach_get("loop_total", totals)
loop_poly = np.repeat(np.arange(npoly, dtype=np.int32), totals)
if "iz_col" in me.color_attributes: me.color_attributes.remove(me.color_attributes["iz_col"])
attr = me.color_attributes.new("iz_col", "FLOAT_COLOR", "CORNER")
attr.data.foreach_set("color", mat_col[pm][loop_poly].ravel())
me.color_attributes.active_color = attr; me.color_attributes.render_color_index = list(me.color_attributes).index(attr)
me.uv_layers.clear() if hasattr(me.uv_layers, "clear") else None

# cut down to the budget
def tri_count(): return sum(len(p.vertices) - 2 for p in o.data.polygons)
if tris0 > target:
    # flat faces first (the pack is full of coplanar panels), then collapse in passes until the budget holds (a single pass stalls on thin parts)
    d = o.modifiers.new("iz_planar", "DECIMATE"); d.decimate_type = "DISSOLVE"; d.angle_limit = 0.0872665; d.use_dissolve_boundaries = False
    bpy.ops.object.modifier_apply(modifier=d.name)
    print("iz_export: after planar", tri_count())
    min_island = float(os.environ.get("IZ_MIN_ISLAND", "3.0"))      # metres: loose parts smaller than this (bolts, rails, valves) go once collapse stalls
    for rnd in range(5):
        now = tri_count()
        if now <= target * 1.05: break
        if rnd >= 1:
            import bmesh
            bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
            seen = [False] * len(bm.verts); kill = []
            for v0 in bm.verts:
                if seen[v0.index]: continue
                stack = [v0]; seen[v0.index] = True; comp = []
                lo = [1e9] * 3; hi = [-1e9] * 3
                while stack:
                    v = stack.pop(); comp.append(v)
                    for i in range(3): lo[i] = min(lo[i], v.co[i]); hi[i] = max(hi[i], v.co[i])
                    for e in v.link_edges:
                        w = e.other_vert(v)
                        if not seen[w.index]: seen[w.index] = True; stack.append(w)
                if max(hi[i] - lo[i] for i in range(3)) < min_island: kill.extend(comp)
            bmesh.ops.delete(bm, geom=kill, context="VERTS"); bm.to_mesh(o.data); bm.free()
            print("iz_export: dropped", len(kill), "vertices in loose parts under", min_island, "m ->", tri_count())
            min_island *= 1.8
            now = tri_count()
            if now <= target * 1.05: break
        d = o.modifiers.new("iz_collapse", "DECIMATE"); d.decimate_type = "COLLAPSE"; d.ratio = max(0.0005, target / float(now)); d.use_collapse_triangulate = True
        r = bpy.ops.object.modifier_apply(modifier=d.name)
        print("iz_export: collapse pass ratio", round(d.ratio, 4), r, "->", tri_count())
me = o.data
tris1 = sum(len(p.vertices) - 2 for p in me.polygons)

# one flat material, origin at the footprint centre on the ground, uniform scale
me.materials.clear()
fm = bpy.data.materials.new("iz_flat"); fm.use_nodes = True
bsdf = fm.node_tree.nodes.get("Principled BSDF")
vc = fm.node_tree.nodes.new("ShaderNodeVertexColor"); vc.layer_name = "iz_col"
if bsdf: fm.node_tree.links.new(vc.outputs["Color"], bsdf.inputs["Base Color"])
me.materials.append(fm)
mw = o.matrix_world
import mathutils
pts = [mw @ mathutils.Vector(c) for c in o.bound_box]
cx = (min(p.x for p in pts) + max(p.x for p in pts)) / 2; cy = (min(p.y for p in pts) + max(p.y for p in pts)) / 2; lo = min(p.z for p in pts)
o.location = o.location - mathutils.Vector((cx, cy, lo)); bpy.context.view_layer.update()
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
if scale != 1.0:
    o.scale = (scale, scale, scale); bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
bpy.ops.export_scene.gltf(filepath=out, use_selection=True, export_format="GLB", export_image_format="NONE", export_materials="EXPORT",
                          export_vertex_color="ACTIVE", export_active_vertex_color_when_no_material=True, export_apply=False, export_yup=True)
dims = o.dimensions
print("iz_export:", name, "tris", tris0, "->", tris1, "size m", [round(v, 1) for v in dims], "bytes", os.path.getsize(out))
