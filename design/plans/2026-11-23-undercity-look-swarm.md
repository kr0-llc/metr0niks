# Undercity look swarm: briefs, 2026-11-23

Briefs for the 9 work streams of the [Undercity look critique](../reports/2026-11-23-undercity-look-critique.md). One agent per stream, on a smaller model, each in its own worktree on kr0-linux. The lead thread ("Make the Undercity look cyberpunk") launches them, checks each diff and runs the one re-tour at the end.

**Status**

| Stream | State | Waits on |
| --- | --- | --- |
| S1 Grounding | Start now | nothing |
| S2 Collision truth | Start now | nothing |
| S5 Kit shading | Start now | nothing (night tuning follows S3) |
| S3 Lighting and night | Brief ready | kr0, question 1 (night and rain as the default) |
| S4 Haze and distance | Brief ready | kr0, question 5 (run all streams) |
| S6 Map edits | Brief ready | S2 landed; kr0's "yes D196" |
| S7 Favela layers | Brief ready | kr0, question 5 |
| S8 State and surveillance | Brief ready | kr0, questions 2 and 3 |
| S9 Signs and landmark | Brief ready | kr0, question 4 |

## Shared rules (paste at the top of every brief)

1. **Read first:** `CLAUDE.md`, the critique (section 2 for your heading, section 4 for your row), `art/hardlight/playtest/undercity-tour-2026-11-23/tour-facts.md`, and `.claude/skills/metr0niks-unity/SKILL.md`. Blender streams also read `.claude/skills/metr0niks-blender/SKILL.md`.
2. **Worktree:** `git worktree add ../Metr0niks-uclook-<sN> -b uclook-<sN> origin/main`. Work only there. Never open or edit another thread's worktree.
3. **Files:** edit only the files your brief claims. If you need a line in a file you do not own, write the request under "Undercity look swarm" on `BOARD.md` and carry on with the rest. Only S6 edits `undercity.json` and `tools/maps/undercity_compose.py`.
4. **Sim:** view streams (S1, S3, S4, S5, S7, S8, S9) must not change `Sim/`, `Gen/`, `Net/` or anything a raid hash reads. Dressing takes its randomness from its own seeded stream, never the sim's. S2 and S6 change the sim and bump the protocol in `Net/HlBuild.cs`, one at a time, S2 first.
5. **Look rules:** the FLAT look (`look shader flat`, the default) is what ships, with cel bands and thick outlines on mechs and enemies; build on `Shaders/HlInkLit.shader`'s FLAT path, never the old `Ink/Shaders/` kit shaders. Palette is red, gunmetal, white, grey and sodium orange. Pink and cyan belong to the Krew and never go on State things. The FLAT look stays the default. Roofs are a play layer: nothing you add may block a roof route, a 14 m lane or a jump line, and nothing new gets collision unless your brief says so.
6. **References:** kr0's four reference images are inspiration in words only. Never commit them and never feed them, or any BigMediumSmall image, to a generator. Sign text is real English or traditional Chinese, never the banned BMS words (the kit test lists them).
7. **Budget:** no new textures unless your brief allows them. Report the size of every new asset; the web build has about 70 MB left of 750 MB. Report draws and triangles at your stations before and after (tour-facts.md has the before numbers).
8. **Editors:** at most 6 Unity Editors machine-wide. Run `npm run editor:slot -- --project <your unity dir>` and wait before any Unity start. Tests only through `npm run utest -- --changed`. Audio off.
9. **Captures:** re-shoot the stations your brief names with the tour's cameras (station table in tour-facts.md) into `art/hardlight/playtest/undercity-look-<sN>/`, JPG under 400 KB each, with a short `notes.md` (what changed, numbers, what is left).
10. **Push:** speed rule. When it compiles and `npm test` passes, merge `origin/main` into your branch, then push to main. Small commits that say what changed and why. Never force-push. If the merge conflicts in a file you do not own, stop and report.
11. **Finish:** one row for your stream under "Undercity look swarm" on `BOARD.md` (state, commit, captures folder), an `INDEX.md` row for any new document, and a final message of at most 150 words: what landed, the commit, numbers, open items. Do not grade your own look; the lead reviews the captures.
12. **Do not** ask kr0 questions, sync the Review Desk, deploy, delete art, or change a GDD rule. Leave open questions in your `notes.md`.

Paths below are under `unity/Assets/Hardlight/` unless they start with a top-level folder.

## S1 Grounding: nothing floats

**Goal:** every dressing object sits on something solid or is gone, and a lint keeps it that way.

