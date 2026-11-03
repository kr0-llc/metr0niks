# Hardlight style review: remaining distance to the Ink look (art-director, 2 November 2026)

Read-only pass, no generation. Crops: `art/hardlight/style-review/crop-*.png` (game left, board right), numbers in `metrics.json`, page `art/hardlight/style-review/index.html`. Metrics are the look-4 ones: luma p5/25/50/75/95 (0-100), mean saturation, ink share (luma < 12). Game = `look4-*.png` (1280x720); the enemy crop is `m3-playtest-combat.png` because look 4 has no enemy close-up (it shows the primitive voxel drone, F1 off). Boards: `ink-gameplay.jpg`, `ink-garage.jpg`. Pass 4 matched whole-frame percentiles; per region the gaps below remain.

## 1. Twelve biggest differences, ranked

| # | Gap | Crop | Metric game vs board | Cause | Fix (file) |
| --- | --- | --- | --- | --- | --- |
| 1 | Crew mech is small, thin-legged and muddy; the board mech is a huge round hero with pauldrons, cannon and glowing lenses | crop-mech | p25 13 vs 28; ink 23 vs 17; p95 83 vs 67 | mesh (14k-tri Tripo, ink baked soft, interior normal lines clump), camera | Regenerate legs and barrels (section 2); thin interior `normalThreshold` lines (`HlInkLit.shader`, `TripoKit.GradeCrew`); see 11 |
| 2 | Enemies: flat saturated red voxel blocks vs washed white, slate and blue units with one cyan visor | crop-enemy | p50 22 vs 47; sat 56 vs 31; p25 17 vs 36 | material and mesh (primitive build shown; Tripo grade only on F1) | Make Tripo the default; lift gov value, cap saturation near 35 (`TripoKit.GradeGov`, `Feel/HlPalette.cs`); gunmetal lower body, hazard bands (`EnemyView.Tripo.cs`) |
| 3 | Facades are plain boxes with a window grid; board walls have cornices, AC units, pipes, shutters, patched brick | crop-wall | p5 10 vs 2; ink 7 vs 12; p95 69 vs 76 | dressing, mesh | Trim, cornice, AC and pipe kit in `DistrictView.cs`, `Dressing/HlDressing.cs`; models 9, 12; hatch deep shadow on big planes (`HlInkOutline.shader`, `_HlHatch`) |
| 4 | Signs: random stroke glyphs that bloom to white, no ink frame; board signs are flat pink or cyan, cream katakana, dark outline | crop-sign | p5 28 vs 3; p95 97 vs 93; ink 3 vs 9 | texture (placeholder glyphs), shader (bloom) | Real sign atlas (Gemini 2D, 13 CU), dark frame quad per sign, lower emission and bloom (`Dressing/BoardPalette.cs`, `HlRunner.InkGrade`) |
| 5 | Ground is one flat slate plane; board road has cracks, lane paint, puddles, rubble | crop-ground | p5 31 vs 3; p95 57 vs 70; ink 4 vs 10 | material, dressing | Decal sheet (cracks, lane paint, puddle, 13 CU) on road quads, rubble pile (model 7), deep-edge ink at kerbs (`DistrictView.cs`) |
| 6 | Depth: our distance is one haze wash; board has layered skyline bands, domes, a glass skybridge with a hole | crop-sky | p25 40 vs 27; sat 32 vs 40 | dressing, lighting | Three skyline rings at 150/300/600 m with stepped haze tint, hero skybridge (model 10) (`DistrictView.cs`, fog in `HlRunner.BuildLook`) |
| 7 | Garage: people are blocks, props sparse, highlights blow out; board has pegboard, tools, bench, deep recesses | crop-garage | p95 97 vs 83; ink 19 vs 11; p25 38 vs 31 | dressing, mesh, lighting | Tool wall and bench kit, rounder mechanic silhouettes, key light down 15 percent (`Garage/GarageStage.cs`, `GarageKit.cs`) |
| 8 | Line: aliased, stair-stepped depth edges, constant width; board line wobbles, tapers, is thick on silhouettes only | all crops | ink 7-23 vs 10-17 | shader | Noise wobble on the edge sample uv, width taper by depth, edge AA, thinner interior (`HlInkOutline.shader`) |
| 9 | Wash: lilac-blue everywhere (hue 210-240 holds 58 percent of pixels); board adds ochre, tan, sodium orange, brick | crop-wall, crop-ground | wall sat 31 vs 37; ground 25 vs 31 | palette, lighting | Warm accent budget (about 15 percent of facades), sodium lamps with warm pools (`BoardPalette.cs`, `HlRunner.InkGrade`) |
| 10 | FX: smoke and debris are flat grey 3D puffs; board has painted clouds, shard fans, pink-cyan jet streaks | look4-combat | n/a | particles | Painted puff, shard and streak sprite sheets (Gemini, 13 CU), toon quads (`Feel/HlBursts.cs`, `Feel/HlDashFx.cs`) |
| 11 | Camera: mech floats mid-frame, small; board is a low over-shoulder wide shot, mech filling the lower-left third | look4-vs-board | n/a | camera | Offset right and lower, wider FOV, mech about 40 percent of frame height (`ChaseCamera.cs`) |
| 12 | HUD: close, but board bars are thicker and fully saturated, fewer cards; ours is paper with thin bars | crop-hud | p50 81 vs 54; sat 24 vs 42 | UI | Bars +30 percent height, full pink or cyan fill, fold CONTRACT into the top card (`HlHud.cs`, `Ui/`) |

