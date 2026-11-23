"""ASSET-102 r4: Undercity pass C, whole kit buildings (headless Blender 5.3).

    blender -b --python art/hardlight/kit/kitbash/blender/shape_bake.py -- [--boxes] [--no-export]

Reads the canon pack GLBs (unity/Assets/Hardlight/Art/Kitbash/<pack>/<pack>.glb, re-signed and recoloured by resign.py). For each
shape in SHAPES (one whole kit building at a fixed baked scale):

- exports one GLB, uc-kit-bldg-<Piece>.glb, origin at the footprint centre on the ground, scale 1 (the bake scale is applied), +Z out
  of the shopfront (Blender -Y), normals and COLOR_0 only, one material KB_Lit, to unity/Assets/Hardlight/Art/Meshes/UndercityKit/bldg/;
- voxelizes it at 1 m (v1): a column is solid where the mesh covers it (BVH rays down the column centre plus four corner rays, and
  inside-tests by ray parity along x); gaps under GapW m wide (in x or z) or under GapH m high are filled, overhangs under MinOver m
  are dropped, and each run's colour maps to the nearest slum ink (never red: AwnRed and Rust are out);
- writes unity/Assets/Hardlight/Gen/Kit/UcKitShapes.g.cs (the only writer) and art/hardlight/kit/kitbash/shape-report.json.

--boxes (v0): every shape is a solid box run per column (W x D x H from the bounds), no voxelizing; --no-export skips the GLBs.

Axes: Blender (X, Y, Z) -> glTF (X, Z, -Y) -> Unity glTFast (-X, Z, -Y). So Unity x = -Blender X, Unity z = -Blender Y, and the
shopfront (Blender -Y) faces Unity +z: Front 2 for every shape at rot 0. Deterministic (no random).
"""
import bpy, bmesh, os, json, sys, base64, math
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
SRC = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Art', 'Kitbash')
OUT = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Art', 'Meshes', 'UndercityKit', 'bldg')
GCS = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Gen', 'Kit', 'UcKitShapes.g.cs')
REPORT = os.path.join(REPO, 'art', 'hardlight', 'kit', 'kitbash', 'shape-report.json')

P01, P07, P08, P11, P12, TOWER = ('pack_01_modular_buildings', 'pack_07_tokyo_shanty_buildings', 'pack_08_retro_megablocks',
                                  'pack_11_kowloon_favela', 'pack_12_hospital_propaganda', 'cyberpunk_tower')
TOWER_DROP = ('Ground_Sidewalk_Curb',)
GapW, GapH, MinOver = 6, 10, 2   # S2: a gap stays open when a 6 m wide by 10 m tall mech box fits; narrower or lower gaps fill (v1 filled 16 and 12)
MaxH = 88
SCALE = 1.0   # the kit at 1:1, never scaled (city-planning.md s14: its doors and shop floors are the human anchors)

# The pod towers (city-planning.md s14, band 4): three fixed recipes, pack_01 pieces stacked bottom to top, centred on the base.
RECIPES = {
    'PodTower_A': ['KitA_Storefront_Bay_A', 'KitA_Pod_03_SteppedMega', 'KitA_Pod_04_RoundedReactor', 'KitA_Rooftop_ManifoldCap'],
    'PodTower_B': ['KitB_Glazed_Lobby', 'KitB_Pod_02_TowerStepped', 'KitB_Pod_03_CyanTankTower', 'KitA_Pod_03_SteppedMega'],
    'PodTower_C': ['KitA_Storefront_Bay_C', 'KitA_Pod_04_RoundedReactor', 'KitB_Pod_03_CyanTankTower', 'KitA_Rooftop_ManifoldCap'],
}

