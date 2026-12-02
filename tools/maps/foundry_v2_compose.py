#!/usr/bin/env python3
"""Foundry v2 compose (plan task F1, design/plans/2026-12-01-foundry-overhaul.md section 3.10).

The only writer of unity/Assets/SailOut/Foundry/FoundryV2Layout.json: SailOut's Foundry v2 layout, huge and vertical, with a war works. SailOut world
metres, x east, z north, y up, origin at the south-west corner, map 1200 x 900. Tiers: ground 0, deck 8 (one jet-jump), high deck 16 (ramps and
stairs), sunken pit -15. Decks are rectangles {x0,z0,x1,z1,y} (optional `ang`, degrees about the rect's centre); ramps and stairs are segments
{from:[x,z,y], to:[x,z,y], w}. Pieces name the pack's prefab (`piece`) with a footprint (w along x, d along z before `rot` degrees). Deterministic.

    python3 tools/maps/foundry_v2_compose.py          # writes the layout JSON and the top-down PNG
    python3 tools/maps/foundry_v2_compose.py --check  # validates (bounds, reachability, Warden disc clear, ramp slope <= 30 deg); exit 1 on a problem
"""
import json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, '..', '..')
OUT = os.path.join(ROOT, 'unity', 'Assets', 'SailOut', 'Foundry', 'FoundryV2Layout.json')
PNG = os.path.join(ROOT, 'art', 'hardlight', 'playtest', '2026-12-01-foundry2-greybox', 'v2-topdown.png')
W, D = 1200, 900
WARDEN = {"x": 720, "z": 520, "r": 63}
MAXSLOPE = 30.0

decks, ramps, pieces, zones = [], [], [], {}
def Z(name, x0, z0, x1, z1, note=""): zones[name] = {"rect": [x0, z0, x1, z1], "note": note}
def deck(id, x0, z0, x1, z1, y, zone, ang=0):
    d = {"id": id, "zone": zone, "rect": [x0, z0, x1, z1], "y": y}
    if ang: d["ang"] = ang
    decks.append(d)
def ramp(id, kind, a, b, w, zone):
    ramps.append({"id": id, "kind": kind, "zone": zone, "from": list(a), "to": list(b), "w": w})
IZ = "_IndustrialZone/Meshes/"
PF1 = "Protofactor/Sci Fi/Sci Fi Characters Mega Pack Vol 1/Sci Fi Robots Vol 1/"
PF2 = "Protofactor/Sci Fi/Sci Fi Characters Mega Pack Vol 2/SciFi Robots Pack Vol 2/Quadraped Mech/Prefabs/"
BLD, PRT, GND = IZ + "HERO_Buildings_2K/", IZ + "HERO_Buildings_Parts_2K/", IZ + "HERO_Ground_Assts_2K/"
# real asset path (relative to Assets, in kr0's packs) for every piece name; verified on disk
PATHS = {
    "AssaultMech": PF1 + "Assault Robot/Prefab/AssaultMech.prefab",
    "MechBiped_AllInOne": PF1 + "Mech Biped/Prefabs/AllInOneVersion/MechBiped_AllInOne.prefab",
    "TransportMech": PF1 + "Transport Mech/Prefabs/TransportMech.prefab",
    "QuadrapedMech_Army": PF2 + "QuadrapedMech_Army.prefab",
    "QuadrapedMech_DesertDamo": PF2 + "QuadrapedMech_DesertDamo.prefab",
    "QuadrapedMechAllWeapons_Army": PF2 + "QuadrapedMechAllWeapons_Army.prefab",
    "MissileRackRight_Army": PF2 + "MissileRackRight_Army.prefab",
    "Evaporator_01": GND + "Evaporator_01.fbx", "Evaporator_02": GND + "Evaporator_02.fbx",
    "Generator_A_01": PRT + "Generator_A_01.fbx",
    "Steel_refinery_01-02": PRT + "Steel_refinery_01-02.fbx",
    "Mega_pipes_01-06_assembly": BLD + "Mega_pipes_01-06_assembly.fbx",
    "Lights_C_02": IZ + "Lights_C/Lights_C_02.fbx", "Crates_01": IZ + "Crates/Crates_01.fbx", "Barrels_B_01": IZ + "Barrels_B/Barrels_B_01.fbx",
    "Antenna_": GND + "Antenna_.fbx", "Crane": GND + "Crane.fbx", "Oil_plant": GND + "Oil_plant.fbx", "Ground_04_a": GND + "Ground_04_a.fbx",
    "Mega_pipes_01": PRT + "Mega_pipes_01.fbx",
}
for _n in ("Mega_factory_assembly", "Mega_factory_assembly_02", "Steel_refinery_assembly", "Grain_terminal_assembly", "Generator_B_assembly", "Clarifier_assembly", "Cooling_tower_assembly"):
    PATHS[_n] = BLD + _n + ".fbx"
for _n in ("Steel_refinery_03", "Steel_refinery_04", "Steel_refinery_05", "Steel_refinery_06", "Steel_refinery_07", "Generator_A_03"):
    PATHS[_n] = PRT + _n + ".fbx"
# guessed names -> real piece (Tank_car, Stack_tall and the pipe assemblies have no exact asset in the packs)
RENAME = {"Steel_refinery_01": "Steel_refinery_01-02", "Steel_refinery_02": "Steel_refinery_01-02", "Antenna": "Antenna_",
          "Tank_car": "Evaporator_01", "Stack_tall": "Evaporator_02", "Generator_A_part": "Generator_A_01", "Weapon_rack": "MissileRackRight_Army",
          "ProtoFactor_Quadruped": "QuadrapedMechAllWeapons_Army"}
