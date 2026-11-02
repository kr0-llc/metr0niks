# Hardlight M3 play test (verifier, 2026-11-02)

Build: `hardlight` at 4088a43 (M2 + M3). Scene `HardlightRaid.unity`, Editor play mode, 1280x720 Game view, driven through `unity command eval` (autopilot on, `ScriptedInput` for the powers). Captures: `art/hardlight/m3-playtest-*.png` (10). kr0's save was backed up before and restored after; the run was level 1 -> 2.

## Play log

| Step | Result |
| --- | --- |
| Title -> Garage -> Drop in (`HlGame.ShowGarage/DropIn`) | Clean. Title, garage and raid all render. |
| Autopilot waves 1 to 5 | All five cleared in about 4 min, no death. Armor 100 -> 51 low point, pod repair back to 100 at wave 5. |
| Bandwidth | Wave 1 start 4, wave 2 start 12, wave 2 end 52, wave 3 end 48 (after a 40 spend), wave 4 start 62, wave 5 start 98, capped 100. It fills fast: 100 by wave 5 with 70 unspent. |
| Netsight (ScriptedInput Netsight flag) | Overlay opens, StepRate 0.2, cyan hologram, red enemy marks, pink crew, amber load lines, hint bar. Works. |
| Brownout (40) | Bandwidth 60 -> 20, one circle, T 10 s, "Brownout" toast, cyan ring in the overlay. Gone from the overlay it leaves NO visible sign in the street view (see feel). |
| Structural mark (30) | Bandwidth 100 -> 70, nearest pillar `Marked`, Hp 116/150 -> 35. Mark not framed in the street shot, so how it reads on the pillar is unverified. |
| Extract | Autopilot extracted at the prompt; report shows "Extracted", Bank 290, level 2 (save written). |
| Console | Zero new errors or warnings during the run (older Test Runner and Input System errors in the log predate it). |
| Frame time | 135 to 365 fps in the Editor (about 3 to 7 ms); lowest sample 135 fps right after the pillar mark. |

## Bugs

