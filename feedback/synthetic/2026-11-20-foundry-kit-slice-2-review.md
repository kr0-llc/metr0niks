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