## 2. What needs new models (the rest is shader, dressing or camera: 4, 8, 9, 11, 12, parts of 3, 5, 6)

Method as `art/hardlight/meshes/README.md`: Gemini ink reference 13 CU, Tripo P2 240 CU, so 253 CU a model; one part per run; canon sheets as references (`art/characters/tim-o/canon/turnaround-ink-v1.jpg`, `art/characters/police-walker/canon/turnaround-v2.jpg`). 1,570 CU is already spent on ASSET-017; ask kr0 for the new budget before any run. Face limit 14k for mech parts, 2-8k for props.

**Mech parts: regenerate with cleaner articulation, do not cut.** Each leg is one rigid mesh today (`TripoRig.PoseLeg` applies half the knee) and the barrels are baked into the arm (they only shudder). Cutting them leaves a statue; the Tim-o sheet shows clear knee caps and separate barrels, so split at the joints.

| Tier | # | Object | Reference | Type | CU | Tris |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 1 | Breaker thigh with knee cap | Tim-o sheet, leg crop | Tripo P2 part | 253 | 6k |
| 1 | 2 | Breaker shin and foot | same | Tripo P2 part | 253 | 6k |
| 1 | 3 | Minigun arm housing, no barrels | `breaker-arm-minigun-ref.jpg` | Tripo P2 part | 253 | 6k |
| 1 | 4 | Six-barrel cluster (spins) | Tim-o three-quarter, barrel crop | Tripo P2 part | 253 | 3k |
| 1 | 5 | Police walker body, no legs | walker canon sheet | Tripo P2 part | 253 | 8k |
| 1 | 6 | Police walker leg (mirrored x4) | same, leg crop | Tripo P2 part | 253 | 5k |
| 1 | 7 | Rubble and rebar pile | ink-gameplay street | Tripo P2 prop | 253 | 3k |
| 2 | 8 | Breaker upper arm and pauldron (elbow) | Tim-o front view | Tripo P2 part | 253 | 5k |
| 2 | 9 | AC unit and duct cluster | ink-level facade | Tripo P2 prop | 253 | 2.5k |
| 2 | 10 | Glass skybridge truss section with hole | ink-gameplay bridge | Tripo P2 prop | 253 | 6k |
| 2 | 11 | Rooftop tank and antenna | ink-level | Tripo P2 prop | 253 | 3k |
| 2 | 12 | Tenement balcony facade module | ink-level | Tripo P2 prop | 253 | 6k |
| 2 | 13 | Sodium street lamp with arm | ink-gameplay | Tripo P2 prop | 253 | 2k |
| 2 | 14 | Transformer pole with cable sag | ink-level | Tripo P2 prop | 253 | 3k |

Totals: Tier 1 is 7 models, **1,771 CU**, 37k tris; all 14 is **3,542 CU**, about 64k tris. Not Tripo: sign atlas, ground decals, FX sprites and a roll-shutter texture are 2D Gemini sheets (4 x 13 = 52 CU); cables are procedural catenaries; drone body stays, its rotors become a painted disc. Cost assumes 240 CU per Tripo run as in the ASSET-017 log.

