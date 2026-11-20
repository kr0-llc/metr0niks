# Foundry city kit slice 2 ("The Foundry set"): review, round 1

Reviewer, 2026-11-20. Diff `dd82e009..HEAD` on `claude/project-thread-udktbq` (a50a4d99 art, 5a2e9d1d code, eaf94b7e drafts move, 3f582ce1 captures). Read against the plan `design/plans/2026-11-20-foundry-city-kit.md` sections 1 to 4, `design/city-planning.md` sections 12 and 13, TDD-D52, the implementer's slice 2 note on `BOARD.md`, ASSET-081 and `art/hardlight/kit/foundry/README.md`. The scope is the one the coordinator set: F set only, `look kit` stays off by default, no Sim change, goldens unchanged.

**Verdict.** The sim side is clean. `RaidLevel.Foundry` is a plain field. Nothing hashes, serialises or reflects over `RaidLevel`: there is no `JsonUtility`, `GetFields` or `MemberwiseClone` on it in Sim, Gen or Net. `FoundryGen` sets it after `MissionSites.Place` and draws nothing for it. K3 (sim, grid and chunk hash equal with the kit on and off) is untouched and passes. It is the same grid object, so no extra memory. No new `Resources.Load`, no new shader. One must-fix: the plan cache now reads the live grid. Several test weakenings and doc gaps are should-fix.

## Must-fix

1. **The plan is cached by seed only, but it now reads the live, mutable grid and the raid's own mission layout.** Files: `unity/Assets/Hardlight/Runtime/DistrictView.Kit.cs:90-96` and `unity/Assets/Hardlight/Runtime/Dressing/Kit/KitPlan.cs:318`.
   - **What changed.** Slice 1 built the plan from a fresh `FoundryGen.Generate`, so the grid was pristine and the alert was always 2. Slice 2 hands over `district.Level.Foundry`. Its `Level.Grid` *is* `district.Grid` (the new test asserts `AreSame`). That grid is the one `District` clears on a break (`District.cs:334`) and fills with rubble (`District.cs:418`).
   - **Failure 1.** Suppose the first mount happens mid-raid: `look kit on` after damage, or a view rebuilt mid-raid. Then `WallTop`, `Clear` and the tooth checks run on broken walls and rubble. The plan comes out short of skins, and some K12 slope or cap decisions change.
   - **Failure 2.** The cached plan survives into the next `Init` with the same seed (`restart`), because `fkPlanSeed == seed`. The fresh district then carries the damaged plan for the whole raid.
   - **Failure 3.** `GuardCells(f.Profile, f.Mission)` now uses the raid's real alert. Strike supports differ at alerts 4 and 5. A same-seed restart at another alert reuses guard cells from the wrong alert, which can put relief over a support cell (K10).
   - **Fix.** Key the cache on the `RaidLevel` reference (or seed plus `Level.Mission` identity), so each new district gets its own plan. Then pick one of these for a mid-raid first mount: build the plan only from an undamaged grid (skip the build and log when `district` has fallen chunks); or keep a load-time grid hash and refuse a stale plan.
   - **Tests.** Add a test that mounts, breaks a chunk, re-`Init`s a fresh district with the same seed, and asserts that the plan hash equals the pristine plan's. Add one at alert 2 then alert 5 on the same seed that asserts K10 against the alert-5 guard.

## Should-fix

2. **A test assertion that checks nothing.** In `unity/Assets/Hardlight/Tests/HardlightFoundryKitTests.cs:600`, `if (asset != null) Assert.IsTrue(asset != null, ...)` runs after `ReleaseFoundryKit()`. If the atlas asset had been destroyed, Unity's null overload makes the `if` false and the assert is skipped. Assert `Assert.IsTrue(asset != null)` without the guard whenever `FoundryKitAtlasAsset` was true before release.

3. **The Blender-piece tests skip themselves on a missing folder.** `HardlightFoundryKitTests.cs:731` and `:762` call `Assert.Ignore` when `Art/Meshes/FoundryKit` is missing. The folder is committed now, so a rename or a lost import would turn both tests grey, not red. Make them `Assert.Fail`, or assert the directory exists.

4. **K13 samples 10 seeds while its name says 60.** At `HardlightFoundryKitTests.cs:679` the loop is `seed += 6`, and the name still says `_Seeds1To60`. Run all 60 (the plan rows are cached), or rename the test and note the sampling.

