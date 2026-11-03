# Hardlight lab step 2 review (reviewer, 2026-11-02)

Scope: `git diff origin/main..lab` (80e2f27 on 9db2b0b), 11 files, +375/-31. Plan: BOARD.md "Hardlight lab: plan". Step 1 review: `2026-11-02-hardlight-lab-review.md`.

Verdict: the panel really does let kr0 tune dash and jet and spawn enemies. No rule mismatch, no determinism risk, nothing under `Sim/`, `Runtime/`, `Core/` or `Net/` touched (the stat lists only `Lab/`, `Tests/Lab/`, `feedback/human/lab/README.md`). Batchmode EditMode run of `Hardlight.LabTests`: 30 passed, 0 failed, 0 inconclusive, 0 skipped.

## Trace: slider to sim

Dash speed slider: `LabPanel.DrawKnob` (HorizontalSlider) -> `LabSession.Set(k, v)` (clamped to Min/Max) -> `Knob.Set` -> `HlMoveTune.DashSpeed` on `Session.Move` (reflection `FieldInfo.SetValue`) -> F5/Apply -> `LabRunnerLink.Rebuild` -> `LabSession.Build` -> `new Raid(..., Rules.With(), Move.With())` (own copy, test proves it) -> `Raid.Move` -> `moveMech` line 235 (`Move.DashSpeed`, `DashTime`, `DashHeat`) and line 243-245 (`JetVy/JetTime/JetCooldown/JetPush/JetHeat`), gravity via `MoveBody(..., p.JetT > 0 ? Move.JetGravity : Move.Gravity)`. Verified. `DashCooldown` is a RulesProfile knob, read through `p.Stats.DashCooldown` (Loadout.Derive(Rules)), also reaches the sim. MechSpeed: Build now passes `null`, so `Raid` takes `Move.MechSpeed`; default is unchanged (test compares StateHash with a plain `new Raid`).

Spawn: Spawn button/F7 -> `DoSpawn` -> `LabSpawner.Spawn(runner.Raid)` -> `Standable` -> `Raid.SpawnAt` -> `dropIn` (same path as a wave, reads `Move.DroneHp/WalkerHp`). Clear/F4 -> `Raid.ClearEnemies`. Verified; `runner.Raid` is read at call time, so it follows the rebuilt raid.

Every `HlMoveTune` field is read by the sim somewhere (grep of `Move.<field>`), and a test enforces one slider per field. Fields only read by the sim; none is dead.

## Findings, newest problem first

