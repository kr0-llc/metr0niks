"""ASSET-102 r3: the Undercity housing kit meshes (Undercity pass B, UndercityHousing.Kit), one GLB a kit piece (headless Blender 5.3).

    blender -b --python art/hardlight/kit/kitbash/blender/house_kit.py

Reads the canon pack GLBs (unity/Assets/Hardlight/Art/Kitbash/<pack>/<pack>.glb: already re-signed with our words, ASSET-101 r2, and
recoloured to our palette by resign.py), so every sign keeps our words and no kit lettering comes back. resign.py's KIT table cannot do
this: it copies a piece before its words are added (PENDING), so its exports carry blank plates.

Per piece (HOUSE below): the piece alone, world transform applied; an optional crop to [lo, hi] metres up (a facade shell: the ground
floor off, so pass A's shop fronts own the street floor, and the roof clutter off, so the plan's crowns own the roof and no kit tank stands
on a sniper perch), the cut capped flat in roof grey; vertices welded, collapse-decimated to the triangle budget, flat shaded; exported
centred on its box, +Z out of the wall (Blender -Y), normals and COLOR_0 (linear) only, one material, to
unity/Assets/Hardlight/Art/Meshes/UndercityKit/house/uc-kit-house-<Piece>.glb (HlMeshRefs entry uc-kit-house-<Piece>). The glow faces keep
their neon colour in COLOR_0; UndercityHousingView routes those faces to the dressing's neon material. Deterministic (no random).
Writes art/hardlight/kit/kitbash/house-report.json (triangles before and after, size, bytes).
"""
import bpy, bmesh, os, json, sys
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
SRC = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Art', 'Kitbash')
OUT = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Art', 'Meshes', 'UndercityKit', 'house')
REPORT = os.path.join(REPO, 'art', 'hardlight', 'kit', 'kitbash', 'house-report.json')   # not in report/: HardlightKitbashTests reads one report a pack there
CAP = (0.0452, 0.0513, 0.0648, 1.0)   # 3b4048 in linear: a cut is capped in roof grey

P01, P02, P04, P05, P06, P07, P08, P09, P10, P11, TOWER = ('pack_01_modular_buildings', 'pack_02_mega_skyline', 'pack_04_roads_skywalks',
    'pack_05_neon_signage', 'pack_06_set_dressing_garbage', 'pack_07_tokyo_shanty_buildings', 'pack_08_retro_megablocks',
    'pack_09_hvac_piping_arrays', 'pack_10_barriers_kegs', 'pack_11_kowloon_favela', 'cyberpunk_tower')