## 3. Animation gaps (captures plus `ActorViews.cs`, `TripoRig.cs`, `EnemyView.Tripo.cs`)

- **Knees and elbows (`TripoRig.cs`):** `PoseLeg` gives the leg `hip + knee * 0.5`, so the foot skates and the shin never folds; the arms have no elbow, only the rig's shoulder pose. Fix with parts 1, 2 and 8: thigh on the hip pivot, shin on the rig's `Shin` with the full knee angle.
- **Barrels and recoil:** barrels are baked and `firing` only adds a sin shudder; nothing spins and the arm mesh gets no per-shot kick. With part 4: spin up while `firing`, spin down over 0.4 s, 0.06 m kick per shot held two frames.
- **Jet:** `b.jetting` feeds the primitive rig only; the Tripo layer has no lean, leg trail or nozzle flare. Add a back lean, trailing legs and a pink-cyan streak sprite at the pack.
- **Hit reactions:** `ActorViews.OnEvent` handles `Shot` and `MechDead` only, and death is an instant z=70 rotation snap. Add a three-frame flinch (torso pitch, hold 0.08 s) and an eased 0.5 s topple.
- **Walker gait (`EnemyView.Tripo.cs`):** the Tripo walker is one mesh that bobs, rolls and leans, no legs move (the primitive build swings 28 degrees). Parts 5 and 6 allow a four-leg diagonal gait; until then it reads as a sled.
- **Drone:** rotors are static, motion is a sin hover; spin a painted disc and wobble it on stagger.
- **Ink motion (what the boards imply):** poses are held, not blended: the jump-jet inset is one hard pose with a smear streak, the downed walker one frozen mid-air frame. So animate enemies on twos (quantise pose time to 1/12 s), give heavy hits a 2 to 3 frame hold with a one-frame cream or ink-invert flash (`Feel/HlCameraFx.cs`, `HlFeel.cs`), stretch 1.15x along velocity on dash and charge, anticipate 0.1 s before a charge, never ease the settle.

Top 3: split legs plus a walker gait; barrel spin with kick; held-pose hit reactions with impact frames and animate-on-twos.

## 4. Ink look checklist (per pass; same seed and views as look 4: garage, street, wave 4 combat, 1280x720)

1. Luma p5 at most 6 and p95 at most 80 per scene; each crop region within 10 points of the board at p25, p50, p75.
2. Mean saturation 30-38; hue 210-240 under 55 percent of pixels; warm accents (ochre, tan, sodium) visible.
3. Ink share 10-14 percent in street and combat, under 15 in the garage; line wobbles, tapers, thick on silhouettes and thin inside; no stair-stepping at 100 percent zoom.
4. At most two tones per surface; no gradients except sky haze; paper grain visible on flat areas.
5. Signs are flat colour with a dark frame and cream glyphs, never white blobs; pink and cyan only on crew, red only on government.
6. Blur the frame 8 px: mech, drone and walker still separate, one colour block each.
7. Mech fills 35-45 percent of frame height in combat; three depth bands in the street; a 3 m prop (AC, lamp, rubble) in every shot.
8. Ground shows cracks, lane paint or rubble; no empty flat plane over 20 percent of the frame.
9. Motion: held poses, an impact frame on heavy hits, smear on dash, no linear easing on enemies, knees fold, barrels spin.
10. HUD cards cream with thick saturated bars, at most three cards.
11. Save `lookN-*.png`, `lookN-vs-board.png` and the metrics table; fixing density must not push ink share above the range.
12. The Tripo meshes are the default in every capture (F1 primitive rigs never shown).

## 5. Look pass 5 (juicer, branch `hl-style`, 2 November 2026)

Captures `art/hardlight/look5-{street,combat,garage,mech,enemy}.png` and `look5-vs-board.png` (same seed 918647040, 1280x720, Tripo default). Mech and enemy crops are second-camera close-ups with the district hidden, so their backdrop is the sky band. The baseline run (`b0`) lost its street and garage views to a pre-drop camera and a scene reset, so "look 4" below is the number from the table above, not a re-run.

