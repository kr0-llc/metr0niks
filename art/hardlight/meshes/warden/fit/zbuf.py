# Orthographic z-buffer for a triangle mesh (numpy, no GL). view(V,F,d,px) looks at the mesh FROM direction d
# (unit vector from the model toward the camera). Returns Z (toward camera, -inf = empty) and a back-projector.
import numpy as np
def basis(d):
    d = np.asarray(d, float); d /= np.linalg.norm(d)
    up = np.array([0, 1.0, 0]) if abs(d[1]) < 0.95 else np.array([0, 0, 1.0])
    x = np.cross(up, d); x /= np.linalg.norm(x); y = np.cross(d, x)
    return np.stack([x, y, d])
def view(V, F, d, px=500, c0=None, rad=None):
    R = basis(d); c0 = V.mean(0) if c0 is None else c0
    rad = np.linalg.norm(V - c0, axis=1).max() if rad is None else rad
    P = (V - c0) @ R.T; s = px * 0.48 / rad
    X = P[:, 0] * s + px / 2; Y = px / 2 - P[:, 1] * s; Z = P[:, 2]
    zb = np.full((px, px), -np.inf); fid = -np.ones((px, px), int)
    for f in range(len(F)):
        ia, ib, ic = F[f]; xa, xb, xc = X[ia], X[ib], X[ic]; ya, yb, yc = Y[ia], Y[ib], Y[ic]
        x0, x1 = int(max(min(xa, xb, xc), 0)), int(min(max(xa, xb, xc) + 1, px - 1)); y0, y1 = int(max(min(ya, yb, yc), 0)), int(min(max(ya, yb, yc) + 1, px - 1))
        if x1 < x0 or y1 < y0: continue
        dd = (yb - yc) * (xa - xc) + (xc - xb) * (ya - yc)
        if abs(dd) < 1e-9: continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        l1 = ((yb - yc) * (gx - xc) + (xc - xb) * (gy - yc)) / dd; l2 = ((yc - ya) * (gx - xc) + (xa - xc) * (gy - yc)) / dd; l3 = 1 - l1 - l2
        ok = (l1 >= 0) & (l2 >= 0) & (l3 >= 0)
        if not ok.any(): continue
        z = (l1 * Z[ia] + l2 * Z[ib] + l3 * Z[ic])[ok]; iy, ix = (gy[ok] - 0.5).astype(int), (gx[ok] - 0.5).astype(int)
        c = z > zb[iy, ix]; zb[iy[c], ix[c]] = z[c]; fid[iy[c], ix[c]] = f
    def back(u, v, z):  # pixel (u right, v down) and depth -> model point
        return c0 + R.T @ np.array([(u + 0.5 - px / 2) / s, (px / 2 - v - 0.5) / s, z])
    return zb, fid, back, s
