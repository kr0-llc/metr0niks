# Metro Lab Slice 1 review, round 1 of 3

Nov 7, 2026 · reviewer, for the implementer · Slice 1 "Metro Lab out of Legacy", `git diff -M 3cf2dc9..82ee33d` (c2c9046, ffabf4d, c84cbea, c7784f7, 82ee33d) against the plan on `BOARD.md` ("Metro Lab: plans", Slice 1), TDD-D32 and `design/prototypes/metrolab.md` / `metrolab-tdd.md`. No GDD rule is touched and nothing is ported from `sim.js`, so there is no rule comparison. Unity was not run: the Unity totals below are the implementer's.

## What I checked and found sound

- **GUIDs.** All 40 `.meta` files under `Legacy/MetroLab` and the scene's `.meta` keep their GUIDs at the new paths. Nothing named Metro under `Assets/Legacy` remains.
- **Scene.** Only one line changed (`InkVolume` repointed). Every GUID in `MetroLab.unity` resolves: `MetroLabRunner`, `MetroCamera`, the new `InkVolume.asset`, URP camera data, and built-ins.
- **InkVolume.** Byte-identical to `Legacy/InkPoc/InkRender/InkVolume.asset`. It references only URP scripts (`VolumeProfile`, Bloom, Tonemapping, Vignette, ColorAdjustments, SplitToning), so it has no Legacy script.
- **Gen/Base.** The seven copies match the Legacy originals (`CityLab/Gen` x5, `RaidLab/Gen` `Ink`, `RaidGen`) except for the namespace, and `RaidGen` drops `using Metr0niks.CityLab`, which the shared namespace now makes unnecessary. Line endings ignored: the index is LF for both. New `.meta` GUIDs are unique in `Assets/`.
- **No Legacy left.** No asmdef or `.cs` in `MetroLab/` names `CityLab`, `RaidLab`, `InkPoc` or `METR0NIKS_LEGACY`. The only remaining "Legacy" is the preset name, which TDD section 9 retires later.
- **Goldens.** The test files changed only their `using` lines, so the golden literals are untouched.
- **Builds.** `EditorBuildSettings` lists only `HardlightRaid`. There is no `Resources` folder, and all five asmdefs set `autoReferenced: false`. Nothing outside the lab references a lab assembly.
- **`npm test`.** Passes on `metrolab` ("metrolab layering ok: 5 assemblies, 35 scripts").

## Findings, newest problem first

1. **nit, BOARD wording (c7784f7, acb5e67).** These lines are now stale or wrong:
   - Slice 1 heading: "TDD-D32 (Proposed; narrows D27)".
   - Implementer note: "TDD-D32 row left Proposed". The row in `decisions/tdd-decisions.md` is Accepted.
   - Metro Lab row and the Slice 2 text: "Slice 2 waits on TDD-D33" and "TDD-D33 (Proposed)". D33 is Accepted (3cf2dc9).
   - Metro Lab claims row: still lists `unity/Assets/Legacy/MetroLab/**`.

   Fix: the verifier updates these when closing the slice.
2. **nit, TDD claims the diff made false (c84cbea, `metrolab-tdd.md`).**
   - Section 1 says "TDD-D33 (Proposed)"; D33 is Accepted.
   - Section 2 says "No assembly has a define constraint", but `.Tests` and `.PlayTests` carry `UNITY_INCLUDE_TESTS`. Reword to "No runtime assembly has a define constraint; the test assemblies have only `UNITY_INCLUDE_TESTS`".
   - `design/city-planning.md` line 3 still says "Code moves from `unity/Assets/Legacy/MetroLab/`". That file is not in the implementer's claims, so it goes to the architect or city-planner.
3. **nit, scope (c84cbea).** "docs, skill and Legacy tooling follow the move" also adds the architect's Slice 2 design: `metrolab-tdd.md` section 6 "Levels" with `IMetroLevel`, host, sandbox bake, the D33 assembly, and the Slice 2 test row; `metrolab.md` rewritten around the level picker; the INDEX row for the picker. The files are claimed, but the commit says the docs only follow the move. Next time, commit architect text separately so a revert of Slice 1 does not take Slice 2's design with it. No action now.
4. **nit, skill recipe (c84cbea).** The `metr0niks-unity` row gives only the EditMode filter. Add the PlayMode run (`--mode PlayMode --filter Metr0niks.MetroLab`). Note also that the verifier's default `--filter Metr0niks` now runs the 431 Metro Lab cases on every slice, a time cost worth one line in the skill.
5. **must-fix, the regression guard is narrower than the TDD says (ffabf4d, `tests/metrolab/metrolab-check.mjs` line 26).** The check fails only on the exact string `METR0NIKS_LEGACY`. kr0's bug was "a define constraint gates the lab, so nothing compiles and the scene has no scripts", and any other define causes it just as well. I proved this in a scratch copy:
   - `"defineConstraints": ["METR0NIKS_METROLAB"]` on `Runtime.asmdef`: the check passes (exit 0).
   - `METR0NIKS_LEGACY`: the check fails (exit 1).

   TDD section 10 promises "no define constraint". Fix: `.Gen`, `.Rendering` and `.Runtime` must have an empty `defineConstraints`, and `.Tests` and `.PlayTests` exactly `["UNITY_INCLUDE_TESTS"]`. Also fail if a runtime asmdef's `includePlatforms` is non-empty, unless TDD section 11's fallback is adopted. In the same scratch run, setting `includePlatforms: ["Editor"]` on Runtime passed silently.