for _i in range(1, 7): RENAME["Mega_pipes_0%d_assembly" % _i] = "Mega_pipes_01-06_assembly"
def piece(name, x, z, fw, fd, zone, rot=0, y=0, role="", tint=None):
    name = RENAME.get(name, name)
    p = {"piece": name, "path": PATHS[name], "zone": zone, "x": x, "z": z, "y": y, "rot": rot, "fp": [fw, fd]}
    if role: p["role"] = role
    if tint: p["tint"] = tint
    pieces.append(p)

# ---- zones (plan 3.10)
Z("rail_depot", 0, 0, 180, 220, "insertion; tank cars, sidings, lights; ground")
Z("pipe_canyon", 150, 110, 660, 180, "pack buildings both sides, pipe racks; catwalks at 8, crossings at 16, stairs every 120 m")
Z("refinery_quarter", 280, 240, 440, 440, "stove platforms and casting deck at 8, furnace gallery at 16")
Z("war_works", 540, 290, 900, 420, "assembly hall: six-station line of ProtoFactor war machines; gantries at 8 and 16 along both long walls")
Z("wardens_floor", 657, 457, 783, 583, "clear disc r63 at (720,520); finished machines parked round the rim; perch decks at 8, crane walk at 16")
Z("conveyor_bridge", 420, 410, 740, 740, "raised 16 m route from the refinery (440,430) to the reactor (700,700)")
Z("reactor", 900, 600, 1180, 880, "cooling towers, generators; roofs at 8")
Z("tank_farm", 60, 560, 260, 740, "clarifier basins under an 8 m catwalk")
Z("slag_pit", 700, 40, 915, 190, "sunken lower tier at -15 with ramps")
Z("casting_hall", 950, 235, 1140, 355, "enclosed casting and smelting hall east of the slag pit: furnaces, a casting gallery at 8, a crane walk at 16")
Z("skyline", 0, 0, W, D, "landmarks only, the whole rim")

# ---- rail depot (ground): tank cars on sidings, lights
for i, x in enumerate((14, 40, 66, 92)):
    piece("Tank_car", x + 8, 120, 17, 8, "rail_depot", role="tank car")
    piece("Tank_car", x + 8, 140, 17, 8, "rail_depot", role="tank car")
for x, z in ((40, 40), (110, 40), (150, 190), (30, 190)): piece("Lights_C_02", x, z, 3, 3, "rail_depot", role="light")
piece("Crates_01", 120, 200, 8, 8, "rail_depot"); piece("Barrels_B_01", 130, 205, 4, 4, "rail_depot")

# ---- pipe canyon: pack buildings both sides, catwalks at 8 (segments with a stair in each gap), 16 m crossings between them
for i, x in enumerate(range(165, 640, 95)):
    piece("Steel_refinery_03" if i % 2 else "Steel_refinery_01", x + 35, 85, 60, 40, "pipe_canyon", role="canyon building south")
    piece("Steel_refinery_02" if i % 2 else "Steel_refinery_04", x + 35, 205, 60, 40, "pipe_canyon", role="canyon building north")
for x in range(180, 640, 90):
    piece("Mega_pipes_01", x + 20, 145, 40, 8, "pipe_canyon", y=0, role="pipe rack over the lane (y 22)")
for k, (a, b) in enumerate(((160, 264), (280, 384), (400, 504), (520, 624))):
    deck("canyon_south_catwalk_%d" % k, a, 112, b, 118, 8, "pipe_canyon"); deck("canyon_north_catwalk_%d" % k, a, 172, b, 178, 8, "pipe_canyon")
    if k:
        ramp("canyon_south_stair_%d" % k, "stairs", (a - 16, 115, 0), (a, 115, 8), 4, "pipe_canyon")
        ramp("canyon_north_stair_%d" % k, "stairs", (a - 16, 175, 0), (a, 175, 8), 4, "pipe_canyon")
ramp("canyon_south_stair_0", "stairs", (144, 115, 0), (160, 115, 8), 4, "pipe_canyon"); ramp("canyon_north_stair_0", "stairs", (144, 175, 0), (160, 175, 8), 4, "pipe_canyon")
for k, cx in enumerate((316, 456, 596)):
    deck("canyon_crossing_%d" % k, cx, 112, cx + 8, 178, 16, "pipe_canyon")
    ramp("canyon_crossing_stair_s%d" % k, "stairs", (cx - 16, 115, 8), (cx, 115, 16), 4, "pipe_canyon")
    ramp("canyon_crossing_stair_n%d" % k, "stairs", (cx - 16, 175, 8), (cx, 175, 16), 4, "pipe_canyon")

# ---- refinery quarter: stove platform and casting deck at 8, link walkway, furnace gallery at 16
piece("Steel_refinery_assembly", 360, 340, 118, 174, "refinery_quarter", role="refinery hero (stoves west)")
for i in range(3): piece("Steel_refinery_%02d" % (5 + i), 300 + 40 * i, 420, 30, 24, "refinery_quarter")
deck("stove_platform", 290, 250, 350, 310, 8, "refinery_quarter"); deck("stove_casting_link", 350, 270, 360, 290, 8, "refinery_quarter")
deck("casting_deck", 360, 250, 430, 330, 8, "refinery_quarter"); deck("furnace_gallery", 300, 338, 420, 370, 16, "refinery_quarter")
ramp("stove_stair", "stairs", (274, 280, 0), (290, 280, 8), 4, "refinery_quarter")
ramp("casting_stair", "stairs", (446, 290, 0), (430, 290, 8), 4, "refinery_quarter")
ramp("gallery_stair", "stairs", (410, 322, 8), (410, 338, 16), 4, "refinery_quarter")

