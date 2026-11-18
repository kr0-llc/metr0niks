# ASSET-068 fix round a1: face-id render (which triangle covers each pixel), same camera as scene_render.render.
# faceid(V, F, yaw, pitch, px, center, half) -> int array (px, px), -1 = background. Used by retex.py to pick the
# hull faces under a screen region (the invented back vent) and paint their texels.
import numpy as np
from scene_render import rot
def faceid(V, F, yaw, pitch, px, center, half):
    R = rot(yaw, pitch); s = px / (2 * half)
    P = (np.asarray(V) - center) @ R.T; X = P[:, 0] * s + px / 2; Y = px / 2 - P[:, 1] * s; Z = P[:, 2]
    zb = np.full((px, px), -np.inf); out = np.full((px, px), -1, int)
    for f, (ia, ib, ic) in enumerate(F):
        xa, xb, xc = X[ia], X[ib], X[ic]; ya, yb, yc = Y[ia], Y[ib], Y[ic]
        x0, x1 = max(int(np.floor(min(xa, xb, xc))), 0), min(int(np.ceil(max(xa, xb, xc))), px - 1)
        y0, y1 = max(int(np.floor(min(ya, yb, yc))), 0), min(int(np.ceil(max(ya, yb, yc))), px - 1)
        if x1 < x0 or y1 < y0: continue
        d = (yb - yc) * (xa - xc) + (xc - xb) * (ya - yc)
        if abs(d) < 1e-12: continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        l1 = ((yb - yc) * (gx - xc) + (xc - xb) * (gy - yc)) / d; l2 = ((yc - ya) * (gx - xc) + (xa - xc) * (gy - yc)) / d; l3 = 1 - l1 - l2
        ok = (l1 >= -1e-6) & (l2 >= -1e-6) & (l3 >= -1e-6)
        if not ok.any(): continue
        z = (l1 * Z[ia] + l2 * Z[ib] + l3 * Z[ic])[ok]; iy, ix = (gy[ok] - 0.5).astype(int), (gx[ok] - 0.5).astype(int)
        c = z > zb[iy, ix]; zb[iy[c], ix[c]] = z[c]; out[iy[c], ix[c]] = f
    return out
