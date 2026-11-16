# Review: Juggernaut event round 2, sim slice S (branch event2, tip 8edfd7c1)

Reviewer, cold read, round 1 of 3. Read-only: no Unity, no autopilot run. Against BOARD "Juggernaut event round 2: plan" and GDD-D116 to D120, D128 (D121, D122 are slice G and are correctly absent: `ZoneRadius` is still 45, `ZoneGrowTime` 9).
This worktree is not the main checkout, so the review ran as `git diff origin/main...HEAD` in `/home/kr0/Developer/Metr0niks-event2`.

## Verdict

CHANGES REQUESTED, small. The sim matches the accepted rows and I found no determinism break. Two things block a push: the unresolved `Playthrough(coop,3)` timeout, and the unchecked Linux `hash3600` pin.

## Rule check against the decisions (no mismatch found)

| Row | Built | Match |
| --- | --- | --- |
| D116 | `BossLandDelay` 8 s, spot fixed at the activation by `pickPointLanding`, stomp `BossStompDmg` 18 within `BossStompR` 9, `Charging` and the charge step wait for `BossLanded`, zone still grows from the activation | yes |
| D117 | `GrabTime` 0.9, `ThrowTell` 1.3, `HeldDmgMul` 2, `HeldHitMul` 1.9, any Heavy hit on the held drone calls `gripHeavy` (boss recovers `GripRecover` 0.8, throw cooldown restarts) | yes |
| D118 | `SniperLockAt` 0.5, `SniperHitR` 1.8, damage 20, 4 s unchanged | yes |
| D119 | tell 1.1, lock 0.35, ring 8 m ahead, 24 within 5 m, shockwave to 14 m at 30 m/s for 12 (grounded only), props within 6 m, core 2.5 s, first at 6 s, 10 s then 8 s from phase 2, pillar slam preferred | yes |
| D120 | cap 6, first group 3 s after the landing, refill at 2 or fewer, 20 s gap, trickle from the spent list inside the same cap, leftovers recalled with no pay, swarm (`Owner != 0`) outside the cap | yes |
| D128 | 3 bolts at -12.5, 0, +12.5 degrees from constant cos/sin, whole-number split with the first R mod 3 getting one more, a 0 bolt not spawned, 24 alive per boss | yes |

## Findings, newest problem first

1. **`Playthrough(coop,3)` (open issue). Most likely line: `HlRoster.cs:15-16` (`SniperLockAt` 0.5, `SniperHitR` 1.8), and the autopilot window that reads it at `HlAutopilot.cs:132` (`Wind > SniperLockAt + 0.1f`, now 0.6 s, was 0.45 s).**
   - Nothing else in the diff runs before the activation. The staging, cap, smash, recall, `Charging` and `TrickleFrom` code all sits behind `Phase == Boss`, `BossLandAt >= 0` or `activate()`. The new landing/smash avoidance block (`HlAutopilot.cs:161-168`) has `sr == 0` in Approach, so it is inert there. `updateWave` returns for `Phase == Approach` before the new branch. The `break` at `HlAutopilot.cs:131` only skips a dodge.
   - The sniper constants are the only round 2 change that reaches waves 1 to 4 and the Approach phase, and the implementer's own note says the same: the Tandem seed moved by tick 2487 and `Level3Pair` moved.
   - What the wider window does: a pilot 12 to 25 m from the terminal (inside `ApproachPull`, outside `InReach`, so not covered by the line 131 `break`) now dashes sideways on a sniper lock for a longer slice of each 4 s cycle. The dash is cleared only under 12 m (`HlAutopilot.cs:225`). With 2 pilots and several snipers on level 3, a pilot can be pushed out of reach every cycle. `ActivateT` is then restarted, but `ActivateHold` should still fire once on the first tick in reach. No event at all means no pilot ever stands in `InReach` with `Use` set: the pilots are stuck, dead or downed short of the terminal, not interrupted.
   - Not provable by reading. The `break` at line 131 was already tried and made no difference, so the cause is trajectory-level or an autopilot target problem (the goal is the point, `HlAutopilot.cs:84`, but scrap within 70 m overrides it at lines 85-90, and the 4 s no-progress skip is a no-op in Approach). A seed-specific snag at the podium is plausible and could pre-date round 2.
   - What to do (two runs, no sweep): run QA `Playthrough(coop,3)` once on origin/main to settle regression or not. If it is a regression, rerun on event2 with only `SniperLockAt = 0.35f` and `SniperHitR = 2.6f` put back. If it passes, the cause is the sniper numbers via the autopilot dash and the fix is in the autopilot, not the rule: skip the sniper dash whenever `Phase == Approach` and `cd < ApproachPull`, not only when `InReach`. Also log, at t = 600 s, each pilot's `Dead`, downed state, distance to terminal and `Y - ExtractY` in the failing run. That shows the stuck pilot directly.
   - Until then, QA coop 3 is red and `ATandemAndARevive` coverage rests on a seed found by one scan.

2. **Linux `hash3600` pin not checked.** The sniper numbers apply in every wave and every autopilot run, so the pin very likely moved (the note says "may move"). Re-record it with a cause line, or confirm it. Run the preflight; it was not run.

