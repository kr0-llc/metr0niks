# Undercity look S7: favela layers (branch uclook-s7)

Captures: FLAT look, 1600 x 900, chase camera as the tour (03, 06, 08) and the tour's D8 free camera. `-before` = origin/main code (day); `-day` and `-night` (night 1.0 with rain) = this branch. Numbers in `stats-before.txt` / `stats-after.txt` (frustum draws, near LOD, one pass; the same method both runs).

| Station | draws before | draws after | tris before | tris after |
| --- | --- | --- | --- | --- |
| 03 narrow lane | 93 | 112 | 197,070 | 206,496 |
| 06 slum plaza | 93 | 106 | 186,243 | 176,340 |
| 08 roof route 1 | 498 | 520 | 256,081 | 381,853 |
| D8 shack cluster | 2,887 | 2,970 | 775,410 | 937,869 |

Extra draws at any station: 13 to 83 (D8 is a free camera at 30 m over the dense block; the chase stations add 13 to 22). No new material, texture or asset file.

## What changed (view only; no Sim, Gen or Net)
- **Overhead layer** (`UndercityPlan.Street.cs`, `Overhead`): over street runs of 7 to 23 m between slum walls (found at 11 m up, where kit walls set back above the shop base): cable bundles (2 or 3 crossing wires), laundry lines with large muted cloth, tarps, strings of warm lights. 0.09 m wire, lowest point 11 m. Each street has a character (dominant kind, spacing 24 / 13 / 7 m) so streets differ. Every end sits 0.45 m inside a wall voxel; spans are checked empty. Runs wider than 23 m get only wall swags (bowed string lights, bunting, laundry) and, on runs of 28 m or more, a **sail**: canvas tied to the wall, reaching 5 to 7 m on two floor poles, a string of lights on its outer edge; plaza and fight-street middles stay open.
- **Kit roofs** (`UndercityPlan.Roofs.cs`, `KitRoofs`): every slum kit lot (bands 1 and 2) gets 1 to 3 small pieces (AC bank, mast, tank, shack, dish) in a corner of its flat roof level, half a metre back, sunk 0.6 m (1.1 m on Izakaya and Ramen) to meet the kit mesh, which sits up to 1.1 m under the voxel top. A lot with a perch within 6 m keeps one. ~408 pieces on seed 1.
- **Blade stacks**: 2 to 4 blades high on the end bay of a front, 4.2 m up. **Unlit painted boards**: 39 added on seed 1, 0 lit; the lit-sign count is unchanged by this stream (seed 1: 163 lit UcPieces counted by `IsSign`, the same as before; lead's 153 metric also unchanged).
- **Kerb piles** (crates, barrel, sacks, bin; Counter piece in Canvas, trampled like a stall): 95 on seed 1, at most 1.1 m deep, 70 percent share on walls facing runs of 24 m or more.
- Roof lines now start on the roof's own top (1.25 m over its voxel), not in the air.

## For S1's float lint
Overhead pieces are `UcBand.Line` with `Group == 0` (roof lines have the roof's id, kit roof pieces `KitGroup + lot`). Lines need an allow-list entry: cable, laundry, tarp and light spans (both ends tied to a wall voxel within 0.35 m, middle in air); swags (ends 0.15 m inside a wall, middle bowed 0.6 to 1.1 m out); sails (top edge 0.05 m proud of a wall, outer edge on two poles that stand on the floor, the poles are part of the same object). Kit roof pieces stand with `Floor` = the voxel surface and their base 0.6 or 1.1 m lower; grounded tests read `Floor` for them.

## Tests (Editor, one pass 2026-11-23 16:20)
Undercity view 15/15, kit view 7/7, kitbash 14/14, Look tests 17/21. Failing and not from S7 (same on origin/main or in files S7 does not own): `Look_UndercityOffLeavesHlDressingByteEqualToToday` (HlDressing.Place pin), `Signs_TwoToThreePer8m` (3.02 on main), `Signs_NoneInsideTheLane...` (State notice 0.08 m on a 16 m street), `Signs_AllThreeHeightBands` (no roof frame on some seeds; also zero on main's Roofs file), pole-board feet (PropsGrounded, 5 seeds) and old `BladeSign` floats (FloatingProps, 2). Test edits: roof clutter margin 0.5 m and 1 cluster minimum for kit roofs, line rule split (overhead vs roof lines), new rules for overhead and stacks, renderer budget +60, grounded test reads `Floor` for kit roof pieces.

## Open
- Night is still bright (S3). String lights glow at 1.7x and read warm in the night captures.
- 03 and D8 chase view: wires near the lens still cross the mech; kept thin (0.09 m), more toward the lane walls is not possible for spans, which cross the lane by nature.
- Harness `Tests/PlayMode/UcLookS7Capture.cs` not committed.

## Round 3 (2026-11-23 evening)
- Merged main (S2 re-bake): overhead test passes again (spans 6/11/16 m apart by street character). Kerb-strip roofs (x within 22 m of the kerb) get no clutter and end no wire (S1 lint). Kerb awnings (faded canvas, rust, grey-blue, dirty white, ochre; the teal tarp is gone) one per shop-less bay, 4.2 to 5.6 m up, never past the kerb; piles 60 percent (88 on plaza walls); sails from runs of 26 m; 2 to 3 pieces per slum kit roof.
- Draws before to after (frustum, near LOD): 03 93 to 111, 06 93 to 101, 08 498 to 524, 02 106 to 130, D8 2,887 to 2,920. Triangles 03 197k to 207k, 02 207k to 296k.
- Chase view hides the lowest 6 m of walls behind kerb and camera tilt, so the awnings read little in 03 and 02; D8 shows them.
- Red tests not from S7: pin (HlDressing.Place seed 4, Undercity off), Signs per bay 3.0225 (my stacks are Big and not counted), lane (State notices, SignBox), three bands, kit view FindWalls (synthetic quads).

## Round 4: market square (r4/)
- The "market square" at (140, 205) is the spine street: the largest open rectangle from that cell is x 110..190, z 194..213 (80 x 20 m) on main's map (read from the grid at build time, so it follows S6's map; the old `Under.Market` field points at a pass-B square at (174..222, 180..228) and is not used). The 20 m width cannot hold the asked 8 m aisles beside a 14 m lane, so stalls are 2.4 m deep with 0.6 m kerb (14 m clear down the middle) and 8.4 m cross aisles every third stall. No S6 footprint compared (S6's lots differ around the spine; the rule reads the grid).
- 19 stalls (seed 1): counter with goods, awning on four poles (faded canvas, rust, grey-blue, dirty white, ochre), warm emissive underside and bulbs on the front edge, crates or a bin; view only. Strings of lights and cables run across the square between its facing walls. Night: each stall registers a pool and a reflection source in `HlNightPools` (no real light); no lit sign added.
- Palette: Plaster and Cloth lose their lilac and pink entries. The hospital's lilac strips and the plaza "+" are not drawn by UndercityDressing (they come from the kit glow path, `UndercityKitView.CivicGlow` / S5's `kitMat`); nothing changed there.
- Draws at 05 (frustum): 126 to 131 day, 127 to 132 night; hero pose 2,855 to 2,874. Tris 05 291k to 301k.
- Seen in the captures: stalls read at both edges but small and dark at night from the hero pose; the wet pools under them are faint. Not tuned further.
- Tests: ViewTests 15/15, PropsGrounded 50/50, Look 18/21 (red as before: HlDressing pin, three bands, lane), FloatLint red on 9 `kit near` pieces (S2 kit meshes, none of mine).