# piece: (pack, triangle budget, lo, hi); lo / hi None keep the whole piece. Facade shells: the ground floor and the roof clutter off.
HOUSE = {
    # facades (tenement middles)
    'Tokyo_07_Tall_Olive_Tenement': (P07, 2200, 4.8, 20.8), 'Tokyo_05_Stairway_Alley_Block': (P07, 1600, 4.6, 13.0),
    'Tokyo_02_Yellow_Arch_Tower': (P07, 2000, 4.2, 22.6), 'Kowloon_Shack_Twin_Stack': (P11, 900, None, 6.6),
    'Retro_Skyscraper_Olive_A': (P08, 1400, 8.0, 36.0), 'Retro_Skyscraper_Cantilever_B': (P08, 1400, 15.0, 43.0),
    'KitA_Pod_01_IndustrialStrip': (P01, 500, None, None), 'KitB_Pod_01_CantileverL': (P01, 320, None, None),
    'KitB_Pod_02_TowerStepped': (P01, 300, None, None), 'KitB_Pod_05_EndCap': (P01, 260, None, None),
    'KitB_Glazed_Lobby': (P01, 500, None, None), 'KitB_Industrial_Warehouse': (P01, 400, None, None),
    # the walled block and the corner tower
    'Kowloon_Hero_Walled_Block': (P11, 40000, 6.8, 25.0)   # not decimated: a collapse breaks its window quads into half-lit triangles
   , 'Kowloon_Shack_Concrete_Shaft': (P11, 450, None, None),
    'Kowloon_Shack_Cantilever_Cage': (P11, 600, None, None), 'Kowloon_Shack_Corner_Bay': (P11, 800, None, None),
    'cyberpunk_tower': (TOWER, 3000, 3.6, 21.6),
    # base, middle and top
    'KitA_Storefront_Bay_A': (P01, 500, None, None), 'KitA_Storefront_Bay_B': (P01, 500, None, None), 'KitA_Storefront_Bay_C': (P01, 600, None, None),
    'AC_Condenser_Single_RoundFan_A': (P09, 160, None, None), 'AC_Condenser_SquareGrille_B': (P09, 160, None, None),
    'AC_Condenser_Curved_WideGrille_D': (P09, 160, None, None), 'AC_Condenser_Twin_Compact_F': (P09, 160, None, None),
    'AC_Condenser_Louver_Hood_H': (P09, 160, None, None), 'AC_Condenser_Radial_Grille_I': (P09, 160, None, None),
    'AC_Condenser_Mini_VerticalSlats_K': (P09, 160, None, None), 'Kowloon_AC_Wall_Cluster': (P11, 300, None, None),
    'Wall_Conduit_Vertical_Riser_Spine': (P09, 300, None, None), 'Wall_Conduit_Riser_L_Left': (P09, 300, None, None),
    'Wall_Conduit_Dual_Tier_Run': (P09, 300, None, None), 'Wall_Conduit_Cable_Tray_Long_A': (P09, 300, None, None),
    'Kowloon_Stair_ZigZag_Flight': (P11, 500, None, None),
    'KitA_Rooftop_Parapet_U': (P01, 300, None, None), 'KitA_Rooftop_BullnoseCap': (P01, 300, None, None),
    'Kowloon_WaterTank_Rust_Barrel': (P11, 400, None, None), 'Kowloon_WaterTank_Blue_Twin': (P11, 500, None, None),
    'Kowloon_Shack_Roof_Penthouse': (P11, 500, None, None), 'Kowloon_Dish_Cluster': (P11, 350, None, None),
    'Kowloon_Solar_Patch_Rack': (P11, 228, None, None), 'KitA_Rooftop_MechVent': (P01, 148, None, None),
    'KitA_Rooftop_ManifoldCap': (P01, 500, None, None), 'KitA_Rooftop_ConduitTrench': (P01, 256, None, None),
    'HVAC_Array_01_TripleOlive_L_Duct': (P09, 700, None, None), 'HVAC_Array_02_PerimeterFrame_DualRun': (P09, 600, None, None),
    'Kowloon_Shack_Corrugated_2x4': (P11, 600, None, None), 'Kowloon_Laundry_Cage': (P11, 208, None, None),
    'Kowloon_Pipe_Ladder_Riser': (P11, 400, None, None),
    # the gate
    'Kowloon_Alley_Gate_Arch': (P11, 900, None, None), 'Kowloon_Cable_Web_Span': (P11, 900, None, None), 'Kowloon_Shack_Bridge_Pod': (P11, 700, None, None),
    # signs (our words, ASSET-101 r2)
    'Sign_Food_Market_Wide': (P05, 900, None, None), 'Sign_Repair_Clinic': (P05, 900, None, None), 'Sign_Repair_Cog': (P05, 700, None, None),
    'Sign_Salvage_Square': (P05, 700, None, None), 'Sign_Pawn_Shield': (P05, 800, None, None), 'Sign_Bar_Stack_Vertical': (P05, 800, None, None),
    'Sign_Vertical_Marquee_Blue': (P05, 900, None, None), 'Sign_Vertical_Tube_Green': (P05, 535, None, None),
    'Sign_Pill_Orange_Blue': (P05, 800, None, None), 'Sign_Bar_Wide': (P05, 883, None, None),
    # terrace, stalls and street
    'Kowloon_Shack_Tarp_Stall': (P11, 600, None, None), 'Kowloon_Street_Cart_Stall': (P11, 500, None, None),
    'Kiosk_Street_Noodle_Stall': (P06, 600, None, None),
    'Keg_Steel_Double_ShortStack': (P10, 160, None, None), 'Keg_Steel_Short_Single': (P10, 120, None, None),
    'Gas_Cylinder_Blue_Cap': (P10, 140, None, None), 'Gas_Cylinder_Orange_Domed': (P10, 140, None, None),
    'Milk_Crate_Cluster_OrangeBlue_A': (P06, 200, None, None), 'Cardboard_Cluster_Stacked': (P06, 200, None, None),
    'Trash_Bag_Pile_AlleyRow': (P06, 220, None, None), 'Trash_Bag_Pile_SingleCluster': (P06, 200, None, None),
    'Dumpster_Closed_Green': (P06, 250, None, None), 'Dumpster_Open_Overflowing': (P06, 320, None, None),
    'Cardboard_Cluster_Crushed': (P06, 104, None, None), 'Curb_Scatter_Debris_Pile': (P06, 200, None, None),
    'Barricade_Cones_3Pole': (P10, 300, None, None), 'Guardrail_Wide_WhiteOrange': (P10, 220, None, None),
    'Guardrail_Narrow_WhiteGreen': (P10, 200, None, None), 'Hazard_Drum_Chevron_YellowA': (P10, 400, None, None),
    'WheelStop_Block_Concrete': (P10, 100, None, None), 'Bollard_Reflector_01': (P10, 120, None, None),
    'Skywalk_Brutalist_Conduit': (P04, 900, None, None), 'KitB_BridgeDeck_L_Skybridge': (P01, 328, None, None),
    # the skyline past the west edge (pack_02 BG towers; the Mega pieces are too wide for a 24 to 40 m slot)
    'BG_01_Slanted_XBrace_Tower': (P02, 700, None, None), 'BG_02_Blocky_Cutout_Tower': (P02, 600, None, None),
    'BG_03_Pyramid_Base_Monolith': (P02, 600, None, None), 'BG_05_Cantilever_Vent_Block': (P02, 500, None, None),
    'BG_06_Narrow_Stepped_Spire': (P02, 600, None, None), 'BG_08_Corner_Industrial_Tower': (P02, 500, None, None),
}
TOWER_DROP = ('Ground_Sidewalk_Curb',)


