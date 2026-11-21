# Game feel: op 2 fixes (build), verdict: concerns (op 2's block lifts)

game-feel, 2026-11-21, build mode, the fun gate for the "Op 2 and smarter mobs fixes" slice (BOARD.md, Plans). This grades the fixes against the plan's restated Fun criteria (BOARD.md l.177). Evidence: the verifier's headless .NET 8 sweep (`tuning-runs/2026-11-21-op2-fixes.md` and `.jsonl`), reviewer rounds 1 and 2 (`feedback/synthetic/2026-11-21-op2-fixes-review.md`, PASS with should-fix), the implementer, juicer and verifier notes, GDD-D156 (Accepted) and D157 (Proposed), and the code. Bots only: no Unity, no capture, no audio. Record: `2026-11-21-op2-fixes-build.json`.

| Area | Verdict | Why |
| --- | --- | --- |
| Convoy | **pass** (block lifted) | The death spiral is gone. A wipe is now one clean loss (D156). With no resume, the solo ace clears the act-2 leg in 3 of 10 seeds (4 of 9 staged), with the truck at 69 to 87% at the fork. That meets the bar exactly (GF-1). The concern is at campaign level, not in the mission (GF-2) |
| Sabotage | **concerns** (on paper) | The kept plant is built as GF-3 asked, and the reviewer checked it. Nobody has re-run the planting sweep, so the kiter's 93% loss to rams is unmeasured (GF-3). Leaving the plant gives visual feedback only (GF-4) |
| Camping rule | **concerns** | At 9 m, false flags on a moving ace fall from 20 to 37% of a raid to 5.6% (3.6% while moving), and circle strafes never flag. A back-and-forth strafe of 8 to 12 m now blinks the red ring and the "marked" tone 20 to 28 times a minute (GF-5). The dash shuttle is never caught (GF-6). The walker now gives one tell per ram (GF-7) |

**Rubric (slice):** readable 1 · responsive 2 · satisfying 1 · on-theme 2 · fair 2. No 0, so nothing blocks. The Convoy's fair score goes from 0 to 2.

## Findings

**High**
- **GF-5. The camping flag strobes on a line strafe and on a dash shuttle.** At 9 m the ring turns on 20 to 28 times a minute, for 0.25 s each time. A sample taken in the middle of the line is within the box of both ends, so for that one sample the whole window counts as in the box (`RaidSquad.cs` l.78 to 84 walks back from the newest sample only). Each blink is a sim `Camping` flip (l.66), so the ring, the "marked" tone and the AI's response all blink with it. Weaving across a street is a normal human move, so this is a feedback lie at a strobe rate. Fix it in the Sim, not the view, so the AI stops blinking too. Turn camping on only when CampT ≥ CampAfter on 2 consecutive samples, or require the newest few samples to sit inside the box (the verifier's idea). Pass when a line strafe of 8 to 16 m gives under 1 ring-on a minute and every stand longer than 5.5 s is still flagged. This needs the full crew (Sim, hash).

