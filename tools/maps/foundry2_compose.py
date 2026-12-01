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
paint('Rail', 347, 40, 1, 72); paint('Rail', 352, 40, 1, 72)      # the rail crossing in the canyon
paint('Ochre', 318, 128, 4, 77); paint('Ochre', 336, 128, 4, 77)  # slag channels on the casting floor
paint('PadPaint', 505, 60, 30, 35)                                # the pickup pad

# ---- filler blocks (warehouses, worker blocks, the scrap yard): x0, z0, x1, z1, height
for (x0, z0, x1, z1, h) in [(105, 100, 230, 125, 16), (10, 140, 90, 165, 14), (20, 350, 90, 405, 20), (100, 350, 150, 405, 20), (20, 420, 150, 465, 24),
                            (170, 425, 250, 465, 18), (270, 425, 385, 465, 22), (455, 22, 520, 52, 16), (455, 100, 545, 130, 18), (545, 22, 590, 60, 14),
                            (105, 22, 360, 52, 16), (455, 150, 530, 180, 18), (160, 130, 225, 180, 20), (160, 200, 225, 275, 24)]:
    B('Slate', x0, 0, z0, x1 - x0, h, z1 - z0)

# ---- rail depot: tank cars on the sidings
for x in (18, 40, 62): B('Rust', x, 0, 108, 17, 4, 8)
B('Stone', 10, 0, 130, 85, 3, 2)                                   # the depot's north kerb wall

# ---- tank farm: two basins (plus-shaped, 54 m), a catwalk deck 9 m up, relay R1 on it
for cx in (55, 120):
    B('Stone', cx - 27, 0, 226, 54, 6, 30); B('Stone', cx - 15, 0, 214, 30, 6, 54)
B('Deck', 55, 8, 238, 65, 1, 6)
for x in (55, 85, 118): B('Slate', x, 0, 240, 2, 8, 2)
B('Rust', 58, 0, 198, 8, 14, 8)                                    # site A's support (the pump house)

# ---- pipe canyon: the 283 m pipe run on trestles, 13 m high; the truck drives under it, you can run on top
B('Rust', 95, 9, 60, 283, 4, 6); B('Rust', 95, 9, 86, 283, 4, 6)
for x in range(100, 372, 20):
    if 340 <= x <= 360: continue                                    # the rail crossing stays open
    B('Slate', x, 0, 60, 3, 9, 6); B('Slate', x, 0, 86, 3, 9, 6)
B('Slate', 195, 0, 60, 4, 16, 6); B('Slate', 195, 0, 86, 4, 16, 6); B('Rust', 195, 14, 60, 4, 2, 32)   # the furnace gate's crane frame (hook at 205, 14, 76)

# ---- blast furnace (steel refinery 117 x 172 m): tower, three stove columns, casting floor, site B's support
B('Rust', 288, 0, 243, 24, 91, 24)
for z in (140, 165, 190): B('Slate', 257, 0, z, 10, 60, 10)
B('Rust', 297, 0, 212, 6, 30, 6)
B('Deck', 275, 8, 225, 8, 1, 8); B('Slate', 275, 0, 225, 2, 8, 2); B('Slate', 281, 0, 231, 2, 8, 2)

# ---- casting hall (warehouse assembly 76 x 134 m): walls, roof, a 24 m lane inside, a door at each end, relay R3 on the floor
B('Slate', 372, 0, 40, 3, 18, 26); B('Slate', 372, 0, 86, 3, 18, 88)           # west wall, door z 66..86
B('Slate', 372, 0, 40, 76, 18, 3); B('Slate', 445, 0, 40, 3, 18, 134)          # south and east walls
B('Slate', 372, 0, 171, 11, 18, 3); B('Slate', 407, 0, 171, 41, 18, 3)         # north wall, door x 383..407
B('Slate', 372, 18, 40, 76, 2, 134)                                            # roof
B('Slate', 381, 0, 92, 2, 8, 30); B('Slate', 381, 0, 138, 2, 8, 30)            # the lane's inner walls, a gap at z 122..138 (spawn door)
B('Slate', 407, 0, 92, 2, 8, 30); B('Slate', 407, 0, 138, 2, 8, 30)
B('Rust', 376, 13, 100, 68, 2, 4)                                              # the ladle crane's beam

