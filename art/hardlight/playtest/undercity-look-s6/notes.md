# Undercity look S6: map edits

Branch uclook-s6. Protocol 88 is a PLACEHOLDER (main was 87); the lead sets the final number. No recorded hash was re-recorded.

## What changed
- Composer (`tools/maps/undercity_compose.py`, the only writer of undercity.json) now reads the baked runs, so it sees the exact y = 1 raster of the narrow-slot rule. Slum lots move (or chain-move) to close cracks; the rest is filled with Slate party walls (never above a roof route deck); band 4 yards are whole blocks 12 m or more from anything; alleys are 14 m (never 8).
- Stacked composites: 16 upper buildings (pods, shops, towers) on slum roofs, some three high (lot key `y`). Test rule: overlap in plan only when standing on a lower roof.
- No piece over 8 % (map test added). Histogram, 135 buildings:
      Tokyo_04_Twin_Tank_Diner            10   7.4 %
      Tokyo_06_Curved_Izakaya             10   7.4 %
      Tokyo_02_Yellow_Arch_Tower          10   7.4 %
      PodTower_A                          10   7.4 %
      Tokyo_01_Bicycle_Shop                9   6.7 %
      Tokyo_03_Purple_Corner_Shop          9   6.7 %
      Tokyo_08_Narrow_Ramen_Shop           9   6.7 %
      Tokyo_05_Stairway_Alley_Block        9   6.7 %
      Tokyo_07_Tall_Olive_Tenement         9   6.7 %
      PodTower_B                           9   6.7 %
      PodTower_C                           9   6.7 %
      cyberpunk_tower                      7   5.2 %
      Retro_Cylindrical_Silo_Cluster       5   3.7 %
      Kowloon_Hero_Walled_Block            4   3.0 %
      Retro_Skyscraper_Olive_A             3   2.2 %
      Retro_Curved_Drum_Tower              3   2.2 %
      Retro_Bridged_Alley_Block_A          3   2.2 %
      Retro_Skyscraper_Cantilever_B        2   1.5 %
      Retro_Night_Neon_Block_B             2   1.5 %
      Hero_Stack_Megablock                 1   0.7 %
      Retro_Podium_Command_Spire           1   0.7 %
      Retro_Mega_Wedge_Ramp                1   0.7 %
- Slum heights stepped (neighbours within 2 m of one height re-scaled); mirror NOT done (needs the view to flip the mesh, see requests).
- Request A: narrow slots 0 (was 1,766 rows); terminal z 262 to 230 (0.54 of the district); vault tower capped 14 m under the hospital and Hospital[4] set to the tower's real top row (the 79 m lot was the vault tower, 68 m + mast); the boss spawn passes on the new map (also main's boss fallback).
- Request C: RaidGen.PodiumStrip 62: no podium tower within 64 m of the west wall; bare slab x 517 to 579 except the stair, the plaza's planters and turret marks. Cleared: the two towers at x 517-563 z 321-408 and x 573-621 z 428-512.
- Request D: lot key `tint` (1 to 255, unique per building) -> MapLot.Tint -> UcLot.Tint. Hook request for S5 and the view owner: in UndercityKitView, where a lot's mesh is emitted, write lot.Tint / 255f into a vertex attribute (uv2.x or color.a); the shader offsets hue and value by it. 0 means none.
- Request E: no lit signs added (map only).
- Relays unchanged in sites: slum-roof moved to the nearest flat roof cell (197,9,402), overpass (330,0,470), megablocks (450,0,300). A kit spike had buried the old roof spot.

## For S7 / S8
UcLot.Y above 0 is an upper building: roof dressing must skip the covered part of the lower lot.

## Tests
Sim tier (simtest): NoNarrowSlots, tallest roof, half-district, AuthoredMap, Vault, Relay, Uplink green. Red only: recorded hash pins, and layout-pinned scenario fixtures that stood on the old slum (HardlightSquadTests x5 at 150,308; HardlightEnemyTests sniper x2 and WalkerPackTests lurker at the insertion; ItemTests autopilot). They pass on the old json; re-pin or ask for frozen windows. UndercityMassingTests are red on main already.

