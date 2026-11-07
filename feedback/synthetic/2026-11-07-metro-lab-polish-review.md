# Metro Lab "Picker polish" review (reviewer, 2026-11-07)

Diff `8be066e..HEAD` on `metrolab`: cac1fe2 (code), ced01af (tests), cca983d (board note, spec, TDD and captures). Read against `feedback/synthetic/game-feel/2026-11-07-metro-lab-slice2-build.md` (GF-1 to GF-7), my round 2 nits A to H, and the implementer's note under Slice 2 on BOARD.md. No GDD rule is touched. Unity was not run.

## What holds (checked)

- **Untouched areas.** `git diff 8be066e..HEAD` on `Assets/Hardlight`, `Assets/Core`, `Assets/FrameMech`, `MetroGenTests.cs` and `MetroSettingsTests.cs` is empty.
- **`npm test`** exits 0.
- **Marker logic (GF-1, 6, 7).**
  - The per-frame `UpdateMarker` is gone. M calls `DropMarker`: the camera ray's ground hit, or else the ground 40 m ahead found by a downward ray from 500 m. If neither hits, the marker hides and `MarkerOn` stays set.
  - Shift+M calls `HideMarker`.
  - On teardown, `Run()` hides the marker. When the next level is ready, it is placed again if `MarkerOn` is set. A failed build leaves it hidden, and the next ready level places it again.
  - All three `Ground` paths accept the 500 m downward ray. The Hardlight one walks down from above the grid, which is 97 m tall.
  - The ring is a `LineRenderer` laid flat. It shows from above in `polish-sandbox.png`, so it is not culled.
  - `MeasureHeight` now counts mesh renderers only, so the ring's width does not change the 6.5 m test.
  - The new PlayMode test covers dropping, staying put while flying, moving on a second M, surviving City and Hardlight swaps, and staying hidden after Shift+M.
- **Loading card frame wait (GF-4).** `for (w < 6 && CardFrames == cardAtStart) yield return null` is bounded, so it cannot deadlock:
  - Headless: `OnGUI` never repaints, so the loop ends after 6 frames.
  - Editor window out of focus: the player loop stops, so the coroutine pauses with it and nothing spins.

  `CardFrames` counts only `Repaint` events while `Busy`.
- **`MetroLabRunner` owned meshes (nit F).** Every mesh the runner makes goes through `Spawn`: chunks, skyline tiles and per-chunk sky. Each is added to `owned` there. Every Destroy site now calls `Free`, and `OnDestroy` destroys only `owned`.
- **Round 2 nits.**
  - A: reflection test that `worker` is static, and the race test renamed as a smoke test.
  - B: the console test also sets `Held = false`.
  - D: a failed build shows "Failed to load X".
  - E: `needUnload` makes the next swap unload assets after a failed build.
  - G: "ambience beds and cues" wording in BOARD, spec and TDD.
  - All of these are done. C is half done (nit 1).
- **GF-3 and GF-5.** The overview at (L/2, 170, 0) reads in `polish-overview.png`; the pale east half is the podium. Each level names its shots in `IMetroLevel.Keys`, shown in the footer, and a test covers all three levels.

## Must-fix

None.

## Nits

1. **`IMetroLevel.cs`: nit C is still half done.** The `Panel()` line now carries its comment twice: `// IMGUI inside the F2 area, ...` followed by the same text again. Delete the duplicate.
2. **`LoadingCard_IsRenderedBefore_TheBuild` will fail headless.** It asserts `CardFramesAtBuild >= 1`, but a `-batchmode` run never sends `Repaint`, so the count stays 0. It passed only because it ran in an Editor with a Game view. The host code is correct; only the test is tied to having a display. When `Application.isBatchMode` is true, call `Assert.Ignore`, or assert `CardFramesAtBuild >= 1 || waited 6 frames`.
3. **`OnGUI` still allocates on every event** (at least Layout and Repaint each frame).
   - `MetroLevelHost.OnGUI` builds the `head` string and `"Shots: " + lv.Keys + ...` by concatenation each call, plus `"Loading " + Names[w]` while busy. Build these strings in `Update` when `info` refreshes, or on swap.
   - `MetroLabRunner.OnGUI` still makes a `new GUIStyle` per call. That line was edited in this slice; cache the style.
4. **Street-light meshes now rely on the asset unload.** The old `OnDestroy` freed every child `MeshFilter`'s mesh, including `MetroStreetLights`' `poolMesh` and `headMesh`. The owned set does not include them, and `MetroStreetLights` has no `OnDestroy`. The host's `UnloadUnusedAssets` still frees them, so the leak test passes. A city run on its own (the scene without the host) would leak them on every Regenerate. Fix: add an `OnDestroy` to `MetroStreetLights`.
5. **GF-1's fallback clamp was not done.** At eye level a ray that grazes the ground still lands the marker about 200 m away, which is the case game-feel measured. It now stays put, so you can fly to it, but the report asked to clamp the fallback to 15 to 60 m. Clamp the hit distance, or say why not.
6. **GF-2's look-state line is not done.** It would show Hardlight's ink v2, Tripo and reduced-effects state in the footer. The note leaves it with kr0, alongside the F1, F8, F9 and F11 keys. It should be listed under Open questions so it does not fall through.
7. **Shift+M versus Shift for speed.** Shift is also the fly camera's x4 speed, so a hide while flying fast also speeds you up for that frame. This is harmless; noting it for the keys table only.

Must-fix: none.