3. **No golden covers a wave 5 with a boss.** `Level3Pair` is 30 s, `Level1Solo` has no boss, `TandemRevivePair` ends at tick 11944 before wave 5. The new hash lines (`0xB1A`, `0x5CA`, `0x7F1`, `0x9AE`, and `SmashCd` in the boss block) are therefore not under any golden. The two-machine tests (`TwoCoopMachines_PickTheSameSpotAndTick`, `TwoCoopMachines_SprayTheSame`) help but do not pin a long run. Add one golden through activation, landing, the first smash and a cap refill (a dev-jump to Approach with scripted inputs, so it needs no autopilot sweep).

4. **Golden re-records.** Cause lines are present and correct for `Level3Pair` (sniper numbers, 30 s, no wave 5) and `TandemRevivePair` (sniper numbers moved who is hit; seed 36 to 57). Two notes. The Tandem golden now covers a different raid (level 3 seed 57), not the same raid re-hashed, which is acceptable but should be said on the BOARD row. The long `[Test]` comments added above the two tests still describe them as failing; they now pass, so trim them.

5. **Wave-5 queue can stay parked if the lander dies in its fall.** `wave5Release` returns forever when `ChargeBossId != 0` and `w5Anchor < 0` (anchor is set only by `wave5Landed` on touch-down, `RaidExtract.cs`). If the boss (or Elite in its slot) is killed or removed before landing, no later group is released. The charge itself still runs, because `startCharge` sets `TrickleFrom`, so the raid cannot stall; the remaining wave-5 minors simply never land. Low risk (a falling boss is probably untargetable, which I did not check); please confirm and add a one-line guard that sets the anchor if `ChargeBossId` is dead.

6. **Stall and loop check (no defect).** The cap cannot hold the wave for ever: `Minors5Full()` plus `TailT >= CloseInAfter` marks every living non-trickle, non-boss minor, and `stragglerRecall` closes them in. The charge trickle (which `Minors5Full` excludes from marking) only runs once `Queue.Count == 0`, so it cannot be the thing holding the queue. `w5Group` plus the 20 s gap guarantees a group when `room > 0`. The group release is bounded by `w5Left`, so a tick pack cannot overshoot 6. `DropTicks` loops to 100000 and returns 1, so it cannot hang. One small oddity: `TailT` is shared with the normal tail clock and zeroed whenever the cap is not full; harmless.

7. **Missing tests.** The autopilot's new landing/smash avoidance block (`HlAutopilot.cs:161-168`) has no test; add one (a boss in `Smash`, a pilot inside `SmashR + 3`, assert the move vector points away). `ChargeStart` now fires twice (B 1 at the landing, then at the death); a test that a listener counting charge starts sees the new B value is worth adding, since the HUD and audio views key on it. The smash heading and the dev-jump path are covered.

8. **Determinism (clean).** The new sim code uses no clock, no Unity types, no unordered iteration (all `List` loops by index or in insertion order; smash target ties break on lower `Idx`). Only one new trig call, `DetMath.Atan2` in `bossSmashTell` (`RaidBoss.cs`), and the spray uses constant cos/sin, with the half-step constants written as literals. The remaining `Math.Atan2`/`Sin`/`Cos` hits in `RaidBoss.cs` are the pinned pre-existing ones (lines 40, 58, 114-118, 148, 231, 289, 373, 382). `Raid.Step` stays pure: `Quakes` and the new fields are in the state hash only when set, so earlier hashes are unchanged except where the golden notes say. `Math.Round(w.Dmg)` in `updateQuakes` is banker's rounding on a float; damage values are whole today, so fine.

9. **Autopilot change.** `HlAutopilot.cs:131` is correct for its purpose (hold E through a lock and take the 20) but it is the wrong shape: a `break` placed inside the `foreach` before any condition reads like a loop guard. Move the condition above the `foreach` so the intent is clear. It does not explain finding 1 (the implementer tried it).

10. **Scope and docs.** No scope creep: the diff stays in Sim, tests, and the view-test and `HlSynth` length edits (a mechanical follow, noted on the BOARD). `EState.Smash = 10` is appended, not renumbered. The spec and TDD were updated (aa85bbf2). Not yet checked: that `hardlight-tdd.md` lists the Linux pin and the new golden once findings 2 and 3 land.

## Fun risks (for game-feel, not blocking)

- 8 s of waiting for the boss while the zone grows but does not charge, with groups only 3 s after the landing: the opening beat may be quiet. The trickle recall at the activation removes the approach drones, so the first 8 s can be empty. The staging row says the marker and sky fill it; that is a view job.
- The charge trickle running during the fight (D120) plus the zone growth to 100% inside about 9 s plus a held charge means a kiter still charges only after the boss lands; fine, but a pilot who ignores the boss now meets the trickle as well, which is the intent.

## Must-fix list (shortest)

1. Run `Playthrough(coop,3)` on origin/main; if it passes there, bisect by putting `SniperLockAt` 0.35 and `SniperHitR` 2.6 back; fix the autopilot dash (skip it in Approach within `ApproachPull`, not only when `InReach`).
2. Check or re-record the Linux `hash3600` pin with a cause line; run the preflight.
3. Add one golden through wave 5 (activation, landing, first smash, cap refill) so the new hash lines are pinned.
4. Guard `w5Anchor` for a boss that dies before touch-down (finding 5).
5. Add the autopilot smash/landing-avoidance test and the double `ChargeStart` test; trim the stale `[Test]` comments.
