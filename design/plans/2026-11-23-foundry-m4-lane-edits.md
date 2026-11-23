# Foundry M4 "Convoy lane": the exact edit list for `foundry.json` (architect, 2026-11-23)

Slice M4 of [2026-11-23-foundry-authored-map.md](2026-11-23-foundry-authored-map.md) (section 2: the map, the route, "What makes it tight", the lint rules; section 4: the fun criteria). Rule rows: [GDD-D194](../../decisions/gdd-decisions.md) (Accepted: fixed map, 24 m lane, six crew-fired hazards, drops crush drones under 20 m), [GDD-D195](../../decisions/gdd-decisions.md) (the Convoy thread's: doors, hazard rules; the dock crane deck stays over the truck), [GDD-D183](../../decisions/gdd-decisions.md) (1b beats, covered bay, walled dock, cover every 60 to 80 m), GDD-D164 (gallery legs: charge only), GDD-D165 (pool numbers, credit). Grounds: `design/city-planning.md` s12 (streets, rail, stops, F1 to F16) and s13 (kit, K-rules); `design/prototypes/hardlight-tdd.md` s4, s10; TDD-D52 (voxels are the truth). Art ids from the two plans (not re-queried): ASSET-079/081 (kit set f), ASSET-085 (`ladle-gantry`, `state-booth`), ASSET-095 (pipes), ASSET-096 (`conveyor-gallery`), ASSET-097 (`yard-gantry`, cranes), ASSET-098 (war works), ASSET-099 (`bund-wall`, `height-gate`). Read from G's tip (`/home/kr0/Developer/Metr0niks-fk-g`, same as main for these files); no shell here, so no `git fetch`, `lore:ask` or `art:find` was run (queries listed at the end).

## 0. Plan (the BOARD row's short form)

- **What changes:** `unity/Assets/Hardlight/Resources/Maps/foundry.json` only (lots, prims, ext): walls that make every lane street 24 m, a 16 m choke at or just past each beat, 12 side openings in 11 pockets or back streets each with a spawn door, stop bays, cover niches, the bund wall and its two gates, the toothed bay roof, three flank perches, the H1 to H6 props and trigger spots, `ext.hazards` (7 records) and `ext.doors` (11 records).
- **Tests that prove it:** M3's map lint on the edited file (section 7 lists every check and where it bites), `FoundryMapTests`, the 1b Convoy suites that read the map, the Foundry goldens re-recorded with a cause line; `FoundryMapBakeTests` converted (section 9).
- **Claims:** implementer: `Resources/Maps/foundry.json` (blocks `lots`, `prims`, `ext.convoy`, `ext.stops`, `ext.ambush`, `ext.layout`, new `ext.hazards`, new `ext.doors`, and two `kitPieces` items, K1), `Gen/Tests/FoundryMapBakeTests.cs` (conversion), `Gen/Tests/FoundryMapLintTests.cs` (append only, once M3 has landed it), `Net/HlBuild.cs` (protocol line). Juicer: none (no Player-moment view in M4; props and feel are M5's). Not touched: `strike`, `uplink` items (M7), `Sim/*`, `Gen/*.cs`.
- **Out of scope:** hazard rules, doors' spawn logic, the clock (Convoy thread, GDD-D195); props art and feel (M5 juicer, art-director); M7 mission spots; M6 kit placement beyond the two K1 items.
- **Player moment** (section 4): the truck rolls down a street you read in one glance, walls both sides, two or three gaps where the State comes in, something hot hanging over each gap; you hold at the gap, let them bunch in the pocket, shoot the latch.
- **Fun criteria** (section 4, game-feel grades on the verifier's numbers, seeds 4 to 13 on the fixed map): solo ace with pointers delivers 4 of 10 or more; 60% or more of enemies reach the truck through a designed opening; each hazard fires in half the hand-played runs or more and kills 3 or more on a bunched wave; no enemy spawns on the lane side of a wall; one capture per act shows lane, gap and hazard from the chase camera; a delivered solo run takes 10 to 12 min. Plus M4's own: every lint check in section 7 green.
- **Unity:** builders load `metr0niks-unity` and `unity:unity-cli` (compile, `npm run utest -- --changed`). No new package. Protocol main + 1 at landing.
- **Specialists:** city-planner (layout review, **must**, checklist in section 11); game-feel (build mode on the verifier's per-act captures after M4, with M5 the gate); playtester (captures and one hand run on the walled lane); exploit-hunter: plan mode on the perches and dead spaces (section 12, items 9 and 10), build mode with M5; narrative-consistency: none.

## 1. Conventions

- **Coordinates:** metres, x east, z north, origin south-west, 600 x 480. A rect is `[x0,z0,x1,z1]`, half-open. Heights: y 0 is the ground row (the bake's prims write the floor paint at y -1).
- **Prims** are listed as `(x0,y0,z0,x1,y1,z1,Ink)`. Write each as `{"kind": "box", "ink": "Ink", "x": x0, "y": y0, "z": z0, "w": x1-x0, "h": y1-y0, "d": z1-z0}`. **Append** new prims after the last prim in file order (the file's last word on a cell); delete removed prims by exact match. Inks are `Gen/Ink.cs` names: walls `Slate` (yard wall, hall-front line, 8 m), `Rust` (container wall 6 m on the embankments; slag-trench wall 8 m), `Stone` (bund 6 m, low wall 3 m), posts `Ochre` (8 m, the hazard-band colour, F14).
- **Lots** use FoundryKitShapes ids. New solid set pieces use `foundry/block/<ink>-w-d-h` (ink lower case). **Never a second `foundry/stack/...` lot**: `Facts()` sets `ChimneyFall` from every `stack` lot, so a second one would overwrite the Sabotage chimney's fall (site 2). H3's stack is a `block`.
- **Wall depth:** every lane wall stands outside the 24 m street, 2 m thick. Street centre lines: run z 66 (street z 54 to 78), spine x 416 (x 404 to 428), avenue z 116 (z 104 to 128), canyon x 200 (x 188 to 212), north street z 305 (z 293 to 317), apron street z 184 (z 172 to 196). Lane band 16 m, truck lane 8 m (unchanged).
- **Arcs:** the route is 1b's: (76,66) (416,66) (416,116) (200,116) (200,305) (416,305) (416,184) (532,184), fillet R 24, 1,186 m. Filleted arcs (what `FoundryMapMissions` and the sim's truck arc measure): fillet P1 316 to 354, P2 356 to 393, P3 561 to 599, P4 740 to 778, P5 946 to 984, P6 1056 to 1094; weigh-gate 60, furnace 130, rail 254, barricade 397, checkpoint 2 561, plate 814, refuel 910, spill 1002, quay 1134, dock 1186. Door `routeM` uses these. Cover ids keep the bake's **polyline** metre (`m` token, as 1b's `CoverId` wrote them: m = arc with no fillet saving).
- **Legs** are numbered as `ext.ambush` numbers them: leg n runs from stop n to stop n+1 (0 depot to weigh-gate ... 8 quay gate to dock).
- **Inner corners:** at each of the six fillets the two inner walls stop 4 m short of the street corner and a 2 x 2 block joins them diagonally, so every wall cell centre stays 16 m or less from the fillet's centre (outside the band). Outer corners stay square.
- **Cover niche:** a cover block's inner face is 8 m off the centreline and the wall is at 12 m, which leaves 3 m behind a 1 m block: less than a mech (3.1 m, the Convoy plan). So behind every lane cover block the wall steps out 4 m for 16 m (a niche: back wall plus two returns). The street is 28 m at a niche (lint exception, section 7).
- **Stop bay:** a recess at most 40 x 14 m open to the lane, holding a stop's posts or ring (lint exception: neither an opening nor a pocket).
- **Door record:** `pos` is the spawn spot at the back of its pocket or back street, `facing` points at the lane (0 +x, 1 -x, 2 +z, 3 -z), `mouth` is the 8 x 6 m rect in front of the door inside the pocket (Convoy: walkers spawn within 6 m of it), `hatchY` is 2 m over the wall or face it sits in, `routeM` is the filleted arc of its opening's centre. Enemies then cross the pocket, under its hazard, to the opening.
- **Hazard record:** `stop` is the leg index (as `ambush.leg`); `trigger` [x,y,z] is the latch or hook, placed to be shot from the lane band; no `armour` (the sim's `HazardTripHp` 40 applies; see conflict 2); pours carry no `door`; drops carry `door` only when their rubble seals it.

## 2. Removals and moves (do these first)

| # | Block | Remove (exact) | Add instead |
| --- | --- | --- | --- |
| X1 | lots | `foundry/cover/rust-left-skip-w12-d1-h4-m210` (280,74,0) | `foundry/cover/rust-right-skip-w12-d1-h4-m212` (282,57,0): to the south side, freeing the north wall for the A1 pocket |
| X2 | lots | `foundry/cover/rust-left-skip-w12-d1-h4-m846` (245,313,0) | `foundry/cover/rust-left-skip-w12-d1-h4-m831` (230,313,0): off the plate gate's mouth |
| X3 | lots | `foundry/cover/rust-right-w12-d1-h4-m916` (315,296,0) | `foundry/cover/rust-right-w12-d1-h4-m911` (310,296,0): clear of the C1 bridge tower |
| X4 | lots | `foundry/cover/rust-left-w12-d1-h4-m980` (379,313,0) | `foundry/cover/rust-right-w12-d1-h4-m971` (370,296,0): off the east-lane gate's mouth |
| X5 | lots | `foundry/cover/rust-left-skip-w12-d1-h4-m1190` (468,192,0) | `foundry/cover/rust-left-skip-w12-d1-h4-m1166` (444,192,0): off the alcove opening |
| X6 | lots | `foundry/pipe/w144-d4-h4` (199,326,0) | `foundry/pipe/w47-d4-h4` (199,326,0) and `foundry/pipe/w53-d4-h4` (290,326,0): the pipe ends at the plate pocket's walls |
| X7 | prims | `Slate` x 168, y 0, z 40, w 16, h 7, d 10 and `AwnRed` x 168, y 7, z 40, w 16, h 1, d 10 (the scale house) | `(168,0,48,184,7,58,Slate)`, `(168,7,48,184,8,58,AwnRed)`: the scale house becomes the weigh-gate choke's south post (4 m into the street) |
| X8 | prims | the plate store gantry: `Rust` (246,0,285) w2 h12 d2, `Rust` (274,0,285) w2 h12 d2, `Rust` (246,0,323) w2 h12 d2, `Rust` (274,0,323) w2 h12 d2, `Ochre` (246,12,285) w30 h2 d40 (its deck stood over the north street's band) | legs `(250,0,321,252,12,323,Rust)`, `(284,0,321,286,12,323,Rust)`, `(250,0,357,252,12,359,Rust)`, `(284,0,357,286,12,359,Rust)`; deck `(250,12,321,286,14,359,Ochre)`: over the plate pocket, a flank perch off the lane |
| X9 | kitPieces (K1, M6's block: coordinate) | `e/YardGantry` at (246,285), `e/YardGantryBridge` at (246,318,y14) | `e/YardGantry` x 250, z 321, rect [250,321,286,359], boxes [250,0,321,252,12,323, 284,0,321,286,12,323, 250,0,357,252,12,359, 284,0,357,286,12,359, 250,12,321,286,14,359] (skin 1 kept); `e/YardGantryBridge` x 250, z 350, y 14, rect [250,350,286,355], boxes [250,14,350,286,19,355], holders [250,13,356,285,13,356] |

Cover lots keep their place in the `lots` list (route order), so `FoundryLevel.Cover` keeps route order.

## 3. Act 1 (depot to the furnace gate, arc 0 to 150): legs 0, 1 and the start of 2

Run street z 54 to 78 from x 112 (the depot yard 64 to 112 stays open, as 1b). Section 2 put the south container wall at z 40 to 42; that is 36 m to the north wall at z 78, so the 24 m wall goes at z 52 to 54 and z 40 to 42 becomes the back wall of the stop bays.

**North wall (Slate, 8 m):**
- `(112,0,78,178,8,80,Slate)`: closes the west road's mouth (x 118 to 142); the west road stays reachable through the scrap yard and the gallery apron (F5, lint L9).
- Niche for the furnace plaza cover (184,74): `(178,0,78,180,8,84,Slate)`, `(178,0,82,198,8,84,Slate)`, `(196,0,78,198,8,84,Slate)`.
- `(198,0,78,222,8,80,Slate)` (the 1b bay's shed wall, x 194 to 218 at z 76 to 78, stands just inside it, unchanged).
- **Opening O1, the connector, x 222 to 238 (16 m), leg 2.** Section 2 put it at x 188 to 212; the 1b bay's shed wall blocks that line, so the connector's traffic comes east under the gallery and out east of the bay, under vats 3 and 4.

**South wall (Rust, 6 m):**
- `(112,0,52,126,6,54,Rust)`.
- **Weigh-gate stop bay** x 128 to 168, z 42 to 54 (posts (129,48), (167,53) inside): `(126,0,40,170,6,42,Rust)`, `(126,0,42,128,6,54,Rust)`, `(168,0,42,170,6,48,Rust)`. The moved scale house (X7) closes its east side.
- `(184,0,42,190,6,54,Rust)` (filler between the scale house and the furnace bay).
- **Furnace stop bay** x 190 to 230, z 42 to 54 (posts (210,47), (228,46)): `(184,0,40,232,6,42,Rust)`, `(230,0,42,232,6,54,Rust)`. The plaza cover (184,57) has the bay behind its east 2 m only (section 12, item 13).

**Chokes (Ochre, 8 m):**
- **C1, weigh-gate**, x 168 to 184, arc 92 to 108 (32 m past the truck spot): south post is the moved scale house (z 48 to 58); north `(168,0,74,184,8,78,Ochre)`. Clear z 58 to 74 = 16 m. The capture ring (170,66) r 12 now holds inside the gate (section 12, item 12).
- **C2, furnace gate far mouth**, x 218 to 222, arc 142 to 146: `(218,0,54,222,8,58,Ochre)`, `(218,0,74,222,8,78,Ochre)`.

**Furnace bay roof, toothed** (the 1b slab `foundry/convoybay/slate-w24-d22-h2` (194,56,y12) stays: the drone "no Los from 10 m over the roof" test keeps it). Add three teeth at the hall pitch (`ToothH` 3, `ToothD` 4, `ToothPitch` 8), each across the bay: `foundry/block/rust-w4-d22-h3` at (194,56,y14), (202,56,y14), (210,56,y14). Flat roof between teeth is 4 m and the tooth tops are 4 m: under the walk test's footprint, so nothing on the roof is standable (L3). The crane hook (230,66) stays open to the sky.

**Flank perch:** the existing site-1 gallery deck (x 170 to 230, z 82 to 94, top 14) is behind the north wall, 16 to 28 m off the centreline: jet-reachable over the 8 m wall, never over the band. No edit.

**Hazard H1** (gallery ladles; vat 3 of Sabotage site 1; the legs stay D164): pour into the gallery apron behind O1, where the connector's walkers pass to reach the opening. Record in section 5.

**Door D1** (connector back street): in the avenue wall's south face at the connector's line, facing south. The gallery apron (x 142 to 250, z 80 to 102) is a back street, not a pocket: it has D1, opening O1 and its west end on the west road.

## 4. Act 2 (furnace gate to checkpoint 2, arc 150 to 561): rest of leg 2 and leg 3

**Run, x 232 to 428:**
- South `(232,0,52,278,6,54,Rust)`; niche for cover X1 (282,57): `(278,0,48,280,6,54,Rust)`, `(278,0,48,298,6,50,Rust)`, `(296,0,48,298,6,54,Rust)`; `(298,0,52,324,6,54,Rust)`.
- **Rail crossing stop bay** x 326 to 342, z 42 to 54 (posts (330,47), (340,48)): `(324,0,40,326,6,54,Rust)`, `(324,0,40,342,6,42,Rust)`.
- **Opening O2, the spur south mouth, x 342 to 358 (16 m), leg 3:** the train's path (the train rests z 34 to 98, shunts south then west). No door; enemies are never sent across it (Convoy: half-waves from one side).
- **Signal box ring bay** x 358 to 378, z 40 to 54 (ring (368,48) r 8): `(358,0,38,380,6,40,Rust)`, `(378,0,38,380,6,54,Rust)`.
- `(380,0,52,428,6,54,Rust)`; the run's east stub is closed by the spine's east wall below.
- North `(238,0,78,342,8,80,Slate)`; **opening O3, the spur north mouth, x 342 to 358 (16 m), leg 3**; `(358,0,78,400,8,80,Slate)`; P1 chamfer `(400,0,80,402,8,82,Slate)`.
- **C3, rail crossing**, posts either side of the spur band, arc 262 to 266 and 282 to 286: `(338,0,54,342,8,58,Ochre)`, `(338,0,74,342,8,78,Ochre)`, `(358,0,54,362,8,58,Ochre)`, `(358,0,74,362,8,78,Ochre)`.

**Spur north pocket** x 342 to 358, z 80 to 102 (16 x 22; the train's north end rests in it until the crossing clears): `(340,0,80,342,8,102,Slate)`, `(358,0,80,360,8,102,Slate)`; back is the avenue's south wall. **Door D2** (the rail crossing's half-wave door). **Hazard H2a** (wall ladle).

**Spine north, x 404 to 428, z 78 to 104:** west `(402,0,82,404,8,100,Slate)`; P2 chamfer `(400,0,100,402,8,102,Slate)`; east (also closes the run's east stub and the avenue's east stub) `(428,0,52,430,8,130,Slate)`. **C4, the spine gate**, z 88 to 92, arc 352 to 356: `(404,0,88,408,8,92,Ochre)`, `(424,0,88,428,8,92,Ochre)`. The barricade (388,116) sits about 41 m past it (the two fillets leave no 20 m spot).

**Avenue, x 148 to 400 (street z 104 to 128):**
- South `(148,0,102,232,8,104,Slate)`; niche for the checkpoint plaza cover (236,107): `(232,0,98,234,8,104,Slate)`, `(232,0,98,252,8,100,Slate)` (its east return is the A1 pocket's west wall); `(252,0,102,258,8,104,Slate)`; **opening O4, the avenue alley, x 258 to 266 (8 m), leg 3**; `(266,0,102,400,8,104,Slate)` (over the disused spur paint at x 342 to 358; section 12, item 11).
- **A1 pocket** x 252 to 288, z 80 to 102 (36 x 22, holds ambush (256,86)): `(250,0,80,252,8,104,Slate)`, `(288,0,80,290,8,102,Slate)`. **Door D3. Hazard H2b** (wall ladle over the alley).
- North `(148,0,128,188,8,130,Slate)` (the stub's north side); **checkpoint 2 stop bay** x 213 to 252, z 128 to 140 (posts (216,132), (242,135); H0's front at z 140 closes it): `(252,0,128,254,8,140,Slate)`; `(254,0,128,306,8,130,Slate)`; niche for cover m490 (310,124): `(306,0,128,308,8,134,Slate)`, `(306,0,132,326,8,134,Slate)`, `(324,0,128,326,8,134,Slate)`; `(326,0,128,428,8,130,Slate)`.
- The plan's "two avenue alleys at x 250 and x 340" become O4 (avenue) and O3 (the run's spur mouth, x 342 to 358): leg 3 already holds O2, and a fourth opening breaks L5.

**Checkpoint 2** (truck (224,116), ring (200,150) r 8, unchanged):
- **The stub pocket** (the west road's approach) x 148 to 184, z 104 to 128 (36 x 24): `(146,0,102,148,8,130,Slate)`; its gate (**opening O5, x 184 to 188, z 108 to 124, 16 m, leg 4**): `(184,0,104,188,8,108,Ochre)`, `(184,0,124,188,8,128,Ochre)`. **Door D4.**
- **The slag-run stack (H3):** lot `foundry/block/rust-w8-d8-h40` at (164,130,y0), 40 m, behind the stub's north wall. Its fall rect is the stub pocket; its rubble seals D4 (record in section 5). Sniper check: the line from SniperSpot (102,26,180) to the ring passes z 158 to 161 at x 164 to 172, north of the stack.
- **C5, the canyon mouth**, z 132 to 136, arc 591 to 596 (32 m past the truck spot): `(188,0,132,192,8,136,Ochre)`, `(209,0,132,213,8,136,Ochre)`.
- Plaza rect (`ext.stops[4].plaza`) to the 40 x 36 stop area `[212,104,252,140]` (section 6).

## 5. Act 3 (checkpoint 2 to the dock, arc 561 to 1186): legs 4 to 8

**Canyon street, x 188 to 212, z 130 to 293 (leg 4):**
- West, low (Stone, 3 m, keeps the 1b sniper lane onto the ring): `(186,0,130,188,3,138,Stone)`; niche for cover m636 (191,140): `(182,0,136,184,3,156,Stone)`, `(184,0,136,186,3,138,Stone)`, `(184,0,154,186,3,156,Stone)`; `(186,0,154,188,3,168,Stone)`.
- West, full: `(186,0,168,188,8,236,Slate)`; **opening O6, the cross alley, z 236 to 244 (8 m), leg 4**; `(186,0,244,188,8,293,Slate)`.
- **Alley pocket** x 148 to 186, z 226 to 254 (38 x 28; the shed's north face is at z 224): `(146,0,224,148,8,256,Slate)`, `(146,0,224,186,8,226,Slate)`, `(146,0,254,188,8,256,Slate)`. **Door D5.**
- **Canyon hopper (H5)** over the alley mouth, standing on the wall: lot `foundry/block/rust-w10-d16-h6` at (178,232,y12) and legs `foundry/block/rust-w2-d2-h4` at (186,232,y8) and (186,246,y8). Its top (18 m, x 178 to 188) is 12 m or more off the centreline: a flank perch, not over the band.
- East (Slate 8 m): `(212,0,140,214,8,206,Slate)`; niche for cover m706 (208,210): `(216,0,206,218,8,226,Slate)`, `(212,0,206,216,8,208,Slate)`, `(212,0,224,216,8,226,Slate)`; `(212,0,226,214,8,289,Slate)`; P4 chamfer `(214,0,289,216,8,291,Slate)`.
- **Conveyor gallery, the canyon flank perch** (beside the lane, never over it; 16 m off the centreline, outside the truck ring): deck lot `foundry/block/deck-w4-d136-h2` at (214,146,y12) (x 214 to 218, z 146 to 282, top 14); legs `foundry/block/rust-w2-d2-h12` at (216,146), (216,170), (216,194), (216,236), (216,260), (216,280), all y 0 (none in the niche).
- **North street's west stub gate (opening O7, x 186 to 188, z 297 to 313, 16 m, leg 4):** `(184,0,293,188,8,297,Ochre)`, `(184,0,313,188,8,317,Ochre)`. The stub (x 118 to 188, z 293 to 317) is a back street to the west road and the smelter gate (Sabotage site 2's entry stays reachable, L9). **Door D6.**

**North street, x 188 to 430 (legs 4 to 6):**
- North, the **bund wall** (Stone 6 m, z 317 to 319): `(156,0,317,228,6,319,Stone)`; niche for cover X2 (230,313): `(226,0,317,228,6,323,Stone)`, `(226,0,321,246,6,323,Stone)`; `(248,0,317,256,6,319,Stone)`; **opening O8, the plate store gate, x 256 to 272 (16 m), leg 5**; `(272,0,317,288,6,319,Stone)`; `(290,0,317,372,6,319,Stone)`; **opening O9, the east-lane gate, x 376 to 392 (16 m), leg 6**: posts `(372,0,317,376,8,319,Ochre)`, `(392,0,317,396,8,319,Ochre)`; `(396,0,317,428,6,319,Stone)`.
- **Plate store pocket** x 248 to 288, z 319 to 359 (40 x 40; the war works parts yard W1 stands in it as solid cover, ASSET-098): `(246,0,317,248,8,361,Slate)`, `(288,0,317,290,8,361,Slate)`, `(246,0,359,290,8,361,Slate)`; the gantry (X8, X9) stands over it at 12 to 14 m (a flank perch 16 m or more off the centreline). **Door D7. Hazard H4.**
- South (Slate 8 m, z 291 to 293): `(216,0,291,264,8,293,Slate)`; **opening O10, x 264 to 272 (8 m), leg 5**; `(272,0,291,306,8,293,Slate)`; niche for cover X3 (310,296): `(306,0,287,308,8,293,Slate)`, `(306,0,287,326,8,289,Slate)`, `(324,0,287,326,8,293,Slate)`; `(326,0,291,366,8,293,Slate)`; niche for cover X4 (370,296): `(366,0,287,368,8,293,Slate)`, `(366,0,287,386,8,289,Slate)`, `(384,0,287,386,8,293,Slate)`; `(386,0,291,400,8,293,Slate)`; P5 chamfer `(400,0,289,402,8,291,Slate)`.
- **South pocket S5** x 260 to 285, z 271 to 291 (25 x 20, between halls H2 and H3): `(258,0,269,260,8,291,Slate)`, `(285,0,269,287,8,291,Slate)`, `(258,0,269,287,8,271,Slate)`. **Door D8.**
- **C6, past the plate store marker**, x 276 to 280, arc 830 to 834: `(276,0,293,280,8,297,Ochre)`, `(276,0,313,280,8,317,Ochre)`.
- **East lane** (x 372 to 396, north to the spire): a back street behind O9. Door house (a State shed) `(396,0,326,404,8,342,Slate)`. **Door D9.**

**Spine south, x 404 to 428, z 172 to 317 (legs 6, 7):**
- West `(402,0,172,404,8,256,Slate)`; niche for cover m1050 (407,260): `(398,0,256,404,8,258,Slate)`, `(398,0,256,400,8,276,Slate)`, `(398,0,274,404,8,276,Slate)`; `(402,0,276,404,8,289,Slate)`.
- East, the **slag-trench wall** (Rust 8 m): `(428,0,200,430,8,226,Rust)`; **opening O11, the margin pocket, z 226 to 242 (16 m), leg 7**; `(428,0,242,430,8,319,Rust)` (also closes the north street's east stub at the P5 corner); P6 chamfer `(430,0,198,432,8,200,Slate)`.
- **Margin pocket** x 430 to 444, z 210 to 250 (14 x 40; the first east hall's west face is its back): `(430,0,208,444,8,210,Rust)`, `(430,0,250,444,8,252,Rust)`. The spill valves move inside it (section 6). **Door D10. Hazard H6.**
- **C7, past the slag spill marker**, z 250 to 254, arc 1010 to 1014: `(404,0,250,408,8,254,Ochre)`, `(424,0,250,428,8,254,Ochre)`.

**Quay apron street, x 432 to 508, z 172 to 196 (legs 7, 8):**
- North (Slate 8 m): `(432,0,196,440,8,198,Slate)`; niche for cover X5 (444,192): `(440,0,196,442,8,202,Slate)`, `(440,0,200,460,8,202,Slate)`, `(458,0,196,460,8,202,Slate)`; **opening O12, the war works alcove, x 460 to 476 (16 m), leg 7**; `(476,0,196,508,8,198,Slate)` (meets the dock bay's west wall).
- South, on the rail embankment (Rust 6 m): `(402,0,170,508,6,172,Rust)`.
- **Alcove back street** x 432 to 508, z 198 to 206 plus the alcove cut (x 455 to 479, z 206 to 226, slice G's): **Door D11.**
- **C8, past the quay gate**, x 484 to 488, arc 1138 to 1142: `(484,0,172,488,8,176,Ochre)`, `(484,0,192,488,8,196,Ochre)`.

**Dock:** unchanged: 1b's walled bay (x 508 to 556, z 168 to 204), its two 16 m gates and the crane deck over the truck (GDD-D195: the one standable piece over the lane). No door (1b's gate picker).

## 6. `ext` edits

**`ext.hazards` (new list, appended after `kitPieces`).** Every area is off the lane band and every ring, and 4 m or more from the 8 m truck lane (F13):

```json
"hazards": [
  {"id": "H1", "kind": "pour", "stop": 2, "trigger": [218,18,88], "rects": [214,83,230,89], "missions": "convoy"},
  {"id": "H2a", "kind": "pour", "stop": 3, "trigger": [350,10,102], "rects": [342,84,358,100], "missions": "convoy"},
  {"id": "H2b", "kind": "pour", "stop": 3, "trigger": [262,10,103], "rects": [252,82,288,100], "missions": "convoy"},
  {"id": "H3", "kind": "drop", "stop": 4, "trigger": [168,12,130], "rects": [148,104,184,128], "door": "D4", "blocks": [164,0,104,8,6,24], "missions": "convoy"},
  {"id": "H5", "kind": "pour", "stop": 4, "trigger": [186,13,240], "rects": [160,234,186,246], "missions": "convoy"},
  {"id": "H4", "kind": "drop", "stop": 5, "trigger": [264,11,327], "rects": [248,321,272,333], "blocks": [256,0,323,12,4,6], "missions": "convoy"},
  {"id": "H6", "kind": "pour", "stop": 7, "trigger": [434,2,230], "rects": [430,210,444,250], "missions": "convoy"}]
```

| Id | Prop | Trigger (shot from) | Area, and its check | Act |
| --- | --- | --- | --- | --- |
| H1 | vat 3 of the gallery (216 to 220, z 86 to 90, deck 14) | its hook, from the run over the 8 m wall | 6 m pool across the gallery apron where the connector's walkers turn for O1; z 83 to 89 vs band z 58 to 74 | 1 |
| H2a | wall ladle on the avenue wall's back face | the latch at 10 m, seen from the run through O3 | the spur pocket; 37 m from the signal box ring | 2 |
| H2b | wall ladle over O4 | the latch at 10 m on the avenue wall top | the A1 pocket; z 82 to 100 vs band z 108 to 124 | 2 |
| H3 | the 40 m slag-run stack (164 to 172, z 130 to 138) | its base latch at 12 m, over the stub's north wall, from checkpoint 2 | fall rect = the stub pocket, 19 m or more off the band, nowhere near the ring (200,150); 8 x 6 x 24 rubble across the stub seals D4 | 2 |
| H5 | the canyon hopper (X: lot above) | its gate at 13 m | the alley pocket; x 160 to 186 vs band x 192 to 208 | 3 |
| H4 | the plate stack under the moved gantry | the gantry hook at 11 m, seen through O8 over the 6 m bund | the pocket's approach to O8, z 321 to 333 vs band z 297 to 313; the stack lands as 12 x 4 x 6 cover that does not seal D7 | 3 |
| H6 | the three spill valves on the pocket floor | the middle valve, through O11 | the margin pocket, x 430 to 444 vs band x 408 to 424 (12 s: conflict 3) | 3 |

H2 is one hazard with two ladles, so two records (conflict 4).

**`ext.doors` (new list, after `hazards`):**

```json
"doors": [
  {"id": "D1", "pos": [200,0,101], "facing": 3, "mouth": [196,94,204,100], "hatchY": 10, "routeM": 154},
  {"id": "D2", "pos": [350,0,101], "facing": 3, "mouth": [346,94,354,100], "hatchY": 10, "routeM": 274},
  {"id": "D3", "pos": [287,0,91], "facing": 1, "mouth": [281,87,287,95], "hatchY": 10, "routeM": 523},
  {"id": "D4", "pos": [148,0,116], "facing": 0, "mouth": [148,112,154,120], "hatchY": 10, "routeM": 586},
  {"id": "D5", "pos": [148,0,240], "facing": 0, "mouth": [148,236,154,244], "hatchY": 10, "routeM": 699},
  {"id": "D6", "pos": [172,0,316], "facing": 3, "mouth": [168,310,176,316], "hatchY": 8, "routeM": 754},
  {"id": "D7", "pos": [248,0,344], "facing": 0, "mouth": [248,340,254,348], "hatchY": 10, "routeM": 818},
  {"id": "D8", "pos": [272,0,271], "facing": 2, "mouth": [268,271,276,277], "hatchY": 10, "routeM": 826},
  {"id": "D9", "pos": [395,0,334], "facing": 1, "mouth": [389,330,395,338], "hatchY": 10, "routeM": 938},
  {"id": "D10", "pos": [443,0,230], "facing": 1, "mouth": [437,226,443,234], "hatchY": 14, "routeM": 1031},
  {"id": "D11", "pos": [455,0,210], "facing": 0, "mouth": [455,207,461,213], "hatchY": 22, "routeM": 1122}]
```

| Door | Opening it serves (leg) | Pocket or back street | Hazard over the way out |
| --- | --- | --- | --- |
| D1 | O1 connector (2) | gallery apron (back street) | H1 |
| D2 | O3 spur north mouth (3) | spur pocket 16 x 22 | H2a |
| D3 | O4 avenue alley (3) | A1 36 x 22 | H2b |
| D4 | O5 stub gate (4) | stub 36 x 24 | H3 (seals D4) |
| D5 | O6 cross alley (4) | alley 38 x 28 | H5 |
| D6 | O7 north street west stub gate (4) | west stub (back street) | none |
| D7 | O8 plate gate (5) | plate pocket 40 x 40 | H4 |
| D8 | O10 south alley (5) | S5 25 x 20 | none |
| D9 | O9 east-lane gate (6) | east lane (back street) | none |
| D10 | O11 margin (7) | margin 14 x 40 | H6 |
| D11 | O12 alcove (7) | alcove back street | none |

O2 (the spur's south mouth) has no door: it is the train's path. The dock keeps 1b's gate picker. Legs 0, 1, 8 have no door; the Convoy rule then takes the next door ahead (D1 serves the weigh-gate's "drop from beyond the choke": C1 ends at arc 108, D1 opens at 154).

**`ext.convoy`:** `"valves": [434,0,214,434,0,230,434,0,246]` (inside the margin pocket; were x 432, z 210/230/250, two of them in the pocket's walls); `"gantryHook": [264,14,327]`; `"liftPockets": [264,0,327,300,0,348,306,24,269]` (first pocket under the new gantry). Everything else unchanged (route, branchB, fork, rejoin, barricade, train, craneHook, podPads, depot, dock, pickup, dockGates, deckSpot).

**`ext.stops`:** kind, name, x, z, controls unchanged (L15). Plazas follow the walls (F4; conflict 6): weigh-gate `[128,42,168,78]`, furnace gate `[190,42,230,78]`, rail crossing `[326,42,342,78]`, checkpoint 2 `[212,104,252,140]`, plate store `[228,293,292,317]`, refuel `[324,293,388,317]`, slag spill `[404,242,428,286]`, quay gate `[448,172,492,196]`; depot and dock unchanged. Posts unchanged; four skipped stops have posts inside or behind new walls (conflict 1).

**`ext.ambush`** (re-seat the entries the walls enclose; the rest unchanged): leg 3 side 1 (378,96) to (350,0,92); leg 3 side -1 (378,136) to (270,0,91); leg 4 side -1 (220,213) to (172,0,305); leg 5 side 1 (308,333) to (252,0,344); leg 5 side -1 (308,279) to (272,0,281); leg 6 side 1 (402,325) to (384,0,334); leg 6 side -1 (394,279) to (384,0,330); leg 7 side -1 (396,212) to (437,0,230). Keep `cover` values.

**`ext.layout`:** `"stateRects": [168,48,184,58,490,415,534,459]` (the scale house moved).

**`_doc`:** replace "Baked once ... edit it by hand from here" with "Hand-authored since slice M4 (design/plans/2026-11-23-foundry-m4-lane-edits.md). The bake (Web/Editor/FoundryBake.cs, Gen/Maps/FoundryMapBake.cs) wrote the first version and is archived; it no longer reproduces this file."

**New lots, appended at the end of `lots`** (after the trench lots, in this order): the three teeth (section 3), the H3 stack, the hopper and its two legs, the gallery deck and its six legs.

## 7. Cover every 60 to 80 m (1b's rule kept)

Inner face 8 m off the centreline, 1 m thick, 4 m tall; a niche behind each lane block. "Skip" marks a gap that crosses an excluded band (stop bays, chokes, openings, the spur, fillets, the barricade), as 1b's scan does; every other gap is 60 to 80 m.

| Block | Lot | Side | Filleted arc | Polyline m | Gap (polyline) |
| --- | --- | --- | --- | --- | --- |
| furnace plaza x2 | (184,74), (184,57) unchanged | both | 112 | plaza | |
| run | X1 (282,57) | S | 212 | 212 | skip |
| avenue | m490 (310,124) unchanged | N | 469 | 490 | skip |
| checkpoint 2 plaza x2 | (236,107), (240,124) unchanged | both | 545 | plaza | |
| canyon | m636 (191,140) unchanged | W | 605 | 636 | skip |
| canyon | m706 (208,210) unchanged | E | 675 | 706 | 70 |
| north street | X2 (230,313) | N | 790 | 831 | skip |
| north street | X3 (310,296) | S | 870 | 911 | 80 |
| north street | X4 (370,296) | S | 930 | 971 | 60 |
| spine | m1050 (407,260) unchanged | W | 998 | 1050 | 79 |
| apron | X5 (444,192) | N | 1104 | 1166 | skip |

X3 and X4 are both on the south: the plate gate and the east-lane gate take the north spots (lint L6 checks spacing, not sides).

## 8. Openings and chokes (the summary the lint reads)

| Leg | Openings (width) | Count |
| --- | --- | --- |
| 0 depot to weigh-gate | none | 0 |
| 1 weigh-gate to furnace | none (the two stop bays are not openings) | 0 |
| 2 furnace to rail | O1 connector (16) | 1 |
| 3 rail to checkpoint 2 | O2 spur south (16, train only), O3 spur north (16), O4 avenue alley (8) | 3 |
| 4 checkpoint 2 to plate | O5 stub gate (16), O6 cross alley (8), O7 west stub gate (16) | 3 |
| 5 plate to refuel | O8 plate gate (16), O10 south alley (8) | 2 |
| 6 refuel to spill | O9 east-lane gate (16) | 1 |
| 7 spill to quay | O11 margin (16), O12 alcove (16) | 2 |
| 8 quay to dock | the dock's two gates (1b) | 0 |

| Beat (arc) | Choke | Arc | Past the beat |
| --- | --- | --- | --- |
| weigh-gate (60) | C1 scale house and north block | 92 to 108 | 32 m |
| furnace gate (130) | C2 bay far mouth | 142 to 146 | 12 m |
| rail crossing (254) | C3 posts both sides of the spur | 262 to 266, 282 to 286 | 8 m |
| barricade (397) | C4 spine gate | 352 to 356 | 41 m before it (the fillets leave no room after) |
| checkpoint 2 (561) | C5 canyon mouth | 591 to 596 | 30 m |
| plate store marker (814) | C6 | 830 to 834 | 16 m |
| slag spill marker (1002) | C7 | 1010 to 1014 | 8 m |
| quay gate (1134) | C8 | 1138 to 1142 | 4 m |
| dock (1186) | the dock's west gate (1b) | 1162 to 1164 | the bay itself |

## 9. Lint: where each rule bites (M3's `FoundryMapLintTests` on the edited file)

M3 has not landed at G's tip (no `FoundryMapLintTests.cs`). M4 lands after M3; the implementer appends the M4-only checks (L11 to L17) to M3's file.

| Id | Rule (section 2, plus M4's) | Where it bites in this edit |
| --- | --- | --- |
| L1 | Lane street 24 m wall to wall, sampled every 4 m. Exceptions to add: stop bays (weigh x 128 to 168, furnace 190 to 230, rail 326 to 342, ring 358 to 378, checkpoint 2 213 to 252: up to 38 m), cover niches (28 m), the 1b furnace bay (18 m between its posts and shed wall), corner fillets | every wall prim; the run's south line moved from section 2's z 40 to z 52 |
| L2 | Every choke 16 m clear | C1 to C8; C4's west post sits at the P1/P2 inner band edge (cell centres 15.5 m from the fillet centre: off band) |
| L3 | Nothing standable over the band (walk test) | the toothed bay roof; the plate gantry moved off the north street (X8); scale-house roof and post tops stop at the band edge; the dock deck is the one allowed exception (GDD-D195) |
| L4 | 12 m headroom over every street | the gallery deck (underside 12) and hopper (12) stand beside streets, not over them |
| L5 | At most 3 openings a leg, each 8 or 16 m | section 8; O2 counts |
| L6 | Cover every 60 to 80 m in the side strips | section 7 table; inner face 8 to 9 m, outer face within 10.5 m (1b's test) |
| L7 | Hazard areas off the band and every ring (and 4 m from the truck lane, F13) | `ext.hazards`, section 6 table |
| L8 | Pockets 40 x 40 or less | spur 16 x 22, A1 36 x 22, stub 36 x 24, alley 38 x 28, plate 40 x 40, S5 25 x 20, margin 14 x 40; back streets (gallery apron, west stub, east lane, alcove strip) are named as back streets, not pockets |
| L9 | Walk from the insertion reaches the terminal, every stop, vault, relay and Strike site (F5) and Pickup | the west road now via the scrap yard and gallery apron; the Pickup via the dock bay's east gate and the quay; site 1's compound is cut by the run walls (M7 re-checks plantability) |
| L10 | F3, F4, F12 as today | F3: route and arcs unchanged. F4: the new plaza rects, with the walls, posts, bay and scale house as fixtures. F12: the disused spur north of z 98 is walled over and the avenue's east part now ends at a wall: the M3 port must count a wall end as an end (city-planner, section 11) |
| L11 | K5: a 16 m choke within 0 to 40 m past each beat (the barricade excepted, C4 before it) | section 8 |
| L12 | Doors: one per opening (O2 excepted), `pos` on a free nav cell, `mouth` all walkable, `routeM` within 2 m of the measured arc of its opening | `ext.doors` |
| L13 | Hazards: kind pour or drop; trigger in line of sight from a lane band cell; a drop's `door` exists and its `blocks` seal that door's way out | `ext.hazards` |
| L14 | Inner-corner chamfers: no wall cell centre within 8 m of the filleted path | the six 2 x 2 infills and the wall ends next to them |
| L15 | Route, stop spots and arcs within 2 m of 1b; `ConvoyLenLo..Hi` 1150 to 1250 | `ext.convoy.route`, `ext.stops` (unchanged) |
| L16 | The checkpoint 2 sniper keeps `Los` to the ring (1b's test) | the canyon's 3 m low wall, z 130 to 168; the H3 stack |
| L17 | Sealed dead space: no spawn picker node in a nav island (until the Convoy door step lands) | section 12, item 9 |

## 10. Bake, protocol, pins, docs

**What the file can no longer reproduce from the bake.** `FoundryMapBake.Json(FoundrySeed)` gives the pre-M4 bytes. After M4 it lacks: every new prim (walls, niches, infills, posts, pockets, door house, the moved scale house and gantry), the removed and replaced cover lots, the split pipe, the teeth, the H3 stack, hopper and gallery deck lots, `ext.hazards`, `ext.doors`, the edited `convoy` (valves, gantryHook, liftPockets), `stops` plazas, `ambush`, `layout.stateRects`, the two K1 `kitPieces` and `_doc`. So:
- `FoundryMapBakeTests.TheCommittedFoundryMap_IsTheBakeByteForByte` and the generator-parity tests (`TheMap_BuildsTheGeneratorsGrid`, `...GivesTheGeneratorsMarksInOrder`, `...MissionLayout`, `...LevelFields`, `...BuildingFacts`, `...ConvoyLevelWithItsDockGatesAndDeck`) are retired with a line naming M4: "the file is hand-authored; the bake is archived".
- Kept, retargeted to the file: `TheMap_IsTheFoundryAndUsesFoundryPiecesOnly`, `TheMap_GivesSliceEsPiecesTaggedSolidOrView`, `TheMap_GivesSliceGsPiecesTaggedSolidViewOrCut`, `TheRunSeed_MovesNothingInTheMap`; new pin: the grid hash of `AuthoredMap.Build(foundry.json)`, re-recorded only with a cause line.
- `Web/Editor/FoundryBake.cs` and `Gen/Maps/FoundryMapBake.cs` go to `archive/` with the Foundry generators once M3 is green (section 1 of the parent plan), never deleted. A re-bake would erase M4.

**Protocol:** main + 1 at landing (`Net/HlBuild.cs`, re-read right before the push); the file's FNV hash in the handshake changes by itself.

**Goldens:** every Foundry pin moves (FoundryConvoyPair, the Convoy pair replays, any Foundry Strike or Uplink pin): re-record each with "M4: Convoy lane walls, doors and hazard props in foundry.json (GDD-D194), protocol N". Level1Solo, Level1SoloWithElite, Level3Pair, DeckJuggernaut, ScriptedWave5, TandemRevivePair and every Undercity pin must not move: if one does, stop and report.

**Docs:** `design/prototypes/hardlight-tdd.md` s4 (the Foundry is a hand-authored file from M4; lint is the rule check; the bake is archived) and s10 (the file's grid-hash pin replaces the bake golden), in the implementer's commit. `design/prototypes/hardlight.md` Convoy race lines (walls, doors, chokes). `design/city-planning.md` s12's street and Convoy lines: the city-planner's, after its review.

## 11. City-planner review checklist (must, before M4 is Done)

1. Every lane street 24 m wall to wall but the named exceptions (L1); the stop bays and niches read as part of the street, not as plazas.
2. Openings: count and width per leg (section 8); each opening meets its pocket or back street; O2 stays clear for the train's 64 m shunt.
3. Pockets: 40 x 40 or less, each with one door at its back and one way to the lane; the four back streets each meet a real street (west road, smelter gate, east lane, alcove).
4. A 16 m choke at or just past each beat (K5); C4's 41 m before the barricade is acceptable or the barricade moves (Convoy's call).
5. Inner-corner chamfers at all six fillets keep the band clear; outer corners square.
6. Nothing standable over the band: the toothed bay roof; the dock deck the one exception (D195). Perches off the lane: the site-1 gallery, the canyon gallery, the plate gantry, the hopper top, the H3 stack top (40 m).
7. 12 m headroom; K10 (nothing under 12 m over a street, apron or plaza).
8. Hazard areas off the band, the rings and 4 m from the truck lane; H3's rubble seals only D4; H4's plate stack seals nothing.
9. Reachability: F5 and F11 from the insertion (the west road by the scrap yard; the Pickup by the quay); Strike site 1 still plantable from every side (hand to M7).
10. Sealed dead spaces, unreachable by foot: x 290 to 340 and 360 to 402 between the run and avenue; x 142 to 186, z 256 to 293; x 216 to 258, z 271 to 291; x 390 to 402 behind the spine's west wall. Keep them as nav islands, or fill with solid low buildings (each fill makes an 8 m roof next to the lane: an exploit-hunter question).
11. The rail: the spur north of z 98 (no train runs there) is walled over at the run's back strip, the avenue and the middle spine; F3 "spur crossed twice" and F12 "rail ends" need a ruling: walls over painted rail, or reroute the spur's paint.
12. The weigh-gate's capture ring now sits inside C1's 16 m gate.
13. The furnace plaza cover's west 6 m has 3 m behind it (the scale-house filler); its east 2 m opens onto the bay.
14. Skyline and K-rules: the 40 m stack at (164,130) beside the shed (24 m) and the west road; no GovRed on walls (F14); Ochre only on posts.
15. Update `design/city-planning.md` s12 (streets as walled, stop bays, openings, pockets, doors) after the review.

## 12. Conflicts and open items for the coordinator

1. **Skipped stops' posts inside or behind new walls** (Convoy thread's garrison spots): plate store (266,292), (246,291) in the north street's south wall; refuel (372,292) in it, (327,288) behind it; slag spill (402,259) in the spine's west wall, (399,245) behind it; quay gate (451,197) in the apron's north wall, (476,200) behind it. These stops are skipped markers (1b), so nothing spawns there today. Proposed: move each into its side strip (z 295, z 315, x 406, z 194) if the Convoy thread still reads them.
2. **H3 armour:** the parent plan's table says 300; GDD-D195's rule says every trigger trips at `HazardTripHp` 40. The records carry no `armour`. The Convoy thread decides.
3. **H6 lasts 12 s**, other pours 8 s; the record has no duration field. Either the sim keys it by id, or `MapHazard` gains a `seconds` field (a `Gen/Maps` change, outside M4's claim).
4. **H2 is two records** (H2a, H2b), so "six hazards" is seven records. The Convoy fun criterion "4 of the 6 hazards fire per run" should count H2 once.
5. **A drop's standing prop:** H3's 40 m stack is solid voxels. GDD-D195's drop rule adds `blocks` rubble but says nothing about clearing the standing piece. Proposed: the sim clears the stack's lot box on the fire tick (or the record gains a `clears` box list). The Convoy thread decides.
6. **Stop plaza rects edited** (section 6): if `RaidConvoy*` reads `StopPlaza` (garrisons, calm, pod), the Convoy thread checks the new rects; checkpoint 2 is now 40 x 36.
7. **Doors stand at the back of pockets,** so walkers bunch under the hazard (the Player moment). The Convoy fun criterion "a pilot facing ahead sees the lit door or hatch" then rests on the hatch at `hatchY` above the wall line, which is visible from the lane; the door itself is not. If the Convoy thread wants doors in the lane wall, the pockets lose their point.
8. **`routeM` is the filleted arc** (the sim's truck arc); cover ids keep the bake's polyline metre. If the sim computes `routeM` itself, the lint holds the file within 2 m of it.
9. **Order with the Convoy door step:** before Convoy step 3 (doors) lands, `spawnAhead` picks nav nodes 20 to 60 m ahead. With the walls those can fall in a sealed dead space (item 10 of section 11) or on the far side of a wall: enemies stuck, or spawned "on the lane side" contrary to the fun criterion. Either M4 lands with or after Convoy step 3, or the picker is limited to the insertion's nav component first (a Convoy-thread line).
10. **Ambush entries re-seated** (section 6): the Convoy thread may retire `ambush` once doors run; until then the new spots are inside pockets.
11. **The Uplink's level route** (`ext.level.route`: (200,66) to (200,116), (416,305) to (460,305)) now crosses walls (the bay already crossed one). It is a patrol list; M7 and the Uplink owner should confirm patrols still path.
12. **Section 2 deviations** this edit makes, for the parent plan's owner: the south wall at z 52 to 54 (not 40 to 42); the connector opening east of the bay (x 222 to 238, not 188 to 212); one avenue alley (O4) plus the spur pocket on the run (O3) in place of two avenue alleys (L5); the barricade 41 m past C4, not 20; the bund wall carries two gates (the plate store and the east lane), not one.
13. **M6 overlap:** X9 edits two `kitPieces` items (K1). M4 and M6 claim `foundry.json` by block, so whichever lands second rebases these two items.
14. **No conflict on the dock:** the crane deck stays over the truck (GDD-D195); M4 does not touch it.

## 13. Out of scope, art, RAG

Out of scope: hazard rules, timings, credit and feel (Convoy thread, M5); door logic (Convoy step 3); M7 re-seating (Strike, Uplink, vaults, relays); the M3 lint port itself; prop art. Art (never blocks; the plain voxel view ships first): State roller door with a red frame lamp and roof hatch, ladle latch box, tippable ladle, canyon hopper, the slag-run stack and its fallen pose, bund wall, yard-wall run with Ochre posts. These go to the art-director as specs in `art/specs/` with M5 (ASSET-085, 097, 098, 099 as refs). Ideas left out (filling dead spaces with buildings, a second avenue alley if L5 rises to 4 for leg 3) go to `design/proposals.md` if kr0 wants them.

RAG queries still to run (no shell here): `npm run art:find -- "State roller door red frame hatch"`, `"ladle gantry latch"`, `"hopper conveyor"`, `"slag stack chimney topple"`, `"bund wall"`, `"yard gantry plate stack"`; `npm run lore:ask -- "slag run stack foundry belt"` (to check the stack stays unnamed).
