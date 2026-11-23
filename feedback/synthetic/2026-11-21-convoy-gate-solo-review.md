# Review: Convoy furnace gate solo tuning (GDD-D169 tuning, R1), 2026-11-21

Reviewer, round 1. Branch `claude/foundry-convoy-gate-tune`, tip `106e4d76`, against main `ce95f893` (protocol 32). Read against the BOARD plan "Convoy furnace gate solo tuning plan" and its re-plan, GDD-D132 (stop tunables) and GDD-D169 (Proposed). This change ports no reference-sim rule (the Convoy has no counterpart in `tests/reference-sim/sim.js`), so there was no T comparison to make. `npm test` passes (exit 0). No Unity run.

**Verdict: pass with fixes.** The Sim change is small, solo only, deterministic and off for co-op. Two items in the docs and harness should be fixed before this lands (1, 2). The rest are notes for kr0 and game-feel.

## Should fix before landing

1. **The QA pilot change alters other probes without a note** (`Tests/QA/QaOpPilot.cs` `TruckThreat` and the truck-first goal). `QaOpPilot` drives every `QaOpProbe` Convoy run, so the playtester's op 2 Convoy sweeps (`tuning-runs/2026-11-21-op2-fixes.md` and later reruns) now use a pilot that drops its objective whenever a walker or Bulwark is within `TruckR` + 6 m of the truck. Older Convoy rows cannot be compared with new ones. The implementer note on BOARD says those sweeps were not rerun, but nothing in `tuning-runs/README.md`, the op2-fixes record or the `QaOpProbe` header says so. Fix: add one line to `tuning-runs/README.md`, and a comment at the head of `QaOpProbe`, saying that Convoy rows from `106e4d76` on use the truck-first pilot and that `PT_NOTRUCKFIRST=1` gives the old one. Also tag the jsonl rows with the pilot (the `build` suffix `+truckfirst` does this only by convention).
2. **The R1 justification and the shipped default need one line on BOARD or GDD-D169.** After Step A, R0 already meets two of the three bars: staged solo ace 38/40 (bar 30) and kiter 24/40 (bar 24). Only natural solo ace needs R1: 58% at R0 against 65% at R1, which is 26/40, exactly the bar with no seed to spare. The staged ace is also above the plan's 92% ceiling (37/40) at both R0 and R1, and that ceiling's stated action (step `SoloTruckArmor` back) cannot apply because R2 is off. Fix: state on BOARD that R1 ships on the natural-ace bar alone, that the ceiling was knowingly passed, and why (R1 does not move the ace). kr0's "about 3 of 4" now reads as 95% for a skilled solo pilot at the gate.

## Checked, fine

- **Solo detection** (`RaidConvoyStops.placeGarrison`, `Mechs.Count == 1`). `Mechs` gets entries only in the `Raid` constructor (`Sim/Raid.cs:225`), and no Sim code removes them. A partner who drops mid-raid leaves their mech in the list, so the count, and therefore the solo values, cannot flip mid-raid or differ between peers. The test matches the existing `SoloGarrisonScale` check on the next line.
- **Co-op is identical.** In `Coop_MatchesTheOldValuesTickForTick`, a duo at the gate runs 900 ticks under the old and new values, comparing truck armour, enemy count and every event field each tick. In the jsonl, all 320 duo seed groups (both builds, staged and natural) are equal across rungs on success, ticks, truck armour out and the damage split. I recomputed this.
- **R3 off has no effect.** The call is guarded by `Tune.SoloGateRespEnd > 0f`, and the default is 0.
- **Numbers in Sim.** One float field is copied into the existing `Garrison.Mul` float, so `ResponseEvery / 0.5` is exactly 30 and `Round(4 * 0.5)` is 2. `Mul` was already hashed (`RaidGarrison.cs:146`). There is no clock, Unity call, new trig or new iteration, and the detmath ban check passes.
- **Protocol 33.** Two wire fields change `MissionTune.WireCount` and `WireHash`, and a solo Convoy replay from build 32 would play differently, so the bump is justified. All six pin lines are updated (Flag, Salvage, TuneData, UnknownStop, NetCore x2), along with `hardlight-tdd.md` s7.
- **No golden moved.** `FoundryConvoyPair` is a duo. The default tune is detected by value (`IsDefault` against the new `Default`), so a default raid's hash keeps out the tune.
- **The sweep matches the jsonl.** It has 1,920 rows (1,280 `088024da+wip`, 640 `b7b5c69b+truckfirst`). I recounted every cell of all four tables in the `.md`, staged and natural, and each one matches (for example truckfirst staged R1 solo kiter 33/40, natural R1 solo ace 26/40, natural R0 solo ace 17/39 in the first sweep).
- **Docs.** GDD-D169 is still Proposed, and `design/gdd.md` is untouched, which is right for tunables under D132. The new paragraph in `hardlight.md` and the TDD Convoy and protocol lines match the code. INDEX and the README rows are added.

## Notes (not blocking)

3. **Fun risk: co-op fairness.** Staged duo kiter is 17/40 (42%) against solo kiter 33/40 (82%), and natural duo kiter is 0%. The gate is now clearly easier per pilot for a solo kiter than for a pair. This is not a lever leak, since duo is unchanged, but "co-op fair" should go to game-feel and kr0 as a question.
4. **Scope: R1 applies to every solo Convoy stop garrison** (stops 1, 2 and 8 are tested), not only the furnace gate. This matches the plan text, but the sweep measured only stops 2 to 3. Game-feel should look at a full solo Convoy run, or at least the quay gate, before kr0 accepts.
5. **R3, if ever turned on:** the pin is applied only while `gate()` runs. A site that re-alerts after `stopDone` resets `RespCount` to 0 (`RaidGarrison.cs:102`) and calls help again. Either document this or pin it on `stopDone` too. It is off today.
6. **Tune edge case:** a dev or wire tune of `SoloStopRespMul` 0 is accepted by `Valid` and gives `RespT = ResponseEvery / 0 = +inf`. This is deterministic and effectively "no response", but it is undocumented. A comment in `MissionTune` saying that 0 means off would cover it.
7. **Nits.**
   - The new line in `HardlightMissionTuneTests` asserts `SoloTruckArmor` 1.25 a second time (the next line already does).
   - The protocol comment's "or desync a solo Convoy" should say "replay".
   - The plan's exploit-hunter and game-feel passes and the V1 captures are still owed (noted on BOARD).

## Hand-off

The items go back to the implementer: 1 and 2 (doc and harness notes, no Sim change), and optionally 6 and 7. Notes 3 and 4 are for game-feel and kr0. This was round 1 of 3.
