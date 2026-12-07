#!/usr/bin/env python3
"""First Light's walled slum map (GDD-D256 Proposed, BOARD plan "First Light map: a walled slum subset", architect 2026-12-02).

kr0 2026-12-02: "undercity will still have a slums part as it does now dont change that. i want a seperate map that is like a subset.
only the slums that we can wall off and keep small specifically for the tutorial first light."

    python3 tools/maps/firstlight_crop.py      # writes Resources/Maps/firstlight.json from undercity.json (never writes undercity.json)

The crop is x 0..306, z 87..321 of the Undercity (the spine street with the insertion, the zone, the market square and the training
marks, the block rows either side, both bounding east-west streets as a ring road, the x 286..302 block strip as the east side), shifted
z -87, so the map is 306 x 234 x 96. Streets and prims are clipped to the rect; a lot is kept only when its whole kit footprint (its
rotation and scale) is inside; landmarks inside are kept (liberation, liberation-insert, lib-camera, tut-*, roofstep); the Uplink's
spine, stair and terminal, the west ramp, the relays and the hazards are dropped (none of them is inside). The insertion is the
Liberation insertion. ext.crop records where it came from, so a test maps every item back into undercity.json.
"""
import json, os, re

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
MAPS = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Resources', 'Maps')
SRC = os.path.join(MAPS, 'undercity.json')
OUT = os.environ.get('FL_CROP_OUT') or os.path.join(MAPS, 'firstlight.json')   # tests/hardlight/undercity-compose-check.mjs writes elsewhere and compares bytes
GCS = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Gen', 'Kit', 'UcKitShapes.g.cs')

X0, Z0, W, D = 0, 87, 306, 234          # the crop rect in Undercity metres
KEEP_MARKS = ('liberation', 'liberation-insert', 'lib-camera', 'tut-move', 'tut-drones', 'tut-walker', 'tut-box', 'roofstep')

SHAPES = {}
for m in re.finditer(r'Key = "([^"]+)", Mesh = "[^"]*", Role = UcKitRole\.\w+, W = (\d+), D = (\d+), H = (\d+)', open(GCS).read()):
    SHAPES['uc/' + m.group(1)] = (int(m.group(2)), int(m.group(3)))


def sc(n, pct): return n if pct == 100 else (n * pct + 50) // 100   # KitStamp.Sc


def footprint(lot):
    w, d = SHAPES[lot['shape']]
    pct = lot.get('scalePct', 100)
    w, d = max(1, sc(w, pct)), max(1, sc(d, pct))
    return (w, d) if lot.get('rot', 0) % 2 == 0 else (d, w)   # KitStamp.WX, WZ


def clip(r):
    """A rect (x, z, w, d) clipped to the crop and shifted into it, or None when nothing is left."""
    x0, z0 = max(r['x'], X0), max(r['z'], Z0)
    x1, z1 = min(r['x'] + r['w'], X0 + W), min(r['z'] + r['d'], Z0 + D)
    if x1 <= x0 or z1 <= z0: return None
    o = dict(r); o['x'], o['z'], o['w'], o['d'] = x0 - X0, z0 - Z0, x1 - x0, z1 - z0
    return o


ADS_SIZE = {'wall_v': (4, 8), 'wall_w': (8, 4), 'wall_u': (12, 3), 'wall_s': (5, 5), 'mast_v': (3, 6), 'mast_s': (4, 4), 'corner_v': (3, 6), 'corner_w': (6, 3), 'wall_t': (8, 16), 'wall_p': (3, 3), 'neon': (4, 2), 'blade': (1, 8), 'blade_n': (1, 4)}   # a blade's width on its wall is one cell (it reaches 3 m out)
DX, DZ = (1, -1, 0, 0), (0, 0, 1, -1)


