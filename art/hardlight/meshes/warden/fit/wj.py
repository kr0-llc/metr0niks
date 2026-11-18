# ASSET-068 joint fits (runbook step 8), adapted from juggernaut/fit/joints.py.
# ball(): RANSAC sphere on vertices+normals (outward normals). cup(): the same with inward normals,
# then the bore axis = smallest-eigenvalue eigenvector of the inliers' normal covariance,
# radius = median distance of inliers to the axis, seat = inlier centroid on the axis, mouth = 95% quantile along the axis.
import numpy as np, trimesh
def load(p):
    s = trimesh.load(p, force='scene'); m = s.dump(concatenate=True)
    m.merge_vertices(merge_tex=True, merge_norm=True)
    return m, np.asarray(m.vertices), np.asarray(m.vertex_normals)
def sphere(P, N, sign, rmin, rmax, iters=8000, tol=0.08, seed=1):
    rng = np.random.default_rng(seed); best = None
    for _ in range(iters):
        i, j = rng.choice(len(P), 2, replace=False)
        na, nb = N[i] * sign, N[j] * sign; d = nb - na; dd = d @ d
        if dd < 1e-4: continue
        r = (P[j] - P[i]) @ d / dd
        if not (rmin < r < rmax): continue
        c = P[i] - r * na
        dist = np.linalg.norm(P - c, axis=1); dirs = (P - c) / np.maximum(dist[:, None], 1e-9)
        ok = (np.abs(dist - r) < tol * r) & ((dirs * N * sign).sum(1) > 0.7)
        k = ok.sum()
        if k < 12: continue
        cov = np.linalg.norm(dirs[ok].mean(0)); score = k * (1.2 - cov)
        if best is None or score > best[0]: best = (score, c, r, int(k), float(cov), ok)
    if best is None: return None
    _, c, r, k, cov, ok = best
    # least-squares refine on inliers
    Q = P[ok]; A = np.c_[2 * Q, np.ones(len(Q))]; b = (Q ** 2).sum(1)
    x = np.linalg.lstsq(A, b, rcond=None)[0]; c2 = x[:3]; r2 = np.sqrt(x[3] + c2 @ c2)
    if abs(r2 - r) < 0.25 * r and np.linalg.norm(c2 - c) < 0.5 * r: c, r = c2, r2
    return dict(center=np.round(c, 5).tolist(), r=round(float(r), 5), inliers=k, cov=round(cov, 2))
def cup(P, N, rmin, rmax, out_hint, iters=8000):
    f = sphere(P, N, -1, rmin, rmax, iters=iters, tol=0.15)
    if f is None: return None
    c = np.array(f['center']); r = f['r']
    dist = np.linalg.norm(P - c, axis=1); dirs = (P - c) / np.maximum(dist[:, None], 1e-9)
    ok = (np.abs(dist - r) < 0.6 * r) & ((dirs * -N).sum(1) > 0.4)
    Q, M = P[ok], N[ok]
    w, U = np.linalg.eigh(np.cov(M.T)); ax = U[:, 0]
    if ax @ np.asarray(out_hint, float) < 0: ax = -ax
    rad = np.linalg.norm((Q - c) - np.outer((Q - c) @ ax, ax), axis=1)
    keep = np.abs(rad - np.median(rad)) < 0.3 * np.median(rad)
    Q = Q[keep]; t = (Q - c) @ ax
    seat = c + ax * np.median(t); mouth = c + ax * np.quantile(t, 0.95)
    return dict(seat=np.round(seat, 5).tolist(), mouth=np.round(mouth, 5).tolist(), axis=np.round(ax, 4).tolist(),
                r=round(float(np.median(rad[keep])), 5), n=int(keep.sum()), depth=round(float(np.quantile(t, 0.95) - np.quantile(t, 0.05)), 5),
                sphere_r=r, eig=np.round(w, 4).tolist())