5. **The pipe exemption in the wall-side test is too wide.** At `HardlightFoundryKitTests.cs:451` the "no face looks into the wall" check now skips every clutter piece. The reason is fair (the back of the pipe barrel), but the exemption covers the whole category. Narrow it to `KitShape.Pipe` normals with |out component| < 1 and the vertex at least `PipeZ0` off the wall, so a future clutter piece cannot hide an inward face.

6. **The WebGL atlas cap is missing.** `unity/Assets/Hardlight/Art/Meshes/Tex/foundry-kit-f-trim.jpg.meta:107` has `buildTarget: WebGL`, `maxTextureSize: 2048`, `overridden: 0`. Every other texture in that folder carries the committed `overridden: 1` at 1024 or 512, and plan section 2 says the trim atlases are 1024 on the web. Run `python3 tools/web/webgl-texture-sizes.py` (or set the block by hand) and commit the meta. The atlas also has 4 px strip padding at 2048, which is 2 px at 1024, and it is mipped, so far mips bleed between strips. Check the 112 m ring on the web, or pad 8 px.

7. **`KitReadable` is untested guesswork.** In `unity/Assets/Hardlight/Runtime/Editor/HlMeshRefsBuilder.cs:34,68-75` it guesses the property paths `importSettings.meshes.readable` / `importSettings.readable`. The committed glTFast metas have neither, so the call does nothing. If it ever did trigger, it would `SaveAndReimport` after `mf.sharedMesh` was captured, which could leave a stale reference. The test `EveryBlenderPieceReachesTheRuntime_Readable_...` already guards readability. Remove the function, or move it before the prefab load and log when the property is absent.

8. **The glTF axis fold is a guess from bounds.** At `unity/Assets/Hardlight/Runtime/Dressing/Kit/KitMeshes.cs:144` the fold decides whether to mirror from the piece's bounds. That works while every piece lies wholly on one side of its pivot. A future piece that straddles x = 0 (a centred clutter prop, a wrap overhang) would not fold and would draw mirrored. The pieces.json frame test catches it only for pieces that have a `bounds0` row. Make the fold a fixed rule: glTFast always negates x, so fold x always and z never. Then assert in `EveryBlenderPieceReachesTheRuntime` that every lod0 has `lo >= -relief` on x and `lo >= 0` on z.

9. **The K5 tuple drifts from section 13 and counts fields you cannot see.**
   - Section 13's tuple is door bay, band length, roof main prop and its corner, and trim tone. `KitPlan.cs:190` (`Differ`) adds rhythm and pipe corner, and roof props are not built.
   - It also counts `BandPct` on kinds with no band (shed, smelter, scale house, spire) and `Door` on kinds with no door (scale house, spire). Two neighbouring smelters or spires could "differ in 2" only in fields that never show.
   - Make `Differ` count only the fields the kind's recipe draws. Ask the architect for a section 13 note that rhythm and pipe corner stand in for the roof prop until slice 4. The `city-planning.md` edit belongs to the city-planner or architect, not the implementer.
   - `Distinct` at `KitPlan.cs:481` silently keeps a violating tuple when all 36 combinations fail. Count it in `KitPlanResult` (for example `Res.Skipped` or a new `Res.Clash`) so a test can assert it is 0.

10. **The spire's GovRed stripe needs a capture.** The recipe in section 13 asks for a "GovRed stripe" on the control spire. The kit relies on the voxel ledge (`FoundryGen.cs:422`, a 1 m outset box at `StripeY` 40). Bays on that floor fail `Clear` because the stripe is in front, so they stay bare voxels and the stripe should show. That is inferred, not seen: no capture shows the spire. The verifier should add one spire capture, kit on and off. `TrimOf(Spire)` in the test is Slate, while section 13 says "gunmetal trim". That is fine if Slate is the gunmetal role; say so in `KitPlan.cs` next to the Spire recipe.

11. **The scoped test run missed the Gen tests.** The run filter was `FoundryKitTests|InkLookTests|DayNightLookTests|GoldenHash`. `Gen/FoundryGen.cs` changed, so add `FoundryGenTests|RaidGenTests|RaidSpecTests|NetCoreTests` to the verifier's run. They should be unaffected, but they own F1 to F16 and the co-op level build.

