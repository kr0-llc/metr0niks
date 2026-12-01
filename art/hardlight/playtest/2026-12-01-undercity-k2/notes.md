# Undercity K2 and K3: clutter cuts and the grey cloth (2026-12-01)

kr0: "reduce clutter and bad dressing in hardlight undercity ... we prefer a well crafted hand made map." Rule: fewer, better pieces; every prop serves its street. View only (no `Sim/`, `Net/`, `Gen/`, map or harness change).

- Before: `art/hardlight/playtest/2026-12-01-undercity-k1-baseline/` (run.log). After: this folder (run.log, 40 frames), same harness, pinned seed 4242, night then day, audio off.
- Counts below are from the two run.logs (`UCCR plan`, `UCCR class`, `UCCR items`, `UCCR streetprop`, `UCCR board`). The planner test in `HardlightUndercityClutterCutsTests` sees the same 1 606 pieces as the harness.

## K3: the grey cloth

- `UndercityPlan.ClothOn` (static bool, false) is the one switch for task A1. Off: the planner places no laundry span, no tarp, no plaza sail, no laundry or tarp swag, no market laundry string and drops the roof laundry lines; the builder (`UndercityDressing.Line`, `Sail`, the market pole string) also skips cloth, so a hand-made piece list cannot draw a grey square either. The wires, the string lights and the red State banner (2, `span banner`) stay.
- Result (log): laundry lines 122 -> 0 (1 037 cloths -> 0), tarp lines 27 -> 0 (163 strips -> 0), sails 35 -> 0 (199 strips -> 0). Frames a2, r1, c6, c7, c8, e4, a5: no grey or dark square anywhere; a5's floating tan sail and e4's tarp bridge are gone.
- To bring cloth back in A1: set `ClothOn = true`, give the cloth a texture in `UndercityDressing` (the `Laundry` and `Tarps` palettes are still there); a test (`Cloth_SwitchedOnPlacesLaundryTarpsAndSailsAgain`) proves the code path is alive.

## K2: counts, before -> after (seed 4242)

