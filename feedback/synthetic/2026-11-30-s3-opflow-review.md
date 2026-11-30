# S3 review: the Undercity op is Liberation, ?, Uplink (GDD-D210), plus GF-3's report stamp

Reviewer, 2026-11-30. Branch `s3-opflow`, `git diff 66c9dcdc6 s3-opflow` (5 commits, 45 files). Read cold against BOARD.md (origin/main) "Liberation, Uplink split and the simple objective HUD (2026-11-29): plan" slice S3, its "Plan reviews folded" and "Open for kr0" lines, GDD-D208 and GDD-D210 (with kr0's correction: op 1's ? stop is the normal random draw), S1 review minors 1 and 2 (`feedback/synthetic/2026-11-29-s1-liberation-review.md`), and GF-3 of `feedback/synthetic/game-feel/2026-11-30-crackdown-build.md`. Code read only; Unity not run (one round, kr0 2026-11-23).

**Verdict: one must-fix. The rest is minor (next slice's plan) or a question for kr0.**

## What matches the plan

- `Ops.cs`: `StepKind.Liberation = 5` appended and built; op 1 route `Liberation, Unknown, Uplink`; `Ops.FirstLight` stays 1. The stop is `Stops.TypeAt`'s normal draw (no op 1 special case; `UndercityOpTests.TheStop_IsTheNormalRandomDraw` sees every type). Matches kr0's correction.
- `Campaign.LoseOp` restarts op 1's Uplink at its step (`Ops.LossRestartStep`), with full armour, a new run, a fresh meter, and paid steps kept. Every other loss restarts at step 0. `OpProgress.Validate` still holds (checkpoint 0 is at most step 2, and the Liberation is paid).
- Save 14 clears any op in progress and op 1's paid bits unless op 1 is taken. Code 19 has the same format and refuses 10 to 18. Old saves and codes migrate or are refused without a crash, and `ResolveInterrupted` on a cleared op is a no-op.
- `OpFlow.SpecFor` builds `RaidSpec.Liberation(alert)` for a Liberation step. `OpName(1)` returns the district. `MissionTitle` gives First Light only for op 1 step 0. The splash op line, job line, pause `KindOf` and `NextRaidStamp` are wired.
- Co-op: `RoomOp` and `CheckRoomStamp` take step 0 Liberation and step 2 Uplink, and refuse op 1 step 0 as an Uplink. `JoinRoomOp` joins only at step 0. `CreditNode`'s EX-4 paid-steps check covers a guest who skipped the Liberation. Protocol 110 is bumped. NetHost has no kind range to widen, so the plan's `NetHost.cs` line needed no edit.
- S1 minor 1 is closed: both callers pass the reset (`HlGame.BankCrackdown` and `OpFlow.RoomEnd`), with tests through the real end paths, and the `<param>` doc is in place. S1 minor 2 is closed: the Liberation draws no twist, tested.
- Determinism: nothing under `Sim/` changed. `LossRestartStep` is integer table logic. The stamp is views only.
- utest claim: the KillWave, Wave4Lull and QAFix red classes and the NetCore `Frames_*` reds only build `new Raid(...)` directly; none goes through the op flow or a campaign. With no `Sim/` change on this branch, a red there cannot come from S3. Attributing them to S2's tree in a shared run folder is credible. The verifier should still see them green on this branch's own tree before landing.

## Must-fix

### M1. A lost op 1 Uplink raid's report states the old rule, and its test was moved off op 1

`Runtime/Ui/ReportScreen.cs` `OpDestroyedLines` (line 440). After a lost op 1 Uplink raid, the step index is now 2, so the report reads:

- "OP LOST · BACK TO STEP 3 UPLINK RAID"
- "LOST: … mission scrap, the op's route (wave n), its Crackdown TIER n"

This slice's rule (GDD-D210, GF-3 default) is different: the op is not lost and the route is kept (First Light stays paid; the pilot retries the Uplink raid). The report is the one screen that explains a loss to the pilot, and here it tells a new player they lost their progress.

`HardlightReportReceiptTests.AnOpUplinkDeath_KeepsTheWaveInTheLostLine` was moved from op 1 to op 2 instead of covering the new case. As a result, nothing tests the line for this slice's own rule.

What to do (implementer):
- When `Ops.LossRestartStep(op, step) > 0`, make the lost and reached lines say what happened: the mission is lost, not the op or its route. For example, "UPLINK LOST · BACK TO STEP 3 UPLINK RAID", with lost = mission scrap, the crate item and the Crackdown, and no "the op's route".
- Keep the wording to plain player words. The builder's open item on the exact words stays with kr0.
- Add a test with `OpStamp { OpId = 1, Step = 2, Kind = Uplink }` and step 2. Keep the moved op 2 test as well.

## Minor (into the next slice's plan)

1. **The CRACKDOWN RESET stamp can claim a reset that did not happen** (`ReportScreen.OpenCrack`, line 252). It reads `r.CrackdownResets` (the raid's fact), not whether this pilot's meter took it. Two cases are affected:
   - A co-op guest whose own op is not the room's (for example a guest on op 2 in a host's First Light) sees "CRACKDOWN RESET · TIER n -> 0", but `EndCrack` returned false and that guest's meter is unchanged.
   - A pilot who was down at a team extract does have the meter reset, but sees no stamp.

   Fix: gate the stamp on `BankCrackdown`'s result (keep a bool of whether a meter was set or reset), not on `died`. The +N line has the same pre-existing gap and can share the fix.
2. **No refit and no Dao after a lost first boss** (fun risk; question for kr0). `Campaign.CanRefit` allows refits only at step 0. A new pilot who loses the Juggernaut on op 1's Uplink now goes back to the map at step 2. They cannot spend the Liberation bounty on a refit or upgrade before the retry unless they leave the op and replay First Light. Before this slice, a lost First Light was step 0 and could refit.

   The comment at `Campaign.cs:100` ("the garage is the only screen a pilot who died in First Light can reach, so it must still refit") no longer describes the case that matters. Ask kr0 whether a lost op 1 Uplink should allow a refit (this would extend GF-3's default). Either way, update the comment.
3. **Op 1's only stop can be the Defector** (question for kr0). The S3 fun criterion says "the stop always offers repair", and D210's Why column and the plan's GDD fold line still say "repair-only first stop". With kr0's random draw (`StopsTests` checks for a repairer only on two-stop ops), roughly a third of runs reach the Juggernaut with no repair, and a first stop with Stolen plans. kr0's correction wins. Steps:
   - architect: drop the stale fun criterion and the "repair-only first stop" words from the BOARD fold line.
   - gdd-keeper: drop them from D210's Why column at fold time.
   - game-feel build mode: watch the Defector-first case.
4. **Vault debut contradiction.** GDD-D210 says "Vaults debut in the Uplink raid". GDD-D208 (5) and S1 open the band-2 vault in a Liberation, and the plan's GDD fold says "sealed in Liberation". With First Light now a Liberation at alert 1, `VaultFx`'s First Light nudge (alert 1, after wave 1's clear) fires in the Liberation, so the vault debuts there. This is the builder's "alert-1 nudges now firing" open item. Questions for kr0: which rule holds, and should the alert-1 nudges (vault in `VaultFx`, relays in `RelayFx`) key on op 1's step rather than on alert 1?
5. **Loss as a free reroll on op 1's Uplink** (exploit-hunter, build mode). Dropping in, seeing the draw and quitting counts as a loss. It restarts at the Uplink step with full armour, a fresh meter and a new attempt, so the contract, condition and twist redraw without replaying the Liberation. The quit costs nothing, since no mission scrap has been banked yet. It also beats the carried armour from the Liberation. Op 1 had the same reroll before (it was one step), but the armour refill past a carried state is new.
6. **Missing tests:**
   - A code 19 round trip with op 1 at step 1 (the stop, with a `StopDone` bit) and at step 2.
   - `LossRestartStep` on an op 1 Sweep (a lost Sweep Uplink restarts at step 2 and still validates).
   - The reset stamp's gate from minor 1.
7. **GF-3 is only partly built.** The report stamp is built. "Say it at LIBERATED" and "drain the bar at the extract" are not. Hand both to the juicer or S4 (game-feel re-check after S3).
8. **Splash art package** (builder's open item). The underpass package still letters "OP 1 · FIRST LIGHT · UPLINK RAID". The test now pins the code's literal and notes the mismatch. Hand it to the art-director for the next art round.
9. **Small items:**
   - `OpFlow.Name`: the GDD-D153 (11) comment moved onto the Liberation line (`// GDD-D208   // GDD-D153 (11): …`). Put it back on the Unknown case.
   - `OpFlow.RoomEnd` resets on `s.Kind == Liberation` rather than on the host's recorded LIBERATED. This is correct today, because a Liberation extracts only LIBERATED, but it is worth a one-line note in case a future Liberation extract path opens early.

## Open questions for kr0 (after the one round)

- The report wording for a lost op 1 Uplink raid (once M1 is fixed, the exact words).
- A refit or Dao visit after a lost op 1 Uplink (minor 2).
- Whether a Defector can be op 1's only stop (minor 3; kr0 said random, so this asks kr0 to confirm with the no-repair case in view).
- Whether vaults debut in First Light or the Uplink raid, and whether alert-1 nudges key on the step (minor 4).
- Protocol 110 collides with S2's: the second to land renumbers, and the pin lines in 6 test files move with it.
