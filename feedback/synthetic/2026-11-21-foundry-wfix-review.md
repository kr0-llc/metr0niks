# Foundry fix round W: review (reviewer, 2026-11-21)

Diff `6f6e2866..4010080a` on `claude/foundry-walkthrough-fixes` (43f9cc70 tech-artist d/e/f, ff8c64e8 bridge lip + protocol 32, 20e36f7b towers/photo/beacons, 4010080a docs). Plan: BOARD "Fix round W plan"; city-planning s13 (conveyor-bridge row, Landmarks, K7, K15). Read only, no Unity. `npm test` passes on the tip.

**Verdict: ship with fixes** (round 1 of 3).

## What holds

- **Gen (a).** `FoundryStructure.PlaceBridge` stays integer-only on `StreamFor(seed)`, after `MissionSites.Place`. Plain 1-3 m pairs go through the same gates in the same order and make the same single `Range` draw, so every seed that had a bridge keeps it. The new gates are the lip's mark, lane, plaza, street and solid checks. The lip geometry matches s13: the bridge's x, width and thickness, Rust with an Ochre course, flush, inside the far hall's 8 m cell, `BridgeLipJoint` 2 m. Roof cover keeps 8 m off the lip.
- **Protocol 31 to 32: justified.** The lip changes the voxel grid on the seeds that gain a bridge, which is the same kind of world change slice 4a counted (31). A 31 guest would build a different grid and desync. No message change; the comment and TDD s7 say so.
- **Pins.** Only `FoundryGenTests` seed 4 moved, re-recorded once, with a dated cause line. Level1Solo, Level1SoloWithElite, Level3Pair, DeckJuggernaut and FoundryConvoyPair (4242 at alert 2, plain bridge kept) are untouched.
- **Views and Sim stay apart.** StrikeView, KitCover and DistrictView only read the grid. Photo mode only flips view objects. The DevConsole test checks that the raid's `StateHash` does not move.
- **WebGL2.** `_HlHighFog` and `_HlFogD`/`_HlFogE` are plain uniforms with no keyword or variant. The new math is step, lerp, length and saturate, all safe on web. Outskirts: UInt16 indices, 2 submeshes, no collider, no shadows; the 6k-triangle budget is tested.
- **Docs agree with the code.** s13 (lip), TDD s4/s7/s9/s10/s11 and the BOARD notes match. The bare-seed list and the 138/183 count are backed by the diagnostic test.

## Must fix (implementer)

1. **`HlPhoto.On` is never reset.** See `unity/Assets/Hardlight/Runtime/HlPhoto.cs:11`. The project disables domain and scene reload (`ProjectSettings/EditorSettings.asset:29-30`, options 3), so `photo on` lasts into the next Editor play session: beacons, the route and the extract column stay hidden with no hint why. It also lasts across a scene or raid reload, where the new HUD comes up visible while the guides stay hidden. On top of that, `DevConsole.cs:794`'s `photoHud/photoLoop/photoFeel` keep the old scene's values. Fix: add a `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` reset, as `HlGame.Ops.cs:138` does for `OpFlow.DevViewsBypass`. Then either clear `HlPhoto.On` when a new raid binds, or hide the new HUD again. Add a test for each.
2. **The beacon roof test never asserts a roof.** `Tests/HardlightStrikeViewTests.cs:109-111` counts `roofs` and only logs the count. Every other assert there checks `BeaconBase` against itself plus an empty column, which also passes when every base sits on the street. Assert at least one beacon base above the street on 4242, the walkthrough's smelter case.

## Should fix

3. **The lip walk test can end Inconclusive without anyone noticing.** `Tests/HardlightFoundryStructureSimTests.cs:159-187`: `LipSeed()` searches with `FoundryGen.Generate(s)` at the default alert, but the test plays a `RaidSpec.Convoy()` raid at its own alert, and line 187 then returns Inconclusive. Pick the seed by generating at the raid's own alert, so the K7 walk rule always runs.

## Nice to have / watch

- **Strike near shaft.** It is now blended with ZWrite off at queue 3050 (`StrikeView.cs:276`; it was cutout with ZWrite at 2460). Check in the captures that the street fog pass and the rain still sort correctly against it. This was an orchestrator extra: in scope only by note, as are the `rain auto` report, the lane dashes and the north-light gains.
- **Gen strings.** Gen builds `why` strings even when `BridgeTrace` is null (`FoundryStructure.cs:523` onward). It is harmless, but the strings could be built only while tracing.
- **Landmark columns.** `KitCover.LandmarkColumns` measures towers on the live grid. If `look kit` is switched on after a drum has fallen, that tower can be missed (the result is cached per plan).
- **Tower outline.** The implementer found the radius diagnosis did not hold. The tech-artist review should confirm the outline on the verifier's captures.
- **`HlOutskirts.Make`.** It returns null materials when `HlPalette.Lit` is missing, so the cards would draw magenta. Skip the build instead.

