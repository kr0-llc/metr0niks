# Metro Lab Slice 2 review, round 1 (reviewer, 2026-11-07)

Slice: "Level picker: Hardlight, FrameMech sandbox, procedural city". Diff `68e4ecd..HEAD` on `metrolab` (f1c72b2, b85c053, 0030589). Read cold against BOARD.md "Metro Lab: plans" Slice 2 and the implementer's note, `design/prototypes/metrolab.md`, `metrolab-tdd.md` section 6, TDD-D32 and TDD-D33. No GDD rule is touched and none is ported, so there is no `tests/reference-sim` comparison. Unity was not run.

## What holds (checked)

- `git diff 68e4ecd..HEAD -- unity/Assets/Hardlight unity/Assets/Core unity/Assets/FrameMech` is empty. Nothing was deleted.
- Only `Levels/` and `Tests/PlayMode/Levels/` name Hardlight or Core. `metrolab-check.mjs` enforces this per asmdef, and Gen, Rendering and Runtime stay clean.
- No golden file was touched: `MetroGenTests` and `MetroSettingsTests` are not in the diff.
- `npm test` passes on `metrolab`: "metrolab layering ok: 8 assemblies, 45 scripts", and every other check passes.
- `FrameSandbox.prefab` uses only two asset GUIDs, `FrameMech/FmFloor.mat` and `FmBlock.mat`. Both are tracked in git and outside the gitignored `Frame_M_BW/`. It has no `m_Script`, and its 24 BoxColliders feed the sandbox ground ray.
- Holding the runner still works on the normal path. While `CameraFree` and `Paused` are set, `HlInput.Poll`, `Hud.Tick`, `Chase.Follow` and `Pacing` are skipped. The R restart in `HlRunner.Update` only fires when `State != Playing`, and Enter/Space only fire on `Hud.TitleShown`, so neither one reaches the host's R or Enter. `LoopMode` false means no `HlGame`, so there is no `HlMusic` and no save. Nothing in Hardlight's runtime touches `Time.timeScale`; only `Lab/LabPanel` does, and it is not loaded here. `HlRunner.OnDestroy` clears `Instance`. `InkLook`, `HlLook` and `HlCameraFx` unsubscribe from `beginCameraRendering` on disable or destroy. Hardlight's volume and the city's volume both sit under the level root. Each level sets fog and ambient itself: Linear, ExponentialSquared, off.
- The plan's change to the seed key (Hardlight's district is always `HlTune.Seed`, `HlRunner.cs:209`) is correct and documented. It is an open question for kr0, not a defect.

## Must-fix

1. **The hold breaks on Hardlight's dev console (`HardlightLevel.cs`, host `Update`).** `HlDev.SpawnHost` runs after every scene load, MetroLab included. Its backquote console now finds `HlRunner.Instance`. Its `restart` and `level N` commands (`DevConsole.cs:215-225`) call `HlRunner.Restart()`, which sets `Paused = false` (`HlRunner.cs:221`) and builds a new `Raid` with waves on. The raid then runs inside the lab: ticks advance and enemies drop. TDD section 6 flagged this under "To check while building", but the note does not report it. The only hold test (`HardlightLevel_Restart_HoldsStillAgain`) covers the level's own wrapper, which is the one safe path. **Do:** in `Levels/`, have the host call a per-frame guard on the Hardlight level. When `runner.Raid` is not the raid it held, or `!runner.Paused`, it re-runs `Hold()` and `Collect()`. **Test:** call `Runner.Restart()` directly (this is what the console does), wait 10 frames, then assert tick 0, `Paused`, `!WavesOn`, no enemies, and the HUD hidden.
2. **Assets leak on every swap (`MetroLevelHost.Run`, `FrameSandboxLevel`, `MetroLabRunner`).** Destroying the root removes GameObjects, not runtime assets:
   - Hardlight: `DistrictView` and `HlDressing` meshes (`new Mesh`, no `OnDestroy`) and the `InkVolumeFactory.CreateProfile()` VolumeProfile.
   - City: `MetroLabRunner.OnDestroy` only bumps `generation`. The chunk and skyline meshes, the `MetroOverlays` meshes and about 20 `inkMats` stay.
   - Sandbox: two `new Material` copies per build.

   Memory grows with each round trip. `ThreeSwaps_..._NoStrays` counts root GameObjects only, so it cannot see this. **Do:** after the root is destroyed and the frame has passed, add `yield return Resources.UnloadUnusedAssets();` in `Run()`. Also have `FrameSandboxLevel.Teardown` destroy its copies and `MetroLabRunner.OnDestroy` free its meshes and materials. **Test:** count `Resources.FindObjectsOfTypeAll<Mesh>()`, `<Material>()` and `<VolumeProfile>()` after Sandbox, Hardlight, Sandbox, City, Sandbox. They must equal the count after the first Sandbox.