def tris(me): return sum(len(p.vertices) - 2 for p in me.polygons)


def load(pack):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, pack, pack + '.glb'))
    return {o.name: o for o in bpy.data.objects if o.type == 'MESH'}


def piece_mesh(objs, name, pack):
    """The piece as one bmesh in world space (the tower is the whole pack, its curb dropped)."""
    bm = bmesh.new()
    parts = [o for n, o in sorted(objs.items()) if n not in TOWER_DROP] if pack == TOWER else [objs[name]]
    for o in parts:
        me = o.data.copy(); me.transform(o.matrix_world); bm.from_mesh(me); bpy.data.meshes.remove(me)
    return bm


def crop(bm, z, keep_above):
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    r = bmesh.ops.bisect_plane(bm, geom=geom, dist=0.0005, plane_co=(0, 0, z), plane_no=(0, 0, 1), clear_inner=keep_above, clear_outer=not keep_above)
    cut = [e for e in r['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]
    if not cut: return
    filled = bmesh.ops.holes_fill(bm, edges=cut, sides=0)['faces']
    col = bm.loops.layers.float_color.active or bm.loops.layers.float_color.get('Color')
    for f in filled:
        if not keep_above: f.normal_flip() if f.normal.z < 0 else None
        if col is not None:
            for l in f.loops: l[col] = CAP


def main():
    os.makedirs(OUT, exist_ok=True)
    rep = []
    by_pack = {}
    for n, (pk, *_r) in HOUSE.items(): by_pack.setdefault(pk, []).append(n)
    for pk in sorted(by_pack):
        objs = load(pk)
        for name in sorted(by_pack[pk]):
            _, budget, lo, hi = HOUSE[name]
            if pk != TOWER and name not in objs: print('ASSET-102 house: missing', pk, name); continue
            bm = piece_mesh(objs, name, pk)
            t0 = len(bm.calc_loop_triangles())
            z0 = min(v.co.z for v in bm.verts)
            if lo is not None: crop(bm, z0 + lo, True)
            if hi is not None: crop(bm, z0 + hi, False)
            me = bpy.data.meshes.new('uc-kit-house-' + name); bm.to_mesh(me); bm.free()
            ob = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(ob)
            for o in list(bpy.data.objects):
                o.select_set(o == ob)
            bpy.context.view_layer.objects.active = ob
            bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=0.0005)
            bpy.ops.object.mode_set(mode='OBJECT')
            if tris(me) > budget:
                m = ob.modifiers.new('dec', 'DECIMATE'); m.decimate_type = 'COLLAPSE'; m.ratio = budget / float(tris(me))
                bpy.ops.object.modifier_apply(modifier=m.name)
            for p in me.polygons: p.use_smooth = False
            vs = [v.co for v in me.vertices]
            lo3 = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))); hi3 = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
            me.transform(Matrix.Translation(-(lo3 + hi3) * 0.5))
            me.materials.clear(); mat = bpy.data.materials.get('KB_Lit') or bpy.data.materials.new('KB_Lit'); me.materials.append(mat)
            if me.color_attributes:
                me.color_attributes.active_color = me.color_attributes[0]; me.color_attributes.render_color_index = 0
                me.color_attributes.active_color_name = me.color_attributes[0].name
            path = os.path.join(OUT, me.name + '.glb')
            bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_yup=True, export_texcoords=False,
                                      export_vertex_color='ACTIVE', export_all_vertex_colors=False, export_materials='EXPORT',
                                      export_normals=True, export_tangents=False, export_apply=True, export_extras=False, export_cameras=False, export_lights=False)
            size = hi3 - lo3
            rep.append(dict(name=me.name, pack=pk, piece=name, tris_before=t0, tris_after=tris(me), size=[round(size.x, 2), round(size.z, 2), round(size.y, 2)],
                            crop=[lo, hi], bytes=os.path.getsize(path)))
            print('ASSET-102 house %s: %d -> %d tris, %d bytes' % (name, t0, tris(me), os.path.getsize(path)))
            bpy.data.objects.remove(ob)
    rep.sort(key=lambda r: r['name'])
    json.dump(dict(pieces=rep, tris=sum(r['tris_after'] for r in rep), bytes=sum(r['bytes'] for r in rep)), open(REPORT, 'w'), indent=1, sort_keys=True)
    print('ASSET-102 house: %d pieces, %d tris, %d bytes' % (len(rep), sum(r['tris_after'] for r in rep), sum(r['bytes'] for r in rep)))


main()