# Append-only: Id is the index. (pack, piece, role, triangle budget). Roles: 0 Shanty, 1 Tenement, 2 Megablock, 3 Walled, 4 Tower.
# The building list of city-planning.md s14; the hospital from pack_12 (2026-11-23, coordinator decision on kr0's "hospital from my
# kit": its Megacorp magenta is already our violet in the canon GLB, resign.py SWATCH Corp_Magenta).
SHAPES = [
    (P07, 'Tokyo_01_Bicycle_Shop', 0, 3000), (P07, 'Tokyo_03_Purple_Corner_Shop', 0, 2000),
    (P07, 'Tokyo_04_Twin_Tank_Diner', 0, 2000), (P07, 'Tokyo_06_Curved_Izakaya', 0, 2400),
    (P07, 'Tokyo_08_Narrow_Ramen_Shop', 0, 2000),
    (P07, 'Tokyo_02_Yellow_Arch_Tower', 1, 2400), (P07, 'Tokyo_05_Stairway_Alley_Block', 1, 2000),
    (P07, 'Tokyo_07_Tall_Olive_Tenement', 1, 2800), (TOWER, 'cyberpunk_tower', 4, 3000),
    (P11, 'Kowloon_Hero_Walled_Block', 3, 12000), (P01, 'Hero_Stack_Megablock', 1, 4000),
    (P08, 'Retro_Skyscraper_Olive_A', 2, 1611), (P08, 'Retro_Skyscraper_Cantilever_B', 2, 2686),
    (P08, 'Retro_Curved_Drum_Tower', 2, 4000), (P08, 'Retro_Night_Neon_Block_B', 2, 3504),
    (P08, 'Retro_Bridged_Alley_Block_A', 2, 3862), (P08, 'Retro_Podium_Command_Spire', 2, 2224),
    (P08, 'Retro_Mega_Wedge_Ramp', 2, 4000), (P08, 'Retro_Cylindrical_Silo_Cluster', 2, 1560),
    (P01, 'PodTower_A', 2, 3000), (P01, 'PodTower_B', 2, 2000), (P01, 'PodTower_C', 2, 3000),
    (P12, 'Hospital_Cross_Tower_Main', 4, 6000),
]
ROLE = ['Shanty', 'Tenement', 'Megablock', 'Walled', 'Tower']

# Ink ids and colours (Gen/Ink.cs). The slum inks a kit run may take: never AwnRed (State red), never Rust (reads near State red).
INK = {'Pave': (2, 0xc8c2b4), 'Cream': (3, 0xf1e6d0), 'Stone': (4, 0xd9d6d0), 'Indigo': (5, 0x5a5f8a), 'Slate': (6, 0x8a93a3),
       'Ochre': (8, 0xd6a75c), 'AwnTeal': (10, 0x4f8f8a), 'Glass': (11, 0xb8d4dc), 'Pillar': (12, 0xbcb6aa), 'Deck': (13, 0x6f6f80),
       'Rail': (14, 0x4a4a5a)}
BOX_INK = [8, 3, 6, 4, 3]   # v0, by role: Ochre, Cream, Slate, Stone, Cream


def srgb(u):
    return [((u >> s) & 255) / 255.0 for s in (16, 8, 0)]


def lin2srgb(c):
    return [12.92 * x if x <= 0.0031308 else 1.055 * x ** (1 / 2.4) - 0.055 for x in c]


def nearest_ink(c, is_srgb=False):
    s = list(c[:3]) if is_srgb else lin2srgb(c[:3])
    best, bd = 3, 1e9
    for name, (i, u) in sorted(INK.items()):
        r = srgb(u); d = sum((a - b) ** 2 for a, b in zip(s, r))
        if d < bd: best, bd = i, d
    return best


def load(pack):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, pack, pack + '.glb'))
    return {o.name: o for o in bpy.data.objects if o.type == 'MESH'}