1. **Overheat spam at HeatLockout 0 (Raid.addHeat).** `HeatLockout` min is 0 and `addHeat` fires `Overheat` plus `Stats.Overheats++` whenever `Heat >= 100 && Over <= 0`. With lockout 0, `Over` is set to 0, so every later `addHeat` at heat 100 (each minigun shot from `GunHeat`, `addHeat` in `fireMinigun`) emits another Overheat event and counts another overheat, and views/audio react each time. Not a crash or soft-lock, but it will look like a bug to kr0 and pollutes the stats. Fix: raise `HeatLockout` min to the smallest value that makes a lockout (for example 0.1), or have the implementer confirm the spam is acceptable and say so in the panel note.
2. **Clear and spawn interact with waves, unlabelled.** `updateWave` advances when `alive == 0` and the queue is empty, so F4 mid-wave skips the wave with no kills (and `Marked`/stats/scrap are skipped). Spawning with waves on raises `alive` and delays the wave. Neither is a soft-lock (waves-off is the cleaner mode for a spawn test). Also: a lab-spawned Elite becomes `CarrierId` if none exists yet (Raid.cs:513), and `ClearEnemies` leaves `CarrierId` pointing at a dead id, so the salvage crate never drops for that raid (RaidItems.cs:258). Fix: say so on the Spawn tab ("with waves on, Clear ends the wave; turn waves off for a sandbox"), no code change needed. Consider a "waves off" hint button.
3. **Tuning needs F5, which restarts the raid.** Correct and the top note says so, but kr0 asked to "play with movement ... tune": every dash change costs a restart and loses enemies and position. It is the right limit for a determinism-safe lab (sim state is built once), just record it as a fun risk: kr0 will want a "keep position" or live-edit on dash/jet later. Not a blocker.
4. **Spawn tab text says "They appear once the game runs (the sim is paused while this panel is open)".** Views render while paused (`HlRunner.Update` calls `Actors.Render` regardless), so the enemy shows up at once but hangs in its drop animation until the panel closes (`Dropping` advances only with sim ticks). Reword: "They appear at once but only drop and move when the panel is closed."
5. **Ranges, edges.** I read each T(...) range against its use in the sim. No division by a slider value that can reach zero (`MechAccelTime` min 0.05, `GunRate` min 1, `DashTime` min 0.1, `JetTime` min 0.1, `WaveStagger` min 0.1). `JetGravity` 0 with `JetTime` 2 and `JetVy` 60 climbs about 120 m; `MoveBody` handles ceilings (`Blocked` stops vy) and the test steps it. `GunRate` 40 fires at most once per tick (`Cool = max(Cool,-dt)+1/rate`), no loop. `DashSpeed` 60 x `DashTime` 1.5 is a 90 m move, `MoveBody` already sub-steps in 0.5 m. `DashHeat`/`JetHeat`/`GunHeat` large values only cause overheat (see 1). `WaveStagger` 0.1 with 12-of-each waves is a lot of enemies but bounded by `DroneCap`. No crash or soft-lock found, but see 6 on how thinly that is tested.
6. **Edge test is weaker than its name.** `EveryMoveKnobAtMinAndMaxBuildsARaidThatSteps` steps 120 ticks (2 s), one knob at a time, with no enemies in the raid, so `DroneHp/Speed/FireEvery/ShotDmg/ShotSpeed` and `WalkerHp/Speed/Dmg/ChargeSpeed` at their limits are never exercised in `updateBot`; and no combined extreme is tried (GunRate 40 + GunHeat 15 + HeatLockout 0, JetGravity 0 + JetTime 2). It does prove "builds, steps, value arrives". Fix: spawn a drone and a walker next to the mech (waves off) before the loop and step ~300 ticks; add one all-max and one all-min session run.
7. **Dash and jet tests are real.** `TheDashSliderChangesDashDistance` and `TheJetSliderChangesPeakHeight` build a Raid from a `LabSession`, press `PilotInput.Dash` / `Jet` on tick 1 (so `pressed` edge fires), step the sim 60/90 ticks and assert distance and peak height strictly ordered across 3 slider values. Not pretend. Small risk: the dash test runs East and compares total distance, so a wall at the insertion could flatten fast/normal; it passed here. `normal=20` in the jet test is the default, fine.
8. **Spawn placement logic.** Sound. `Standable`: inside map border, `FloorAt` below `H-2`, `Blocked` false at radius and height (elite size included), nav node within 3 m of the floor and alive. Ahead mode: spreads over 90 degrees, 12 attempts, jitter and distance steps, can only skip, never loop forever; AimPoint ring likewise. Tests assert standable, in 30-80 m, kind/elite counts, drone never elite, no spawn after the raid ends. The AimPoint test can go Inconclusive silently (it did not here). It does not check that two spawns do not overlap each other (separation is the sim's `Separate()` job; fine).
9. **Key clashes: none.** Taken elsewhere: F1 (`ActorViews`), F8 (`HlFeel` reduced effects), F9 (`HlRunner` autopilot), Esc/Shift/Space/Enter/F/1/2/Tab/WASD (`HlInput`), R (restart after the end), Enter/Space on the title card. The lab uses F2, F3, F4, F5, F6, F7. F7/F4/F5/F6 are ignored while the note box is open, so typing is safe. Not guarded: Space/Enter while the Spawn tab is open do nothing because the runner is paused. Fine.
10. **Spawn/Clear while paused.** Both call the sim directly, not through a step, so they work while the panel pauses the runner. `Spawn` returns 0 unless `State == Playing`, and the status line says why. Counts reset on `Apply` and in the note. Good.
11. **"Not yet" wording.** The `LabPanel` Tune-tab banner and the README "What you can change" were rewritten and are now right. Remaining: README still has a heading "## Not yet", which now lists only the true leftovers (fixed numbers, replay, R restart), so it is accurate; and the panel text "Fixed numbers (not exposed yet, read-only)" is accurate (the `ReadOnly` list in `LabKnobs` matches the `HlTune` constants not in `HlMoveTune`). `LabRunnerLink`'s header comment still asks the lead for `Restart(..., rules, waves)`, which is still true. Nothing wrong found.
12. **Determinism / rules.** No float, order or clock changes to ported rules; `Move.Hash` is only mixed in for non-default tunes, and a default session still matches `new Raid(HlTune.Seed).StateHash()` (test). Lab spawns are admitted as non-replayable in code comments, panel and notes. Good. No `tests/reference-sim/sim.js` number is touched.
13. **Notes.** The note now carries spawned counts, preset, hash and the changed-sliders list (including move knobs, `Changed()` uses both). Format test exists. The note does not say whether the tune was applied (slider changed but F5 not pressed): `Key()` vs `appliedKey` exists in the panel, but the note text does not show "pending, not applied". Nit.

## Housekeeping

- The worktree shows `unity/ProjectSettings/ProjectAuditorSettings.asset` and `ProjectSettings.asset` as modified after my batchmode run (Unity rewrote them). Do not commit those; `git checkout` them before the verifier's commit.
- PlayMode test `ATuneAndASpawnReachTheLiveRaidAndItsViews` was not run by me (EditMode only). It is the right test for the views, so the verifier should run it.
- A hard-coded `Is.EqualTo(22f)` for `HlTune.DashSpeed` in two tests will break on any retune of the default; use `HlTune.DashSpeed`.

## Blockers
None.

## Should-fix
1. HeatLockout 0 overheat spam (finding 1).
2. Make the edge test spawn enemies and run combined extremes (finding 6).
3. Spawn tab and README: say that Clear can end a wave, spawned elites take the crate carrier, and the drop waits for the panel to close (findings 2, 4).

## Nits
- Note should say "tune pending, not applied" (13).
- Hard-coded 22f in tests (housekeeping).
- AimPoint test Inconclusive path could be made deterministic by teleporting the aim.
- Unity-rewritten ProjectSettings files must not be committed.
