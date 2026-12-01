# Industrial Zone pack voxelizer (plan K3, design/plans/2026-12-01-foundry-overhaul.md): one pack object to a 1 m voxel shape, the way Hardlight's own
# kit buildings are (Gen/Kit/UcKitShapes.g.cs: per column, solid runs of (y0, y1, ink)). Automatic mesh decimation shreds these heroes (see the plan, 2.1), so the
# game look for a pack piece is its voxel massing in the Foundry palette inks, drawn by the greedy mesher like every other voxel in the district.
# Surface samples of every triangle mark voxels (the ink from the material's name), vertical gaps of at most MAXGAP metres are filled (arches and underpasses
# taller than that stay open), the shape is scaled by SCALE and its footprint is cut to whole metres with the ground at y 0.
# Cleanup (finding 9, thin parts speckle): loose parts (connected components of the evaluated mesh) whose smallest bound is under THIN metres (railings, cables,
# ladders) are skipped before sampling (assemblies of 40 m or more only, props are thin parts themselves); after filling, solid voxels with at most one face neighbour are removed (twice, never out of a vertical run of 4 or more,
# so legs and trestles stay) and empty voxels with all 4 horizontal neighbours solid are filled with their majority ink; lone ink dither is recoloured.
# The raw pack stays out of git and out of any image or 3D model (the listing says no AI use); the output is a derived voxel shape (runs only).
#
#   blender --background --disable-autoexec <file.blend> --python iz_voxelize.py -- <object name> <out.json> [scale] [maxgap]
import bpy, json, os, sys
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
name, out = argv[0], argv[1]
scale = float(argv[2]) if len(argv) > 2 else 1.0
maxgap = int(argv[3]) if len(argv) > 3 else 6
THIN = 0.6
BIG = 40.0   # metres: assemblies at least this long drop thin parts

INKS = ["Slate", "Rust", "Ochre", "Stone", "Podium", "AwnRed", "Indigo"]   # indices 1..: gunmetal, sodium orange, sodium light, grey, trim, red, (spare)
def klass(mat):
    # Foundry palette: gunmetal Slate is the mass; Rust only for pipes and rust_basic; Ochre for yellow; Stone concrete; AwnRed red and barrels; Podium trims and beams
    n = (mat.name if mat else "").lower()
    if "red" in n or "barrel_b" in n: return "AwnRed"
    if "yellow" in n: return "Ochre"
    if "rust_basic" in n or ("pipe" in n and "support" not in n and "trim" not in n and "rust" in n): return "Rust"
    if "trim" in n or "details" in n or "beams" in n or "support" in n: return "Podium"
    if "concrete" in n or "ground" in n: return "Stone"
    return "Slate"

o = bpy.data.objects[name]
dg = bpy.context.evaluated_depsgraph_get()
me = o.evaluated_get(dg).to_mesh()
me.calc_loop_triangles()
nv = len(me.vertices); nt = len(me.loop_triangles)
co = np.empty(nv * 3, dtype=np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
M = np.array(o.matrix_world, dtype=np.float32)
co = (co @ M[:3, :3].T + M[:3, 3]) * scale
tri = np.empty(nt * 3, dtype=np.int32); me.loop_triangles.foreach_get("vertices", tri); tri = tri.reshape(-1, 3)
pm = np.empty(nt, dtype=np.int32); me.loop_triangles.foreach_get("material_index", pm)
mats = list(me.materials) or [None]
ink_of_mat = np.array([INKS.index(klass(m)) + 1 for m in mats], dtype=np.uint8)
pm = np.clip(pm, 0, len(mats) - 1)

# loose parts by union-find over triangle vertex indices (pointer jumping, vectorized); drop parts thinner than THIN on their smallest bound
def components(nv, tri):
    e = np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]]]); lab = np.arange(nv, dtype=np.int32)
    while True:
        m = np.minimum(lab[e[:, 0]], lab[e[:, 1]])
        new = lab.copy(); np.minimum.at(new, e[:, 0], m); np.minimum.at(new, e[:, 1], m)
        new = new[new]
        if np.array_equal(new, lab): return lab
        lab = new
