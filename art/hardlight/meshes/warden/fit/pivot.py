# Set pivot and scale on a decimated part GLB.
#   python pivot.py in.glb out.glb MODE LENGTH [ball_hint_x,y,z]
# MODE base: hull; pivot = base centre, scaled so the widest horizontal side = LENGTH (W units).
# MODE ball: limb; RANSAC ball fit (runbook step 8) near the hint direction (unit vector from centre, default +Y),
#            pivot = ball centre, scaled so the longest bbox side = LENGTH. Prints the ball fit.
import sys, os, json, numpy as np, trimesh
src, dst, mode, length = sys.argv[1], sys.argv[2], sys.argv[3], float(sys.argv[4])
hint = np.array([float(t) for t in sys.argv[5].split(',')]) if len(sys.argv) > 5 else np.array([0, 1.0, 0])
sc = trimesh.load(src); m = sc.dump(concatenate=True) if isinstance(sc, trimesh.Scene) else sc
V = np.asarray(m.vertices).copy()
info = {}
if mode == 'base':
    lo, hi = V.min(0), V.max(0)
    piv = np.array([(lo[0] + hi[0]) / 2, lo[1], (lo[2] + hi[2]) / 2]); k = length / max(hi[0] - lo[0], hi[2] - lo[2])
else:
    N = np.asarray(m.vertex_normals); c = V.mean(0); ext = (V.max(0) - V.min(0)).max()
    h = hint / np.linalg.norm(hint)
    proj = (V - c) @ h; far = proj.max()
    REG = float(os.environ.get('REG', '0.30')); RMAX = float(os.environ.get('RMAX', '0.20'))
    reg = np.nonzero(proj > far - REG * ext)[0]          # the ball end region
    P, Nn = V[reg], N[reg]
    rng = np.random.default_rng(1); best = (0, None, None)
    for _ in range(6000):
        i, j = rng.choice(len(P), 2, replace=False)
        d = Nn[j] - Nn[i]
        if d @ d < 1e-4: continue
        r = (P[j] - P[i]) @ d / (d @ d)
        if not (0.02 * ext < r < RMAX * ext): continue
        cc = P[i] - r * Nn[i]
        # wait: c = a - r*na means normals point outward from centre with r>0 when written c = a - r n
        dist = np.linalg.norm(P - cc, axis=1)
        out = ((P - cc) * Nn).sum(1) > 0
        inl = (np.abs(dist - r) < 0.08 * r) & out
        # spread: count distinct directions
        if inl.sum() < 30: continue
        dirs = (P[inl] - cc) / r; spread = np.linalg.norm(dirs.mean(0))
        score = inl.sum() * (1.2 - spread)
        if score > best[0]: best = (score, cc, r, int(inl.sum()), float(spread))
    _, piv, r, ninl, spread = best
    k = length / ext
    info = {'ball_centre_raw': piv.round(4).tolist(), 'ball_r_raw': round(float(r), 4), 'inliers': ninl, 'spread': round(spread, 3),
            'ball_d_over_extent': round(2 * float(r) / ext, 3)}
T = np.eye(4); T[:3, :3] *= k; T[:3, 3] = -k * piv
if isinstance(sc, trimesh.Scene):
    out = sc.dump(concatenate=True)
else:
    out = sc
out.apply_transform(T)
out.export(dst)
info.update({'mode': mode, 'scale': round(float(k), 5), 'faces': int(len(out.faces)), 'extents': np.round(out.extents, 4).tolist()})
if mode != 'base': info['ball_r_scaled'] = round(float(info['ball_r_raw'] * k), 4)
print(json.dumps(info))
