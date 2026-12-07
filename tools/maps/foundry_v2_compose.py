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
WARDEN = {"x": 860, "z": 517, "r": 63}   # kr0 2026-12-06: the floor is inside the proving hall, north of the line hall and east of the conveyor
MAXSLOPE = 30.0

decks, ramps, pieces, zones = [], [], [], {}
def Z(name, x0, z0, x1, z1, note=""): zones[name] = {"rect": [x0, z0, x1, z1], "note": note}
def deck(id, x0, z0, x1, z1, y, zone, ang=0, solid=False):
    d = {"id": id, "zone": zone, "rect": [x0, z0, x1, z1], "y": y}
    if ang: d["ang"] = ang
    if solid: d["solid"] = True   # a steel-clad block from the floor to its top (the Warden's tiers), not a slab on columns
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
for _n in ("Ground_05", "Ground_06", "Ground_02", "Ground_03"): PATHS.setdefault(_n, GND + _n + ".fbx")
for _n in ("Mega_factory_02", "Mega_factory_04", "Mega_factory_05", "Generator_A_02", "Steel_refinery_04", "Pipe_warehouse", "Grain_terminal_01", "Mega_pipes_03", "Mega_pipes_04", "Generator_B_01", "Mega_factory_07"):
    PATHS.setdefault(_n, PRT + _n + ".fbx")
PATHS["Crane_set"] = IZ + "Crane/Crane.fbx"
# the State's own war machines (SailOut/Enemies, the Hardlight units: red armour, hazard bands, red eyes) in place of the ProtoFactor robots kr0 found comical
PATHS.update({"StateJuggernaut": "SailOut/Enemies/so_juggernaut.prefab", "StateWalker": "SailOut/Enemies/hl_walker.prefab", "StateCaptain": "SailOut/Enemies/hl_riot_captain.prefab"})
# the pack's real sizes (art/hardlight/kit/iz/census: rows name, size [x, depth, height] in metres): every Industrial Zone piece's footprint comes from here,
# so the overlap tests see the meshes as they are (Steel_refinery_06 was listed 30 x 24 and is 52 x 63)
CENSUS = {}
for _f, _key in (("buildings.json", "HERO"), ("set.json", "SET")):
    for _r in json.load(open(os.path.join(ROOT, "art", "hardlight", "kit", "iz", "census", _f)))["rows"]:
        CENSUS[(_key, _r["name"])] = _r["size"]
def census(path):
    stem = os.path.splitext(os.path.basename(path))[0]
    for fin in ("_chrome", "_rusty"): stem = stem[:-len(fin)] if stem.endswith(fin) else stem   # the FBX set's finishes share the census sizes
    if "/Finishes/" in path: return CENSUS.get(("HERO", stem)) or CENSUS.get(("SET", stem))
    key = "HERO" if "/HERO_" in path else "SET"
    return CENSUS.get((key, stem)) or CENSUS.get((key, stem.rstrip("_")))
def piece(name, x, z, fw, fd, zone, rot=0, y=0, role="", tint=None):
    name = RENAME.get(name, name)
    real = census(PATHS[name]) if PATHS[name].startswith(IZ) else None
    if real: fw, fd = round(real[0], 1), round(real[1], 1)
    p = {"piece": name, "path": PATHS[name], "zone": zone, "x": x, "z": z, "y": y, "rot": rot, "fp": [fw, fd]}
    if real: p["h"] = round(real[2], 1)
    if role: p["role"] = role
    if tint: p["tint"] = tint
    pieces.append(p)

# ---- zones (plan 3.10)
Z("rail_depot", 0, 0, 180, 220, "insertion; tank cars, sidings, lights; ground")
Z("pipe_canyon", 150, 110, 660, 180, "pack buildings both sides, pipe racks; catwalks at 8, crossings at 16, stairs every 120 m")
Z("refinery_quarter", 280, 240, 440, 440, "stove platforms and casting deck at 8, furnace gallery at 16")
Z("war_works", 540, 290, 900, 420, "assembly hall: six-station line of ProtoFactor war machines; gantries at 8 and 16 along both long walls")
Z("wardens_floor", 690, 414, 1030, 620, "the proving hall: clear disc r63 at (860,517); stepped cradles east and west the Warden climbs (8, 16, 24), colossus hulls in the corners, perch decks at 8, crane walk at 16")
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
for x, z in ((40, 40), (110, 40), (150, 172), (30, 172)): piece("Lights_C_02", x, z, 3, 3, "rail_depot", role="light")
piece("Crates_01", 120, 200, 8, 8, "rail_depot"); piece("Barrels_B_01", 130, 205, 4, 4, "rail_depot")

# ---- pipe canyon: pack buildings both sides, catwalks at 8 (segments with a stair in each gap), 16 m crossings between them
# (plan 3.0: a deep slot, walls 30 to 50 m and more on both sides). wall_row packs tall pack parts flush to a kerb line, long side along the street.
# light picks only (census triangles: Mega_factory_02 56k, _04 85k, _07 59k, _05 144k, Steel_refinery_07 94k, Pipe_warehouse 88k); the generators (196k to 369k)
# and Steel_refinery_04 (264k) made the canyon 48 M triangles in round 1 of this cut
TALL = [("Mega_factory_05", 73), ("Mega_factory_02", 58), ("Steel_refinery_07", 32), ("Mega_factory_04", 88), ("Mega_factory_07", 17), ("Pipe_warehouse", 21),
        ("Mega_factory_02", 58), ("Mega_factory_04", 88), ("Mega_factory_07", 17)]
# round 6: where the same lining part repeats, every other one wears the FBX set's chrome finish (unity/Assets/_IndustrialZone/Finishes, in the packs master copy)
CHROME = {"Mega_factory_02", "Mega_factory_04", "Mega_factory_05", "Mega_factory_07", "Steel_refinery_07", "Pipe_warehouse"}
for _n in CHROME: PATHS[_n + "_chrome"] = "_IndustrialZone/Finishes/Meshes/" + _n + "_chrome.fbx"
_finish_count = {}
def wall_row(a0, a1, kerb, side, zone, along="x", start=0, gaps=(), maxdepth=50, sink=10, role="street wall"):
    """Pack TALL parts from a0 to a1 (along x or z), flush to `kerb` on `side` (+1: the parts stand at larger coordinates). Parts taller than 60 m sink `sink` m."""
    t = a0; i = start; n = 0
    while t < a1 - 8:
        if any(g0 - 1 <= t <= g1 for g0, g1 in gaps): t = max(g1 for g0, g1 in gaps if g0 - 1 <= t <= g1) + 1; continue
        placed = False
        for k in range(len(TALL)):
            name, h = TALL[(i + k) % len(TALL)]; w, d = census(PATHS[name])[:2]
            run, depth, rot = (w, d, 0) if along == "x" else (d, w, 0)
            if depth > maxdepth or run > a1 - t or any(t < g1 and t + run > g0 for g0, g1 in gaps):
                run, depth, rot = (d, w, 90) if along == "x" else (w, d, 90)
                if depth > maxdepth or run > a1 - t or any(t < g1 and t + run > g0 for g0, g1 in gaps): continue
            c = t + run / 2; off = kerb + side * (depth / 2 + 0.5)
            x, z = (c, off) if along == "x" else (off, c)
            nm = name
            if name in CHROME:
                _finish_count[name] = _finish_count.get(name, 0) + 1
                if _finish_count[name] % 2 == 0: nm = name + "_chrome"
            piece(nm, round(x, 1), round(z, 1), 0, 0, zone, rot=rot, y=-sink if h > 60 else 0, role=role)
            t += run + 2; i += k + 1; n += 1; placed = True; break
        if not placed: t += 4
    return n
