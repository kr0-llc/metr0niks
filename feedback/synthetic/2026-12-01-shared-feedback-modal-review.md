# Review: one shared feedback modal for every scene (2026-12-01)

Reviewer, one round. Branch `claude/project-thread-ou8wnq`, `git diff origin/main...HEAD` (2558cfa6 plus the merge df31268e), read cold against the BOARD plan "One shared feedback modal for every scene", `design/prototypes/hardlight.md`, `hardlight-tdd.md`, `sailout.md`, and main's `BugReportPanel.cs`. No Unity here: compile and Unity tests were not run. `npm test` passes on the branch.

Verdict: the shared assembly is clean and well tested in isolation, and the F2 behaviour from 5d5e03e9/44631647 is kept: F2 on any keyboard, on every screen, a focused text field never blocks it, the stuck-hotkey heal. The intake, outbox and Firestore port match main byte for byte apart from the namespace and `LastIndexOf`, which is a good fix. Two Hardlight regressions come from dropping `game.SettingsOpen = true`. Main's F2 path set it, and several Hardlight systems still use it as their "a modal owns the keys" gate. Fix those before this lands.

## Must-fix

1. **Co-op: the modal no longer holds the mute when the room resumes.** `unity/Assets/Hardlight/Runtime/HlGame.cs:603`: `if (e.CloseMenu && !SettingsOpen) { ... SetLocalPause(false); }`. On main, the F2 path set `SettingsOpen = true`, so a partner's resume (or the room countdown) left my mech muted while I typed. The comment above `RoomEdges` still says so ("unless Settings or the feedback form is open"). Now `SettingsOpen` is false under the modal. A resume calls `SetLocalPause(false)`: `InputMuted` goes false and the cursor locks (`Cursor.lockState = Locked`) while the card is still up. Typing the note (W/A/S/D, Space, Shift) then drives the mech in a live co-op raid, and a click on the card can fire. Fix: guard with `&& !Metr0niks.Feedback.FeedbackModal.IsOpen`, or better, a single `HlGame.KeysTaken => SettingsOpen || FeedbackModal.OwnsKeys`, and use it here. Add an EditMode test: room Paused to Resuming with the modal open keeps `IsPaused`/`InputMuted`. The decision can sit in `CoopPauseRules.OnRoom` so it stays testable without a scene.

2. **Garage and Collection read keys typed into the note.** `Ui/GarageScreen.cs:1356` (`... || game.SettingsOpen) return;`) and `Ui/CollectionScreen.cs:514` (`!game.SettingsOpen`) gate on `SettingsOpen` only. On main, F2 opened Settings, so these returned. Now, typing a note in the garage switches tabs (Q, E, 1, 2, 3), steps slots and parts (A, D, W, S), and Enter runs `action.onClick` (BUY · n / FIT: `BuyAndFit` spends scrap). In the Collection, Q, E and R switch tabs. Fix: gate both on the same `KeysTaken` (or `FeedbackModal.OwnsKeys`). Add a test that a garage key or Enter does nothing while `FeedbackModal.IsOpen`. The EditMode route is `FeedbackModal.Ensure().Open(null)`, the same seam the feedback tests use.

3. **No tests for Hardlight's pause/resume hooks.** `Runtime/Diag/HardlightFeedback.cs:53-70` (`Opened`/`Closed`) replaces `BugReportPanel.FromHotkey`/`WatchHotkey`, the riskiest part of the port, and nothing pins it. The plan says "pause and resume as BugReportPanel did". Add EditMode tests in `Hardlight/Tests`:
   - solo live raid: the modal opens, `IsPaused` turns true, and closing resumes;
   - an already-paused raid (opened from the pause menu or Settings > Report a bug) stays paused after close;
   - an ended raid is not paused;
   - co-op: close goes through `EndFormPause` only for its own pause.

   Also test `HardlightFeedback.Level()`/`Context()` (raid and non-raid shape), which replace the deleted `FeedbackPost_CarriesTheServersFields`.

## Minor

4. **Other direct key readers ignore the modal.** These read the keyboard directly and do not check the modal. They are not new, since main's Settings form had the same gaps, but they belong under the same gate as item 2:
   - `Ui/CityMapScreen.cs:836-837`: Enter and the digits deploy or pick steps.
   - `Ui/Transmission.cs:126-127`: Esc, Enter and Space skip or advance. The Esc that closes the modal also skips a transmission, because Transmission ignores `OwnsKeys`.
   - `Ui/DropSplash.cs:256`: any key drops in.
   - `HlHud.cs:1436`: H hides the tips.
   - `NetsightView.cs:190`: L folds the legend.
   - `Lab/ShowroomApp.cs:280` and MetroLab F2 (`MetroLevelHost.cs:167`, `MetroControlsPanel.cs:38`): F2 is double-handled if a `FeedbackModal` survives into those scenes (it is `DontDestroyOnLoad`).

5. **A late result can close the wrong card.** `FeedbackModal.Poll` (`FeedbackModal.cs:248-249`) closes "the card" with `p.Card && IsOpen`. If the player cancels while "Sending..." and opens a new card, the old post's result closes the new card and drops its note, or on the web stamps "Not sent" on it. Fix: give each card an open id, keep it in `Pending`, and close only when it matches.

6. **A lost static reset.** Main's `FeedbackHotkey.ResetStatics` also did `HlWeb.Surface = null`, and it is gone. With domain reload off, if `LabFeedback.OnDestroy` does not run (the Editor stops mid-scene), `Surface` stays "lab". `HlWeb.Enabled` then turns on with the Firestore default URL, and the next Hardlight Play in the Editor sends telemetry. Fix: a `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` reset in `HlWeb` (Surface, Override). `FeedbackIntake` (`Sink`, `QueuesOverride`, `baseUrl`) and `HardlightFeedback.pausedByUs` have no reset either.

