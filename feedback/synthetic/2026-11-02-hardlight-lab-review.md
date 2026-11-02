# Review: Hardlight lab, step 1 (commit 4555fd2, `d44e114..lab`)

Reviewer, cold read. Read only: no Editor was run, so none of the tests below were executed by me. Findings newest-problem first.

## Boundaries: clean
`git diff --stat d44e114..lab` over `Hardlight/Sim`, `Hardlight/Runtime`, `Core/`, `Net/` is empty. All files are under `Hardlight/Lab/`, `Hardlight/Tests/Lab/`, `Scenes/HardlightLab.unity` and `feedback/human/lab/`. No Sim write, no `RulesProfile.Default` mutation (`With` deep-clones `Waves`, so the wave sliders are safe). `Raid(... rules)` already existed, so `Build` is a legitimate public path.

## Problems

1. **R restarts the raid with default rules, and typing "r" in the note box does too (rule/loss bug).**
   `HlRunner.Update` line 218: `!LoopMode && R pressed && Raid.State != Playing` calls plain `Restart()`. The lab runs with `LoopMode` off. After a win or death, R drops the lab's rules, waves toggle and level, with no Apply and no message, while `LabPanel` still says "(live)" and the old hash. Worse, while the note box is open and the raid has ended, every "r" kr0 types restarts the raid (the runner reads `Keyboard.current`, not IMGUI focus). Fix: `LabPanel` should own restart (hide or handle R itself, ideally after the lead adds `Restart(rules, waves)`), and at minimum detect `runner.Raid` changing identity without an Apply and re-run `Rebuild`. Add a play test: end the raid, press R, assert rules are still the lab's.

2. **`SaveNote` can hide the GUI for good.** `hideGui = true` is set before the screenshot and cleared only on the success path; there is no try/finally. If the PNG or note write throws (locked file, bad path), the panel, note box and hint all vanish until domain reload. Wrap in try/finally and show the error in `status`.

3. **Spawning is not there, and the panel never says so.** kr0 asked to "spawn enemies". Step 1 offers waves on/off, level jump and wave-table sliders only. The greyed list says "Needs lead's tune knob (step 2)", which is architect jargon, covers movement/weapon/enemy numbers, and says nothing about spawn/clear. kr0 cannot yet: change dash speed, jet, mech speed, minigun, heavy, drone or walker numbers; spawn a chosen enemy where he aims; clear enemies. Only the greyed rows hint at the first set. Fix: a visible "Not yet" block at the top of the Tune tab in plain words ("Spawn enemy at crosshair and Clear: waiting on the lead. Dash/jet/speed/gun sliders: read-only, same reason"), and the same one line in `feedback/human/lab/README.md`. This is the main gap against the ask: the requested movement tuning (Shift dash, Space jet) is exactly what is read-only. Only `DashCooldown`, heat and the AirDash flag are live.

4. **Double build cost and a wasted Raid on every Apply.** `LabRunnerLink.Rebuild` calls `r.Restart(null, level, null)`, which builds a full `Raid` (district generation) and then `DistrictView.Init` (remesh of every chunk), `Actors.Init`, `Net.Init`; it then builds a second `Raid` and repeats all three Inits. Cost is about 2x `BuildMs` per Apply/F5/Jump/preset load/Reset, and it blocks the main thread. `DistrictView.Init` destroys the old columns and pieces, so I found no mesh leak there. I did not read `Actors.Init` and `Net.Init` for how they clear old state; the play test only checks `Mechs.Count == 1`, so a leak of old enemy/orb views is not excluded. Also `runner.Log` (an `InputLog` built with default rules) and `pilot` (HlAutopilot) are left from the discarded raid: any replay or verify of a lab run would use the wrong rules, and the F9 autopilot is built for the old Raid instance. Fix: prefer the lead's `Restart(rules, waves)` (already asked in the file comment) and say so on BOARD; until then, show "Rebuilding..." since it stalls, and test `BuildMs` or object counts before/after 10 Applies.

5. **Reflection swap is fragile but guarded; one gap.** `"<Raid>k__BackingField"` depends on the compiler's auto-property name and on `Raid` staying an auto-property; `TheRunnerSwapFieldStillExists` catches a rename in EditMode, which is good. Gaps: (a) `Rebuild` re-points DistrictView, Actors and Net but not `pilot`, `Log`, `Hud` caches or anything else `Restart` sets from `Raid` in later changes; each new field in `Restart` silently desyncs. (b) On `!Available` the first `Restart` has already run with default rules and the panel still prints "Applied". Return a bool and set `status`. (c) It will break under IL2CPP stripping; fine for editor-only, but the lab asmdef is not marked editor-only, so a player build would include it. Say so on BOARD.

6. **Notes miss the animation context.** kr0 wants feedback on animations, but a note records only RulesProfile changes: not which rig, clip, clip time, speed, time scale or God state. A note written from the Animations tab ("landing is late") cannot be tied to a clip. Also the screenshot hides the panel, so the clip is not visible either. Add rig/clip/ClipTime/Speed/Turn/timeScale/God to `LabNote` and `Format` (and a test).