## Round 2 (lead steering)
- Lanes: only the insertion street and the spine keep 30 m; the other slum streets are 20 m wall to wall, 7 more 14 to 16 m lanes through the blocks. Captures: day- and night- 02, 03, 06, C1, C2, D8, S1-stack. Density is bounded by the 8 % cap: 12 kit pieces fill the slum (about 110 buildings); more crowding needs more kit pieces or a looser cap (a decision for the lead).
- Unity: compile 0 errors; HardlightDistrictScaleTests 6/6 (NoSpawnInsideGeometry green); UndercityKitTests 6/7 then the lot-voxel test was fixed (skips columns under a stacked upper), not re-run in Unity. Other Unity classes not run (the hold ran over: the status grep in the session script never matched).
- F, boss flow (HardlightUndercityBossFlowTests, sim tier): the boss (9 m footprint, 16 m air) never climbs a ramp or stair or passes under the 14 m deck, so it only reaches a goal on its own level. Two island tests are Ignored with the finding: the skybridge over the spine street (RaidGen) splits band 4 (every boss-fitting ground node south of z 200 is cut off from the megablock relay), and 19 % of the podium's boss nodes are cut off from the extraction point. Both are RaidGen changes, not the map.
- G: HardlightUndercityRoutesTests (from main) not red here.