**Claims:** `Runtime/Dressing/HlDressing*.cs`, `Runtime/Dressing/Billboards*.cs`, `Runtime/Dressing/StreetProps.cs`, new `Tests/HardlightFloatLintTests.cs`. It may read, not edit, `Runtime/Feel/Tests/HardlightPropsGroundedTests.cs` for the pattern.

**Do:**
1. Rebuild the tour's float check as an EditMode test: for each near-LOD dressing object in the Undercity, fail when no part of it is within 0.35 m of a solid voxel (`District.Grid`) and its bottom is above y 1.35. Allow-list by kind, not by position: neon strokes and signs that sit on a kit mesh face (they hang on the drawn wall, which is right).
2. Fix the worst first, from the critique: roof props and neon on the avenue kerb strip (x 283 to 306), which stand on a drawn roof 3 to 6 m above the collision; 3 podium crown strips at (619, 64, 470), (684, 36, 470) and (707, 51, 44); 2 skybridge ends near (445, 16, 132) and (83, 16, 180); roof decals, the worst at (35.8, 29, 140); 14 lamp heads on rooftop boards; the dark panels at roof height in D8 (identify them first).
3. The rule for each fix: snap the prop to the solid top under it; if there is none within 2 m, drop the prop. For the kerb strip, the drawn roof plate itself is wrong: bring the plate down to the voxel top so a mech does not sink into it. If the plate is drawn by a file you do not own, post the request on the board and seat the props on the voxel top.

**Accept:** the lint is green with the allow-list under 30 lines; F4, F5 and D8 re-shot clean; float count reported before (667) and after.

**Size:** M. No Blender.

## S2 Collision truth: voxels follow the open parts of the mesh

**Goal:** a mech and its shots stop where the building looks solid, pass where it looks open, and every roof on a route holds a mech.

**Claims:** `art/hardlight/kit/kitbash/blender/shape_bake.py`, `Gen/Kit/UcKitShapes.g.cs` (generated), `art/hardlight/kit/kitbash/shape-report.json`, `Net/HlBuild.cs` (protocol line only, at push), the protocol pin and golden lines that the bump breaks. Loads the Blender skill.

**Do:**
1. Change the bake so an opening stays open when a 6 m wide by 10 m tall box fits through it at 100 % scale (at the scale the map places the piece, if the piece is only placed at one scale). Smaller gaps stay solid: a mech must never wedge.
2. Targets, from `collision.md` (voxels with no mesh behind them): silo cluster 42 %, bridged alley block 27 % (its alley is the point of the piece), walled block 21 %, hero stack 19 %, ramen shop 18 % (awning and shopfront recess, 23 copies).
3. Roof caps: PodTower A (2 m flat) and PodTower C (3 m) get a flat cap of at least 4 x 4 m in the voxels, at the height of the drawn roof, so a landing mech stands. Report where a cap stands more than 0.5 m off the mesh; S6 may swap the piece instead.
4. Re-run the collision table with the tour's method and write it to your captures folder. Check that the 3 relay sites, the vault doors and the 3 roof routes are still reachable (the authored map tests cover part of this; run them).
5. Bump the protocol by one from main at push time, re-record what the bump breaks, and say which pins you re-recorded.

**Accept:** no piece over 10 % voxels-outside-mesh, except where a note explains why; every route roof holds a mech; E-14 and E-19 re-shot with blends; map tests green.

**Size:** M, sim change. Blender headless.

## S5 Kit shading: the buildings stop looking like toys

**Goal:** the 125 flat vertex-colour kit buildings get weight and age in the shader alone, and are ready to glow at night.

**Claims:** the FLAT branch of `Shaders/HlInkLit.shader` ("Hardlight/InkLit", the shader every world mesh and kit building uses; the "Ink" in its name is historical) and the kit material setup. The FLAT look (`LookProfile.Shader`, default) and the cel bands on mechs and enemies (`_HlCel`) must look exactly as today wherever your features are off. `Ink/Shaders/InkLit.shader` ("Hardlight/Kit/InkLit") is the old ink kit shader: do not use it. Must not touch `Shaders/HlInk.hlsl`, other shaders or view code; if the per-building tint needs one line in `UndercityKitView.cs`, ask on the board.

