# Tech-artist review: district ambience, set dressing, State skins (2026-11-13)

Mode: review, read-only on code, no Editor run. Evidence is code plus existing captures only; no new capture was taken, and no GPU cost is measured (all costs below are estimates, flagged "unmeasured").
Sim hash rule: `git diff -- unity/Assets/Hardlight/Sim unity/Assets/Metr0niks/Sim | sha1sum` read `da39a3ee5e6b4b0d3255bfef95601890afd80709` (empty diff) at start. I edited no code, so it must read the same at the end. Any build thread records its own before/after pair.
kr0: "skybox and ambience monotone, the papers read as messy, signs in places that don't make sense, buildings need identity, some government monsters too grey."

Captures used: `art/hardlight/playtest/2026-11-08/{07-raid-l1-start,11-l3-wave3-boss,20-kinds-12m}.jpg` (newest set with the raid; `2026-11-11/` holds only autopilot JSON), `art/hardlight/look7-vs-board.png`. Canon: `art/levels/megacity/canon/{avenue-canyon-v4,trim-kit-v1,street-dressing-v1}.jpg`.

## Layer table

| Layer | Canon | Game | Verdict |
| --- | --- | --- | --- |
| Line | Even ink on every edge, thin on far detail | Silhouette 3.8 px, interior 1.2 px, boil 8 fps (HlLook.cs:58-61, HlRunner.cs:172-177); reads as drawn in 07 | Good |
| Tone | Grey-violet lit/shadow, 2 bands | Two bands, wash 0.2 (HlRunner.cs:164-166); blue facades flat | OK; flat per building, no local light |
| Texture | Hatching in shadow, grime streaks on walls | SSAO hatch on, walls are clean flat colour blocks | Gap: walls have no weathering |
| Paper | Cream paper under everything | Grain 0.07, fibre 0.04, but ground is covered in pale-blue quads (see F2) | Fails: the "paper" is drawn on the street |
| Colour | Indigo-grey city, neon pink/cyan accents only, State red | Street, walls and sky are all the same mid blue-lavender (BoardPalette.cs:13-35; 07, 11) | Monotone: one hue, one value |
| Motion | Line boil, rain streaks | Boil only; no rain, no sign flicker besides halo phase | Gap |
| Sky / ambience | Night rain, indigo, warm sodium lamps, neon bounce on cloud (avenue-canyon-v4) | Lavender gradient `skyTop 0.4,0.46,0.62 / skyBottom 0.64,0.67,0.79` (HlRunner.cs:169), pink haze alpha 0.12 (:176), linear fog 160-680 m `0.43,0.47,0.63` (:152-153), flat ambient `0.4,0.42,0.55`. Day-overcast, no light sources, skyline = 3 hashed step bands (HlInkOutline.shader:200-215) | Fails: daylight lavender, not night |
| Set dressing | Trim kit and street kit: tanks, dishes, fire escapes, shutters, bollards, red barricades, vending, lamp posts | Boxes: shutters, trim, pipes, AC mesh, dumpster mesh, 3 neon sign types, ground decals (HlDressing*.cs) | Gap: no lamps, no State props, signs everywhere |

## Ranked findings (look bought per cost)

