#!/usr/bin/env python3
"""Foundry 2 compose (plan task M1/M2, design/plans/2026-12-01-foundry-overhaul.md).

The only writer of unity/Assets/Hardlight/Resources/Maps/foundry2.json: the grey-box layout "The Works" from the plan's section 3, as box prims
(the Foundry map format's `prims`) plus the ext lists the Foundry loader reads (level, convoy, stops, ambush, sites, hazards, doors). Pack pieces
replace zones one by one later (tasks Z1 to Z8); this file keeps the map playable until then. Integers only, metres, x east, z north, y up from the
street top. Deterministic: the same script writes the same bytes.

    python3 tools/maps/foundry2_compose.py          # writes foundry2.json
    python3 tools/maps/foundry2_compose.py --check  # exits 1 if the file on disk differs
"""
import json, os, sys

OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'unity', 'Assets', 'Hardlight', 'Resources', 'Maps', 'foundry2.json')
L, D, H = 600, 480, 96

prims = []
LOTS = []                                                          # pack lots (shape, x, z, y, rot), appended zone by zone
def B(ink, x, y, z, w, h, d):
    assert w > 0 and h > 0 and d > 0, (ink, x, y, z, w, h, d)
    assert 0 <= x and x + w <= L and 0 <= z and z + d <= D and y + h <= H, ('out of bounds', ink, x, y, z, w, h, d)
    prims.append({"kind": "box", "ink": ink, "x": x, "y": y, "z": z, "w": w, "h": h, "d": d})
def paint(ink, x, z, w, d): B(ink, x, -1, z, w, 1, d)           # the street's own row

# ---- the edge: a 30 m wall all round
B('Slate', 0, 0, 0, L, 30, 4); B('Slate', 0, 0, D - 4, L, 30, 4); B('Slate', 0, 0, 4, 4, 30, D - 8); B('Slate', L - 4, 0, 4, 4, 30, D - 8)

# ---- floor paint: the lanes the truck drives, the apron, the rail
paint('Lane', 60, 66, 335, 20)                                    # canyon lane (z 66..86)
paint('Lane', 383, 76, 24, 264)                                   # hall and north lane (x 383..407)
paint('Lane', 395, 328, 185, 24)                                  # east lane (z 328..352)
paint('Pave', 412, 192, 126, 126)                                 # the assembly apron (the Warden's floor)
paint('Rail', 347, 4, 1, 94); paint('Rail', 352, 4, 1, 94)        # the rails: from the south edge to the refinery's face (z 98), across the canyon
paint('PadPaint', 505, 60, 30, 35)                                # the pickup pad

# ---- filler blocks (warehouses, worker blocks, the scrap yard): x0, z0, x1, z1, height
for (x0, z0, x1, z1, h) in [(105, 100, 160, 125, 36), (160, 100, 230, 125, 48), (10, 140, 90, 165, 14), (20, 350, 90, 405, 20), (100, 350, 150, 405, 20), (20, 420, 150, 465, 24),
                            (170, 425, 250, 465, 18), (270, 425, 385, 465, 22), (468, 22, 520, 52, 16), (468, 100, 545, 130, 18), (545, 22, 590, 60, 14),
                            (105, 22, 170, 52, 34), (170, 22, 250, 52, 46), (250, 22, 340, 52, 38), (468, 150, 530, 180, 18), (160, 130, 225, 180, 20), (180, 200, 225, 275, 24)]:
    B('Slate', x0, 0, z0, x1 - x0, h, z1 - z0)

# ---- rail depot: tank cars on the sidings
for x in (18, 40, 62): B('Rust', x, 0, 108, 17, 4, 8)
B('Stone', 10, 0, 130, 85, 3, 2)                                   # the depot's north kerb wall