12. **The memory margin is unrecorded.** The 12 MB merged row passes "with little margin" by the implementer's note, but the number is not on the board. Have the test print the worst seed's `real` bytes and record it under section 2. Two more points:
    - `KitCatalog.IndexBytes = 2` is right only while a chunk stays under 65,535 vertices. `MergeKit` switches to UInt32 above that (`DistrictView.Kit.cs:233`) but the test still counts 2. Count 4 for any chunk over the limit, or assert no chunk exceeds it.
    - The plan's row is "sources + merged". The readable GLB sources are tiny (34 meshes, under 200 KB of GLB), but they are not counted. Add them for honesty.

13. **Static mutable state in `KitMeshes`.** `stripV`, `srcs`, `byPiece` and `UseGlb` are static, and `SetStrips` changes the code-built UVs globally. With domain reload off, this can leak between EditMode tests and between Play sessions. `ResetSources` exists. Call it, and `SetStrips(null)`, from `ReleaseFoundryKit`, and in the tests' `[OneTimeTearDown]`.

## Look (captures in `art/hardlight/playtest/2026-11-20-foundry-kit/slice2/`, against `kit-concept-a-jsr-street-v1.jpg` and `-district-v1.jpg`)

- **Gains.** The kit-on street reads modular. It has rust trims, corner piers, a cornice line on every hall, and the furnace strip shows in the mid view. The high view's sawtooth slopes give the roofs a real rhythm in place of flat pink slabs.
- **Fun and readability risk: halls now read as 7 to 8 storey office blocks.** A floor band every 4 m, small framed windows on every floor and downpipes do this (`kit-on-mid.png`). In concept A, a hall is a tall plain shed: one long glazed or furnace strip, big blank mass and a sawtooth gable. The floors belong to the tenements. This cuts the 8 m mech scale cue (the crew should look huge next to the street and small next to the towers). Lighten the hall recipe: blank or plated middle bays, no floor trim lines on halls (only base top, band and cornice), and windows only in the band row. Keep the floor rhythm for the State and housing sets. Tech-artist and art-director call, then a capture round.
- **The roofs from above are dark maroon slopes.** In the concept they are grey or slate with light glazing. The slope is drawn in the trim colour (Rust), which dominates the district view. Use a roof tone (Slate or a dark grey) with only the glazed face light.
- **Colour pop dropped.** Kit-off shows the facade shader's scattered cream and pink lit windows. Kit-on shows fewer, smaller lit panes (16 % of window bays, and halls have few window bays), so the street reads darker and flatter than JSR's bold blocks. That is acceptable for halls if the furnace strip carries the warmth. At night (`kit-on-street-night.png`) the strip is not visible from the street pose, so the warm accent is mostly gone.
- **Not a blocker for this slice,** since `look kit` stays off. The plan's "switch on by default after the capture review" should wait for the hall recipe change.

## Scope

- **Art is ahead of the code.** `pier-buttress`, `canopy` and `roof-ac-cluster` ship as GLBs and sit in `HlMeshRefs` (so they are in every build) but are not placed. That is fine as art ahead of code. Note it in the ASSET-081 spec so nobody thinks they are wired.
- **Four art names are outside section 13.** `bay-window-pair`, `bay-blank-base`, `bay-loading-door-4` and `pipe-run-h` are mapped as variants, pending kr0. That is correctly flagged and not a scope breach.
- **Out of slice per the coordinator, so not flagged:** the plan's slice 2 row also lists the St and I sets and the `HlFacade.hlsl` far facade kind (tech-artist). Slice 3 needs them for the ring-edge pop.

## Open questions for kr0

1. Should halls read as one tall shed (concept A) or as stacked floors (as built)? The reviewer recommends the tall shed.
2. Should the sawtooth roof be dark rust or slate grey from above?
3. Section 13 variation tuple: accept rhythm and pipe corner in place of the roof main prop until slice 4 builds roof props?

## Round 2

Reviewer, 2026-11-20. Diff `4ca29b0a..HEAD` (0b69f45f art round 2, b8c4cc64 code round 2, 696e19f4 captures), read with the implementer's round 2 note on `BOARD.md`, the art README's Round 2 section, the tech-artist look review, `design/city-planning.md` section 13 and the captures `slice2/` against `s2r1/` and concept A. Scoped EditMode run by the orchestrator on this HEAD: FoundryKit 42/42, InkLook 20/20, DayNightLook 19/19, GoldenHash 4/4; worst-seed kit mesh 7.65 MB of 12.