wall_row(8, 640, 106, -1, "pipe_canyon", role="canyon wall south")
wall_row(8, 640, 184, 1, "pipe_canyon", start=4, gaps=((228, 272),), role="canyon wall north")   # the Uplink route turns north up x 250
for i, x in enumerate(range(205, 640, 90)):
    piece("Mega_pipes_03", x, 145, 0, 0, "pipe_canyon", rot=90, y=(14, 22, 32)[i % 3], role="pipe across the canyon")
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
    (595, "1 frame jigs", "StateJuggernaut", "a Juggernaut frame on its jig"),
    (645, "2 armour crane", "StateCaptain", "a crane lowering armour plates onto a Riot Captain"),
    (695, "3 weapon fitting", "StateWalker", "cannon, missile-rack and gatling prefabs on racks beside a walker"),
    (745, "4 paint and inspection", "StateWalker", "red light"),
    (795, "5 test bay", "StateWalker", "a finished walker under lights"),
    (845, "6 rollout", "StateWalker", "rows of finished walkers rolling out through the north doors"),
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

# ---- the proving hall (kr0 2026-12-06: "a large area where the warden can play and climb on things. think epic scale"; look target art/drafts/ASSET-115/r1/wardens-floor-a.png,
# plan 3.3). The 22 m Warden's clear disc in the middle; east and west of it a stepped stack it climbs, steel-clad blocks with standable tops at 8, 16 and 24 m (the pack has
# no stackable flat-topped blocks: its Ground modules measure 1.5 to 9.5 m across one top, so the tiers are panel blocks dressed with pack parts by the builder);
# a 16 m gallery along the south wall joins the two stacks round the disc, finished machines parked under it; two colossus hulls in jig scaffolds under cranes on the
# north side; a bridge crane over the disc at 28 m with a hull plate; the walls lined with the pack's tall parts.
cx, cz = WARDEN["x"], WARDEN["z"]
for side, sgn in (("w", -1), ("e", 1)):
    def X(a, b): return (cx + sgn * a, cx + sgn * b) if sgn > 0 else (cx + sgn * b, cx + sgn * a)
    t8, t16, t24 = X(82, 158), X(120, 156), X(122, 154)
    deck("stack_%s_8" % side, t8[0], 462, t8[1], 572, 8, "wardens_floor", solid=True)
    deck("stack_%s_16" % side, t16[0], 464, t16[1], 570, 16, "wardens_floor", solid=True)
    deck("stack_%s_24" % side, t24[0], 489, t24[1], 545, 24, "wardens_floor", solid=True)
    sx8 = cx + sgn * 100
    ramp("stack_%s_stair8" % side, "stairs", (sx8, 446, 0), (sx8, 462, 8), 4, "wardens_floor")
    ramp("stack_%s_stair16" % side, "stairs", (cx + sgn * 104, 480, 8), (cx + sgn * 120, 480, 16), 4, "wardens_floor")
    ramp("stack_%s_stair24" % side, "stairs", (cx + sgn * 126, 561, 16), (cx + sgn * 126, 545, 24), 4, "wardens_floor")   # off the block's centre line
    bx = cx + sgn * 139
    deck("stack_%s_bridge16" % side, bx - 6, 449, bx + 6, 464, 16, "wardens_floor")
deck("south_gallery16", cx - 145, 437, cx + 145, 449, 16, "wardens_floor")
for x in (cx - 80, cx + 10, cx + 40, cx + 70):
    piece("StateWalker", x, 442, 10, 10, "wardens_floor", rot=90, role="finished walker parked under the gallery")
    pieces[-1]["h"] = 9   # scaled to a 10 m footprint the walker stands about 8 m: under the gallery's 14.8 m underside
for hx, (name, fp, rr) in zip((cx - 30, cx + 70), (("StateJuggernaut", 30, 180), ("StateWalker", 46, 180))):
    piece(name, hx, 598, fp, fp * 0.7, "wardens_floor", rot=rr, role="colossus hull under construction")
    piece("Grain_terminal_01", hx, 598, 0, 0, "wardens_floor", role="jig scaffold round the colossus")
    piece("Crane_set", hx, 598, 0, 0, "wardens_floor", y=44, role="crane over the colossus")
for z in (cz - 30, cz + 30): piece("Crane", cx, z, 0, 0, "wardens_floor", y=28, role="bridge crane over the floor (hull plate under it)")
for x in (cx - 100, cx + 100): piece("Mega_pipes_03", x, cz, 0, 0, "wardens_floor", rot=90, y=58, role="pipe rack hung across the span")
# the long walls lined with the pack's tall parts (inner faces at z 416 and 617): south between the doors, north beside the gate and behind nothing else
wall_row(748, 794, 416.6, 1, "wardens_floor", maxdepth=18, role="wall lining")
wall_row(848, 1027, 416.6, 1, "wardens_floor", start=2, maxdepth=18, role="wall lining")
wall_row(974, 1027, 616.8, -1, "wardens_floor", start=4, maxdepth=26, role="wall lining")
# the gate's flanks outside (plan: monumental from the street)
for x in (707, 793): piece("Mega_factory_02", x, 634, 0, 0, "wardens_floor", rot=90, role="gate tower")

# ---- conveyor bridge (oriented rect at 16 m) from (440,430) to (700,700), a ramp at each end
sx, sz, ex, ez = 440, 430, 700, 700
L = math.hypot(ex - sx, ez - sz); ux, uz = (ex - sx) / L, (ez - sz) / L; ang = round(math.degrees(math.atan2(uz, ux)), 2)
mx, mz = (sx + ex) / 2, (sz + ez) / 2
deck("conveyor_bridge", round(mx - L / 2, 1), mz - 5, round(mx + L / 2, 1), mz + 5, 16, "conveyor_bridge", ang=ang)
RL = 30
ramp("conveyor_ramp_refinery", "ramp", (round(sx - RL * ux, 1), round(sz - RL * uz, 1), 0), (sx, sz, 16), 10, "conveyor_bridge")
ramp("conveyor_ramp_reactor", "ramp", (round(ex + RL * ux, 1), round(ez + RL * uz, 1), 0), (ex, ez, 16), 10, "conveyor_bridge")
# the census puts its 285 m along the mesh's depth, so rot = ang - 90 lays it along the bridge; 38 m tall, it stands 60 m north-west of the gallery, not under it
piece("Grain_terminal_assembly", round(mx - uz * 60, 1), round(mz + ux * 60, 1), 0, 0, "conveyor_bridge", rot=round(ang - 90, 2), role="grain terminal beside the raised route")

# ---- reactor
piece("Cooling_tower_assembly", 960, 700, 57, 76, "reactor"); piece("Cooling_tower_assembly", 1120, 700, 57, 76, "reactor")
piece("Generator_B_assembly", 1040, 780, 133, 51, "reactor"); piece("Generator_A_part", 1040, 840, 60, 30, "reactor"); piece("Generator_A_part", 940, 840, 60, 30, "reactor")
# (the 8 m roof decks ran through the 74 m and 38 m generators: their census sizes are taller than the old footprints; gone, the reactor is off the Uplink route)