**F1. Ground "papers" are the worst offender (kr0's point 2). Cheapest, biggest win.**
- Canon: asphalt is one dark value with thin lane marks and a few cracks (avenue-canyon-v4). Game: `PlaceGround` (HlDressing.Ground.cs:56-72) scatters flat quads on every street/deck cell: grime 2.8% of cells, patch 1.2%, puddle 0.7% (`r<28`, `<40`, `<47` of 1000), each 2.2-5 m wide with random yaw, plus cracks. Patch `5a6e90` and puddle `7f9fc2` sit far lighter than the street `4f6482`, and their rotated hard-edged rectangles read as sheets of paper strewn over the road (07, 11, 20 all show it).
- Cause: sizes 2-5 m on a 1 m grid, random yaw, high value contrast, no clustering, no alignment to the street axes. Count is small per cell but over 400 x 336 m there are thousands.
- Smallest change: (a) patch and puddle colour within 6 percent of the street value (patch `567090`, puddle `5e7898`); (b) yaw only 0 or 90 so edges align with the lanes, never free yaw; (c) cluster: place only where a coarse noise (cell/12) is above 0.6, so grime pools at kerbs and under decks and the open lane stays clean; (d) puddles only near wall foot, 1.5 m, with a wet-specular ramp later; (e) cut counts to about a third. A rule for "drawn litter": at most 1 decal group per 12 m cell, 1 to 3 pieces in it, same hue as the surface, 4 to 6 value steps darker or lighter at most.
- Cost: negative (fewer quads); unmeasured, under 0.1 ms saved. Risk: low. Tests: `HardlightDistrictScaleTests` and decal-count tests in PropsPlayTests need new bounds.

**F2. Sky and ambience monotone (point 1).**
- Now: day-overcast lavender gradient plus fbm cloud banding and a weak pink haze; the same palette as walls, so nothing separates sky, fog and facade. The skyline bands are hashed flat silhouettes. HlLook.Init sets a night profile (HlLook.cs:65, 79-82) but HlRunner overrides it with the daylight values at :152-176, which is why it never reads night.
- Night-rain indigo with sodium and neon bounce, smallest path, all in values we already own:
  1. Sky: `skyTop 0.05,0.06,0.16`, `skyBottom 0.22,0.17,0.36`; raise `_HlSky` to alpha 0.35 and give it two lobes (pink left, cyan right of the camera az) in HlInkOutline.shader:172 so cloud takes neon bounce. About 6 shader lines.
  2. Fog and ambient: fog `0.16,0.16,0.30`, ambient `0.26,0.27,0.42`, and move the key light to a cool moon `0.7,0.78,1.0`, intensity 0.9. Add one warm sodium point-light pool per 80 m of street at lamp posts (see F5), max 6 lights in view, no shadows.
  3. Rain: one world-space particle system on the chase camera, thin vertical strokes, 500 particles, ink-line material (alpha-clip, no soft particles); plus a screen-space wet-ground sheen: street decals lerp to `_HlSky` tint by `_HlWet`.
  4. Warm window and lamp colours already exist (`WindowWarm ffcf8a`); keep neon the only saturated light, so lower facade saturation by 15 percent (-4 saturation in the grade becomes -18).
- Cost: shader +0.05 ms; rain particles about 0.2 ms; 6 point lights URP-forward about 0.2 to 0.4 ms (unmeasured). Toggle: new `LookProfile` field `Night` in HlLook so kr0 can A/B against the day values. Risk: medium: contrast against HUD cream panels and the see-through stipple must be re-checked; enemy red must still pop on indigo (it will).
- Files: HlRunner.cs (the override block, owned by Hardlight lead: change request), HlLook.cs, HlInkOutline.shader, new `Runtime/Feel/HlWeather.cs`.

**F3. Signs in places that make no sense (point 3).**
- Now: `Consider` (HlDressing.cs:116-152) runs over every 2 m wall cell facing an open floor and rolls sign slots with no knowledge of the building: blade signs (wall >= 16), vertical signs (wall >= 9), fascia (wall >= 10) on every facade including the government podium, vault, civic offices and deck pillars. Colour is `Pick(h)`: 4/9 pink, 4/9 cyan, 1/9 warm; glyphs are random from 64 radical sets (canvas lines 461-509), so sign text is unrelated to the building. Blade signs hang at `Headroom + 1.2` (about 12 m) regardless of where the shop would be. Capture 11: dozens of identical vertical signs from 3 m to 12 m on one wall, in tiers, nowhere near a door.
- Placement rule (kr0 and canon: shops sign at door, State signs are red constructivist, megacorp ads in own section):
  - Needs a building kind per wall (F4). Undercity shack: fascia sign over its shutter at 5.5-7 m (one per shutter, max 1 per 8 m run), one vertical blade at a corner (at most 1 per building), neon only 1 colour per building. Civic strip: no neon signs, one flat State banner (red) per 24 m, 2 floors up. Podium and vault: State slogan only, red/cream, no pink or cyan. Deck pillars: lane-number plates only. Megacorp ad: only on a tower face above 20 m facing the avenue, at most 2 in the map (billboards-v1 canon).
  - A sign needs a host: fascia only where a Shutter/door exists within 2 m; blade and vertical only within 1.5 m of a building corner or a pillar (never mid-wall); min spacing 14 m same side; never two sizes stacked on one column.
  - Cap the total at about 40 lit signs visible, not 160.
- Cost: less geometry; neon halos drop with the count (halo quads are the overdraw). Unmeasured. Risk: medium: `HlDressing.Place` is tested for determinism (EditMode), the tests need updating; Dressing is Hardlight lead's folder, so the change request goes on BOARD.

**F4. Building identity (point 4).**
- Now: Gen colours buildings from a small random pick: shacks `{Cream, Rust, Ochre, Slate, Cream}`, civic `{Slate, Indigo, Stone}`, towers `{Stone, Cream, Indigo, Glass}` (RaidGen.cs:149, 208, 270); the view then maps those to blue-lavender values (BoardPalette.cs:13-35), so Rust `a06c70`, Ochre `b09c80`, Slate `5f7da6`, Indigo `4a5f90` read as one family. Roof/props per building are random AC/tank (RaidGen.cs:164-169) or roof garden/dome/box (:274-282). Trim is a random 1 of 5 greys (HlDressing.cs:208) per 2 m cell, so neighbours do not share a trim. Result in 07/11: identical blue boxes.
- Smallest kit (trim-kit-v1 and street-dressing-v1 as canon; one colour block, one trim, one roof prop each; 5 kinds, picked per building in Gen, so it is a Gen change, not a rule):
  1. Noodle shack (undercity): brick `a06c70` block, teal awning, shutter trim, roof: water tank pair.
  2. Clinic/market (undercity): plaster `d8cdb8` block, cream trim, red-cross lamp, roof: AC bank.
  3. Transit office (civic): slate `5f7da6` block, steel trim band, roof: dish and antenna.
  4. State annex (civic edge): grey-violet `8191b0` block, red `e0263f` stripe and stencil, roof: antenna mast and camera. Government red lives here only.
  5. Megacorp tower (podium): glass `90c0e0` or indigo, cyan edge line, roof: dome or garden, one ad face.
  Rule: kind is chosen per building (hash of lot), the building keeps one colour block, one trim colour across all its walls, one roof prop. The dressing then reads `kind` (F3). Cuts the colour pick from 4 to 1 per lot.
- Implementation: add a `byte Kind` per lot in RaidGen (an array in `RaidLevel`, outside the voxel grid; sim reads only the grid, so no rule change but it changes the district hash: tests `HardlightDistrict*` pin hashes and need review). Alternative with no Gen change: derive kind in the view from the wall colour index and height. Weaker, but zero hash churn.
- Cost: none at runtime. Risk: medium (hash pinning). Note: kind rolls must use the existing `Rng` order, so add them after the current draws.

**F5. Missing canon street props (supports F2 and F4).** Lamp posts with sodium head, bollards, red police barricades, vending machines, kiosks, burning barrel: all in street-dressing-v1, none in game. First two (lamp posts every 32 m on kerbs, red barricades at the government-adjacent end) need meshes: Tripo meshes (ASSET-032 is image only) or procedural boxes in `lit` MeshB first. Cost: low, 1 draw call batch. Risk: low; must stay off the walk lane (existing `FreeRun`, `LaneWidth` rule).

**F6. Grey government units (point 5).**
Cause: `TripoKit.GovGrade` is `0.42,0.44,0.54 / 0.8,0.82,0.88 / 0.97,0.97,0.99` (TripoKit.cs:151), "off-white and slate with only a little red kept" (EnemyView.Tripo.cs:58-59, `_GradeKeep` 0.08 and 0.05, shell hue discarded). That contradicts art/bible.md (government in red, issued and identical) and avenue-canyon-v4 (red-brown units, hazard stripes). Per unit, material source and fix:

| Unit | Material / tint source | Reads | State skin |
| --- | --- | --- | --- |
| Walker (hull, 4 legs) | `TripoKit.MakeMaterial` + `GradeGov` + keep 0.08/0.05 (EnemyView.Tripo.cs:55-60) | grey-white | Set `GovGrade` to deep red ramp `3a0f1c / b8283c / e8808a` for hull (body block) and slate `2a2236 / 4a4256` legs (accent block), the same two-block split the crew uses (`_GradeSplitAt`, `_GradeBodyDark..`, TripoKit.cs:116-119); add a hazard-yellow `ffc21a` stripe via the accent block. Files: TripoKit.cs (GradeGov), EnemyView.Tripo.cs (owned by Hardlight lead: request) |
| Drone | same, `TripoPart.Drone` (EnemyView.Tripo.cs:39-40, keep 0.22) | dark grey (07, 20) | GradeGov with red body block, dark rotors; red eye already (`GovGlow` tell) |
| Elite walker | `EliteSkin.ApplyGrade`, plates `7a1226`, gold edge (EliteSkin.cs:12-16) | red, ok | Keep; once the base walker is red, move Elite to deeper plate `5a0e1e` + more gold so Elite still differs |
| Bulwark | procedural `RM(GovRed)` shield, `BuildWalker` grey body under it (BulwarkView.cs:34, EnemyViewRoster.cs:23) | red shield on grey body | Fixed by the walker fix (shared Tripo body); add GovRedDeep hazard band on the body |
| Boss | `BuildWalker` grey body + `GovRedDeep`/GovRed kit (BossView.cs:29-60) | grey body, red kit | Same fix; body block `8e1830`, kit stays, vents already phased |
| Sniper | procedural `Pal.GovRed*` (SniperView.cs) | red | Ok; add hazard accent only |
| Tick | procedural `GovRed/Deep/Dark` + `Hazard` (TickView.cs:27) | red | Ok |
| Rubble | `GradeGov` shared (HlDressing.Ground.cs:136) | grey, correct for rubble | Keep grey: use a separate `GradeRubble` so it is not affected by the recolour |

Smallest change: one material function (`GradeGov`) plus `_GradeKeep` raised to 0.6 on the pink/red band of the baked texture. Test: extend `InkLookTests` (it already asserts crew blocks are never government red) with "government blocks are red-dominant" via `HlPalette.IsGovernmentRed`. Risk: the grey was chosen to match "the boards' police robots" (comment at TripoKit.cs:150); the canon image shows red-brown, so I propose kr0 confirms before the art director edits the comment. Cost: zero.

## Cross-checks and open points
- "Papers" is read here as the pale-blue ground decals (F1). If kr0 meant poster/graffiti quads (HlDressing.cs:Graffiti, 3.6 x 1.8 m, 1 in 4 wall cells at `h&255<105`), the same cluster/limit rule applies; ask kr0.
- Paper grain and cream are fine; the grade already leans lights cream (HlInkOutline.shader:197-198). The look problem is value and hue uniformity, not shader quality.
- HlLook.Init and HlRunner both write sky, fog and ambient (HlLook.cs:79-82 vs HlRunner.cs:152-154, 192): two writers, last one wins. Make HlLook the only owner.
- Proposed wording for the art director (not canon): "Hardlight district: night, rain, indigo; State red appears only on State buildings and units; shop signs sit over doors, one colour per shop; paper-pale marks only where kerbs hold grime."

## Plan for the architect (files to claim)
1. tech-artist: `unity/Assets/Hardlight/Runtime/Feel/HlLook.cs`, `HlWeather.cs` (new): night profile toggle, rain, single owner of sky/fog/ambient.
2. tech-artist: `unity/Assets/Hardlight/Shaders/HlInkOutline.shader`: two-lobe neon haze, skyline tint.
3. implementer: `Runtime/Dressing/HlDressing.Ground.cs` (F1 decal rules, tests), tech-artist reviews captures.
4. implementer: `Runtime/Dressing/HlDressing.cs` (F3 sign rules by building kind), `Tests/PropsPlayTests.cs`, `HardlightDistrictScaleTests.cs`.
5. implementer: `Gen/RaidGen.cs` + `Gen/Ink.cs` (F4: building kind per lot, one colour/trim/roof; hash tests), Hardlight lead consulted on hash pins.
6. tech-artist: `Runtime/Dressing/BoardPalette.cs` (per-kind colour blocks, lower saturation).
7. tech-artist: `Runtime/TripoKit.cs` (GradeGov red ramp, GradeRubble) and EnemyViews `EliteSkin.cs`.
8. Hardlight lead (change request): `HlRunner.cs` (remove day sky/fog override), `EnemyView.Tripo.cs` (keep values), `ActorViews.cs` untouched.
9. Art director: street kit meshes (lamp, bollard, barricade, vending), State sign wording, confirm red government skin.
10. Verifier: before/after captures at the 07 and 11 cameras, `unity recompile`, EditMode `--filter Hardlight`; record Sim diff hash before/after.