**Verdict.** Round 1 must-fix 1 is resolved. `KitCover.PlanFor` (`Runtime/Dressing/Kit/KitCover.cs:30-44`) keys the plan on the `RaidLevel` reference and refuses a first build once `District.Broken + Fallen > 0`, so a mid-raid first mount keeps the voxel look and a same-seed restart (a new level, its own alert and mission) gets its own plan. Two tests pin it: break then remount the same level gives the same plan object and hash, a fresh district gives the pristine hash, a damaged first mount refuses; and alert 2 against alert 5. The only other sim grid writes are `RaidDeckBoss.SpanFallKeepsWalk`, which restores the grid inside the call, so `Broken + Fallen` is a fair "undamaged" test. No Sim, Gen, Net or Core change; goldens 4/4; K3 untouched.

**Checks you asked for.**

- **HlDressing with `look kit` off: no change.** The push at `HlDressing.cs:470` is gated on `LookProfile.Kit`. `builtKit` starts and stays false with the kit off, so `OnLook` never adds a rebuild. With the kit on, the push never reaches the sim: `PropagandaTargets.Build` (`Runtime/Dressing/PropagandaTargets.cs:39-51`) calls the static `HlDressing.Place` and `Billboards.Place`, not the instance `Build`, so both co-op machines still get the same target list whatever their `look kit`. `SpillItems` copies `Items` before the push (`Billboards.Mesh.cs:53`), so neon spill sits at most 0.52 m behind a pushed sign. That is a view nit.
- **The furnace band stays on the top floor of the middle** (`KitPlan.cs:446-450`, test assertion at `Tests:187` unchanged), as section 13 says. Moving it is an open question below.
- **Test file against 4ca29b0a.** These are stronger now: `Assert.Ignore` became `Assert.IsTrue` on the folder; the release assert can fail; K13 runs every instance of seeds 1 to 60 (memoised by shape); the inward-normal exemption is pipe-only, slanted and at least 0.15 m off the wall; memory counts 4-byte indices over 65,535 vertices plus the GLB sources; `Clash == 0` is asserted; the fold asserts `lo.x >= -relief` and `lo.z >= 0`. Two assertions were widened, and that is must-fix 1.
- **WebGL, goldens, K3.** No new shader and no new `Resources.Load`. The atlas meta is WebGL 1024 `overridden: 1`. `ConditionalWeakTable` is supported by IL2CPP on Unity 6000.6. `KitPlanResult` holds no reference to the level or the grid, so even a leaky table would keep only the plan alive.

### Must-fix

1. **Two K-checks were widened past section 13 without a section 13 edit.**
   - **(a) North lights glow WinWarm.** The sawtooth north lights now draw on the WinWarm glow material: `KitCatalog.cs:95` (`Lights(...)`) and `KitMeshes.cs:560-561`. K13 at `HardlightFoundryKitTests.cs:742` was widened to allow `SawtoothRoofSegment`. Section 13 readability rule (5) (`design/city-planning.md:273`) says "WinWarm only on furnace bands and windows".
   - **(b) Plated bays on halls.** Hall middles now place `bay-plated` (`KitPlan.cs:110`, `P0`). The K4 assertion at `Tests:197` was widened from shed-only to shed and hall. Section 13's hall recipe has a `bay-blank` middle only.
   - **Why it matters.** Both are defensible looks. Concept A's district lights its north lights, and my round 1 note suggested plated middles. But the implementer may not redefine a K-check: section 13 is the city-planner's and architect's text, and it is still proposed, so kr0 decides.
   - **Fix.** Either have the city-planner or architect amend section 13 (rule (5): "and the hall's sawtooth north lights"; hall middle: "`bay-blank`, `bay-plated`") and put it to kr0 on the desk, or revert the glow to dark glass and the hall rows to blank only, restoring both assertions. This is doc-only if the look is kept. `look kit` stays off, so nothing ships wrong meanwhile.

### Should-fix