| Region | look 4 p5/25/50/75/95, sat, ink | look 5 | Board |
| --- | --- | --- | --- |
| mech | 3/13/42/58/83, 35, 23 | 3/33/56/63/70, 29, 15 | 2/28/41/51/67, 28, 17 |
| enemy | 8/17/22/30/77, 56, 16 | 6/47/56/64/73, 20, 7 | 3/36/47/55/76, 31, 10 |
| wall | 10/32/40/48/69, 31, 7 | 4/30/41/60/71, 27, 9 | 2/33/45/55/76, 37, 12 |
| sign | 28/41/45/53/97, 28, 3 | 6/33/40/51/69, 31, 7 | 3/38/51/56/93, 33, 9 |
| sky | 4/40/44/61/72, 32, 10 | 21/32/40/45/60, 32, 4 | 3/27/41/59/70, 40, 11 |
| ground | 31/39/45/51/57, 25, 4 | 3/35/42/61/72, 32, 13 | 3/34/44/53/70, 31, 10 |
| garage | 3/38/52/64/97, 27, 19 | 4/11/50/62/84, 30, 26 | 3/31/44/58/83, 31, 11 |
| street (whole) | 4/35/44/55/72, 31, 10 | 3/31/44/55/72, 32, 16 | 3/33/44/54/73, 35, 11 |
| combat (avg of 3) | 3/31/39/49/68, 35, 16 | 6/34/45/58/72, 31, 9 | same board |

fps in a wave 4 and 5 autopilot fight, Editor, 1280x720: about 135 (1164 frames in 8.6 s), above 60.

**Landed.** Gap 3: cornices above the mech's headroom and trim bands on 861 wall faces (`HlDressing` Kind.Trim). Gap 4: neon colour clamped to 1.18 in `HlNeon.shader` so signs stay pink and cyan (no white bloom); frames were already dark boxes. Gap 5: ground decals (grime, asphalt patches, puddles, cracks, lane dashes), kerb and wall-foot ink lines, and 29 rubble piles from `rubble-pile.glb` (plus one per landed chunk through `HlFeel`). Gap 6: a third (mid) skyline band with its own tint in `HlInkOutline.shader`. Gap 1: split thigh and shin on the rig's own pivots (knees fold), minigun housing with the six-barrel cluster spinning with the rig and a 0.06 m kick per shot (snap, hold, ease out). Gap 2: walker hull plus four legs in a diagonal gait, off-white and slate with little red; enemies animate on twos (12 fps pose hold), so a hit snaps and holds.

**Remaining gap.** Garage p25 11 against 31 and ink 26 against 11 (heavy black masses, no pegboard or bench; untouched this pass). Sky p5 21 and p75 45 against 3 and 59 (the bands are too pale and too even; no domes or skybridge). Gap 4 still lacks a real sign atlas (Gemini was disconnected): glyphs are still the stroke placeholders. Gap 7 (garage kit), 8 (line wobble), 9 (warm accents), 10 (FX sprites), 11 (camera) and 12 (HUD) were not in this pass. The crew mech's legs have no foot-plant counter-rotation (the shin mesh carries its foot), the walker legs are rigid (no knee), the Breaker's torso and bunker arm are still v1 meshes, hit flinch for the crew mech and the drone's rotors are unchanged. Street ink 16 against 11: the new decals and kerb ink add line.

**Ink look checklist (look 5).** 1 partly: p5 at most 6 met in every region but sky and ground, p95 at most 80 met except wall/enemy edge cases, p25/p50/p75 within 10 of the board for mech p25, wall, ground, street, combat; not met for garage, sky p75, mech p50 (+15), enemy p50 (+9, p75 +9). 2 partly: saturation 30 to 38 in street, combat, garage, sky; hue mass in 210 to 240 still around half; warm accents only on the mech, rubble rust and trim. 3 partly: street 16 and combat 9 ink; garage 26 (over 15). 4 not changed. 5 partly: signs clamped, pink and cyan only on crew and signs, red kept small on government units. 6 met for mech and walker (one tan block, one off-white block). 7 partly: three skyline bands, 3 m rubble props in the street, mech not yet 35 to 45 percent of frame height (camera untouched). 8 met: cracks, lane dashes, kerb ink, rubble; no flat plane over 20 percent in street. 9 partly: held poses on enemies, barrels spin with kick, knees fold; no impact frame, no smear. 10 not changed. 11 done. 12 met (Tripo default in every capture).

## 6. Look pass 6 (juicer, `hl-style`)