def piece_bm(objs, name, pack, scale):
    bm = bmesh.new()
    if name in RECIPES:
        z = 0.0; base = None
        for part in RECIPES[name]:
            o = objs[part]; me = o.data.copy(); me.transform(o.matrix_world)
            vs = [v.co for v in me.vertices]
            lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
            hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
            c = Vector(((lo.x + hi.x) * 0.5, (lo.y + hi.y) * 0.5, lo.z))
            me.transform(Matrix.Translation(Vector((0, 0, z)) - c)); z += hi.z - lo.z
            bm.from_mesh(me); bpy.data.meshes.remove(me)
    else:
        parts = [o for n, o in sorted(objs.items()) if n not in TOWER_DROP] if pack == TOWER else [objs[name]]
        for o in parts:
            me = o.data.copy(); me.transform(o.matrix_world); bm.from_mesh(me); bpy.data.meshes.remove(me)
    vs = [v.co for v in bm.verts]
    lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    c = Vector(((lo.x + hi.x) * 0.5, (lo.y + hi.y) * 0.5, lo.z))
    bmesh.ops.transform(bm, matrix=Matrix.Scale(scale, 4) @ Matrix.Translation(-c), verts=bm.verts)
    return bm, (hi - lo) * scale


def dims(size):
    # Blender X -> W (Unity x), Blender Y -> D (Unity z), Blender Z -> H.
    c = lambda v: max(1, math.ceil(v - 0.05))   # the box holds the mesh (a 0.05 m tolerance)
    return c(size.x), c(size.y), min(MaxH, c(size.z))


def box_runs(W, D, H, ink):
    out = bytearray()
    for _ in range(W * D): out += bytes((1, 0, H, ink))
    return bytes(out)


def fill_gaps_1d(row, lim):
    """row: list of bools; close interior False runs shorter than lim."""
    n = len(row); i = 0
    while i < n:
        if not row[i]:
            j = i
            while j < n and not row[j]: j += 1
            if i > 0 and j < n and j - i < lim:
                for k in range(i, j): row[k] = True
            i = j
        else: i += 1
    return row


def rasterize(bm, W, D, H, step=0.125):
    """Surface cells of the mesh on a 0.5 m grid aligned to the 1 m voxels (S2 2026-11-23): every triangle sampled at `step` metres.
    Unity axes (x = -Blender X, z = -Blender Y, y = Blender Z), grid corner at (-W/2, 0, -D/2); returns surf[fy][fz][fx]."""
    surf = np.zeros((2 * H, 2 * D, 2 * W), bool)
    lim = np.array((2 * W - 1, 2 * H - 1, 2 * D - 1))
    for t in bm.calc_loop_triangles():
        a, b, c = (np.array((-l.vert.co.x + W / 2, l.vert.co.z, -l.vert.co.y + D / 2)) for l in t)
        e = max(np.linalg.norm(b - a), np.linalg.norm(c - a), np.linalg.norm(c - b))
        n = max(1, int(math.ceil(e / step))); i = np.arange(n + 1) / n
        u, v = np.meshgrid(i, i); m = (u + v) <= 1 + 1e-9; u = u[m]; v = v[m]
        p = a + np.outer(u, b - a) + np.outer(v, c - a)
        k = np.clip(np.floor(p / 0.5).astype(int), 0, lim)
        surf[k[:, 1], k[:, 2], k[:, 0]] = True
    return surf


def flood_outside(blocked):
    """Cells a 6-connected flood reaches from the sky and the sides (the ground is closed). blocked[y][z][x] bool; returns reach[y][z][x]."""
    bl = np.pad(blocked, 1); bl[0, :, :] = True   # ground
    out = np.zeros_like(bl); out[-1, :, :] = True; out[1:, 0, :] = True; out[1:, -1, :] = True; out[1:, :, 0] = True; out[1:, :, -1] = True
    out &= ~bl
    while True:
        n = out.copy()
        n[1:] |= out[:-1]; n[:-1] |= out[1:]; n[:, 1:] |= out[:, :-1]; n[:, :-1] |= out[:, 1:]; n[:, :, 1:] |= out[:, :, :-1]; n[:, :, :-1] |= out[:, :, 1:]
        n &= ~bl
        if (n == out).all(): break
        out = n
    return out[1:-1, 1:-1, 1:-1]


SOLID_HALVES = 4   # a 1 m voxel is solid when at least this many of its 8 half-metre cells are filled mesh


