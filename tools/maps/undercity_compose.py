#!/usr/bin/env python3
"""The Undercity map's composition (Undercity pass C hand pass, 2026-11-23; city-planning s14; design/plans/2026-11-23-authored-maps.md).

kr0: "a few solid well designed maps that use the kr0 kit". The map file is Resources/Maps/undercity.json; this script is how it was
composed: every landmark is placed by hand below, and every slum block names its own frontage sequences (piece names and gaps in metres)
and its own interior. Nothing here is random. Edit the tables and re-run, or edit the JSON directly and stop using the script.

    python3 tools/maps/undercity_compose.py            # rewrites Resources/Maps/undercity.json (keeps its frame: streets, bands, ramps)

Rules it keeps (s14): kit at 1:1; buildings in a cluster share party walls (0 m), clusters end at an 8 m alley or a 12 m+ yard;
band 2 lots within 32 m of the west lane 15 m or lower; band 4 at most 55% cover, the rows beside the spine 48 m or lower, the tallest
on the north and south flanks; one mega wedge; the walled block is 4 Kowloon hero blocks round a 20 m gate street.
"""
import json, os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
MAP = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Resources', 'Maps', 'undercity.json')
GCS = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Gen', 'Kit', 'UcKitShapes.g.cs')

# ---- the kit table (W, D, H at rot 0, Front 2 for every piece)
SHAPES = {}
for m in re.finditer(r'Key = "([^"]+)", Mesh = "[^"]*", Role = UcKitRole\.(\w+), W = (\d+), D = (\d+), H = (\d+), Front = (\d)', open(GCS).read()):
    key, role, w, d, h, f = m.groups()
    SHAPES[key.split('/')[-1]] = dict(key='uc/' + key, role=role, W=int(w), D=int(d), H=int(h), F=int(f))

ROT = {2: 0, 0: 1, 3: 2, 1: 3}   # face (0 +x, 1 -x, 2 +z, 3 -z) -> rot, for Front 2

def fp(piece, face):
    s = SHAPES[piece]; r = ROT[face]
    return (s['W'], s['D']) if r % 2 == 0 else (s['D'], s['W'])

lots, yards, errors = [], [], []

def put(piece, x, z, face, note=''):
    w, d = fp(piece, face)
    for o in lots:
        if x < o['x'] + o['_w'] and o['x'] < x + w and z < o['z'] + o['_d'] and o['z'] < z + d:
            errors.append(f'{piece} at {x},{z} overlaps {o["_p"]} at {o["x"]},{o["z"]} {note}')
            return None
    lots.append(dict(shape=SHAPES[piece]['key'], x=x, z=z, rot=ROT[face], _w=w, _d=d, _p=piece))
    return (w, d)

def frontage(a0, a1, line, face, seq, note=''):
    """Places seq (piece names, ints = gaps in metres) along a frontage from a0 to a1. face 2/3: the frontage runs along x, the building's
    front on z = line (face 3: the street is at lower z, the buildings start at line; face 2: they end at line). face 0/1: along z.
    The leftover metres widen the gaps (alleys and yards), so no sliver is left; with no gap it stays at the end."""
    along = 0 if face in (2, 3) else 1
    fit, used = [], 0                                    # the longest head of seq that fits (a trailing gap is dropped)
    for t in seq:
        w = fp(t, face)[along] if isinstance(t, str) else t
        if used + w > a1 - a0: break
        fit.append(t); used += w
    while fit and not isinstance(fit[-1], str): fit.pop()
    seq = fit
    widths = [fp(t, face)[along] for t in seq if isinstance(t, str)]
    gaps = [t for t in seq if not isinstance(t, str)]
    left = (a1 - a0) - sum(widths) - sum(gaps)
    if left < 0:
        errors.append(f'frontage {note} {a0}..{a1} over by {-left} m'); return
    extra = [0] * len(gaps)
    for i in range(len(gaps)): extra[i] = left // len(gaps) + (1 if i < left % len(gaps) else 0)
    a, gi = a0, 0
    for t in seq:
        if not isinstance(t, str):
            g = t + (extra[gi] if gaps else 0); gi += 1
            a += g; continue
        w, d = fp(t, face)
        if face == 3: put(t, a, line, face, note)
        elif face == 2: put(t, a, line - d, face, note)
        elif face == 1: put(t, line, a, face, note)
        else: put(t, line - w, a, face, note)
        a += w if along == 0 else d

