# Undercity clutter audit (K1), 2026-12-01

kr0's ask: reduce clutter and bad dressing, a well crafted hand-made map. Rule for the cuts: fewer, better pieces; every prop serves its street. This is task K1 of [the visual plan](../plans/2026-12-01-undercity-visual-plan.md): measure and list, change nothing in the game. K2 applies the cut list, K3 removes the grey cloth.

## How it was measured

- Harness: `unity/Assets/Hardlight/Tests/PlayMode/UndercityCritiqueCapture.cs` (new: folder and station filter from `Temp/uccr-out.txt` and `Temp/uccr-only.txt`, a dressing census, `run.log` in the out folder, the seed pinned).
- **Seed pinned to 4242.** The campaign's own seed is random, so two runs had 3 566, 3 774 and 3 958 pieces. The harness now rebuilds the dressing on seed 4242 after the drop-in; two runs agree to the piece (3 689). The 2026-12-01 critique frames were shot on other seeds, so their counts differ a little.
- Baseline run: Editor on main build of this branch, night then day, audio off. Frames and log: `art/hardlight/playtest/2026-12-01-undercity-k1-baseline/` (`run.log` has every number below; `UCCR class`, `UCCR view`, `UCCR shot`, `UCCR census` lines).
- Pieces are counted from the placement (`UndercityPlan.Place`, the same list the builder draws; they match: 3 689 and 3 689). Merged meshes hide counts, so the renderer census is only for draw cost.
- **Street length, per 100 m:** the map's street and alley rectangles in `unity/Assets/Hardlight/Resources/Maps/undercity.json`, long side of each, summed: 7 674 m of streets plus 912 m of alleys = **8 586 m** (plazas and yards left out; overlaps at crossings not taken off, so the length is about 7% high and the per-100 m counts about 7% low). The slum (x under 306) is **6 226 m**, the east half (x 306 to 768) 2 360 m.
- Finding: street dressing is placed **only west of x 306** (`MaxX = AvA`, `UndercityPlan.cs`). The east half carries 17 pieces in all. So "per 100 m" is a slum number.
- Lane test: a ground piece "blocks a lane" when it stands within 6 m of the middle of its street, on a street 14 m wide or more (free run across the street, both sides). Float test (approximate): a wall piece needs wall behind it at its height, a roof piece a roof under it.
- "Repeats in one view": pieces of one class inside the camera frustum, within 110 m, at the 34 night stations (`UCCR view` lines). The harness's first shot e1 is **not** warm-up noise (377 draws, e1b 376).

## Headline numbers

| | Count | Per 100 m, whole map | Per 100 m, slum |
| --- | --- | --- | --- |
| All placed pieces | 3 689 | 43 | 59 |
| of which flat ground marks | 2 339 (63%) | 27 | 38 |
| of which everything else | 1 350 | 15.7 | 21.7 |
| Hanging cloth pieces drawn as flat boxes | 1 037 laundry cloths, 163 tarp strips, 199 sail strips, 2 banners | | |
| Old HlDressing items still drawn (Trim 1 311, AC 267, Pipe 235, Shutter 182, Graffiti 112, Crate 33, Cable 24, signs 13) | 2 177 | 25 | |
| Street props (Bollard 40, Stencil 11, NewsBox 10, Vending 7, Barrel 6, Mast 6, Kiosk 5, Wreck 3) | 88 | 1.0 | |
| Sodium lamp posts (HlWeather, one per 28 m cell, 7 m tall) | about 290 | 3.4 | |
| Boards (State pasteups 74, 37 of them torn; fields 47; walls, roofs, poles 16) | 137 | | |
| State kit (masts 30, legs 8, docks 6, screens 6, fortresses 4, banners 2) | 56 | | |

Draw cost, night (draws, million tris): slum shopfront streets 4 700 to 6 100 draws and 1.7 to 2.7 M tris (r1 4 711, r3 5 462, c7 6 065, c8 5 643, a2 5 703, a7 4 794); the top-down t0 7 671; edges and the deck 380 to 1 500 (e1 377, e1b 376, r5 1 454). Whole scene: 3 012 renderers, 4.44 M verts; of those the 32 m region meshes (lit 249, neon 228, halo 29, decals 44, shutters 60) and 219 kit buildings are most of it, plus 1 536 voxel column renderers. About 190 street objects are single renderers (crates 92, bollards 40, cables 24, barrels 6, masts 6, kiosks 5), each one a draw.

## Counts per class (baseline, seed 4242)

"Slum" means x under 306. Every class below is slum only unless it says east.