def voxelize(bm, W, D, H, cache_file=None):
    """v2 (S2): the mesh rasterised at 0.5 m, the inside filled (a 6-connected flood from the sky and sides, so open kit shells and windows
    still fill), then each 1 m voxel is solid when SOLID_HALVES of its 8 half cells are. Returns occ[y][lz][lx] and ink grids."""
    bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
    if cache_file and os.path.exists(cache_file): cnt = np.load(cache_file)
    else:
        surf = rasterize(bm, W, D, H)
        fine = ~flood_outside(surf)
        cnt = fine.reshape(H, 2, D, 2, W, 2).sum(axis=(1, 3, 5))
        if cache_file: os.makedirs(os.path.dirname(cache_file), exist_ok=True); np.save(cache_file, cnt)
    occ = cnt >= SOLID_HALVES
    tree = BVHTree.FromBMesh(bm)
    byte = not len(bm.loops.layers.float_color)
    lay = bm.loops.layers.color if byte else bm.loops.layers.float_color   # the pack GLBs carry BYTE_COLOR: bmesh reads it as sRGB
    col = lay.active or (lay.values()[0] if len(lay) else None)
    face_col = []
    for f in bm.faces:
        if col is None: face_col.append((0.8, 0.75, 0.65)); continue
        cs = [l[col] for l in f.loops]
        face_col.append(tuple(sum(c[i] for c in cs) / len(cs) for i in range(3)))
    ink = [[[0] * W for _ in range(D)] for _ in range(H)]
    hollow = np.zeros_like(occ)   # a voxel with a free neighbour is on the skin: ask the mesh for its colour
    hollow[1:] |= ~occ[:-1]; hollow[:-1] |= ~occ[1:]; hollow[:, 1:] |= ~occ[:, :-1]; hollow[:, :-1] |= ~occ[:, 1:]; hollow[:, :, 1:] |= ~occ[:, :, :-1]; hollow[:, :, :-1] |= ~occ[:, :, 1:]
    hollow[-1] = True; hollow[:, 0] = hollow[:, -1] = True; hollow[:, :, 0] = hollow[:, :, -1] = True
    for y, lz, lx in zip(*np.nonzero(occ & hollow)):
        loc, nrm, fi, dist = tree.find_nearest(Vector((-(lx - W / 2 + 0.5), -(lz - D / 2 + 0.5), y + 0.5)), 1.2)
        if loc is not None: ink[y][lz][lx] = nearest_ink(face_col[fi], byte)
    return occ.tolist(), ink


def tidy(occ, ink, W, D, H, piece=''):
    # gaps under GapW wide along x and z, per layer
    for y in range(H):
        for lz in range(D):
            occ[y][lz] = fill_gaps_1d(occ[y][lz], GapW)
        for lx in range(W):
            colz = fill_gaps_1d([occ[y][lz][lx] for lz in range(D)], GapW)
            for lz in range(D): occ[y][lz][lx] = colz[lz]
    # gaps under GapH high per column
    for lz in range(D):
        for lx in range(W):
            c = fill_gaps_1d([True] + [occ[y][lz][lx] for y in range(H)], GapH)   # the street counts as solid: no arcade under 12 m
            for y in range(H): occ[y][lz][lx] = c[y + 1]
    # drop overhangs: a run off the ground narrower than MinOver in x or z (a ledge lip) goes
    for y in range(1, H):
        for lz in range(D):
            for lx in range(W):
                if not occ[y][lz][lx] or occ[y - 1][lz][lx]: continue
                wx = sum(1 for k in range(max(0, lx - MinOver + 1), min(W, lx + MinOver)) if occ[y][lz][k] and not occ[y - 1][lz][k])
                wz = sum(1 for k in range(max(0, lz - MinOver + 1), min(D, lz + MinOver)) if occ[y][k][lx] and not occ[y - 1][k][lx])
                if wx < MinOver or wz < MinOver: occ[y][lz][lx] = False
    # a pocket no opening reaches (a room behind windows, a gap the fills closed off) is solid: nothing can enter it
    reach = flood_outside(np.array(occ, bool))
    for y in range(H):
        for lz in range(D):
            for lx in range(W):
                if not occ[y][lz][lx] and not reach[y][lz][lx]: occ[y][lz][lx] = True
    # inks for filled cells: nearest ink in the column, else the shape's commonest
    counts = {}
    for y in range(H):
        for lz in range(D):
            for lx in range(W):
                if occ[y][lz][lx] and ink[y][lz][lx]: counts[ink[y][lz][lx]] = counts.get(ink[y][lz][lx], 0) + 1
    common = max(sorted(counts), key=lambda k: counts[k]) if counts else 3
    for lz in range(D):
        for lx in range(W):
            last = 0
            for y in range(H):
                if occ[y][lz][lx]:
                    if not ink[y][lz][lx]: ink[y][lz][lx] = last or common
                    last = ink[y][lz][lx]
    return occ, ink