# ---- the frame (from the map file: the authored streets, bands and the west ramp stay)
M = json.load(open(MAP))
L, D = M['bounds']['L'], M['bounds']['D']
slumMid, avA, avB, podX = M['bands']
EW = sorted(s['z'] for s in M['streets'] if s['kind'] == 'street' and s['x'] == 0 and s['w'] == L)   # 87, 195, 301, 408
ROWS = [(0, EW[0])] + [(EW[i] + 20, EW[i + 1]) for i in range(len(EW) - 1)] + [(EW[-1] + 20, D)]
X1, X2, XC = 84, 184, 440          # the slum cross streets and band 4's street (20 m each)
KERB = avA - 4 - 16                 # 286: the avenue kerb lots (voxel State lots, the band-2 vault faces)
MARKET = [136, 181, 48, 48]         # the market square: on the spine, west of the second cross street

# ---- landmarks by hand
# The walled block (s14): 4 Kowloon hero blocks round a 20 m gate street, row 2 (z 215..301), x 204..284; the gate x 234..254.
W_ = 'Kowloon_Hero_Walled_Block'
wr0, wr1 = ROWS[2]
put(W_, 204, wr0, 3, 'walled SW'); put(W_, 254, wr0, 3, 'walled SE')
put(W_, 204, wr1 - fp(W_, 2)[1], 2, 'walled NW'); put(W_, 254, wr1 - fp(W_, 2)[1], 2, 'walled NE')
yards.append(dict(kind='street', x=234, z=wr0, w=20, d=wr1 - wr0))   # the gate street
yards.append(dict(kind='yard', x=204, z=wr0 + 25, w=80, d=wr1 - wr0 - 50))   # the walled court between the halves
# The market hall faces the square from the north; the cyberpunk tower stands on its corner as the slum's landmark.
put('Hero_Stack_Megablock', MARKET[0] + 4, MARKET[1] + MARKET[3], 3, 'market hall')
put('cyberpunk_tower', MARKET[0] + 34, MARKET[1] + MARKET[3], 3, 'market tower')

# ---- slum blocks: (row, x0, x1) -> south frontage, north frontage, west, east, interior
SH = ['Tokyo_01_Bicycle_Shop', 'Tokyo_03_Purple_Corner_Shop', 'Tokyo_04_Twin_Tank_Diner', 'Tokyo_06_Curved_Izakaya', 'Tokyo_08_Narrow_Ramen_Shop']
T1, T3, T4, T6, T8 = SH
A2, S5, O7 = 'Tokyo_02_Yellow_Arch_Tower', 'Tokyo_05_Stairway_Alley_Block', 'Tokyo_07_Tall_Olive_Tenement'
PA, PB, PC = 'PodTower_A', 'PodTower_B', 'PodTower_C'

# Hand-made frontage sequences (west to east, or south to north), each a few clusters: a corner shop, a tall tenement in the middle,
# shop runs either side; 8 = an alley, 12+ = a yard. Low near the west edge, taller toward the overpass, low again by the lane.
S = {
 'a': [T3, T1, O7, T8, 8, T6, A2, T4, 12, T1, S5],
 'b': [T6, T8, 8, A2, T1, T3, 14, T4, O7, T8],
 'c': [S5, T4, T1, 12, T3, O7, T6, 8, T8, A2],
 'd': [T1, A2, 8, T8, T4, T3, S5, 12, T6, O7],
 'e': [T4, T6, T8, 8, O7, T1, 12, A2, T3],
 'lo': [T3, T6, T4, 8, T8, T1, T6, 12, T4, T3, T8],           # by the lane: 15 m or lower
 'lo2': [T8, T1, 8, T6, T3, T4, 12, T1, T6],
 'side': [T3, O7, 8, T8, T1],                                  # a cross-street side, south to north
 'side2': [T6, A2, T4, 8, S5],
 'side3': [T1, T8, 12, O7, T3],
}
# interiors: inside the perimeter strips and their 8 m alleys, pairs of back-to-back rows (each building's front on an alley) and yards
PAIRS = [([T8, S5, T1, 8, A2, T4], [O7, T4, T6, 8, T3, T8]), ([T1, T6, 8, O7, T3], [T4, A2, T8, 8, S5]),
         ([S5, T3, A2, 8, T1], [T6, T8, 8, O7, T4]), ([A2, T1, T8, 8, T4, T6], [T3, S5, 8, T1, O7])]
pairN = [0]
def pair(cx0, cx1, mid, low=False):
    a, b = PAIRS[pairN[0] % len(PAIRS)]; pairN[0] += 1
    if low:   # by the lane: 15 m or lower
        a = [t if not isinstance(t, str) or SHAPES[t]['H'] <= 15 else T6 for t in a]
        b = [t if not isinstance(t, str) or SHAPES[t]['H'] <= 15 else T4 for t in b]
    frontage(cx0, cx1, mid + 9, 2, a, 'pair n')   # the north row: back on mid, front on the alley to its north
    frontage(cx0, cx1, mid - 9, 3, b, 'pair s')   # the south row: back on mid, front on the alley to its south