# ---- war works: hall shell, two long gantries at 8 and 16, six stations along the line (z 355)
piece("Mega_factory_assembly_02", 720, 355, 351, 115, "war_works", role="hall shell, long axis east-west, north face open to the Warden's floor")
for side, (z8a, z8b, z16a, z16b, zst) in {"s": (300, 306, 306, 312, 303), "n": (404, 410, 398, 404, 407)}.items():
    deck("hall_gantry8_" + side, 570, z8a, 870, z8b, 8, "war_works"); deck("hall_gantry16_" + side, 600, z16a, 840, z16b, 16, "war_works")
    zi = 309 if side == "s" else 401
    ramp("hall_stair_w_" + side, "stairs", (554, zst, 0), (570, zst, 8), 4, "war_works"); ramp("hall_stair_e_" + side, "stairs", (886, zst, 0), (870, zst, 8), 4, "war_works")
    ramp("hall_stair16_w_" + side, "stairs", (590, zst, 8), (606, zi, 16), 4, "war_works"); ramp("hall_stair16_e_" + side, "stairs", (850, zst, 8), (834, zi, 16), 4, "war_works")
STATIONS = [
    (595, "1 frame jigs", "AssaultMech", "bare ProtoFactor frames, armour and weapons hidden"),
    (645, "2 armour crane", "MechBiped_AllInOne", "a crane lowering armour plates onto a frame"),
    (695, "3 weapon fitting", "TransportMech", "cannon, missile-rack and gatling prefabs on racks beside half-armed mechs"),
    (745, "4 paint and inspection", "QuadrapedMech_Army", "red light"),
    (795, "5 test bay", "QuadrapedMechAllWeapons_Army", "a finished quadruped under lights"),
    (845, "6 rollout", "QuadrapedMech_DesertDamo", "rows of finished machines rolling out through the north doors"),
]
war_line = []
for x, name, prefab, note in STATIONS:
    war_line.append({"station": name, "x": x, "z": 355, "w": 50, "note": note, "prefab": prefab})
    piece(prefab, x, 355, 14, 14, "war_works", role="station " + name)
piece("Crane", 645, 355, 40, 12, "war_works", y=16, role="overhead crane at station 2")
for x in (595, 695): piece("Weapon_rack", x + 14, 340, 8, 4, "war_works", role="weapon racks")
for x in (745, 795): piece("Lights_C_02", x, 375, 3, 3, "war_works", role="red light")
war_works_hall = {"rect": [544, 297, 896, 413], "line": [570, 355, 870, 355], "doors_north": [[600, 413, 640, 413], [700, 413, 740, 413], [800, 413, 840, 413]],
                  "light": "sodium and red, sparks, State signage from the Neon bundle, no teal"}

# ---- Warden's floor: clear disc, finished machines parked round the rim, perches at 8 outside the disc, a 16 m crane walk
cx, cz = WARDEN["x"], WARDEN["z"]
for a in (0, 20, 90, 160, 180, 200, 270, 340):
    r = 80
    piece("ProtoFactor_Quadruped", round(cx + r * math.cos(math.radians(a))), round(cz + r * math.sin(math.radians(a))), 12, 12, "wardens_floor", rot=a, role="finished machine, Army tint", tint="army")
piece("Crane", 720, 612, 40, 12, "wardens_floor", rot=0, role="rim crane")
piece("Crane", 640, 520, 12, 40, "wardens_floor", rot=0, role="rim crane")
for i, (dx, dz) in enumerate(((-62, -62), (62, -62), (-62, 62), (62, 62))):
    px, pz = cx + dx, cz + dz
    deck("perch_%d" % i, px - 7, pz - 7, px + 7, pz + 7, 8, "wardens_floor")
    ox = -1 if dx < 0 else 1
    ramp("perch_stair_%d" % i, "stairs", (px + ox * 23, pz, 0), (px + ox * 7, pz, 8), 4, "wardens_floor")
deck("crane_walk", 650, 592, 790, 600, 16, "wardens_floor")
ramp("crane_walk_stair", "stairs", (655, 584, 8), (655, 600, 16), 4, "wardens_floor")

# ---- conveyor bridge (oriented rect at 16 m) from (440,430) to (700,700), a ramp at each end
sx, sz, ex, ez = 440, 430, 700, 700
L = math.hypot(ex - sx, ez - sz); ux, uz = (ex - sx) / L, (ez - sz) / L; ang = round(math.degrees(math.atan2(uz, ux)), 2)
mx, mz = (sx + ex) / 2, (sz + ez) / 2
deck("conveyor_bridge", round(mx - L / 2, 1), mz - 5, round(mx + L / 2, 1), mz + 5, 16, "conveyor_bridge", ang=ang)
RL = 30
ramp("conveyor_ramp_refinery", "ramp", (round(sx - RL * ux, 1), round(sz - RL * uz, 1), 0), (sx, sz, 16), 10, "conveyor_bridge")
ramp("conveyor_ramp_reactor", "ramp", (round(ex + RL * ux, 1), round(ez + RL * uz, 1), 0), (ex, ez, 16), 10, "conveyor_bridge")
piece("Grain_terminal_assembly", mx, mz, 285, 86, "conveyor_bridge", rot=ang, role="terminal under the raised route (long axis along the bridge)")

# ---- reactor
piece("Cooling_tower_assembly", 960, 700, 57, 76, "reactor"); piece("Cooling_tower_assembly", 1120, 700, 57, 76, "reactor")
piece("Generator_B_assembly", 1040, 780, 133, 51, "reactor"); piece("Generator_A_part", 1040, 840, 60, 30, "reactor"); piece("Generator_A_part", 940, 840, 60, 30, "reactor")
deck("generator_b_roof", 975, 756, 1105, 804, 8, "reactor"); ramp("generator_b_stair", "stairs", (958, 780, 0), (975, 780, 8), 4, "reactor")
deck("generator_a_roof", 910, 826, 970, 854, 8, "reactor"); ramp("generator_a_stair", "stairs", (894, 840, 0), (910, 840, 8), 4, "reactor")