CAPS = ('PodTower_A', 'PodTower_C')   # pieces whose voxel roof is too jagged for a mech (collision.md): they get a flat cap
CapMinArea, CapMinSide = 16.0, 4


def roof_cap(bm, occ, ink, W, D, H):
    """S2: a flat cap at the drawn roof. The drawn roof is the highest 0.25 m band of up-facing faces holding at least CapMinArea m2; the
    columns under that band's footprint (at least CapMinSide square) are solid up to the nearest whole metre and empty above it (the
    spike or step on top is view only). Returns the report: cap height, drawn roof height, offset, columns."""
    bins = {}
    for f in bm.faces:
        if f.normal.z < 0.9: continue
        k = round(f.calc_center_median().z * 4); bins[k] = bins.get(k, 0.0) + f.calc_area()
    kz = max(k for k in sorted(bins) if bins[k] >= CapMinArea)
    zb = kz / 4.0
    xs, ys = [], []
    for f in bm.faces:
        c = f.calc_center_median()
        if f.normal.z >= 0.9 and abs(round(c.z * 4) - kz) == 0: xs.append(-c.x); ys.append(-c.y)
    def span(lo, hi, n):
        cols = [i for i in range(n) if lo <= i - n / 2 + 0.5 <= hi]
        if len(cols) < CapMinSide:
            mid = int(round((lo + hi) / 2 + n / 2 - 0.5)); cols = [i for i in range(n) if abs(i - mid) <= CapMinSide // 2]
        return cols
    cx, cz = span(min(xs), max(xs), W), span(min(ys), max(ys), D)
    h = int(math.ceil(zb - 0.5))
    for lz in cz:
        for lx in cx:
            top = max([y for y in range(H) if occ[y][lz][lx]], default=-1)
            col = next((ink[y][lz][lx] for y in range(h - 1, -1, -1) if ink[y][lz][lx]), 3)
            for y in range(H):
                if y < h:
                    if not occ[y][lz][lx]: occ[y][lz][lx] = True; ink[y][lz][lx] = col
                elif occ[y][lz][lx]: occ[y][lz][lx] = False; ink[y][lz][lx] = 0
    return dict(cap_h=h, roof_z=round(zb, 2), offset=round(h - zb, 2), cols=[len(cx), len(cz)])


def runs_of(occ, ink, W, D, H):
    out = bytearray(); cells = 0
    for lz in range(D):
        for lx in range(W):
            runs = []; y = 0
            while y < H:
                if occ[y][lz][lx]:
                    k = ink[y][lz][lx]; y0 = y
                    while y < H and occ[y][lz][lx] and ink[y][lz][lx] == k: y += 1
                    runs.append((y0, y, k)); cells += y - y0
                else: y += 1
            runs = runs[:255]
            out.append(len(runs))
            for r in runs: out += bytes(r)
    return bytes(out), cells


def fnv1a(b):
    h = 14695981039346656037
    for x in b: h = ((h ^ x) * 1099511628211) & 0xFFFFFFFFFFFFFFFF
    return h


def export(bm, name, budget):
    me = bpy.data.meshes.new(name); bm.to_mesh(me)
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    for o in list(bpy.data.objects): o.select_set(o == ob)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=0.0005)
    bpy.ops.object.mode_set(mode='OBJECT')
    t = sum(len(p.vertices) - 2 for p in me.polygons)
    if t > budget:
        m = ob.modifiers.new('dec', 'DECIMATE'); m.decimate_type = 'COLLAPSE'; m.ratio = budget / float(t)
        bpy.ops.object.modifier_apply(modifier=m.name)
    for p in me.polygons: p.use_smooth = False
    me.materials.clear(); mat = bpy.data.materials.get('KB_Lit') or bpy.data.materials.new('KB_Lit'); me.materials.append(mat)
    if me.color_attributes:
        me.color_attributes.active_color = me.color_attributes[0]; me.color_attributes.render_color_index = 0
    path = os.path.join(OUT, name + '.glb')
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_yup=True, export_texcoords=False,
                              export_vertex_color='ACTIVE', export_all_vertex_colors=False, export_materials='EXPORT',
                              export_normals=True, export_tangents=False, export_apply=True, export_extras=False, export_cameras=False,
                              export_lights=False)
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    bpy.data.objects.remove(ob)
    return t, tris, os.path.getsize(path)


