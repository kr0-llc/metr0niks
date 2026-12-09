# Review: Sandbox redesign slices 1, 2, 3, 4, 6, 7 (reviewer, 2026-12-09)

Scope: `git diff f4e1c3c4..HEAD -- unity tools tests package.json` (commits be4c539e, 72cb01bb, cc787cd1, e98868f3, 13bab1ce, f53a67df, ce3e4b15, 339ec297) against `design/plans/2026-12-09-sandbox-redesign.md` and the playtest `feedback/synthetic/qa/2026-12-09-sandbox-eval.md`. The `tools/review/*` changes in the range belong to e49faa62 (Review Desk Backlog tab) and are not reviewed here. Read cold; nothing run in Unity. I ran `node tests/tune/apply-check.mjs`, `node tests/tuning/lab-presets-check.mjs`, `node tests/unity/scenes-check.mjs` (all pass) and a dry probe of `tools/tune/apply.mjs` over every knob symbol against the real `HlTune.cs` and `RulesProfile.cs` (every literal rewrites in place; the 8 expression defaults come back manual, as documented).

No GDD rule changes, no `Sim/` or `Net/` edits, no determinism risk: the Sandbox only sets Dev flags, `WavesOn`, `DevSplice`/`DevTeleport` (as before) and pushes knobs via `LabSession.PushLive`. The Review specimens are view-only `Enemy` stand-ins. Player-build safety: `Metr0niks.Sandbox` and `Hardlight.Lab` have no define constraint, so they compile into every player. Both `UnityEditor` uses in `SandboxApp.cs` are inside `#if UNITY_EDITOR`. No new static initialiser reads another partial or a Unity API: f53a67df made `SnapshotSwitches` and `Builtins` lazy, and `LabPaths.ScratchProfiles` and `SandboxApply.ApplyDir` are getters. Every hard-coded `SnapshotSwitches` name exists in `LookProfile.Get`, so `Capture` cannot throw. `Hardlight.Dev` ships only in Editor and dev builds (`UNITY_EDITOR || DEVELOPMENT_BUILD || HL_DEVCONSOLE`).

## Must-fix (one fix pass)

**M1. Review orbit: the "pointer over the panel" test uses raw pixels, but the panel is in scaled IMGUI units.** `unity/Assets/Sandbox/SandboxReview.cs:122`: `PointerOverUi = gx < 400f || gy < 74f || gy > Screen.height - 40f`. `LabUi.Begin` scales the GUI by `k = FontPx/14` (1.57 at 1080p, 3.1 at 4K). So at 1080p the left panel reaches 388 x 1.57 = 610 px, the top bar about 107 px and a two-line key strip about 82 px. Dragging the clip-time scrub, the Turn slider or the panel's scroll view between x = 400 and 610 px also orbits the camera, and the wheel also zooms it. That breaks the Review transport at every resolution. Fix: compute the bounds in units times `LabUi.Scale(Screen.height)`, and pass the panel rect and strip height in from `SandboxApp` instead of literals.