| Class | n | per 100 m (slum) | In lane | Floats | Repeats over 3 in a view (views, worst) |
| --- | --- | --- | --- | --- | --- |
| **Ground marks** (flat decals) | 2 339 | 37.5 | no (flat) | no | see below |
| Dashes | 691 | 11.1 | | | 19 views, 81 (a5) |
| Patch | 377 | 6.1 | | | 16, 44 (c6) |
| Arrow | 327 | 5.3 | | | 15, 42 (a5) |
| Oil | 267 | 4.3 | | | 17, 33 (c8) |
| Manhole | 181 | 2.9 | | | 11, 20 (a5) |
| Stencil | 160 | 2.6 | | | 11, 26 (c6) |
| Bays 137, Gutter 131, Cones 24, BayBox 18, Grate 11, Hatch 6, Tyre 6, Crates 3 | 336 | 5.4 | | | Bays 9 views, 16; Gutter 10, 12; Cones 5, 16 |
| **Overhead wires and strings** | | | | | |
| Lane wire (thin lane strings, cables, lights, laundry) | 212 | 3.4 | view only, 11 m up | no | 13, 26 (c7) |
| Span cable | 117 | 1.9 | view only | no | 12, 15 (r7) |
| Span string lights 32, swag string lights 35 | 67 | 1.1 | view only | no | 5, 13 (c8); swag 4, 6 |
| **Hanging cloth** (the grey squares) | | | | | |
| Laundry lines (span 32, swag 20, the rest inside lane wire and market strings), 1 037 cloths in all | 122 lines | 2.0 | view only | no | laundry 5, 9 |
| Tarp (span 1, swag 12), 163 strips | 13 | 0.2 | view only | no | swag 1 |
| Plaza sail (sloping cloth, two poles, lights) | 35 | 0.6 | poles at the kerb | looks floating in a5, e4 | 2, 4 |
| State banner (red, hung on a market string) | 2 | 0 | | | 0 |
| **Shopfront** | | | | | |
| Mouth glow, counter, awning (each) | 29 | 0.4 | 2 each in junction cells | no | 6 views, 7 |
| Kerb awning | 10 | 0.2 | no (min 6.5 m off middle) | no | 1, 4 |
| Kerb pile (crates, barrels, sacks) | 83 | 1.3 | **5** (alleys, 12 m wide, no lane rule) | no | 5, 8 |
| Puddle (sign-lit) | 101 | 1.6 | flat | no | 7, 17 (c1) |
| Signs: Round 23, StateNotice 22, Blade 17, Pill 17, BladeStack 14, Grille 14, Box 12, Arrow 4 | 123 | 2.0 | wall, at most 1.2 m proud | no | Round 1 view, 6; Pill 2, 5; Blade 1, 4 |
| Corner stack blades (unlit painted boards, 2 to 4 high) | 52 | 0.8 | wall | no | 7, 12 (c1) |
| **Market** (x 40 to 200, z 190 to 220 and the z 97 street) | | | | | |
| Stall with canvas awning | 31 | 0.5 | no (14 m lane clear, min 12.5 m off middle) | no | 4, 19 (c5, a2) |
| Cart 5, vehicle 2, barrels 2, kiosk 1, pole pairs 2 | 12 | 0.2 | no | no | 0 |
| **Roof clutter** | | | | | |
| Antenna | 165 | 2.7 | n/a | 3 | 5, 12 (r3) |
| Dish 69, shack 60, water tank 57 | 186 | 3.0 | n/a | 5 | dish 4 views, 5; shack 2, 4; tank 1, 7 |
| Roof frame sign | 2 | 0 | n/a | no | 0 |
| **Street props** (StreetProps) | 88 | | none in a lane | none (the placer drops any that float) | |
| Bollard 40 (rows of 3 to 5), stencil plate 11, news box 10, vending 7, barrel 6, mast 6, kiosk 5, wreck 3 | | | | | |
| **State kit** | | | | | |
| State camera masts | 30 | | **7** within 6 m of a street's middle: 5 on the 14 m transit deck, (15, 470), (484, 225) | no | |
| **Old HlDressing items** (State and Infra walls, Slot rules) | | | | | |
| Trim 1 311, AC unit 267, Pipe 235, Shutter 182, Graffiti 112 | 2 107 | | wall | no | not in the `UCCR view` set (merged) |
| Crates and bins | 33 (92 objects) | | 0 (placer needs a 16 m lane) | no | |

## Bad dressing seen, by frame

Critique set `art/hardlight/playtest/2026-12-01-undercity-critique/` (random seeds) and the new baseline (seed 4242).