# ---- north lane: low walls with gaps, tower 3 beside checkpoint 2
B('Slate', 381, 0, 176, 2, 8, 50); B('Slate', 381, 0, 236, 2, 8, 40)
B('Slate', 409, 0, 176, 2, 8, 40); B('Slate', 409, 0, 322, 2, 8, 4)

# ---- conveyor yard: ore piles, the raised conveyor on three transfer towers, relay R2's deck
B('Ochre', 173, 0, 355, 34, 8, 34); B('Ochre', 180, 8, 362, 20, 6, 20); B('Ochre', 202, 0, 332, 26, 6, 26); B('Ochre', 190, 0, 308, 20, 5, 20)
B('Rust', 205, 20, 368, 87, 2, 5); B('Rust', 288, 20, 345, 5, 2, 28); B('Rust', 288, 20, 343, 52, 2, 5); B('Rust', 333, 20, 312, 5, 2, 36); B('Rust', 333, 20, 310, 44, 2, 5)
for (tx, tz) in ((290, 365), (335, 345), (372, 312)):
    B('Slate', tx - 7, 18, tz - 7, 14, 6, 14)
    for (dx, dz) in ((-7, -7), (4, -7), (-7, 4), (4, 4)): B('Slate', tx + dx, 0, tz + dz, 3, 18, 3)
B('Deck', 266, 8, 355, 10, 1, 10); B('Slate', 266, 0, 355, 2, 8, 2); B('Slate', 274, 0, 363, 2, 8, 2)

# ---- generator hall (132 x 50 m) and the cooling tower (55 x 76 m, 74 m tall); site C's support in the yard between
B('Slate', 395, 0, 420, 132, 30, 50)
B('Deck', 428, 8, 408, 12, 1, 6); B('Slate', 428, 0, 408, 2, 8, 2); B('Slate', 438, 0, 412, 2, 8, 2)
B('Stone', 538, 0, 392, 55, 40, 76); B('Stone', 543, 40, 397, 45, 34, 66)
B('Rust', 457, 0, 383, 6, 28, 6)
for x in range(410, 520, 14): B('Rust', x, 0, 408, 7, 5, 5)                    # transformer cabinets along the hall front

# ---- assembly bay (mega factory at 70%: 62 x 80 x 95 m) beside the apron; the dock yard north of it
B('Slate', 538, 0, 215, 62, 95, 80)
B('Slate', 520, 0, 318, 60, 12, 2); B('Slate', 520, 0, 350, 60, 12, 2)         # dock walls, north and south
B('Slate', 578, 0, 318, 2, 12, 12); B('Slate', 578, 0, 344, 2, 12, 8)          # east wall, a gate z 330..344
B('Slate', 520, 0, 318, 2, 12, 10); B('Slate', 520, 0, 344, 2, 12, 8)          # west wall, a gate z 328..344
B('Deck', 544, 14, 326, 12, 1, 12)
for (x, z) in ((544, 326), (554, 326), (544, 336), (554, 336)): B('Slate', x, 0, z, 2, 14, 2)   # the crane deck over the truck
B('Slate', 410, 0, 326, 50, 8, 2); B('Slate', 490, 0, 326, 48, 8, 2)           # east lane's south wall, the apron gap x 460..490
B('Slate', 410, 0, 354, 50, 8, 2); B('Slate', 490, 0, 354, 48, 8, 2)           # and its north wall

# ---- the apron: clear floor; its edge band: four crane-leg decks at 14 m (the Warden's perches), tank cars on the south siding
for (x, z) in ((431, 211), (519, 211), (431, 299), (519, 299)):
    B('Deck', x - 6, 14, z - 6, 12, 1, 12)
    for (dx, dz) in ((-6, -6), (4, -6), (-6, 4), (4, 4)): B('Slate', x + dx, 0, z + dz, 2, 14, 2)