# ---- tank farm: the pack's Clarifier (two tanks), a deck 9 m up in its south strip with relay R1 on it
LOTS.append({"shape": "iz/Clarifier_assembly", "x": 6, "z": 225, "y": 0, "rot": 0})           # 152 x 105 m, x 6..158, z 225..330: two 60 m tanks (tops 9 to 14 m) with a 38 m open strip south of them (z 225..263) for site A
B('Deck', 77, 8, 236, 10, 1, 10); B('Slate', 77, 0, 236, 2, 8, 2); B('Slate', 85, 0, 244, 2, 8, 2)   # relay R1's deck at 9 m, in the strip
B('Rust', 58, 0, 198, 8, 14, 8)                                    # site A's support (the pump house)
B('Rust', 84, 0, 205, 4, 42, 4); B('Ochre', 84, 42, 205, 4, 3, 4)   # the flare stack, tip in sodium orange (the west half's marker)

# ---- pipe canyon: the 283 m pipe run on trestles, 13 m high; the truck drives under it, you can run on top
B('Rust', 95, 9, 60, 283, 4, 6); B('Rust', 95, 9, 86, 283, 4, 6)
for x in range(100, 372, 40):
    if 340 <= x <= 360: continue                                    # the rail crossing stays open
    B('Slate', x, 0, 60, 8, 9, 6); B('Slate', x, 0, 86, 8, 9, 6)   # trestles every 40 m, 8 m wide: cover for the lane
B('Slate', 195, 0, 60, 4, 16, 6); B('Slate', 195, 0, 86, 4, 16, 6); B('Rust', 195, 14, 60, 4, 2, 32)   # the furnace gate's crane frame (hook at 205, 14, 76)

# the slot's overhead: five pipe runs over the lane (z 56..96) at 14, 22 and 32 m on 3 m Slate posts outside it, and a Slate gantry at 26 m
for (px, py) in ((120, 14), (150, 22), (225, 32), (280, 22), (322, 14)):
    B('Rust', px, py, 56, 4, 4, 40)
    for pz in (56, 93): B('Slate', px, 0, pz, 3, py, 3)
B('Slate', 256, 26, 56, 6, 2, 40)
for pz in (56, 93):
    B('Slate', 256, 0, pz, 3, 26, 3); B('Slate', 259, 0, pz, 3, 26, 3)

# ---- blast furnace: the pack's Steel refinery (118 x 174 x 93 m) is one lot, x 232..350, z 100..274 (stoves west); site B stands north of it (see sites)
LOTS.append({"shape": "iz/Steel_refinery_assembly", "x": 232, "z": 100, "y": 0, "rot": 0})
B('Rust', 297, 0, 292, 6, 30, 6)                                   # site B's support
B('Deck', 275, 8, 295, 8, 1, 8); B('Slate', 275, 0, 295, 2, 8, 2); B('Slate', 281, 0, 301, 2, 8, 2)

# ---- casting hall (warehouse assembly 76 x 134 m): walls, roof, a 24 m lane inside, a door at each end, relay R3 on the floor
B('Slate', 372, 0, 40, 3, 18, 26); B('Slate', 372, 0, 86, 3, 18, 88)           # west wall, door z 66..86
B('Slate', 372, 0, 40, 76, 18, 3); B('Slate', 445, 0, 40, 3, 18, 134)          # south and east walls
B('Slate', 372, 0, 171, 11, 18, 3); B('Slate', 407, 0, 171, 41, 18, 3)         # north wall, door x 383..407
B('Slate', 372, 18, 40, 76, 2, 134)                                            # roof
B('Slate', 381, 0, 92, 2, 8, 30); B('Slate', 381, 0, 138, 2, 8, 30)            # the lane's inner walls, a gap at z 122..138 (spawn door)
B('Slate', 407, 0, 92, 2, 8, 30); B('Slate', 407, 0, 138, 2, 8, 30)
B('Rust', 376, 13, 100, 68, 2, 4)                                              # the ladle crane's beam