def interior(kind, x0, x1, z0, z1, low=False):
    cx0, cx1, cz0, cz1 = x0 + 9 + 8, x1 - 9 - 8, z0 + 9 + 8, z1 - 9 - 8
    if cx1 - cx0 < 18 or cz1 - cz0 < 18: yards.append(dict(kind='yard', x=cx0, z=cz0, w=cx1 - cx0, d=cz1 - cz0)); return
    if kind == 'rows':        # two pairs, a yard-wide alley between them
        pair(cx0, cx1, cz0 + 9, low); pair(cx0, cx1, cz1 - 9, low)
        yards.append(dict(kind='alley', x=cx0, z=cz0 + 18, w=cx1 - cx0, d=cz1 - cz0 - 36))
    elif kind == 'pods':      # a pod-tower court (band 2): a pair, two pods on the far side of a yard
        pair(cx0, cx1, cz0 + 9, low)
        put(PA, cx0, cz1 - fp(PA, 2)[1], 2, 'pod'); put(PC, cx1 - fp(PC, 2)[0], cz1 - fp(PC, 2)[1], 2, 'pod')
        yards.append(dict(kind='yard', x=cx0, z=cz0 + 26, w=cx1 - cx0, d=max(0, cz1 - cz0 - 36)))
    elif kind == 'stack':     # a tenement stack on a yard
        pair(cx0, cx1, cz1 - 9, low)
        frontage(cx0 + 4, cx1 - 4, cz0, 3, [A2, O7, S5, A2], 'stack')
        yards.append(dict(kind='yard', x=cx0, z=cz0 + 10, w=cx1 - cx0, d=max(0, cz1 - cz0 - 36)))
    else:                     # 'court': one pair and a yard of a quarter of the block
        pair(cx0, cx1, cz0 + 9, low)
        yards.append(dict(kind='yard', x=cx0, z=cz0 + 26, w=cx1 - cx0, d=max(0, cz1 - cz0 - 26)))

BLOCKS = [
    # row, x0, x1, south, north, west, east, interior
    (0, 16, X1, 'a', 'b', None, 'side', 'court'),
    (0, X1 + 20, X2, 'c', 'd', 'side2', 'side3', 'rows'),
    (0, X2 + 20, KERB, 'e', 'lo', 'side', None, 'pods'),
    (1, 16, X1, 'd', 'e', 'side3', None, 'rows'),
    (1, X1 + 20, X2, 'b', None, None, 'side', 'stack'),            # its north edge is the market
    (1, X2 + 20, KERB, 'lo2', 'lo', 'side2', None, 'court'),
    (2, 16, X1, 'c', 'a', None, 'side2', 'stack'),
    (2, X1 + 20, X2, None, 'e', 'side', None, 'rows'),            # its south edge is the market
    (3, 16, X1, 'b', 'c', 'side', 'side3', 'court'),
    (3, X1 + 20, X2, 'a', 'd', None, 'side2', 'pods'),
    (3, X2 + 20, KERB, 'lo', 'lo2', 'side3', None, 'rows'),
    (4, 16, X1, 'e', 'a', None, 'side', 'stack'),
    (4, X1 + 20, X2, 'd', 'b', 'side3', None, 'court'),
    (4, X2 + 20, KERB, 'lo2', 'lo', None, 'side2', 'rows'),
]
for row, x0, x1, s, n, w, e, inner in BLOCKS:
    z0, z1 = ROWS[row]
    if z0 == 0: z0 = 8
    if z1 == D: z1 = D - 8
    if row in (1, 2):   # the market cuts the blocks beside it
        if x0 == X1 + 20: x1 = MARKET[0] - 8
    if s: frontage(x0, x1, z0, 3, S[s], f'r{row} x{x0} s')
    if n: frontage(x0, x1, z1, 2, S[n], f'r{row} x{x0} n')
    sides = ['side', 'side2', 'side3']
    w = w or sides[(row + x0) % 3]; e = e or sides[(row + x0 + 1) % 3]
    if x0 >= X2 + 20: e = None                                   # the kerb lots close the lane side
    frontage(z0 + 17, z1 - 17, x0, 1, S[w], f'r{row} x{x0} w')
    if e: frontage(z0 + 17, z1 - 17, x1, 0, S[e], f'r{row} x{x0} e')
    interior(inner, x0, x1, z0, z1, x0 >= X2 + 20)

