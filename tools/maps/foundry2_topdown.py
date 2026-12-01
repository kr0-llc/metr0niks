#!/usr/bin/env python3
"""Top-down render of foundry2.json (plan task S3 helper): box prims in file order, shaded by height, with the mission spots marked.
    python3 tools/maps/foundry2_topdown.py [out.png]      # default art/hardlight/playtest/2026-12-01-foundry2-greybox/topdown.png"""
import json, os, sys
from PIL import Image, ImageDraw
here = os.path.dirname(__file__)
m = json.load(open(os.path.join(here, '..', '..', 'unity', 'Assets', 'Hardlight', 'Resources', 'Maps', 'foundry2.json')))
out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(here, '..', '..', 'art', 'hardlight', 'playtest', '2026-12-01-foundry2-greybox', 'topdown.png')
os.makedirs(os.path.dirname(out), exist_ok=True)
L, D, S = m['bounds']['L'], m['bounds']['D'], 2
ink = {'Slate': (88, 98, 110), 'Rust': (201, 112, 48), 'Ochre': (217, 128, 26), 'Stone': (170, 176, 182), 'Podium': (140, 146, 152), 'Pave': (226, 229, 232), 'Lane': (244, 245, 246),
       'Deck': (60, 66, 74), 'Rail': (70, 76, 84), 'PadPaint': (255, 79, 154), 'Indigo': (80, 90, 150), 'AwnRed': (200, 35, 44), 'AwnTeal': (60, 140, 150), 'WinWarm': (240, 200, 120)}
col = [[(222, 226, 229)] * L for _ in range(D)]; hgt = [[0] * L for _ in range(D)]
for p in m['prims']:
    c = ink[p['ink']]; top = p['y'] + p['h']
    for z in range(p['z'], p['z'] + p['d']):
        for x in range(p['x'], p['x'] + p['w']):
            if top >= hgt[z][x] or p['y'] < 0: col[z][x] = c; hgt[z][x] = max(top, hgt[z][x]) if p['y'] >= 0 else hgt[z][x]
shp = os.path.join(here, '..', '..', 'art', 'hardlight', 'kit', 'iz', 'shapes')
for lot in m.get('lots', []):                      # a pack lot: paint its occupied columns, darker by height (rot 0..3 turns the footprint)
    sh = json.load(open(os.path.join(shp, lot['shape'].split('/')[-1] + '.json'))); w, dd = sh['w'], sh['d']; rot = lot.get('rot', 0)
    for zz in range(dd):
        for xx in range(w):
            runs = sh['runs'][zz * w + xx]
            if not runs: continue
            top = max(r[1] for r in runs) + lot.get('y', 0)
            if rot == 0: px_, pz_ = xx, zz
            elif rot == 1: px_, pz_ = zz, w - 1 - xx
            elif rot == 2: px_, pz_ = w - 1 - xx, dd - 1 - zz
            else: px_, pz_ = dd - 1 - zz, xx
            X, Z = lot['x'] + px_, lot['z'] + pz_
            if 0 <= X < L and 0 <= Z < D and top >= hgt[Z][X]: col[Z][X] = ink[sh['inks'][runs[-1][2] - 1]]; hgt[Z][X] = top
im = Image.new('RGB', (L * S, D * S))
px = im.load()
for z in range(D):
    for x in range(L):
        h = hgt[z][x]; k = 1.0 if h <= 0 else max(0.55, 1.18 - min(h, 96) / 160)
        c = tuple(min(255, int(v * k)) for v in col[z][x])
        for dx in range(S):
            for dz in range(S): px[x * S + dx, (D - 1 - z) * S + dz] = c
d = ImageDraw.Draw(im)
def Y(z): return (D - z) * S
def dot(x, z, color, r=7): d.ellipse([x * S - r, Y(z) - r, x * S + r, Y(z) + r], fill=color, outline=(20, 24, 28), width=2)
e = m['ext']
route = e['convoy'][0]['route']
d.line([(route[i] * S, Y(route[i + 2])) for i in range(0, len(route), 3)], fill=(200, 35, 44), width=5)
for s in e['stops']: dot(s['x'], s['z'], (255, 255, 255), 6)
for r in m['relays']: dot(r['x'], r['z'], (217, 128, 26), 8)
for s in e['sites']: d.rectangle([s['x'] * S, Y(s['z'] + s['d']), (s['x'] + s['w']) * S, Y(s['z'])], outline=(200, 35, 44), width=3)
dot(m['insert']['x'], m['insert']['z'], (255, 79, 154), 9)
t = m['landmarks'][0]; dot(t['x'], t['z'], (255, 79, 154), 9); d.ellipse([(t['x'] - t['r']) * S, Y(t['z'] + t['r']), (t['x'] + t['r']) * S, Y(t['z'] - t['r'])], outline=(255, 79, 154), width=3)
im.save(out); print(out)
