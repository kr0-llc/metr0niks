# Slum: kerbs, sidewalks, street debris (kr0 report 38faf25a, round 4)

Frames: `before-s4/` and `after-s4/` (district seed 4, the report's seed; mech near (64, 400)), `after-4242/` (default seed). Stations e1, e1b, r3, r7, a5, a7, c6, c8 and the new r9c-slum-insertion-bare (mech 64,1,400, yaw 180, appended at the end of Views).
Caveats: another thread's capture wrote into `before-s4/` while mine ran (shared Temp/uccr-* files), so `before-s4/run.log` is theirs and the before r9c jpg is a seed 4242 frame; before draws below are from my console log. 4242 before = `../2026-12-01-undercity-w1-final/` (older main).

## Audit (Floor.Lay plan dump, seed 4, x < 306)
- The 20 m street rects (4 x streets, 12 z streets) already got a 2 m footway and kerb (SidewalkWidth(20) = 2): not bare.
- Bare: the map's other floor rects had no paving. `StreetRects()` keeps only kind "street" 16 to 24 m wide; kind "alley" (14 to 16 m, 11 of them), "plaza" off the streets (10 of 11) and the 5 m kerb strips (kind street, 4 to 6 m x 70+ m, beside the arterials) fell to the grid classifier and came out as plain Junction/Lane asphalt. The report spot (64, 400) is the alley x 60 to 76 running through an authored open lot (x 30 to 76, z 321 to 408, no lots in the map): 56 x 90 m of bare asphalt.
- Not touched (map): the empty lot itself, the x < 16 edge strip, the diagonal stair treads.

## Change
- `UndercityFloor.cs` (R4 block in Lay, `PavedRects()`, `AlleyBand`, `StreetRects()` now public): alleys get a 2 m paver band each side, plazas off the streets are paved whole, kerb strips paved across; kerb stones fall out of the existing kerb pass (sidewalk next to road). Width 0 on these: no markings, no joints along x, fight-lane rule untouched.
- `Undercity/UndercityDebris.cs` (new, pure plan, own hash stream): bin (+ bag heap) beside each open shop mouth, a pallet or crate stack inside each alley mouth, a burnt barrel in plaza corners, crates / cardboard / bags / bins at the footway wall foot, litter by drain grates on the kerb line. Rules: wall behind the whole span, street at least 12 m free and the far edge at most free/2 - 3.5 m (7 m band down the middle clear), footprint on open floor with ground under it, 5 m between heaps, 5 heaps per 100 m of one side of one street, litter 4 a side, clear of insertion, extraction disc, street props, crates, shop counters.
- `StreetProps.cs`: `BuildDebris` merges the pieces into one lit mesh per 128 m cell (procedural boxes, ink palette, no pink or cyan; gated on `UndercityDressing.On` and `look ucfloor`, so the Foundry and `undercity off` are unchanged).
- No Blender meshes: existing procedural box vocabulary was enough, so no ASSET spec, no Scenario credits, no Neon City bundle use.

## Counts (west of x 306, street length 3076 m of street and alley rects)
| | before | after seed 4 | after 4242 |
| --- | --- | --- | --- |
| new debris heaps (bin, bags, crates, cardboard, pallet, barrel) | 0 | 190 = 6.2 per 100 m | 192 = 6.2 per 100 m |
| litter on the kerb line | 0 | 138 = 4.5 per 100 m | 129 = 4.2 per 100 m |
| existing kerb piles (unchanged) | 29 = 0.9 per 100 m | 29 | 22 |

## Draws (night, seed 4: before -> after; the after includes other threads' edits in the tree)
e1 341 -> 339, e1b 324 -> 326, r3 4270 -> 4075, r7 1191 -> 1125, c6 1353 -> 1278, c8 4779 -> 4661, a5 1203 -> 1138, a7 4028 -> 3883, r9c 1883 -> 1776. Debris adds at most one draw per 128 m cell in view; floor paving is decals (+0 draws).
After 4242: e1 337, e1b 326, r3 4054, r7 1130, c6 1270, c8 4683, a5 1128, a7 3849, r9c 1773.

## Tests (`HardlightUndercitySlumRoadTests`, 5)
kerbs and footway on every slum street rect (x < 306, seeds 4 and 4242) and every paved rect paved; alley middles stay asphalt; debris not in the 6 m lane band (wall behind, street >= 12 m, far edge <= free/2 - 3.4), ground under every corner and not in a wall, cap per 100 m, 5 m spacing, at least 25 slum pieces on seeds 4, 4242, 7; deterministic; none for the Foundry; kinds present. Result: 5/5 pass; also green: HardlightUndercityFloorTests 11/11, HardlightUndercityGroundFixTests 6/6, HardlightStreetPropsTests 24/24.

## Open
- The big open lot is still wide asphalt with an alley stripe through it: only the map (a lot or two) fixes that.
- Heaps are drawn 1.3x real size so they read from the play camera; no trample or collision.