# hall dressing: three ladles and four hooks hang from the roof (none under y 13 over the lane), catwalks at 8 and 13 m along both walls, molten pools in the bays
for (lx, lz) in ((417, 57), (420, 108), (430, 150)):
    B('Rust', lx, 13, lz, 6, 4, 6); B('Slate', lx + 2, 17, lz + 2, 1, 1, 1)
for (hx, hz) in ((386, 55), (402, 115), (392, 128), (400, 160)):
    B('Slate', hx, 14, hz, 2, 4, 2)
for (wx, segs) in ((375, ((44, 62), (94, 124), (138, 168))), (441, ((44, 62), (94, 140), (158, 168)))):
    for (z0, z1) in segs:
        B('Deck', wx, 8, z0, 4, 1, z1 - z0); B('Deck', wx, 13, z0, 4, 1, z1 - z0)
        for pz in range(z0 + 1, z1 - 2, 18):
            B('Slate', wx, 0, pz, 3, 8, 3); B('Slate', wx, 9, pz, 3, 4, 3)
paint('Ochre', 424, 120, 8, 40); paint('Ochre', 376, 94, 4, 30)

# ---- north lane: low walls with gaps, tower 3 beside checkpoint 2
B('Slate', 381, 0, 176, 2, 8, 50); B('Slate', 381, 0, 236, 2, 8, 40)
B('Slate', 409, 0, 176, 2, 8, 40); B('Slate', 409, 0, 322, 2, 8, 4)
B('Slate', 409, 0, 226, 2, 8, 66)                                              # the apron's west wall; gaps z 216..226 and 292..322
B('Slate', 413, 0, 294, 6, 10, 12)                                             # a guard hut behind D7, cover for the boss fight

# ---- conveyor yard: ore piles, the raised conveyor on three transfer towers, relay R2's deck
B('Ochre', 173, 0, 355, 34, 8, 34); B('Ochre', 180, 8, 362, 20, 6, 20); B('Ochre', 202, 0, 332, 26, 6, 26); B('Ochre', 190, 0, 308, 20, 5, 20)
B('Rust', 205, 20, 368, 87, 2, 5); B('Rust', 288, 20, 345, 5, 2, 28); B('Rust', 288, 20, 343, 52, 2, 5); B('Rust', 333, 20, 312, 5, 2, 36); B('Rust', 333, 20, 310, 44, 2, 5)
for (tx, tz) in ((290, 365), (335, 345), (372, 312)):
    B('Slate', tx - 7, 18, tz - 7, 14, 6, 14)
    for (dx, dz) in ((-7, -7), (4, -7), (-7, 4), (4, 4)): B('Slate', tx + dx, 0, tz + dz, 3, 18, 3)
B('Deck', 266, 8, 355, 10, 1, 10); B('Slate', 266, 0, 355, 2, 8, 2); B('Slate', 274, 0, 363, 2, 8, 2)

# ---- generator hall (132 x 50 m) and the cooling tower (55 x 76 m, 74 m tall); site C's support in the yard between
LOTS.append({"shape": "iz/Generator_B_assembly", "x": 395, "z": 420, "y": 0, "rot": 0})        # 133 x 51 x 77 m, x 395..528, z 420..471
B('Deck', 428, 8, 408, 12, 1, 6); B('Slate', 428, 0, 408, 2, 8, 2); B('Slate', 438, 0, 412, 2, 8, 2)
LOTS.append({"shape": "iz/Cooling_tower_assembly", "x": 538, "z": 392, "y": 0, "rot": 0})      # 57 x 76 x 75 m, x 538..595, z 392..468
B('Rust', 457, 0, 383, 6, 28, 6)
for x in range(410, 520, 14): B('Rust', x, 0, 408, 7, 5, 5)                    # transformer cabinets along the hall front

