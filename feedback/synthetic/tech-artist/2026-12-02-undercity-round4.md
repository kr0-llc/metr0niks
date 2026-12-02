# Undercity round 4: art-and-fit critique (tech-artist review + visual-critic), 2026-12-02

Mode: review, read-only. Judged from the round 4 captures, run notes and the diffs of 0a506f6e1, b0c4a9049, 7417b7290 and de355e0d5. No Unity run, no probes of my own: every position below comes from the builders' notes or a frame. Shots in kr0's reports were used only to find the place.

## Accept table (against kr0's words)

| Report | kr0 said | What landed | Verdict |
| --- | --- | --- | --- |
| c12b6bbe kit view | "shooting a building shouldn't change its appearance ... not everything is destroyable right now" | Kit look holds until Stage 1 (a third of Hp gone); unbreakable chunks never swap | **Accept for stray shots**; the rule itself is a **kr0 call** (F1) |
| 38faf25a slum | "needs more debris and trash ... curbs and roads, or at least sidewalks ... looks really bare" | Paved alley bands, plazas, kerb strips; 6.2 heaps and 4.5 litter per 100 m west of x 306 | **Partial**: streets near lamps read better; the report's own spot (64, 400) still reads bare, and gained a sidewalk to nowhere (F3, F4) |
| ee21e71c ads | "some ads sort of are not rendered properly" | Screen queue 3000 -> 2450 so the board is in the depth prepass | **Accept**: clean day and night (F7) |

## Findings

**F1. Kit view swap point: kr0 call, not a bug.** `kitview/night--r9...`, `hit-scratch`, `hit-quarter` are identical to the unhit frame; `hit-stage` (50 % Hp) swaps. With the minigun at 22 structure damage a second (HlTune.GunStruct 2 x GunRate 11), a 700 Hp Block needs about 10 s of steady fire on one chunk to reach a third, so stray fire in a fight leaves buildings alone. The open question is kr0's second sentence. The GDD says slum buildings are "breakable chunk by chunk" (design/gdd.md:544, and :554), and the sim lets every kit building except relay spots and hall shells break. "Not everything is destroyable right now" reads as kr0 thinking most buildings cannot break, so the voxel look feels like a glitch, not damage. Ask kr0 to pick one:
(a) keep this (swap at a third);
(b) keep the kit look until the chunk actually falls (`Whole(District, Chunk)` returns `c.State == ChunkState.Standing` for every chunk, UndercityKitView.cs:70, a one-line change) and show damage with cracks or sparks on the kit mesh;
(c) make most Undercity kit buildings unbreakable, which is a rule change (GDD) and a sim change with a protocol bump.
I recommend (b): it matches "shouldn't change its appearance" without touching a rule.

**F2. When a building does swap, it is half kit and half voxels, in a different palette.** Severity: later (art, plan wave 4). `kitview/hit-stage--r9-insertion-kit-wall.jpg`: the left third of the block keeps its kit windows, the right two thirds turn into blue, purple and rust voxel patches against the kit's green-grey. Cause: kit buckets are per chunk (UndercityKitView.cs header). Only the hit chunk drops out, and the baked voxel inks do not use the kit's vertex palette. Smallest fix: tint each dropped chunk's voxel columns with its bucket's mean kit colour (DistrictView.UcKit.cs, where `ucKitShown` is filled, ~l.75 and ~l.137). Option (b) in F1 makes this mostly moot.

**F3. A paver band now runs through the middle of the empty lot at (64, 400).** Severity: **must-fix now**. Compare `slum/before-s4/night--r9c-slum-insertion-bare.jpg` (plain asphalt) with `slum/after-s4/night--r9c-slum-insertion-bare.jpg` and `after-4242/` (two pale lines running from the mech's feet to the far side, plus a pale line across the bottom). Alley x 60 to 76 crosses an open lot with no building on either side, so its 2 m "footway" bands are sidewalks with no wall to belong to. Cause: UndercityFloor.cs:150-164 paves the alley band on every floor cell of the rect. Smallest fix: in that loop, pave an alley band cell only when there is a `bld` cell within `AlleyBand + 1` cells on its own side of the alley (the side the band hugs). Otherwise leave it as asphalt. Plazas and kerb strips are not affected.

**F4. The lot itself is still the bare spot kr0 stood in.** Severity: **kr0 call** (the map). The r9c frames show 56 x 90 m of empty asphalt with a parked car. The debris rules correctly place nothing in the open (a wall behind, 12 m free). The builder's note says only the map can fix it. Options for kr0: (a) author a lot or two there in the hand-made map (kr0's maps rule); (b) view-only: dress it as a fenced yard (a chain-link or hoarding edge on the lot line, two container hulks or a scrap pile against the fence, gravel tone on the floor) that keeps a 7 m lane. (b) is a plan-sized task, not a fix.