**Do, each behind its own material float so the lead can tune or switch it off:**
1. **Palette remap:** pull the kit's toy greens, teals and creams toward the game palette: desaturate, then tint by band toward gunmetal, concrete grey, soot, rust and sodium-lit ochre. Keep hue variety between buildings; a per-building hash from world position gives each one a small value and hue offset. Rust must stay clearly apart from State red (critique: rust roofs read close to State red), so keep rust browner and darker.
2. **Grime gradient:** darker and dirtier toward the base, from world height, strongest in the first 6 m.
3. **Streaks:** vertical rain streaks under ledges and roof edges, from world-space noise stretched on y, on walls only (use the normal).
4. **Panel noise:** low-contrast value steps per panel in world space, so large walls are not one flat fill. It must survive the FLAT look's light steps (`look flatsteps`, default 2) without shimmering at chase-camera distance.
5. **Lit window slots and light strips:** extend the existing `_KitWin` night window schedule if it fits, else an emissive mask from world-space cells on walls: thin warm slots and a few sodium or white strips, off for most cells, steady (no flicker), driven by a global night blend the shader reads if set and treats as 0 if not. The emissive value must be above the bloom threshold only at night.
6. No new textures. Keep it to one pass and note the shader's cost if you can measure it.

**Accept:** D1, D2, C1 and 12 re-shot by day, plus the same four with `look night on`; each feature shown on and off in one comparison image; no visible swimming when the chase camera moves (shoot a 3-frame strip while moving).

**Size:** M. No Blender.

## S3 Lighting and night (waits on question 1)

**Goal:** the Undercity plays at night in rain and looks like it: dark, sodium and teal, with light pooling on wet ground.

**Claims:** `Runtime/Feel/HlLook.cs`, `Runtime/Feel/HlWeather.cs`, `Runtime/Dressing/LookProfile.cs`, the post volume profile. Must not touch the fog files (S4), shaders (S5, S9) or `HlInk.hlsl`.

**Do:**
1. Undercity raids default to night with rain; day stays as a dev switch (`look night off`). Other districts keep their defaults. The sim's night blend is not changed: this is the view's choice.
2. Night values: ambient well below today's (0.26, 0.27, 0.42), near black-blue; a low sodium-orange key standing in for the city glow; a cool teal fill from the opposite side; shadows kept readable at the mech's feet.
3. Light pools: more and larger pools under signs, shop fronts, lamps and screens, in sign colour. Stay inside the point light budget (22 on today); prefer cheap pooled decals or the existing spill path to new real lights, and none cast shadows.
4. Wet streets: use what `HlWeather` already has for wet ground; raise the pools' read on it. If it needs a shader line, ask S5's owner on the board.
5. Bloom on emissives only: set the threshold so lit walls do not bloom, and read and record the bloom and grade values (the critique could not).
6. Set the global night blend that S5's shader reads, and lower the painted sky band to the horizon (the gap under it is in C2).
7. Readability gate: enemies, pickups, relay sites and the reticle must read at night at the chase camera. Shoot one fight frame and say what you changed to keep them readable.

**Accept:** B-01, B-05, B-17, B-24 and C2 re-shot dark with pools; frame cost noted; the readability frame.

**Size:** M.

## S4 Haze and distance (waits on question 5)

**Goal:** the city goes on forever and dissolves in layers; no bare plane, no gap under the sky.

**Claims:** `Runtime/Feel/HlLookFog*.cs`, new `Runtime/Dressing/Undercity/UndercitySkyline.cs` (the skyline moves out of `UndercityKitView.cs`: that one move is yours, done as the first commit). Must not touch `HlLook.cs` or the map.

**Do:**
1. Height fog that starts inside the play space (today it starts at 160 m): thin at the mech, thicker with distance and low to the ground, tinted sodium low and teal high. It must not hide a fight at 60 m.
2. A dense view-only ring past all four edges: 3 depth rows of instanced far-LOD kit towers and megablocks, heights rising with distance, standing on dark ground that the fog swallows. No collision, no sim.
3. A few huge monoliths far out with thin light strips, and 2 or 3 elevated highways that run off into the haze, lined up with the overpass where they leave the map.
4. Budget: the ring adds at most 40 draws and 150k triangles at any station; report it.

**Accept:** C1 to C4 and 27 to 30 re-shot: no bare plane, no gap under the sky, at least 3 readable depth layers.

**Size:** M. Blender optional for a monolith and a highway span.

## S6 Map edits (one owner; after S2; waits on "yes D196")

**Goal:** the slum stops repeating: more shapes, more heights, tighter alleys.

**Claims:** `Resources/Maps/undercity.json` (always written by the composer, never by hand), `tools/maps/undercity_compose.py`, `tools/maps/undercity_topdown.py`, `Gen/Maps/KitStamp.cs` (stacking), `Net/HlBuild.cs` (protocol line, at push), map tests.