2. **No test pins "kit off changes nothing" or "the targets do not move with the kit".** Add a test that builds `HlDressing` with `LookProfile.Kit` false and asserts `Items` and `Boards` equal `Place` / `Billboards.Place`, and that flipping on then off restores every position. Add a second test that asserts `PropagandaTargets.Build` is identical with `LookProfile.Kit` on and off. Today it holds only because the push lives in the instance `Build`; a refactor that moves it into `Place` would silently desync co-op.
3. **`WithTheKitOn_WallDressingStandsInFrontOfTheSkinBehindIt` checks the push against itself.** At `Tests:1111` the expectation comes from `KitCover.PushOf`, so a wrong `DirOfFace` (`KitCover.cs:48`) would still pass. For a few pushed items, find the covering `KitInstance` independently (`FaceOrigin` / `Cell` on its face) and assert that its outward face matches the item's `Dir`.
4. **Downpipes push whole signs and posters 0.52 m out.**
   - `KitCover.Cover` (`KitCover.cs:55-71`) puts `pipe-run` (relief 0.5) in the cover map. A poster that one downpipe crosses therefore stands 0.52 m off a 0.3 m bay skin over its whole width, and floats.
   - Leave clutter out of the cover map, and either drop a downpipe under pushed dressing or let the tech-artist pick.
   - Also tell the exploit-hunter before `look kit` goes on by default: EX-7's 0.4 m street-side pad (`PropagandaTargets.PadDm`) now sits behind a drawn poster that can be 0.52 m out.
5. **Round 1 item 6, second half, is not addressed.** `pad_px` is still 4 at 2048 (`art/hardlight/kit/foundry/blender/trim_layout.json:7`), so 2 px on the web's 1024, and the 64 px pipe and door strips are 32 px. Pad 8 px, or capture the 112 m ring in a WebGL build.
6. **Round 1 item 10 is still open.** There is no spire capture (kit on and off), and no note that Slate is the "gunmetal" trim next to the Spire recipe (`KitPlan.cs:130-132`).
7. **Round 1 scope note is still open.** The ASSET-081 spec should say that `pier-buttress`, `canopy` and `roof-ac-cluster` ship in `HlMeshRefs` but are not placed.
8. **The strip table is shared static state across views.**
   - `ReleaseFoundryKit` calls `KitMeshes.SetStrips(null)` (`DistrictView.Kit.cs:201`). `BuildKitMaterials` sets the strips again only when `fkMats == null` (`:149`).
   - With two mounted `DistrictView`s (Lab, a preview), releasing one leaves the other remerging its LOD0 ring with code-built UVs on the asset atlas.
   - Set the strips at the top of each `MergeKit` from the view's own table, or keep the table per view.
9. **The K5 tuple is thin for St and I kinds.** A spire or scale house has only the tone left in `Differ` (`KitPlan.cs:199-200`), so any two neighbouring same-kind buildings of those kinds always clash. `Clash` is 0 on seeds 1 to 60 only because none are neighbours. Slices 3 and 4 need the roof main prop in the tuple before adding more St or I buildings.

### Look (captures `slice2/` against `s2r1/` and concept A)

- **Gains.** The halls now read as tall plain sheds: flat slate mass, pilasters, rust base top and cornice, and one glowing strip high on the long face (`kit-on-mid.png`). From above (`kit-on-high.png`) the roofs are slate sawtooth rows with rust bevels, much closer to `kit-concept-a-jsr-district-v1.jpg`. The round 1 office-block read is gone.
- **Fun risk: the street lost its warmth.** Kit off shows a row of warm and pink voxel windows low on the hall's long face (`kit-off-mid.png`). Kit on covers them with base bays (WinWarm is not in `KitPlan.Neon`), and the band sits on the top floor where the street camera cannot see it. At night (`kit-on-street-night.png`) the canyon is a uniform dark blue with no warm accent at mech height, so the 8 m mech loses the lit landmarks it reads distance by. This is the strongest reason to move the band to the first floor over the base (open question 1).
- **Possible conflict with readability rule (4).** That rule asks for standable roofs in "one light tone". The roof is now the mass a tone darker (`DistrictView.Kit.cs:212`), which was my own round 1 advice. If the sawtooth tops are standable, the city-planner should rule on whether dark slate breaks (4) (open question 3).

### Open questions for kr0

1. Should the furnace band sit on the first floor over the base (street-visible, as the tech-artist and art-director ask), or on the top floor as section 13 says today? The reviewer recommends the first floor, since the street at night has no warm accent otherwise.
2. Should the north lights glow WinWarm (concept A), and may halls carry plated middle bays? Both need a section 13 edit (must-fix 1).
3. Should standable sawtooth roofs be dark slate (as built) or one light tone (rule (4))?
4. Carried from round 1: should rhythm and pipe corner stand in for the roof main prop in K5 until slice 4? Round 2 dropped them from `Differ`, so today only door, band and tone count.
