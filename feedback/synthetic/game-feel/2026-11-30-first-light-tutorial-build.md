# Game feel: First Light tutorial (S6) with S7's cameras, build mode

**Verdict: concerns** (not block). Basis: the verifier's 13 captures and a scripted-pilot play log (`1b4684f44`). No 0 on readable, responsive or fair, so the slice can be Done. GF-1 and GF-2 should land before the web build that new players will see.

**What works.** The five beats run in order and each one ends on its own input (22.2 s by script, 3 armour lost). There is no dead air between them. The cameras appear on the splice tick, and the pilot decides when to enter the zone and start wave 1, so the move from training to the real fight is on the player's terms. The HEAVY payoff lands: a Perfect kills the 80 hp walker with the PERFECT stamp, COMBO X2 and the bestiary card. That is the "the mech is yours" moment the plan asked for. Half damage, the frozen Crackdown clock and no wave calls make 0 deaths realistic.

**What does not hold yet.** kr0 asked for onboarding "including for heavy weapon use". The only evidence for that is a script that already knows the timing. The beat's own words are also ambiguous: two different rings are on screen and the line just says RING. The new campaign's first line also still promises an Uplink raid.

Rubric (whole slice): readable 1 · responsive 2 · satisfying 1 · on-theme 1 · fair 2.

## Findings (ranked)

| Id | Sev | Level | Finding | Smallest fix |
| --- | --- | --- | --- | --- |
| GF-1 | high | second | The only HEAVY evidence is a scripted Perfect on the first press. "RELEASE ON RING" could mean the red 7.3 m reach ring (the only ring in `beat4-heavy-strip.png`) or the timing ring on the reticle (never captured). At 30 s the plain line, "GET CLOSE · HOLD RMB", drops the release instruction just when the pilot is failing | Change the line to "HOLD RMB · LET GO ON CLOSE" (26 characters), or draw the reach ring dashed with a "7 M" label. Keep the release in the plain line. Then capture the ring mid-hold and log first-try Goods from a playtester or PlayMode `TutorialPlayTests` |
| GF-2 | high | campaign | Dz33's contact (`HlGame.Opening.cs:20`) ends "we're going on an Uplink raid". The first mission is the Liberation tutorial (clear the block, the only mech), so the game's first promise points two missions ahead | Lore-writer redrafts the last sentence (generate 5, keep 3 with the critic; stays proposed until kr0 accepts); implementer swaps the const |
| GF-3 | med | second | The PERFECT stamp, COMBO X2, the ADDED TO BESTIARY card (which covers the box ahead) and the switch to SPLICE THE BOX all land in one frame. During the hold, the mech's body hides the box (`box-hold.png`) | Hold the bestiary card until the beats end (`TutDone`). Start the Box line and Dz33's line about 1.2 s after the pass. Put the box's lamp or marker above the mech's height while it is held |
| GF-4 | med | second | Beat targets first appear at the top edge, under the objective strip: the drones (`beat3`), the walker and its ring (`beat4`), the camera markers (`cameras-revealed`) | Place `tut-drones` and `tut-walker` so the pilot first sees them 15 to 20 m ahead, or bias the camera's look-ahead toward the target during the beats. Drop markers one row below the strip |
| GF-5 | med | minute | The skip is hard to find: a small cyan hint for only 10 s, a pale text link in Esc, and no SKIP TRAINING on the drop splash. Every new campaign trains again | Make SKIP TRAINING a button like the others. Use the readout size for the hint and keep it up through JET AND DASH. Also offer the skip from Esc on the splash |
| GF-6 | med | raid | No fun criterion is measured. The script took 22 s; the target is 2 to 4 min for a first-timer, 4 of 5 beats first try, and no wait over 45 s. The 15/30/45 s hint ladder never fired | One fresh-save playtester run logging time, misses and the hint step reached per beat. One idle-to-45 s `tutorial on` run to capture the ladder. Re-check S3's under-15-min target |
| GF-7 | med | raid | Wave 1 opens with the tip "R: Trace shows every enemy near you" in the middle of the zone (`liberation-wave1.png`), right after the cameras, Dz33 and GET IN THE ZONE | Keep tips that are not part of a beat quiet until wave 1's first breather. Move the tip panel off the zone centre |
| GF-8 | low | second | An empty DZ33 card hangs beside PERFECT and under SPLICE THE BOX (`heavy-grade-stamp`, `beat5-box-strip`) | Show the card only from its first character. This may be the TutBox line queued behind TutHeavy; if so, GF-3's delay fixes both |

## The opening, by loop

- **Second:** the shoot, the heavy hit and the dash are each taught once and in order. The heavy is the right peak, but whether a human can read it is unproven (GF-1).
- **Minute:** the beats chain with about a 1.5 s read between them. The handoff from HEAVY to HOLD E is the one crowded seam (GF-3, GF-8).
- **Raid:** training lasts 22 s by script and wave 1 comes 7.7 s after the splice. If a human takes 2 to 4 min, the drop-to-wave-1 target (under 5 min) holds. Not measured (GF-6).
- **Campaign:** the first mission now teaches and frames the fight. The contact line contradicts that framing (GF-2). Liberation-uplink-build GF-6 (step 1 is the crowded step) still stands: the Full Combo contract rolls here too. It fits the heavy beat, so keep it.

## Numbers

| Beat | Scripted (s) | Target |
| --- | --- | --- |
| MOVE | 4.3 | first try 4 of 5 |
| JET AND DASH | 4.2 | " |
| SHOOT | 3.4 | " |
| HEAVY | 4.5 (Perfect, first press) | every playtester at least one Good |
| HOLD E | 5.6 | " |
| Drop to done | 22.2 | 120 to 240 for a first-timer |
| Splice to wave 1 | 7.7 (zone entry) | pilot's choice |

## Routes

GF-1, GF-2 (text through the lore-writer), GF-3, GF-5, GF-7 and GF-8 go to the implementer/juicer as view-only changes with no sim or protocol move. GF-4 (spots or camera) and GF-6 (the playtest recipe) go to the architect. kr0's open question on the calm walker (whether it rams from hint 2) should wait for GF-1's human run.

Not checked: motion and sound, the pink lamp flip, the hint ladder and its ease, a Miss and the replacement walker, cutter, no-heavy and tread kits, a death mid-beats. No Bash, so `report-check` was not run. Queries still wanted: `lore:ask "Dz33 contact opening First Light"` and `lore:ask "junction box Krew"`.