# ---- band 4: megablocks flush to the lanes (the west column at AvB, the east column on the podium wall), at most 55% cover
def mega(piece, x, z, face): put(piece, x, z, face, 'band 4')
r = ROWS
mega('Retro_Skyscraper_Cantilever_B', avB, r[0][1] - 22, 2)          # north flank: the tallest
mega('Retro_Cylindrical_Silo_Cluster', avB + 30, r[0][1] - 18, 2)
mega('Retro_Mega_Wedge_Ramp', podX - 44, r[0][1] - 74, 2)            # the one wedge, on the flank
mega('Retro_Night_Neon_Block_B', avB, r[1][0], 3)                    # beside the spine: 48 m or lower
mega('PodTower_A', XC + 20, r[1][0], 3); mega('PodTower_B', XC + 20 + 14, r[1][0], 3)
mega('Retro_Cylindrical_Silo_Cluster', podX - 19, r[1][1] - 18, 2)
mega('PodTower_C', avB, r[2][1] - 10, 2); mega('PodTower_B', avB + 11, r[2][1] - 9, 2)
mega('Retro_Bridged_Alley_Block_A', podX - 55, r[2][0], 3)
mega('Retro_Podium_Command_Spire', avB, r[3][0] + 14, 1)             # the State annex (s14 band-4 vault)
mega('Retro_Curved_Drum_Tower', podX - 22, r[3][1] - 23, 2)
mega('Retro_Skyscraper_Olive_A', avB, r[4][0], 3)                    # south flank: tall again
mega('PodTower_A', avB + 30, r[4][0], 3)
mega('PodTower_C', avB + 30, r[1][1] - 10, 2); mega('Retro_Cylindrical_Silo_Cluster', avB + 30, r[2][0], 3)
mega('PodTower_B', XC + 20, r[3][0], 3); mega('PodTower_A', XC + 20, r[2][1] - 10, 2)
mega('Retro_Curved_Drum_Tower', podX - 22, r[4][0], 3)
for i, rr in enumerate(r):
    yards.append(dict(kind='plaza' if i in (1, 2) else 'yard', x=avB, z=rr[0], w=podX - avB, d=rr[1] - rr[0])) if False else None

rects = [s for s in M['streets'] if s['kind'] == 'street'] + [dict(kind='plaza', x=MARKET[0], z=MARKET[1], w=MARKET[2], d=MARKET[3])] + [y for y in yards if y['kind'] == 'street']
for o in lots:
    for r_ in rects:
        if o['x'] < r_['x'] + r_['w'] and r_['x'] < o['x'] + o['_w'] and o['z'] < r_['z'] + r_['d'] and r_['z'] < o['z'] + o['_d']:
            errors.append(f'{o["_p"]} at {o["x"]},{o["z"]} stands in the {r_["kind"]} at {r_["x"]},{r_["z"]}')
if errors:
    print('\n'.join(errors)); sys.exit(1)

# band-4 cover check
cov = sum(o['_w'] * o['_d'] for o in lots if o['x'] >= avB)
area = (podX - avB - 20) * sum(b - a for a, b in ROWS)
print(f'band 4 cover {100 * cov / area:.0f} %')

# ---- write: keep the frame, replace lots, keep only the kerb lots of rows 0, 1, 3 and 4 (row 2's lane side is the walled block's apron)
keep = [p for p in M['prims'] if p['x'] >= KERB and not (ROWS[2][0] <= p['z'] < ROWS[2][1])]
M['prims'] = keep
M['streets'] = [s for s in M['streets'] if s['kind'] == 'street'] + [dict(kind='plaza', x=MARKET[0], z=MARKET[1], w=MARKET[2], d=MARKET[3])] + \
    [y for y in yards if y['w'] > 0 and y['d'] > 0]
M['_doc'] = ('The Undercity, pass C (kr0 2026-11-23): one authored map, 768 x 512, whole kit buildings at 1:1. Composed by hand in '
             'tools/maps/undercity_compose.py (city-planning s14): slum blocks of clustered shops and tenements round alleys and yards, the '
             'market square and hall on the spine, the walled block of four Kowloon blocks round its gate street, band-4 megablocks flush to '
             'the lanes. The avenue, deck, podium, uplink area, vaults and relays are still RaidGen code on AuthoredMap.MapSeed.')
M['lots'] = [{k: v for k, v in o.items() if not k.startswith('_')} for o in lots]

def dump(m):
    out = ['{']
    keys = list(m.keys())
    for i, k in enumerate(keys):
        v = m[k]; comma = ',' if i < len(keys) - 1 else ''
        if isinstance(v, list) and v and isinstance(v[0], dict):
            out.append(f'  "{k}": [')
            out.append(',\n'.join('    ' + json.dumps(e) for e in v))
            out.append('  ]' + comma)
        else:
            out.append(f'  "{k}": {json.dumps(v)}{comma}')
    out.append('}')
    return '\n'.join(out) + '\n'
open(MAP, 'w').write(dump(M))
print(f'{len(M["lots"])} lots, {len(keep)} prims, {len(M["streets"])} street rects -> {MAP}')
