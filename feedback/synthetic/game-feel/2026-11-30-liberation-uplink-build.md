# Game feel: op 1 build, Liberation, ?, Uplink (2026-11-30-liberation-uplink-build)

**Verdict: concerns.** Not a block: no rubric score is 0 on readable, responsive or fair. It is not a pass either, because nothing was played naturally: every input was a dev jump or scripted (god on, tp, killall, `crackdown`, `relays tp`).

Rubric for op 1: readable 1, responsive 2, satisfying 1, on-theme 2, fair 1 (fair is provisional: no mortal run).

**What works in the stills.** Op 1 has the shape kr0 asked for:
- First Light's splash names the job ("HOLD THE BLOCK THROUGH FIVE WAVES: STAND IN THE ZONE TO TAKE IT.").
- The ? stop shows OP 1 · UNDERCITY · STEP 2 OF 3 with a repair row and CONTINUE: UPLINK RAID.
- The Uplink opens on SPLICE RELAYS 0 OF 3 with the trail drawn.
- Each splice's response lands 1.75 s later, as the rule says, with a fitting Krew bark ("Ticks on the street. Dash to shake them off you.", "Elite walker.").
- S5's vault hold cracks in about 2.5 s at 9 m and pays off loudly.

**What does not.** The step change into the heist has no framing (GF-1), and pacing and reward spacing, the question asked, are unmeasured (GF-2).

## Findings

**High**
- **GF-1** (campaign, readability): CONTINUE from a stop calls `DropIn()` with no splash (`HlGame.Ops.cs` line 278). The Uplink raid brings relays, the hack, the boss and the twist pool with no job line, contract, condition or twist card. Show the splash as the city map does (line 261). Evidence: play-log line 9, the First Light splash capture.
- **GF-2** (raid, pacing): none of the S1, S2 or S3 fun criteria was measured: Liberation 5 to 8 min, Uplink 6 to 9 min, a fight at each relay, no 30 s with no enemy within 60 m, campaign start to the Uplink under 15 min. Before calling op 1 Done on feel, run one banked op 1 end to end, ace pilot, god off, and log those numbers. Evidence: play-log line 2, BOARD lines 170, 174 and 177.

**Medium**
- **GF-3** (raid, downtime): the Liberation reset puts op 1's Uplink at tier 0, and tier 0 plans no patrol (`RaidCrackdown.cs` line 96). Natural tier 1 takes about 3:15. kr0's "coming constantly" therefore adds nothing in the first minutes; only the light trickle fills the walk to relay 1, and the log has no patrols from 24 s to 92 s. Either accept a gentle first Uplink or add a sparse tier-0 Uplink patrol. Check against GF-2's 60 m log first.
- **GF-4** (campaign, reward_cadence, satisfying 0): carried from the Crackdown build's GF-3. The reset is now real in op 1, but the run was a dev mission that banked nothing. The Uplink drop shows TIER 0 with no hint that it was earned. Say it at LIBERATED and on the report, and verify on a banked op.
- **GF-5** (minute, feedback_juice): responses land 64 to 97 m out, beyond the frame. At 1.8 s there is a bark and no landing in view, and the drop rings sit in the HUD band at the top edge. Add an on-screen sky streak toward the landing and inset the rings. The SPLICED stamp lives 0.9 s, so no capture shows it; re-capture between 0.3 and 0.9 s.
- **GF-6** (campaign, pacing; routes to kr0): First Light front-loads the game. Step 1 brings the zone, waves, Crackdown, pods, a contract, a condition (Heat wave) and an open band-2 vault; step 3 adds relays, hack and boss. GDD-D210 says "Vaults debut in the Uplink raid." while D208 opens the band-2 vault in every Liberation. kr0 to settle; consider sealing it and rolling no condition in op 1 step 0, the more so with S6's tutorial coming.

**Low**
- **GF-7** (raid, readability): the Liberation's "Left on the floor: 26" toast (`HlHud.cs` line 490) is still up under SPLICE RELAYS 0 OF 3 at the Uplink's t 0. Clear toasts on DropIn.
- **GF-8** (second, feedback_juice): the vault crack stacks +10 CUBES, CRACKED and a large OVERCLOCK on the mech under the banner. Stagger the words, or keep only CRACKED on the object.

## Loop walk

| Level | Holds | Weak |
| --- | --- | --- |
| second | splice response timing exact (1.75 s); vault hold in about 2.5 s with a loud payoff | SPLICED stamp not captured; vault words stack (GF-8) |
| minute | a Krew bark per splice; responses land between the pilot and the next goal | the landing is out of frame (GF-5) |
| raid | the hack cancels unlanded units (7 at 2.88 s), so a dash is legal | tier 0 leaves the walk to relay 1 empty (GF-3); stale toast (GF-7); no measured pacing (GF-2) |
| campaign | the Liberation, stop, Uplink order holds; the stop offers repair | no Uplink splash (GF-1); reset unseen (GF-4); step 1 front-loaded (GF-6) |

## Not checked

- Motion and audio: the keycap pop, tone, clicks, clunk, punch and the 3 s side-call arrow.
- The HACKED stamp and the boss.
- Hand-held relays and the terminal, and first-try counts.
- The op 1 Uplink loss restart, old saves, co-op.
- S4's strip (out of scope) and zone drift (ruled by kr0).
- Liberation scrap per minute (needs a sweep).
- No Bash: `lore:ask` and `node tests/crew/report-check.mjs` were not run.

Report: `feedback/synthetic/game-feel/2026-11-30-liberation-uplink-build.json`.