def write_cs(rows, boxes):
    L = []
    L.append('// <auto-generated> by art/hardlight/kit/kitbash/blender/shape_bake.py (ASSET-102 r4, Undercity pass C). Do not edit; re-run the bake.')
    L.append('// %s. Runs: base64; for each column lz * W + lx, a count byte n, then n x (y0, y1, ink) bytes: solid for y0 <= y < y1,' % ('v0 boxes' if boxes else 'v1 voxels'))
    L.append('// y in metres above the street (grid row 1 + y). Hash: FNV-1a 64 of the decoded bytes. Rot 0: W along x, D along z, Front 2 (+z).')
    L.append('// Mesh: HlMeshRefs entry uc-kit-bldg-<piece> (Key after the slash), origin at the footprint centre on the ground, scale 1.')
    L.append('namespace Hardlight.Gen')
    L.append('{')
    L.append('    public enum UcKitRole : byte { Shanty, Tenement, Megablock, Walled, Tower }')
    L.append('')
    L.append('    /// <summary>One whole kit building as voxels (the data contract; decode, rot and stamp live in UcKitShape.cs).</summary>')
    L.append('    public sealed partial class UcKitShape')
    L.append('    {')
    L.append('        public int Id; public string Key; public string Mesh; public UcKitRole Role; public int W, D, H, Front; public string Runs; public ulong Hash;')
    L.append('    }')
    L.append('')
    L.append('    public static partial class UcKitShapes')
    L.append('    {')
    L.append('        public const bool Boxes = %s;' % ('true' if boxes else 'false'))
    L.append('        public static readonly UcKitShape[] All =')
    L.append('        {')
    for r in rows:
        L.append('            new UcKitShape { Id = %d, Key = "%s", Mesh = "%s", Role = UcKitRole.%s, W = %d, D = %d, H = %d, Front = %d, Hash = 0x%016XUL,'
                 % (r['id'], r['key'], r['mesh'], ROLE[r['role']], r['W'], r['D'], r['H'], r['front'], r['hash']))
        L.append('                Runs = "%s" },' % r['runs'])
    L.append('        };')
    L.append('    }')
    L.append('}')
    os.makedirs(os.path.dirname(GCS), exist_ok=True)
    open(GCS, 'w', newline='\n').write('\n'.join(L) + '\n')


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    global SOLID_HALVES
    for a in argv:
        if a.startswith('--halves='): SOLID_HALVES = int(a.split('=', 1)[1])
    boxes = '--boxes' in argv; do_export = '--no-export' not in argv
    only = [a.split('=', 1)[1] for a in argv if a.startswith('--only=')]
    cache = ([a.split('=', 1)[1] for a in argv if a.startswith('--cache=')] or [None])[0]   # dev: keep the raw voxelize result per piece
    prev = {r['id']: r for r in json.load(open(REPORT))['shapes']} if os.path.exists(REPORT) else {}
    os.makedirs(OUT, exist_ok=True)
    rows = [None] * len(SHAPES)
    old = {}
    if only and os.path.exists(REPORT):
        for r in json.load(open(REPORT))['shapes']: old[r['id']] = r
    by_pack = {}
    for i, s in enumerate(SHAPES): by_pack.setdefault(s[0], []).append(i)
    for pk in sorted(by_pack):
        objs = None
        for i in by_pack[pk]:
            _, piece, role, budget = SHAPES[i]; scale = SCALE
            if only and piece not in only and i in old: rows[i] = old[i]; continue
            if objs is None: objs = load(pk)
            bm, size = piece_bm(objs, piece, pk, scale)
            W, D, H = dims(size); cap = None
            if boxes:
                raw, cells = box_runs(W, D, H, BOX_INK[role]), W * D * H
            else:
                occ, ink = voxelize(bm, W, D, H, os.path.join(cache, piece + '.npy') if cache else None)
                occ, ink = tidy(occ, ink, W, D, H, piece)
                cap = roof_cap(bm, occ, ink, W, D, H) if piece in CAPS else None
                if cap: print('ASSET-102 cap %s: %s' % (piece, cap))
                raw, cells = runs_of(occ, ink, W, D, H)
            mesh = 'uc-kit-bldg-' + piece
            t0 = t1 = nbytes = 0
            f1 = fbytes = 0
            if do_export:
                t0, t1, nbytes = export(bm.copy(), mesh, budget)
                _, f1, fbytes = export(bm.copy(), mesh + FAR, max(120, int(t1 * FarShare)))   # the far LOD (push 2): about 30% of the near mesh
            bm.free()
            if not do_export and i in prev:   # --no-export keeps the report's mesh numbers
                t0, t1, nbytes, f1, fbytes = (prev[i].get(k, 0) for k in ('tris_before', 'tris_after', 'bytes', 'far_tris', 'far_bytes'))
            rows[i] = dict(id=i, key=('tower' if pk == TOWER else pk[:7]) + '/' + piece, mesh=mesh, role=role, scale=scale, W=W, D=D, H=H, front=2,
                           size=[round(size.x, 2), round(size.y, 2), round(size.z, 2)], cells=cells, tris_before=t0, tris_after=t1, far_tris=f1, far_bytes=fbytes,
                           bytes=nbytes, hash=fnv1a(raw), cap=cap, runs=base64.b64encode(raw).decode('ascii'))
            print('ASSET-102 bldg %-34s %3d x %3d x %3d  cells %7d  tris %5d  %7d bytes' % (piece, W, D, H, cells, t1, nbytes))
    write_cs(rows, boxes)
    extras = bake_extras() if do_export else (json.load(open(REPORT)).get('extras', []) if os.path.exists(REPORT) else [])
    rep = [{k: v for k, v in r.items() if k != 'runs'} for r in rows]
    json.dump(dict(boxes=boxes, shapes=rep, extras=extras, bytes=sum(r['bytes'] + r.get('far_bytes', 0) for r in rep) + sum(e['bytes'] for e in extras),
                   tris=sum(r['tris_after'] for r in rep)),
              open(REPORT, 'w'), indent=1, sort_keys=True)
    print('ASSET-102 bldg: %d shapes, %d tris, %d bytes' % (len(rep), sum(r['tris_after'] for r in rep), sum(r['bytes'] for r in rep)))