# ---- tank farm
piece("Clarifier_assembly", 152, 640, 152, 105, "tank_farm", role="two basins"); piece("Oil_plant", 250, 680, 40, 40, "tank_farm")
# (the 8 m catwalk ran through the 23 m basins; gone, the tank farm is off the Uplink route)

# ---- slag pit: Ground_04_a relief, a floor at -15, ramps down at both ends
piece("Ground_04_a", 807, 115, 215, 145, "slag_pit", y=-15, role="relief ground")
deck("slag_pit_floor", 720, 60, 895, 170, -15, "slag_pit")
ramp("slag_ramp_w", "ramp", (690, 115, 0), (720, 115, -15), 10, "slag_pit"); ramp("slag_ramp_e", "ramp", (925, 115, 0), (895, 115, -15), 10, "slag_pit")

# ---- skyline landmarks round the rim
for x in range(100, 850, 150): piece("Mega_factory_assembly", x, 840, 0, 0, "skyline", role="skyline")
for x in (160, 450, 740): piece("Mega_pipes_01_assembly", x, 14, 0, 0, "skyline", role="skyline")
PATHS.setdefault("Cooling_tower_01", PRT + "Cooling_tower_01.fbx")
for x, z in ((1120, 430), (1120, 130)): piece("Cooling_tower_01", x, z, 0, 0, "skyline", role="skyline cooling tower (round 3: the horizon reads industrial)")
for z in (250, 600): piece("Mega_pipes_01_assembly", 1186, z, 0, 0, "skyline", rot=90, role="skyline (turned: it ran 283 m across the casting hall's south door)")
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
# the proving hall (kr0 2026-12-06): the Warden's floor under one roof, 340 x 206 m and 80 m high, joined to the line hall by its two east north doors;
# a 60 x 40 m gate in the north wall faces the conveyor's east ramp
pl = [lamp(x, 72, z, 120, 2600) for z in (450, 517, 585) for x in (735, 797, 860, 923, 985)] + [lamp(x, 30, 517, 60, 700, "ff5a2a") for x in (722, 998)] \
     + [lamp(x, 20, 443, 45, 500, "ffa23a") for x in (760, 860, 960)] + [lamp(x, 34, 517, 50, 650, "ffa23a") for x in (735, 985)]   # sodium under the gallery and over the tiers
enclosure("proving_hall", "hall", "wardens_floor", (690, 414, 1030, 620), 0, 0, 80, 1.6,
          [door("s", 700, 740, 16), door("s", 800, 840, 16), door("n", 720, 780, 40)], pl)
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
# kr0 2026-12-06: the Uplink is this district's only mission for now. The Convoy and Sabotage data is gone from the layout; the canyon lane stays a lane (LANES).
LANES = [((90, 145), (660, 145), 14)]
convoy = {"route": []}; sabotage = []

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

# ---- the Uplink cut (kr0 2026-12-06: finish the Foundry with the pack's pieces and play the Uplink on it; plan https://claude.ai/artifact/RZsDtbvvgo8R3NeYmeucGa).
# The Uplink plays in the middle band of the Works; the tank farm leaves the route. Relays: the refinery's stove deck (8), the conveyor bridge top (16),
# the war works floor (0); the terminal stands on the Warden's floor. Then the band's empty floor is filled with the pack's mid-size parts as blocks
# between 20 m streets, and props line the streets, so no lane looks out onto bare floor.
INSERT = {"x": 140, "z": 145}
APRON_Y = 1.2   # round 7: the ground relay stands on a raised apron (relays 1 and 2 already stand on the 8 m and 16 m decks)
relays = [{"id": "stove-deck", "x": 315, "y": 8, "z": 290}, {"id": "conveyor-bridge-top", "x": round(mx), "y": 16, "z": round(mz)}, {"id": "war-works-floor", "x": 720, "y": APRON_Y, "z": 355}]
TERMINAL = {"x": WARDEN["x"], "y": 0, "z": WARDEN["z"]}
_ru = (ux, uz)
UPLINK_ROUTE = [  # polylines a mech walks: kept clear of new pieces (half width UPLINK_HALF)
    [(INSERT["x"], INSERT["z"]), (250, 145), (250, 280), (274, 280)],                              # canyon mouth, north to the stove stair
    [(446, 290), (490, 290), (490, 355), (544, 355)],                                             # casting stair to the hall's west door
    [(490, 355), (round(sx - RL * ux), round(sz - RL * uz))],                                     # to the conveyor ramp foot
    [(round(ex + RL * ux), round(ez + RL * uz)), (750, 650), (750, 560), (TERMINAL["x"] - WARDEN["r"], TERMINAL["z"])],   # bridge east foot, the north gate, the floor
    [(720, 355), (808, 355), (808, 450)],                                                         # relay 3 on the line, the east north door, the floor
]
UPLINK_HALF = 12
BAND = (150, 60, 1060, 730)          # where the fill goes (x0, z0, x1, z1)
STREET_X = list(range(190, 1060, 85)); STREET_Z = list(range(230, 730, 85)); STREET_HALF = 10
# (piece, w along x, d along z, height, k triangles, weight): the pack's mid parts, cheap ones weighted up (census sizes, art/hardlight/kit/iz/census)
FILL = [("Warehouse_03", 18.4, 20.2, 8.6, 13, 3), ("Warehouse_04", 37.0, 37.0, 8.6, 19, 2), ("Warehouse_05", 14.0, 11.5, 5.9, 6, 2), ("Warehouse_06", 14.4, 14.4, 5.9, 8, 2),
        ("Generator_A_04", 26.5, 26.9, 19.5, 31, 3), ("Steel_refinery_08", 31.3, 28.7, 14.0, 33, 3), ("Mega_pipes_05", 20.0, 22.5, 12.7, 32, 2), ("Greeble_large", 38.1, 19.0, 7.0, 46, 2),
        ("Generator_B_05", 24.3, 7.6, 9.8, 48, 1), ("Mega_factory_02", 17.8, 25.7, 58.3, 56, 2), ("Mega_factory_07", 32.9, 14.6, 16.6, 59, 2), ("Mega_factory_04", 17.3, 46.3, 87.9, 85, 1),
        ("Steel_refinery_07", 27.5, 32.5, 31.8, 95, 2), ("Pipe_warehouse", 28.4, 18.8, 21.4, 89, 2), ("Evaporator_01", 8.4, 17.3, 12.9, 35, 2), ("Evaporator_02", 8.4, 17.3, 18.0, 44, 2),
        ("Mega_factory_05", 30.2, 43.9, 72.9, 144, 1), ("Generator_A_01", 31.7, 20.0, 38.1, 196, 1), ("Generator_A_03", 21.4, 37.1, 28.3, 150, 1), ("Clarifier_02", 18.1, 12.4, 23.5, 70, 1),
        ("Mega_factory_01", 27.3, 18.8, 125.6, 132, 0.4), ("Antenna_", 9.6, 15.0, 50.5, 78, 0.4)]
PROPS = [("Barrier_01", 13.6, 1.0), ("Barrier_02", 12.7, 1.0), ("Barrels_B_01", 10.5, 4.5), ("Barrels_B_02", 8.5, 3.2),
         ("Greeble_A_02", 11.4, 2.5), ("Greeble_B_02", 11.6, 6.3), ("Vents_04", 3.7, 2.5), ("Pipe_support_03", 1.3, 3.1), ("Electric_utility_02", 2.1, 0.7), ("Greeble_B_01", 2.4, 2.4)]