7. **Lab `?` after one use.** `Lab/LabFeedback.cs:24`: `textFocus: () => GUIUtility.keyboardControl != 0`. After the card closes, `keyboardControl` can still hold the note's id, so `?` stays blocked in the Lab until something else takes focus. Check the Lab's own control names, or clear `GUIUtility.keyboardControl` in `Close()`.

8. **Registration is one-shot.** `HardlightFeedback.Register` runs once (`DiagHost.Ensure` from `HlGame.LoadSettings`). If a lab scene registers and then unloads (`FeedbackSource.Reset`), Hardlight never re-registers. Its reports then go out as game "unity" with no pause hooks. Low risk today, since labs are standalone scenes. Note it in the README, or re-register on `SceneManager.activeSceneChanged`.

9. **Context-only report data is easy to miss.** Main's raid fields (`inRaid`, `level`, `raidSeed`, `districtSeed`, `tick`, `mech`) moved under `context`. `feedback-pull.mjs` renders them only in the Context block, so the old `- Tick:`, `- Seeds:` and `- Mech:` lines read n/a for new Hardlight reports, and `Box` is always none. Either map `context.tick/raidSeed/districtSeed/mech` into those lines when present, or drop the dead lines for modal reports. The desk's triage prompt (`tools/desk/triage.mjs:32`) passes surface, build, level and box, but not game, scene or kind. That is the desk owner's file: send it to "Run the Review Desk" through the coordinator, do not edit it here.

10. **Deleted tests not ported.**
    - `FeedbackPost_LabSurface` (the Lab context shape) now lives only in the Lab PlayMode test. Add an EditMode check of `LabFeedback.Json` (`preset`, `changed`, `spawned`, mech) so tier 2 `--changed` catches it.
    - The Esc/Tab `OwnsKeys` gates in `HlGame` (lines 408, 438, 440) have no test.
    - The rest are fine: the dropped tests for removed features (ShotBoxView, the Report page layout, the zip and saved-path checks, the Sent hold) are reasonable deletions, and the others were ported into `Feedback/Tests`.

11. **The engine-free core could join the sim tier.** `FeedbackReport`, `FeedbackJson`, the `FeedbackFirestore` builders and `FeedbackHotkey`'s pure guards are engine-free, but their tests sit in the Unity-only `Feedback/Tests` assembly with Texture2D tests. Splitting the pure ones into a file the sim tier can build (tier 1) keeps the cheapest tier honest. Optional.

12. **Stale docs.**
    - `design/prototypes/hardlight-tdd.md:507` still names test `FeedbackPost_LabSurface` and says "The form is plain IMGUI" with `BugReportPanel` wording. Update it to the modal.
    - `tools/web/README.md` line 96 lists "tick, box" as report fields; say they are old-report fields.

13. **Small layout and API nits.**
    - `FeedbackStyle.Begin` floors the scale at 0.5, so on a canvas under 540 px tall the 1040 x 800 card overflows, as in the old web bug. Clamp to `min(H/1080, W/1100)`.
    - `new GUIStyle(...)` allocates on every OnGUI in `Card` (lines 318, 355).
    - `FindObjectsSortMode` (`FeedbackModal.cs:187`) is deprecated in Unity 6.x. It is a warning, not an error, and is used elsewhere in tests too.

14. **SailOut and FoundryLab reports now leave the machine.** Both now post a guest id (`hl.web.uid`, created in PlayerPrefs) plus device text to the public Firestore intake. They were local-only before ("Nothing leaves the machine"). That is the plan and kr0's ask, and `sailout.md` says so. Mention it to kr0 in the hand-back so it is a known change, not a surprise.

15. **Hard-coded thread ids in `feedback/routes.json`.** They go stale silently when a thread resolves; `route()` falls back only when no game matches. Consider a `--check` that flags routes to resolved threads (the gap agent's `--check-claims` style). Not blocking.

## Checked and fine

- **Esc between the modal and HlGame.** `OwnsKeys` includes `closedFrame`, so the Esc that closes the card opens nothing in HlGame, whichever `Update` runs first. The raid Esc-like fallback still only opens.
- **Esc in SailOut.** `SoInput.Feedback` blocks SoMenu and SoConsole, and `Closed` calls `UseEsc`.
- **Cursor.** `Opened` frees it. `Closed` locks it only in a running, unpaused raid with Settings shut. The menus re-free it every frame (`MenuInput`).
- **WebGL.** `FeedbackIntake.Sink = HlWeb.Sink` on WebGL, and the URL resolves to `/api/feedback` relative, as `HlWeb.Url` did. `intake.js` and `account.js` still catch and shrink it, and there is no outbox on the web.
- **Desktop.** The outbox host and `FeedbackHttpSink` are identical to main's DesktopSink. `FitShot` uses `LastIndexOf`, so a context with its own "shot" key cannot be hit.
- **Tags.** Every report carries surface = game, plus `source {game, scene, build, level, platform}`, `kind`, `marked`, `includeShot` and `context`. A throwing hook is dropped, not fatal (tested).
- **Routing.** The `routes.json` shape matches `tools/desk/feedback.mjs` on main (29142fcb), and `route()`/`pending()` are tested, including that the real file names every game.
- **Asmdefs.** Every asmdef that references `Hardlight.Web` also references `Metr0niks.Feedback`, which `IWebSink : IFeedbackSink` needs. The layering check is updated. No scene or prefab references the deleted `BugReportPanel` or `ShotBoxView` GUIDs, and the new .meta GUIDs are unique.
- **Scope.** It stays inside the plan's claims. The desk part (plan item 4) already landed on main through the desk owner, so this branch correctly leaves `tools/desk` and `page.html` alone.
