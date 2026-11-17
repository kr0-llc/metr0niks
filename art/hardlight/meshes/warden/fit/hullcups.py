# Find the hull's six open cups (runbook step 8) by looking for bores: from many directions under and in front of
# the hull, render a depth map, find pits (closing(depth) - depth > t), and back-project each pit's centre at its rim
# depth. A bore shows its largest opening when seen down its own axis, so per cup the direction with the largest pit
# area is its axis, sqrt(area / pi) its radius and the pit centre its mouth. Seat = mouth moved one radius in along
# the axis (the ball centre sits about one ball radius inside the mouth). Prints JSON.
import sys, json, numpy as np, trimesh
from scipy import ndimage
sys.path.insert(0, __file__.rsplit('/', 1)[0]); import zbuf
src = sys.argv[1]; out = sys.argv[2]
m = trimesh.load(src, force='scene').dump(concatenate=True); V = np.asarray(m.vertices); F = np.asarray(m.faces)
c0 = V.mean(0); rad = np.linalg.norm(V - c0, axis=1).max(); PX = 520
dirs = []
for el in np.radians([-85, -70, -55, -40, -25, -10, 5]):
    for az in np.radians(np.arange(-180, 180, 20)):
        dirs.append([np.cos(el) * np.sin(az), np.sin(el), np.cos(el) * np.cos(az)])
hits = []
for d in dirs:
    zb, fid, back, s = zbuf.view(V, F, d, PX, c0, rad)
    z = np.where(np.isfinite(zb), zb, zb[np.isfinite(zb)].min())
    cl = ndimage.grey_closing(z, size=(41, 41))
    pit = (cl - z > 0.018) & np.isfinite(zb)
    pit = ndimage.binary_opening(pit, iterations=1)
    lab, n = ndimage.label(pit)
    for i in range(1, n + 1):
        yy, xx = np.nonzero(lab == i); a = len(yy)
        if a < 12 or a > 2500: continue
        u, v = xx.mean(), yy.mean(); rim = cl[yy, xx].mean()
        p = back(u, v, rim)
        if p[1] > 0.22: continue          # cups are on the belly, not the mouth or the stacks
        hits.append(dict(p=p, area_w=a / s ** 2, dir=np.array(d), depth=float((cl - z)[yy, xx].max())))
print('views', len(dirs), 'pits', len(hits))
# cluster by mouth position
cl_ = []
for h in sorted(hits, key=lambda h: -h['area_w']):
    for c in cl_:
        if np.linalg.norm(c[0]['p'] - h['p']) < 0.05: c.append(h); break
    else: cl_.append([h])
cups = []
for c in cl_:
    if len(c) < 3: continue
    b = c[0]; r = float(np.sqrt(b['area_w'] / np.pi))
    # refine axis: area-weighted mean of the directions within 85% of the best area
    top = [h for h in c if h['area_w'] > 0.85 * b['area_w']]
    ax = sum(h['dir'] * h['area_w'] for h in top); ax /= np.linalg.norm(ax)
    mouth = np.mean([h['p'] for h in top], 0)
    cups.append(dict(mouth=mouth.round(4).tolist(), axis=ax.round(3).tolist(), r=round(r, 4), seat=(mouth - ax * r).round(4).tolist(),
                     views=len(c), depth=round(max(h['depth'] for h in c), 4)))
cups.sort(key=lambda c: (c['mouth'][2] < 0, c['mouth'][0]))
for c in cups: print(json.dumps(c))
json.dump(cups, open(out, 'w'), indent=1)