**M2. Review: a specimen placed while Review is inactive is orphaned.** `SandboxReview.cs:187-194` (`Choose`) and `:275`/`:281` (`DrawCompare`) call `Place()` straight from `Draw()`. `Frame(active: ...)` is false whenever the free camera is on (F4 freeze, or the Play tab's Free camera box), because `SandboxApp.cs:316` passes `!freeNow`. The tab still draws in that state. Picking a unit then spawns view objects, but `Frame` never sets `wasActive`, so `:96` never despawns them on leaving the tab. They stay in the world, and in F2 screenshots, until the raid restarts. The tab also says "No raid to stand on (restart the mission)", which is wrong. Fix: either `Place` only when active (and say "close the free camera first"), or have `Frame` despawn whenever `!active && a.Spawned`.

**M3. Free camera plus possess: two camera owners and a cursor fight.** `SandboxApp.cs:211` makes `SetFree` return early while possess is active, so the `LabFlyCam` the free camera enabled stays enabled. It is not blocked, because `fly.Blocked` (`:328`) ignores possess. Pressing P with the free camera on (F4 freeze makes it on) causes three conflicts:
- WASD drives the puppet and also flies the camera.
- `LabFlyCam.LateUpdate` and `LabPossess.LateUpdate` both write the camera, in undefined order.
- On RMB release, `LabFlyCam.SetLook(false)` (`LabFlyCam.cs` SetLook) unlocks the cursor that `LabPossess.Begin` locked. `LabPossess.ReadInput` then reads `locked == false`, so the puppet stops firing and looking.

Fix: disable `fly` (and set `freeNow = false`) when possess begins, or block `fly` while `possess.Active`.

**M4. The Tune > Profiles Note text field is unnamed, so Sandbox keys fire while you type in it.** `SandboxTune.cs:161` is `note = GUILayout.TextField(note)` with no `GUI.SetNextControlName`. `SandboxApp.cs:372` builds `TextFocused` only from the named fields (filter, `SandboxTune.NameField`, `SandboxLook.NameField`). While typing a note:
- "p" possesses through `LabPossess` (its `TextBlocked` is `TextFocused`).
- "." steps a frozen world.
- R after an end restarts.
- WASD flies the free camera.

Fix: name the field (for example `sb.tunenote`) and add it to the `TextFocused` check. Better: test the focused control against a prefix such as `sb.`.

**M5. Apply: `MechScale` is mapped to a plain literal rewrite, but in the source it drives other constants that the Sandbox never moved.** `SandboxApply.cs:40` maps the `HlMoveTune.MechScale` knob to `HlTune.MechScale`. `HlTune.cs:40-68,107,197` derives `MechRadius`, `MechHeight`, `ChestY`, `EyeHeight`, `OrbHitR`, `OrbHitHalfH`, `PileReach` and `Len` (and every Pack A number built on `Len`) from it.

In the Sandbox, the knob changes only what `HlMoveTune`'s `D()` properties derive. The `PileReach` field keeps its fixed default, and the `Len`-based constants outside `HlMoveTune` do not move. Applying the request changes all of them, so the game that lands is not the one kr0 tuned. The tool reports a single clean line edit.

Fix: put `MechScale` on the manual list with a note (`SourceOf`). Better, also have `tools/tune/apply.mjs` list the other declarations in the file whose expression names the rewritten symbol ("also moves: ..."), so the landing thread sees the ripple.

**M6. `tune profile` in the game console: the semantics differ from the Sandbox, and the co-op result is misreported.** `unity/Assets/Hardlight/Dev/DevConsole.cs:615-624` has three problems:
- (a) `ApplyProfile(..., run.Rules, run.Tune, ...)` layers the profile on whatever is already set. `tune profile A` then `tune profile B` plays A plus B, while the Sandbox's `LabSession.LoadProfile` resets to the defaults first. Start from the defaults (keep only the `bosses warden` switch if it is set).
- (b) `tune profile none` sets `run.Rules = null`, which also silently clears a `bosses warden` set earlier. Keep the Warden switch or say so.
- (c) The command is `NetPolicy.HostLobby`, but a hosted raid sends only `RaidSetup.WireRules(run.Rules)` (`Net/NetHost.cs:223`, `NetMsg.cs:52`: the Warden bit or nothing). Every `RulesProfile` key and wave cell in a profile is silently dropped in co-op, while the reply says "N numbers set". In a net lobby, report the rules keys as not carried, or refuse them.

**M7. The `mtune` help advertises `profile NAME|none`, which does not exist.** `DevConsole.cs:222` changed the usage to `[FIELD VALUE | reset | profile NAME|none]`, but `MTune` (`:540-551`) has no profile branch. `mtune profile x` answers "mtune: no field profile". Revert that line to `[FIELD VALUE | reset]`. It looks like a replace-all slip.

## Minor (fold into the next slice's plan)

1. `SandboxApp.cs:205`: the Playtest status says "Restart or the top bar goes back to Inspect", but Restart keeps Playtest (`Adopt` reads `playtest`). Reword it.
2. G1 is partly met. `SandboxStart.PanelOpen` is computed but `Adopt` (`SandboxApp.cs:175-196`) never applies it, so after Watch (F10) closes the panel, a restart keeps it closed, against "panel open on the tab you were on". The G1 test (`StartState_IsTheSameForEveryWorldAndMission`) asserts only the pure struct, not that `Adopt` applies it.
3. G7: the F2 context (`SandboxFeedback.cs:43`) carries `preset` and `playtest` but not the rules hash, and carries the look only inside the Review block. Add `rulesHash` (`session.RulesHash()`) and `look` (`LookProfile.Describe()`) to every report.
4. G5: "`npm test` checks requests" is not built. Nothing validates `tuning-runs/apply/*.json`; `checkRequest` exists and could run over the folder in `apply-check.mjs`.
5. G3: the Review "Shot" button (plan section (d)) is not built. The planned tests "Hold/Step exact for exact clips" and "review context JSON shape" are missing (`Review_TimeTextAndSpeeds` says "checked by hand").
6. Spawn: the plan's count up to 24 and one-click aim pick are not built (`SandboxApp.cs:548` still caps at 12; the aim flow is still pick, close, F3).
7. Names with spaces:
   - `LabSession.SafeName` keeps spaces (the test expects `2026-12-09-My Tune.json`).
   - `SandboxApply.DryCommand` (`SandboxApply.cs:92`) prints the path unquoted, so the copy-pasted command breaks.
   - The console's `tune profile NAME` (`DevConsole.cs:619`) splits on spaces, so a profile named "feel one" can never be loaded in the game.

   Use the Look tab's `SafeName` (spaces become dashes) for tuning profiles and requests too, and quote the path.
8. `DevConsole.ApplyProfile` (`:598-608`) sets any public int or float `RulesProfile` field by reflection (economy too: `MaxBank`, `PriceScale`, `NetUpgrade2`), with no range check. Sandbox saves are clamped, but legacy or hand-edited files are not. Limit it to the knob keys, or clamp. A profile whose values equal the defaults still clones `Rules` and marks the campaign dev.
9. The Review's Juggernaut specimen probably takes `BossView.Live` (`BossView.cs:341-342`): its `OnEnable` sets `Live`, and its `OnDisable` nulls it. If a real Juggernaut is alive (Live mode, a Spawn-tab boss), the HUD boss panel (`HlHud.cs:851`), the chase camera boss widening and `JuggernautV5WeakFx` lose the real boss after you look at a specimen. Verify in play; if confirmed, keep `Live` off for Lab views.
10. `SandboxReview.Choose` (`:187-192`) while Live leaves the live unit alive (now frozen). Clear it, as `BackToSpecimen` does.
11. F4 while the Review orbit holds the camera: the status says "the camera is free", but the orbit keeps it (`SandboxApp.cs:242`, `:317`).
12. The look is not part of `SandboxSetup`. A round trip through a tool scene builds a new `HlLook`, which reloads the Settings look (`Runtime/Feel/HlLook.cs:438`), so a Sandbox look pick is lost. Save `LookProfile.Capture()` in the setup, or say so on the Tools tab.
13. `LookProfile.Apply` (`LookProfile.Snapshot.cs:82`) does not clamp `WetHolo` and `WetRim`.
14. Per-event cost in IMGUI:
    - `SandboxLook.DrawProfiles` reads PlayerPrefs (`SlotSet`) for each slot on every OnGUI event.
    - `Draw` calls `Describe()` on every event.
    - `SandboxTune.DrawApply` rebuilds `Changes()` (reflection per knob) on every event.

    Cache these per frame.
15. In `SandboxTune.cs:188`, a failed Compare read sets `compareWith` to null through the `out` parameter, which silently closes an open compare.
16. `tools/tune/apply.mjs:96-98` accepts any file inside the repo. Whitelist `HlTune.cs`, `RulesProfile.cs` (and `Parts.cs` later), so a hand-edited request cannot rewrite `Sim/Raid.cs`. The new values carry slider noise (for example `9.123457f`); consider rounding to 3 significant digits in the Sandbox before writing.
17. Weak tests:
    - `tests/tuning/lab-presets-check.mjs:71-77` greps the C# for the strings `ScratchProfiles` and `IsFeedbackPath` (true for `Export` alone).
    - `SaveGoesUnderPersistentDataPath_..._AndLogsNoSweepRow` cannot fail today, because `SaveProfile` has no sweep code.
    - `Apply_EveryKnobMapsToAFieldOrIsManual` checks only that the symbol ends with the key, not that it exists in the source. A node check that runs `apply.mjs --dry` over a request with every knob would pin that.
18. The fly camera's wheel changes its speed while you scroll the left panel with the free camera on (`LabFlyCam.LateUpdate` ignores the pointer position).

## Goals vs what was built (slices in scope)

- **G1:** met in data. Panel and camera reset are partial (minors 2 and 11).
- **G2:** met for maps and missions. The look survives a map switch but not a scene round trip (minor 12).
- **G3:** met apart from the Shot button and two tests (minor 5). The orbit hand-off has M1 and M2.
- **G4:** slice 4 part met. Ship list and data file are slice 5, not built.
- **G5:** met apart from the `npm test` request check (minor 4). Apply has M5.
- **G7:** Playtest toggle met. F2 context incomplete (minor 3).
- **G8:** holds. `scenes-check` passes, and no Sandbox file defines a number the sim reads.

## Verdict

Mergeable after the one fix pass for M1 to M7, all small and local. Then a hands-on play check of the Review orbit, the free camera and possess hand-offs, and the Note field, since none of this IMGUI has run in Unity yet.

## Fix pass (implementer, 2026-12-09)

Nothing run in Unity (none here); the node checks pass. Per item:

- **M1:** `SandboxReview.OverUi(gx, gy, screenH, k, panelRight, topBottom, stripH)` is a pure static in IMGUI units times `LabUi.Scale(Screen.height)`. `Frame` takes the panel right edge (396, or 0 when the panel is hidden), the top bar bottom (74) and the key strip height, which `SandboxApp.DrawMain` records (`uiStripH`). Test `ReviewOrbit_PointerBoundsAreInScaledUnits_...`.
- **M2:** `Place` only stands a specimen when the last `Frame` was active (else the status says "Close the free camera first"), and `Frame` despawns whenever `!active && a.Spawned`. The tab text no longer claims "No raid" when only the free camera is on.
- **M3:** possess begin turns the fly camera off (`freeNow = false`, `fly.enabled = false`, in `SetFree`'s possess branch, which runs every frame), and `fly.Blocked` includes `possess.Active`.
- **M4:** the Note field is `sb.tunenote` (`SandboxTune.NoteField`). `SandboxApp.IsSandboxField` tests the `sb.` prefix; the filter and both name fields already use it. Test added.
- **M5:** `MechScale` is manual in `SandboxApply.SourceOf` with a note. `tools/tune/apply.mjs` has `alsoMoves` and prints "also moves: ..." (also on the result as `also`). Checked in `tests/tune/apply-check.mjs`.
- **M6:** `tune profile` starts from `DevConsole.ProfileBase` (defaults, keeping only the Warden switch), `none` keeps the Warden switch and says so, and in a net lobby the rules keys are ignored and reported as not carried (only tune numbers are counted). Test `TuneProfile_StartsFromTheDefaults_...` in `DevConsoleTests`.
- **M7:** `mtune` usage is `[FIELD VALUE | reset]` again.
- **Minors:** 2 (`Adopt` applies `PanelOpen`); 1 (Playtest status reworded); 6 (spawn count max 24); 7 (`LabSession.SafeName` turns spaces to dashes, so profiles, requests and `tune profile feel one` agree; `DryCommand` quotes the path; the console joins the words after `profile`).
- **Not touched:** minors 3, 4, 5, 8 to 18.