lab = components(nv, tri); tl = lab[tri[:, 0]]
uniq, inv = np.unique(lab, return_inverse=True)
pmin = np.full((len(uniq), 3), np.inf, dtype=np.float32); pmax = np.full((len(uniq), 3), -np.inf, dtype=np.float32)
for a in range(3): np.minimum.at(pmin[:, a], inv, co[:, a]); np.maximum.at(pmax[:, a], inv, co[:, a])
thin = (pmax - pmin).min(axis=1) < THIN
if (co.max(axis=0) - co.min(axis=0)).max() < BIG: thin[:] = False     # props are small thin parts themselves (barrels, lamps): only assemblies shed them
keep = ~thin[np.searchsorted(uniq, tl)]
tris_total = len(tri); parts_thin = int(thin.sum()); parts_total = len(uniq)
if keep.any(): tri = tri[keep]; pm = pm[keep]
co_all = co
kv = co[np.unique(tri)]
lo = np.floor(kv.min(axis=0)).astype(np.int32); co -= lo.astype(np.float32)
W, D, H = (np.ceil(kv.max(axis=0) - lo).astype(np.int32) + 1)[[0, 1, 2]]          # Blender: x, y plan, z up
grid = np.zeros((W, D, H), dtype=np.uint8)
A, B, C = co[tri[:, 0]], co[tri[:, 1]], co[tri[:, 2]]
area = 0.5 * np.linalg.norm(np.cross(B - A, C - A), axis=1)
longest = np.maximum.reduce([np.linalg.norm(B - A, axis=1), np.linalg.norm(C - B, axis=1), np.linalg.norm(A - C, axis=1)])
n = np.clip(np.ceil(longest / 0.35).astype(np.int32) ** 2 // 2 + 1, 1, 4000)      # samples per triangle: enough that no voxel the triangle crosses is missed
rng = np.random.default_rng(7)
for k in np.unique(n):
    idx = np.nonzero(n == k)[0]
    for _ in range(int(k)):
        u = rng.random(len(idx), dtype=np.float32); v = rng.random(len(idx), dtype=np.float32)
        f = u + v > 1; u[f] = 1 - u[f]; v[f] = 1 - v[f]
        p = A[idx] + (B[idx] - A[idx]) * u[:, None] + (C[idx] - A[idx]) * v[:, None]
        g = np.floor(p).astype(np.int32)
        grid[g[:, 0].clip(0, W - 1), g[:, 1].clip(0, D - 1), g[:, 2].clip(0, H - 1)] = ink_of_mat[pm[idx]]
    if k == 1:
        pass

# fill vertical gaps up to maxgap (solid massing), column by column
for x in range(W):
    for y in range(D):
        col = grid[x, y]
        nz = np.nonzero(col)[0]
        if len(nz) < 2: continue
        for a, b in zip(nz[:-1], nz[1:]):
            if 1 < b - a <= maxgap + 1: col[a + 1:b] = col[a]

# cleanup: remove voxels with at most one face neighbour (twice) unless in a vertical run of 4+, then fill horizontal holes (4 solid neighbours)
def vruns4(g):
    s_ = g > 0; up = np.zeros(s_.shape, np.int16); dn = np.zeros(s_.shape, np.int16); up[:, :, 0] = s_[:, :, 0]; dn[:, :, -1] = s_[:, :, -1]
    for z in range(1, s_.shape[2]): up[:, :, z] = np.where(s_[:, :, z], up[:, :, z - 1] + 1, 0)
    for z in range(s_.shape[2] - 2, -1, -1): dn[:, :, z] = np.where(s_[:, :, z], dn[:, :, z + 1] + 1, 0)
    return s_ & (up + dn - 1 >= 4)     # run length = up + dn - 1 (both count the voxel itself)
def nbr6(s_):
    p = np.pad(s_, 1).astype(np.int8)
    return (p[2:, 1:-1, 1:-1] + p[:-2, 1:-1, 1:-1] + p[1:-1, 2:, 1:-1] + p[1:-1, :-2, 1:-1] + p[1:-1, 1:-1, 2:] + p[1:-1, 1:-1, :-2])
removed = 0
for _ in range(2):
    protect = vruns4(grid); s_ = grid > 0
    kill = s_ & (nbr6(s_) <= 1) & ~protect
    removed += int(kill.sum()); grid[kill] = 0
added = 0
for _ in range(1):
    s_ = grid > 0; p = np.pad(grid, ((1, 1), (1, 1), (0, 0)))
    nb = [p[2:, 1:-1], p[:-2, 1:-1], p[1:-1, 2:], p[1:-1, :-2]]
    allsolid = ~s_ & (nb[0] > 0) & (nb[1] > 0) & (nb[2] > 0) & (nb[3] > 0)
    cnt = np.stack([sum((n_ == i).astype(np.int8) for n_ in nb) for i in range(1, len(INKS) + 1)])
    maj = (cnt.argmax(axis=0) + 1).astype(np.uint8)
    grid[allsolid] = maj[allsolid]; added += int(allsolid.sum())

# ink dither: a surface voxel whose ink has at most 7 of its 26 neighbours the same, while another ink holds 10 or more, takes that ink (inner and outer faces of a
# shell write different materials into the same voxels, which shows as light vertical dashes); trim lines and ring beads have more same-ink neighbours and stay
def box26(m):
    p = np.pad(m.astype(np.int16), 1); o_ = np.zeros(m.shape, np.int16)
    for dx in (0, 1, 2):
        for dy in (0, 1, 2):
            for dz in (0, 1, 2):
                if (dx, dy, dz) != (1, 1, 1): o_ += p[dx:dx + m.shape[0], dy:dy + m.shape[1], dz:dz + m.shape[2]]
    return o_
recolored = 0
cnts = np.stack([box26(grid == i) for i in range(1, len(INKS) + 1)])
own = np.take_along_axis(cnts, np.clip(grid.astype(np.int64) - 1, 0, None)[None], axis=0)[0]
maj = (cnts.argmax(axis=0) + 1).astype(np.uint8)
flip = (grid > 0) & (own <= 7) & (cnts.max(axis=0) >= 10) & (maj != grid)
recolored = int(flip.sum()); grid[flip] = maj[flip]

shape = {"piece": name, "scale": scale, "w": int(W), "d": int(D), "h": int(H), "inks": INKS, "runs": []}
for z in range(D):
    for x in range(W):
        col = grid[x, z]; runs = []; y = 0
        while y < H:
            if col[y] == 0: y += 1; continue
            y0, c = y, col[y]
            while y < H and col[y] == c: y += 1
            runs.append([y0, y, int(c)])
        shape["runs"].append(runs)                       # column index = z * w + x, as KitShape.Runs
os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
json.dump(shape, open(out, "w"), separators=(",", ":"))
filled = int((grid > 0).sum())
share = {INKS[i - 1]: round(100.0 * int((grid == i).sum()) / max(filled, 1)) for i in range(1, len(INKS) + 1)}
print("iz_voxelize:", name, "grid", int(W), int(D), int(H), "voxels", filled, "thin parts dropped", parts_thin, "of", parts_total, "removed", removed, "added", added, "recolored", recolored, "bytes", os.path.getsize(out), "ink%", share)