3. **Two city runners can mesh at the same time (`MetroLabRunner.Stream`).** `MetroMesh.Build` notes that only one worker may call it: `GreedyMesher` shares `static readonly float[] c0..c3` (`Gen/Base/GreedyMesher.cs:26`). Before this slice there was only ever one runner. Now a destroyed runner's in-flight chunk keeps going while a new `CityLevel` runner starts its own `Task`. A City, Sandbox, City request inside one swap (the "latest wins" loop) rebuilds the city about 3 frames later, which is enough to overlap. The result is silently garbled quads or a chunk marked failed, which leaves a hole until the next Regenerate. **Do:** make the worker `Task` static in `MetroLabRunner`, so a new runner waits for the old one, or have `CityLevel.Build` wait until the previous worker is complete. **Test:** a static assertion that only one worker runs, or a City to City rebuild in one swap whose chunk triangle count matches a clean build.
4. **A failed build leaves its root alive (`MetroLevelHost.Run`, lines 69-81).** The old root is destroyed only `if (Current != null)`. When `Build` throws, `Current` is null, so the half-built root survives the next swap. Examples: a null `SandboxPrefab`, or a Hardlight change that breaks the wrapper, which TDD-D33 says can happen. A Hardlight build that threw after `Awake` leaves a live `HlRunner` with its own camera, listener and `Instance` next to the next level. **Do:** destroy `levelRoot` whenever it is non-null, and call `Teardown()` on the level that failed. **Test:** set `SandboxPrefab = null`, `Load(Sandbox)` (expect the logged error), then `Load(City)`. Assert one level root, one enabled camera and no `HlRunner`.
5. **One planned test is missing (`MetroLevelTests`).** The plan says the "prefab has 16 range boxes and 8 crates with the scene's transforms". Only the crates' transforms are compared; the 16 Range boxes, including the ramp, are only counted. **Do:** extend the text parse in `SceneCrates` to the children of `Range` and compare position, rotation and lossy scale.

## Nits

6. **Hardlight's own dev keys are live in its level** (no clash with the host's keys).
   - F8 (`HlFeel`) writes `PlayerPrefs` for Hardlight's real "Reduced effects" setting.
   - F11 (`HlLook`) flips the static `InkV2`, which outlives the Play session because domain reload is off.
   - F1 (`ActorViews`) flips the static `TripoKit`.
   - F9 toggles `Autopilot`; it is harmless while paused.

   List them in the keys table of `metrolab.md` so a press in the lab is not a surprise.
7. **Muting is global (`AudioListener.volume = 0`).** kr0 said "do not change how the hardlight level works", and the ambience beds are part of that level. Ask kr0, or make it a toggle in the F2 panel. `savedVolume` is read in `Awake`; with domain reload off, an earlier abnormal stop could leave it at 0.
8. **The landing shot may be mostly haze (fun risk).** `Shot(0)` stands about 600 m from the district's centre, and Hardlight's linear fog runs 160 to 680 m (`InkGrade`), roughly 85 % haze. The captures show the street shot, not the landing. The verifier should capture `Shot(0)` on Play. If it is washed out, bring the overview in.
9. **`HardlightLevel.Ground` assumes 1 voxel per metre** (`FloorToInt(p.x)` used as a cell index), while `Collect` divides by `VoxPerM`. Use `v` in both.
10. **OnGUI allocates on every call:** `new GUIStyle` in the host's `OnGUI`, the `Info` interpolation, and `foreach` over `IReadOnlyList` in `LevelOverlays.OnGUI`, which boxes the enumerator. Cache the style and use `for` with an index. `Update` itself is allocation-free.
11. **One test is a tautology.** `Picker_LoadsHardlightsLevelOnPlay` compares a constant with a constant. The PlayMode test already proves the behaviour; drop it.
12. **`metrolab-check.mjs` prefab rule.** "Every GUID has a .meta on disk" passes on a PC that has the FRAME pack installed (kr0's), so a re-bake that picked up a pack asset would pass the pre-push hook there. Use the allowlist the EditMode test uses (`FrameMech/FmFloor.mat`, `FmBlock.mat`), or skip gitignored folders.
13. **`FrameSandboxBake`.**
    - Missing scripts come back as nulls from `GetComponentsInChildren<MonoBehaviour>`; use `GameObjectUtility.RemoveMonoBehavioursWithMissingScript`.
    - If `FrameMechPrototype.unity` is already open, the `finally` closes it and its unsaved edits are lost. Check `scene.isLoaded` before opening.
14. **Docs.**
    - TDD section 2 says "Apart from `.Levels`, none references Core or Hardlight". `.Levels.PlayTests` does now.
    - The Tests and PlayTests rows still say "The three above".
    - The `.Levels` row lists `.Gen` twice without saying whose.
    - The TDD header still calls Slice 2 lines planned.
    - Section 6 "To check while building" still lists the dev console, keys and `HlFeel` as open; record the findings above.
    - The text of TDD-D33 says one assembly references Hardlight. The PlayMode test assembly is a second one, so the architect should add a note to the row.
15. **The previous level's bounds overlay stays up during a swap.** Its lines live under the host and are replaced only when the next level is Ready. Hide them in `Run()` on teardown.
16. **Uncommitted files in the worktree.** `metrolab` has changes under `feedback/synthetic/qa/runs/*` that are not part of this slice. Keep them out of the slice's commits.

## For the verifier, not the implementer

The plan's Verify steps that are still open:
- Key clashes pressed by hand: F9, F1, backquote, and also F8 and F11.
- Same-camera captures of the raid and of the level (tech-artist).
- Swap time against "about 3 s".
- A `Shot(0)` capture.

Must-fix: 1 (dev console restart unpauses the held raid), 2 (asset leaks per swap), 3 (concurrent city mesher workers), 4 (failed build leaves its root alive), 5 (range-box transforms test from the plan).