# ---- view-only pieces (push 2): no voxels, no table; the view places them over Gen's own voxels or outside the grid.
# (pack, piece, out name, triangle budget, keep: metres kept under the road ('road') or the top (None: whole), origin: 'base' footprint centre on the
# ground, 'road' footprint centre at the main up-facing surface (the deck's road))
EXTRAS = [
    ('pack_03_highways', 'HW_Straight_16m_4Lane', 'uc-kit-hw-Straight16', 700, 2.0, 'road'),
    ('pack_03_highways', 'HW_Pier_Straddle_DoubleCol', 'uc-kit-hw-Pier', 400, None, 'base'),
    ('pack_04_roads_skywalks', 'Skywalk_Brutalist_Conduit', 'uc-kit-sky-Conduit', 900, None, 'base'),
    ('pack_02_mega_skyline', 'BG_01_Slanted_XBrace_Tower', 'uc-kit-bg-BG_01', 700, None, 'base'),
    ('pack_02_mega_skyline', 'BG_02_Blocky_Cutout_Tower', 'uc-kit-bg-BG_02', 600, None, 'base'),
    ('pack_02_mega_skyline', 'BG_03_Pyramid_Base_Monolith', 'uc-kit-bg-BG_03', 600, None, 'base'),
    ('pack_02_mega_skyline', 'BG_04_Twin_Silo_Refinery', 'uc-kit-bg-BG_04', 600, None, 'base'),
    ('pack_02_mega_skyline', 'BG_05_Cantilever_Vent_Block', 'uc-kit-bg-BG_05', 500, None, 'base'),
    ('pack_02_mega_skyline', 'BG_06_Narrow_Stepped_Spire', 'uc-kit-bg-BG_06', 600, None, 'base'),
    ('pack_02_mega_skyline', 'BG_08_Corner_Industrial_Tower', 'uc-kit-bg-BG_08', 500, None, 'base'),
    ('pack_02_mega_skyline', 'Mega_01_Cantilever_Arcology', 'uc-kit-bg-Mega_01', 2400, None, 'base'),
    ('pack_02_mega_skyline', 'Mega_02_Split_Monolith', 'uc-kit-bg-Mega_02', 1800, None, 'base'),
]
FAR, FarShare = '-far', 0.3