- **Low** Report screen: the pink "Affordable now" line wraps to a second line that runs under the Back to the Garage button and is clipped (`Runtime/Ui/ReportScreen.cs`).
- **Low** Netsight hint bar overlaps the Heavy Ready bar of the top-left HUD (`NetsightView.cs` / `HlHud.cs` layout).
- **Low** Bandwidth card powers read faint grey even when affordable (no "ready" state).
- **Note** Contract "Bring it down 0/2" failed and the report still says Extracted: fine by rule, but the report gives no hint why (no pillar was taken down).
- Not tested: a real key press for Tab/1/2 (devices unavailable over the CLI), a death, P2, a deliberate heavy hit capture (only the autopilot's fire in `combat`).

## Feel notes (juicer)

1. **Brownout has no street-side cue.** Cast it and return to the street: no dome, ring, static or enemy flicker for 10 s. Players will not know it is on or where. Needs a ground ring, a dim/static column and a countdown tick at the edge.
2. **Bandwidth is too generous.** 100 by wave 5 means powers are never a choice. The meter bar also gives no fill pulse on a kill or Perfect, so gains are invisible.
3. **Structural mark needs a payoff read** in the street: a glow or crack on the marked pillar, and a shout when the fall lands. Also a distinct cast cue (cast sound, camera nudge) when leaving Netsight.
4. The slowed overlay (0.2 sim) is clear and readable; add a short ease in and out so it does not pop.

## Ink gap (vs `art/boards-hardlight/ink-*`, most important first)

1. **Mech and enemy form.** Ours are blocky boxes with flat colour; the boards show round, bulky mechs with panels, vents, glowing eyes and graffiti. `Runtime/ActorViews.cs`, InkPoc Breaker reuse, Scenario part meshes (findings gap 2).
2. **Line weight.** One uniform outline; the boards use heavy silhouette lines and fine interior detail lines. `Shaders/Resources/HlInkOutline.shader`, InkPoc `InkOutlineFeature` thickness and the depth/normal thresholds.
3. **Street dressing.** Our street is bare slabs and fences; the boards have kanji neon, shutters, pipes, rubble, graffiti, a glass walkway. `Runtime/Dressing/HlDressing.cs`, `Runtime/DistrictView.cs` (add per-face detail and decals).
4. **Colour and value.** Ours is an even lilac-indigo haze with weak darks; the boards have deep indigo darks, saturated pink/cyan pools and cream highlights. `InkVolumeFactory` profile (tonemap, vignette, grade), `HlLook.cs`/`HlPalette.cs`, fog colour in `HlRunner.BuildLook` (fog start 90 m washes mid-distance).
5. **Wash and paper.** Surface wash blotches read as soft noise; the boards show dry-brush edges and visible paper. `Shaders/Resources/HlInkLit.shader` and `HlInk.hlsl` (wash/hatch strength, add paper grain overlay).
6. **Sky and depth.** Our sky is a flat violet fill; the boards have layered towers, domes and haze behind the street. `HlRunner.BuildLook` (clear colour), add a distant skyline ring in `DistrictView`.
7. **Lighting.** Single moon plus flat ambient; the boards have light pools from every sign and window. Emissive signs bloom but cast no colour on the ground. `HlDressing.cs` (point lights or fake pools), `HlNeon.shader`.
8. **Effects.** Hit, kill and rubble effects are small and clean; the boards show chunky flying shards and pink/cyan jet plumes. `Runtime/Feel/HlBursts.cs`, `HlShard.shader`.
9. **HUD finish.** HUD is close; fonts are good, but the report and top-left cards use even borders and tight text where the board panels have chunkier hand-drawn edges. `Runtime/Ui/HlUi.cs`, `InkUiArt`.
10. **Netsight.** Close to the board (cyan grid, amber links); markers are large flat discs where the board uses small icons, and the overlay skips the board's paper-map frame. `NetsightView.cs`, `HlNetsight.shader`.

## Ink pass (juicer, look only)

Captures `art/hardlight/ink-pass-{street,combat,garage}.png` against `m3-playtest-street.png` and `-combat.png`. Editor 270 to 365 fps with autopilot; EditMode 132/132, PlayMode 8/8; Sim untouched.

Changed (gap items 1, 2, 3, 4, 6):
- **Line weight** (`HlInkOutline.shader`, silhouette 4.4 px, interior 1.15 px via `HlRunner.InkGrade`): heavier tapering brush on silhouettes with a third wider ring, bristle-streak dry brush where pressure is light, fine interior creases.
- **Colour and value**: S-curve, saturation lift, indigo shadows, cream highlights in the outline pass; deep indigo fog with magenta haze, warmer moon, stronger hatch and bloom, vignette; hatching and cross-hatching in screen-space shadow.
- **Sky**: two layers of skyline silhouettes (far hazed, near dark) with lit pink, cyan and amber windows behind the street.
- **Forms** (`ActorViews.cs`): walker and drone rebuilt with round shells, domes, pauldrons, pistons, twin eye lamps, antennae; Breaker gains pauldrons, pistons, knee pads, masts, lamps. Same footprint and pivots.
- **Facades** (`HlInkLit.shader`): floor lines, pilasters, window grid with some windows lit, on plain walls, faded with distance.

Gap that remains: no kanji decals or graffiti on facades, no glass walkway, no light pools on the ground from signs, rubble and flying shards (Feel), the mech is still a primitive build (no Scenario part meshes), surface wash is still soft noise not dry brush, Netsight and HUD finish belong to the other pass. The flat lilac slab tops of far roofs still read plain.

## Look pass 2: the boards' day look and a built garage (juicer, 2026-11-02)

kr0: "the garage currently is a floating area ... i still don't see the game as capturing the look of the ink art concept." The lead's diagnosis held: the game was saturated night neon (deep indigo, glowing magenta) where the boards are an overcast day. Captures `art/hardlight/look2-{street,combat,garage}.png`, side by side `look2-vs-board.png`.

**What changed (views, shaders, UI layout only; no `Sim/` file touched by this pass)**
- Grade (`HlRunner.InkGrade`): light lavender-grey fog and sky (haze, not night), cooler flat ambient, cream sun, shadow band raised to 0.82 of the lit tone (two flat tones, hatching lighter), bloom threshold 1.5 so only neon blooms, saturation -8, vignette 0.2, pink sky haze cut to 0.12, silhouette line 5.2 px and interior 1.5 px.
- District palette (`Dressing/BoardPalette.cs`, used by `DistrictView`): light asphalt, cream and grey-lavender concrete, slate-blue and muted rust and ochre; neon 2.6x instead of 3.2x.
- Crew mech (`HlInkLit` `_Grade*`, `TripoKit.GradeCrew`): the baked magenta and blue textures go through a tan and rust gradient map with the strongly pink parts kept as light accents. Government units unchanged (red).
- Garage (`Runtime/Garage/`): the floating plinth is a built bay: cut-away slab, back and left walls, header and I-beams, gantry crane with hoist and slings, two pillars with tags (HACK THE PLANET, NEO SCRAP, KR0, METR0NIKS REFIT BAY), roller shutter, pegboard of tools, shelves of salvage, workbench with plasma cutter, drums, tool chest, tread, floor cables and hanging cables, neon tubes with coloured light pools, four hologram screens, four crew figures. Three-quarter high camera with a slow drift, mech swaying on a turntable. Built only while the Garage phase shows.
- Garage UI (`GarageScreen`): one cream "REFIT CONFIGURATION" panel at the right (tabs, part cards, buttons, five stat bars, seed, Drop in); next-level card and bank over the workshop floor at the left.

**Numbers:** compile clean; Hardlight EditMode 250/251 (the one failure, `AReplayCode_ParsesSeedAndLevel`, is the implementer's in-flight seed work in `Sim/HlSeed.cs`, not this pass); PlayMode 9/9; `npm test` passes. Autopilot raid, 1080p Editor: 109 to 230 fps at wave 4 with 8 enemies, 130+ at waves 2 and 3 (the autopilot died on wave 4 before wave 5).

**Remaining gap to the boards**
1. Line character: the boards use clean confident pen lines; ours wobble and the paper grain muddies the frame. A thinner boil and less grain would read closer.
2. Detail density: the street has glyph signs but no kanji, graffiti walls, cables across the street, or glass skybridge yet; the garage has no wall of parts or people with faces. The crew figures are blocky.
3. Colour: shadows still lean lilac against the boards' blue-grey; the sun and fog could go a step cooler. The garage bottom third is empty floor under the UI cards.
4. Enemy shells and the Tripo mech are still heavy at game distance; the boards' mechs are lighter and more orange.

## Look pass 3: value structure, ink weight, neon (juicer, 2026-11-02)

Pass 2 fixed the hue but washed out. Captures `art/hardlight/look3-{street,combat,garage}.png`, side by side `look3-vs-board.png`.

- **Value** (`HlRunner.InkGrade`, `BoardPalette`, `HlInkOutline.shader`): district palette dropped to slate-blue and indigo mids with deep blue shadow bands (shadow tint 0.72 of lit), fog now starts at 120 m (lavender haze only far away), sky top deep blue to lavender at the horizon, skyline bands darker, contrast +16, saturation +6, extra indigo push in the darks and denser hatching.
- **Ink**: silhouette 6.5 px and interior 1.9 px, darkest ink colour, line weight barely thins with distance (floor 72%), depth and normal thresholds lowered so panel and edge lines show at gameplay range.
- **Neon** (`HlDressing`, new `HlNeonHalo.shader`): about 1.5x to 2x more signs, new flush vertical glyph signs, pink and cyan favoured, intensity 4.2, additive soft halo quad behind every sign. Also denser shutters, graffiti, AC units, pipes, crates and cables.
- **Camera**: height 9.5, distance 19, shoulder 7, min 13 (was 11.5/22/7.5/15). A fully street-level lens (7.5 m) put a stippled wall in front of the mech, so it stayed moderate.
- **Garage**: same grade and ink; the mech is dark against the bay and could take a rim light.

Numbers: compile clean; Hardlight EditMode 251/251; `npm test` passes; Editor 1280x720.
Not done: glass skybridge, rubble piles, lane marks on asphalt (palette lane colour only); the crew mech reads dark in shadow.

## Look pass 4: measured against the boards (juicer, 2026-11-02)

Passes 2 and 3 swung from pale (`look2-vs-board.png`) to dark indigo (`look3-vs-board.png`) because they were tuned by eye. This pass measured. A script (Pillow and numpy; kept in the scratch dir, not the repo) reports, for a scene region with the UI cut out: luminance percentiles (5/25/50/75/95, gamma-encoded Rec 709 luma, 0 to 100), mean HSV saturation, a 12-bin hue histogram and the share of near-black ink pixels (luma below 12). Board regions: ink-gameplay.jpg scene panel, ink-garage.jpg workshop panel. Game captures: Editor Game view 1280x720, seed 918647040, the same three views every round (garage, street at the insertion, combat at wave 4 averaged over three frames of an autopilot fight).

**Why look 3 was dark (found by measuring):** the outline pass graded in linear space, so its "dark" thresholds (hatching, indigo push, S-curve) hit most of the mid-tones; InkLook colours (line, sky, shadow tint) are linear values, so the line colour was lifted to a dark navy by sRGB encoding and by the split-toning shadows; and the screen-space ink was drawn at a density the voxel city's many small depth edges could not carry (30 to 50 percent of the frame under ink, against the board's 11).

**What changed (views, shaders, UI layout; no `Sim/`, `Net/` or `Runtime/Feel/` file touched)**
- `HlInkOutline.shader`: the grade runs in perceptual space with knobs `_HlGrade` (S-curve, saturation, gain, lift) and `_HlHatch` (set from `HlRunner.InkGrade`), a soft highlight shoulder (the boards have no pure white), hatching only in the deepest shadow.
- `HlRunner.InkGrade`: neutral split toning, lighter linear-correct shadow tint, sky and fog as slate-blue, bloom 0.7, depth edge threshold 0.36 and sensitivity 6, silhouette 3.8 px and interior 1.2 px, near-black line colour.
- Palette (`BoardPalette`): cooler slate-blue (hue 215 to 225, not 240 to 260); neon emission 1.7 (was 3.0) and dressing signs 2.4 (was 4.2) so signs stay pink and cyan instead of clipping to white.
- Crew mech (`TripoKit.GradeCrew`, `HlInkLit`): the baked texture's luma is lifted (`_GradeGamma`, `_GradeGain`) and the tan ramp is lighter; the live test showed the dark blob came from the normal-edge lines on the Tripo mesh, so `normalThreshold` is 0.7.
- Government units (`TripoKit.GradeGov`, `EnemyView.Tripo`): the same gradient map with an off-white and grey ramp and the red kept only where the baked texture is strongly red (accents); the Elite tint is a light warm grey, no longer the crew's tan.
- Garage (`GarageStage`): lavender-grey concrete, slab and steel one to two steps darker, tubes at 1.5x emission, ceiling beams and header no longer cast shadows over the mech, and the line weight eases to 75 percent while the garage shows (restored on hide).
- HUD (`LoopHud`): CONTRACT and "LEVEL n · condition · SEED" moved onto their own cream card under the Netsight card, left-anchored like the other cards (they overlapped the Bandwidth card).

**Measurement table** (board = 3/33/44/54/73 street, 2/31/45/59/74 garage). Percentiles p5/p25/p50/p75/p95, then mean saturation and ink share. Street and combat compare to ink-gameplay; garage to ink-garage.

| Round | Change | Street p5/25/50/75/95 | Sat | Ink | Combat avg p5/25/50/75/95 | Sat | Ink | Garage p5/25/50/75/95 | Sat | Ink |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| board | | 3/33/44/54/73 | 35 | 11 | same board | 35 | 11 | 2/31/45/59/74 | 30 | 11 |
| 0 look 3 | | 8/9/13/21/54 | 68 | 48 | 8/9/11/32/55 | 63 | 52 | 8/10/14/38/74 | 57 | 42 |
| 1 | perceptual grade, neutral split toning | 14/16/32/46/70 | 41 | 0.5 | 14/14/22/44/62 | 42 | 0.8 | 14/15/22/48/97 | 37 | 1.5 |
| 3 | linear-correct line colour, slate palette | 3/8/32/49/82 | 39 | 30 | 15/33/45/52/86 | 31 | 0.9 | 4/6/20/52/97 | 36 | 39 |
| 6 | depth threshold 0.32, silhouette 4.2 | 5/30/40/50/77 | 33 | 12 | (view lost) | | | 4/14/51/69/97 | 27 | 24 |
| 8 | shoulder, neon down, enemy grade | 4/33/42/52/71 | 33 | 12 | 3/31/38/46/68 | 39 | 15 | 3/13/52/64/89 | 28 | 25 |
| 12 | gain 1.0, lift 0.09, garage lines eased | 4/35/44/55/72 | 32 | 11 | 3/35/43/50/73 | 36 | 12 | 4/46/58/64/79 | 26 | 17 |
| 13 final | garage palette darker | 4/35/44/55/72 | 31 | 10 | 3/31/39/49/68 | 35 | 16 | 4/40/51/60/79 | 29 | 19 |

(Rounds 2, 4, 5, 7, 9 to 11 were intermediate or lost to the shared Editor reloading the session when another agent edited scripts; they are in the working log, not the table.)

**Final board-vs-game gap:** street, every percentile within 6 percent and ink share 10 versus 11 (saturation 31 versus 35, 10 percent low); combat, p5 to p95 within 12 percent (p50 39 versus 44) with ink 16 versus 11 because a busy fight carries more line; garage p75 and saturation within 3 percent, p50 +13 percent, p95 +7 percent, but p25 40 versus 31 and ink 19 versus 11, so the garage is flatter than the board (the board has deep recesses and black pegboard and tools; ours has fewer black masses and heavy pipes). Hue: the game's mass sits in the 210 to 240 bin (58 to 60 percent combat, 44 garage) against the board's 49 to 50, with more 240 to 270 in the garage (15 versus 10) and more pink than the board in the street (12 versus 7: sign density).

**Crew mech and enemies:** the crew mech now reads warm tan with pink lights and light values in the street, combat and garage; the dark blob was the interior ink on the Tripo normals, not the colour. Drones read off-white and grey with a pink-red trim; a second look with a drone and an Elite close up is worth one more round (the Elite is a light warm grey now, the shade of its trim still amber).

**Numbers:** compile clean; Hardlight EditMode 254/254; PlayMode 15/15; `npm test` passes; 160 to 220 fps in a wave 4 fight at 1249p in the Editor (one low sample of 68 while the other agent's play session was also drawing). Not done: kanji and graffiti on the facades, the glass skybridge, clean pen lines on the interior of the Tripo meshes (the cost of turning their normal edges down is less panel line on the mech), and a darker, more contrasty garage.