# ---- assembly bay (mega factory at 70%: 62 x 80 x 95 m) beside the apron; the dock yard north of it
LOTS.append({"shape": "iz/Mega_factory_assembly", "x": 538, "z": 215, "y": 0, "rot": 0})      # 62 x 80 x 95 m, x 538..600, z 215..295; its west face is the apron's east wall (63 m from the terminal)
# the bay's apron face: pipe runs and gantries on its outer thirds (the Warden's disc cuts closer in the middle), a lit door frame on the face itself
for (z0, z1) in ((216, 236), (274, 294)):
    for y in (22, 28, 34): B('Rust', 536, y, z0, 2, 2, z1 - z0)                                  # three pipe runs, 2 m proud of the face
for (za, zb) in ((216, 226), (284, 294)):
    B('Slate', 532, 0, za, 4, 40, 2); B('Slate', 532, 0, zb - 2, 4, 40, 2); B('Slate', 532, 38, za, 6, 2, zb - za)   # a gantry: two legs and a 40 m beam
    B('Ochre', 534, 28, (za + zb) // 2 - 1, 2, 10, 2)                                                # its crane hook, lit
B('Ochre', 538, 0, 235, 2, 30, 2); B('Ochre', 538, 0, 273, 2, 30, 2); B('Ochre', 538, 28, 235, 2, 2, 40)   # the door frame, 40 m wide, 30 m tall
B('Rust', 409, 26, 184, 129, 3, 6); B('Rust', 409, 0, 182, 3, 26, 10); B('Rust', 535, 0, 182, 3, 26, 10)   # the bridge crane at 26 m, kept south of the Warden's disc
B('Slate', 520, 0, 318, 60, 12, 2); B('Slate', 520, 0, 350, 60, 12, 2)         # dock walls, north and south
B('Slate', 578, 0, 318, 2, 12, 12); B('Slate', 578, 0, 344, 2, 12, 8)          # east wall, a gate z 330..344
B('Slate', 520, 0, 318, 2, 12, 10); B('Slate', 520, 0, 344, 2, 12, 8)          # west wall, a gate z 328..344
B('Deck', 544, 14, 326, 12, 1, 12)
for (x, z) in ((544, 326), (554, 326), (544, 336), (554, 336)): B('Slate', x, 0, z, 2, 14, 2)   # the crane deck over the truck
B('Slate', 410, 0, 326, 50, 8, 2); B('Slate', 490, 0, 326, 48, 8, 2)           # east lane's south wall, the apron gap x 460..490
B('Slate', 410, 0, 354, 16, 8, 2); B('Slate', 434, 0, 354, 26, 8, 2)           # and its north wall, gaps x 426..434 (D8) and 506..514 (D9)
B('Slate', 490, 0, 354, 16, 8, 2); B('Slate', 514, 0, 354, 24, 8, 2)

# ---- the apron: clear floor; its edge band: four crane-leg decks at 14 m (the Warden's perches), tank cars on the south siding
for (x, z) in ((422, 202), (528, 202), (422, 308), (528, 308)):   # 66 m from the terminal, outside the 63 m disc; 9 m up, in jet reach
    B('Deck', x - 6, 9, z - 6, 12, 1, 12)
    for (dx, dz) in ((-6, -6), (4, -6), (-6, 4), (4, 4)): B('Slate', x + dx, 0, z + dz, 2, 9, 2)
for x in (470, 493, 516): B('Rust', x, 0, 181, 18, 4, 8)

# ---- props: cover along the Convoy lanes every 60 to 80 m, outside the truck's 8 m band (strip 8 to 14 m off the lane's line), clear of plazas, doors and hazards
for (shape, x, z, rot) in [("Barrier_01", 168, 84, 0), ("Barrier_01", 238, 84, 0), ("Barrier_01", 298, 84, 0),          # canyon lane, north side (z 84..86, under the pipe's 9 m)
                           ("Barrier_01", 405, 190, 1), ("Barrels_B_01", 403, 202, 1), ("Lights_C_02", 403, 258, 0),   # north lane, east side (x 403..409)
                           ("Crates_01", 418, 349, 0), ("Barrier_01", 465, 349, 0), ("Crates_01", 495, 349, 0)]:       # east lane, north side (z 348..352)
    LOTS.append({"shape": "iz/" + shape, "x": x, "z": z, "y": 0, "rot": rot})
LOTS.append({"shape": "iz/Crane", "x": 460, "z": 318, "y": 0, "rot": 1})                       # a tower crane on the apron's north edge: boom 12 m up over the apron gap, mast on the wall line, x 460..520, z 318..327; outside the 63 m disc

# ---- skyline: thin gunmetal stacks round the inner edge and on the filler blocks, a Rust or Podium band near the top, more of them north and west
def overlaps(x, y, z, w, h, d):
    for q in prims:
        if q['y'] < 0: continue
        if x < q['x'] + q['w'] and q['x'] < x + w and y < q['y'] + q['h'] and q['y'] < y + h and z < q['z'] + q['d'] and q['z'] < z + d: return True
    for (lx, lz, lw, ld) in ((6, 225, 152, 105), (232, 100, 118, 174), (395, 420, 133, 51), (538, 392, 57, 76), (538, 215, 62, 80)): # the pack lots
        if x < lx + lw and lx < x + w and z < lz + ld and lz < z + d: return True
    cx, cz = max(x, min(475, x + w)), max(z, min(255, z + d))                                  # the Warden's 63 m disc, 4 m margin
    return (cx - 475) ** 2 + (cz - 255) ** 2 < 67 ** 2
STACKS = [(6, 110, 4, 80), (6, 190, 5, 66), (6, 340, 4, 88), (6, 410, 6, 72), (7, 455, 4, 90),                    # west edge
          (30, 470, 5, 84), (95, 470, 4, 70), (160, 470, 6, 90), (258, 470, 4, 76), (388, 470, 5, 82),            # north edge
          (591, 380, 4, 68), (250, 6, 5, 74),                                                                       # east and south edges
          (50, 380, 4, 70), (100, 440, 5, 72), (330, 445, 4, 72), (500, 115, 4, 76)]                              # on filler blocks (base = block top)
base = {(50, 380): 20, (100, 440): 24, (330, 445): 22, (500, 115): 18}
for i, (sx, sz, sw, sh) in enumerate(STACKS):
    y0 = base.get((sx, sz), 0); sh = min(sh, H - y0)
    assert not overlaps(sx, y0, sz, sw, sh, sw), ('stack', sx, sz)
    B('Slate', sx, y0, sz, sw, sh - 8, sw)
    B('Rust' if i % 2 else 'Podium', sx, y0 + sh - 8, sz, sw, 4, sw)
    B('Slate', sx, y0 + sh - 4, sz, sw, 4, sw)

# ---------------------------------------------------------------------------------------------------------------- the ext lists
def arc(x, z):
    """Route metre of a point on the convoy route (corner fillets shorten it by about 10 m each)."""
    if z == 76 and x <= 395: return x - 60
    if x == 395 and z <= 340: return 335 - 10 + (z - 76)
    return 335 + 264 - 20 + (x - 395)

route = [60, 0, 76, 395, 0, 76, 395, 0, 340, 550, 0, 340]
stops = [
    {"kind": "Depot", "name": "depot", "x": 60, "z": 76, "controls": [], "plaza": [48, 56, 96, 96], "posts": []},
    {"kind": "Capture", "name": "weigh-gate", "x": 125, "z": 76, "controls": [150, 76, 12], "plaza": [117, 60, 157, 92], "posts": [135, 0, 70, 120, 0, 82]},
    {"kind": "CraneGate", "name": "furnace gate", "x": 205, "z": 76, "controls": [235, 70, 0], "plaza": [190, 60, 236, 92], "posts": [190, 0, 70, 215, 0, 82]},
    {"kind": "RailCrossing", "name": "rail crossing", "x": 330, "z": 76, "controls": [360, 70, 8], "plaza": [326, 60, 362, 92], "posts": [335, 0, 70, 345, 0, 82]},
    {"kind": "Checkpoint", "name": "checkpoint 2", "x": 395, "z": 300, "controls": [395, 318, 8], "plaza": [375, 288, 415, 312], "posts": [387, 0, 300, 403, 0, 300]},
    # the sim's stop table is ten long (RaidConvoy indexes it): stops 5 and 7 are the two route markers on the last leg, 6 and 8 are rolled past
    # (MissionTune.ConvoySkip, RaceMarkStops), so they stand on the east lane in arc order and carry no work
    {"kind": "PlateStore", "name": "marker 1", "x": 450, "z": 340, "controls": [450, 346, 0], "plaza": [440, 332, 460, 348], "posts": []},
    {"kind": "Refuel", "name": "skipped 1", "x": 480, "z": 340, "controls": [480, 346, 0], "plaza": [470, 332, 490, 348], "posts": []},
    {"kind": "SlagSpill", "name": "marker 2", "x": 510, "z": 340, "controls": [510, 346, 0], "plaza": [500, 332, 520, 348], "posts": []},
    {"kind": "QuayGate", "name": "skipped 2", "x": 530, "z": 340, "controls": [530, 346, 0], "plaza": [524, 332, 536, 348], "posts": []},
    {"kind": "Dock", "name": "dock", "x": 550, "z": 340, "controls": [], "plaza": [520, 322, 576, 350], "posts": []},
]
convoy = {"filletR": 24, "route": route, "branchB": route, "fork": [150, 0, 76], "rejoin": [260, 0, 76],
          "barricade": [395, 0, 172], "barricadeArc": arc(395, 172), "barricadeStop": 3, "train": [350, 0, 76], "valves": [], "craneHook": [205, 14, 76],
          "podPads": [380, 0, 300, 10], "liftPockets": [], "depot": [60, 0, 76], "dock": [550, 0, 340], "pickup": [520, 0, 70],
          "reserve": [20, 60, 50, 92], "sitesWanted": 3, "tries": 3,
          "dockGates": [520, 328, 522, 344, 578, 330, 580, 344], "deckSpot": [550, 14, 332]}
ambush = []
for leg, pts in enumerate([[(160, 70), (160, 82), (270, 70), (270, 82)], [(386, 130), (404, 130), (386, 220), (404, 250)], [(440, 332), (440, 348), (500, 332), (500, 348)]]):
    for i, (x, z) in enumerate(pts):
        ambush.append({"leg": leg, "side": 1 if i % 2 else -1, "x": x, "y": 0, "z": z, "cover": 1})
sites = [
    {"x": 45, "z": 200, "w": 60, "d": 60, "support": [62, 0, 201], "supportMarks": [62, 0, 201], "posts": [50, 0, 205, 100, 0, 210, 75, 0, 252], "entry": [30, 0, 195], "altEntry": [85, 9, 241], "anchored": 0},
    {"x": 270, "z": 265, "w": 60, "d": 60, "support": [300, 0, 295], "supportMarks": [300, 0, 295], "posts": [280, 0, 275, 325, 0, 280, 285, 0, 315], "entry": [262, 0, 260], "altEntry": [279, 9, 299], "anchored": 0},
    {"x": 430, "z": 355, "w": 60, "d": 60, "support": [460, 0, 385], "supportMarks": [460, 0, 385], "posts": [440, 0, 360, 480, 0, 362, 470, 0, 405], "entry": [425, 0, 375], "altEntry": [434, 9, 411], "anchored": 0},
]
doors = [
    {"id": "D1", "pos": [170, 0, 56], "facing": 2, "mouth": [166, 60, 174, 66], "hatchY": 10, "routeM": arc(170, 76)},
    {"id": "D2", "pos": [300, 0, 56], "facing": 2, "mouth": [296, 60, 304, 66], "hatchY": 10, "routeM": arc(300, 76)},
    {"id": "D3", "pos": [244, 0, 97], "facing": 3, "mouth": [240, 92, 248, 98], "hatchY": 10, "routeM": arc(244, 76)},
    {"id": "D4", "pos": [376, 0, 130], "facing": 0, "mouth": [377, 126, 381, 134], "hatchY": 10, "routeM": arc(395, 130)},
    {"id": "D5", "pos": [443, 0, 150], "facing": 1, "mouth": [437, 146, 443, 154], "hatchY": 10, "routeM": arc(395, 150)},
    {"id": "D6", "pos": [370, 0, 230], "facing": 0, "mouth": [371, 226, 377, 234], "hatchY": 10, "routeM": arc(395, 230)},
    {"id": "D7", "pos": [412, 0, 300], "facing": 1, "mouth": [408, 296, 412, 304], "hatchY": 10, "routeM": arc(395, 300)},
    {"id": "D8", "pos": [430, 0, 357], "facing": 3, "mouth": [426, 353, 434, 357], "hatchY": 10, "routeM": arc(430, 340)},
    {"id": "D9", "pos": [510, 0, 357], "facing": 3, "mouth": [506, 353, 514, 357], "hatchY": 10, "routeM": arc(510, 340)},
    {"id": "D10", "pos": [584, 0, 337], "facing": 1, "mouth": [580, 333, 584, 341], "hatchY": 10, "routeM": arc(550, 340)},
]
hazards = [
    {"id": "H1", "kind": "pour", "stop": 2, "trigger": [170, 12, 63], "rects": [164, 62, 176, 72], "missions": "convoy"},
    {"id": "H2", "kind": "burst", "stop": 3, "trigger": [300, 12, 63], "disc": [300, 70, 8], "missions": "convoy"},
    {"id": "H3", "kind": "pour", "stop": 3, "trigger": [382, 10, 130], "rects": [383, 122, 391, 138], "missions": "convoy"},
    {"id": "H4", "kind": "live", "stop": 4, "trigger": [388, 5, 231], "rects": [383, 224, 395, 238], "missions": "convoy"},
    {"id": "H5", "kind": "burst", "stop": 9, "trigger": [510, 10, 355], "disc": [510, 349, 7], "missions": "convoy"},
    {"id": "H6", "kind": "burst", "stop": 5, "trigger": [430, 10, 355], "disc": [430, 349, 7], "missions": "convoy"},
]

spec = {
    "_doc": "Foundry 2 ('The Works'), the grey box of the plan design/plans/2026-12-01-foundry-overhaul.md. Written only by tools/maps/foundry2_compose.py; do not edit by hand.",
    "format": 1, "map": "foundry",   # the Foundry map kind: AuthoredMap.Build reads the Foundry half for it
    "bounds": {"L": L, "D": D, "H": H}, "bands": [115, 230, 380, 480], "insert": {"x": 32, "z": 80},
    "lots": LOTS,
    "landmarks": [{"kind": "extract", "x": 475, "y": 0, "z": 255, "r": 55}],
    "relays": [{"id": "tank-farm-catwalk", "x": 85, "y": 9, "z": 241}, {"id": "tower-deck", "x": 271, "y": 9, "z": 360}, {"id": "casting-hall", "x": 410, "y": 0, "z": 110}],
    "prims": prims,
    "ext": {
        "level": [{"route": [32, 0, 80, 100, 0, 76, 380, 0, 76, 395, 0, 110, 395, 0, 250, 475, 0, 255], "streets": [76, 255, 340], "insertSt": 76, "plazaSt": 255,
                   "stairSt": 0, "rampX": 0, "rampZ": 0, "deckW": 0, "stairTop": [450, 0, 301], "stairFoot": [450, 0, 301]}],
        "convoy": [convoy], "stops": stops, "ambush": ambush, "sites": sites, "hazards": hazards, "doors": doors,
    },
}
text = json.dumps(spec, indent=1) + "\n"
if '--check' in sys.argv:
    cur = open(OUT).read() if os.path.exists(OUT) else ''
    sys.exit(0 if cur == text else 1)
open(OUT, 'w').write(text)
print('foundry2.json:', len(prims), 'prims,', len(text), 'bytes')
