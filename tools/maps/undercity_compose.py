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

def sc(n, pct): return n if pct == 100 else (n * pct + 50) // 100   # KitStamp.Sc

def fp(piece, face, pct=100):
    s = SHAPES[piece]; r = ROT[face]; w, d = sc(s['W'], pct), sc(s['D'], pct)
    return (w, d) if r % 2 == 0 else (d, w)

def top(piece, pct): return sc(SHAPES[piece]['H'], pct)

lots, yards, errors = [], [], []

def put(piece, x, z, face, note='', pct=100):
    w, d = fp(piece, face, pct)
    if top(piece, pct) > 95: errors.append(f'{piece} at {pct}% is {top(piece, pct)} m'); return None
    for o in lots:
        if x < o['x'] + o['_w'] and o['x'] < x + w and z < o['z'] + o['_d'] and o['z'] < z + d:
            errors.append(f'{piece} at {x},{z} overlaps {o["_p"]} at {o["x"]},{o["z"]} {note}')
            return None
    lot = dict(shape=SHAPES[piece]['key'], x=x, z=z, rot=ROT[face])
    if pct != 100: lot['scalePct'] = pct
    lot.update(_w=w, _d=d, _p=piece, _h=top(piece, pct))
    lots.append(lot)
    return (w, d)

SETBACK = [0, 2, 0, 3, 1, 0, 2, 0, 1]   # metres back from the street line, cycled: the street wall is never ruler-straight
# Wide fight streets (deep playtest 2026-11-23: walls in the 20 m streets hid the mech and its attackers; open intersections played well):
# every slum frontage on an east-west street stands WIDEN m back from the 20 m street, so wall to wall is 30 to 33 m, and the Market Cut
# is 38 m along x (about 31 m square to its line).
WIDEN = 5
sbN = [0]