def ad_box(a):
    """The ground a site takes in undercity metres (x0, z0, x1, z1): a wall board its width and 3 m out, a corner wrap its two wings, a mast 3 m round. None for a sign (the deck is not in the crop)."""
    m = a['mount']
    if m == 'sign': return None
    w = ADS_SIZE[m][0]
    if m.startswith('mast'): return (a['x'] - 3, a['z'] - 3, a['x'] + 4, a['z'] + 4)
    if m.startswith('corner'):
        sx = 1 if a['dir'] in (4, 5) else -1; sz = 1 if a['dir'] in (4, 6) else -1
        xs = (a['x'] - sx * w, a['x'] + sx * 3); zs = (a['z'] - sz * w, a['z'] + sz * 3)
        return (min(xs), min(zs), max(xs), max(zs))
    d = a['dir']
    if DX[d]:
        xs = (a['x'], a['x'] + DX[d] * 3); return (min(xs), a['z'] - w // 2 - 2, max(xs), a['z'] + w // 2 + 3)
    zs = (a['z'], a['z'] + DZ[d] * 3); return (a['x'] - w // 2 - 2, min(zs), a['x'] + w // 2 + 3, max(zs))


def inside(x, z): return X0 <= x < X0 + W and Z0 <= z < Z0 + D


def main():
    src = json.load(open(SRC))
    out = {
        '_doc': "First Light's walled slum (GDD-D256 Proposed, kr0 2026-12-02): a crop of undercity.json, x 0..306 and z 87..321 shifted z -87, "
                "made by tools/maps/firstlight_crop.py (do not edit by hand; re-run the script). The grid edge is the wall; the views wall it.",
        'format': src['format'],
        'map': 'firstlight',
        'bounds': {'L': W, 'D': D, 'H': src['bounds']['H']},
        '_bands': 'band 2 (SlumMid); the avenue, band 4 and the podium are past the east wall (L)',
        'bands': [src['bands'][0], W, W, W],
    }
    ins = next(m for m in src['landmarks'] if m['kind'] == 'liberation-insert')
    out['insert'] = {'x': ins['x'] - X0, 'z': ins['z'] - Z0}
    streets = []
    for s in src['streets']:
        c = clip(s)
        if c: streets.append(c)
    out['streets'] = streets
    marks = []
    for m in src['landmarks']:
        if m['kind'] in KEEP_MARKS and inside(m['x'], m['z']):
            o = dict(m); o['x'] -= X0; o['z'] -= Z0
            if 'w' in o and (m['x'] + m['w'] > X0 + W or m['z'] + m.get('d', 0) > Z0 + D): continue   # a roof step past the wall
            marks.append(o)
    out['landmarks'] = marks
    lots = []
    for l in src['lots']:
        fw, fd = footprint(l)
        if l['x'] >= X0 and l['z'] >= Z0 and l['x'] + fw <= X0 + W and l['z'] + fd <= Z0 + D:
            o = dict(l); o['x'] -= X0; o['z'] -= Z0; lots.append(o)
    out['lots'] = lots
    prims = []
    for p in src['prims']:
        c = clip(p)
        if c: prims.append(c)
    out['prims'] = prims
    ads = []
    for a in src.get('ext', {}).get('ads', []):   # every site whose ground is inside the crop, shifted: First Light's ads are the Undercity's own, no grid search (2026-12-06)
        b = ad_box(a)
        if b is None or b[0] < X0 + 2 or b[1] < Z0 + 2 or b[2] > X0 + W - 2 or b[3] > Z0 + D - 2: continue
        o = dict(a); o['x'] -= X0; o['z'] -= Z0; ads.append(o)
    out['ext'] = {'crop': [{'from': src['map'], 'x': X0, 'z': Z0, 'w': W, 'd': D}], 'ads': ads}   # GDD-D276: ext.droids is dropped (First Light's walled slum has no field repair droids)
    text = json.dumps(out, indent=1)
    # one item a line, as undercity.json reads
    text = re.sub(r'\{\n\s+([^{}\[\]]*?)\n\s+\}', lambda m: '{ ' + re.sub(r',\n\s+', ', ', m.group(1)) + ' }', text)
    text = re.sub(r'\[\n\s+([-\d,\s]*?)\n\s+\]', lambda m: '[' + re.sub(r',\s+', ', ', m.group(1)) + ']', text)
    open(OUT, 'w').write(text + '\n')
    print(f'firstlight.json: {W} x {D}, {len(streets)} streets, {len(lots)} of {len(src["lots"])} lots, {len(prims)} prims, {len(marks)} landmarks, {len(ads)} ad sites')


if __name__ == '__main__':
    main()