for x in (440, 465, 490): B('Rust', x, 0, 181, 18, 4, 8)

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
    {"x": 45, "z": 200, "w": 60, "d": 60, "support": [62, 0, 201], "supportMarks": [62, 0, 201], "posts": [50, 0, 205, 100, 0, 210, 75, 0, 255], "entry": [30, 0, 195], "altEntry": [85, 9, 241], "anchored": 0},
    {"x": 270, "z": 185, "w": 60, "d": 60, "support": [300, 0, 215], "supportMarks": [300, 0, 215], "posts": [280, 0, 195, 325, 0, 200, 285, 0, 235], "entry": [262, 0, 180], "altEntry": [279, 9, 229], "anchored": 0},
    {"x": 430, "z": 355, "w": 60, "d": 60, "support": [460, 0, 385], "supportMarks": [460, 0, 385], "posts": [440, 0, 360, 480, 0, 362, 470, 0, 405], "entry": [425, 0, 375], "altEntry": [434, 9, 411], "anchored": 0},
]
doors = [
    {"id": "D1", "pos": [170, 0, 56], "facing": 2, "mouth": [166, 60, 174, 66], "hatchY": 10, "routeM": arc(170, 76)},
    {"id": "D2", "pos": [300, 0, 56], "facing": 2, "mouth": [296, 60, 304, 66], "hatchY": 10, "routeM": arc(300, 76)},
    {"id": "D3", "pos": [260, 0, 97], "facing": 3, "mouth": [256, 92, 264, 98], "hatchY": 10, "routeM": arc(260, 76)},
    {"id": "D4", "pos": [376, 0, 130], "facing": 0, "mouth": [377, 126, 381, 134], "hatchY": 10, "routeM": arc(395, 130)},
    {"id": "D5", "pos": [443, 0, 150], "facing": 1, "mouth": [437, 146, 443, 154], "hatchY": 10, "routeM": arc(395, 150)},
    {"id": "D6", "pos": [370, 0, 230], "facing": 0, "mouth": [371, 226, 377, 234], "hatchY": 10, "routeM": arc(395, 230)},
    {"id": "D7", "pos": [412, 0, 300], "facing": 1, "mouth": [408, 296, 412, 304], "hatchY": 10, "routeM": arc(395, 300)},
    {"id": "D8", "pos": [450, 0, 357], "facing": 3, "mouth": [446, 353, 454, 357], "hatchY": 10, "routeM": arc(450, 340)},
    {"id": "D9", "pos": [510, 0, 357], "facing": 3, "mouth": [506, 353, 514, 357], "hatchY": 10, "routeM": arc(510, 340)},
]
hazards = [
    {"id": "H1", "kind": "pour", "stop": 2, "trigger": [200, 12, 88], "rects": [194, 66, 206, 86], "missions": "convoy"},
    {"id": "H2", "kind": "burst", "stop": 3, "trigger": [320, 3, 70], "disc": [318, 78, 10], "missions": "convoy"},
    {"id": "H3", "kind": "pour", "stop": 3, "trigger": [390, 10, 178], "rects": [386, 176, 404, 190], "missions": "convoy"},
    {"id": "H4", "kind": "live", "stop": 4, "trigger": [395, 5, 262], "rects": [386, 236, 404, 256], "missions": "convoy"},
    {"id": "H5", "kind": "burst", "stop": 9, "trigger": [530, 3, 325], "disc": [530, 334, 12], "missions": "convoy"},
]

spec = {
    "_doc": "Foundry 2 ('The Works'), the grey box of the plan design/plans/2026-12-01-foundry-overhaul.md. Written only by tools/maps/foundry2_compose.py; do not edit by hand.",
    "format": 1, "map": "foundry",   # the Foundry map kind: AuthoredMap.Build reads the Foundry half for it
    "bounds": {"L": L, "D": D, "H": H}, "bands": [115, 230, 380, 480], "insert": {"x": 32, "z": 80},
    "lots": [],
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