7. **Pending indicator ignores Level.** `RulesHash` covers sliders only, so changing Level with `+`/`-` shows "(live)" although nothing is applied until Jump. Waves toggle is live (written each frame to `raid.WavesOn`), which is also a Sim write from outside `Step`; it is in the sim hash (`h.B(WavesOn)`), harmless in the lab but note it for any future replay claim. God mode writes `Armor`/`MaxArmor` each frame the same way. `God` is not in the note or the hash.

8. **Input and cursor.** Good: the panel runs at execution order -100 and sets `runner.Paused` before the runner's Update, so `Input.Poll` is skipped and clicks do not fire the minigun. Problems: (a) Held keys (Shift, W) at the moment the panel opens are not cleared; check that `Input.Read` after unpause does not replay stale state. (b) Closing the panel locks the cursor even if the raid has ended (runner unlocked it for the end screen), so kr0 is stuck until R, which is problem 1. (c) F1 is Tripo toggle (documented in the comment; F3 chosen), F9 autopilot still works while typing; F5 while typing a note applies and rebuilds mid-note, and `noteText` survives but the raid is replaced. Cheap fix: ignore F5/F6 while `noteOpen`. (d) Esc: there is no `HlGame` in the lab, so Esc has no pause menu; in the Editor it frees the cursor and then `uiWas` no longer matches the cursor state. Add a help line.

9. **Apply from inside OnGUI.** Buttons call `Apply()` during the event pass, which replaces `runner.Raid`, destroys views and rebuilds mid-IMGUI (the local `raid` in `DrawTune` is stale for that frame; foreach over `presets` is fine). Usually survives, but a layout/repaint control-count mismatch is possible when `Anim.Despawn` changes the tab state in the same frame. Safer: set a `pendingApply` flag and run it in `Update`.

## Tests: what they prove and what they do not
Proves (if they pass): preset round trip, only-diff preset, unknown key skipped, slider reaches the built Raid and `Default` unchanged, default lab Raid equals the game's Raid after 120 ticks (good), waves off and level jump, notes format and append, swap field exists.
Does not prove:
- `Set` is never run on every knob: `EveryKnobStartsAtTheDefault...` only calls `Get`. A float boxed into an int field (the `IsInt` flag must match field type for `ComboMax`, `DroneCap`) would throw in the slider path. Add a test that sets every knob to Min and Max and builds a `Raid`, and steps it a few ticks.
- Wave sliders: Waves deep copy is not asserted (`Default.Waves` unchanged after a wave edit).
- `TheLabWritesNothingUnderSim` is a string grep for "namespace Hardlight.Sim" and a regex for `RulesProfile.Default.x =`; it does not prove the plan's "diff of `Hardlight/Sim` is empty". It would not catch `Default.Waves[0][0] = 1` (the regex needs `\w+\s*=`), nor an edited Sim file. The real proof is the diff above, which is not in a test or CI step. Rename the test or add a hash of `Hardlight/Sim`.
- PlayMode tests are not run by `npm test` (check the verifier runs them). `ApplyRebuilds...` runs only 30 frames; it does not cover the R path, Apply-after-death, or repeated Applies.
- No test for panel logic (fold, preset list, status) or for `SaveNote` (screenshot path, failure).

## Plan vs delivery
- Scene, menu, panel, presets, notes, anim viewer, god mode, slow-mo: present.
- Animation viewer is honest ("the rigs animate from state"), but clip lengths and numbers are hard-coded ("Dash (22 m/s)", ring 1 s, strike 0.4 s), so they go stale if the Sim changes. Nit.
- `INDEX.md` row for `feedback/human/lab/` (plan: Notes) is not in the diff.
- `feedback/human/lab/shots/` is not git-kept; the folder is created on first save (fine). Commit policy for shots (PNG size) is not stated.
- Hint line when the panel is closed lists F3/F2/F5/F6 but not Shift/Space or that the lab has no spawn; fine for a lab.

## Short list

**Blockers**
- R / typed "r" restarts with default rules and drops the lab's state (problem 1).
- `hideGui` stuck on a failed note save (problem 2).
- Panel does not tell kr0 that spawn/clear and the movement/weapon sliders are not available yet (problem 3). This is a clarity blocker for handing it to kr0, not a code bug.

**Should-fix**
- Double Raid/view build per Apply, stale `Log` and `pilot` (4); `Rebuild` returns failure to the panel (5b).
- Notes carry the anim context and God (6); Level shown as pending (7).
- Ignore F5/F6 while a note is open; reset held input on pause; cursor after raid end (8).
- Move Apply out of OnGUI (9).
- Tests: set every knob min/max and build; Waves clone; replace or rename the Sim-boundary test; confirm PlayMode tests run in the verifier's pass.
- `INDEX.md` row for `feedback/human/lab/`.

**Nits**
- Hard-coded numbers in clip names; jargon "lead's tune knob" in kr0-facing text.
- Lab asmdef not editor-only; `LabPaths.Root` breaks in a player build.
- `RulesHash` omits Level, Waves and God.