# ---- tank farm
piece("Clarifier_assembly", 152, 640, 152, 105, "tank_farm", role="two basins"); piece("Oil_plant", 232, 720, 40, 40, "tank_farm")
deck("tank_catwalk", 80, 640, 210, 646, 8, "tank_farm"); ramp("tank_catwalk_stair", "stairs", (60, 643, 0), (80, 643, 8), 4, "tank_farm")

# ---- slag pit: Ground_04_a relief, a floor at -15, ramps down at both ends
piece("Ground_04_a", 807, 115, 215, 145, "slag_pit", y=-15, role="relief ground")
deck("slag_pit_floor", 720, 60, 895, 170, -15, "slag_pit")
ramp("slag_ramp_w", "ramp", (690, 115, 0), (720, 115, -15), 10, "slag_pit"); ramp("slag_ramp_e", "ramp", (925, 115, 0), (895, 115, -15), 10, "slag_pit")

# ---- skyline landmarks round the rim
for i, x in enumerate(range(100, 850, 150)):
    piece("Mega_factory_assembly", x, 862, 62, 80, "skyline", role="skyline"); piece("Mega_pipes_0%d_assembly" % (1 + i % 6), x + 70, 20, 60, 12, "skyline", role="skyline")
for z in (250, 450, 650): piece("Mega_pipes_0%d_assembly" % (1 + z // 200 % 6), 1180, z, 12, 60, "skyline", role="skyline")
for x, z in ((20, 300), (20, 500), (600, 20), (1100, 300), (1170, 550), (400, 880)): piece("Antenna", x, z, 6, 6, "skyline", role="skyline")
for x, z in ((20, 420), (20, 620), (320, 22), (1000, 22), (1170, 150), (1170, 400)): piece("Stack_tall", x, z, 8, 8, "skyline", role="skyline")


# ---- casting and smelting hall (new, fully enclosed): furnaces on the floor, a casting gallery at 8 along the north wall, a crane walk at 16 over the lane
deck("cast_gallery8", 973, 326, 1125, 344, 8, "casting_hall"); deck("cast_crane16", 985, 300, 1105, 312, 16, "casting_hall")
ramp("cast_stair_w", "stairs", (957, 336, 0), (973, 336, 8), 4, "casting_hall")
ramp("cast_stair_e", "stairs", (1115, 310, 0), (1115, 326, 8), 4, "casting_hall")
ramp("cast_stair16", "stairs", (1000, 328, 8), (1000, 312, 16), 4, "casting_hall")
piece("Steel_refinery_07", 1020, 272, 28, 32, "casting_hall", role="furnace block")
piece("Steel_refinery_07", 1075, 272, 28, 32, "casting_hall", role="furnace block")
piece("Generator_A_03", 1125, 270, 22, 37, "casting_hall", role="furnace block")
for x in (975, 1050): piece("Barrels_B_01", x, 292, 4, 4, "casting_hall", role="ladle barrels")
for x in (1090,): piece("Crates_01", x, 296, 4, 4, "casting_hall", role="stores")

# ---- enclosures (kr0 2026-12-01: "completely indoors"). The pack has no modular wall or roof panels (every building is one exterior shell, none hollow), so the
# builder raises the walls and roof from boxes tiled with the pack's own panel textures and dresses them with the pack's props. rect/ang are a deck's convention
# (the rect turned `ang` degrees about its centre); y0 is the wall base, h the wall height, t the wall thickness (inside the rect). A door is {side n|s|e|w,
# from, to (coordinates along that side, in the rect frame), y (sill above y0), h}. Lights are map points inside.
enclosures = []
def enclosure(id, kind, zone, rect, ang, y0, h, t, doors, lights, deck_id=None):
    e = {"id": id, "kind": kind, "zone": zone, "rect": list(rect), "ang": ang, "y0": y0, "h": h, "t": t, "doors": doors, "lights": lights}
    if deck_id: e["deck"] = deck_id
    enclosures.append(e)
def door(side, a, b, h, y=0): return {"side": side, "from": a, "to": b, "y": y, "h": h}
def lamp(x, y, z, rng, inten, col="ffd9a0"): return {"x": round(x, 1), "y": y, "z": round(z, 1), "range": rng, "intensity": inten, "color": col}
# war works assembly hall: walls and roof round the line, the three north doors from the plan plus a west and east cargo door and two south doors
wl = [lamp(x, 31, z, 60, 900) for z in (330, 380) for x in (590, 655, 720, 785, 850)] + [lamp(x, 20, z, 45, 400) for z in (308, 402) for x in (610, 730, 850)]
enclosure("war_works_hall", "hall", "war_works", (544, 297, 896, 413), 0, 0, 38, 1.6,
          [door("n", 600, 640, 16), door("n", 700, 740, 16), door("n", 800, 840, 16), door("w", 335, 375, 14), door("e", 335, 375, 14), door("s", 610, 650, 12), door("s", 790, 830, 12)], wl)
# casting hall
cl = [lamp(x, 30, z, 60, 900) for z in (255, 285, 335) for x in (995, 1045, 1095)] + [lamp(x, 12, 335, 40, 400) for x in (1000, 1050, 1100)] + [lamp(x, 22, 306, 40, 350) for x in (1010, 1060, 1095)]
enclosure("casting_hall", "hall", "casting_hall", (950, 235, 1140, 355), 0, 0, 36, 1.6,
          [door("s", 990, 1030, 16), door("s", 1060, 1100, 14), door("w", 270, 300, 16), door("n", 1000, 1040, 14), door("e", 280, 310, 14)], cl)
# the conveyor gallery: the 16 m bridge from the refinery to the reactor, walled and roofed, open at both ends where the ramps arrive
GAL_T = 0.8
gx0, gx1 = round(mx - L / 2, 1), round(mx + L / 2, 1); half = 5 + GAL_T
gl = []
for i in range(1, int(L // 30) + 1):
    lx = gx0 + i * 30 - 15
    if lx > gx1 - 5: break
    a = math.radians(ang); dx = lx - mx
    gl.append(lamp(mx + dx * math.cos(a), 21.5, mz + dx * math.sin(a), 24, 170, "ffcf90"))
enclosure("conveyor_gallery", "gallery", "conveyor_bridge", (gx0, round(mz - half, 1), gx1, round(mz + half, 1)), ang, 14.8, 8.2, GAL_T,
          [door("w", round(mz - 4.5, 1), round(mz + 4.5, 1), 6, 1.2), door("e", round(mz - 4.5, 1), round(mz + 4.5, 1), 6, 1.2)], gl, "conveyor_bridge")

# ---- Convoy, relays, Sabotage
convoy = {"depot": [90, 0, 145], "route": [[90, 0, 145], [660, 0, 145], [520, 0, 145], [520, 0, 470], [1000, 0, 470]], "dock": [1000, 0, 470],
          "note": "depot east through the canyon to (660,145), then the route doubles to the hall's west side: see legs", "legs": [
              {"from": [90, 145], "to": [660, 145], "name": "canyon"}, {"from": [520, 145], "to": [520, 470], "name": "hall west side"},
              {"from": [520, 470], "to": [1000, 470], "name": "the floor's south rim"}]}
# the plan's route is one polyline: depot, canyon east, north along x 520 to z 470, east to the dock. (660,145) and (520,145) are joined by the canyon lane
convoy["route"] = [[90, 0, 145], [520, 0, 145], [520, 0, 470], [1000, 0, 470]]
convoy["note"] = "depot (90,145) east through the canyon, north along the hall's west side (x 520) to (520,470), east along the floor's south rim to the dock (1000,470)"
relays = [{"id": "tank-farm-catwalk", "x": 120, "y": 8, "z": 643}, {"id": "conveyor-bridge-top", "x": round(mx), "y": 16, "z": round(mz)}, {"id": "war-works-floor", "x": 720, "y": 0, "z": 355}]
sabotage = [{"id": "tank-farm", "x": 120, "y": 0, "z": 720, "r": 20}, {"id": "stove-platform", "x": 320, "y": 8, "z": 280, "r": 20}, {"id": "reactor", "x": 1040, "y": 0, "z": 690, "r": 20}]
spec = {"_doc": "Foundry v2 layout for SailOut (plan section 3.10). Written only by tools/maps/foundry_v2_compose.py; do not edit by hand.", "format": 1,
        "bounds": {"W": W, "D": D}, "units": "metres, x east, z north, y up, origin south-west", "tiers": {"ground": 0, "deck": 8, "high_deck": 16, "pit": -15},
        "zones": zones, "enclosures": enclosures, "decks": decks, "ramps": ramps, "warden": WARDEN, "warWorks": {"hall": war_works_hall, "stations": war_line},
        "convoy": convoy, "insert": {"x": 90, "z": 145}, "relays": relays, "sabotage": sabotage, "pieces": pieces}

# ---------------------------------------------------------------------------------------------------------------------------- check
def corners(x0, z0, x1, z1, ang):
    c = ((x0 + x1) / 2, (z0 + z1) / 2); a = math.radians(ang); out = []
    for (px, pz) in ((x0, z0), (x1, z0), (x1, z1), (x0, z1)):
        dx, dz = px - c[0], pz - c[1]; out.append((c[0] + dx * math.cos(a) - dz * math.sin(a), c[1] + dx * math.sin(a) + dz * math.cos(a)))
    return out
def inside(d, x, z, tol=0.0):
    x0, z0, x1, z1 = d["rect"]; c = ((x0 + x1) / 2, (z0 + z1) / 2); a = -math.radians(d.get("ang", 0)); dx, dz = x - c[0], z - c[1]
    lx, lz = c[0] + dx * math.cos(a) - dz * math.sin(a), c[1] + dx * math.sin(a) + dz * math.cos(a)
    return x0 - tol <= lx <= x1 + tol and z0 - tol <= lz <= z1 + tol
def orect_dist(cxp, czp, rc):
    """Distance from a point to an oriented rect given as (cx, cz, w, d, ang); 0 inside."""
    rx, rz, w, d, ang = rc; a = -math.radians(ang); dx, dz = cxp - rx, czp - rz
    lx, lz = dx * math.cos(a) - dz * math.sin(a), dx * math.sin(a) + dz * math.cos(a)
    return math.hypot(max(abs(lx) - w / 2, 0), max(abs(lz) - d / 2, 0))

# ---------------------------------------------------------------------------------------------------------------------------- enclosure checks
def e_local(e, x, z):
    """Map point -> the enclosure's rect frame (same convention as `inside` for decks)."""
    x0, z0, x1, z1 = e["rect"]; cx, cz = (x0 + x1) / 2, (z0 + z1) / 2; a = -math.radians(e["ang"]); dx, dz = x - cx, z - cz
    return cx + dx * math.cos(a) - dz * math.sin(a), cz + dx * math.sin(a) + dz * math.cos(a)
def e_inner(e, lx, lz, pad=0.0):
    x0, z0, x1, z1 = e["rect"]; t = e["t"] + pad
    return x0 + t <= lx <= x1 - t and z0 + t <= lz <= z1 - t
def e_in_rect(e, lx, lz): x0, z0, x1, z1 = e["rect"]; return x0 <= lx <= x1 and z0 <= lz <= z1
def e_door_at(e, lx, lz, y):
    """The door (if any) whose opening contains local point (lx, lz) at height y, on the side whose wall band the point is in."""
    x0, z0, x1, z1 = e["rect"]; t = e["t"]
    for d in e["doors"]:
        side = d["side"]
        along = lz if side in ("w", "e") else lx
        band = (side == "w" and lx < x0 + t) or (side == "e" and lx > x1 - t) or (side == "s" and lz < z0 + t) or (side == "n" and lz > z1 - t)
        if band and d["from"] - 0.01 <= along <= d["to"] + 0.01 and e["y0"] + d["y"] - 0.01 <= y <= e["y0"] + d["y"] + d["h"] + 0.01: return d
    return None
def check_enclosures(errs):
    byid = {d["id"]: d for d in decks}
    for e in enclosures:
        n = e["id"]; x0, z0, x1, z1 = e["rect"]; top = e["y0"] + e["h"]
        cs = corners(x0, z0, x1, z1, e["ang"])
        for (x, z) in cs:
            if not (0 <= x <= W and 0 <= z <= D): errs.append("enclosure %s corner out of bounds (%.0f,%.0f)" % (n, x, z))
        if e["t"] < 0.5: errs.append("enclosure %s walls thinner than 0.5 m" % n)
        # doors: valid sides and spans, at least two (one on the ground for a hall), a sill and height that fit under the roof
        sides = {"n": (x0, x1), "s": (x0, x1), "w": (z0, z1), "e": (z0, z1)}
        if len(e["doors"]) < 2: errs.append("enclosure %s has fewer than 2 doors" % n)
        for d in e["doors"]:
            lo, hi = sides[d["side"]]
            if not (lo + e["t"] <= d["from"] < d["to"] <= hi - e["t"]): errs.append("enclosure %s door %s %s-%s is off its side" % (n, d["side"], d["from"], d["to"]))
            if d["y"] + d["h"] > e["h"] - 0.9: errs.append("enclosure %s door %s %s-%s reaches the roof" % (n, d["side"], d["from"], d["to"]))
            if e["kind"] == "hall" and d["h"] < 12: errs.append("enclosure %s door %s %s-%s lower than 12 m (a war machine rolls through)" % (n, d["side"], d["from"], d["to"]))
        if e["kind"] == "hall" and not any(d["y"] == 0 and e["y0"] == 0 for d in e["doors"]): errs.append("enclosure %s has no ground door" % n)
        if e["kind"] == "gallery":
            if {d["side"] for d in e["doors"]} != {"w", "e"}: errs.append("enclosure %s needs a door at each end" % n)
            if e.get("deck") not in byid: errs.append("enclosure %s names a deck that does not exist" % n)
        # no door apron blocked: no non-skyline piece within 8 m outside a ground door (door centre, in the rect frame turned back to the map)
        a = math.radians(e["ang"]); cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
        def to_map(lx, lz): dx, dz = lx - cx, lz - cz; return cx + dx * math.cos(a) - dz * math.sin(a), cz + dx * math.sin(a) + dz * math.cos(a)
        for d in e["doors"]:
            if e["y0"] != 0: continue
            mid = (d["from"] + d["to"]) / 2
            if d["side"] == "n": ap = (mid, z1 + 4, d["to"] - d["from"], 8)
            elif d["side"] == "s": ap = (mid, z0 - 4, d["to"] - d["from"], 8)
            elif d["side"] == "e": ap = (x1 + 4, mid, 8, d["to"] - d["from"])
            else: ap = (x0 - 4, mid, 8, d["to"] - d["from"])
            amx, amz = to_map(ap[0], ap[1])
            for p in pieces:
                if p["zone"] == "skyline": continue
                if abs(p["x"] - amx) < (ap[2] + p["fp"][0]) / 2 and abs(p["z"] - amz) < (ap[3] + p["fp"][1]) / 2: errs.append("piece %s at (%s,%s) blocks %s door %s %s-%s" % (p["piece"], p["x"], p["z"], n, d["side"], d["from"], d["to"]))
        # Warden disc stays clear of every wall
        if orect_dist(WARDEN["x"], WARDEN["z"], (cx, cz, x1 - x0, z1 - z0, e["ang"])) < WARDEN["r"] + 5: errs.append("enclosure %s is within 5 m of the Warden disc" % n)
        # decks: each one is wholly inside (clear of the walls) or wholly outside; the gallery's own deck runs through its end doors
        has = set()
        for d in decks:
            if d["id"] == e.get("deck"): continue
            pts = [e_local(e, *c) for c in corners(*d["rect"], d.get("ang", 0))]
            ins = [e_in_rect(e, *q) for q in pts]
            if any(ins):
                if not all(e_inner(e, q[0], q[1], 0.3) for q in pts): errs.append("deck %s pierces the walls of %s" % (d["id"], n))
                elif d["y"] > 0: has.add(d["y"])
                if d["y"] + 6 > top: errs.append("deck %s has under 6 m of headroom in %s" % (d["id"], n))
        if e["kind"] == "hall" and not {8, 16} <= has: errs.append("enclosure %s needs interior decks at 8 and 16 (has %s)" % (n, sorted(has)))
        # flights: both ends inside or both outside, unless the crossing is through a door opening
        for r in ramps:
            ends = [e_local(e, *r["from"][:2]), e_local(e, *r["to"][:2])]
            i0, i1 = e_in_rect(e, *ends[0]), e_in_rect(e, *ends[1])
            if not (i0 or i1): continue
            for k in range(0, 41):
                t = k / 40.0; lx, lz = ends[0][0] + (ends[1][0] - ends[0][0]) * t, ends[0][1] + (ends[1][1] - ends[0][1]) * t; y = r["from"][2] + (r["to"][2] - r["from"][2]) * t
                if e_in_rect(e, lx, lz) and not e_inner(e, lx, lz) and not e_door_at(e, lx, lz, y):
                    if e["kind"] == "gallery" and abs(y - 16) < 0.5: continue          # the ramp's top meets the gallery floor at the end door
                    errs.append("flight %s runs through a wall of %s at (%.0f,%.0f) y %.1f" % (r["id"], n, lx, lz, y)); break
        # lights inside, points not buried in a wall
        for l in e["lights"]:
            q = e_local(e, l["x"], l["z"])
            if not e_inner(e, q[0], q[1]) or not (e["y0"] <= l["y"] <= top): errs.append("light (%s,%s,%s) of %s is not inside it" % (l["x"], l["y"], l["z"], n))
        if len(e["lights"]) < 6: errs.append("enclosure %s has fewer than 6 interior lights" % n)
        for pt in sabotage + relays:
            q = e_local(e, pt["x"], pt["z"])
            if e_in_rect(e, *q) and not e_inner(e, q[0], q[1]): errs.append("point %s sits in a wall of %s" % (pt["id"], n))
        # the Convoy lane never crosses an enclosure
        for i in range(len(convoy["route"]) - 1):
            a0, a1 = convoy["route"][i], convoy["route"][i + 1]
            for k in range(0, 101):
                t = k / 100.0; q = e_local(e, a0[0] + (a1[0] - a0[0]) * t, a0[2] + (a1[2] - a0[2]) * t)
                if e_in_rect(e, *q): errs.append("the Convoy lane runs through enclosure %s" % n); break
    for i, a in enumerate(enclosures):
        for b in enclosures[i + 1:]:
            pa = corners(*a["rect"], a["ang"]); pb = [e_local(a, *c) for c in corners(*b["rect"], b["ang"])]
            if any(e_in_rect(a, *q) for q in pb): errs.append("enclosures %s and %s overlap" % (a["id"], b["id"]))
    # an indoor route: the gallery is 300 m or more under a roof and both its ramps start on the ground
    for e in enclosures:
        if e["kind"] == "gallery":
            run = e["rect"][2] - e["rect"][0]
            if run < 300: errs.append("gallery %s is only %.0f m long" % (e["id"], run))
            for r in ramps:
                if r["id"].startswith("conveyor_ramp") and min(r["from"][2], r["to"][2]) != 0: errs.append("%s does not start on the ground" % r["id"])
    return len(enclosures)

def check():
    errs = []
    def inb(label, pts):
        for (x, z) in pts:
            if not (0 <= x <= W and 0 <= z <= D): errs.append("out of bounds: %s at (%.1f,%.1f)" % (label, x, z))
    for d in decks: inb("deck " + d["id"], corners(*d["rect"], d.get("ang", 0)))
    for r in ramps:
        inb("ramp " + r["id"], [r["from"][:2], r["to"][:2]])
        dy = abs(r["to"][2] - r["from"][2]); run = math.hypot(r["to"][0] - r["from"][0], r["to"][1] - r["from"][1])
        sl = math.degrees(math.atan2(dy, run)) if run else 90
        if sl > MAXSLOPE: errs.append("ramp %s slope %.1f deg > %d" % (r["id"], sl, MAXSLOPE))
    for p in pieces:
        fw, fd = p["fp"]; inb("piece %s@%s" % (p["piece"], p["zone"]), corners(p["x"] - fw / 2, p["z"] - fd / 2, p["x"] + fw / 2, p["z"] + fd / 2, p["rot"]) if not p["zone"] == "skyline" else [(p["x"], p["z"])])
    # reachability: a deck is reached when a ramp's high/low end lies on it and the other end is on ground (y 0) or on a reached deck at that height
    reached, grow = set(), True
    def at(x, z, y):
        if y == 0: return None            # ground
        return [d["id"] for d in decks if d["y"] == y and inside(d, x, z, 1.5)]
    while grow:
        grow = False
        for a in decks:                                       # decks of one height that touch or overlap are one walkway
            for b in decks:
                if a["id"] in reached and b["id"] not in reached and a["y"] == b["y"] and a["rect"][0] - .5 <= b["rect"][2] and b["rect"][0] - .5 <= a["rect"][2] and a["rect"][1] - .5 <= b["rect"][3] and b["rect"][1] - .5 <= a["rect"][3] and not a.get("ang") and not b.get("ang"):
                    reached.add(b["id"]); grow = True
        for r in ramps:
            ends = [(r["from"], r["to"]), (r["to"], r["from"])]
            for a, b in ends:
                src = at(a[0], a[1], a[2]); dst = at(b[0], b[1], b[2])
                if a[2] == 0: ok = True                           # a ground end is always standable
                else: ok = any(s in reached for s in src)
                if ok and b[2] != 0:
                    for t in dst:
                        if t not in reached: reached.add(t); grow = True
    for d in decks:
        if d["id"] not in reached: errs.append("deck %s (y %d) is not reachable by a ramp or stair chain from the ground" % (d["id"], d["y"]))
    for r in ramps:
        for end in (r["from"], r["to"]):
            if end[2] != 0 and not at(end[0], end[1], end[2]): errs.append("ramp %s has an end at y %d on no deck" % (r["id"], end[2]))
    # the Warden's disc: nothing standing in it (decks, ramps, pieces); the convoy route may cross the floor
    wx, wz, wr = WARDEN["x"], WARDEN["z"], WARDEN["r"]
    for d in decks:
        if orect_dist(wx, wz, ((d["rect"][0] + d["rect"][2]) / 2, (d["rect"][1] + d["rect"][3]) / 2, d["rect"][2] - d["rect"][0], d["rect"][3] - d["rect"][1], d.get("ang", 0))) < wr:
            if d["y"] > 0 and d["zone"] != "wardens_floor": pass
            errs.append("deck %s touches the Warden disc" % d["id"])
    for r in ramps:
        for t in (i / 20 for i in range(21)):
            x = r["from"][0] + (r["to"][0] - r["from"][0]) * t; z = r["from"][1] + (r["to"][1] - r["from"][1]) * t
            if math.hypot(x - wx, z - wz) < wr: errs.append("ramp %s enters the Warden disc" % r["id"]); break
    for p in pieces:
        if p["zone"] == "skyline": continue
        if orect_dist(wx, wz, (p["x"], p["z"], p["fp"][0], p["fp"][1], p["rot"])) < wr: errs.append("piece %s at (%s,%s) stands in the Warden disc" % (p["piece"], p["x"], p["z"]))
    for pt in sabotage + relays:
        if not (0 <= pt["x"] <= W and 0 <= pt["z"] <= D): errs.append("point %s out of bounds" % pt["id"])
    for (x, _, z) in convoy["route"]:
        if not (0 <= x <= W and 0 <= z <= D): errs.append("convoy point out of bounds")
    nenc = check_enclosures(errs)
    return errs, len(reached)

def png():
    from PIL import Image, ImageDraw
    S = 1.4; H = int(D * S); im = Image.new("RGB", (int(W * S) + 150, H), (22, 24, 28)); dr = ImageDraw.Draw(im)
    P = lambda x, z: (x * S, H - z * S)
    col = {-15: (122, 59, 46), 0: (85, 85, 85), 8: (217, 164, 65), 16: (95, 180, 216)}
    for n, zn in zones.items():
        if n != "skyline":
            x0, z0, x1, z1 = zn["rect"]; dr.rectangle([P(x0, z1), P(x1, z0)], outline=(110, 110, 110)); dr.text((P(x0, z1)[0] + 3, P(x0, z1)[1] + 2), n, fill=(170, 170, 170))
    for p in pieces:
        fw, fd = p["fp"]; poly = [P(*c) for c in corners(p["x"] - fw / 2, p["z"] - fd / 2, p["x"] + fw / 2, p["z"] + fd / 2, p["rot"])]
        dr.polygon(poly, fill=(42, 45, 51) if p["zone"] == "skyline" else (62, 66, 74), outline=(120, 120, 120))
    for d in sorted(decks, key=lambda d: d["y"]): dr.polygon([P(*c) for c in corners(*d["rect"], d.get("ang", 0))], fill=col[d["y"]], outline=(0, 0, 0))
    for r in ramps: dr.line([P(*r["from"][:2]), P(*r["to"][:2])], fill=(235, 235, 235) if r["kind"] == "stairs" else (255, 255, 150), width=3)
    for e in enclosures: dr.polygon([P(*c) for c in corners(*e["rect"], e["ang"])], outline=(255, 140, 60), width=3); dr.text(P(e["rect"][0] + 4, e["rect"][3] - 4), "enclosed: " + e["id"], fill=(255, 170, 90))
    wx, wz, wr = WARDEN["x"], WARDEN["z"], WARDEN["r"]; dr.ellipse([P(wx - wr, wz + wr), P(wx + wr, wz - wr)], fill=(107, 35, 48), outline=(255, 79, 154), width=3); dr.text(P(wx - 15, wz), "Warden", fill=(255, 255, 255))
    for s in war_line: x, y = P(s["x"], s["z"]); dr.rectangle([x - 4, y - 4, x + 4, y + 4], fill=(255, 106, 61))
    rt = [P(p[0], p[2]) for p in convoy["route"]]; dr.line(rt, fill=(127, 224, 127), width=4); dr.ellipse([rt[0][0] - 6, rt[0][1] - 6, rt[0][0] + 6, rt[0][1] + 6], fill=(127, 224, 127)); dr.text((rt[-1][0] - 20, rt[-1][1] - 18), "dock", fill=(127, 224, 127))
    for r in relays: x, y = P(r["x"], r["z"]); dr.polygon([(x, y - 8), (x - 7, y + 6), (x + 7, y + 6)], fill=(255, 255, 255))
    for s in sabotage: dr.ellipse([P(s["x"] - s["r"], s["z"] + s["r"]), P(s["x"] + s["r"], s["z"] - s["r"])], outline=(255, 79, 154), width=3)
    x, y = P(spec["insert"]["x"], spec["insert"]["z"]); dr.text((x + 8, y - 6), "insert", fill=(255, 79, 154))
    lx = int(W * S) + 10
    for i, (c, l) in enumerate(((col[-15], "-15 pit"), (col[8], "8 m deck"), (col[16], "16 m high deck"), ((235, 235, 235), "stairs"), ((255, 255, 150), "ramp"), ((127, 224, 127), "Convoy"), ((255, 255, 255), "relay"), ((255, 79, 154), "sabotage zone"))):
        dr.rectangle([lx, 20 + i * 22, lx + 14, 34 + i * 22], fill=c); dr.text((lx + 20, 21 + i * 22), l, fill=(220, 220, 220))
    dr.text((lx, H - 20), "Foundry v2, 1200 x 900 m", fill=(220, 220, 220))
    os.makedirs(os.path.dirname(PNG), exist_ok=True); im.save(PNG)

if __name__ == "__main__":
    errs, nreach = check()
    if "--check" in sys.argv:
        for e in errs: print("FAIL", e)
        text = json.dumps(spec, indent=1) + "\n"; cur = open(OUT).read() if os.path.exists(OUT) else ""
        if cur != text: print("FAIL layout file on disk differs from the script"); errs.append("stale")
        print("foundry_v2 check: %d decks (%d reached), %d ramps, %d pieces, %d enclosures, %d problems" % (len(decks), nreach, len(ramps), len(pieces), len(enclosures), len(errs)))
        sys.exit(1 if errs else 0)
    if errs:
        for e in errs: print("FAIL", e)
        sys.exit(1)
    os.makedirs(os.path.dirname(OUT), exist_ok=True); open(OUT, "w").write(json.dumps(spec, indent=1) + "\n"); png()
    print("FoundryV2Layout.json:", len(decks), "decks,", len(ramps), "ramps,", len(pieces), "pieces; png", PNG)