def frontage(a0, a1, line, face, seq, note='', pct=200, setback=True):
    """Places seq along a frontage from a0 to a1. Tokens: a piece (at pct), (piece, pct), or an int gap in metres. face 2/3: along x
    (face 3: the street is at lower z and the buildings start at line; face 2: they end at line); face 0/1: along z. The longest head of
    seq that fits is used; the leftover widens its gaps (or stays at the end)."""
    along = 0 if face in (2, 3) else 1
    def tok(t): return (t, pct) if isinstance(t, str) else t
    def width(t):
        if isinstance(t, int): return t
        p_, q = tok(t); return fp(p_, face, q)[along]
    fit, used = [], 0
    for t in seq:
        if used + width(t) > a1 - a0: break
        fit.append(t); used += width(t)
    while fit and isinstance(fit[-1], int): fit.pop()
    gaps = [t for t in fit if isinstance(t, int)]
    left = (a1 - a0) - sum(width(t) for t in fit)
    extra = [left // len(gaps) + (1 if i < left % len(gaps) else 0) for i in range(len(gaps))] if gaps else []
    a, gi, placed = a0, 0, 0
    for t in fit:
        if isinstance(t, int): a += t + extra[gi]; gi += 1; continue
        piece, q = tok(t); w, d = fp(piece, face, q)
        sb = SETBACK[sbN[0] % len(SETBACK)] if setback else 0; sbN[0] += 1
        if face == 3: put(piece, a, line + sb, face, note, q)
        elif face == 2: put(piece, a, line - d - sb, face, note, q)
        elif face == 1: put(piece, line + sb, a, face, note, q)
        else: put(piece, line - w - sb, a, face, note, q)
        a += w if along == 0 else d; placed += w if along == 0 else d
    return placed / max(1, a1 - a0)

# ---- the frame (from the map file: the authored streets, bands and the west ramp stay)
M = json.load(open(MAP))
L, D = M['bounds']['L'], M['bounds']['D']
slumMid, avA, avB, podX = M['bands']
EW = sorted(s['z'] for s in M['streets'] if s['kind'] == 'street' and s['x'] == 0 and s['w'] == L)   # 87, 195, 301, 408
ROWS = [(0, EW[0])] + [(EW[i] + 20, EW[i + 1]) for i in range(len(EW) - 1)] + [(EW[-1] + 20, D)]
XC = 440                            # band 4's north-south street (20 m)
# The slum's two north-south cross streets jog from row to row (bent streets; the jogs meet in the east-west streets), so no two blocks are
# the same size. Row 2's second street stays at 184 (the market and the walled block hold it).
X1R = [84, 72, 88, 96, 80]
X2R = [184, 196, 184, 172, 190]
KERB = avA - 4 - 16                 # 286: the avenue kerb lots (voxel State lots, the band-2 vault faces)
MARKET = [136, 181, 48, 48]         # the market square: on the spine, west of the second cross street
R = 18 + 4                          # a 2x frontage's depth plus the deepest setback

SH = ['Tokyo_01_Bicycle_Shop', 'Tokyo_03_Purple_Corner_Shop', 'Tokyo_04_Twin_Tank_Diner', 'Tokyo_06_Curved_Izakaya', 'Tokyo_08_Narrow_Ramen_Shop']
T1, T3, T4, T6, T8 = SH
A2, S5, O7, TW = 'Tokyo_02_Yellow_Arch_Tower', 'Tokyo_05_Stairway_Alley_Block', 'Tokyo_07_Tall_Olive_Tenement', 'cyberpunk_tower'
PA, PB, PC = 'PodTower_A', 'PodTower_B', 'PodTower_C'
WB = 'Kowloon_Hero_Walled_Block'

# ---- landmarks by hand
# The walled block (s14): 4 Kowloon hero blocks (100%) round a 20 m gate street, row 2 (z 215..301), x 204..284; the gate x 234..254.
wr0, wr1 = ROWS[2][0] + WIDEN, ROWS[2][1] - WIDEN
put(WB, 204, wr0, 3, 'walled SW'); put(WB, 254, wr0, 3, 'walled SE')
put(WB, 204, wr1 - fp(WB, 2)[1], 2, 'walled NW'); put(WB, 254, wr1 - fp(WB, 2)[1], 2, 'walled NE')
yards.append(dict(kind='street', x=234, z=wr0, w=20, d=wr1 - wr0))           # the gate street
yards.append(dict(kind='yard', x=204, z=wr0 + 25, w=80, d=wr1 - wr0 - 50))   # the walled court between the halves
# The market square: its hall (150%) on the north side facing it, a yellow arch tower and a tower (200%) beside the hall; on the south side
# a run of shops facing the square.
put('Hero_Stack_Megablock', MARKET[0] + 1, MARKET[1] + MARKET[3], 3, 'market hall', 150)
frontage(MARKET[0], MARKET[0] + MARKET[2], MARKET[1], 2, [T6, T3, ('Tokyo_02_Yellow_Arch_Tower', 150)], 'market south', 200, False)

# Hand-made frontage sequences: clusters of 3 to 5 sharing walls, an 8 m alley between clusters, now and then a 12 to 16 m yard;
# a tall tenement (2x: 46 to 48 m) every cluster or two.
F = [
 [T3, T1, O7, T8, 8, T6, T4, A2],
 [T6, T8, A2, T1, 8, T4, S5, T3],
 [S5, T4, T1, T3, 12, O7, T6, T8],
 [T1, A2, T8, T4, 8, T3, T6, S5, T1],
 [T4, T6, T8, O7, 8, T1, T3, A2],
 [T8, T3, S5, 8, T6, O7, T1, 14, T4, T8],
 [A2, T6, T1, T8, 8, S5, T3, T4],
 [T1, T4, O7, 8, T8, T3, T6, A2, T1],
]
SIDE = [[T3, O7], [T6, A2], [S5, T8], [T4, T1], [O7, T6], [T8, S5]]
fN = [0]
def nextF(): fN[0] += 1; return F[(fN[0] * 5) % len(F)]
def nextSide(): fN[0] += 1; return SIDE[(fN[0] * 7) % len(SIDE)]
INNER = [(O7, 200), (TW, 200), (A2, 200), (TW, 150), (O7, 200), (S5, 200)]   # the big tenements that break the grid, one per wide block
iN = [0]

cover = []
def block(row, x0, x1, z0, z1, south=True, north=True, west=True, east=True, inner=True):
    if south: cover.append(frontage(x0, x1, z0, 3, nextF(), f'r{row} x{x0} s'))
    if north: cover.append(frontage(x0, x1, z1, 2, nextF(), f'r{row} x{x0} n'))
    if west: frontage(z0 + R, z1 - R, x0, 1, nextSide(), f'r{row} x{x0} w')
    if east: frontage(z0 + R, z1 - R, x1, 0, nextSide(), f'r{row} x{x0} e')
    cx0, cx1, cz0, cz1 = x0 + R + 8, x1 - R - 8, z0 + R + 8, z1 - R - 8
    if inner and cx1 - cx0 >= 14 and cz1 - cz0 >= 14:
        piece, q = INNER[iN[0] % len(INNER)]; iN[0] += 1
        w, d = fp(piece, 2, q)
        if w <= cx1 - cx0 and d <= cz1 - cz0:
            put(piece, (cx0 + cx1 - w) // 2, (cz0 + cz1 - d) // 2, 2 if row % 2 else 3, 'inner', q)
    if cx1 > cx0 and cz1 > cz0: yards.append(dict(kind='yard', x=cx0, z=cz0, w=cx1 - cx0, d=cz1 - cz0))

for row, (z0, z1) in enumerate(ROWS):
    z0 = 8 if z0 == 0 else z0 + WIDEN; z1 = D - 8 if z1 == D else z1 - WIDEN
    X1, X2 = X1R[row], X2R[row]
    for (x0, x1) in [(16, X1), (X1 + 20, X2), (X2 + 20, KERB)]:
        if row == 2 and x0 == X2 + 20: continue                          # the walled block
        if row == 1 and x0 == X1 + 20:                                   # the market cuts the north side
            block(row, x0, x1, z0, z1, north=False, east=False, inner=False)
            cover.append(frontage(x0, MARKET[0] - 8, z1, 2, nextF(), 'r1 market n')); continue
        if row == 2 and x0 == X1 + 20:                                   # ... and the south side
            block(row, x0, x1, z0, z1, south=False, east=False, inner=False)
            cover.append(frontage(x0, MARKET[0] - 8, z0, 3, nextF(), 'r2 market s')); continue
        block(row, x0, x1, z0, z1, east=x0 != X2 + 20)
# row 2 by the walled block's west side and the lane: no frontage (its apron)

# ---- the market cut: a diagonal street from the insertion street's south kerb (x 16..44, z 408) down to the market square's north-west
# corner (x 136, z 229), stair-stepped 4 m at a time, 28 m wide along x (about 23 m square to its line, so 20 m clear). Every building it
# crosses goes; its ragged edges are the point.
DIAG = []
for z in range(MARKET[1] + MARKET[3], EW[3], 4):
    cx = 30 + (EW[3] - z) * (MARKET[0] - 20 - 30) // (EW[3] - MARKET[1] - MARKET[3])   # it meets the square's west edge, clear of the hall
    DIAG.append(dict(kind='street', x=cx - 19, z=z, w=38, d=4))
# the pavements that make the east-west streets 30 m (street rects, kept clear like the street) and the small plazas along them, one about
# every 80 to 100 m, alternating sides (20 m along the street, 18 m into the block from the pavement); every building they touch goes.
PAVE = []
for z in EW:
    PAVE.append(dict(kind='street', x=16, z=z - WIDEN, w=KERB - 16, d=WIDEN)); PAVE.append(dict(kind='street', x=16, z=z + 20, w=KERB - 16, d=WIDEN))
PLAZA_SPOTS = [  # (street z, x, side: -1 south of the street, +1 north)
    (EW[0], 52, -1), (EW[0], 146, 1), (EW[0], 240, -1),
    (EW[1], 44, 1), (EW[1], 232, -1),
    (EW[2], 56, 1), (EW[2], 150, -1),
    (EW[3], 100, -1), (EW[3], 196, 1), (EW[3], 262, -1),
]
PLAZAS = []
for z, x, side in PLAZA_SPOTS:
    pz = z - WIDEN - 18 if side < 0 else z + 20 + WIDEN
    PLAZAS.append(dict(kind='plaza', x=x, z=pz, w=20, d=18))
CUT = DIAG + PAVE + PLAZAS
lots[:] = [o for o in lots if not any(o['x'] < r_['x'] + r_['w'] and r_['x'] < o['x'] + o['_w'] and o['z'] < r_['z'] + r_['d'] and r_['z'] < o['z'] + o['_d'] for r_ in CUT)]

# ---- gateways: where an 8 to 14 m alley runs between two 2x buildings of 20 m or more on one frontage, a span joins them from 12 m up (a mech walks
# under it; NavClear is 11), as deep as the shallower of the two. Voxel prims (the view may skin them later). The first four by position.
GATES = []
cands = []
for a_ in lots:
    if a_['rot'] % 2 or a_['x'] >= KERB: continue
    for b_ in lots:
        if b_ is a_ or b_['rot'] != a_['rot'] or abs(b_['z'] - a_['z']) > 4: continue
        gap = b_['x'] - a_['x'] - a_['_w']
        if 8 <= gap <= 20 and a_['_h'] >= 20 and b_['_h'] >= 20:
            cands.append((a_['z'], a_['x'], a_, b_, gap))
cands.sort(key=lambda c: (c[0], c[1]))
for c in cands[::max(1, len(cands) // 4)][:4]:
    _, _, a_, b_, gap = c
    h = min(a_['_h'], b_['_h']) - 2 - 12
    z_ = max(a_['z'], b_['z']); d_ = min(a_['z'] + a_['_d'], b_['z'] + b_['_d']) - z_
    GATES.append(dict(kind='box', ink='Cream', x=a_['x'] + a_['_w'], y=12, z=z_, w=gap, h=h, d=d_))
print(f'{len(GATES)} gateways over alleys, the diagonal in {len(DIAG)} steps')

# ---- band 4: megablocks flush to the lanes (the west column at AvB, the east column on the podium wall), pairs and twins, ~50% cover
def mega(piece, x, z, face): put(piece, x, z, face, 'band 4')
r = ROWS; W_, E_ = avB, XC + 20
mega('Retro_Skyscraper_Cantilever_B', W_, r[0][1] - 22, 2); mega('Retro_Skyscraper_Olive_A', W_ + 26, r[0][1] - 22, 2)   # north flank twins
mega('Retro_Cylindrical_Silo_Cluster', W_ + 2, 8, 3); mega('PodTower_C', E_, 8, 3); mega('PodTower_A', W_ + 26, 8, 3)
mega('Retro_Mega_Wedge_Ramp', podX - 44, r[0][1] - 74, 2)                                                            # the one wedge
mega('Retro_Night_Neon_Block_B', W_, r[1][0], 3); mega('Retro_Night_Neon_Block_B', W_, r[1][1] - 29, 2)          # spine rows: 48 m or lower
mega('Retro_Bridged_Alley_Block_A', podX - 55, r[1][0], 3); mega('Retro_Cylindrical_Silo_Cluster', podX - 19, r[1][1] - 18, 2)
mega('PodTower_C', E_, r[1][1] - 10, 2)
mega('Retro_Bridged_Alley_Block_A', W_ - 3 + 0, r[2][1] - 30, 2) if False else None
mega('Retro_Night_Neon_Block_B', W_, r[2][0], 3) if False else None
mega('PodTower_B', W_ + 31, r[2][0] + 26, 3); mega('PodTower_A', W_ + 31, r[2][0] + 40, 3); mega('Retro_Cylindrical_Silo_Cluster', W_ + 31, r[2][1] - 18, 2)
mega('Retro_Bridged_Alley_Block_A', W_, r[2][0] + 26, 1)   # rotated: its alley block along the lane
mega('Retro_Bridged_Alley_Block_A', podX - 55, r[2][1] - 30, 2); mega('PodTower_C', E_, r[2][0], 3); mega('PodTower_B', E_ + 12, r[2][0], 3)
mega('Retro_Podium_Command_Spire', W_, r[3][0] + 14, 1)                                                              # the State annex
mega('Retro_Curved_Drum_Tower', podX - 22, r[3][1] - 23, 2); mega('Retro_Skyscraper_Olive_A', podX - 25, r[3][0], 3)
mega('PodTower_A', E_, r[3][1] - 10, 2)
mega('Retro_Skyscraper_Olive_A', W_, r[4][0], 3); mega('Retro_Skyscraper_Cantilever_B', W_ + 26, r[4][0], 3)        # south flank twins
mega('Retro_Curved_Drum_Tower', podX - 22, r[4][0], 3); mega('Retro_Curved_Drum_Tower', podX - 22, D - 8 - 23, 2)
mega('Retro_Cylindrical_Silo_Cluster', E_, D - 8 - 18, 2); mega('PodTower_B', E_, r[4][0], 3)
mega('Retro_Cylindrical_Silo_Cluster', E_, r[3][0], 3)

# ---- band 4's open ground, each piece with a purpose: freight yards of containers (prims, 12 x 3 x 3, stacked to 6, in rows on 8 m aisles),
# car parks (cars 5 x 2 x 2), plazas. The free cells come from an occupancy raster of the lots with a 4 m margin.
occ = [[False] * D for _ in range(L)]
for o in lots:
    for x in range(max(0, o['x'] - 4), min(L, o['x'] + o['_w'] + 4)):
        col = occ[x]
        for z in range(max(0, o['z'] - 4), min(D, o['z'] + o['_d'] + 4)): col[z] = True
def free(x, z, w, d): return all(not occ[i][j] for i in range(x, x + w) for j in range(z, z + d))
def take(x, z, w, d):
    for i in range(x, x + w):
        for j in range(z, z + d): occ[i][j] = True
# The State annex on the east lane (s14 band-3 vault; VaultSites wants a Slate, Stone or Indigo wall within AvB - 20 .. AvB + 12): the v1
# megablocks wear the kit's own colours, so a plain 8 m State base block stands flush to the lane in row 2's south-west corner.
ANNEX = [dict(kind='box', ink='Slate', x=avB, y=0, z=ROWS[2][0] + 6, w=14, h=8, d=18), dict(kind='box', ink='Stone', x=avB, y=8, z=ROWS[2][0] + 6, w=14, h=6, d=18)]
for a_ in ANNEX:
    if a_['y'] == 0: take(a_['x'] - 4, a_['z'] - 4, a_['w'] + 8, a_['d'] + 8)
FILL = []
AREAS = [  # x0, x1, z0, z1, kind
    (avB, XC, ROWS[0][0] + 8, ROWS[0][1], 'freight'), (XC + 20, podX, ROWS[1][0], ROWS[1][1], 'plaza'),
    (avB, XC, ROWS[1][0], ROWS[1][1], 'carpark'), (XC + 20, podX, ROWS[2][0], ROWS[2][1], 'freight'),
    (avB, XC, ROWS[2][0], ROWS[2][1], 'freight'), (XC + 20, podX, ROWS[3][0], ROWS[3][1], 'carpark'),
    (avB, XC, ROWS[4][0], ROWS[4][1] - 8, 'plaza'), (XC + 20, podX, ROWS[4][0], ROWS[4][1] - 8, 'freight'),
]
INKS = ['Ochre', 'AwnTeal', 'Indigo', 'Cream', 'Slate']
for ai, (x0, x1, z0, z1, kind) in enumerate(AREAS):
    if kind == 'plaza':
        yards.append(dict(kind='plaza', x=x0, z=z0, w=x1 - x0, d=z1 - z0)); continue
    yards.append(dict(kind='yard', x=x0, z=z0, w=x1 - x0, d=z1 - z0))
    bw, bd, bh, aisle = (12, 3, 3, 8) if kind == 'freight' else (5, 2, 2, 8)
    for zp in range(z0 + 4, z1 - 2 * bd - 3, 2 * bd + 1 + aisle):           # rows in back-to-back pairs on an aisle
        for z in (zp, zp + bd + 1):
            for x in range(x0 + 4, x1 - bw - 3, bw + 2):
                if not free(x, z, bw, bd): continue
                h = bh * (2 if kind == 'freight' and (x // 14 + z // 4 + ai) % 3 == 0 else 1)
                FILL.append(dict(kind='box', ink=INKS[(x // 14 + z // 5 + ai) % len(INKS)], x=x, y=0, z=z, w=bw, h=h, d=bd)); take(x, z, bw, bd)
print(f'band 4 fill: {sum(1 for f in FILL if f["w"] == 12)} containers, {sum(1 for f in FILL if f["w"] == 5)} cars')

rects = [s for s in M['streets'] if s['kind'] == 'street' and (s['x'] == 0 and s['w'] == L or s['x'] == XC)] + DIAG + PAVE + PLAZAS + \
    [dict(kind='street', x=X1R[i], z=a, w=20, d=b - a) for i, (a, b) in enumerate(ROWS)] + [dict(kind='street', x=X2R[i], z=a, w=20, d=b - a) for i, (a, b) in enumerate(ROWS)] + [dict(kind='plaza', x=MARKET[0], z=MARKET[1], w=MARKET[2], d=MARKET[3])] + [y for y in yards if y['kind'] == 'street']
for o in lots:
    for r_ in rects:
        if o['x'] < r_['x'] + r_['w'] and r_['x'] < o['x'] + o['_w'] and o['z'] < r_['z'] + r_['d'] and r_['z'] < o['z'] + o['_d']:
            errors.append(f'{o["_p"]} at {o["x"]},{o["z"]} stands in the {r_["kind"]} at {r_["x"]},{r_["z"]}')
if errors:
    print('\n'.join(errors)); sys.exit(1)

# band-4 cover check
cov = sum(o['_w'] * o['_d'] for o in lots if o['x'] >= avB)
print(f'slum frontage cover {100 * sum(cover) / max(1, len(cover)):.0f} % (mean of {len(cover)} street frontages)')
area = (podX - avB - 20) * sum(b - a for a, b in ROWS)
print(f'band 4 cover {100 * cov / area:.0f} %')

# ---- write: keep the frame, replace lots, keep only the kerb lots of rows 0, 1, 3 and 4 (row 2's lane side is the walled block's apron)
keep = [p for p in M['prims'] if KERB <= p['x'] < avA and not (ROWS[2][0] <= p['z'] < ROWS[2][1])]
M['prims'] = keep + GATES + ANNEX + FILL
cross = []
for row, (z0, z1) in enumerate(ROWS):
    for xs in (X1R[row], X2R[row]): cross.append(dict(kind='street', x=xs, z=z0, w=20, d=z1 - z0))
M['streets'] = [s for s in M['streets'] if s['kind'] == 'street' and (s['x'] == 0 and s['w'] == L or s['x'] == XC and s['d'] == D)] + cross + DIAG + PAVE + PLAZAS + \
    [dict(kind='plaza', x=MARKET[0], z=MARKET[1], w=MARKET[2], d=MARKET[3])] + [y for y in yards if y['w'] > 0 and y['d'] > 0]
M['_doc'] = ('The Undercity, pass C (kr0 2026-11-23): one authored map, 768 x 512, whole kit buildings (the slum at 2x, scalePct). Composed by hand in '
             'tools/maps/undercity_compose.py (city-planning s14): slum blocks of clustered shops and tenements round alleys and yards, the '
             'market square and hall on the spine, the walled block of four Kowloon blocks round its gate street, band-4 megablocks flush to '
             'the lanes. The relays are authored here; the avenue, deck, podium, uplink area and vaults are still RaidGen code on AuthoredMap.MapSeed.')
# ---- the Uplink relays (GDD-D167, D180), by hand. D180's loop cap (the walk from the podium's top through the needed relays to the terminal
# at most the direct walk + 350 m) keeps alerts 1 and 2 on the podium: every slum, overpass and band-4 spot is 400 m or more over it alone.
# Alert 3 places 3 and needs any 2, and the cap reads the best pair, so its third relay may stand out west: in the walled block's gate street.
M['relays'] = [
    dict(id='a1-west', x=521, y=20, z=129, alert=1), dict(id='a1-east', x=755, y=20, z=310, alert=1),
    dict(id='a2-west', x=540, y=20, z=300, alert=2), dict(id='a2-east', x=736, y=20, z=160, alert=2),
    dict(id='a3-walled', x=244, y=0, z=258, alert=3), dict(id='a3-north', x=730, y=20, z=340, alert=3), dict(id='a3-south', x=730, y=20, z=184, alert=3),
]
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