**Do:**
1. Stacked composites: 2 or 3 whole kit buildings stacked into one taller building, with the voxels stacked the same way. Add mirror and 90 degree rotations.
2. Cap any one piece at 8 % of buildings (the ramen shop is 23 of 125 today). Print a variety histogram.
3. Heights step: no two neighbours the same height in the slum bands; keep the three roof routes and their jump gaps, and add short hops off them where stacks allow.
4. Tighten: some 14 to 16 m lanes between stacks; keep the 30 m fight streets and the plazas. Keep the layout kr0 fixed: slums, overpass in the middle, hospital, metro. Exactly 3 relays, same sites unless a stack lands on one.
5. Work through the map requests the other streams left on the board.
6. A per-building recolour index in the map (an int the view and S5's shader can read) if S5 asked for one.

**Accept:** histogram with no piece over 8 %; map tests green; relays, vaults and roof routes reachable; 02, 06 and C1 re-shot; top-down re-rendered.

**Size:** M, sim change, protocol bump.

## S7 Favela layers (waits on question 5)

**Goal:** the slum reads as lived-in and stacked: an overhead layer, busy roofs, signs out over the street.

**Claims:** `Runtime/Dressing/Undercity/UndercityDressing.cs`, `UndercityPlan.Street.cs`, `UndercityPlan.Roofs.cs`. Must not touch `HlDressing*` (S1) or the map.

**Do:**
1. Overhead layer on lanes of 23 m and under in bands 1 and 2: cable webs between facing roofs, laundry lines, a few tarps. Over plazas: tarps and string lights at the edges, the middle left open. Everything hangs above 9 m so a mech and the chase camera pass under, and none of it blocks a roof jump line.
2. Roofs: shacks, water tanks, antennas, dishes and AC units on most slum roofs, kept to the roof edges and corners. Route roofs keep a clear 6 m path.
3. Blade signs stacked 2 to 4 high out over the street on tenement corners, words from the existing sign word list.
4. Kerb clutter along walls only; lanes keep their full clear width.
5. Every object you place passes S1's float lint: anchor to voxel tops and faces.
6. Budget: at most 60 extra draws at any station (batch or instance); report it.

**Accept:** 03, 06, 08 and D8 re-shot dense; float lint green; draws reported.

**Size:** L. Blender optional for cable and tarp pieces.

## S8 State and surveillance (waits on questions 2 and 3)

**Goal:** the State sits over the district with weight, and it is watching.

**Claims:** new `Runtime/Dressing/Undercity/UndercityState.cs`, new kit pieces in `Art/Kitbash/state/`, a spec `art/specs/ASSET-<next>-undercity-state-kit.md`, drafts in `art/drafts/`.

**Do:**
1. Fortress dressing for the podium: dark gunmetal and concrete mass on splayed plinth legs over the cream slab, thin red light slots, no pink or cyan anywhere. Kitbashed in Blender from kr0's pack_01 and pack_08 pieces only. View only: it must wrap the existing podium voxels and never look walkable where it is not.
2. The band-3 State annex loses its Krew pink and cyan for State colours.
3. Camera masts at the main crossings, along the overpass and on megablock roofs, about 30 in all, each with a slow sweeping sight cone drawn as light. Dressing only: they spot nothing (question 2). Write the count into your notes.
4. Rooftop drone docks on megablocks and large State screens on megablock faces (text from the lore-writer through the lead; use the existing State board words until then).
5. New kit pieces are drafts until kr0 marks them: put the spec and a preview sheet in `art/`, and say in your final message that they are pushed, not on the desk.

**Accept:** 22, 23, D7, D7b and C2 re-shot; camera count in notes; new mesh sizes reported.

**Size:** L. Blender headless.

## S9 Signs and landmark (waits on question 4)

**Goal:** one thing you can see from every street, and screens that make the market and megablocks glow.

**Claims:** new `Runtime/Dressing/Undercity/UndercityLandmark.cs`, `UndercityPlan.Signs.cs`, sign words, a new hologram shader in `Shaders/Holo/`. Must not touch the kit shader or the map.

**Do:**
1. One giant hologram over the Uplink plaza at (672, 20, 262): a State propaganda figure, about 80 m tall, scanline flat-shaded, in State red and white. It dims within 60 m so it never hides a fight on the podium, and it has no collision.
2. Tall vertical ad screens on megablock faces along the x 440 street, and a small screen cluster at the market square (140, 205).
3. Text comes from the lore-writer through the lead (generate 5, keep 3, critic pass). Until it arrives, use placeholders from the existing sign word list and mark them in notes.
4. The hologram's sign colour feeds S3's pools if S3 has landed; if not, leave a note.

**Accept:** 01, 05, 14 and C1 re-shot with the landmark visible from the slum; draws reported.

**Size:** M.

## Order and the end

- Now: S1, S2, S5.
- On kr0's answers: S3, S4, S7, S8, S9 together; S6 once S2 is on main.
- After S3 lands: S5 gets one tuning pass at night.
- Last: one re-tour with the tour's 30 stations and facts files, the full Unity pass by "Run final test pass on main", and screenshots to kr0.
