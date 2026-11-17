# Per cup: search view directions within 40 degrees of a start axis; in each depth map find the pit whose rim
# centre is nearest the start mouth; the direction with the largest pit area is the bore axis (an open bore shows
# its full circle only when seen down its axis). r = sqrt(area/pi). Saves a depth crop per cup with the fitted circle.
import sys, json, numpy as np, trimesh
from scipy import ndimage
from PIL import Image, ImageDraw
sys.path.insert(0, __file__.rsplit('/', 1)[0]); import zbuf
def pits(V, F, d, PX, c0, rad, near, rmax):
    zb, fid, back, s = zbuf.view(V, F, d, PX, c0, rad)
    fin = np.isfinite(zb); z = np.where(fin, zb, zb[fin].min())
    k = int(2.6 * rmax * s) | 1
    cl = ndimage.grey_closing(z, size=(k, k)); diff = cl - z
    pit = (diff > 0.25 * rmax) & fin
    lab, n = ndimage.label(pit); best = None
    for i in range(1, n + 1):
        yy, xx = np.nonzero(lab == i)
        if len(yy) < 6: continue
        p = back(xx.mean(), yy.mean(), cl[yy, xx].mean()); dist = np.linalg.norm(p - near)
        if dist < 0.6 * rmax + 0.02 and (best is None or dist < best[0]):
            best = (dist, len(yy) / s ** 2, p, (xx.mean(), yy.mean()), float(diff[yy, xx].max()))
    return best, zb, s
def fit(V, F, mouth, axis, rmax, PX=900, c0=None, rad=None, png=None):
    a0 = np.asarray(axis, float); a0 /= np.linalg.norm(a0); B = zbuf.basis(a0)
    res = []
    for ang in [0, 8, 16, 24, 32, 40]:
        for ph in (np.arange(0, 360, 45) if ang else [0]):
            t, p_ = np.radians(ang), np.radians(ph)
            d = np.cos(t) * a0 + np.sin(t) * (np.cos(p_) * B[0] + np.sin(p_) * B[1])
            b, zb, s = pits(V, F, d, PX, c0, rad, np.asarray(mouth), rmax)
            if b: res.append((b[1], d, b[2], b[4]))
    res.sort(key=lambda x: -x[0]); top = [x for x in res if x[0] > 0.9 * res[0][0]]
    ax = sum(x[1] * x[0] for x in top); ax /= np.linalg.norm(ax)
    mo = np.mean([x[2] for x in top], 0); r = float(np.sqrt(res[0][0] / np.pi))
    if png:
        b, zb, s = pits(V, F, ax, PX, c0, rad, mo, rmax)
        fin = np.isfinite(zb); lo, hi = zb[fin].min(), zb[fin].max()
        g = np.full(zb.shape, 255.0); g[fin] = 30 + 200 * (zb[fin] - lo) / (hi - lo)
        im = Image.fromarray(g.astype(np.uint8)).convert('RGB'); dr = ImageDraw.Draw(im)
        if b:
            u, v = b[3]; R = r * s; dr.ellipse((u - R, v - R, u + R, v + R), outline=(0, 160, 255), width=2)
            im = im.crop((int(u - 6 * R), int(v - 6 * R), int(u + 6 * R), int(v + 6 * R))).resize((300, 300))
        im.save(png)
    return dict(mouth=mo.round(5).tolist(), axis=ax.round(4).tolist(), r=round(r, 5), seat=(mo - ax * r).round(5).tolist(),
                pit_depth=round(max(x[3] for x in top), 4), views=len(res))