SET_FAMILY = {"Barrier": "Barrier", "Barrels": None, "Crates": "Crates", "Greeble": None, "Vents": "Vents", "Pipe": "Pipe_support", "Electric": "Electric_utility", "Lights": None}
for _n, *_ in FILL:
    if _n not in PATHS: PATHS[_n] = (GND if _n in ("Greeble_large", "Evaporator_01", "Evaporator_02", "Antenna_") else PRT) + _n + ".fbx"
for _n, *_ in PROPS:
    PATHS.setdefault(_n, IZ + _n.rsplit("_", 1)[0] + "/" + _n + ".fbx")
PATHS.setdefault("Lights_C_03", IZ + "Lights_C/Lights_C_03.fbx")

def _orect_overlap(a, b, shrink=1.0):
    """Two oriented rects (cx, cz, w, d, ang) overlap by more than `shrink` metres (separating axis test)."""
    def axes(r): a_ = math.radians(r[4]); return [(math.cos(a_), math.sin(a_)), (-math.sin(a_), math.cos(a_))]
    def proj(r, ax):
        c = r[0] * ax[0] + r[1] * ax[1]; e = sum(abs(h * (u[0] * ax[0] + u[1] * ax[1])) for h, u in zip((r[2] / 2, r[3] / 2), axes(r))); return c - e, c + e
    for ax in axes(a) + axes(b):
        a0, a1 = proj(a, ax); b0, b1 = proj(b, ax)
        if min(a1, b1) - max(a0, b0) < shrink: return False
    return True
def _seg_dist(px, pz, a, b):
    ax, az = a; bx, bz = b; dx, dz = bx - ax, bz - az; L2 = dx * dx + dz * dz
    t = 0 if L2 == 0 else max(0, min(1, ((px - ax) * dx + (pz - az) * dz) / L2))
    return math.hypot(px - (ax + t * dx), pz - (az + t * dz))
def _rect_seg_clear(x, z, hw, hd, a, b, half):
    """True when the axis-aligned box (centre x,z, half sizes) stays `half` metres from segment a-b (sampled; boxes are small next to streets)."""
    for qx in (x - hw, x, x + hw):
        for qz in (z - hd, z, z + hd):
            if _seg_dist(qx, qz, a, b) < half: return False
    return _seg_dist(x, z, a, b) >= half + min(hw, hd) * 0.0
def _boxes():
    """Everything already standing or reserved, as oriented rects (cx, cz, w, d, ang) with a margin baked in."""
    out = []
    for p in pieces: out.append((p["x"], p["z"], p["fp"][0] + 8, p["fp"][1] + 8, p["rot"]))
    for d in decks:
        x0, z0, x1, z1 = d["rect"]; out.append(((x0 + x1) / 2, (z0 + z1) / 2, x1 - x0 + 12, z1 - z0 + 12, d.get("ang", 0)))
    for e in enclosures:
        x0, z0, x1, z1 = e["rect"]; out.append(((x0 + x1) / 2, (z0 + z1) / 2, x1 - x0 + 28, z1 - z0 + 28, e["ang"]))
    for n in ("slag_pit", "tank_farm", "reactor", "casting_hall"):
        x0, z0, x1, z1 = zones[n]["rect"]; out.append(((x0 + x1) / 2, (z0 + z1) / 2, x1 - x0 + 16, z1 - z0 + 16, 0))
    return out
def _segments():
    segs = []
    for r in ramps:   # a flight and 12 m of floor past its ground foot
        a, b = r["from"], r["to"]; segs.append(((a[0], a[1]), (b[0], b[1]), r["w"] / 2 + 6))
        for end, other in ((a, b), (b, a)):
            if end[2] == 0:
                L_ = math.hypot(end[0] - other[0], end[1] - other[1]) or 1
                segs.append(((end[0], end[1]), (end[0] + (end[0] - other[0]) / L_ * 12, end[1] + (end[1] - other[1]) / L_ * 12), r["w"] / 2 + 6))
    for line in UPLINK_ROUTE:
        for a, b in zip(line, line[1:]): segs.append((a, b, UPLINK_HALF))
    rt = [(q[0], q[2]) for q in convoy["route"]]
    for a, b in zip(rt, rt[1:]): segs.append((a, b, 14))
    for a, b, half in LANES: segs.append((a, b, half))
    for x in STREET_X: segs.append(((x, BAND[1]), (x, BAND[3]), STREET_HALF))
    for z in STREET_Z: segs.append(((BAND[0], z), (BAND[2], z), STREET_HALF))
    return segs
def _free(x, z, w, d, boxes, segs, keep):
    hw, hd = w / 2, d / 2
    if not (BAND[0] <= x - hw and x + hw <= BAND[2] and BAND[1] <= z - hd and z + hd <= BAND[3]): return False
    if math.hypot(x - WARDEN["x"], z - WARDEN["z"]) < WARDEN["r"] + 32 + max(hw, hd): return False
    for (px, pz, r) in keep:
        if math.hypot(x - px, z - pz) < r + max(hw, hd): return False
    for b in boxes:
        if orect_dist(x, z, b) < 0.01: return False
        bx, bz, bw, bd, ba = b                       # corners of the candidate inside the box
        for qx in (x - hw, x + hw):
            for qz in (z - hd, z + hd):
                if orect_dist(qx, qz, b) < 0.01: return False
        if abs(x - bx) < (w + bw) / 2 and abs(z - bz) < (d + bd) / 2 and not ba: return False
        if ba and orect_dist(x, z, (bx, bz, bw + w, bd + d, ba)) < 0.01: return False
    for a, b_, half in segs:
        if not _rect_seg_clear(x, z, hw, hd, a, b_, half): return False
    return True