| Frame | What reads wrong |
| --- | --- |
| a2 market | Two rows of blank grey and dark-blue rectangles (laundry cloths and tarps) hang across the whole lane under the cable web; three more over the left wall. On seed 4242 there are far more, dark squares on the whole top half. They read as missing textures. |
| r1 spine junction | About 14 big grey panels along the top third, some 4 m wide, one pair directly over the junction. The shop, neon and crossing below are good. |
| c7 market overhead | Squares on three strings plus three or four layers of cable and lights (lane wire count 26 in view). |
| c8 street banners | Dense lattice of lights, cables and squares up the street; a tan sail on the right is a flat slab. |
| c6 / r7 slum lane | Laundry cloths in pink, ochre and grey are readable but identical in size and repeated 8 to 10 times; patches, dashes and arrows run in several directions on the asphalt (c6: 76 dashes, 44 patches in view). Two thin posts (HlWeather lamps) cross the foreground in r7. |
| a5 slum signs (eye) | A large flat tan sail hangs in mid-air at the right with one pole at one corner: it looks floating. 81 dash marks in view. |
| a7 kerb strip | Close on a building face, no dressing issue; the lamp head is at mech height. |
| e1 west insertion | Clean. Dashes scattered in two directions on the apron, no stop. |
| r3 row street 87 | Fine at the shop (pink vertical neon, blades); lamp head huge in the foreground; kerb pile, dashes and hatches pile up on the left. |
| e4 south edge | A tan swag tarp spans the whole street at the top like a bridge; three layers of cable above it. |

## Cut list for K2

Targets are per whole map (seed 4242 baseline to target). Rule used: stalls at kerbs and signs over lit shops stay (the slum should stay lively at the shopfronts); everything that fills space between them is thinned. View caps: at most 3 of any class in one frame (shop signs 5, ground marks 25 in all, wires 8 in all).