**F5. Dark heaps do not read away from lamp light.** Severity: **must-fix now** (cheap, and it decides whether kr0 sees any change). The heaps read in `after-s4/night--a5-slum-signs-eye.jpg` (crates by the wall), `night--r3-row-street-87.jpg` (bags at the shop door) and `night--e1b-west-spine-end.jpg` (crates by the stair, litter on the paver). In r7, c6, c8 and r9c almost nothing new shows. Cause: bags `2b2f33`, `3a3d44`, `2f3a36` and the bins `3f4c58` and `4d5a52` sit within a step of the night asphalt (StreetProps.cs:374). Smallest fix: lift BagCol to `4a4d52`, `5a564e`, `3f4a44` (keep one dark), and BinBody one step lighter, and add the litter's pale paper `c8c0a8` as one small scrap on every Bags and Bin heap. Same draws.

**F6. Debris is placed map-wide, not only in the slum.** Severity: later, kr0 call. `UndercityDebris.Plan` (UndercityDebris.cs:79) has no x < 306 gate, and `PavedRects()` paves every plaza, civic and podium included (UndercityFloor.cs:217-231). The notes only count the area west of x 306. Trash heaps on the State's civic strip and the Uplink podium may be wrong for a State space (red, white, gunmetal, and kept clean). Either gate heaps to the slum bands or halve the cap east of x 306. Shoot one civic and one podium station to judge.

**F7. Ads: fixed, two leftovers.** Accept: `ads/after/{day,night}--r9b-insertion-ads.jpg` and `--r9c-insertion-board-close.jpg` show the ROOMS face clean, with no ink lines across it; the doubled frame in `before/day--r9b` is gone. Leftovers:
- (later) The fallback path, when `look adpics` is off, still sets `uc holo screens` to queue 3000 (UndercityLandmark.cs:578), so the same lines come back under that toggle. Use `ScreenQueue` there too, if HlHolo has DepthOnly and DepthNormals passes; if it does not, leave it and note it.
- (later, watch) At 2450 with ZWrite off, the screen draws before any later 2450 cutout behind it, which can then paint over it. Clear flags are SolidColor and depth priming is off, so the sky cannot overwrite it. Low risk today.
- (later, unconfirmed) Short black ink dashes float over the far skyline in the day frames (`after/day--r9c...` near 980,405, 1095,455 and 1120,330; also in `before/`). Not caused by this change; it needs a probe (likely the outline on the skyline card tops).
- (minor) In `after/day--r9c` the mast pole pokes a few pixels above the board's top-right corner (~890,185).

**F8. Load cost: the floor plan is laid out twice.** Severity: later. `UndercityDebris.Plan` calls `UndercityFloor.Lay(d)` again (UndercityDebris.cs:82), a second full pass over the map at load. Pass the plan in from the floor build, or cache it per district.

## Code checks (all diffs)

- **Undercity only:** the kit view runs only under `Wanted` (Under.Kit). Debris needs `Profile == Undercity`, `UndercityDressing.On` and `look ucfloor`. The paving is in UndercityFloor. The screen queue is set in UndercityLandmark only. Foundry: no change. Pass.
- **Determinism:** debris uses `HlDressing.Hash` streams with its own salt, sorted mouths and sorted cell keys. The exclusion lists are order-free. No Random, no time. Pass.
- **No colliders:** `Emit` adds a MeshFilter and MeshRenderer only, shadows off. Debris is walk-through, as the notes say. Pass.
- **No Sim change:** none of the four commits touch `Sim/` or `Core/`. `Destroyable` only reads `District.Standing` and `Immune`. Pass.
- **Floating and sunk pieces:** I checked the box maths. The bin lid sits on the body, the top bag sinks 2 cm, and the leaned pallet's lower edge rests 2 cm above the base pallet (0.28 m against its 0.26 m top). Nothing floats more than 0.3 m. Pass.
- **Lane clear:** a 7 m middle band plus 5 m spacing and a cap of 5 per side per 100 m. No heap stands in a lane in any frame. Wave 0 kerb piles are unchanged (29), not re-added. Pass.
- **Ink and palette:** boxes in browns, greys and soot, no pink or cyan, and they read as drawn where lit (e1b, a5). Pass, apart from F5.
- **Z-fighting and seams:** none seen at the new paving edges. The kerb-strip slab outline in `after-s4/night--r7-slum-lane.jpg` reads as a raised slab. Pass.
- Pre-existing and out of scope: the bright blue box in a7 and r9b is in the before frames too.

## Smallest fix list for the next pass

1. F3: guard the alley band with a building cell nearby (UndercityFloor.cs:150-164).
2. F5: lift the bag and bin tones and add a paper scrap (StreetProps.cs:374 and the Bags and Bin cases ~l.385-405).
3. Ask kr0: F1 (a, b or c) and F4 (a map lot, or a fenced-yard dressing task). F6 when convenient.

Verdict: pass-with-fixes
