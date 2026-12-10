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
import json, math, os, re, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
MAP = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Resources', 'Maps', 'undercity.json')
GCS = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Gen', 'Kit', 'UcKitShapes.g.cs')

# ---- the kit table (W, D, H at rot 0, Front 2 for every piece)
SHAPES = {}
for m in re.finditer(r'Key = "([^"]+)", Mesh = "[^"]*", Role = UcKitRole\.(\w+), W = (\d+), D = (\d+), H = (\d+), Front = (\d)', open(GCS).read()):
    key, role, w, d, h, f = m.groups()
    SHAPES[key.split('/')[-1]] = dict(key='uc/' + key, role=role, W=int(w), D=int(d), H=int(h), F=int(f))
# each piece's commonest roof height (its runs' column tops): a roof plate at it makes a route roof flat and standable (spikes stay as cover)
import base64
for m in re.finditer(r'Key = "([^"]+)",.*?W = (\d+), D = (\d+),.*?\n\s*Runs = "([^"]*)"', open(GCS).read()):
    key, w, d, runs = m.group(1), int(m.group(2)), int(m.group(3)), base64.b64decode(m.group(4))
    o, tops = 0, []
    for c in range(w * d):
        n = runs[o]; t = 0
        for j in range(n): t = max(t, runs[o + 2 + 3 * j])
        tops.append(t); o += 1 + 3 * n
    hist = {}
    hmax = max(tops)
    for t in tops:
        if t * 10 >= hmax * 6: hist[t] = hist.get(t, 0) + 1   # S2's bake keeps openings: columns well under the roof (an open court, a passage) are not the roof
    SHAPES[key.split('/')[-1]]['mode'] = max(hist, key=lambda t: (hist[t], t))

# every piece's runs per column (y0, y1) for the exact y = 1 raster the narrow-slot rule reads (RaidGenTests.NoNarrowSlotsBetweenBuildings)
RUNS = {}
for m in re.finditer(r'Key = "([^"]+)",.*?W = (\d+), D = (\d+),.*?\n\s*Runs = "([^"]*)"', open(GCS).read()):
    key, w, d, runs = m.group(1), int(m.group(2)), int(m.group(3)), base64.b64decode(m.group(4))
    o, cols = 0, []
    for c in range(w * d):
        n = runs[o]; cols.append([(runs[o + 1 + 3 * j], runs[o + 2 + 3 * j]) for j in range(n)]); o += 1 + 3 * n
    RUNS[key.split('/')[-1]] = cols

ROT = {2: 0, 0: 1, 3: 2, 1: 3}   # face (0 +x, 1 -x, 2 +z, 3 -z) -> rot, for Front 2

def sc(n, pct): return n if pct == 100 else (n * pct + 50) // 100   # KitStamp.Sc

def fp(piece, face, pct=100):
    s = SHAPES[piece]; r = ROT[face]; w, d = sc(s['W'], pct), sc(s['D'], pct)
    return (w, d) if r % 2 == 0 else (d, w)

def top(piece, pct): return sc(SHAPES[piece]['H'], pct)

lots, yards, errors = [], [], []

# Pieces whose own drawn detail hangs in the air at a scale (HardlightFloatLintTests, 2026-11-23; kit data, for the kit side): the Bicycle shop's roof pole
# at 150 and 200 %, the cyberpunk tower's roof box at 200 %, the ramen shop's antenna at 150 %, the Twin Tank diner's roof box at 100 %, the pod towers' spires and caps at 150 and 200 %. They are not placed at those scales.
BAD_SCALE = {('Tokyo_01_Bicycle_Shop', 200), ('Tokyo_01_Bicycle_Shop', 150), ('cyberpunk_tower', 200), ('Tokyo_08_Narrow_Ramen_Shop', 150), ('Tokyo_08_Narrow_Ramen_Shop', 200), ('Tokyo_01_Bicycle_Shop', 100), ('PodTower_C', 100), ('Tokyo_04_Twin_Tank_Diner', 100), ('PodTower_A', 150), ('PodTower_A', 200), ('PodTower_B', 150), ('PodTower_B', 200), ('PodTower_C', 150), ('PodTower_C', 200)}
COUNT = {}
RESERVED = {}   # roof-route pieces still to be placed (they count toward the cap before they stand)
def cnt(p): return sum(1 for o in lots if o['_p'] == p) + RESERVED.get(p, 0)
def put(piece, x, z, face, note='', pct=100, fixed=False, y=0):
    if (piece, pct) in BAD_SCALE and not fixed: return None
    w, d = fp(piece, face, pct)
    if top(piece, pct) > 95: errors.append(f'{piece} at {pct}% is {top(piece, pct)} m'); return None
    for o in ([] if y else lots):
        if x < o['x'] + o['_w'] and o['x'] < x + w and z < o['z'] + o['_d'] and o['z'] < z + d:
            errors.append(f'{piece} at {x},{z} overlaps {o["_p"]} at {o["x"]},{o["z"]} {note}')
            return None
    lot = dict(shape=SHAPES[piece]['key'], x=x, z=z, rot=ROT[face])
    if pct != 100: lot['scalePct'] = pct
    if y: lot['y'] = y
    lot.update(_w=w, _d=d, _p=piece, _h=top(piece, pct) + y, _fixed=fixed, _pct=pct)
    lots.append(lot)
    return (w, d)

# ---- variety (S6, 2026-11-23): 'S' (a shop) and 'T' (a tenement) tokens in a frontage resolve to the least-used piece of their class, never the
# neighbour's, at a rotating scale, so no piece passes the cap (8 % of the buildings) and neighbours step in height.
CAP = 100   # the frontage pass does not cap: infill() and the type check at the end do (8 % per building type)
SHOPS = ['Tokyo_01_Bicycle_Shop', 'Tokyo_03_Purple_Corner_Shop', 'Tokyo_04_Twin_Tank_Diner', 'Tokyo_06_Curved_Izakaya', 'Tokyo_08_Narrow_Ramen_Shop']
PODS = ['PodTower_A', 'PodTower_B', 'PodTower_C']
TENS = ['Tokyo_02_Yellow_Arch_Tower', 'Tokyo_05_Stairway_Alley_Block', 'Tokyo_07_Tall_Olive_Tenement', 'cyberpunk_tower']
PCT_S, PCT_T = [200, 150, 200, 150, 200, 100, 150], [200, 150, 200, 200, 150]
rN = [0, 0, 0]
def pick_piece(cls, prev, local):
    """The least-used piece of the class that is under the cap, never the neighbour's; the other class when its own is full; None when all are."""
    rN[2] += 1
    for pool in ((SHOPS, TENS) if cls == 'S' else (PODS, TENS, SHOPS) if cls == 'P' else (TENS, SHOPS)):
        ok = [i for i in range(len(pool)) if local.get(pool[i], 0) < CAP]
        if not ok: continue
        ok.sort(key=lambda i: (local.get(pool[i], 0) + (50 if pool[i] == prev else 0), (i + rN[2]) % len(pool)))
        return pool[ok[0]]
    return None
def resolve_all(seq, pct):
    out, prev, local = [], None, {p_: cnt(p_) for p_ in SHOPS + TENS + PODS}
    for t in seq:
        if t in ('S', 'T'):
            piece = pick_piece(t, prev, local)
            if piece is None: out.append(14); continue
            prev = piece; local[piece] = local.get(piece, 0) + 1
            if piece in SHOPS: q = PCT_S[rN[0] % len(PCT_S)]; rN[0] += 1
            else: q = PCT_T[rN[1] % len(PCT_T)]; rN[1] += 1
            out.append((piece, q))
        else:
            out.append(t)
            if isinstance(t, str): prev = t
    return out

SETBACK = [0, 1, 0, 2, 0, 1, 0, 2, 0]   # metres back from the street line, cycled: the street wall is never ruler-straight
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
    seq = resolve_all(seq, pct)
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

# The terminal's z (S6, 2026-11-23): the Deeper insertion is the avenue at (337, 418); the extraction point must be half the district (384 m)
# from it (RaidGenTests.TheExtractionPointIsHalfTheDistrictFromTheDeeperInsertion). At z 262 it measured 0.48; at 230 it is 0.54.
TERMINAL_Z = 262   # back in the plaza (lead ruling); the extraction rule is met by the Deeper drop (RaidGen Route[1] on the avenue's west lane)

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

RESERVED.update({'Tokyo_08_Narrow_Ramen_Shop': 5, 'Tokyo_04_Twin_Tank_Diner': 2, 'Tokyo_05_Stairway_Alley_Block': 2, 'Tokyo_02_Yellow_Arch_Tower': 2,
                 'Tokyo_06_Curved_Izakaya': 1, 'Tokyo_03_Purple_Corner_Shop': 1})   # the three roof routes' pieces (below)

# ---- landmarks by hand
# The walled block (s14): 4 Kowloon hero blocks (100%) round a 20 m gate street, row 2 (z 215..301), x 204..284; the gate x 234..254.
wr0, wr1 = ROWS[2][0] + WIDEN, ROWS[2][1] - WIDEN
put(WB, 204, wr0, 3, 'walled SW', fixed=True); put(WB, 254, wr0, 3, 'walled SE', fixed=True)
put(WB, 204, wr1 - fp(WB, 2)[1], 2, 'walled NW', fixed=True); put(WB, 254, wr1 - fp(WB, 2)[1], 2, 'walled NE', fixed=True)
yards.append(dict(kind='street', x=234, z=wr0, w=20, d=wr1 - wr0))           # the gate street
yards.append(dict(kind='yard', x=204, z=wr0 + 25, w=80, d=wr1 - wr0 - 50))   # the walled court between the halves
# The market square: its hall (150%) on the north side facing it, a yellow arch tower and a tower (200%) beside the hall; on the south side
# a run of shops facing the square.
put('Hero_Stack_Megablock', MARKET[0] + 1, MARKET[1] + MARKET[3], 3, 'market hall', 150, fixed=True)
frontage(MARKET[0], MARKET[0] + MARKET[2], MARKET[1], 2, [T6, T3, ('Tokyo_02_Yellow_Arch_Tower', 150)], 'market south', 200, False)