| Class | Before | After | Audit target | How |
| --- | --- | --- | --- | --- |
| All placed pieces | 3 689 | 1 606 | about 1 900 | all of the below plus cloth |
| Ground marks (all) | 2 339 | 806 | 950 | `GroundShare` 0.5, exclusive branches (a failed gate drops the mark, it no longer turns into an arrow), arrows and dashes only on a street 14 m or more across, dashes 70 percent kept, bays and gutters within 4 m of a wall, market floor arrows every 6th step and oil every 4th, lane-wall foot marks every 4.2 m (was 2.6) |
| of which Dashes / Patch / Arrow / Oil / Manhole / Stencil | 691 / 377 / 327 / 267 / 181 / 160 | 267 / 136 / 79 / 90 / 46 / 61 | 250 / 150 / 110 / 100 / 70 / 60 | |
| Bays + Gutter | 268 | 65 | 140 | under target: a bay needs a wall within 4 m |
| Lane wire | 212 | 119 | 90 | `LaneWireSpacing` 12 (was 7), keep 40 (was 60) |
| Span cable | 117 | 84 | 50 | street spans kept 45 or 70 percent (was 65 or 92), one cable, a second half the time, no third; market extra strings 2 -> 1 (the laundry one is gone) |
| Swag string lights | 35 | 52 | keep | tarp and laundry swags are dropped without taking the spacing slot, so more lit swags fit (kept: warm string lights, they are the shop warmth) |
| Kerb pile | 83 | 23 | 30 | share 30 / 40 (was 60 / 88), none on a street under 14 m (`PileMinFree`), none within 8 m of another |
| Corner stack blades | 52 | 19 | 25 | share 40 (was 75), 2 to 3 high (was 2 to 4) |
| Puddles | 101 | 51 | 60 | none under a blade sign (stall signs keep theirs) |
| Signs, Round plates | 23 | 8 | about 100 signs | `ExtraShare` 15 (was 25), `SignsPer8Max` 2.5 (was 2.95); the second sign of a bay is mostly a round plate |
| Market stalls | 31 | 18 (market group 43 -> 28 with the street life) | 22 | gap 35 percent (was 14), pitch 5.0 m (was 4.2); the 14 m lane is unchanged |
| Mouth glow, counter, awning | 29 each | 27 each | keep | the two lane-blocking mouths (junction cells, a counter or awning within 6 m of the street's middle on a 14 m street) are gone, the shop mouths on the kerb are untouched |
| Roof clutter (antenna, dish, shack, tank) | 351 (165, 69, 60, 57) | 195 (56, 53, 46, 40) | about 170 | one antenna a roof at most; a block's biggest roof 2 pieces, others 1 and a quarter bare; kit roofs 1 to 2 (big), 1 in 3 of mid roofs bare, 1 in 4 of small roofs dressed |
| Floating roof pieces | 8 | 0 | 0 | `UndercityPlan.Seated`: the middle and four corners of the footprint need roof voxels at the roof top and under it (Clusters and KitRoofs) |
| Street props: Bollard / NewsBox / Barrel | 40 / 10 / 6 | 19 / 5 / 3 | 20 / 5 / 3 | caps in `StreetPropKit.Rows` (Undercity only: `StreetProps.Place` returns for other profiles) |
| Old items: Trim | 1 311 | 779 | 700 | `HlDressing.UcCorniceShare` 110 (was 200 of 256), `UcBandShare` 70 (150) |
| Old items: AC / Pipe | 267 / 235 | 171 / 131 | 250 total | `UcAcShare` 70 (140), `UcPipeShare` 40 (80) |
| Old items: Crate | 33 | 23 | 15 | `UcCrateChance` 10 (36) |
| Pasteups | 74 (37 plain, 37 torn) | 43 (19 plain, 24 torn) | 40 | `Billboards.UcMaxPosters` 45, `UcMaxPasteGroups` 25 (Undercity only; the shared 90 and 40 are the Foundry's and unchanged) |
| Renderers / vertices (whole scene) | 3 012 / 4.44 M | 2 951 / 4.07 M | | |

Foundry output is unchanged: every thinning is behind `ctx.Lv.Profile == Undercity` (HlDressing, Billboards) or in Undercity-only code (StreetProps returns early for other profiles, the planner returns for other profiles).

## Draws and tris, night stations (before -> after)

| Station | Draws | Tris |
| --- | --- | --- |
| a2 market screens | 5 704 -> 5 558 (-2.6%) | 2.58 M -> 2.30 M |
| c7 market overhead | 6 066 -> 5 926 (-2.3%) | 2.57 M -> 2.31 M |
| c8 street banners | 5 644 -> 5 492 (-2.7%) | 2.70 M -> 2.33 M |
| r1 spine junction | 4 712 -> 4 611 (-2.1%) | 1.73 M -> 1.64 M |
| r3 row street 87 | 5 463 -> 5 274 (-3.5%) | 2.67 M -> 2.40 M |
| r4 west ramp | 4 553 -> 4 386 (-3.7%) | 2.21 M -> 1.86 M |
| a7 kerb strip | 4 795 -> 4 693 (-2.1%) | 1.65 M -> 1.57 M |
| e4 south edge | 453 -> 436 (-3.8%) | 0.89 M -> 0.84 M |
| a5 slum signs | 1 742 -> 1 773 (+1.8%) | 1.31 M -> 1.14 M |
| c6 lane cables | 1 799 -> 1 826 (+1.5%) | 1.42 M -> 1.24 M |
| r7 slum lane | 1 621 -> 1 654 (+2.0%) | 1.45 M -> 1.29 M |
| t0 top-down (night) | 7 672 -> 7 545 (-1.7%) | 2.57 M -> 2.17 M |

As the audit said, draws fall only a few percent (the district columns and kit buildings are the bulk and K2 does not touch them); triangles fall 7 to 15 percent. The three small rises (a5, c6, r7) are inside the frame-to-frame spread of the shots (the same station moves by 1 to 2 percent on a re-run: the street lamps and view culling differ); every frame there lost its clutter. Full list in both run.logs.

## What I kept against the audit, and why

- State camera masts in the lane (7): not touched. Five are the transit deck's own and the audit allows leaving them; the other two are in `UndercityState` (not on K2's file list).
- Lamp posts (about 290): L1 owns them.
- String lights: all kept, and the swag lights rose from 35 to 52 (see above). The shop warmth reads best in a2, c7, c8.
- Signs: 123 -> 107 (about 100 target): the shop signs over lit shops stay; only the second sign per bay and the density cap were cut.
- Kerb awnings (10), mouths, counters, string lights, market core (14 m lane, aisles, street life), the deck State masts: unchanged.
- Bays and gutters ended well under target (65 vs 140) because the wall-distance gate is now 4 m; the street floor reads calmer and the kerbs still have their painted edge, so I did not loosen it.

## Tests

- New: `HardlightUndercityClutterCutsTests` (11 tests, EditMode): ClothOn default off; no laundry, tarp or sail piece while off; wires, lights and the State banner kept; cloth back when switched on; no kerb pile on a street under 14 m and none within 8 m of another; every roof piece seated on roof voxels; at most one antenna a roof; `Seated` itself; count caps on seed 4242; the shared Foundry constants unchanged and the Undercity caps thinned; street prop caps.
- Changed (deliberate, no rule broken): `HardlightDressingRuleTests` pins for seeds 4 and 42 re-pinned (12 278 -> 8 131 and 12 452 -> 8 289 items, sums 25 232 299.6 -> 16 824 686.3 and 25 421 279.2 -> 16 956 078.1) because the Undercity's wall-item shares are thinned. `HardlightFloatingPropsTests.TheReportedRaid...` counted every piece the seat pass hides against the AC units that float; with fewer trims and pipes that ratio moved, so it now counts the hidden AC units alone (same rule, same bound).
- Already red on this branch before my change (checked by running the same classes on the untouched tree): `HardlightFloatLintTests.NoUndercityDressingPieceFloatsOffTheCollision` (2 kit near pieces), `HardlightDistrictScaleTests.ClutterStaysOffTheWalkingLanes` (a crate at 110, 115), `HardlightUndercityLookTests.Look_UndercityOffLeavesHlDressingByteEqualToToday` and `Signs_AllThreeHeightBandsOnEverySeed` (seeds 26 to 42 have no roof sign). Not touched; they belong to whoever owns those pins.
- Also re-pinned: `HardlightBoardsTests.Place_BoardListHashIsPinnedForSeeds1_4And42` (the thinned paste-ups and wall items change which faces boards take: 5494427888154490586, 16612042089306680622, 8640087100139891336 -> 2522887776516555133, 17798248915154646644, 6104605302025057357). `Glow_NoneByDay...`, `Materials_BoardsMultiplyByVertexColour` and `Slogans_EverySloganCutKeepsAllItsLettering...` in the same class fail identically on the untouched tree.
- utest: `npm run utest -- --changed` (546 tests) then `--class` on the fixed classes. Passing now: the 11 new tests, both dressing pins, `HardlightFloatingPropsTests` (7), the board pin, `HardlightStreetPropsTests`, and the rest of the changed set. Red and untouched: the five pre-existing failures listed above and the three Boards ones.

## Fix pass (implementer, 2026-12-01)

Critic must-fix items only.

1. A/B leak fixed: the K2 thinning gate now also requires `LookProfile.Undercity` at `Runtime/Dressing/HlDressing.cs:286` and `Runtime/Dressing/Billboards.Place.cs:614`. Other K2 gates checked: `StreetProps.Place` returns early for non-Undercity profiles (`StreetProps.cs:68`) and the `UndercityPlan*` and `UndercityDressing` code only runs when the Undercity look is on, so nothing else leaks.
   `Look_UndercityOffLeavesHlDressingByteEqualToToday` is still red, and not because of K2: with the thinning gate forced to `false` (so `HlDressing.cs` behaves as at HEAD) the pin `701923:be431e43` still mismatches. The pin is from 2026-11-24 and other commits to `HlDressing.cs` and the Undercity map since then moved it (not re-pinned). It needs a re-pin pass, not a code change here.
2. `HardlightDistrictScaleTests.ClutterStaysOffTheWalkingLanes` is green now (7/7) with the K2 crate chance (10 of 256); no code change needed.
   `HardlightFloatLintTests.NoUndercityDressingPieceFloatsOffTheCollision` stays red: 2 of 12239 pieces, both `kit lod/kit near` meshes from `UndercityKitView` (3 vertices, 0.1 m, at (230.9, 43.5, 127.2) and (65.1, 53.5, 128.8), 1.5 m above the voxels). They are stray slivers in the kit building meshes (source art or export), not placed dressing, so a placement rule cannot seat them; not touched.