| Class | Now | Target | What to change (file:line) |
| --- | --- | --- | --- |
| Laundry cloths (grey squares) | 1 037 | **0** until A1 | Stop drawing them: delete the cloth loop in `UndercityDressing.Line` (`UndercityDressing.cs:827-836`, the `Laundry` palette at `:752`). Optional, plan side: in `UndercityPlan.Street.cs` `Span` set `laundry` false (`:258`, the `kind` table) and in `Swag` fold laundry into lights. The wire stays. |
| Tarp strips | 163 | **0** until A1 | `UndercityDressing.cs:792-804` (`tarp` boxes; `Tarps` palette `:785`). Plan: `UndercityPlan.Street.cs:256` (`bool tarp`), `Swag` `:359` (`tarp` share 25%). |
| Plaza sails | 35 | **0** until A1 (or keep only those with two poles that touch the wall) | `UndercityPlan.Street.cs:395` (`Sail`: `return` at the top); the builder `UndercityDressing.cs:757` (`Sail`). They are the floating slab in a5 and e4. |
| State banner | 2 | keep, textured later | `UndercityPlan.Street.cs:257` (14% of market spans); red cloth with a white eye. |
| Ground marks, all | 2 339 | **950** (15 per 100 m slum) | `UndercityPlan.Street.cs:775` `float any = (lane ? 0.62f : 0.30f) * wear * 1.3f`: multiply by 0.45. Branches at `:786-796` set the mix. |
| Dashes | 691 | 250 | `:793` (`else { kind = Mark.Dashes ... }`): place only when the street has a lane pair (an axis), never in alleys. |
| Patch | 377 | 150 | `:786` (`roll < 17`): drop to 8%. |
| Arrow | 327 | 110 | `:790` (`roll < 54`) and the market floor `MarketFloor` (`:583`, pairs every third step): arrows only where there are lanes (R2). |
| Oil | 267 | 100 | `:787` (`roll < 29`) and `MarketFloor` (`if (!NoR8 && step % 2 == 0)`): half. |
| Manhole | 181 | 70 | `:788` (`roll < 36`): 7% to 3%. |
| Stencil | 160 | 60 | `:791`. |
| Bays 137, Gutter 131 | 268 | 140 | `:789`, `:792`: wall distance 6 m to 4 m. |
| Cones, BayBox, Grate, Hatch, Tyre, Crates | 68 | keep | These are market and lane pieces. |
| Lane wire | 212 | 90 | `UndercityPlan.Street.cs:328`: `LaneWireSpacing = 7` to 10, `LaneWireKeep = 60u` to 40u. |
| Span cable | 117 | 50 | `:281-293` (`web`): keep the first cable, a second one half the time, delete the third (`:293`). Market extra strings `:273` (`for e = 1..2`) to one. |
| String lights | 67 | keep, cap 8 per view | These are the shop warmth. |
| Kerb pile | 83 | 30 | `:157` `ClutterShare = 60` to 30, `PlazaClutterShare = 88` to 40; in `Clutter` (`:443`) no pile when `b.Free < 14` (the 5 in-lane ones are alleys), and none within 8 m of another. |
| Mouth glow, counter, awning | 29 each | keep | Lit shopfronts. Optional `MouthShare = 50` (`UndercityPlan.cs:96`) to 45. |
| Kerb awning | 10 | keep | `AwningShare = 80` (`:157`) only matters if a frame shows more than 4. |
| Signs, all | 123 | about 100 | `UndercityPlan.Signs.cs:13` `ExtraShare = 25` to 15 (the second sign on a bay); `SignsPer8Max` (`UndercityPlan.cs:172`) 2.95 to 2.5. |
| Corner stack blades | 52 | 25 | `:157` `StackShare = 75` to 40; `:497` `want = 2 + ...%3` to `2 + ...%2`. |
| Puddles | 101 | 60 | `UndercityPlan.Street.cs:140` (`Puddle`): none under a blade (only under stall signs). |
| Market stalls | 31 | 22, cap 12 per view | `:660` gap `h % 100u < 14u` to 35; `:520` `MarketPitch = 4.2f` to 5.0f. |
| Antenna | 165 | 60 | `UndercityPlan.Roofs.cs:237-271` (`Clusters`): at most one antenna per roof. |
| Dish, shack, tank | 186 | 110 | `Roofs.cs:13` `MinClusters = 2, MaxClusters = 4` to 1 and 3. |
| Floating roof clutter | 8 | **0** | In `Clusters`: skip a cluster whose footprint corners have no roof voxel under them (3 antennas, 2 dishes, 1 shack, 2 tanks fail the support test; one position each is in the log's `floats` column). |
| Street props | 88 | 50 | `StreetProps.cs:21-29` (`Cap`): Bollard 40 to 20, NewsBox 10 to 5, Barrel 6 to 3; Vending, Kiosk, Mast, Wreck keep. |
| State camera masts in the lane | 7 | 0 | `UndercityState.cs` (`MaxCrossings` `:91`, `FindCrossings` `:401`): stand them at the kerb or the deck edge, not within 6 m of the middle. K2 may leave the deck ones: they are the deck's own. |
| Old items: Trim | 1 311 | 700 | `HlDressing.cs:294` cornice `< 200` to 150, `:296` band `< 150` to 90. |
| Old items: AC 267, Pipe 235 | 502 | 250 | `HlDressing.cs:395` `< 140` to 70, `:403` `< 80` to 40. |
| Old items: crates | 33 (92 objects) | 15 | `HlDressing.cs:81` `MaxCrates = 170` to 40. |
| Boards (pasteups) | 74 | 40 | `Billboards.cs:35` `MaxPosters = 90` to 45, `MaxPasteGroups = 40` to 25. |
| Sodium lamp posts | about 290 | owned by L1, not K2 | `HlWeather.cs:20` `LampSpacing = 28f`; the head sits at mech height (plan L1). Not in K2's file list. |

Expected effect on the baseline: 3 689 placed pieces to about 1 900 (about 25 per 100 m of slum, 11 without ground marks), no flat grey cloth, no floating slab, at most 8 wires and 3 repeats of any class in one frame. Draw calls should drop mostly from the 190 single renderers (crates, bollards, cables) and the roof clutter merges; the district columns and kit buildings (the bulk of the 4 700 to 6 100 draws) are not touched by K2, so expect the slum frames to fall by about 5%, not 50%.

## For K2 and K3

- K3 is the first three rows: laundry cloths, tarp strips and sails. Keep the wires and the lights, and the red banner. A1 brings the cloth back as textured pieces, at most one per 40 m of street.
- Re-run the harness with the same pinned seed after each task: `echo <out> > unity/Temp/uccr-out.txt`, optional `unity/Temp/uccr-only.txt` (`a2,r1,c6` and a line `noday`), then `unity command test run --mode PlayMode --filter Hardlight.Tests.UndercityCritiqueCapture --include_explicit true --async_tests true`. `run.log` lists draws, tris and per-class counts.
- Another worktree's method-reload watcher can log an error during a run; the harness ignores failing log messages for that reason.
- All of this is placement and view only: no `Sim/`, `Net/` or map file changes are needed, and the hand-made map (`undercity.json`) is untouched.
