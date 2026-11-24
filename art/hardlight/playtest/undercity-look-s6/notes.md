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
