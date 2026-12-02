# Kit buildings keep their look when shot (kr0 report c12b6bbe), district seed 4

Change (view only): `UndercityKitView.Whole(District, Chunk)` + `Destroyable(District, Chunk)` (UndercityKitView.cs ~l.62-70); DistrictView.UcKit.cs (x2) and KitPoll use the district overload.
- HEAD cherry-pick (`Whole(Chunk)` = Standing and Stage 0) compiled and passes as is.
- Destroyable = what the sim's `District.Damage` accepts: not Ground, not `District.Standing` (relay spots GDD-D199, hall shells), not `Immune` (Foundry supports). In the Undercity that is every kit building chunk except relay spots and hall shells; those never take Hp damage, and the view now keeps them whole whatever their counters say (only leaving Standing drops the kit).
- Destroyable chunks: kit look until stage 1 (a third of Hp gone), then voxels as it breaks.

Frames (e1 plus new station r9-insertion-kit-wall, mech 52,418, cam 80,7,421, chunk 1944 = Block, 700 Hp, 610 cells, building near 80,441):
- night--r9-insertion-kit-wall (0 hits), hit-scratch (5% = 665/700), hit-quarter (25% = 525/700): identical, kit mesh stays.
- hit-stage (50% = 350/700, stage 1): voxel swap, the building breaks up as before.
- draws 301 -> 301 -> 301 -> 326 (stage swap adds voxel column meshes).
- e1: night--e1-west-insertion.jpg.

Tests: HardlightUndercityKitViewTests 13/13 PASS (new Whole_NeverChanges_ForAChunkNothingCanBreak_AndSwapsAtStageOne_ForTheRest, Damage_DropsExactlyThatChunksBuckets now hits to 50%), HardlightUndercityKitTests 7/7 PASS.
Harness: station appended at the end of Views, KitHits step (scripted d.Damage) in UndercityCritiqueCapture.cs.