def fill_uplink_band():
    import random
    rng = random.Random(20261206)
    keep = [(r["x"], r["z"], 26) for r in relays] + [(s["x"], s["z"], 24) for s in sabotage] + [(INSERT["x"], INSERT["z"], 30)]
    boxes, segs = _boxes(), _segments()
    xs = [BAND[0]] + STREET_X + [BAND[2]]; zs = [BAND[1]] + STREET_Z + [BAND[3]]
    total_w = sum(f[5] for f in FILL); added = 0
    def pick():
        r = rng.random() * total_w
        for f in FILL:
            r -= f[5]
            if r <= 0: return f
        return FILL[-1]
    for i in range(len(xs) - 1):
        for j in range(len(zs) - 1):
            bx0, bx1, bz0, bz1 = xs[i], xs[i + 1], zs[j], zs[j + 1]
            # frontages first: walk each edge of the block and set parts flush to the street (1 m back from its kerb), so the street reads as a wall of industry
            for edge in ("s", "n", "w", "e"):
                along0, along1 = (bx0, bx1) if edge in ("s", "n") else (bz0, bz1)
                t = along0 + STREET_HALF + 1 + rng.uniform(0, 4)
                while t < along1 - STREET_HALF - 6:
                    placed_one = False
                    for _try in range(8):
                        name, w, d, h, k, _w = pick()
                        rot = rng.choice((0, 90)); fw, fd = (w, d) if rot == 0 else (d, w)
                        run, depth = (fw, fd) if edge in ("s", "n") else (fd, fw)
                        if t + run > along1 - STREET_HALF - 1 or depth > 34: continue
                        c_al = t + run / 2
                        if edge == "s": x, z = c_al, bz0 + STREET_HALF + 1.5 + depth / 2
                        elif edge == "n": x, z = c_al, bz1 - STREET_HALF - 1.5 - depth / 2
                        elif edge == "w": x, z = bx0 + STREET_HALF + 1.5 + depth / 2, c_al
                        else: x, z = bx1 - STREET_HALF - 1.5 - depth / 2, c_al
                        x, z = round(x, 1), round(z, 1)
                        if not _free(x, z, fw + 2, fd + 2, boxes, segs, keep): continue
                        piece(name, x, z, round(fw, 1), round(fd, 1), "uplink_fill", rot=rot, role="frontage h%d" % round(h))
                        pieces[-1]["fp"] = [round(w, 1), round(d, 1)]
                        boxes.append((x, z, fw + 2, fd + 2, 0)); added += 1; placed_one = True
                        t += run + rng.uniform(2, 6); break
                    if not placed_one: t += 6
            big = [f for f in FILL if f[1] * f[2] >= 500]
            for n_try in range(600):
                name, w, d, h, k, _w = rng.choice(big) if n_try < 120 else pick()   # anchors first: the block's big parts, then the gaps
                rot = rng.choice((0, 90)); fw, fd = (w, d) if rot == 0 else (d, w)
                if fw > bx1 - bx0 or fd > bz1 - bz0: continue
                x = round(rng.uniform(bx0 + fw / 2, bx1 - fw / 2)); z = round(rng.uniform(bz0 + fd / 2, bz1 - fd / 2))
                if not _free(x, z, fw + 2, fd + 2, boxes, segs, keep): continue
                piece(name, x, z, round(fw, 1), round(fd, 1), "uplink_fill", rot=rot, role="fill h%d" % round(h))
                pieces[-1]["fp"] = [round(w, 1), round(d, 1)]
                boxes.append((x, z, fw + 2, fd + 2, 0)); added += 1
    # props along the streets and the Uplink route, on the street's edge, every 16 to 26 m, where they fit; lamp masts every ~70 m on the route
    nprops = 0; lamps = []
    lines = [[(x, BAND[1]), (x, BAND[3])] for x in STREET_X] + [[(BAND[0], z), (BAND[2], z)] for z in STREET_Z]
    for line in lines + UPLINK_ROUTE:
        for a, b in zip(line, line[1:]):
            L_ = math.hypot(b[0] - a[0], b[1] - a[1]); ux_, uz_ = (b[0] - a[0]) / L_, (b[1] - a[1]) / L_; nx_, nz_ = -uz_, ux_
            t = rng.uniform(6, 14)
            while t < L_ - 6:
                side = rng.choice((-1, 1)); off = (STREET_HALF if line in lines else UPLINK_HALF) - 2.5
                px, pz = a[0] + ux_ * t + nx_ * off * side, a[1] + uz_ * t + nz_ * off * side
                name, w, d = rng.choice(PROPS); rot = 0 if abs(ux_) > abs(uz_) else 90; fw, fd = (w, d) if rot == 0 else (d, w)
                ok = BAND[0] < px < BAND[2] and BAND[1] < pz < BAND[3] and math.hypot(px - WARDEN["x"], pz - WARDEN["z"]) > WARDEN["r"] + 10
                ok = ok and all(math.hypot(px - kx, pz - kz) > kr for kx, kz, kr in keep)
                ok = ok and all(orect_dist(px, pz, bx) > max(fw, fd) / 2 + 1 for bx in boxes[:len(boxes)])
                ok = ok and all(_seg_dist(px, pz, (r["from"][0], r["from"][1]), (r["to"][0], r["to"][1])) > r["w"] / 2 + 6 for r in ramps)
                if ok:
                    piece(name, round(px, 1), round(pz, 1), round(fw, 1), round(fd, 1), "uplink_props", rot=rot, role="street prop")
                    pieces[-1]["fp"] = [w, d]; boxes.append((px, pz, fw + 2, fd + 2, 0)); nprops += 1
                t += rng.uniform(16, 26)
    for line in UPLINK_ROUTE:
        for a, b in zip(line, line[1:]):
            L_ = math.hypot(b[0] - a[0], b[1] - a[1]); n = max(1, int(L_ // 70))
            for q in range(n):
                t = (q + 0.5) / n; lx, lz = round(a[0] + (b[0] - a[0]) * t, 1), round(a[1] + (b[1] - a[1]) * t, 1)
                # no 30 m mast inside a hall: it would stand through the roof and block the gantries (the halls have their own lights)
                if any(e["rect"][0] - 4 <= lx <= e["rect"][2] + 4 and e["rect"][1] - 4 <= lz <= e["rect"][3] + 4 for e in enclosures): continue
                lamps.append({"x": lx, "z": lz})
    return added, nprops, lamps

fill_added, fill_props, uplink_lamps = fill_uplink_band()

# ---- bare stretches (round 2, plan 3.0: no open plazas outside the Warden's floor): along the Uplink route, the canyon lane and round the insertion, every 10 m and on
# each side, the strip from the kerb out to 40 m beyond it must hold a piece, a deck or a hall; where it does not, a mid or tall part is set at the kerb.
BARE_REACH = 40
def _bare_lines():
    out = [(line, UPLINK_HALF) for line in UPLINK_ROUTE] + [([a, b], h) for a, b, h in LANES]
    out.append(([(INSERT["x"] - 60, INSERT["z"]), (INSERT["x"] + 60, INSERT["z"])], 20)); out.append(([(INSERT["x"], INSERT["z"] - 60), (INSERT["x"], INSERT["z"] + 40)], 20))
    return out
def _in_hall(x, z): return any(e["rect"][0] - 2 <= x <= e["rect"][2] + 2 and e["rect"][1] - 2 <= z <= e["rect"][3] + 2 for e in enclosures if e["kind"] == "hall")
def bare_spots():
    boxes = [(p["x"], p["z"], p["fp"][0], p["fp"][1], p["rot"]) for p in pieces if p["y"] <= 6 and p["zone"] not in ("uplink_props", "floors")]
    for d in decks: x0, z0, x1, z1 = d["rect"]; boxes.append(((x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, d.get("ang", 0)))
    for e in enclosures: x0, z0, x1, z1 = e["rect"]; boxes.append(((x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, e["ang"]))
    out = []
    for line, half in _bare_lines():
        for u, v in zip(line, line[1:]):
            L_ = math.hypot(v[0] - u[0], v[1] - u[1]); ux_, uz_ = (v[0] - u[0]) / L_, (v[1] - u[1]) / L_; nx_, nz_ = -uz_, ux_
            for k in range(int(L_ // 10) + 1):
                px, pz = u[0] + ux_ * k * 10, u[1] + uz_ * k * 10
                if _in_hall(px, pz) or math.hypot(px - WARDEN["x"], pz - WARDEN["z"]) < WARDEN["r"] + 40: continue
                for side in (-1, 1):
                    mid = half + 1 + BARE_REACH / 2; cxp, czp = px + nx_ * side * mid, pz + nz_ * side * mid
                    if not (0 < cxp < W and 0 < czp < D): continue
                    strip = (cxp, czp, BARE_REACH, 20, math.degrees(math.atan2(nz_, nx_)))
                    if any(_seg_dist(cxp, czp, a, b) < hh + 4 for ln, hh in _bare_lines() for a, b in zip(ln, ln[1:])): continue   # that strip is another street's corridor
                    if not any(_orect_overlap(strip, b, 0.5) for b in boxes): out.append((px, pz, nx_ * side, nz_ * side, half, ux_, uz_))
    return out
def plug_bare():
    import random
    rng = random.Random(7); added = 0
    segs = [sg for sg in _segments() if sg[2] != STREET_HALF]   # the route, the lanes and the stairs' feet; the fill's grid streets may be closed off here
    keep = [(r["x"], r["z"], 26) for r in relays] + [(INSERT["x"], INSERT["z"], 22)]
    cand = [f for f in FILL if f[3] >= 12]
    for (px, pz, nx_, nz_, half, ux_, uz_) in bare_spots():
        boxes = _boxes()
        for _ in range(14):
            name, w, d, h, k, _w = rng.choice(cand); rot = rng.choice((0, 90)); fw, fd = (w, d) if rot == 0 else (d, w)
            depth = abs(nx_) * fw + abs(nz_) * fd
            x, z = round(px + nx_ * (half + 2 + depth / 2), 1), round(pz + nz_ * (half + 2 + depth / 2), 1)
            if not (0 < x - fw / 2 and x + fw / 2 < W and 0 < z - fd / 2 and z + fd / 2 < D): continue
            if _in_hall(x, z) or math.hypot(x - WARDEN["x"], z - WARDEN["z"]) < WARDEN["r"] + 32 + max(fw, fd) / 2: continue
            if any(math.hypot(x - kx, z - kz) < kr + max(fw, fd) / 2 for kx, kz, kr in keep): continue
            if any(orect_dist(x, z, b) < 0.01 or _orect_overlap((x, z, fw + 2, fd + 2, 0), b, 0.5) for b in boxes): continue
            if not all(_rect_seg_clear(x, z, fw / 2 + 1, fd / 2 + 1, a, b_, hh) for a, b_, hh in segs): continue
            piece(name, x, z, 0, 0, "uplink_fill", rot=rot, role="street wall h%d (bare stretch)" % round(h)); added += 1; break
    return added
bare_before = len(bare_spots()); plugged = plug_bare(); bare_after = len(bare_spots())
# pipes crossing the Uplink streets overhead at 14 and 22 m (plan 3.0), one every ~120 m of route outside the halls
for i, (line, half) in enumerate(_bare_lines()[:len(UPLINK_ROUTE)]):
    for u, v in zip(line, line[1:]):
        L_ = math.hypot(v[0] - u[0], v[1] - u[1])
        for q in range(int(L_ // 120)):
            t = (q + 0.5) / max(1, int(L_ // 120)); x, z = u[0] + (v[0] - u[0]) * t, u[1] + (v[1] - u[1]) * t
            if _in_hall(x, z): continue
            along_x = abs(v[0] - u[0]) > abs(v[1] - u[1])
            piece("Mega_pipes_04", round(x, 1), round(z, 1), 0, 0, "uplink_fill", rot=90 if along_x else 0, y=(14, 22)[(i + q) % 2], role="pipe across the street")
# riot drone stream spots: on the streets round the route, never within 60 m of the insertion
drone_spots = []
for x in STREET_X:
    for z in STREET_Z:
        if BAND[0] < x < BAND[2] and math.hypot(x - INSERT["x"], z - INSERT["z"]) > 60 and math.hypot(x - WARDEN["x"], z - WARDEN["z"]) > WARDEN["r"] + 15:
            drone_spots.append({"x": x, "y": 12, "z": z})
# maintenance droids (repair / overdrive): one near each relay, one at the hall's north door, one at the canyon's east end
droids = [{"x": 262, "z": 268, "kind": "repair", "broken": False}, {"x": 490, "z": 420, "kind": "overdrive", "broken": True},
          {"x": 505, "z": 340, "kind": "repair", "broken": True}, {"x": 690, "z": 440, "kind": "overdrive", "broken": False}]
# State screens round the terminal for the Krew takeover: 8 pylons at r 46 (inside SoUplinkMission's 55 m zone, so they go Krew), each a screen pair back to back
# 14 m up on two posts; `ang` is the pylon's bearing from the terminal (degrees, counter-clockwise from east). The pylons are cover in the fight.
screens = [{"x": round(WARDEN["x"] + 46 * math.cos(math.radians(a)), 1), "z": round(WARDEN["z"] + 46 * math.sin(math.radians(a)), 1), "ang": a, "h": 14}
           for a in range(int(22.5), 360, 45)]
# ---- floors (kr0 2026-12-07: "use the floors from the industry asset pack"): the builder cuts the flat, marked windows out of the pack's Ground_05 and paves these
# rects with them (FoundryFloors.cs); the slag pit keeps its own relief. The round 3 strips (whole Ground_05 pieces with their rough ends buried) are gone.
FLOORS = {"pave": True, "cell": 36, "rects": [{"x0": 0, "z0": 0, "x1": 1200, "z1": 927}], "skip": [{"x0": 696, "z0": 36, "x1": 920, "z1": 196}],
          "_doc": "rects: x0 z0 x1 z1 paved on a grid of the cut tiles (36 x 51.5 m); skip: no tile whose centre falls inside"}

# ---- hazards (kr0 2026-12-06: "include hazards"; SoHazard): slag pools that burn whatever stands in them, fuel barrels and hung loads the pilots shoot to hurt
# enemies, one slag pour across a side lane on a timer. Each is off the Uplink route (checked), near a relay or in the boss's hall.
HAZARDS = [
    {"id": "slag-furnace", "type": "slag", "x": 706, "y": 0, "z": 597, "r": 6, "note": "under the proving hall's furnace door"},
    {"id": "slag-stove", "type": "slag", "x": 262, "y": 0, "z": 322, "r": 6, "note": "below the stove deck, the first relay"},
    {"id": "slag-casting", "type": "slag", "x": 1050, "y": 0, "z": 330, "r": 6, "note": "the casting hall's lane"},
    {"id": "burst-floor-w", "type": "burst", "x": 789, "y": 0, "z": 491, "r": 10, "note": "fuel barrels at the disc's south-west edge"},
    {"id": "burst-floor-e", "type": "burst", "x": 931, "y": 0, "z": 491, "r": 10, "note": "fuel barrels at the disc's south-east edge"},
    {"id": "burst-line", "type": "burst", "x": 770, "y": 0, "z": 385, "r": 10, "note": "on the line, by the third relay"},
    {"id": "burst-stove", "type": "burst", "x": 342, "y": 8, "z": 262, "r": 10, "note": "on the stove deck"},
    {"id": "drop-plate-s", "type": "drop", "x": 860, "y": 0, "z": 487, "r": 6, "h": 25.6, "note": "the hull plate under the south bridge crane"},
    {"id": "drop-plate-n", "type": "drop", "x": 860, "y": 0, "z": 547, "r": 6, "h": 25.6, "note": "the hull plate under the north bridge crane"},
    {"id": "drop-line", "type": "drop", "x": 668, "y": 0, "z": 333, "r": 6, "h": 16, "note": "a load on the station 2 crane"},
    {"id": "pour-canyon", "type": "pour", "x": 450, "y": 0, "z": 145, "w": 8, "l": 70, "rot": 0, "h": 22, "note": "a slag pour across the canyon lane east of the route's turn"},
]

KIT_CLADDING = "--no-kit" not in sys.argv   # python3 tools/maps/foundry_v2_compose.py --no-kit writes the layout with the cladding off

# ---- round 7 (kr0 2026-12-07 via the coordinator: the Ground pieces' relief as features): a raised apron with ramps at the ground relay, cover kerbs
# beside the canyon leg of the route, a slag channel between kerbs running north from the stove slag pool, and steel thresholds at the hall doors.
# The apron is a solid deck (Reach and WalkCheck test it); the rest is relief the builder lays as boxes (FoundryRelief.cs), checked below against
# the pieces, the decks and the Uplink route.
deck("relay3_apron", 706, 343, 734, 367, APRON_Y, "war_works", solid=True)
ramp("relay3_apron_ramp_s", "ramp", (720, 325, 0), (720, 343, APRON_Y), 12, "war_works")   # north and south: stations 3 and 4 stand either side to the west and east
ramp("relay3_apron_ramp_n", "ramp", (720, 385, 0), (720, 367, APRON_Y), 12, "war_works")
RELIEF = []
def relief(kind, x0, z0, x1, z1, h, note=""):
    RELIEF.append({"kind": kind, "rect": [x0, z0, x1, z1], "h": h, "note": note})
for xc, z0 in ((267, 172), (267, 202), (267, 232), (233, 232)):   # 22 m kerbs beside the canyon leg (the west side is built up south of 230), gaps to step through
    relief("kerb", xc - 0.8, z0, xc + 0.8, z0 + 22, 1.6, "cover beside the canyon leg of the route")
relief("slag_channel", 260.5, 328, 263.5, 355, 0.0, "molten run north from the stove slag pool")
for xc in (258.6, 265.4): relief("kerb", xc - 0.6, 328, xc + 0.6, 355, 1.2, "the slag channel's lips")
for e in enclosures:
    if e["kind"] != "hall" or e["ang"]: continue
    x0, z0, x1, z1 = e["rect"]
    for d in e["doors"]:
        if d["y"] != 0: continue
        a, b = d["from"], d["to"]
        if d["side"] == "n": relief("threshold", a, z1 - 3, b, z1 + 3, 0.15, e["id"])
        elif d["side"] == "s": relief("threshold", a, z0 - 3, b, z0 + 3, 0.15, e["id"])
        elif d["side"] == "w": relief("threshold", x0 - 3, a, x0 + 3, b, 0.15, e["id"])
        elif d["side"] == "e": relief("threshold", x1 - 3, a, x1 + 3, b, 0.15, e["id"])

uplink = {"insert": INSERT, "terminal": TERMINAL, "relays": relays, "route": UPLINK_ROUTE, "drones": drone_spots, "droids": droids, "screens": screens, "lamps": uplink_lamps,
          "note": "the Uplink cut: insertion at the canyon mouth, relays on the stove deck (8), the conveyor bridge top (16) and the war works floor; terminal on the Warden's floor"}
spec = {"_doc": "Foundry v2 layout for SailOut (plan section 3.10). Written only by tools/maps/foundry_v2_compose.py; do not edit by hand.", "format": 1,
        "bounds": {"W": W, "D": D}, "units": "metres, x east, z north, y up, origin south-west", "tiers": {"ground": 0, "deck": 8, "high_deck": 16, "top_deck": 24, "pit": -15},
        "zones": zones, "enclosures": enclosures, "decks": decks, "ramps": ramps, "warden": WARDEN, "warWorks": {"hall": war_works_hall, "stations": war_line},
        "missions": ["uplink"], "insert": INSERT, "relays": relays, "uplink": uplink, "hazards": HAZARDS, "relief": RELIEF,
        "floors": FLOORS, "look": {"kitCladding": KIT_CLADDING, "_doc": "round 4 look trial: clad the halls with Hardlight's Foundry kit (FoundryKitClad.cs); false keeps the pack-textured walls"}, "pieces": pieces}

# ---------------------------------------------------------------------------------------------------------------------------- check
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
                if p["zone"] in ("skyline", "floors") or p["piece"] == "Mega_factory_assembly_02": continue   # the line hall's shell is an open frame (no collider)
                if abs(p["x"] - amx) < (ap[2] + p["fp"][0]) / 2 and abs(p["z"] - amz) < (ap[3] + p["fp"][1]) / 2: errs.append("piece %s at (%s,%s) blocks %s door %s %s-%s" % (p["piece"], p["x"], p["z"], n, d["side"], d["from"], d["to"]))
        # Warden disc stays clear of every wall
        if n == "proving_hall":
            if not (x0 + e["t"] + 30 <= WARDEN["x"] - WARDEN["r"] and WARDEN["x"] + WARDEN["r"] <= x1 - e["t"] - 30 and z0 + e["t"] + 30 <= WARDEN["z"] - WARDEN["r"] and WARDEN["z"] + WARDEN["r"] <= z1 - e["t"] - 30):
                errs.append("the Warden disc has under 30 m to a wall of the proving hall")
            if e["h"] < 60: errs.append("the proving hall is under 60 m high")
        elif orect_dist(WARDEN["x"], WARDEN["z"], (cx, cz, x1 - x0, z1 - z0, e["ang"])) < WARDEN["r"] + 5: errs.append("enclosure %s is within 5 m of the Warden disc" % n)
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
            pb = [e_local(a, *c) for c in corners(*b["rect"], b["ang"])]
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
        if p["zone"] in ("skyline", "floors") or p["y"] >= 26: continue   # floors are walked on   # hung above the Warden's 22 m (the bridge cranes) is not in its way
        if orect_dist(wx, wz, (p["x"], p["z"], p["fp"][0], p["fp"][1], p["rot"])) < wr: errs.append("piece %s at (%s,%s) stands in the Warden disc" % (p["piece"], p["x"], p["z"]))
    for pt in sabotage + relays:
        if not (0 <= pt["x"] <= W and 0 <= pt["z"] <= D): errs.append("point %s out of bounds" % pt["id"])
    for (x, _, z) in convoy["route"]:
        if not (0 <= x <= W and 0 <= z <= D): errs.append("convoy point out of bounds")
    nenc = check_enclosures(errs)
    check_overlaps(errs)
    for f in RELIEF:   # round 7 relief: kerbs and channels clear of pieces, decks and the route; thresholds only sit in their doors
        x0, z0, x1, z1 = f["rect"]; cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
        if f["kind"] == "threshold": continue
        for pc in pieces:
            if pc["y"] > 2 or pc["zone"] == "floors": continue
            fw, fd = pc["fp"] if pc.get("rot", 0) % 180 == 0 else pc["fp"][::-1]
            if abs(pc["x"] - cx) < (fw + x1 - x0) / 2 - 0.5 and abs(pc["z"] - cz) < (fd + z1 - z0) / 2 - 0.5: errs.append("relief %s at (%.0f,%.0f) overlaps piece %s" % (f["kind"], cx, cz, pc["piece"]))
        for d in decks:
            dx0, dz0, dx1, dz1 = d["rect"]
            if d["y"] < 4 and x0 < dx1 and dx0 < x1 and z0 < dz1 and dz0 < z1: errs.append("relief %s at (%.0f,%.0f) overlaps deck %s" % (f["kind"], cx, cz, d["id"]))
        pts = [(x0, z0), (x1, z0), (x0, z1), (x1, z1), (cx, cz)]
        for line in UPLINK_ROUTE:
            for a, b in zip(line, line[1:]):
                if any(_seg_dist(px, pz, a, b) < UPLINK_HALF for px, pz in pts): errs.append("relief %s at (%.0f,%.0f) on the Uplink route" % (f["kind"], cx, cz))
    for h in HAZARDS:   # never on the Uplink route (a pour is a strip across its lane, tested by its corners and middle)
        pts = [(h["x"], h["z"])] if h["type"] != "pour" else [(h["x"], h["z"] + dz) for dz in (-h["l"] / 2, 0, h["l"] / 2)]
        reach = h.get("r", h.get("w", 8) / 2)
        for line in UPLINK_ROUTE:
            for a, b in zip(line, line[1:]):
                if any(_seg_dist(px, pz, a, b) < UPLINK_HALF + reach - 1 for px, pz in pts): errs.append("hazard %s touches the Uplink route" % h["id"])
        if math.hypot(h["x"] - WARDEN["x"], h["z"] - WARDEN["z"]) < WARDEN["r"] and h["type"] != "drop": errs.append("hazard %s stands in the Warden disc" % h["id"])
    return errs, len(reached)

def check_overlaps(errs):
    """The pack's real footprints (census) against each other, the decks they would pierce and the Uplink route. A piece hung overhead (y > 6) or a deck's
    own dressing is exempt; the refinery hero's lattice, the line hall's open frame and the slag relief are hollow by design and listed in HOLLOW."""
    HOLLOW = {"Mega_factory_assembly_02", "Ground_04_a", "Steel_refinery_assembly"}   # the refinery hero: its stoves and furnaces stand between the decks that thread it
    ground = [p for p in pieces if p["zone"] not in ("skyline", "uplink_props", "floors") and p["y"] <= 6 and p["piece"] not in HOLLOW and not p["path"].startswith("Protofactor") and not (p["path"].startswith("SailOut/Enemies") and p["zone"] != "wardens_floor" or "colossus" in p.get("role", ""))]
    R = lambda p: (p["x"], p["z"], p["fp"][0], p["fp"][1], -p["rot"] if False else p["rot"])
    for i, a in enumerate(ground):
        for b in ground[i + 1:]:
            if a["zone"] == "uplink_fill" and b["zone"] == "uplink_fill": continue   # the fill tested itself as it went
            if _orect_overlap(R(a), R(b), 2.0): errs.append("pieces %s (%s,%s) and %s (%s,%s) overlap" % (a["piece"], a["x"], a["z"], b["piece"], b["x"], b["z"]))
        for d in decks:
            if d["y"] <= 0 or a.get("h", 99) < d["y"] - 1.5: continue                  # a part lower than the deck stands under it
            x0, z0, x1, z1 = d["rect"]
            if _orect_overlap(R(a), ((x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, d.get("ang", 0)), 2.0): errs.append("piece %s (%s,%s) runs through deck %s" % (a["piece"], a["x"], a["z"], d["id"]))
        for line in UPLINK_ROUTE:
            for u, v in zip(line, line[1:]):
                L_ = math.hypot(v[0] - u[0], v[1] - u[1]); ang_ = math.degrees(math.atan2(v[1] - u[1], v[0] - u[0]))
                if _orect_overlap(R(a), ((u[0] + v[0]) / 2, (u[1] + v[1]) / 2, L_, 8, ang_), 1.0): errs.append("piece %s (%s,%s) stands on the Uplink route" % (a["piece"], a["x"], a["z"]))

def png():
    from PIL import Image, ImageDraw
    S = 1.4; H = int(D * S); im = Image.new("RGB", (int(W * S) + 150, H), (22, 24, 28)); dr = ImageDraw.Draw(im)
    P = lambda x, z: (x * S, H - z * S)
    col = {-15: (122, 59, 46), 0: (85, 85, 85), 8: (217, 164, 65), 16: (95, 180, 216), 24: (150, 120, 220)}
    for n, zn in zones.items():
        if n != "skyline":
            x0, z0, x1, z1 = zn["rect"]; dr.rectangle([P(x0, z1), P(x1, z0)], outline=(110, 110, 110)); dr.text((P(x0, z1)[0] + 3, P(x0, z1)[1] + 2), n, fill=(170, 170, 170))
    for p in pieces:
        fw, fd = p["fp"]; poly = [P(*c) for c in corners(p["x"] - fw / 2, p["z"] - fd / 2, p["x"] + fw / 2, p["z"] + fd / 2, p["rot"])]
        dr.polygon(poly, fill=(42, 45, 51) if p["zone"] == "skyline" else (62, 66, 74), outline=(120, 120, 120))
    for d in sorted(decks, key=lambda d: d["y"]): dr.polygon([P(*c) for c in corners(*d["rect"], d.get("ang", 0))], fill=col.get(d["y"], (200, 170, 120)), outline=(0, 0, 0))
    for r in ramps: dr.line([P(*r["from"][:2]), P(*r["to"][:2])], fill=(235, 235, 235) if r["kind"] == "stairs" else (255, 255, 150), width=3)
    for e in enclosures: dr.polygon([P(*c) for c in corners(*e["rect"], e["ang"])], outline=(255, 140, 60), width=3); dr.text(P(e["rect"][0] + 4, e["rect"][3] - 4), "enclosed: " + e["id"], fill=(255, 170, 90))
    wx, wz, wr = WARDEN["x"], WARDEN["z"], WARDEN["r"]; dr.ellipse([P(wx - wr, wz + wr), P(wx + wr, wz - wr)], fill=(107, 35, 48), outline=(255, 79, 154), width=3); dr.text(P(wx - 15, wz), "Warden", fill=(255, 255, 255))
    for s in war_line: x, y = P(s["x"], s["z"]); dr.rectangle([x - 4, y - 4, x + 4, y + 4], fill=(255, 106, 61))
    for line in UPLINK_ROUTE: dr.line([P(*q) for q in line], fill=(80, 220, 255), width=2)
    for q in uplink["drones"]: x, y = P(q["x"], q["z"]); dr.ellipse([x - 3, y - 3, x + 3, y + 3], outline=(255, 70, 70))
    for q in uplink["screens"]: x, y = P(q["x"], q["z"]); dr.rectangle([x - 3, y - 3, x + 3, y + 3], fill=(255, 60, 60))
    for r in relays: x, y = P(r["x"], r["z"]); dr.polygon([(x, y - 8), (x - 7, y + 6), (x + 7, y + 6)], fill=(255, 255, 255))
    for s in sabotage: dr.ellipse([P(s["x"] - s["r"], s["z"] + s["r"]), P(s["x"] + s["r"], s["z"] - s["r"])], outline=(255, 79, 154), width=3)
    x, y = P(spec["insert"]["x"], spec["insert"]["z"]); dr.text((x + 8, y - 6), "insert", fill=(255, 79, 154))
    lx = int(W * S) + 10
    for i, (c, l) in enumerate(((col[-15], "-15 pit"), (col[8], "8 m deck"), (col[16], "16 m high deck"), ((235, 235, 235), "stairs"), ((255, 255, 150), "ramp"), ((150, 120, 220), "24 m top deck"), ((80, 220, 255), "Uplink route"), ((255, 255, 255), "relay"), ((255, 60, 60), "State screen"))):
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
    print("FoundryV2Layout.json:", len(decks), "decks,", len(ramps), "ramps,", len(pieces), "pieces; bare 40 m strips beside the route, canyon and insertion: %d before the plug pass, %d after (%d parts set); png" % (bare_before, bare_after, plugged), PNG)