**Medium**
- **GF-2. The Convoy is fair, but only just, and the stakes are rising.** The ace's clears are seeds 6, 7 and 9, which is 3 of the 7 that reach stop 3. The camper clears 0 of 10. The mission runs about 18 minutes. Under D158 (Proposed), losing the Convoy loses the whole op run. Bots are weaker than kr0, so 3 in 10 is a floor, not the real rate. No knob now. If kr0 loses the fork by hand, look at solo act-2 drop sizes, not resumes. For the after-delivery wipe (`q-convoy-after-delivery-wipe`), I lean toward one rule (a wipe loses), because standing the crew up there is a heal the rest of the game does not have. That is kr0's call.
- **GF-3. Sabotage: right fix, no measurement.** The rule is sound on paper. A ram shoves a mech 9.4 m. Coming back takes about 1.2 to 2 s, which costs 0.6 to 1 s of the 3 s cap, so a 3 s plant comes back at about 2 to 2.4 s. The tuning run has no Strike section, though. Verifier: re-run the playtester's Op 2 Sabotage run (kiter and ace, the same seeds). Pass when the kiter plants site 1 on most seeds and its share of loss to rams falls below the old 93%.
- **GF-6. q-camp-box-dash: my lean is 9 (or 8), not 11 to 12.** At 11 to 12 m the ace is flagged 12.6 to 15.4%, which brings back the lie GF-6 removed. To catch the shuttle you have to dash every 2.5 s and pay the heat, so it is still movement. Do not flag movers to catch it. Before a path-length rule, measure the shuttle's damage taken a minute against the ace and the camper. The ace's 5.6% misses my 5% bar only through idle stands between fights (3.6% while moving), so 9 meets the bar's intent. My camper bar (80% of standing time) was the wrong measure: `CampAfter` sets it, not the box. Restate it as "every stand past 5.5 s is flagged". That is 100% at every value from 8 to 12.

**Low**
- **GF-1. The Convoy pass.** A wipe at the fork is now a loss you can read, not a weaker retry. `ResumesLeft` 0 hides the CHECKPOINT toast (review S1). The solo barricade bar starts full (`ConvoyView` reads `BarricadeMax`). Clears take 130 to 148 s from stop 3 to the fork. The criterion "falls in about 9.5 s of starter fire" is on paper (420 / 44 a second) and was not timed.
- **GF-4. A shove off a plant has one channel.** The juicer's map gives the shove-off "none (no new voice)" for audio. The dim arc sits at alpha 0.42 and shows only within 18 m. At 3.9 s the EX-5 cap snaps it back to 75% the moment you leave. Getting rammed off an objective is a significant event, so it needs two channels. Try a soft cue on the existing `PlantStart` V -1 (a juicer task, views only). kr0 checks whether the snap reads as "lost some" or as "it broke".
- **GF-7. The walker gives one tell per ram (pass).** QA-2 shows 8 ram tells both camping and not camping, and no sprint tell under 20 m. The gate is 16.75 m.
- **GF-8. The camping rule still barely bites (the old GF-5, unchanged).** The ring now mostly tells the truth, but it still changes little. `CampFireMul` 0.6 is still kr0's call, and only once GF-5 here is fixed. A strobing flag with a fire penalty would punish movers.

## Loop walk

- **Second:** the walker tell is fixed. The camping strobe is the one readability fault left (GF-5).
- **Minute:** a ram no longer wipes out a plant (GF-3, on paper). The kept arc is quiet (GF-4).
- **Raid:** the Convoy's act 2 is a fight you can win, and you lose it cleanly (GF-1). It is lean for a solo pilot (GF-2).
- **Campaign:** one wipe ends an 18-minute mission, and under D158 it ends the run (GF-2).

## For kr0's hand pass

1. **Convoy, solo:** does the fork barricade go down in about 10 s while you hold the truck? Does a wipe there read as a clean loss? Does losing 15 minutes in one go feel fair?
2. **Sabotage:** get rammed off at about 3 s. Do you see the dim KEPT arc, come back and finish? Did you notice that you had been knocked off?
3. **Camping:** weave back and forth across a street (about 10 m). Do the ring and the tone blink? Stand still for 6 s: does it come on every time? Try a dash shuttle: does it feel like a cheese worth closing?
4. **Walker:** one tell, then one ram?

## Not checked

Captures, audio and the kept arc on screen (no Unity; `StrikeHud` and `ConvoyView` not compiled here). Co-op, including two pilots on one plant and the 700 barricade. The barricade time to kill. Sabotage and the Uplink after the fixes. The dash shuttle's damage taken. The Foundry Uplink probe (old GF-4) and `HurlEvery` (old GF-9) are still open for kr0. RAG queries still wanted (no Bash): `lore:ask "Foundry Belt convoy barricade"`, `lore:ask "Sabotage charge plant"`.