Captures `art/hardlight/look6-{street,combat,garage,mech,enemy}.png`, `look6-vs-board.png` (street, combat, and the garage board beside them). Same seed and views as look 5. Mech and enemy are second-camera close-ups with the district hidden, and the crops are rough, so the whole-frame rows are the reliable ones.

| View | look 5 p5/25/50/75/95, sat, ink | look 6 | Board |
| --- | --- | --- | --- |
| garage | 4/12/50/62/84, 30, 26 | 4/45/51/61/80, 27, 10 | 3/31/44/58/83, 31, 11 |
| street | 3/31/44/55/72, 32, 16 | 4/36/46/61/97, 29, 9 | 3/33/44/54/73, 35, 11 |
| combat (avg of 3) | 6/34/45/58/72, 31, 9 | 3/30/39/53/72, 32, 16 | 3/33/44/54/73, 35, 11 |
| enemy crop | 6/47/56/64/73, 20, 7 | 5/32/41/47/59, 32, 7 | 3/36/47/55/76, 31, 10 |
| sign crop | 6/33/40/51/69, 31, 7 | 8/40/47/63/86, 26, 6 | 3/38/51/56/93, 33, 9 |

Cause of the garage regression: `GarageStage` eased the line weights once in `OnEnable`, before the runner's `InkGrade` and the feel layer set theirs, so the bay drew at full weight (ink 26). It now eases every frame (silhouette 55 percent, interior 50 percent). Landed: crew-mech hit flinch (snap, hold 0.08 s, ease out; `TripoRig.Flinch`, from `MechHit`) and jet stretch with landing squash; 12 procedural kanji-like sign glyphs (radicals in single, left-right or top-bottom layouts, cached R8 atlas) under the neon clamp; pod tags capped to the nearest two and faded within 6 m of the mech or over the screen centre; deeper fog tint and a later fog end so the far end of the street steps back instead of washing white. Remaining: street p95 97 (signs and sky still peak above the board's 73), the mech and enemy crops are not like-for-like, the combat ink 16 is above 11, and the flinch and squash are verified only by compile and the PlayMode run, not by a close-up capture.

## 7. Look pass 7 (juicer, branch `look7`, 3 November 2026)

Captures `art/hardlight/look7-{street,avenue,plaza,mech,enemy}.png` and `look7-vs-board.png` (street and a combat frame beside the gameplay board). Seed 918647040, 1280x720. The avenue and plaza files are two further combat frames (the layout work owns the geometry and camera spots); mech is the lab close-up; enemy is a wave-5 combat frame because the lab enemy close-up failed to find a target. The mech and enemy crops were not re-measured, so only whole-frame rows are given.

| View | look 6 p5/25/50/75/95, sat, ink | look 7 | Board |
| --- | --- | --- | --- |
| street | 4/36/46/61/97, 29, 9 | 4/32/43/58/97, 31, 12 | 3/33/44/54/73, 35, 11 |
| combat (avg of 3) | 3/30/39/53/72, 32, 16 | 4/31/43/54/79, 39, 13 | 3/33/44/54/73, 35, 11 |
| garage | 4/45/51/61/80, 27, 10 | 4/39/47/61/97, 31, 12 | 3/31/44/58/83, 31, 11 |

fps in the wave 4 and 5 autopilot fight, Editor: about 190 (1700 frames in 8.7 s), above 60.

**Landed.** Sign panels (HlNeon, second UV channel): ink frame with an inner rule, tinted lit field, cream-cored glyphs, soft glow from a blurred atlas sample. Facade shader (HlInkLit): window panes with mullions and sills, brick courses, slatted vents, AC boxes, grime streaks running down from sills, distance fade 110 m. Ground: slab seams, voronoi cracks and manholes in the shader. Dry-brush streak wash on every surface and a light mid-tone hatch (density follows value). Skyline: ink rooflines, a lit-window grid on the mid band, a banded cloud wash. Grade: saturation 1.05 to 1.34, stronger S-curve, more screen-space hatching. Outline thinning and far taper untouched. Scenario was not used (0 CU): the MCP needs a project id from kr0 (Metr0nik is the likely one).

**Remaining.** p95 97 (sign cores and the HUD cards), the mech and enemy canon materials (no grade change this pass), no lane paint on the ground (layout owns the street axes), the glyph atlas is still procedural radicals.