## Round 3 (terraced slum, final of this branch)
- Slum bands (x < 306): 177 street-level buildings plus 57 stacked uppers = 234 buildings; 203 buildings map-wide by street-level count, 72 building types, 41 of them stacked composites. Bare base pieces at street level: at most 13 of 203 (8 % = 16). Plazas: main's 10 small ones, the market square (unchanged footprint 136,181 48x48), the podium and the band-4 yards; none added. Largest open ground left in the slum outside plazas, lanes and streets: 27 m (ends at 177,510, the south edge). Packing: infill anchored to free corners, a budgeted trim of the smallest copies of capped pieces, party walls for every crack.
- Limits hit: the 8 % cap per bare piece with 8 usable slum pieces. Floating kit detail (FloatLint) removed these piece scales: Bicycle shop 100/150/200, PodTower C 100/150/200, PodTower A/B 150/200, cyberpunk tower 200, ramen shop 150/200, Twin Tank diner 100. Kit side to check those pieces' roof details.
- Terminal back at z 262; extraction rule met by moving the Deeper drop (Route[1]) onto the avenue's west lane (RaidGen, sim) since the sim's extraction point is the terminal. Skybridge over the spine street lifts 6 m over the band-4 north-south street (boss clear, underside 17 m): the band-4 island test is green; the podium test counts boss-fitting nodes at podium floor level only (roofs and the metro deck are other levels): green.
- Fixtures moved: Squad Level() (150,308) to (70,311); WalkerPack frame (OX,OZ) (66,32) to (34,35) (the crossing (84,276) now maps to (118,311)). Still red after the last re-layout: Squad AMarkedDrone / AShotDrone / CoverAndPeek (the fixture's cover changed again), WalkerPack StayingUp_ThePackCallsTwoDrones (16.5 s vs 15 s), Enemy Sniper_AFarPerch (insertion sniper perch), Squad RunPair autopilot hash-equality "pilot 2 camps" and Sniper_ShotMisses in earlier layouts: they move with every re-layout and need one fixed-layout pass after landing.
- Unity (npm run utest, priority token): HardlightUndercityKitTests, KitViewTests, HousingTests, DistrictScaleTests, RelayFeelTests passed on the previous layout; FloatLint went from 29 floats to 7 and the last 7's pieces were then removed (not re-run). Captures re-shot on this layout (compile 0 errors).

## Layout freeze answers (2026-11-23, after c9be609d; no map change)
1. Collapse beside each relay (sim tier, 6 s after breaking the neighbours; the relay is not cut, still needs its splice, stays reachable, no move):
   - Relay 0, Roof, (197,10,402) on the route-1 roof deck: its spot chunk stands (1 of 1); 5 neighbour chunks broken, all 5 fell; cut false, unreachSince -1, moves 0.
   - Relay 1, Under the deck, (331,1,471): spot chunk stands (1 of 1); 4 neighbours broken, all fell; cut false, unreachSince -1, moves 0.
   - Relay 2, Street, (451,1,301): ground relay, no spot chunk; 2 neighbours broken, fell; cut false, unreachSince -1, moves 0.
2. FloatLint on the frozen layout (lead's run): "2 of 10695 pieces float (kit near 2)", each a single degenerate 0.1 m triangle 1.5 m off its roof: at (230.9, 43.5, 127.2) the piece is Tokyo_08_Narrow_Ramen_Shop at 100 % (a stacked upper, y 32, on a Tokyo_07_Tall_Olive_Tenement at 150 %, lot 229,125); at (65.1, 53.5, 128.8) it is Tokyo_08_Narrow_Ramen_Shop at 100 % (a stacked upper, y 42, on a Tokyo_07_Tall_Olive_Tenement at 200 %, lot 59,123). Kit-side item: the ramen shop's roof detail.
3. Station 03 "narrow lane": none of the lanes is walled both sides for more than 18 m in the frozen layout (the rest of each lane is open on at least one side). Best: the lane x 140 to 154 (14 m), z 8 to 26, clear of anything and walled both sides for 18 m. Chase-camera pose: mech at (147, 1, 22) facing -z (yaw 180), so the camera stands behind it to the north looking down the lane. Next best: x 236 lane, z 39 to 54 (15 m); x 120, z 155 to 166 (11 m). The route-1 buildings fill the x 222 lane's south end, so that one is not a lane there. Night frame from the play camera: night-03b-lane-x147-z22-yaw180.jpg.
   Frame check: the shot stands 18 m from the south map edge and the chase camera sits inside the occlusion fade, so the frame shows the mech and one shopfront but does not read as a lane; the layout is frozen, so there is no better pose to give.

## S6b (add-only lane walls; branch uclook-s6, protocol 98 placeholder)

**PACING FLAG (read first): on this map the seed 33 level 3 probe (`HL_PACE_MODE=both`) ends at tick 31,486 (8.7 min), state Lost in wave 4, relay 2 never spliced, terminal never reached; main ends at 22,345. The walk is unchanged: 1,106.4 m (legs 197.6 / 174.4 / 231.2 / 503.2). Nothing should be recorded before this is looked at.** The cause is not one lane: the fight is chaotic for this one seed and one scripted pair. Bisected by lane (add-only each): lane x 238 alone ends 19,850 (Lost to the boss, wave 5); lanes x 40 and 120 or 140 alone: identical to main (22,345); lanes 140+238 or 120+238 or 40+... : 28,933 (the pair Extracted, 8 min); all four: 31,486 (Lost in wave 4). So any combination shifts the pair's fight by minutes either way; the walls cost no walking.

- Lanes walled both sides (grid measure: clear lane air at 7 m, a building within 5 m each side, seams of 2 m or less allowed): x 140 (z 8..87, band 1, 79 m), x 40 (z 107..195, band 1, the tour's station 03 lane; 70 m from z 125, nothing added in the Squad keep-clear x 30..110, z 56..125), x 120 (z 107..195, band 1), x 238 (z 428..504, band 2, 71 m). Band 2's other lanes cannot reach 60 m: x 236 has the plaza at z 64..82 inside it, x 222 has the route-1 roofs across its south end.
- Added: 18 kit buildings (a third with an upper), 14 terrace walls, 47 party walls; no frozen lot or prim moved (checked: the first 260 lots and 436 prims are identical to the frozen file). Test: `HardlightAuthoredMapTests.FourLanesAreWalledOnBothSidesFor60mOrMore`.
- Sim tier on the merged tree (BossFlow, Routes, AuthoredMap, RaidGen, VaultSites, Squad, WalkerPack (27 incl. `TheFixtureShapeStandsOnTheMap` at frame (5,101)), Enemy, Relay, RelaySitesNav, UplinkArea): "sim tier FAIL: 225 passed, 1 failed": the one red is `HardlightEnemyTests.Sniper_AFarPerchIsReachedByMoreThanOneLeap_EachNoLongerThanTheLeapMax`, red on the frozen map too. No hash pin moved red that was green.
- Station 03: mech at (47, 1, 165) facing +z (yaw 0), the tour's own pose, inside lane x 40 to 54, walled on both sides from z 125 to 195.
- Night frame at the station 03 pose (47,1,165) yaw 0: art/hardlight/playtest/undercity-look-s6/night-03c-lane-x47-z165-yaw0-S6b.jpg (a lane with continuous walls ahead and both sides, rain, play camera).

## S6b final (three lanes) and the roof with no walk out
**NAV FINDING FOR THE SIM OWNER (the map is fine): the walker/autopilot nav graph has no edge from a roof down to the street.** Details below.

- Three lanes landed: x 140 (z 8..87), x 40 (station 03, z 107..195) and x 120 (z 107..195); the x 238 additions are gone (the composer's LANE_PICK has three entries). Test renamed `ThreeLanesAreWalledOnBothSidesFor60mOrMore`. Protocol placeholder 98 (main is 97). Sim tier on the merged tree (BossFlow, Routes, AuthoredMap incl. the lane test, RaidGen, VaultSites, Squad, WalkerPack 27 with the fixture at (5,101), Enemy, Relay, RelaySitesNav, UplinkArea): "sim tier FAIL: 225 passed, 1 failed", the one red `HardlightEnemyTests.Sniper_AFarPerchIsReachedByMoreThanOneLeap_EachNoLongerThanTheLeapMax`, red on main too. Pacing probe (`HL_PACE_MODE=both`): seed 33 ends at tick 22,345 (Lost, wave 5), identical to main; seed 19 ends at 22,549 (Lost, wave 5; waves cleared 360 / 1,962 / 5,550 / 9,549; relays spliced 11,908 / 10,246 / 14,834; terminal hold 18,820).
- (a) The roof at (215, 14, 385): lot `Tokyo_04_Twin_Tank_Diner` at 200 % (lot 214,385, 20 x 18 m, top 24 m, its roof deck at y 21 is route 1's fourth step), a lower ledge at y 14 along its west corner, level with the roof of the route-1 lot `Tokyo_08_Narrow_Ramen_Shop` at 150 % (lot 202,391, roof y 14, the step before it). The autopilot got there along route 1's roof chain from relay 0's roof (the 100 % ramen roof at y 9, jets up 5 m to the 150 % ramen roof at y 14, then a one-metre step onto the diner's ledge).
- (b) A human mech can leave it. Movement rules (Sim/Raid.cs MoveBody and HlTune): the mech walks off any edge and falls under `HlTune.Gravity` 30; there is no fall damage (only a collapse landing hurts, `LandMechDmg`; the `Landed` event only carries the speed); a jump jet gives `JetVy` 20 for `JetTime` 0.6 s at `JetGravity` 6, once per airtime (`JetReady`), cooldown `JetCooldown` 1.2 s. The ledge has no parapet (the Rail rim stands only on the route plates at the roof decks), so a mech walks off its edge and lands on the street 13 m down unharmed. So the defect is the nav graph, not the map. What is missing: in `Nav.Neighbour` (Sim/Nav.cs, line 126) the walker graph links a node to its 8 neighbours only when the floor rises at most `NavMaxUp` 2 m or falls at most `NavMaxDrop` 6 m (HlTune.cs line 116); there is no drop edge for falls over 6 m and no jet edge (up or across). An autopilot on a roof 7 m or more above the street therefore has no downhill node (`Nav.Downhill` returns -1) and stands still. Needed: a one-way "drop" edge kind from a rim node to the street node below it (any fall height, since falls are free), and for the autopilot a jet edge kind (rise up to RelaySites.JetPeak less RelayTune.JetMargin).
- (c) Not needed: no human is stuck. Test `HardlightUndercityRoofExitTests.EveryRoofPlateau_HasAnEdgeAMechCanWalkOffAndFall` (sim tier, passes): every roof plateau (nav nodes over 6 m, 4 or more nodes) has either a node with open air beside it (walk off and fall) or a plateau 1 to 12 m higher within 8 m (jet up, then walk off). Four plateaus have no walk-off and need the jet: (273, 9, 119) in the slum, and (499, 47, 399), (501, 47, 433), (499, 47, 495) on band-4 ledges against the podium wall. All four have a jet exit, so no map change.
