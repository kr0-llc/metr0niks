#!/usr/bin/env python3
"""Isometric splat preview of an iz voxel shape json (plan K3): python3 voxel_preview.py shape.json out.png. Derived voxels only (no pack geometry)."""
import json, sys
import numpy as np
from PIL import Image
s = json.load(open(sys.argv[1])); W, D, H = s['w'], s['d'], s['h']
col = {1: (88, 98, 110), 2: (217, 128, 26), 3: (255, 176, 48), 4: (170, 176, 182), 5: (60, 66, 74), 6: (200, 35, 44), 7: (80, 90, 150)}
pts = []
for i, runs in enumerate(s['runs']):
    z, x = divmod(i, W)
    for y0, y1, c in runs:
        for y in range(y0, y1): pts.append((x, z, y, c))
p = np.array(pts, dtype=np.int32)
# iso: screen x = (x - z) * 0.866, screen y = -(y) + (x + z) * 0.5 ; depth = x + z - y*0.01 (far first = small x+z)
sx = (p[:, 0] - p[:, 1]) * 0.866; sy = -p[:, 2] + (p[:, 0] + p[:, 1]) * 0.5
sc = 5.0; w = int((sx.max() - sx.min() + 6) * sc); h = int((sy.max() - sy.min() + 6) * sc)
im = np.full((h, w, 3), 236, dtype=np.uint8)
order = np.argsort(p[:, 0] + p[:, 1] - p[:, 2] * 0.001)   # nearest last (larger x+z is nearer to the viewer at the bottom-right)
for i in order:
    x, z, y, c = p[i]
    X = int((sx[i] - sx.min() + 3) * sc); Y = int((sy[i] - sy.min() + 3) * sc)
    shade = 0.8 + 0.2 * (y / max(1, H))
    im[Y:Y + int(sc) + 1, X:X + int(sc) + 1] = tuple(int(v * shade) for v in col.get(c, (120, 120, 120)))
Image.fromarray(im).save(sys.argv[2]); print(sys.argv[2], im.shape)
