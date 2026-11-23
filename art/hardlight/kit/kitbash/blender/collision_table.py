"""Undercity kit collision table (S2, 2026-11-23): voxels (UcKitShapes.g.cs) against the kit mesh (uc-kit-bldg-*.glb).

    python3 art/hardlight/kit/kitbash/blender/collision_table.py [--md out.md] [--only Piece]

Plain Python (numpy, trimesh, scipy), no Blender. The method of the tour's collision.md: mesh voxelised at 0.5 m and filled (binary
fill of the surface, an estimate: the kit meshes are open shells), mirrored on x (glTF to Unity). Reported per piece:
- mesh outside voxels: share of filled 0.5 m mesh cells whose centre lies in no solid voxel;
- voxels outside mesh: share of solid 1 m voxels where none of 8 sample points (+-0.25 m round the centre) is in the filled mesh;
- roof: the highest top and the largest flat square (in the voxel height map) at 100 % scale.
"""
import re, sys, os, base64, json
import numpy as np, trimesh
from scipy import ndimage

REPO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', '..', '..'))
GCS = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Gen', 'Kit', 'UcKitShapes.g.cs')
MESH = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Art', 'Meshes', 'UndercityKit', 'bldg')
PITCH = 0.5


def decode(path=os.environ.get('CT_GCS', GCS)):
    txt = open(path).read(); out = []
    for m in re.finditer(r'Id = (\d+), Key = "([^"]+)", Mesh = "([^"]+)", Role = UcKitRole\.(\w+), W = (\d+), D = (\d+), H = (\d+).*?Runs = "([^"]*)"', txt, re.S):
        i, key, mesh, role, W, D, H = int(m[1]), m[2], m[3], m[4], int(m[5]), int(m[6]), int(m[7])
        raw = base64.b64decode(m[8]); occ = np.zeros((H, D, W), bool); p = 0
        for lz in range(D):
            for lx in range(W):
                n = raw[p]; p += 1
                for _ in range(n):
                    y0, y1 = raw[p], raw[p + 1]; p += 3; occ[y0:y1, lz, lx] = True
        out.append(dict(id=i, key=key, mesh=mesh, role=role, W=W, D=D, H=H, occ=occ))
    return out


def flat_square(h):
    """Largest square of equal height in a height map h[D, W]; returns (side, height)."""
    best = (0, 0); D, W = h.shape
    hs = sorted(set(h.flat), reverse=True)
    for y0 in hs:
        if y0 <= 0: continue
        m = (h == y0); dp = np.zeros((D + 1, W + 1), int)
        for z in range(D):
            for x in range(W):
                if m[z, x]: dp[z + 1, x + 1] = 1 + min(dp[z, x], dp[z, x + 1], dp[z + 1, x])
        s = dp.max()
        if s > best[0]: best = (int(s), int(y0))
    return best


def measure(s):
    W, D, H, occ = s['W'], s['D'], s['H'], s['occ']
    cf = os.environ.get('CT_CACHE'); cp = os.path.join(cf, s['mesh'] + '.npy') if cf else None
    if cp and os.path.exists(cp): pts = np.load(cp)
    else:
        me = trimesh.load(os.path.join(MESH, s['mesh'] + '.glb'), force='mesh')
        v = me.vertices.copy(); v[:, 0] *= -1; v += 0.25   # +0.25: the 0.5 m cell centres land on the quarter points of the 1 m cells (no ties)
        me = trimesh.Trimesh(v, me.faces, process=False)
        vox = me.voxelized(PITCH).fill()
        pts = np.asarray(vox.points) - 0.25   # cell centres (x, y up, z) in voxel space: y = height
        if cp: os.makedirs(cf, exist_ok=True); np.save(cp, pts)
    # voxel cell (lx, y, lz) spans x in [lx - W/2, +1], z in [lz - D/2, +1]
    def solid_at(p):
        lx = np.floor(p[:, 0] + W / 2).astype(int); lz = np.floor(p[:, 2] + D / 2).astype(int); y = np.floor(p[:, 1]).astype(int)
        ok = (lx >= 0) & (lx < W) & (lz >= 0) & (lz < D) & (y >= 0) & (y < H)
        r = np.zeros(len(p), bool); r[ok] = occ[y[ok], lz[ok], lx[ok]]; return r
    outside = 1.0 - solid_at(pts).mean()
    ys, zs, xs = np.nonzero(occ); c = np.stack([xs - W / 2 + 0.5, ys + 0.5, zs - D / 2 + 0.5], 1)
    def vox_out(P):
        org = P.min(0); ij = np.round((P - org) / PITCH).astype(int)
        grid = np.zeros(ij.max(0) + 1, bool); grid[tuple(ij.T)] = True
        def mesh_at(p):
            k = np.round((p - org) / PITCH).astype(int); ok = (k >= 0).all(1) & (k < grid.shape).all(1)
            r = np.zeros(len(p), bool); r[ok] = grid[tuple(k[ok].T)]; return r
        back = np.zeros(len(c), bool)
        for dx in (-.25, .25):
            for dy in (-.25, .25):
                for dz in (-.25, .25): back |= mesh_at(c + (dx, dy, dz))
        return 1.0 - back.mean()
    vo = vox_out(pts)
    h = np.array([[max([y + 1 for y in range(H) if occ[y, lz, lx]], default=0) for lx in range(W)] for lz in range(D)])
    sq = flat_square(h)
    return dict(mesh_out=outside, vox_out=vo,  top=int(h.max()), sq=sq[0], sq_h=sq[1], cells=int(occ.sum()))


def main():
    a = sys.argv[1:]; only = a[a.index('--only') + 1] if '--only' in a else None
    rows = []
    for s in decode():
        if only and only not in s['key']: continue
        r = measure(s); r.update(key=s['key'], id=s['id']); rows.append(r)
        print('%2d %-44s mesh-out %5.1f %%  vox-out %5.1f %%  top %2d  flat %2d x %2d at %2d  cells %d' % (
            r['id'] + 1, r['key'], 100 * r['mesh_out'], 100 * r['vox_out'], r['top'], r['sq'], r['sq'], r['sq_h'], r['cells']))
    if '--md' in a:
        with open(a[a.index('--md') + 1], 'w') as f:
            f.write('| # | Piece | Mesh volume outside voxels | Voxels outside mesh | Highest top, m | Largest flat square at 100 % (height) | Solid cells |\n| --- | --- | --- | --- | --- | --- | --- |\n')
            for r in rows:
                f.write('| %d | %s | %.1f %% | %.1f %% | %d | %d x %d m at %d m | %d |\n' % (r['id'] + 1, r['key'], 100 * r['mesh_out'], 100 * r['vox_out'], r['top'], r['sq'], r['sq'], r['sq_h'], r['cells']))


main()