6. **nit, the scene check does not prove references resolve (ffabf4d, same file, lines 41-50).** It rejects only GUIDs found under `Legacy/`. If `MetroLabRunner.cs.meta` is lost or regenerated, the scene loses its runner, which is the "not starting" symptom again, and the check still passes (proved in scratch by deleting that `.meta`). Suggest: every non-built-in `guid:` in `MetroLab.unity` and `InkVolume.asset` must resolve to a `.meta` under `Assets/` or a known package GUID. A list of the five expected GUIDs is enough. The EditMode `Scene_HasNoMissingScripts` covers this inside Unity, but `npm test` is the guard that runs on every push.
7. **nit, the Unity tests cannot catch a return of the define (ffabf4d).** If the define came back, `.Tests` and `.PlayTests` would lose their references and either fail to compile or vanish from the run. A filtered run then shows compile errors or 0 cases, not a red test. The only in-Unity signal is the count. Fix: the verifier records 431 EditMode and 1 PlayMode as the expected counts in the BOARD note and treats any drop as a failure. Item 5 is the real guard.
8. **nit, test hygiene (ffabf4d, `MetroLabSceneTests.cs`).**
   - `Runner_HasItsInkVolume` throws a NullReference if the runner is missing, instead of failing with a message. Assert `Runner()` is not null first.
   - `OneTimeTearDown` closes the scene even if the user already had `MetroLab.unity` open, because `OpenScene` returns the open scene. Close only if this test opened it.
9. **nit, PlayMode test (ffabf4d, `MetroLabStartPlayTests.cs`).**
   - In a player test build, the `#else yield break` branch leads to `Assert.IsNotNull(runner)` failing. Mark the fixture Editor-only, for example with `[UnityPlatform(RuntimePlatform.WindowsEditor, ...)]`, or ignore it outside the Editor.
   - It has no teardown, so the city's worker tasks keep running into the next PlayMode fixture until the scene is replaced.
   - The 20 s real-time wait depends on the Editor ticking. The implementer notes that the unfocused Editor does not tick without `runInBackground`. Unproven in a batch or unfocused run.
10. **nit, hand-typed GUID (c2c9046, `Rendering/InkVolume.asset.meta`).** `7c3e5a9b1d2f4086a1b0e9d4c5f6a7b8` has the pattern of a typed value, not a Unity-generated one. It is unique in `Assets/` today and Unity accepts it, but the next copy should let Unity mint the GUID, or use a random one.
11. **must-fix before Done, unproven Hardlight build cost (plan step 8; TDD-D32 "stays out of Hardlight builds").**
    - `.Gen`, `.Rendering` and `.Runtime` have `includePlatforms: []`, so they compile for every player. `autoReferenced: false` does not keep them out of a build; only stripping can.
    - `HardlightBuild.cs` sets Medium stripping, which should drop unreferenced assemblies, but nobody has built yet.
    - `npm run test:legacy` was not run in full.

    Fix: the verifier runs both on kr0's PC (a Hardlight build before and after, with size and a list of `Managed/` or IL2CPP inputs showing no `Metr0niks.MetroLab*`), or applies TDD section 11's Editor-only fallback.

## Not this slice

- The worktree has three untracked `.meta` files for Netsight code (`Core/Campaign/NetsightRules.cs.meta`, `Core/Tests/NetsightUpgradeTests.cs.meta`, `Hardlight/Tests/HardlightNetsightUpgradeTests.cs.meta`). Unity generated them locally, so the GUIDs will differ per machine. The Netsight thread should commit them.
- 18 `feedback/synthetic/qa/runs/*.json` files are modified, uncommitted and outside the slice.
- The opening shot is a 760 m skyline view with 0 live chunks until the camera descends. That behaviour is old, but it can read as "not started". The capture `art/metro-lab/slice1-start.png` shows a running street after `Shot(4)`. kr0 may want the street as the opening shot; that is a spec question, not a fix for this slice.

## Unproven (needs Unity on kr0's PC)

The EditMode count of 431/431 and PlayMode 1/1; Hardlight 742 passed and 12 skipped; Core 141/141; 0 console errors in Play; the define-on compile. All are the implementer's numbers. The Hardlight build check and the full `npm run test:legacy` were not run.

## Must-fix

1. `tests/metrolab/metrolab-check.mjs`: fail on any define constraint on `.Gen`, `.Rendering` and `.Runtime`; tests allow only `UNITY_INCLUDE_TESTS`. Also fail on a non-empty runtime `includePlatforms` unless the fallback is chosen (item 5).
2. Plan step 8 before Done: a Hardlight build before and after, with size and no `Metr0niks.MetroLab*` assembly in it, plus the full `npm run test:legacy` (item 11).