def crop_below(bm, z):
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    bmesh.ops.bisect_plane(bm, geom=geom, dist=0.0005, plane_co=(0, 0, z), plane_no=(0, 0, 1), clear_inner=True, clear_outer=False)


def road_z(bm):
    """The height of the largest up-facing area (0.25 m bins): the deck's road surface."""
    bins = {}
    for f in bm.faces:
        if f.normal.z < 0.9: continue
        k = round(f.calc_center_median().z * 4); bins[k] = bins.get(k, 0.0) + f.calc_area()
    return max(sorted(bins), key=lambda k: bins[k]) / 4.0 if bins else 0.0


def bake_extras():
    out = []
    by_pack = {}
    for e in EXTRAS: by_pack.setdefault(e[0], []).append(e)
    for pk in sorted(by_pack):
        objs = load(pk)
        for _, piece, name, budget, keep_top, origin in by_pack[pk]:
            if piece not in objs: print('ASSET-102 extra: missing', pk, piece); continue
            bm, size = piece_bm(objs, piece, pk, 1.0)   # footprint centre at x, y 0, foot at z 0
            if keep_top is not None: crop_below(bm, (road_z(bm) if origin == 'road' else size.z) - keep_top)
            vs = [v.co for v in bm.verts]
            z0 = road_z(bm) if origin == 'road' else min(v.z for v in vs)
            bmesh.ops.translate(bm, vec=(0, 0, -z0), verts=bm.verts)
            vs = [v.co for v in bm.verts]
            lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))); hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
            t0, t1, nbytes = export(bm, name, budget)
            out.append(dict(name=name, pack=pk, piece=piece, tris_before=t0, tris_after=t1, bytes=nbytes, origin=origin,
                            lo=[round(lo.x, 2), round(lo.y, 2), round(lo.z, 2)], hi=[round(hi.x, 2), round(hi.y, 2), round(hi.z, 2)]))
            print('ASSET-102 extra %-28s tris %5d  %7d bytes  z %.2f..%.2f' % (name, t1, nbytes, lo.z, hi.z))
    return out


main()