# Hand-made frontage sequences: clusters of 3 to 5 sharing walls, an 8 m alley between clusters, now and then a 12 to 16 m yard;
# a tall tenement (2x: 46 to 48 m) every cluster or two.
F = [   # S a shop, T a tenement (resolved to the least-used piece of the class), a number a gap in metres (14: an alley a mech passes; never 8)
 ['S', 'S', 'T', 'S', 14, 'S', 'S', 'T'],
 ['S', 'S', 'T', 'S', 14, 'S', 'T', 'S'],
 ['T', 'S', 'S', 'S', 12, 'T', 'S', 'S'],
 ['S', 'T', 'S', 'S', 14, 'S', 'S', 'T', 'S'],
 ['S', 'S', 'S', 'T', 14, 'S', 'S', 'T'],
 ['S', 'S', 'T', 14, 'S', 'T', 'S', 14, 'S', 'S'],
 ['T', 'S', 'S', 'S', 14, 'T', 'S', 'S'],
 ['S', 'S', 'T', 14, 'S', 'S', 'S', 'T', 'S'],
]
SIDE = [['S', 'T'], ['S', 'T'], ['T', 'S'], ['S', 'S'], ['T', 'S'], ['S', 'T']]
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
        piece = pick_piece('P' if iN[0] % 2 else 'T', None, {p_: cnt(p_) for p_ in SHOPS + TENS + PODS}); q = (PCT_T[iN[0] % len(PCT_T)] if piece not in PODS else 150); iN[0] += 1
        if piece is None: return
        w, d = fp(piece, 2, q)
        if w <= cx1 - cx0 and d <= cz1 - cz0:
            put(piece, (cx0 + cx1 - w) // 2, (cz0 + cz1 - d) // 2, 2 if row % 2 else 3, 'inner', q)
    if cx1 > cx0 and cz1 > cz0: yards.append(dict(kind='yard', x=cx0, z=cz0, w=cx1 - cx0, d=cz1 - cz0))

# A good mix (kr0 2026-11-23: "Narrow streets are cyberpunk though ... Have good mix"): the insertion street, the spine and the Market Cut stay
# 30 m wide; the z 87 street east of x 90 and the z 301 street west of x 180 keep their 20 m (20 to 23 m wall to wall, buildings at the kerb).
def wid(zst, x0):   # S6 (lead 2026-11-23: the slum streets stay wide and empty): 30 m only on the insertion street and the spine; 20 m elsewhere
    if zst in (EW[0], EW[2]): return 0
    return WIDEN
for row, (rz0, rz1) in enumerate(ROWS):
    X1, X2 = X1R[row], X2R[row]
    for (x0, x1) in [(16, X1), (X1 + 20, X2), (X2 + 20, KERB)]:
        z0 = 8 if rz0 == 0 else rz0 + wid(EW[row - 1], x0); z1 = D - 8 if rz1 == D else rz1 - wid(EW[row], x0)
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
    xa, xb = (16, 90) if z == EW[0] else (180, KERB) if z == EW[2] else (16, KERB)
    PAVE.append(dict(kind='street', x=xa, z=z - WIDEN, w=xb - xa, d=WIDEN)); PAVE.append(dict(kind='street', x=xa, z=z + 20, w=xb - xa, d=WIDEN))
PLAZA_SPOTS = [  # (street z, x, side: -1 south of the street, +1 north)
    (EW[0], 52, -1), (EW[0], 146, 1), (EW[0], 240, -1),
    (EW[1], 44, 1), (EW[1], 232, -1),
    (EW[2], 56, 1), (EW[2], 150, -1),
    (EW[3], 100, -1), (EW[3], 196, 1), (EW[3], 262, 1),
]
PLAZAS = []
for z, x, side in PLAZA_SPOTS:
    pz = z - WIDEN - 18 if side < 0 else z + 20 + WIDEN
    PLAZAS.append(dict(kind='plaza', x=x, z=pz, w=20, d=18))
# Narrow lanes (12 to 16 m) cutting through blocks from street to street: real routes between tall buildings, signs for the view to hang.
LANES = [dict(kind='alley', x=140, z=ROWS[0][0] + 8, w=14, d=ROWS[0][1] - 8), dict(kind='alley', x=40, z=ROWS[1][0], w=14, d=ROWS[1][1] - ROWS[1][0]),
         dict(kind='alley', x=138, z=ROWS[3][0], w=14, d=ROWS[3][1] - ROWS[3][0]), dict(kind='alley', x=238, z=ROWS[4][0], w=14, d=ROWS[4][1] - 8 - ROWS[4][0]),
         # S6: more 14 to 16 m lanes through the blocks (street to street), so a block is two or three clusters, not one island
         dict(kind='alley', x=60, z=ROWS[0][0] + 8, w=16, d=ROWS[0][1] - 8), dict(kind='alley', x=236, z=ROWS[0][0] + 8, w=14, d=ROWS[0][1] - 8),
         dict(kind='alley', x=120, z=ROWS[1][0], w=14, d=ROWS[1][1] - ROWS[1][0]),
         dict(kind='alley', x=124, z=ROWS[2][0], w=14, d=ROWS[2][1] - ROWS[2][0]),
         dict(kind='alley', x=60, z=ROWS[3][0], w=16, d=ROWS[3][1] - ROWS[3][0]), dict(kind='alley', x=222, z=ROWS[3][0], w=14, d=ROWS[3][1] - ROWS[3][0]),
         dict(kind='alley', x=112, z=ROWS[4][0], w=16, d=ROWS[4][1] - 8 - ROWS[4][0])]

# ---- roof routes (kr0: "We'd expect to jump on roofs too"): chains of roofs a mech climbs one jet at a time (RelaySites.JetPeak 15.4 m less
# GenMargin 3: every rise 12 m or less, the first from the street), each gap 6 m or less; a roof plate at each piece's commonest roof height
# makes every step flat (spikes stay as cover). Placed after the blocks: whatever stands on a route's footprint goes.
def mode(piece, pct): return sc(SHAPES[piece]['mode'], pct)
ROUTES = []
def cx_cut(z): return 30 + (EW[3] - z) * (MARKET[0] - 20 - 30) // (EW[3] - MARKET[1] - MARKET[3])
# R1, from the insertion street: row 3's north frontage east of the cross street, rising east to a 2x arch tower
r1, x = [], ROWS[3][1] - WIDEN
xx = X2R[3] + 22
for piece, q in [('Tokyo_08_Narrow_Ramen_Shop', 100), ('Tokyo_08_Narrow_Ramen_Shop', 150), ('Tokyo_04_Twin_Tank_Diner', 200),
                 ('Tokyo_05_Stairway_Alley_Block', 200), ('Tokyo_02_Yellow_Arch_Tower', 150), ('Tokyo_02_Yellow_Arch_Tower', 200)]:
    w, d = fp(piece, 2, q); r1.append((piece, q, xx, x - d, 2)); xx += w
ROUTES.append(r1)
# R2, along the Market Cut: row 2's west side of the cut, rising south toward the spine, each piece facing the cut
r2, zz = [], ROWS[2][1] - 5
for piece, q in [('Tokyo_06_Curved_Izakaya', 100), ('Tokyo_08_Narrow_Ramen_Shop', 150), ('Tokyo_04_Twin_Tank_Diner', 200), ('Tokyo_05_Stairway_Alley_Block', 200)]:
    w, d = fp(piece, 0, q); zc = zz - d // 2
    r2.append((piece, q, min(cx_cut(zz) - 20 - w, X1R[2] - w), zz - d, 0)); zz -= d
ROUTES.append(r2)
# R3, to the walled block's roof: the apron east of it, facing the lane, rising south to the walled block's north-east piece
r3 = []
for piece, q, z_ in [('Tokyo_08_Narrow_Ramen_Shop', 100, 280), ('Tokyo_08_Narrow_Ramen_Shop', 150, 268), ('Tokyo_03_Purple_Corner_Shop', 200, 250)]:
    w, d = fp(piece, 0, q); r3.append((piece, q, avA - 4 - w, z_, 0))
ROUTES.append(r3)
ROUTE_RECTS = []
for rt in ROUTES:
    for piece, q, x_, z_, face in rt:
        w, d = fp(piece, face, q); ROUTE_RECTS.append(dict(x=x_, z=z_, w=w, d=d))
CUT = DIAG + PAVE + PLAZAS + LANES + ROUTE_RECTS
lots[:] = [o for o in lots if not any(o['x'] < r_['x'] + r_['w'] and r_['x'] < o['x'] + o['_w'] and o['z'] < r_['z'] + r_['d'] and r_['z'] < o['z'] + o['_d'] for r_ in CUT)
           or o['_p'] == WB]
RESERVED.clear()
PLATES, STEPS, COVER = [], [], []
ROUTE_LOTS = {}   # (route, step) -> its lot, for the wide-roof patch below
def rim(x, y, z, w, d):   # a roof deck's 1-cell edge in the darker Rail ink, in the deck's own layer (flush: nothing to trip on)
    return [dict(kind='box', ink='Rail', x=x, y=y, z=z, w=w, h=1, d=1), dict(kind='box', ink='Rail', x=x, y=y, z=z + d - 1, w=w, h=1, d=1),
            dict(kind='box', ink='Rail', x=x, y=y, z=z + 1, w=1, h=1, d=d - 2), dict(kind='box', ink='Rail', x=x + w - 1, y=y, z=z + 1, w=1, h=1, d=d - 2)]
for ri, rt in enumerate(ROUTES):
    for k, (piece, q, x_, z_, face) in enumerate(rt):
        put(piece, x_, z_, face, f'roof route {ri + 1}', q, fixed=True); ROUTE_LOTS[(ri, k)] = lots[-1]
        w, d = fp(piece, face, q); S = mode(piece, q)
        PLATES.append(dict(kind='box', ink='Stone', x=x_, y=S - 1, z=z_, w=w, h=1, d=d))   # Stone draws the State grey in the Undercity band (Slate draws Transit teal)
        PLATES.extend(rim(x_, S - 1, z_, w, d))
        STEPS.append(dict(kind='roofstep', x=x_, y=S, z=z_, w=w, d=d, r=ri + 1))
    if ri == 2:   # the walled block's north-east piece is R3's last step: a plate at its commonest roof height
        S = mode(WB, 100); PLATES.append(dict(kind='box', ink='Stone', x=254, y=S - 1, z=wr1 - fp(WB, 2)[1], w=30, h=1, d=fp(WB, 2)[1]))
        PLATES.extend(rim(254, S - 1, wr1 - fp(WB, 2)[1], 30, fp(WB, 2)[1]))
        STEPS.append(dict(kind='roofstep', x=254, y=S, z=wr1 - fp(WB, 2)[1], w=30, d=fp(WB, 2)[1], r=3))
    # cover on the route's last roof: two 4 x 2 x 2 crates
    last = STEPS[-1]
    for cxo in (2, last['w'] - 6):
        COVER.append(dict(kind='box', ink='Ochre', x=last['x'] + cxo, y=last['y'], z=last['z'] + last['d'] // 2 - 1, w=4, h=2, d=2))




# ---- stepped heights (S6): no two neighbours within 2 m of one height in the slum: a slum lot whose neighbour matches takes another scale of the
# same piece (smaller, so it still fits its lot), anchored to the same street edge.
def neighbours(o):
    out = []
    for q in lots:
        if q is o or q.get('y') or q['x'] >= KERB: continue
        gx = max(q['x'] - (o['x'] + o['_w']), o['x'] - (q['x'] + q['_w'])); gz = max(q['z'] - (o['z'] + o['_d']), o['z'] - (q['z'] + q['_d']))
        if max(gx, gz) <= 14 and min(gx, gz) < 1: out.append(q)
    return out
def step_heights():
    n_ = 0
    for o in sorted(lots, key=lambda o: (o['z'], o['x'])):
        if o['_fixed'] or o.get('y') or o['x'] >= KERB or o['_p'] not in SHOPS + TENS: continue
        nh = [q['_h'] for q in neighbours(o)]
        if all(abs(o['_h'] - h) > 2 for h in nh): continue
        face = FACE_OF[o['rot']]
        for pct in (150, 100, 200):
            if pct == o['_pct']: continue
            w, d = fp(o['_p'], face, pct)
            if w > o['_w'] or d > o['_d'] or any(abs(top(o['_p'], pct) - h) <= 2 for h in nh): continue
            nx = o['x'] + (o['_w'] - w) // 2 if face in (2, 3) else (o['x'] if face == 1 else o['x'] + o['_w'] - w)
            nz = o['z'] + (o['_d'] - d) // 2 if face in (0, 1) else (o['z'] if face == 3 else o['z'] + o['_d'] - d)
            i = lots.index(o); lots.remove(o); put(o['_p'], nx, nz, face, 'step', pct); lots.insert(i, lots.pop()); n_ += 1; break
    return n_

# ---- the cap (S6: no piece over 8 % of the buildings; the ramen shop was 23 of 125): over it, a slum lot of the commonest piece is swapped for a
# different piece that fits its footprint (same facing, anchored to the same street edge), or goes if none fits. Roof-route lots, the walled block
# and the market hall never move or change.
FACE_OF = {0: 2, 1: 0, 2: 3, 3: 1}
def balance(extra=0):
    for _ in range(300):
        n_ = len(lots) + extra; lim = n_ * 8 // 100
        over = sorted(((cnt(p_), p_) for p_ in SHAPES if cnt(p_) > lim), reverse=True)
        if not over: return lim
        piece = over[0][1]
        vic = [o for o in lots if o['_p'] == piece and not o['_fixed'] and not o.get('y') and o['x'] >= 16 and o['x'] + o['_w'] <= KERB]
        if not vic: errors.append(f'{piece} is over the cap and cannot be changed'); return lim
        o = sorted(vic, key=lambda o: ((o['x'] * 31 + o['z'] * 17) % 97, o['x'], o['z']))[0]
        face = FACE_OF[o['rot']]; done = False
        for q_ in sorted([p_ for p_ in SHOPS + TENS + PODS if p_ != piece], key=lambda p_: (cnt(p_), p_)):
            if cnt(q_) + 1 > lim: continue
            for pct in dict.fromkeys([o['_pct'], 150, 100, 200]):
                w, d = fp(q_, face, pct)
                if w > o['_w'] or d > o['_d'] or top(q_, pct) > 64: continue
                nx = o['x'] + (o['_w'] - w) // 2 if face in (2, 3) else (o['x'] if face == 1 else o['x'] + o['_w'] - w)
                nz = o['z'] + (o['_d'] - d) // 2 if face in (0, 1) else (o['z'] if face == 3 else o['z'] + o['_d'] - d)
                lots.remove(o); put(q_, nx, nz, face, 'balance', pct); done = True; break
            if done: break
        if not done: lots.remove(o)
    return lim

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

FACE_OF = {0: 2, 1: 0, 2: 3, 3: 1}
# ---- the terraced slum (lead 2026-11-23: at least 190 buildings in bands 1 and 2, blocks of 3 to 6 joined wall to wall, no open ground wider than 30 m
# outside the plazas): every free tract of the slum that is not a street, a plaza, a 14 to 16 m lane, the market, the gate street or a roof route's
# keep-out is packed with kit buildings, each anchored to a corner of the free ground (so it stands flush to its neighbour or to the street edge),
# the biggest that fits first, never a type over its cap, turned to face the nearest street.
def infill():
    AV = [dict(x=0, z=zz, w=L, d=20) for zz in EW] + DIAG + PAVE + PLAZAS + LANES + [dict(x=MARKET[0], z=MARKET[1], w=MARKET[2], d=MARKET[3])] + \
        [dict(x=X1R[i], z=a, w=20, d=b - a) for i, (a, b) in enumerate(ROWS)] + [dict(x=X2R[i], z=a, w=20, d=b - a) for i, (a, b) in enumerate(ROWS)] + \
        [y_ for y_ in yards if y_['kind'] == 'street']
    street = np.zeros((L, D), bool)
    for a_ in AV: street[max(0, a_['x']):a_['x'] + a_['w'], max(0, a_['z']):a_['z'] + a_['d']] = True
    free = np.zeros((L, D), bool); free[16:KERB, 8:D - 8] = True
    free &= ~street
    for o in lots: free[o['x']:o['x'] + o['_w'], o['z']:o['z'] + o['_d']] = False
    for r_ in ROUTE_RECTS: free[max(0, r_['x'] - 9):r_['x'] + r_['w'] + 9, max(0, r_['z'] - 9):r_['z'] + r_['d'] + 9] = False   # the jump gaps and the relay's approach stay open
    kinds = [(p_, q, f) for p_ in SHOPS + TENS + PODS for q in (100, 150, 200) for f in range(4) if (p_, q) not in BAD_SCALE and top(p_, q) <= 64 and min(fp(p_, f, q)) >= 6]
    placed, dead = 0, set()
    def raycast(cx, cz):   # the direction of the nearest street within 40 m (face 0 +x, 1 -x, 2 +z, 3 -z)
        best, bf = 99, 2
        for f, (dx, dz) in enumerate(((1, 0), (-1, 0), (0, 1), (0, -1))):
            for k in range(1, 40):
                x, z = cx + dx * k, cz + dz * k
                if not (0 <= x < L and 0 <= z < D) or street[x, z]:
                    if k < best: best, bf = k, f
                    break
        return bf
    for _ in range(4000):
        cs = np.zeros((L + 1, D + 1), int); cs[1:, 1:] = np.cumsum(np.cumsum(free, 0), 1)
        left = free.copy(); left[1:, :] &= ~free[:-1, :]; down = free.copy(); down[:, 1:] &= ~free[:, :-1]   # the min corners of free ground
        anchors = [(int(z_), int(x_)) for x_, z_ in np.argwhere(left & down) if (int(x_), int(z_)) not in dead]
        if not anchors:   # no corner left that takes a piece: a free cell on an edge (a stair-stepped street line leaves such tracts) with room for the smallest piece
            edge = free & ~(np.pad(free, ((1, 0), (0, 0)))[:-1, :] & np.pad(free, ((0, 0), (1, 0)))[:, :-1])
            ok6 = np.zeros_like(free); ok6[:L - 6, :D - 6] = (cs[6:L, 6:D][:L - 6, :D - 6] - cs[:L - 6, 6:D][:L - 6, :D - 6] - cs[6:L, :D - 6][:L - 6, :D - 6] + cs[:L - 6, :D - 6][:L - 6, :D - 6]) == 36
            anchors = [(int(z_), int(x_)) for x_, z_ in np.argwhere(edge & ok6) if (int(x_), int(z_)) not in dead]
        if not anchors: break
        anchors.sort(); z, x = anchors[0]
        pref = raycast(x + 6, z + 6)
        fits = []
        for (p_, q, f) in kinds:
            w, d = fp(p_, f, q)
            if x + w > L or z + d > D: continue
            if cs[x + w, z + d] - cs[x, z + d] - cs[x + w, z] + cs[x, z] != w * d: continue
            if sum(1 for o in lots if o['_p'] == p_ and o['_pct'] == q) >= 16 or sum(1 for o in lots if o['_p'] == p_ and not o.get('y')) >= (34 if sum(1 for q_ in (100, 150, 200) if (p_, q_) not in BAD_SCALE) > 1 else 12): continue
            nh = [h_['_h'] for h_ in neighbours(dict(x=x, z=z, _w=w, _d=d))]
            hh = top(p_, q)
            fits.append((w * d, f == pref, all(abs(hh - h_) > 2 for h_ in nh), p_, q, f, w, d))
        if not fits: dead.add((x, z)); continue
        amax = max(f_[0] for f_ in fits)
        big = [f_ for f_ in fits if f_[0] >= 0.55 * amax]
        # least-used type first, then the right facing, then a height that steps from the neighbours, then the bigger
        big.sort(key=lambda f_: (sum(1 for o in lots if o['_p'] == f_[3] and o['_pct'] == f_[4]), not f_[2], not f_[1], -f_[0], f_[3], f_[4], f_[5]))
        _, _, _, p_, q, f, w, d = big[0]
        if put(p_, x, z, f, 'infill', q) is None: dead.add((x, z)); continue
        free[x:x + w, z:z + d] = False; placed += 1
    global LEFT_FREE; LEFT_FREE = free
    return placed
def bare_of(piece): return sum(1 for o in lots if o['_p'] == piece and not o.get('y') and not any(u.get('y') and u['x'] >= o['x'] and u['z'] >= o['z'] and u['x'] + u['_w'] <= o['x'] + o['_w'] and u['z'] + u['_d'] <= o['z'] + o['_d'] for u in lots))
# The kit has 12 slum pieces and the cap is 8 % per type: the infill packs freely, then the pieces over a type budget lose their smallest copies
# (a 100 % shop is 8 to 11 m, so the hole it leaves is a courtyard, never a tract); stacked composites (their own types) come after.
def trim_to_budget():
    n_ = 0; nb0 = sum(1 for o in lots if not o.get('y')); lim_t = int(nb0 * 0.075)   # (N is fixed here: deleting does not tighten the budget)
    for _ in range(200):
        over = sorted(((bare_of(p_), p_) for p_ in SHAPES if bare_of(p_) > lim_t), reverse=True)
        if not over: break
        piece = over[0][1]
        vic = [o for o in lots if o['_p'] == piece and not o['_fixed'] and not o.get('y') and o['x'] >= 16 and o['x'] + o['_w'] <= KERB]
        if not vic: break
        lots.remove(sorted(vic, key=lambda o: (o['_w'] * o['_d'], o['x'], o['z']))[0]); n_ += 1
    return n_
NINF = infill()
NTRIM = trim_to_budget()
# A tract the pieces left (every type under its cap is used up there) wider than 30 m becomes a named plaza: the lead allows open ground only as a
# plaza, a lane or a street.
def leftover_plazas():
    f = LEFT_FREE.copy(); out = []
    for _ in range(12):
        sq = np.zeros((L + 1, D + 1), int); best = (0, 0, 0)
        for x in range(1, KERB):
            row = f[x]
            for z in range(1, D):
                if row[z]:
                    sq[x, z] = 1 + min(sq[x - 1, z], sq[x, z - 1], sq[x - 1, z - 1])
                    if sq[x, z] > best[0]: best = (int(sq[x, z]), x, z)
        if best[0] <= 26: break
        n_, x1, z1 = best; r_ = dict(kind='plaza', x=x1 - n_ + 1, z=z1 - n_ + 1, w=n_, d=n_)
        out.append(r_); f[r_['x']:r_['x'] + n_, r_['z']:r_['z'] + n_] = False
    return out

NSTEP = step_heights()
print(f'trimmed {NTRIM} small copies of capped pieces')
print(f'infill: {NINF} buildings in the free tracts; {NSTEP} re-scaled to step the heights; slum buildings {sum(1 for o in lots if o["x"] < KERB and not o.get("y"))}')
# ---- the kerb lots: the State's voxel lots along the avenue (x 286..302, 16 m deep), table by hand (z, d, base ink, upper ink, upper height, roof ink, rim ink)
KERB_LOTS = [(0, 43, 'Stone', 'Slate', 9, 'Slate', 'Slate'), (43, 44, 'Slate', 'Cream', 6, 'Slate', 'Cream'), (107, 44, 'Stone', 'Cream', 6, 'Slate', 'Cream'),
             (151, 44, 'Slate', 'Cream', 6, 'Slate', 'Cream'), (321, 43, 'Slate', 'Cream', 9, 'Slate', 'Cream'), (364, 44, 'Stone', 'Slate', 9, 'Slate', 'Slate'),
             (428, 42, 'Stone', 'Cream', 6, 'Slate', 'Cream'), (470, 42, 'Slate', 'Cream', 9, 'Slate', 'Cream')]
keep = []
RAMP = [r_ for r_ in M['ramps']][0]    # the west on-ramp (x 306, z 346..390): a kerb lot beside it runs flush to its foot, no 4 m crack
for kz, kd, bi, ui, uh, ri_, rm in KERB_LOTS:
    kw = avA - KERB if RAMP['z'] < kz + kd and kz < RAMP['z'] + RAMP['l'] else 16
    keep += [dict(kind='box', ink=bi, x=KERB, y=0, z=kz, w=kw, h=8, d=kd), dict(kind='box', ink=ui, x=KERB, y=8, z=kz, w=kw, h=uh, d=kd),
             dict(kind='box', ink=ri_, x=KERB, y=8 + uh, z=kz, w=kw, h=1, d=kd)]
    ry = 8 + uh + 1
    keep += [dict(kind='box', ink=rm, x=KERB, y=ry, z=kz, w=kw, h=1, d=1), dict(kind='box', ink=rm, x=KERB, y=ry, z=kz + kd - 1, w=kw, h=1, d=1),
             dict(kind='box', ink=rm, x=KERB, y=ry, z=kz, w=1, h=1, d=kd), dict(kind='box', ink=rm, x=KERB + kw - 1, y=ry, z=kz, w=1, h=1, d=kd)]
# The State annex on the east lane (s14 band-3 vault; VaultSites wants a Slate, Stone or Indigo wall within AvB - 20 .. AvB + 12): the v1
# megablocks wear the kit's own colours, so a plain 8 m State base block stands flush to the lane in row 2's south-west corner.
ANNEX = [dict(kind='box', ink='Slate', x=avB, y=0, z=ROWS[2][0] + 6, w=14, h=8, d=14), dict(kind='box', ink='Stone', x=avB, y=8, z=ROWS[2][0] + 6, w=14, h=6, d=14)]

# ---- the narrow-slot rule (RaidGenTests.NoNarrowSlotsBetweenBuildings, GDD: slum buildings never leave a gap a mech cannot pass): at one metre up,
# free ground between two walls is 12 m or more across, or none. Read exactly from the kit shapes' runs (S2's bake keeps openings), so the
# composer sees what the test sees. Slum lots move to close a gap; what is left is filled with a plain party wall (a voxel box, Slate).
import numpy as np
PODX_ = podX
_cells = {}
def cells_of(o):
    key = (o['_p'], o.get('scalePct', 100), o['rot'])
    if key in _cells: return _cells[key]
    s_ = SHAPES[o['_p']]; pct = o.get('scalePct', 100); r_ = o['rot']; W0, D0 = s_['W'], s_['D']
    sw, sd = max(1, sc(W0, pct)), max(1, sc(D0, pct)); wx, wz = (sw, sd) if r_ % 2 == 0 else (sd, sw)
    cols = RUNS[o['_p']]; ii, kk = [], []
    for k in range(wz):
        for i in range(wx):
            A, B = 2 * i + 1 - wx, 2 * k + 1 - wz
            U, V = [(A, B), (-B, A), (-A, -B), (B, -A)][r_ & 3]
            sx, sz = (U + sw - 1) // 2, (V + sd - 1) // 2
            lx = min(W0 - 1, (2 * sx + 1) * W0 // (2 * sw)); lz = min(D0 - 1, (2 * sz + 1) * D0 // (2 * sd))
            if any(sc(y0, pct) <= 1 < sc(y1, pct) for (y0, y1) in cols[lz * W0 + lx]): ii.append(i); kk.append(k)
    _cells[key] = (np.array(ii, int), np.array(kk, int)); return _cells[key]

def build_raster(prims_):
    SOL = np.zeros((L, D), bool); OWN = np.full((L, D), -1, np.int32)
    for idx, o in enumerate(lots):
        if o.get('y', 0): continue
        ii, kk = cells_of(o); SOL[o['x'] + ii, o['z'] + kk] = True; OWN[o['x'] + ii, o['z'] + kk] = idx
    for p_ in prims_:
        if p_['y'] <= 1 < p_['y'] + p_['h']: SOL[p_['x']:p_['x'] + p_['w'], p_['z']:p_['z'] + p_['d']] = True; OWN[p_['x']:p_['x'] + p_['w'], p_['z']:p_['z'] + p_['d']] = -2
    return SOL, OWN

DECK0, DECK1 = 319, 372      # the avenue (RaidGen's deck, ramps and pillars) is not modelled here: its columns are skipped
def scan_rows(SOL, zs):
    out = []
    for z in zs:
        if z < 1 or z > D - 2: continue
        idx = np.flatnonzero(SOL[:PODX_, z])
        if len(idx) < 2: continue
        gaps = np.diff(idx) - 1
        for j in np.flatnonzero((gaps > 0) & (gaps < 12)): out.append(('x', z, int(idx[j]) + 1, int(idx[j + 1]) - 1))
    return out
def scan_cols(SOL, xs):
    out = []
    for x in xs:
        if x < 0 or x >= PODX_ or DECK0 <= x < DECK1: continue
        idx = np.flatnonzero(SOL[x, :])
        if len(idx) < 2: continue
        gaps = np.diff(idx) - 1
        for j in np.flatnonzero((gaps > 0) & (gaps < 12)): out.append(('z', x, int(idx[j]) + 1, int(idx[j + 1]) - 1))
    return out
def scan_all(SOL): return scan_rows(SOL, range(1, D - 1)) + scan_cols(SOL, range(PODX_))
def nbad(runs): return sum(r_[3] - r_[2] + 1 for r_ in runs)

AVOID = [dict(x=0, z=zz, w=L, d=20) for zz in EW] + DIAG + PAVE + PLAZAS + LANES + [dict(x=MARKET[0], z=MARKET[1], w=MARKET[2], d=MARKET[3])] + \
    [dict(x=X1R[i], z=a, w=20, d=b - a) for i, (a, b) in enumerate(ROWS)] + [dict(x=X2R[i], z=a, w=20, d=b - a) for i, (a, b) in enumerate(ROWS)] + \
    [y_ for y_ in yards if y_['kind'] == 'street'] + [dict(x=XC, z=0, w=20, d=D)]
def hits(a_, b_): return a_['x'] < b_['x'] + b_['w'] and b_['x'] < a_['x'] + a_['w'] and a_['z'] < b_['z'] + b_['d'] and b_['z'] < a_['z'] + a_['d']

PR0 = keep + ANNEX
def movable(o): return not o['_fixed'] and not o.get('y', 0) and o['x'] + o['_w'] <= KERB and o['x'] >= 16
def can_move(o, nx, nz):
    r_ = dict(x=nx, z=nz, w=o['_w'], d=o['_d'])
    if nx < 16 or nz < 8 or nz + o['_d'] > D - 8 or nx + o['_w'] > KERB: return False
    if any(q is not o and hits(r_, dict(x=q['x'], z=q['z'], w=q['_w'], d=q['_d'])) for q in lots): return False
    if any(hits(r_, a_) for a_ in AVOID): return False
    if any(p_['y'] == 0 and hits(r_, p_) for p_ in PR0): return False
    return True

def rect_of(o): return dict(x=o['x'], z=o['z'], w=o['_w'], d=o['_d'])
def overlap1(a_, b_, ax):   # the rects overlap along the other axis
    return (a_['z'] < b_['z'] + b_['d'] and b_['z'] < a_['z'] + a_['d']) if ax == 'x' else (a_['x'] < b_['x'] + b_['w'] and b_['x'] < a_['x'] + a_['w'])
def chain_of(i, ax, sign):
    """The lots a lot would push: those touching its far side (a 1 m crack or less), transitively; None when one cannot move."""
    out, todo = [i], [i]
    while todo:
        c = lots[todo.pop()]; rc = rect_of(c)
        for j, q in enumerate(lots):
            if j in out: continue
            rq = rect_of(q)
            if not overlap1(rc, rq, ax): continue
            gap = (c['x'] - (q['x'] + q['_w'])) if (ax == 'x' and sign > 0) else (q['x'] - (c['x'] + c['_w'])) if ax == 'x' else \
                  (c['z'] - (q['z'] + q['_d'])) if sign > 0 else (q['z'] - (c['z'] + c['_d']))
            if 0 <= gap <= 1:
                if not movable(q) or len(out) >= 6: return None
                out.append(j); todo.append(j)
    return out
def can_move_set(idxs, dx, dz):
    for i in idxs:
        o = lots[i]; nx, nz = o['x'] + dx, o['z'] + dz; r_ = dict(x=nx, z=nz, w=o['_w'], d=o['_d'])
        if nx < 16 or nz < 8 or nz + o['_d'] > D - 8 or nx + o['_w'] > KERB: return False
        if any(j not in idxs and hits(r_, rect_of(q)) for j, q in enumerate(lots)): return False
        if any(hits(r_, a_) for a_ in AVOID) or any(p_['y'] == 0 and hits(r_, p_) for p_ in PR0): return False
    return True
def rect_gap(i, j, ax, sign):
    if j < 0: return 99
    a_, b_ = lots[i], lots[j]
    return (b_['x'] - a_['x'] - a_['_w'] if sign > 0 else a_['x'] - b_['x'] - b_['_w']) if ax == 'x' else (b_['z'] - a_['z'] - a_['_d'] if sign > 0 else a_['z'] - b_['z'] - b_['_d'])

SOL, OWN = build_raster(PR0)
moved, moves = {}, 0
for it in range(3000):
    runs = scan_all(SOL)
    if not runs: break
    groups = {}
    for (ax, f_, a0, a1) in runs:
        A, B = (OWN[a0 - 1, f_], OWN[a1 + 1, f_]) if ax == 'x' else (OWN[f_, a0 - 1], OWN[f_, a1 + 1])
        groups.setdefault((ax, int(A), int(B)), []).append(a1 - a0 + 1)
    done = False
    for (ax, A, B), gl in sorted(groups.items(), key=lambda kv: (-sum(kv[1]), kv[0])):
        if A == B: continue
        for mover, other, sign in ((A, B, 1), (B, A, -1)):
            if mover < 0 or not movable(lots[mover]) or moved.get(mover, 0) >= 5: continue
            rg = rect_gap(mover, other, ax, sign)
            for sh in sorted({min(gl), max(gl), rg} - {0}):
                if sh > rg or sh <= 0: continue
                for single in (True, False):
                    idxs = [mover] if single else chain_of(mover, ax, sign)
                    if not idxs or (not single and len(idxs) == 1): continue
                    dx, dz = (sign * sh, 0) if ax == 'x' else (0, sign * sh)
                    if not can_move_set(idxs, dx, dz): continue
                    xs0 = min(lots[i]['x'] for i in idxs) - 1; xs1 = max(lots[i]['x'] + lots[i]['_w'] for i in idxs) + 1 + abs(dx)
                    zs0 = min(lots[i]['z'] for i in idxs) - 1; zs1 = max(lots[i]['z'] + lots[i]['_d'] for i in idxs) + 1 + abs(dz)
                    xs0 -= abs(dx); zs0 -= abs(dz)
                    before = nbad(scan_rows(SOL, range(zs0, zs1))) + nbad(scan_cols(SOL, range(xs0, xs1)))
                    for i in idxs:
                        ii, kk = cells_of(lots[i]); SOL[lots[i]['x'] + ii, lots[i]['z'] + kk] = False; OWN[lots[i]['x'] + ii, lots[i]['z'] + kk] = -1
                    for i in idxs:
                        ii, kk = cells_of(lots[i]); SOL[lots[i]['x'] + dx + ii, lots[i]['z'] + dz + kk] = True; OWN[lots[i]['x'] + dx + ii, lots[i]['z'] + dz + kk] = i
                    after = nbad(scan_rows(SOL, range(zs0, zs1))) + nbad(scan_cols(SOL, range(xs0, xs1)))
                    if after < before:
                        for i in idxs: lots[i]['x'] += dx; lots[i]['z'] += dz; moved[i] = moved.get(i, 0) + 1
                        moves += 1; done = True; break
                    for i in idxs:
                        ii, kk = cells_of(lots[i]); SOL[lots[i]['x'] + dx + ii, lots[i]['z'] + dz + kk] = False; OWN[lots[i]['x'] + dx + ii, lots[i]['z'] + dz + kk] = -1
                    for i in idxs:
                        ii, kk = cells_of(lots[i]); SOL[lots[i]['x'] + ii, lots[i]['z'] + kk] = True; OWN[lots[i]['x'] + ii, lots[i]['z'] + kk] = i
                if done: break
            if done: break
        if done: break
    if not done: break
left = scan_all(SOL)
print(f'narrow slots: {moves} lot moves, {nbad(left)} cells left to fill')
if os.environ.get('S6DEBUG'):
    gg = {}
    for (ax, f_, a0, a1) in left:
        A, B = (OWN[a0 - 1, f_], OWN[a1 + 1, f_]) if ax == 'x' else (OWN[f_, a0 - 1], OWN[f_, a1 + 1])
        gg.setdefault((ax, int(A), int(B)), []).append(a1 - a0 + 1)
    for k, v in sorted(gg.items(), key=lambda kv: -sum(kv[1]))[:40]:
        na = lots[k[1]]['_p'][:14] + str((lots[k[1]]['x'], lots[k[1]]['z'], lots[k[1]]['_fixed'])) if k[1] >= 0 else k[1]
        nb_ = lots[k[2]]['_p'][:14] + str((lots[k[2]]['x'], lots[k[2]]['z'], lots[k[2]]['_fixed'])) if k[2] >= 0 else k[2]
        print(k[0], na, '|', nb_, 'gaps', min(v), max(v), 'n', len(v))

# ---- gateways (after the moves: the alleys are where the lots ended up)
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



# ---- band 4's open ground, each piece with a purpose: freight yards of containers (prims, 12 x 3 x 3, stacked to 6), car parks (cars 5 x 2 x 2),
# plazas. Every block is whole (containers in back-to-back pairs touching, cars touching) and stands 12 m or more from everything, so no crack
# of 1 to 11 m is left between them (the narrow-slot rule). The free cells come from an occupancy raster of the lots with a 12 m margin.
MARG = 12
occ = np.zeros((L, D), bool)
for o in lots:
    occ[max(0, o['x'] - MARG):o['x'] + o['_w'] + MARG, max(0, o['z'] - MARG):o['z'] + o['_d'] + MARG] = True
for a_ in ANNEX:
    if a_['y'] == 0: occ[a_['x'] - MARG:a_['x'] + a_['w'] + MARG, a_['z'] - MARG:a_['z'] + a_['d'] + MARG] = True
def free(x, z, w, d): return x >= 0 and z >= 0 and x + w <= L and z + d <= D and not occ[x:x + w, z:z + d].any()
def take(x, z, w, d): occ[max(0, x - MARG):x + w + MARG, max(0, z - MARG):z + d + MARG] = True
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
    bw, bd, bh, nb = (12, 3, 3, 2) if kind == 'freight' else (5, 2, 2, 4)      # a block: nb units along x, two rows back to back (a pair)
    blk_d = 2 * bd
    for z in range(z0 + 4, z1 - blk_d - 3, blk_d + 12):
        for x in range(x0 + 4, x1 - bw - 3, 6):
            nbu = next((n_ for n_ in range(nb, 0, -1) if x + bw * n_ <= x1 - 3 and free(x, z, bw * n_, blk_d)), 0)
            if not nbu: continue
            blk_w = bw * nbu
            for u in range(nbu):
                for row_ in (0, 1):
                    h = bh * (2 if kind == 'freight' and (x // 14 + z // 4 + ai + u) % 3 == 0 else 1)
                    FILL.append(dict(kind='box', ink=INKS[(x // 14 + z // 5 + ai + u + row_) % len(INKS)], x=x + u * bw, y=0, z=z + row_ * bd, w=bw, h=h, d=bd))
            take(x, z, blk_w, blk_d)
print(f'band 4 fill: {sum(1 for f in FILL if f["w"] == 12)} containers, {sum(1 for f in FILL if f["w"] == 5)} cars')

# ---- party walls: every crack the moves could not close (a notch between two curved footprints, a 4 m step) is filled, whole, up to the lower of
# the two buildings (4 to 14 m), in Slate: a voxel box the kit mesh hides. Repeated until the rule holds (a wall can make a new crack).
PARTY = []
for rnd in range(8):
    SOL, OWN = build_raster(PR0 + FILL + PARTY)
    runs = scan_all(SOL)
    if not runs: break
    mask = np.zeros((L, D), bool)
    for (ax, f_, a0, a1) in runs:
        if ax == 'x': mask[a0:a1 + 1, f_] = True
        else: mask[f_, a0:a1 + 1] = True
    done_ = np.zeros((L, D), bool)
    for z in range(D):
        for x in range(L):
            if not mask[x, z] or done_[x, z]: continue
            x1 = x
            while x1 + 1 < L and mask[x1 + 1, z] and not done_[x1 + 1, z]: x1 += 1
            z1 = z
            while z1 + 1 < D and mask[x:x1 + 1, z1 + 1].all() and not done_[x:x1 + 1, z1 + 1].any(): z1 += 1
            done_[x:x1 + 1, z:z1 + 1] = True
            hs = []
            for (nx_, nz_) in ((x - 1, z), (x1 + 1, z), (x, z - 1), (x, z1 + 1)):
                if 0 <= nx_ < L and 0 <= nz_ < D and OWN[nx_, nz_] >= 0: q_ = lots[OWN[nx_, nz_]]; hs.append(min(q_['_h'], mode(q_['_p'], q_['_pct']) - 2))   # never above a roof route's deck
                elif 0 <= nx_ < L and 0 <= nz_ < D and OWN[nx_, nz_] == -2: hs.append(8)
            PARTY.append(dict(kind='box', ink='Slate', x=x, y=1, z=z, w=x1 - x + 1, h=max(4, min(14, min(hs) if hs else 6)) - 1, d=z1 - z + 1))   # from the second row up: a kit lot's own floor row stays its own
SOL, OWN = build_raster(PR0 + FILL + PARTY)
print(f'party walls: {len(PARTY)} boxes; narrow cells left: {nbad(scan_all(SOL))}')


# ---- stacked composites (S6 variety): on every fifth or so tall slum lot, one or two whole kit buildings stand on its roof, centred, each turned
# a different way: the upper's voxels stamp from the base roof's commonest height (a lot with a y; KitStamp stamps it as any lot). Never on a
# roof route, the walled block or the market hall, never within 32 m of the avenue kerb (the gradient), and never past 64 m.
UPPER = [(p_, 100) for p_ in ('PodTower_A', 'PodTower_B', 'PodTower_C')] + [(p_, 100) for p_ in SHOPS] + [('Tokyo_02_Yellow_Arch_Tower', 100), ('Tokyo_07_Tall_Olive_Tenement', 100)]
def stack_on(base, tier, seed):
    bw, bd, yb = base['_w'], base['_d'], base.get('y', 0) + mode(base['_p'], base['_pct'])
    order = sorted(range(len(UPPER)), key=lambda i: (cnt(UPPER[i][0]), (i + seed) % len(UPPER)))
    for i in order:
        piece, q = UPPER[i]
        if (piece, q) in BAD_SCALE: continue
        for k in range(4):
            face = (seed + k) % 4
            w, d = fp(piece, face, q)
            if w > bw - 4 or d > bd - 4 or yb + top(piece, q) > 84 or top(piece, q) < 6: continue
            return put(piece, base['x'] + (bw - w) // 2, base['z'] + (bd - d) // 2, face, f'stack {tier}', q, y=yb), lots[-1]
    return None, None
nstack = 0
for rnd in range(8):
    nbase = sum(1 for o in lots if not o.get('y')); limp = max(1, nbase * 8 // 100 - 3)
    elig = [o for o in lots if o['_p'] in SHOPS + TENS + PODS and not o['_fixed'] and not o.get('y') and o['x'] >= 24 and o['x'] + o['_w'] <= KERB - 32 and o['_w'] >= 10 and o['_d'] >= 10
            and not any(u.get('y') and u['x'] >= o['x'] and u['z'] >= o['z'] and u['x'] + u['_w'] <= o['x'] + o['_w'] and u['z'] + u['_d'] <= o['z'] + o['_d'] for u in lots)]
    for o in sorted(elig, key=lambda o: (-bare_of(o['_p']), o['z'], o['x'])):
        seed = (o['x'] * 7 + o['z'] * 13) // 3
        if bare_of(o['_p']) <= limp and seed % 3: continue   # under the cap: every third base anyway, for the skyline's sake
        if bare_of(o['_p']) <= limp - 1: continue
        r1, up = stack_on(o, 1, seed)
        if not r1: continue
        nstack += 1
        if seed % 4 == 0: stack_on(up, 2, seed + 1)
print(f'stacks: {nstack} {sum(1 for o in lots if o.get("y"))} upper buildings')


# ---- S6b (lead 2026-11-23, add-only): four of the 14 to 16 m lanes, two in each of bands 1 and 2, are walled on BOTH sides for their whole length by
# adding terrace buildings flush to the lane's edge (touching one another and whatever already stands there); nothing existing moves or goes. The
# station 03 lane is x 40 to 54, z 107 to 195 (the tour's own camera stands at (47, 165)). Cracks the new buildings leave are filled with party walls
# (PARTY2, written last), as everywhere else.
LANE_PICK = [(40, 107, 14, 88), (140, 8, 14, 79), (120, 107, 14, 88)]   # (the x 238 lane, z 428 to 504, was dropped: with it two of seven pacing seeds never reach the terminal)
def wall_lanes():
    AV = [dict(x=0, z=zz, w=L, d=20) for zz in EW] + DIAG + PAVE + PLAZAS + LANES + [dict(x=MARKET[0], z=MARKET[1], w=MARKET[2], d=MARKET[3])] + \
        [dict(x=X1R[i], z=a, w=20, d=b - a) for i, (a, b) in enumerate(ROWS)] + [dict(x=X2R[i], z=a, w=20, d=b - a) for i, (a, b) in enumerate(ROWS)] + \
        [y_ for y_ in yards if y_['kind'] == 'street']
    blocked = np.zeros((L, D), bool); blocked[:16, :] = True; blocked[KERB:, :] = True; blocked[:, :8] = True; blocked[:, D - 8:] = True
    for a_ in AV: blocked[max(0, a_['x']):a_['x'] + a_['w'], max(0, a_['z']):a_['z'] + a_['d']] = True
    for o in lots: blocked[o['x']:o['x'] + o['_w'], o['z']:o['z'] + o['_d']] = True
    for p_ in PR0 + FILL + PARTY + GATES + ANNEX: blocked[max(0, p_['x']):p_['x'] + p_['w'], max(0, p_['z']):p_['z'] + p_['d']] = True
    for r_ in ROUTE_RECTS: blocked[max(0, r_['x'] - 9):r_['x'] + r_['w'] + 9, max(0, r_['z'] - 9):r_['z'] + r_['d'] + 9] = True
    blocked[30:110, 56:125] = True   # the Squad tests' fight spot is read from the map ((68.5, 88.5) today); its drones range 30 m round it: nothing is added there
    nbase = sum(1 for o in lots if not o.get('y')); lim = nbase * 8 // 100 - 2
    added = 0
    for (lx, lz0, lw, ld) in LANE_PICK:
        for side in (-1, 1):
            face = 0 if side < 0 else 1           # a west-side building fronts +x (face 0), an east-side one fronts -x (face 1)
            ex = lx - 1 if side < 0 else lx + lw  # the cell beside the lane's edge
            z = lz0
            while z < lz0 + ld:
                if blocked[ex, z]: z += 1; continue
                cs = np.zeros((L + 1, D + 1), int); cs[1:, 1:] = np.cumsum(np.cumsum(~blocked, 0), 1)
                fits = []
                for p_ in SHOPS + TENS + PODS:
                    for q in (100, 150, 200):
                        if (p_, q) in BAD_SCALE or top(p_, q) > 64: continue
                        w, d = fp(p_, face, q)
                        if d < 6 or w < 8 or z + d > lz0 + ld + 6: continue
                        bx = lx - w if side < 0 else lx + lw
                        if bx < 16 or bx + w > KERB or z + d > D - 8: continue
                        if cs[bx + w, z + d] - cs[bx, z + d] - cs[bx + w, z] + cs[bx, z] != w * d: continue
                        if bare_of(p_) >= lim or sum(1 for o in lots if o['_p'] == p_ and o['_pct'] == q and not o.get('y')) >= lim: continue
                        nh = [h_['_h'] for h_ in neighbours(dict(x=bx, z=z, _w=w, _d=d))]
                        fits.append((bare_of(p_), not all(abs(top(p_, q) - h_) > 2 for h_ in nh), -d, p_, q, bx, w, d))
                if not fits: z += 1; continue
                fits.sort(key=lambda f_: (f_[1], f_[0], f_[2], f_[3], f_[4]))
                _, _, _, p_, q, bx, w, d = fits[0]
                if put(p_, bx, z, face, 'lane wall', q) is None: z += 1; continue
                blocked[bx:bx + w, z:z + d] = True; added += 1
                if added % 3 == 0: stack_on(lots[-1], 1, added * 5)
                z += d
            # what no kit piece fits (a strip too narrow or too short for one) is closed with a plain terrace wall: a Slate or Cream voxel box 10 to 16 m high,
            # as deep as the free ground beside the lane (3 to 8 m), flush to the lane's edge
            z = lz0
            while z < lz0 + ld:
                if blocked[ex, z]: z += 1; continue
                z1 = z
                while z1 + 1 < lz0 + ld and not blocked[ex, z1 + 1]: z1 += 1
                ln = z1 - z + 1
                dx = 0
                while dx < 8 and all(not blocked[(lx - 1 - dx) if side < 0 else (lx + lw + dx), zz] for zz in range(z, z1 + 1)): dx += 1
                if ln >= 3 and dx >= 3:
                    bx = lx - dx if side < 0 else lx + lw
                    WALLS2.append(dict(kind='box', ink='Slate' if (z // 5) % 2 else 'Cream', x=bx, y=0, z=z, w=dx, h=10 + ((z // 7) % 4) * 2, d=ln))
                    blocked[bx:bx + dx, z:z1 + 1] = True
                z = z1 + 1
    # the test's own measure (exact voxels at 2 m up, a wall within 5 m of each edge): whatever still shows daylight beside a lane gets a 4 m terrace wall on the edge
    SOLX, _ = build_raster(PR0 + FILL + PARTY + WALLS2)
    for (lx, lz0, lw, ld) in LANE_PICK:
        for side in (-1, 1):
            lo = [bool(SOLX[lx - 1 - k, z]) if side < 0 else bool(SOLX[lx + lw + k, z]) for z in range(lz0, lz0 + ld) for k in [0]]
            z = lz0
            while z < lz0 + ld:
                near = any(SOLX[(lx - 1 - k) if side < 0 else (lx + lw + k), z] for k in range(5))
                if near: z += 1; continue
                z1 = z
                while z1 + 1 < lz0 + ld and not any(SOLX[(lx - 1 - k) if side < 0 else (lx + lw + k), z1 + 1] for k in range(5)): z1 += 1
                bx = lx - 4 if side < 0 else lx + lw
                if all(not blocked_prim(bx, zz, 4) for zz in range(z, z1 + 1)):
                    WALLS2.append(dict(kind='box', ink='Slate' if (z // 5) % 2 else 'Cream', x=bx, y=0, z=z, w=4, h=11 + ((z // 6) % 4) * 2, d=z1 - z + 1))
                    SOLX[bx:bx + 4, z:z1 + 1] = True
                z = z1 + 1
    return added
def blocked_prim(bx, zz, w):   # the Squad keep-clear, a street, lane, plaza, market or another prim in the way (a lot's own rect is not: its voxels may stand back from the lane)
    if 30 <= bx + w - 1 and bx < 110 and 56 <= zz < 125: return True
    for a_ in AVL: 
        if a_['x'] <= bx + w - 1 and bx < a_['x'] + a_['w'] and a_['z'] <= zz < a_['z'] + a_['d']: return True
    return False
AVL = [dict(x=0, z=zz, w=L, d=20) for zz in EW] + DIAG + PAVE + PLAZAS + LANES + [dict(x=MARKET[0], z=MARKET[1], w=MARKET[2], d=MARKET[3])] + \
    [dict(x=X1R[i], z=a, w=20, d=b - a) for i, (a, b) in enumerate(ROWS)] + [dict(x=X2R[i], z=a, w=20, d=b - a) for i, (a, b) in enumerate(ROWS)] + [y_ for y_ in yards if y_['kind'] == 'street']
WALLS2 = []
LANE_PICK = [LANE_PICK[int(i)] for i in os.environ.get('S6LANES', '012')]
NWALL = wall_lanes()
print(f'S6b: {NWALL} buildings and {len(WALLS2)} terrace walls added along the four station lanes')
SOL, OWN = build_raster(PR0 + FILL + PARTY)
PARTY2 = []
for rnd in range(8):
    SOL, OWN = build_raster(PR0 + FILL + PARTY + WALLS2 + PARTY2)
    runs = scan_all(SOL)
    if not runs: break
    mask = np.zeros((L, D), bool)
    for (ax, f_, a0, a1) in runs:
        if ax == 'x': mask[a0:a1 + 1, f_] = True
        else: mask[f_, a0:a1 + 1] = True
    done_ = np.zeros((L, D), bool)
    for z in range(D):
        for x in range(L):
            if not mask[x, z] or done_[x, z]: continue
            x1 = x
            while x1 + 1 < L and mask[x1 + 1, z] and not done_[x1 + 1, z]: x1 += 1
            z1 = z
            while z1 + 1 < D and mask[x:x1 + 1, z1 + 1].all() and not done_[x:x1 + 1, z1 + 1].any(): z1 += 1
            done_[x:x1 + 1, z:z1 + 1] = True
            hs = []
            for (nx_, nz_) in ((x - 1, z), (x1 + 1, z), (x, z - 1), (x, z1 + 1)):
                if 0 <= nx_ < L and 0 <= nz_ < D and OWN[nx_, nz_] >= 0: q_ = lots[OWN[nx_, nz_]]; hs.append(min(q_['_h'], mode(q_['_p'], q_['_pct']) - 2))
                elif 0 <= nx_ < L and 0 <= nz_ < D and OWN[nx_, nz_] == -2: hs.append(8)
            PARTY2.append(dict(kind='box', ink='Slate', x=x, y=1, z=z, w=x1 - x + 1, h=max(4, min(14, min(hs) if hs else 6)) - 1, d=z1 - z + 1))
SOL, OWN = build_raster(PR0 + FILL + PARTY + WALLS2 + PARTY2)
print(f'S6b party walls: {len(PARTY2)}; narrow cells left: {nbad(scan_all(SOL))}')

# ---- wide first roofs (kr0 2026-12-09, GDD-D284 round 2: "For number 1, I'm thinking yes ... the rooftops should be easy to navigate"): the first
# roof of routes 1 and 3 was an 8 x 8 m Narrow Ramen Shop at 100% with only a 3 m clean pad; it becomes a 17 x 14 m Curved Izakaya at 150% (roof
# 12 m: still one jet from the street). Applied here, after every other stage, so the rest of the map stays exactly as it was (the variety picks,
# moves and fills above all count pieces, so changing the route before them reshuffles the whole slum): route 1's later steps slide east by the
# extra width, every lot, party wall or fill box under the new footprints goes, and each building keeps its recolour index.
for i_, o in enumerate(lots): o['_i'] = i_
WIDE = {0: ('Tokyo_06_Curved_Izakaya', 150), 2: ('Tokyo_06_Curved_Izakaya', 150)}
for ri, (piece0, q0) in WIDE.items():
    rt = ROUTES[ri]; olds = [ROUTE_LOTS[(ri, k)] for k in range(len(rt))]
    if ri == 0:   # route 1 runs east from its first piece: the first widens (12 m roof) and the 14 m Ramen step after it goes (12 to the Diner's
        # 22 is one jet), so the rest slide east 3 m and still end clear of the avenue's kerb lots (x 286)
        _, _, x0_, _, f0 = rt[0]; zline = rt[0][3] + fp(rt[0][0], f0, rt[0][1])[1]; nrt, xx_, keep_k = [], x0_, []
        for k, (piece, q, x_, z_, face) in enumerate(rt):
            if k == 1: continue
            if k == 0: piece, q = piece0, q0
            w, d = fp(piece, face, q); nrt.append((piece, q, xx_, zline - d, face)); xx_ += w; keep_k.append(k)
        if xx_ > KERB - 2: errors.append(f'route 1 ends at {xx_}, in the kerb lots')
    else:          # route 3: the first piece widens west from the avenue kerb line, same z, its front to the z 301 street pilots come from
        # (face 2: 17 x 14, so the corner ad mast at 302,297 keeps its air)
        piece, q, x_, z_, face = rt[0]; w, d = fp(piece0, 2, q0)
        nrt = [(piece0, q0, x_ + fp(piece, face, q)[0] - w, z_, 2)] + rt[1:]; keep_k = list(range(len(rt)))
    nrects = [dict(x=x_, z=z_, w=fp(pc, f_, q_)[0], d=fp(pc, f_, q_)[1]) for pc, q_, x_, z_, f_ in nrt]
    gone = set(id(o) for o in olds)
    for o in lots:
        if o['_p'] != WB and id(o) not in gone and not o.get('_fixed') and any(hits(dict(x=o['x'], z=o['z'], w=o['_w'], d=o['_d']), r_) for r_ in nrects): gone.add(id(o))
    hit_fixed = [o for o in lots if id(o) not in gone and o['_p'] != WB and any(hits(dict(x=o['x'], z=o['z'], w=o['_w'], d=o['_d']), r_) for r_ in nrects)]
    if hit_fixed: errors.append(f'wide roof {ri + 1} hits fixed lots ' + ', '.join(f'{o["_p"]} at {o["x"]},{o["z"]}' for o in hit_fixed))
    keep_i = [olds[k]['_i'] for k in keep_k]
    moved_ = [f'{o["_p"]}@{o["x"]},{o["z"]}' for o in lots if id(o) in gone and o not in olds]
    if moved_: print(f'wide roof {ri + 1}: ' + ', '.join(moved_) + ' make way')
    lots[:] = [o for o in lots if id(o) not in gone]
    for k, (piece, q, x_, z_, face) in enumerate(nrt):
        put(piece, x_, z_, face, f'roof route {ri + 1}', q, fixed=True); lots[-1]['_i'] = keep_i[k]; ROUTE_LOTS[(ri, k)] = lots[-1]
    ROUTES[ri] = nrt
    for grp in (GATES, ANNEX, FILL, PARTY, WALLS2, PARTY2):
        grp[:] = [b for b in grp if not any(hits(b, r_) for r_ in nrects)]
PLATES, STEPS, COVER = [], [], []
for ri, rt in enumerate(ROUTES):
    for k, (piece, q, x_, z_, face) in enumerate(rt):
        w, d = fp(piece, face, q); S = mode(piece, q)
        PLATES.append(dict(kind='box', ink='Stone', x=x_, y=S - 1, z=z_, w=w, h=1, d=d))
        PLATES.extend(rim(x_, S - 1, z_, w, d))
        STEPS.append(dict(kind='roofstep', x=x_, y=S, z=z_, w=w, d=d, r=ri + 1))
    if ri == 2:
        S = mode(WB, 100); PLATES.append(dict(kind='box', ink='Stone', x=254, y=S - 1, z=wr1 - fp(WB, 2)[1], w=30, h=1, d=fp(WB, 2)[1]))
        PLATES.extend(rim(254, S - 1, wr1 - fp(WB, 2)[1], 30, fp(WB, 2)[1]))
        STEPS.append(dict(kind='roofstep', x=254, y=S, z=wr1 - fp(WB, 2)[1], w=30, d=fp(WB, 2)[1], r=3))
    last = STEPS[-1]
    for cxo in (2, last['w'] - 6):
        COVER.append(dict(kind='box', ink='Ochre', x=last['x'] + cxo, y=last['y'], z=last['z'] + last['d'] // 2 - 1, w=4, h=2, d=2))
PARTY3 = []   # the cracks the wider roofs leave (a curved footprint's notch by a neighbour), filled as the party walls above
for rnd in range(8):
    SOL, OWN = build_raster(keep + ANNEX + FILL + PARTY + WALLS2 + PARTY2 + PARTY3)
    runs = scan_all(SOL)
    if not runs: break
    mask = np.zeros((L, D), bool)
    for (ax, f_, a0, a1) in runs:
        if ax == 'x': mask[a0:a1 + 1, f_] = True
        else: mask[f_, a0:a1 + 1] = True
    done_ = np.zeros((L, D), bool)
    for z in range(D):
        for x in range(L):
            if not mask[x, z] or done_[x, z]: continue
            x1 = x
            while x1 + 1 < L and mask[x1 + 1, z] and not done_[x1 + 1, z]: x1 += 1
            z1 = z
            while z1 + 1 < D and mask[x:x1 + 1, z1 + 1].all() and not done_[x:x1 + 1, z1 + 1].any(): z1 += 1
            done_[x:x1 + 1, z:z1 + 1] = True
            hs = []
            for (nx_, nz_) in ((x - 1, z), (x1 + 1, z), (x, z - 1), (x, z1 + 1)):
                if 0 <= nx_ < L and 0 <= nz_ < D and OWN[nx_, nz_] >= 0: q_ = lots[OWN[nx_, nz_]]; hs.append(min(q_['_h'], mode(q_['_p'], q_['_pct']) - 2))
                elif 0 <= nx_ < L and 0 <= nz_ < D and OWN[nx_, nz_] == -2: hs.append(8)
            PARTY3.append(dict(kind='box', ink='Slate', x=x, y=1, z=z, w=x1 - x + 1, h=max(4, min(14, min(hs) if hs else 6)) - 1, d=z1 - z + 1))
# kr0 2026-12-09 ("rooftops should be easy to navigate and well-dressed"): every route deck's middle is clear: the kit building's own roof props
# (tanks, boxes, panels 1 to 7 m tall, solid in the grid) go from a clear box over the whole deck, 8 m tall (a 2 m inset left solid slices of
# props crossing it on 6 of the 13 decks); the view dresses the edges, the last roofs keep their crates (COVER comes after it in the file).
CLEAR = [dict(kind='clear', ink='Air', x=st['x'], y=st['y'], z=st['z'], w=st['w'], h=8, d=st['d']) for st in STEPS]
for st in STEPS:
    for o in lots:
        if o.get('y') and hits(dict(x=o['x'], z=o['z'], w=o['_w'], d=o['_d']), dict(x=st['x'], z=st['z'], w=st['w'], d=st['d'])): errors.append(f'a stacked {o["_p"]} stands on route roof {st["x"]},{st["z"]}')
SOL, OWN = build_raster(keep + ANNEX + FILL + PARTY + WALLS2 + PARTY2 + PARTY3)
print(f'wide first roofs: {len(PARTY3)} party walls; narrow cells left: {nbad(scan_all(SOL))}')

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
M['prims'] = keep + GATES + ANNEX + FILL + PARTY + CLEAR + PLATES + COVER + WALLS2 + PARTY2 + PARTY3
cross = []
for row, (z0, z1) in enumerate(ROWS):
    for xs in (X1R[row], X2R[row]): cross.append(dict(kind='street', x=xs, z=z0, w=20, d=z1 - z0))
M['streets'] = [s for s in M['streets'] if s['kind'] == 'street' and (s['x'] == 0 and s['w'] == L or s['x'] == XC and s['d'] == D)] + cross + DIAG + PAVE + PLAZAS + \
    [dict(kind='plaza', x=MARKET[0], z=MARKET[1], w=MARKET[2], d=MARKET[3])] + LANES + [y for y in yards if y['w'] > 0 and y['d'] > 0]
M['_doc'] = ('The Undercity, pass C (kr0 2026-11-23): one authored map, 768 x 512, whole kit buildings (the slum at 2x, scalePct). Composed by hand in '
             'tools/maps/undercity_compose.py (city-planning s14): slum blocks of clustered shops and tenements round alleys and yards, the '
             'market square and hall on the spine, the walled block of four Kowloon blocks round its gate street, band-4 megablocks flush to '
             'the lanes. The relays are authored here; the avenue, deck, podium, uplink area and vaults are still RaidGen code on AuthoredMap.MapSeed.')
# ---- the Uplink relays (GDD-D197, kr0 2026-11-23: "the map has n number of relays placed around the map. They all have to be activated"):
# exactly 3, by hand, spread over the map; every one is needed at every alert.
s0 = STEPS[0]
def flat_spot(step, S, r_=3):
    """The roof cell of a route roof nearest its centre whose (2 r + 1) square holds no kit column above the roof plate (S2's bake leaves spikes
    a metre over the commonest roof height; a relay standing in one is buried)."""
    o = next(q for q in lots if q['x'] == step['x'] and q['z'] == step['z'] and not q.get('y'))
    s_ = SHAPES[o['_p']]; pct = o.get('scalePct', 100); rr = o['rot']; W0, D0 = s_['W'], s_['D']
    sw, sd = max(1, sc(W0, pct)), max(1, sc(D0, pct)); wx, wz = (sw, sd) if rr % 2 == 0 else (sd, sw)
    top_ = np.zeros((wx, wz), int)
    for k in range(wz):
        for i in range(wx):
            A, B = 2 * i + 1 - wx, 2 * k + 1 - wz
            U, V = [(A, B), (-B, A), (-A, -B), (B, -A)][rr & 3]
            sx, sz = (U + sw - 1) // 2, (V + sd - 1) // 2
            lx = min(W0 - 1, (2 * sx + 1) * W0 // (2 * sw)); lz = min(D0 - 1, (2 * sz + 1) * D0 // (2 * sd))
            top_[i, k] = max([sc(y1, pct) for (y0, y1) in RUNS[o['_p']][lz * W0 + lx]] or [0])
    best = None
    for i in range(r_, wx - r_):
        for k in range(r_, wz - r_):
            if top_[i - r_:i + r_ + 1, k - r_:k + r_ + 1].max() <= S:
                dd = (i - wx / 2) ** 2 + (k - wz / 2) ** 2
                if best is None or dd < best[0]: best = (dd, i, k)
    return (step['x'] + best[1], step['z'] + best[2]) if best else None
rx, rz = next((sp for sp in (flat_spot(s0, s0['y'], r_) for r_ in (3, 2, 1, 0)) if sp), None)
M['relays'] = [   # kr0 2026-11-23 16:34Z: "Let's make it 3 relays to activate for all uplink missions" (GDD-D197): exactly 3, all needed
    dict(id='slum-roof', x=rx, y=s0['y'], z=rz),   # the insertion roof route's first roof (one jet from the street)
    dict(id='overpass', x=avA + 24, y=0, z=470),                                           # under the transit deck, north of the insertion street
    dict(id='megablocks', x=XC + 10, y=0, z=300),                                          # band 4's north-south street, by the freight yard
]
# ---- the crew hazards (GDD-D206 slice C, Proposed; design/plans/2026-11-25-shootable-hazards.md section 4, the city-planner's table of
# 2026-11-25): six one-shot props a pilot shoots to fire, armed in the Uplink only. Trigger x, y, z (the sim's 3 m box round it); a burst blows
# round its disc (x, z, r), a drop or a live floor hits its rects [x0, z0, x1, z1] (x1, z1 exclusive). "_serves" is a note for people (the
# reader skips "_" keys); Gen/Tests/UndercityMapHazardLintTests checks each spot against the plan's section 5 rules. Moves from the table (each
# at most 4 m, to pass the lint): U3's rect 2 m south (the overpass relay's hold ring), U4's disc 2 m west and its bowser 1 m west (a drone
# post inside its sphere) and its trigger to the bowser's south-west corner, 336,1,481 (within 4 m of the disc, and a box that holds the faces a
# pilot on the relay's approach shoots: the bowser's centre box sat 0.2 m inside its walls), U5's rect 3 m north (the megablocks relay's east
# drone post under it).
HAZARDS = [
    dict(id='U1', kind='burst', trigger=[102, 1, 431], disc=[103, 428, 10], missions='uplink', _serves='wave band 1: the first junction (the north lane and the row-4 cross street)'),
    dict(id='U2', kind='drop', trigger=[230, 14, 431], rects=[222, 416, 242, 432], missions='uplink', _serves='wave band 2 on the insertion street, under the sign'),
    dict(id='U3', kind='live', trigger=[349, 3, 457], rects=[326, 442, 348, 462], missions='uplink', _serves='relay overpass: its approach (the ground units that follow pilots in)'),
    dict(id='U4', kind='burst', trigger=[336, 1, 481], disc=[334, 483, 10], missions='uplink', _serves='relay overpass: its north drone post'),
    dict(id='U5', kind='drop', trigger=[459, 16, 286], rects=[444, 278, 460, 298], missions='uplink', _serves='relay megablocks: its east drone post, and wave 4 on the splicer'),
    dict(id='U6', kind='live', trigger=[462, 3, 226], rects=[440, 216, 460, 236], missions='uplink', _serves='wave band 4 under the skybridge'),
]
# Their stand-in props as voxel prims (plain kit inks; the tech-artist's UndercityHazardProps dresses them): Slate or Rust only.
HAZARD_PROPS = [
    dict(kind='box', ink='Rust', x=101, y=0, z=430, w=3, h=3, d=3),    # U1 cooking-gas cage, flush on PodTower_A's south face
    dict(kind='box', ink='Slate', x=227, y=13, z=430, w=6, h=6, d=1),  # U2 hanging sign (sodium orange in the view, no brand) ...
    dict(kind='box', ink='Slate', x=229, y=18, z=431, w=2, h=1, d=6),  # ... on its bracket to the corner shop's south face (z 437)
    dict(kind='box', ink='Slate', x=348, y=2, z=456, w=2, h=3, d=2),   # U3 transformer strapped to the east deck pillar's west face
    dict(kind='box', ink='Slate', x=335, y=0, z=480, w=4, h=3, d=8),   # U4 State fuel bowser under the overpass (gunmetal, yellow-black bands)
    dict(kind='box', ink='Slate', x=459, y=12, z=280, w=1, h=8, d=12), # U5 billboard on the megablock's west face (a megacorp panel, no brand)
    dict(kind='box', ink='Slate', x=461, y=0, z=225, w=3, h=3, d=3),   # U6 kerbside transformer kiosk
]
M['prims'] = M['prims'] + HAZARD_PROPS
M['ext'] = dict(hazards=HAZARDS)
# ---- the recolour index (S6 request D): each building gets its own int 1..255 (unique while there are under 255 buildings; neighbours differ), read
# as MapLot.Tint -> UcLot.Tint by the kit view and the shader (a hue and value offset per building).
for i, o in enumerate(lots): o['tint'] = (o.get('_i', i) * 97 + 13) % 255 + 1   # _i: the index before the wide-roof patch
# ---- the cap, by building type (lead 2026-11-23): a stacked composite, or a piece at another scale, is its own type; 8 % per type, and no bare
# base piece (any scale) over 8 % of the buildings at street level. A building is a street-level lot with whatever stands on it.
def uppers_of(o):
    ups = [u for u in lots if u.get('y') and u['x'] >= o['x'] and u['z'] >= o['z'] and u['x'] + u['_w'] <= o['x'] + o['_w'] and u['z'] + u['_d'] <= o['z'] + o['_d'] and u is not o]
    return tuple((u['_p'], u['_pct']) for u in sorted(ups, key=lambda u: u['y']))
types, bare = {}, {}
for o in lots:
    if o.get('y'): continue
    sig = uppers_of(o); key = ('stack', o['_p'], o['_pct'], sig) if sig else ('bare', o['_p'], o['_pct'])
    types[key] = types.get(key, 0) + 1
    if not sig: bare[o['_p']] = bare.get(o['_p'], 0) + 1
nb_total = sum(types.values()); lim = nb_total * 8 // 100
print(f'building types, {nb_total} buildings (a type is capped at 8 % = {lim}); {len(types)} types, {sum(1 for k in types if k[0] == "stack")} of them stacked composites:')
for k, v in sorted(types.items(), key=lambda kv: -kv[1])[:14]: print(f'  {v:3d}  {k[0]} {k[1]} @{k[2]}%' + (' + ' + ', '.join(f'{a_}@{b_}%' for a_, b_ in k[3]) if k[0] == 'stack' else ''))
print('bare base pieces at street level (any scale), at most %d:' % lim, ', '.join(f'{k} {v}' for k, v in sorted(bare.items(), key=lambda kv: -kv[1])[:6]))
for k, v in types.items():
    if v > lim: errors.append(f'type {k} is {v} of {nb_total}, over 8 %')
for k, v in bare.items():
    if v > lim: errors.append(f'bare {k} is {v} of {nb_total}, over 8 %')
# the biggest open square in the slum outside the plazas (the lead: nothing wider than 30 m)
solid_ = np.zeros((L, D), bool)
for o in lots: solid_[o['x']:o['x'] + o['_w'], o['z']:o['z'] + o['_d']] = True
okmask = ~solid_; okmask[KERB:, :] = False; okmask[:16, :] = False
for pz in PLAZAS + LANES + DIAG + PAVE + [dict(x=0, z=zz, w=L, d=20) for zz in EW] + [dict(x=X1R[i], z=a, w=20, d=b - a) for i, (a, b) in enumerate(ROWS)] + [dict(x=X2R[i], z=a, w=20, d=b - a) for i, (a, b) in enumerate(ROWS)] + [y_ for y_ in yards if y_['kind'] == 'street'] + [dict(x=MARKET[0], z=MARKET[1], w=MARKET[2], d=MARKET[3])]: okmask[max(0, pz['x']):pz['x'] + pz['w'], max(0, pz['z']):pz['z'] + pz['d']] = False
sq = np.zeros((L + 1, D + 1), int); big = (0, 0, 0)
for x in range(1, KERB):
    for z in range(1, D):
        if okmask[x, z]:
            sq[x, z] = 1 + min(sq[x - 1, z], sq[x, z - 1], sq[x - 1, z - 1])
            if sq[x, z] > big[0]: big = (int(sq[x, z]), x, z)
print(f'biggest open square in the slum outside the plazas: {big[0]} m (ends at {big[1]},{big[2]}); infill leftover there: {int(LEFT_FREE[big[1]-big[0]:big[1], big[2]-big[0]:big[2]].sum())} of {big[0]**2} cells free')
if errors and not os.environ.get('S6FORCE'): print('\n'.join(errors)); sys.exit(1)
M['lots'] = [{k: v for k, v in o.items() if not k.startswith('_')} for o in lots]
for l_ in M['landmarks']:
    if l_['kind'] == 'terminal': l_['z'] = TERMINAL_Z
M['landmarks'] = [l for l in M['landmarks'] if l['kind'] != 'roofstep'] + STEPS
# GDD-D208 (S1 Liberation, 2026-11-29): the Liberation zone, the market square on the spine in band 2 (25 m round its centre on the street floor), and
# where a Liberation's mechs drop in, 75 m from its edge down the spine street (insertion 60 to 90 m from the edge; lint: HardlightLiberationZoneLintTests)
M['landmarks'] = [l for l in M['landmarks'] if l['kind'] not in ('liberation', 'liberation-insert')] + [dict(kind='liberation', x=160, y=0, z=205, r=25), dict(kind='liberation-insert', x=60, z=205)]
# GDD-D214 (S7 Liberation cameras, 2026-11-30): the zone's three State cameras, one per wave sector, on walls facing the zone, 32 to 48 m from its
# centre and 6.5 to 7.5 m up (the lens), each in sight of the zone's edge and the insertion street (lint: LiberationCameraLintTests)
M['landmarks'] = [l for l in M['landmarks'] if l['kind'] != 'lib-camera'] + [dict(kind='lib-camera', x=204, y=7, z=223), dict(kind='lib-camera', x=138, y=6, z=181), dict(kind='lib-camera', x=185, y=6, z=177)]
# GDD-D213 (S6 First Light tutorial, 2026-11-30): the training spots along the insertion-to-zone street (z 205, open floor from z 190 to 219), in
# beat order: the move mark 25 m out, the riot drones' drop 48 m out, the walker's 56 m out, and the Krew junction box by the zone's near edge, about
# 10 m outside its ring (34.9 m from its centre, so a splice in the box's 7 m reach is never inside the zone; review minor 3), 66 m from the insertion;
# the whole beat path 90 m or less; lint: TutorialMarkLintTests
M['landmarks'] = [l for l in M['landmarks'] if not l['kind'].startswith('tut-')] + [dict(kind='tut-move', x=85, y=0, z=205), dict(kind='tut-drones', x=108, y=0, z=205), dict(kind='tut-walker', x=116, y=0, z=205), dict(kind='tut-box', x=126, y=0, z=211)]

# ---- ADS (Undercity ads takeover, slice 2, sub-slice 7a; kr0 2026-12-05 "improve the look of the map and placements of ads"): the hand-placed ad and sign sites, written to ext.ads.
# Placed by street and wall logic (visual plan s3), never by camera view: every wall, corner and sign sits on solid wall with air in front (the wall behind is solid over the whole
# board, the board is at most 70 % of its wall run and keeps a metre of wall past each end and 1.5 m over it, its bottom is 8 to 14 m over the floor in front), every mast stands on open floor on the
# 13 m line (5 m outside the 16 m lane), facing along its street, no two large boards on one street within 60 m, no two sites facing each other within 40 m, every arterial has a site at least every
# 120 m, every plaza has one, each of the 8 X junctions (x 440 and the avenue crossing z 87, 195, 301 and 408) a corner wrap. Nothing sits in the Liberation ring, a relay ring, the
# terminal's 55 m disc or on a vault. HardlightUndercityAdSitesTests checks every rule on the real grid; edit the table by hand and run that test. Fields: id; mount = an ASSET-117
# family and size (wall_v|wall_w|wall_u|wall_s|roof_w|roof_u|mast_v|mast_s|corner_v|corner_w, sizes in UndercityAdSites) or sign; x, y, z in metres, y = the board's bottom (a
# mast: the floor); dir = the wall's outward normal 0 +x, 1 -x, 2 +z, 3 -z (a corner: 4 +x+z, 5 +x-z, 6 -x+z, 7 -x-z: the way the building's corner points); for a wall or sign x and z are
# the board's middle along the wall and the wall's plane (the axis across the normal), for a corner the building's outer edge, for a mast the footing cell (a mast faces ALONG its street,
# footing on the 13 m line: 3 m past the kerb, 5 m outside the lane); y of a wall or corner = the bottom, which is 8 to 14 m OVER THE FLOOR IN FRONT of it (not over grid row 0: the podium floor is 21);
# an END WALL (id ending e) is a large board centred on a street that runs into a wall, facing back along it (z 195, 301, 408 into the podium's west wall at x 515); street = the street
# it serves (z87, z195, z301, z408, x440, avenue, or the plazas market, podium and the Market Cut, cut); fac = state or corp (a State board never takes cyan or Krew pink,
# a corp one never the State's red; the palette is the view's); word = a wayfinding sign's English word (UndercityPlan.Font, content/text/_proposed/2026-12-06-undercity-wayfinding-words.json).
# The rows below are the hand table of slice 2 plus the groups, blades, poles, corner wraps and neon of slices 3b-2 and 3c (kr0 2026-12-07 "place them so it looks good like in the neon bundle demo
# scenes"; the demo reads as crowded because of blade stacks, mixed facade clusters, poles and a low neon band, not because of more boards). They were authored ONCE with tools/maps/undercity_ads_gen.py
# (an authoring aid outside this pipeline: it reads the wall table undercity_ad_walls.json, written from the real voxels by the explicit scan HardlightUndercityAdWallScan) and are now plain hand-editable
# rows; the compose script imports no generator. A group is a run of rows sharing `group` (gi = the box's index, the anchor first; dp = a board's depth off its wall in decimetres; lift = a pole board's
# metres above a mast's 6 m). A `blade` is perpendicular to its facade, 3 m out over the pavement with a picture on both faces (x, z the point on the wall, dir the wall's outward normal; 9 m up where its reach
# stays outside every lane, 11 m where it reaches over one); `blade_n` is a 1.5 m neon blade; `neon` a flush shopfront band 3 to 7 m up; `wall_t` 8 x 16 and `wall_p` 3 x 3 boards. Street classes: canyon (x440
# z 117 to 301, z195 x 185 to 440), lit (z301, z408, the avenue and the rest), calm (z87, the plazas, the deck: no groups). HardlightUndercityAdSitesTests checks every rule on the real grid.
ADS = [
    dict(id='av-1w', mount='wall_u', x=302, y=11, z=45, dir=0, street='avenue'),
    dict(id='av-2w', mount='wall_w', x=389, y=11, z=123, dir=1, street='avenue'),
    dict(id='av-4c', mount='corner_w', x=302, y=11, z=195, dir=4, street='avenue'),
    dict(id='av-5w', mount='wall_u', x=388, y=9, z=267, dir=1, street='avenue'),
    dict(id='av-6c', mount='corner_w', x=306, y=11, z=321, dir=5, street='avenue'),
    dict(id='av-7w', mount='wall_w', x=306, y=12, z=346, dir=0, street='avenue'),
    dict(id='av-8c', mount='corner_w', x=306, y=11, z=408, dir=4, street='avenue'),
    dict(id='av-9w', mount='wall_u', x=389, y=11, z=439, dir=1, street='avenue'),
    dict(id='av-10w', mount='wall_w', x=302, y=11, z=503, dir=0, street='avenue'),
    dict(id='x4-1w', mount='wall_u', x=438, y=11, z=76, dir=0, street='x440'),
    dict(id='x4-2c', mount='corner_w', x=428, y=11, z=108, dir=7, street='x440'),
    dict(id='x4-3w', mount='wall_w', x=439, y=11, z=180, dir=0, street='x440'),
    dict(id='x4-4c', mount='corner_v', x=473, y=15, z=223, dir=6, street='x440'),
    dict(id='x4-5c', mount='corner_w', x=460, y=11, z=301, dir=6, street='x440'),
    dict(id='x4-6m', mount='mast_v', x=436, y=1, z=354, dir=3, street='x440'),
    dict(id='x4-7c', mount='corner_v', x=461, y=15, z=436, dir=6, street='x440'),
    dict(id='x4-8w', mount='wall_s', x=436, y=11, z=441, dir=0, street='x440'),
    dict(id='z87-1w', mount='wall_w', x=37, y=17, z=78, dir=2, street='z87'),
    dict(id='z87-2m', mount='mast_s', x=101, y=1, z=83, dir=1, street='z87'),
    dict(id='z87-3w', mount='wall_s', x=172, y=9, z=107, dir=3, street='z87'),
    dict(id='z87-4m', mount='mast_v', x=238, y=1, z=83, dir=1, street='z87'),
    dict(id='z87-5w', mount='wall_w', x=294, y=11, z=87, dir=2, street='z87'),
    dict(id='z87-6c', mount='corner_w', x=302, y=11, z=87, dir=4, street='z87'),
    dict(id='z87-7m', mount='mast_v', x=414, y=1, z=110, dir=1, street='z87'),
    dict(id='z87-8w', mount='wall_v', x=426, y=11, z=87, dir=2, street='z87'),
    dict(id='z87-9w', mount='wall_u', x=489, y=9, z=107, dir=3, street='z87'),
    dict(id='z195-1w', mount='wall_v', x=22, y=15, z=188, dir=2, street='z195'),
    dict(id='z195-3w', mount='wall_w', x=164, y=19, z=179, dir=2, street='z195'),
    dict(id='z195-4w', mount='wall_s', x=228, y=14, z=221, dir=3, street='z195'),
    dict(id='z195-5w', mount='wall_w', x=297, y=11, z=195, dir=2, street='z195'),
    dict(id='z195-6w', mount='wall_w', x=397, y=9, z=221, dir=3, street='z195'),
    dict(id='z195-7m', mount='mast_v', x=495, y=1, z=218, dir=1, street='z195'),
    dict(id='z195-8e', mount='wall_u', x=515, y=11, z=205, dir=1, street='z195'),
    dict(id='z301-1w', mount='wall_w', x=45, y=19, z=298, dir=2, street='z301'),
    dict(id='z301-2m', mount='mast_v', x=102, y=1, z=297, dir=1, street='z301'),
    dict(id='z301-3w', mount='blade', x=160, y=10, z=322, dir=3, street='z301'),
    dict(id='z301-4m', mount='mast_s', x=215, y=1, z=324, dir=1, street='z301'),
    dict(id='z301-6m', mount='mast_s', x=302, y=1, z=297, dir=1, street='z301'),
    dict(id='z301-7w', mount='wall_w', x=400, y=11, z=296, dir=2, street='z301'),
    dict(id='z301-8e', mount='wall_u', x=515, y=11, z=311, dir=1, street='z301'),
    dict(id='z408-1w', mount='wall_w', x=56, y=17, z=436, dir=3, street='z408'),
    dict(id='z408-2w', mount='wall_v', x=171, y=19, z=435, dir=3, street='z408'),
    dict(id='z408-3w', mount='wall_s', x=277, y=11, z=403, dir=2, street='z408'),   # kr0 2026-12-09: 3 m west with roof route 1's arch tower (wide first roofs)
    dict(id='z408-5m', mount='mast_s', x=458, y=1, z=404, dir=1, street='z408'),
    dict(id='z408-6e', mount='wall_u', x=515, y=11, z=418, dir=1, street='z408'),
    dict(id='mkt-1w', mount='wall_v', x=167, y=21, z=231, dir=3, street='market'),
    dict(id='pod-1w', mount='wall_u', x=515, y=11, z=168, dir=1, street='podium'),
    dict(id='pod-2w', mount='wall_w', x=505, y=9, z=177, dir=3, street='podium'),
    dict(id='cut-1w', mount='wall_s', x=82, y=17, z=248, dir=0, street='cut'),
    dict(id='cut-2w', mount='wall_s', x=108, y=11, z=294, dir=1, street='cut'),
    dict(id='g-x440-0-133-1', mount='blade', x=430, y=10, z=133, dir=0, street='x440', group='g-x440-0-133', gi=0),
    dict(id='g-x440-0-133-2', mount='blade', x=430, y=19, z=133, dir=0, street='x440', group='g-x440-0-133', gi=1),
    dict(id='g-x440-0-133-3', mount='blade', x=430, y=28, z=133, dir=0, street='x440', group='g-x440-0-133', gi=2),
    dict(id='g-x440-0-175-1', mount='blade', x=439, y=10, z=175, dir=0, street='x440', group='g-x440-0-175', gi=0),
    dict(id='g-x440-0-175-2', mount='blade', x=439, y=19, z=175, dir=0, street='x440', group='g-x440-0-175', gi=1),
    dict(id='g-x440-0-175-3', mount='blade', x=439, y=28, z=175, dir=0, street='x440', group='g-x440-0-175', gi=2),
    dict(id='g-x440-0-279-1', mount='blade', x=418, y=10, z=279, dir=0, street='x440', group='g-x440-0-279', gi=0),
    dict(id='g-x440-0-279-2', mount='blade', x=418, y=19, z=279, dir=0, street='x440', group='g-x440-0-279', gi=1),
    dict(id='g-x440-0-279-3', mount='blade', x=418, y=28, z=279, dir=0, street='x440', group='g-x440-0-279', gi=2),
    dict(id='g-x440-1-117-1', mount='wall_v', x=460, y=10, z=117, dir=1, street='x440', group='g-x440-1-117', gi=0),
    dict(id='g-x440-1-117-2', mount='wall_v', x=460, y=19, z=117, dir=1, street='x440', group='g-x440-1-117', gi=1),
    dict(id='g-z195-2-218-1', mount='blade', x=218, y=10, z=183, dir=2, street='z195', group='g-z195-2-218', gi=0),
    dict(id='g-z195-2-218-2', mount='blade', x=218, y=19, z=183, dir=2, street='z195', group='g-z195-2-218', gi=1),
    dict(id='g-z195-2-402-1', mount='blade', x=402, y=10, z=184, dir=2, street='z195', group='g-z195-2-402', gi=0),
    dict(id='g-z195-2-402-2', mount='blade', x=402, y=19, z=184, dir=2, street='z195', group='g-z195-2-402', gi=1),
    dict(id='g-z195-2-402-3', mount='blade', x=402, y=28, z=184, dir=2, street='z195', group='g-z195-2-402', gi=2),
    dict(id='g-z301-2-167-1', mount='blade', x=167, y=10, z=278, dir=2, street='z301', group='g-z301-2-167', gi=0),
    dict(id='g-z301-2-167-2', mount='blade', x=167, y=19, z=278, dir=2, street='z301', group='g-z301-2-167', gi=1),
    dict(id='g-z301-2-392-1', mount='blade', x=392, y=10, z=296, dir=2, street='z301', group='g-z301-2-392', gi=0),
    dict(id='g-z301-2-392-2', mount='blade', x=392, y=19, z=296, dir=2, street='z301', group='g-z301-2-392', gi=1),
    dict(id='g-z301-3-155-1', mount='wall_p', x=155, y=10, z=322, dir=3, street='z301', group='g-z301-3-155', gi=0),
    dict(id='g-z301-3-155-2', mount='wall_p', x=155, y=14, z=322, dir=3, street='z301', group='g-z301-3-155', gi=1),
    dict(id='g-z301-3-155-3', mount='wall_p', x=155, y=18, z=322, dir=3, street='z301', group='g-z301-3-155', gi=2),
    dict(id='g-z301-3-293-1', mount='wall_w', x=291, y=9, z=321, dir=3, street='z301', group='g-z301-3-293', gi=0),
    dict(id='g-z301-3-293-2', mount='wall_p', x=297, y=9, z=321, dir=3, street='z301', group='g-z301-3-293', gi=1, dp=10),
    dict(id='g-z301-3-293-3', mount='wall_p', x=289, y=14, z=321, dir=3, street='z301', group='g-z301-3-293', gi=2, dp=5),
    dict(id='g-z301-3-293-4', mount='wall_p', x=294, y=14, z=321, dir=3, street='z301', group='g-z301-3-293', gi=3),
    dict(id='g-z301-3-495-1', mount='wall_v', x=495, y=10, z=321, dir=3, street='z301', group='g-z301-3-495', gi=0),
    dict(id='g-z301-3-495-2', mount='wall_v', x=495, y=19, z=321, dir=3, street='z301', group='g-z301-3-495', gi=1),
    dict(id='g-z301-3-495-3', mount='wall_v', x=495, y=28, z=321, dir=3, street='z301', group='g-z301-3-495', gi=2),
    dict(id='g-z301-3-495-4', mount='wall_v', x=495, y=37, z=321, dir=3, street='z301', group='g-z301-3-495', gi=3),
    dict(id='g-z408-2-78-1', mount='blade', x=78, y=10, z=400, dir=2, street='z408', group='g-z408-2-78', gi=0),
    dict(id='g-z408-2-78-2', mount='blade', x=78, y=19, z=400, dir=2, street='z408', group='g-z408-2-78', gi=1),
    dict(id='g-z408-2-263-1', mount='blade', x=260, y=10, z=403, dir=2, street='z408', group='g-z408-2-263', gi=0),
    dict(id='g-z408-2-263-2', mount='blade', x=260, y=19, z=403, dir=2, street='z408', group='g-z408-2-263', gi=1),   # kr0 2026-12-09: both 3 m west with roof route 1's arch tower (wide first roofs)
    dict(id='g-z408-3-393-1', mount='wall_v', x=393, y=10, z=428, dir=3, street='z408', group='g-z408-3-393', gi=0),
    dict(id='g-z408-3-393-2', mount='wall_v', x=393, y=19, z=428, dir=3, street='z408', group='g-z408-3-393', gi=1),
    dict(id='g-z408-3-393-3', mount='wall_v', x=393, y=28, z=428, dir=3, street='z408', group='g-z408-3-393', gi=2),
    dict(id='g-z408-3-393-4', mount='wall_v', x=393, y=37, z=428, dir=3, street='z408', group='g-z408-3-393', gi=3),
    dict(id='g-z408-3-465-1', mount='wall_p', x=465, y=11, z=429, dir=3, street='z408', group='g-z408-3-465', gi=0),
    dict(id='g-z408-3-465-2', mount='wall_p', x=465, y=15, z=429, dir=3, street='z408', group='g-z408-3-465', gi=1),
    dict(id='g-z408-3-465-3', mount='wall_p', x=465, y=19, z=429, dir=3, street='z408', group='g-z408-3-465', gi=2),
    dict(id='g-avenue-1-68-1', mount='blade', x=391, y=10, z=68, dir=1, street='avenue', group='g-avenue-1-68', gi=0),
    dict(id='g-avenue-1-68-2', mount='blade', x=391, y=19, z=68, dir=1, street='avenue', group='g-avenue-1-68', gi=1),
    dict(id='g-avenue-1-68-3', mount='blade', x=391, y=28, z=68, dir=1, street='avenue', group='g-avenue-1-68', gi=2),
    dict(id='g-avenue-1-68-4', mount='blade', x=391, y=37, z=68, dir=1, street='avenue', group='g-avenue-1-68', gi=3),
    dict(id='g-avenue-1-431-1', mount='blade', x=389, y=12, z=431, dir=1, street='avenue', group='g-avenue-1-431', gi=0),
    dict(id='g-avenue-1-431-2', mount='blade', x=389, y=21, z=431, dir=1, street='avenue', group='g-avenue-1-431', gi=1),
    dict(id='g-avenue-1-431-3', mount='blade', x=389, y=30, z=431, dir=1, street='avenue', group='g-avenue-1-431', gi=2),
    dict(id='g-avenue-1-431-4', mount='blade', x=389, y=39, z=431, dir=1, street='avenue', group='g-avenue-1-431', gi=3),
    dict(id='g-x440-0-431-1', mount='blade', x=413, y=10, z=431, dir=0, street='x440', group='g-x440-0-431', gi=0),
    dict(id='g-x440-0-431-2', mount='blade', x=413, y=19, z=431, dir=0, street='x440', group='g-x440-0-431', gi=1),
    dict(id='g-x440-0-431-3', mount='blade', x=413, y=28, z=431, dir=0, street='x440', group='g-x440-0-431', gi=2),
    dict(id='g-x440-0-431-4', mount='blade', x=413, y=37, z=431, dir=0, street='x440', group='g-x440-0-431', gi=3),
    dict(id='g-x440-1-20-1', mount='blade', x=471, y=10, z=20, dir=1, street='x440', group='g-x440-1-20', gi=0),
    dict(id='g-x440-1-20-2', mount='blade', x=471, y=19, z=20, dir=1, street='x440', group='g-x440-1-20', gi=1),
    dict(id='g-x440-1-20-3', mount='blade', x=471, y=28, z=20, dir=1, street='x440', group='g-x440-1-20', gi=2),
    dict(id='g-x440-1-20-4', mount='blade', x=471, y=37, z=20, dir=1, street='x440', group='g-x440-1-20', gi=3),
    dict(id='g-x440-1-324-1', mount='blade', x=491, y=10, z=324, dir=1, street='x440', group='g-x440-1-324', gi=0),
    dict(id='g-x440-1-324-2', mount='blade', x=491, y=19, z=324, dir=1, street='x440', group='g-x440-1-324', gi=1),
    dict(id='g-x440-1-324-3', mount='blade', x=491, y=28, z=324, dir=1, street='x440', group='g-x440-1-324', gi=2),
    dict(id='g-x440-1-324-4', mount='blade', x=491, y=37, z=324, dir=1, street='x440', group='g-x440-1-324', gi=3),
    dict(id='g-x440-1-390-1', mount='blade', x=493, y=10, z=390, dir=1, street='x440', group='g-x440-1-390', gi=0),
    dict(id='g-x440-1-390-2', mount='blade', x=493, y=19, z=390, dir=1, street='x440', group='g-x440-1-390', gi=1),
    dict(id='g-x440-1-390-3', mount='blade', x=493, y=28, z=390, dir=1, street='x440', group='g-x440-1-390', gi=2),
    dict(id='g-x440-1-485-1', mount='blade', x=493, y=10, z=485, dir=1, street='x440', group='g-x440-1-485', gi=0),
    dict(id='g-x440-1-485-2', mount='blade', x=493, y=19, z=485, dir=1, street='x440', group='g-x440-1-485', gi=1),
    dict(id='g-x440-1-485-3', mount='blade', x=493, y=28, z=485, dir=1, street='x440', group='g-x440-1-485', gi=2),
    dict(id='g-z195-2-103-1', mount='blade', x=103, y=10, z=188, dir=2, street='z195', group='g-z195-2-103', gi=0),
    dict(id='g-z195-2-103-2', mount='blade', x=103, y=19, z=188, dir=2, street='z195', group='g-z195-2-103', gi=1),
    dict(id='g-z195-3-20-1', mount='blade', x=20, y=10, z=228, dir=3, street='z195', group='g-z195-3-20', gi=0),
    dict(id='g-z195-3-20-2', mount='blade', x=20, y=19, z=228, dir=3, street='z195', group='g-z195-3-20', gi=1),
    dict(id='g-z195-3-20-3', mount='blade', x=20, y=28, z=228, dir=3, street='z195', group='g-z195-3-20', gi=2),
    dict(id='g-z195-3-20-4', mount='blade', x=20, y=37, z=228, dir=3, street='z195', group='g-z195-3-20', gi=3),
    dict(id='g-pole-z301-0-39-1', mount='mast_v', x=39, y=1, z=324, dir=0, street='z301', group='g-pole-z301-0-39', gi=0),
    dict(id='g-pole-z301-0-39-2', mount='mast_s', x=39, y=1, z=324, dir=0, street='z301', group='g-pole-z301-0-39', gi=1, lift=7),
    dict(id='g-pole-z301-0-39-3', mount='mast_s', x=39, y=1, z=324, dir=0, street='z301', group='g-pole-z301-0-39', gi=2, lift=12),
    dict(id='g-pole-z301-0-39-4', mount='mast_s', x=39, y=1, z=324, dir=0, street='z301', group='g-pole-z301-0-39', gi=3, lift=17),
    dict(id='g-pole-z301-0-39-5', mount='mast_s', x=39, y=1, z=324, dir=0, street='z301', group='g-pole-z301-0-39', gi=4, lift=22),
    dict(id='g-pole-z301-1-239-1', mount='mast_v', x=239, y=1, z=324, dir=1, street='z301', group='g-pole-z301-1-239', gi=0),
    dict(id='g-pole-z301-1-239-2', mount='mast_s', x=239, y=1, z=324, dir=1, street='z301', group='g-pole-z301-1-239', gi=1, lift=7),
    dict(id='g-pole-z301-1-239-3', mount='mast_s', x=239, y=1, z=324, dir=1, street='z301', group='g-pole-z301-1-239', gi=2, lift=12),
    dict(id='g-pole-z301-1-239-4', mount='mast_s', x=239, y=1, z=324, dir=1, street='z301', group='g-pole-z301-1-239', gi=3, lift=17),
    dict(id='g-pole-z301-1-239-5', mount='mast_s', x=239, y=1, z=324, dir=1, street='z301', group='g-pole-z301-1-239', gi=4, lift=22),
    dict(id='g-pole-z301-0-439-1', mount='mast_v', x=439, y=1, z=324, dir=0, street='z301', group='g-pole-z301-0-439', gi=0),
    dict(id='g-pole-z301-0-439-2', mount='mast_s', x=439, y=1, z=324, dir=0, street='z301', group='g-pole-z301-0-439', gi=1, lift=7),
    dict(id='g-pole-z301-0-439-3', mount='mast_s', x=439, y=1, z=324, dir=0, street='z301', group='g-pole-z301-0-439', gi=2, lift=12),
    dict(id='g-pole-z301-0-439-4', mount='mast_s', x=439, y=1, z=324, dir=0, street='z301', group='g-pole-z301-0-439', gi=3, lift=17),
    dict(id='g-pole-z301-0-439-5', mount='mast_s', x=439, y=1, z=324, dir=0, street='z301', group='g-pole-z301-0-439', gi=4, lift=22),
    dict(id='g-pole-z408-0-30-1', mount='mast_v', x=30, y=1, z=431, dir=0, street='z408', group='g-pole-z408-0-30', gi=0),
    dict(id='g-pole-z408-0-30-2', mount='mast_s', x=30, y=1, z=431, dir=0, street='z408', group='g-pole-z408-0-30', gi=1, lift=7),
    dict(id='g-pole-z408-0-30-3', mount='mast_s', x=30, y=1, z=431, dir=0, street='z408', group='g-pole-z408-0-30', gi=2, lift=12),
    dict(id='g-pole-z408-0-30-4', mount='mast_s', x=30, y=1, z=431, dir=0, street='z408', group='g-pole-z408-0-30', gi=3, lift=17),
    dict(id='g-pole-z408-0-30-5', mount='mast_s', x=30, y=1, z=431, dir=0, street='z408', group='g-pole-z408-0-30', gi=4, lift=22),
    dict(id='g-pole-z408-0-234-1', mount='mast_v', x=234, y=1, z=431, dir=0, street='z408', group='g-pole-z408-0-234', gi=0),
    dict(id='g-pole-z408-0-234-2', mount='mast_s', x=234, y=1, z=431, dir=0, street='z408', group='g-pole-z408-0-234', gi=1, lift=7),
    dict(id='g-pole-z408-0-234-3', mount='mast_s', x=234, y=1, z=431, dir=0, street='z408', group='g-pole-z408-0-234', gi=2, lift=12),
    dict(id='g-pole-z408-0-234-4', mount='mast_s', x=234, y=1, z=431, dir=0, street='z408', group='g-pole-z408-0-234', gi=3, lift=17),
    dict(id='g-pole-z408-0-234-5', mount='mast_s', x=234, y=1, z=431, dir=0, street='z408', group='g-pole-z408-0-234', gi=4, lift=22),
    dict(id='g-pole-z408-1-482-1', mount='mast_v', x=482, y=1, z=431, dir=1, street='z408', group='g-pole-z408-1-482', gi=0),
    dict(id='g-pole-z408-1-482-2', mount='mast_s', x=482, y=1, z=431, dir=1, street='z408', group='g-pole-z408-1-482', gi=1, lift=7),
    dict(id='g-pole-z408-1-482-3', mount='mast_s', x=482, y=1, z=431, dir=1, street='z408', group='g-pole-z408-1-482', gi=2, lift=12),
    dict(id='g-pole-z408-1-482-4', mount='mast_s', x=482, y=1, z=431, dir=1, street='z408', group='g-pole-z408-1-482', gi=3, lift=17),
    dict(id='g-pole-z408-1-482-5', mount='mast_s', x=482, y=1, z=431, dir=1, street='z408', group='g-pole-z408-1-482', gi=4, lift=22),
    dict(id='g-pole-avenue-2-30-1', mount='mast_v', x=393, y=1, z=30, dir=2, street='avenue', group='g-pole-avenue-2-30', gi=0),
    dict(id='g-pole-avenue-2-30-2', mount='mast_s', x=393, y=1, z=30, dir=2, street='avenue', group='g-pole-avenue-2-30', gi=1, lift=7),
    dict(id='g-pole-avenue-2-30-3', mount='mast_s', x=393, y=1, z=30, dir=2, street='avenue', group='g-pole-avenue-2-30', gi=2, lift=12),
    dict(id='g-pole-avenue-2-30-4', mount='mast_s', x=393, y=1, z=30, dir=2, street='avenue', group='g-pole-avenue-2-30', gi=3, lift=17),
    dict(id='g-pole-avenue-2-30-5', mount='mast_s', x=393, y=1, z=30, dir=2, street='avenue', group='g-pole-avenue-2-30', gi=4, lift=22),
    dict(id='g-pole-x440-2-138-1', mount='mast_v', x=463, y=1, z=138, dir=2, street='x440', group='g-pole-x440-2-138', gi=0),
    dict(id='g-pole-x440-2-138-2', mount='mast_s', x=463, y=1, z=138, dir=2, street='x440', group='g-pole-x440-2-138', gi=1, lift=7),
    dict(id='g-pole-x440-2-138-3', mount='mast_s', x=463, y=1, z=138, dir=2, street='x440', group='g-pole-x440-2-138', gi=2, lift=12),
    dict(id='g-pole-x440-2-138-4', mount='mast_s', x=463, y=1, z=138, dir=2, street='x440', group='g-pole-x440-2-138', gi=3, lift=17),
    dict(id='g-pole-x440-2-138-5', mount='mast_s', x=463, y=1, z=138, dir=2, street='x440', group='g-pole-x440-2-138', gi=4, lift=22),
    dict(id='g-pole-x440-2-244-1', mount='mast_v', x=463, y=1, z=244, dir=2, street='x440', group='g-pole-x440-2-244', gi=0),
    dict(id='g-pole-x440-2-244-2', mount='mast_s', x=463, y=1, z=244, dir=2, street='x440', group='g-pole-x440-2-244', gi=1, lift=7),
    dict(id='g-pole-x440-2-244-3', mount='mast_s', x=463, y=1, z=244, dir=2, street='x440', group='g-pole-x440-2-244', gi=2, lift=12),
    dict(id='g-pole-x440-2-244-4', mount='mast_s', x=463, y=1, z=244, dir=2, street='x440', group='g-pole-x440-2-244', gi=3, lift=17),
    dict(id='g-pole-x440-2-244-5', mount='mast_s', x=463, y=1, z=244, dir=2, street='x440', group='g-pole-x440-2-244', gi=4, lift=22),
    dict(id='g-pole-z195-0-185-1', mount='mast_v', x=185, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-185', gi=0),
    dict(id='g-pole-z195-0-185-2', mount='mast_s', x=185, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-185', gi=1, lift=7),
    dict(id='g-pole-z195-0-185-3', mount='mast_s', x=185, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-185', gi=2, lift=12),
    dict(id='g-pole-z195-0-185-4', mount='mast_s', x=185, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-185', gi=3, lift=17),
    dict(id='g-pole-z195-0-185-5', mount='mast_s', x=185, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-185', gi=4, lift=22),
    dict(id='g-pole-z195-0-285-1', mount='mast_v', x=285, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-285', gi=0),
    dict(id='g-pole-z195-0-285-2', mount='mast_s', x=285, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-285', gi=1, lift=7),
    dict(id='g-pole-z195-0-285-3', mount='mast_s', x=285, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-285', gi=2, lift=12),
    dict(id='g-pole-z195-0-285-4', mount='mast_s', x=285, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-285', gi=3, lift=17),
    dict(id='g-pole-z195-0-285-5', mount='mast_s', x=285, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-285', gi=4, lift=22),
    dict(id='g-pole-z195-0-399-1', mount='mast_v', x=399, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-399', gi=0),
    dict(id='g-pole-z195-0-399-2', mount='mast_s', x=399, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-399', gi=1, lift=7),
    dict(id='g-pole-z195-0-399-3', mount='mast_s', x=399, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-399', gi=2, lift=12),
    dict(id='g-pole-z195-0-399-4', mount='mast_s', x=399, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-399', gi=3, lift=17),
    dict(id='g-pole-z195-0-399-5', mount='mast_s', x=399, y=1, z=218, dir=0, street='z195', group='g-pole-z195-0-399', gi=4, lift=22),
    dict(id='g-corner-450-205-5', mount='corner_v', x=439, y=9, z=173, dir=5, street='x440'),
    dict(id='g-corner-450-311-5', mount='corner_v', x=418, y=9, z=277, dir=5, street='x440'),
    dict(id='n-x440-0-12', mount='neon', x=424, y=5, z=12, dir=0, street='x440'),
    dict(id='n-x440-0-69', mount='neon', x=438, y=5, z=69, dir=0, street='x440'),
    dict(id='n-x440-0-81', mount='neon', x=438, y=5, z=81, dir=0, street='x440'),
    dict(id='n-x440-0-112', mount='neon', x=413, y=5, z=112, dir=0, street='x440'),
    dict(id='n-x440-0-124', mount='neon', x=440, y=5, z=124, dir=0, street='x440'),
    dict(id='n-x440-0-169', mount='neon', x=410, y=5, z=169, dir=0, street='x440'),
    dict(id='n-x440-0-181', mount='neon', x=439, y=5, z=181, dir=0, street='x440'),
    dict(id='n-x440-0-259', mount='neon', x=429, y=5, z=259, dir=0, street='x440'),
    dict(id='n-x440-0-280', mount='neon', x=418, y=5, z=280, dir=0, street='x440'),
    dict(id='n-x440-0-292', mount='neon', x=438, y=5, z=292, dir=0, street='x440'),
    dict(id='n-x440-0-437', mount='neon', x=436, y=5, z=437, dir=0, street='x440'),
    dict(id='n-x440-1-17', mount='neon', x=471, y=5, z=17, dir=1, street='x440'),
    dict(id='n-x440-1-32', mount='neon', x=472, y=5, z=32, dir=1, street='x440'),
    dict(id='n-x440-1-48', mount='neon', x=472, y=5, z=48, dir=1, street='x440'),
    dict(id='n-x440-1-61', mount='neon', x=472, y=5, z=61, dir=1, street='x440'),
    dict(id='n-x440-1-73', mount='neon', x=472, y=5, z=73, dir=1, street='x440'),
    dict(id='n-x440-1-112', mount='neon', x=460, y=5, z=112, dir=1, street='x440'),
    dict(id='n-x440-1-127', mount='neon', x=461, y=5, z=127, dir=1, street='x440'),
    dict(id='n-x440-1-280', mount='neon', x=460, y=5, z=280, dir=1, street='x440'),
    dict(id='n-x440-1-337', mount='neon', x=491, y=5, z=337, dir=1, street='x440'),
    dict(id='n-x440-1-390', mount='neon', x=493, y=5, z=390, dir=1, street='x440'),
    dict(id='n-x440-1-402', mount='neon', x=460, y=5, z=402, dir=1, street='x440'),
    dict(id='n-x440-1-440', mount='neon', x=493, y=5, z=440, dir=1, street='x440'),
    dict(id='n-x440-1-486', mount='neon', x=493, y=5, z=486, dir=1, street='x440'),
    dict(id='n-x440-1-498', mount='neon', x=460, y=5, z=498, dir=1, street='x440'),
    dict(id='n-avenue-0-10', mount='neon', x=302, y=5, z=10, dir=0, street='avenue'),
    dict(id='n-avenue-0-22', mount='neon', x=302, y=5, z=22, dir=0, street='avenue'),
    dict(id='n-avenue-0-34', mount='neon', x=302, y=5, z=34, dir=0, street='avenue'),
    dict(id='n-avenue-0-46', mount='neon', x=302, y=5, z=46, dir=0, street='avenue'),
    dict(id='n-avenue-0-58', mount='neon', x=302, y=5, z=58, dir=0, street='avenue'),
    dict(id='n-avenue-0-70', mount='neon', x=302, y=5, z=70, dir=0, street='avenue'),
    dict(id='n-avenue-0-134', mount='neon', x=302, y=5, z=134, dir=0, street='avenue'),
    dict(id='n-avenue-0-146', mount='neon', x=302, y=5, z=146, dir=0, street='avenue'),
    dict(id='n-avenue-0-158', mount='neon', x=302, y=5, z=158, dir=0, street='avenue'),
    dict(id='n-avenue-0-170', mount='neon', x=302, y=5, z=170, dir=0, street='avenue'),
    dict(id='n-avenue-0-182', mount='neon', x=302, y=5, z=182, dir=0, street='avenue'),
    dict(id='n-avenue-0-255', mount='neon', x=302, y=5, z=255, dir=0, street='avenue'),
    dict(id='n-avenue-0-324', mount='neon', x=306, y=5, z=324, dir=0, street='avenue'),
    dict(id='n-avenue-0-336', mount='neon', x=306, y=5, z=336, dir=0, street='avenue'),
    dict(id='n-avenue-0-348', mount='neon', x=306, y=7, z=348, dir=0, street='avenue'),
    dict(id='n-avenue-0-393', mount='neon', x=306, y=5, z=393, dir=0, street='avenue'),
    dict(id='n-avenue-0-405', mount='neon', x=306, y=5, z=405, dir=0, street='avenue'),
    dict(id='n-avenue-0-431', mount='neon', x=302, y=5, z=431, dir=0, street='avenue'),
    dict(id='n-avenue-0-443', mount='neon', x=302, y=5, z=443, dir=0, street='avenue'),
    dict(id='n-avenue-0-455', mount='neon', x=302, y=5, z=455, dir=0, street='avenue'),
    dict(id='n-avenue-0-486', mount='neon', x=302, y=5, z=486, dir=0, street='avenue'),
    dict(id='n-avenue-0-498', mount='neon', x=302, y=5, z=498, dir=0, street='avenue'),
    dict(id='n-avenue-1-12', mount='neon', x=390, y=5, z=12, dir=1, street='avenue'),
    dict(id='n-avenue-1-69', mount='neon', x=391, y=5, z=69, dir=1, street='avenue'),
    dict(id='n-avenue-1-113', mount='neon', x=388, y=5, z=113, dir=1, street='avenue'),
    dict(id='n-avenue-1-125', mount='neon', x=389, y=5, z=125, dir=1, street='avenue'),
    dict(id='n-avenue-1-174', mount='neon', x=388, y=5, z=174, dir=1, street='avenue'),
    dict(id='n-avenue-1-186', mount='neon', x=388, y=5, z=186, dir=1, street='avenue'),
    dict(id='n-avenue-1-242', mount='neon', x=388, y=5, z=242, dir=1, street='avenue'),
    dict(id='n-avenue-1-254', mount='neon', x=388, y=5, z=254, dir=1, street='avenue'),
    dict(id='n-avenue-1-266', mount='neon', x=388, y=5, z=266, dir=1, street='avenue'),
    dict(id='n-avenue-1-278', mount='neon', x=388, y=5, z=278, dir=1, street='avenue'),
    dict(id='n-avenue-1-290', mount='neon', x=388, y=5, z=290, dir=1, street='avenue'),
    dict(id='n-avenue-1-432', mount='neon', x=389, y=5, z=432, dir=1, street='avenue'),
    dict(id='n-avenue-1-444', mount='neon', x=389, y=5, z=444, dir=1, street='avenue'),
    dict(id='nb-x440-0-68', mount='blade_n', x=438, y=9, z=68, dir=0, street='x440'),
    dict(id='nb-x440-1-111', mount='blade_n', x=460, y=9, z=111, dir=1, street='x440'),
    dict(id='nb-x440-1-135', mount='blade_n', x=461, y=9, z=135, dir=1, street='x440'),
    dict(id='nb-x440-1-279', mount='blade_n', x=460, y=9, z=279, dir=1, street='x440'),
]

# ---- FACTIONS (slice 3a, kr0 2026-12-07 "keep it mixed and logical"): every ad site takes the faction of the building it hangs on, never of its side of the avenue.
# A building is civic (the State's: kerb lots, the annex, the podium, the census blocks) or commercial (the megacorps': shops, malls, tenements, ad masts). bld names the building; fac is
# 'state' for a civic one and 'corp' for a commercial one, so one building (every wall face and corner of it) wears one faction; two different factions on one wall face (same dir and
# plane) stand 40 m or more apart (HardlightUndercityAdSitesTests). The site's building is found from the point just behind its wall, by the tables below.
KERB_KIND = {0: 'civic', 43: 'civic', 107: 'commercial', 151: 'commercial', 321: 'civic', 364: 'commercial', 428: 'civic', 470: 'civic'}   # the kerb lots by their z0 (KERB_LOTS)
ROW_KIND = {'w0': 'commercial', 'w1': 'commercial', 'w2': 'civic', 'w3': 'commercial', 'w4': 'civic', 'e0': 'commercial', 'e1': 'commercial', 'e2': 'commercial', 'e3': 'civic', 'e4': 'commercial'}   # the megablock rows by street gap, west (x 388..450) and east (x 450..515) of x440
BUILDINGS = []
for kz_, kd_, *_r in KERB_LOTS: BUILDINGS.append(dict(id=f'kerb{kz_}', kind=KERB_KIND[kz_]))
for k_, v_ in ROW_KIND.items(): BUILDINGS.append(dict(id='mega-' + k_, kind=v_))
BUILDINGS += [dict(id='podium', kind='civic'), dict(id='slum', kind='commercial'), dict(id='mast', kind='commercial'), dict(id='deck', kind='civic')]
BKIND = {b['id']: b['kind'] for b in BUILDINGS}
GAPS = [(87, 107), (195, 215), (301, 321), (408, 428)]
def building_of(s):
    if s['mount'] == 'sign' and s['street'] == 'avenue': return 'deck'   # a street plate hangs on the building it is on, but is State street furniture (fac state whatever the building)
    if s['mount'].startswith('mast'): return 'mast'
    if s['id'] in ('pod-1w', 'pod-2w'): return 'podium'   # the podium's own boards
    nx, nz = (1, -1, 0, 0, 1, 1, -1, -1)[s['dir']], (0, 0, 1, -1, 1, -1, 1, -1)[s['dir']]
    px, pz = s['x'] - 2 * nx, s['z'] - 2 * nz   # a wall board's building is two metres behind its plane; a corner's is the opposite quadrant
    if px >= 515: return 'podium'
    if 286 <= px <= 306:
        for kz_, kd_, *_r in KERB_LOTS:
            if kz_ <= pz < kz_ + kd_: return f'kerb{kz_}'
        return 'slum'
    if 388 <= px < 515:
        row = 4 - sum(1 for g0, g1 in GAPS if pz < g0)   # 0 north of z87 .. 4 south of z428 (pz inside a street gap counts with the row north of it)
        return 'mega-' + ('w' if px < 450 else 'e') + str(row)
    return 'slum'
for s in ADS:
    s['bld'] = building_of(s); s['fac'] = 'state' if BKIND[s['bld']] == 'civic' else 'corp'
for gid_ in dict.fromkeys(s['group'] for s in ADS if 'group' in s):   # a group wears one faction, its first box's building
    first_ = next(s for s in ADS if s.get('group') == gid_ and s['gi'] == 0)
    for s in ADS:
        if s.get('group') == gid_: s['bld'] = first_['bld']; s['fac'] = first_['fac']
# two different factions on one wall face stand 40 m or more apart (3a): a neon piece that would sit within 40 m of the other faction on its face is dropped
def _faces(a):
    if a['mount'].startswith('mast') or a['mount'] == 'sign': return []
    if a['dir'] >= 4: return [(0 if a['dir'] in (4, 5) else 1, a['x']), (2 if a['dir'] in (4, 6) else 3, a['z'])]
    return [(a['dir'], a['x'] if a['dir'] < 2 else a['z'])]
def _pt(a): return (a['x'], a['z'])
for n_ in [a for a in ADS if a['mount'] in ('neon', 'blade_n')]:
    for o_ in ADS:
        if o_ is n_ or o_['fac'] == n_['fac'] or not (set(_faces(o_)) & set(_faces(n_))): continue
        if math.hypot(_pt(o_)[0] - _pt(n_)[0], _pt(o_)[1] - _pt(n_)[1]) < 40: ADS.remove(n_); break

# ---- WAYFINDING (slice 3a, kr0 2026-12-07 "wayfinding plates yes: name only real places on the map, with arrows"): every plate names a place that exists on this map and is
# 250 m or less from the plate, and carries an arrow (L, R, U, or a diagonal UL, UR, DL, DR, as the viewer reads the plate: U is straight ahead, through the plate, a diagonal half way between two of them, D back toward him) that points within 30 degrees of it.
# The places are marks the map already has (a landmark, a relay, the podium band): ext.places says which (src). Plates sit at the decision points: the avenue's crossings at z 87, 195, 301 and 408
# (one plate a few metres before each crossing for each way of walking, so the arrow is the turn), and at the megablocks relay on the x440 street (UPLINK, east).
# The Uplink is 250 m or less only from x 422 on, so its plates stand on the x440 street (the avenue's are 320 m away and say nothing of it). A plate under the deck hangs on a pillar's face, a
# street plate on a wall with air in front (the geometry test checks it). A route cue (ext.cues, view-only, a lit strip of chevrons on the floor) leads from the relay east along the z301 street.
import math
RELAY = {r['id']: r for r in M['relays']}; LM = {l['kind']: l for l in M['landmarks'] if l['kind'] in ('liberation', 'terminal')}
PLACES = [dict(id='market', word='MARKET', src='landmark:liberation', x=LM['liberation']['x'], z=LM['liberation']['z']),
          dict(id='podium', word='PODIUM', src='band:podium', x=podX, z=LM['terminal']['z']),
          dict(id='uplink', word='UPLINK', src='landmark:terminal', x=LM['terminal']['x'], z=LM['terminal']['z']),
          dict(id='overpass', word='OVERPASS', src='relay:overpass', x=RELAY['overpass']['x'], z=RELAY['overpass']['z']),
          dict(id='roofs', word='ROOFS', src='relay:slum-roof', x=RELAY['slum-roof']['x'], z=RELAY['slum-roof']['z']),
          dict(id='blocks', word='BLOCKS', src='relay:megablocks', x=RELAY['megablocks']['x'], z=RELAY['megablocks']['z'])]
PL = {p['id']: p for p in PLACES}
WAY_RANGE, WAY_ARC = 250, 30
def arrow_to(s, p):
    nx, nz = (1, -1, 0, 0)[s['dir']], (0, 0, 1, -1)[s['dir']]   # the plate's outward normal; the viewer looks along -n, his right is (-nz, nx) (SignGlyphs.RightOf)
    vx, vz = p['x'] - s['x'], p['z'] - s['z']; d = math.hypot(vx, vz)
    assert d <= WAY_RANGE, (s['id'], p['id'], d)
    h = math.sqrt(0.5)
    def err(ax, az): return math.degrees(math.acos(max(-1.0, min(1.0, (ax * vx + az * vz) / d))))
    ortho = min((err(ax, az), k) for k, (ax, az) in dict(U=(-nx, -nz), R=(-nz, nx), L=(nz, -nx)).items())
    # an orthogonal arrow when it is within 25 degrees of the place, else the diagonal UR, UL, DR or DL (half way between two of them, 45 degrees): every arrow ends up within 22.5 degrees
    diag = min((err((-nx - nz) * h, (-nz + nx) * h), 'UR'), (err((-nx + nz) * h, (-nz - nx) * h), 'UL'), (err((nx - nz) * h, (nz + nx) * h), 'DR'), (err((nx + nz) * h, (nz - nx) * h), 'DL'))
    best = ortho if ortho[0] <= 25 else diag
    assert best[0] <= WAY_ARC, (s['id'], p['id'], best)
    return best[1]
# (z, dir, pillar x, place): the deck's pillars stand every 16 m (a dir 2 face at z = 10 mod 16, a dir 3 face at z = 8 mod 16) on the two rows x 323 and x 351; dir 2 faces +z (read
# walking -z), dir 3 faces -z. Plates stand at least every 48 m and at the crossings (a plate 5 to 30 m before each, for each way of walking).
DECK_PLATES = [(24, 3, 323, 'market'), (72, 3, 351, 'blocks'), (122, 2, 323, 'podium'), (152, 3, 351, 'podium'), (184, 3, 351, 'market'), (234, 2, 323, 'market'), (264, 3, 351, 'overpass'),
               (296, 3, 351, 'blocks'), (330, 2, 323, 'podium'), (362, 2, 323, 'roofs'), (392, 3, 351, 'roofs'), (442, 2, 323, 'blocks'), (472, 3, 351, 'overpass'), (506, 2, 323, 'overpass')]
SIGNS = []
for i_, (z_, d_, x_, pl_) in enumerate(DECK_PLATES, 1):
    assert z_ % 16 == (10 if d_ == 2 else 8), (z_, d_)
    SIGNS.append(dict(id=f'deck-{i_}', mount='sign', x=x_, y=6, z=z_, dir=d_, street='avenue', word=PL[pl_]['word'], place=pl_))
# UPLINK plates on the walls of the z301 street (the block at the megablocks relay's north-east corner), the z195 street and the z408 street, each on a face looking back along the x440 side with
# the Uplink within 250 m (the z408 one stands at x 503: from the x440 junction at z 418 the Uplink is 272 m away)
SIGNS += [dict(id='up-1', mount='sign', x=470, y=5, z=301, dir=2, street='z301', word='UPLINK', place='uplink'),
          dict(id='up-2', mount='sign', x=499, y=5, z=195, dir=2, street='z195', word='UPLINK', place='uplink'),
          dict(id='up-3', mount='sign', x=503, y=4, z=408, dir=2, street='z408', word='UPLINK', place='uplink')]
for s in SIGNS:
    s['bld'] = building_of(s); s['fac'] = 'state'; s['arrow'] = arrow_to(s, PL[s['place']])
ADS += SIGNS
CUES = [dict(id='uplink-east', kind='strip', x=464, y=1, z=311, dir=0, len=44, place='uplink', bld='mega-e2'),   # chevrons in State street paint along the floor of the z301 street from the x440 street east, view-only
        dict(id='uplink-east-195', kind='strip', x=464, y=1, z=205, dir=0, len=44, place='uplink', bld='mega-e1'),
        dict(id='uplink-east-408', kind='strip', x=464, y=1, z=418, dir=0, len=44, place='uplink', bld='mega-e4')]
for c in CUES:
    p = PL[c['place']]; ang = math.degrees(math.acos(((1, -1, 0, 0)[c['dir']] * (p['x'] - c['x']) + (0, 0, 1, -1)[c['dir']] * (p['z'] - c['z'])) / math.hypot(p['x'] - c['x'], p['z'] - c['z']))); assert ang <= 45   # a floor cue cannot turn: it keeps the 45 degree arc
M['ext']['places'] = PLACES
M['ext']['cues'] = CUES
M['ext']['buildings'] = BUILDINGS
M['ext']['ads'] = ADS

# ---- FIELD REPAIR DROIDS (GDD-D278, kr0 2026-12-07; MapDroids): 6 fixed spots in bands 2 to 4, none in band 1 or in the Uplink's 63 m clear disc: 4 repair (green),
# 2 Overclock (orange); 3 broken on the floor, 3 working. Each stands on a street nav node (y the floor cell, as a relay's), 12 m or more from every relay, vault door and
# the terminal, and 40 m or more from the others (HardlightDroidSpotsTests). Three sit 20 to 40 m from a relay (slum roof 22 m, overpass 26 m, megablocks 30 m); the rest
# are off the route: the band 2 slum street (x 229), the band 4 north rows (x 409, z 419) and the band 4 south street (x 479, z 149).
DROIDS = [dict(x=175, y=0, z=401, kind='repair', broken=1, _at='slum-roof relay, 22 m west (band 2)'),
          dict(x=229, y=0, z=299, kind='repair', broken=0, _at='band 2 slum street, off the route'),
          dict(x=329, y=0, z=445, kind='repair', broken=0, _at='overpass relay, 26 m north (band 3)'),
          dict(x=449, y=0, z=271, kind='overclock', broken=0, _at='megablocks relay, 30 m north (band 4)'),
          dict(x=409, y=0, z=419, kind='overclock', broken=1, _at='band 4 north rows, off the route'),
          dict(x=479, y=0, z=149, kind='repair', broken=1, _at='band 4 south street, off the route')]
M['ext']['droids'] = DROIDS

def dump(m):
    out = ['{']
    keys = list(m.keys())
    for i, k in enumerate(keys):
        v = m[k]; comma = ',' if i < len(keys) - 1 else ''
        if isinstance(v, list) and v and isinstance(v[0], dict):
            out.append(f'  "{k}": [')
            out.append(',\n'.join('    ' + json.dumps(e) for e in v))
            out.append('  ]' + comma)
        elif k == 'ext':   # GDD-D206: ext lists one item a line, as foundry.json
            out.append('  "ext": {')
            out.append(',\n'.join(f'    "{n}": [\n' + ',\n'.join('      ' + json.dumps(e) for e in l) + '\n    ]' for n, l in v.items()))
            out.append('  }' + comma)
        else:
            out.append(f'  "{k}": {json.dumps(v)}{comma}')
    out.append('}')
    return '\n'.join(out) + '\n'
OUT = os.environ.get('UC_COMPOSE_OUT', MAP)   # tests/hardlight/undercity-compose-check.mjs writes elsewhere and compares bytes
open(OUT, 'w').write(dump(M))
print(f'{len(M["lots"])} lots, {len(keep)} prims, {len(M["streets"])} street rects -> {OUT}')