## Round 2 (reviewer, 2026-11-21)

Diff `f13c83f7..181eb439`, art captures left out: c4200a54, e9de49b5, 1c76075d, look pass 6c86b305 (merged at 88f35968), 181eb439. Read only, no Unity. `npm test` passes on the tip.

**Verdict: ship with fixes** (round 2 of 3). Both round-1 must-fixes and the should-fix are closed. What is left is docs plus one missed raid-start path.

### Round 1 items
- **1 Photo static (closed).** `HlPhoto.ResetOnLoad` runs at `SubsystemRegistration`. `HlPhoto.Clear()` runs at the top of `HlRunner.Restart` (`HlRunner.cs:233`) and raises `Cleared`. The console's `photoHud/Loop/Feel` are static now, and `PhotoRestore` is subscribed with `-=` before `+=`, so it is never added twice. Tests cover the attribute, the reset, and that Clear raises the event only when photo mode was on. The fixture's SetUp and TearDown save and restore `HlPhoto.On`, so no static leaks between tests.
- **2 Beacon roof (closed).** `HardlightStrikeViewTests.cs:112` asserts at least one roof beacon on seed 4242.
- **3 Lip walk (closed).** `LipSeed` generates at `LipAlert` 2, the raid and the District use the same alert, and the Inconclusive is now an assert.
- **Gen strings (done).** `FoundryStructure.cs:523-564` sets `why` to `"-"` when no one is tracing. The value is still non-null, so the gate order and the single `Range` draw do not change.

### Sim / Gen / Net
The diff touches nothing in `Sim/` or `Net/`. Protocol stays 32 and no pin moved. `FoundryLandmarks.LipPlate` lives in Runtime (`DistrictView.Landmarks.cs`). It changes only which cells the landmark mesh replaces, and the sim keeps every voxel.

### Render pass (BeaconLatePass)
- **Holds.** It is enqueued from `beginCameraRendering` for Game cameras only. The `lateHooked` flag guards against a double add, and `Release` unhooks and clears `Items`; `Release` is reached from Bind, Clear and OnDestroy. Edit mode never hooks. It is not a renderer feature, so there is nothing to miss: with no URP renderer `?.` skips it, and with no intermediate texture it returns. There is no per-frame allocation. Event +3 comes after fog (+1) and field (+2) and before post. `DrawMesh` pass 0 is `PodBeacon`'s "Beacon" pass, with ZTest LEqual and no ZWrite against a read-only depth attachment. MSAA is off in both RP assets, so the colour and depth sample counts match. The pass uses no keyword and no compute, so it is fine on WebGL2.
- **Watch.** The pass binds `activeDepthTexture` as an attachment and also declares `UseTexture(cameraDepthTexture)`. If a URP path ever aliases the two (depth priming or a copy-depth mode change), RenderGraph will reject the pass. The Beacon pass does not sample the depth texture, so drop the `UseTexture` line (`BeaconLatePass.cs:42`) unless the shader needs it. Also confirm on a WebGL capture with `strike 4242`.
- If the shader falls back to `Sprites/Default`, pass 0 still draws.

### Look pass
Shader changes are `step` and `lerp` on existing uniforms, with no new keyword. Outskirts now has 3 submeshes and at most 12k triangles, matched by tests and by TDD s11. The camp ring and PadPaint hide in photo mode and come back after. The PadPaint is polled every `TickExtract`, so it also returns after `Clear`, and a test covers that.

### SignAtlas
No file in the diff touches `HardlightBuildingsLookTests.cs` or the sign atlas code, so the batch-only `SignAtlas_EntriesAreUpright` failure predates this branch.

### Must fix (implementer)
1. **TDD and BOARD are stale for 181eb439, c4200a54 and the PadPaint change.** `hardlight-tdd.md` s9 documents `ZoneFieldPass` and `HlLookFogPass` but not `BeaconLatePass`: add its event (`BeforeRenderingPostProcessing + HlFogRules.BeaconEvent` 3), why it exists, the depth handling, and that the renderer now carries only the ghost. Line 302's photo list should add the camp ring and the PadPaint ring, plus "a raid restart clears it (`HlPhoto.Clear`); reset on play start". BOARD has no round-2 implementer note.

### Should fix
2. **The co-op raid start does not clear photo mode.** `HlRunner.StartNetRaid` (`HlRunner.cs:396`) builds the raid without `HlPhoto.Clear()`, so a guest or host who typed `photo on` starts the net raid with the guides hidden. Add the same one-line clear and a test (or a comment saying why it is skipped).

### Watch
- `unity/Assets/TmpRec/` is untracked in the worktree. Keep it out of any commit.
