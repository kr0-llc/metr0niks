# Undercity pacing: before and after S6 (measurement only, no number changed)

Script: `feedback/synthetic/qa/pacing-probe/HardlightPacingProbe.cs.txt` (an Explicit NUnit test; copy into `unity/Assets/Hardlight/Tests/` as `.cs` and run
`HL_PACE_MODE=doomed|both npm run simtest -- --class HardlightPacingProbe`; with `HL_PACE_OUT` for the file). It runs seed 33, level 3, two `HlAutopilot` pilots,
revive rules as `HardlightCoopReplayTests.Scripted`, but to the end of the raid (no stop at a revive). Mode `doomed` is the golden's guest (after a Tandem the
guest walks at the nearest enemy and fires nothing); mode `both` keeps both autopilots. Tick rate 60 Hz (22,345 ticks = 6.2 min).

Trees compared: BEFORE = `e9c43e96` (the main-side parent of merge c9be609d, S6's map not in it); AFTER = `8a5d2c2e` (origin/main now, protocol 96, S6 map).
Both are the 768 x 512 Undercity with 3 relays; terminal (673, 263) in both.

| Measure | Before (e9c43e96) | After (8a5d2c2e) |
| --- | --- | --- |
| Wave 1 / 2 / 3 / 4 cleared (tick) | 360 / 2,778 / 5,642 / 7,893 | 614 / 2,059 / 5,657 / 10,815 |
| Wave 4 duration after wave 3 clears | 2,251 ticks (38 s) | 5,158 ticks (86 s) |
| Relays spliced (ticks) | 10,374 / 8,573 / 12,795 | 11,822 / 13,236 / 15,082 |
| Terminal hold starts | 16,546 | 20,045 |
| Boss lands (Activated) | 16,665 | 20,164 |
| End, outcome | 18,427, Lost to the boss | 22,345, Lost to the boss |
| Tandem (pair knocked together) | tick 6,121 (the golden's guest) | none |
| Walk: insertion to relay 0 | 199.6 m | 197.6 m |
| relay 0 to relay 1 | 172.4 m | 174.4 m |
| relay 1 to relay 2 | 231.2 m | 231.2 m |
| relay 2 to terminal | 485.2 m | 503.2 m |
| Walk total (nav distance) | 1,088.4 m | 1,106.4 m (+18 m, +1.7%) |
| Mean spawn to nearest pilot, wave 1 / 2 / 3 / 4 | 62.8 / 87.7 / 135.5 / 76.9 m (3, 9, 9, 6 spawns) | 69.8 / 97.3 / 101.4 / 107.9 m (3, 9, 14, 16 spawns) |

Mode `doomed` on BEFORE: the pair Tandems at 6,121 and loses in wave 4 at tick 7,197 (guest doomed, clears 360 / 2,778 / 5,642); it never reaches the
terminal. On AFTER the run is identical to mode `both` (no Tandem), matching the lead's 22,345. The 10,238 figure was not reproduced on `e9c43e96` (it is
the golden loop stopping at a revive, or an older tree); the like-for-like end is 18,427 in mode `both`.

## Reading

S6 did not lengthen the walk: the nav path insertion, 3 relays, terminal is 1,106 m against 1,088 m (+18 m, all in the last leg), so the terminal back at z 262
and the party walls cost about 2 s of walking. The extra time is the waves: wave 4 takes 5,158 ticks against 2,251 (+2,907 ticks, 48 s), and waves 1 to 3
are within 1 s of each other at the clears; after wave 4 clears, the walk, splices and terminal take 9,230 ticks against 8,653 (+577, 10 s, in line with the +18 m of path), and the boss
fight to the loss lasts 2,181 against 1,881 (+300). So of the 3,918 ticks (65 s) added to the end, about 2,900 are wave 4's hunt-down (16 spawns against 6,
the late ones landing 108 m from a pilot against 77 m), about 600 the walk and splice, about 300 the boss. The walk's own length is not the cause. Caveat: one seed, one scripted pair; the two runs are not the same fight (the pair's state diverges), so per-wave numbers are indicative.

## Seven-seed spread (2026-11-24)

Measurement only. Two `HlAutopilot`s (one in the solo run), level 3, revive rules as TandemRevivePair, to the end of the raid or tick 45,000 (60 Hz,
3,600 ticks a minute), seeds 1, 4, 19, 33, 53, 54, 56. Trees: MAIN = origin/main bcc214a0; S6B = MAIN with `origin/uclook-s6` (c8dea9e8) merged, four lane
walls; LANE = S6B with the composer re-run as `S6LANES=012` (the x 238 lane, z 428 to 504, left out; a re-run with `0123` reproduces the committed
`undercity.json` byte for byte; 278 lots against 279, 487 prims against 497). Probe: `pacing-probe/HardlightPacingSpread.cs.txt` is not committed; it is the
`HardlightPacingProbe` above extended with seeds, players and a trace (Explicit, scratch trees only).

| Seed | MAIN | S6B (four lanes) | LANE (S6B minus x 238) |
| --- | --- | --- | --- |
| 1 | 22,346 (6.2 min) Lost w5, 3/3 relays, terminal | 19,180 (5.3) Lost w5, 3/3, terminal | 22,346, identical to MAIN |
| 4 | 19,112 (5.3) Lost w5, 3/3, terminal | 20,487 (5.7) Lost w5, 3/3, terminal | 19,112, identical |
| 19 | 22,549 (6.3) Lost w5, 3/3, terminal | 45,000 cap (12.5) still playing in wave 4, 2/3, no terminal | 22,549, identical |
| 33 | 22,345 (6.2) Lost w5, 3/3, terminal | 31,486 (8.7) Lost w4, 2/3, no terminal | 22,345, identical |
| 53 | 21,904 (6.1) Lost w5, 3/3, terminal | 20,656 (5.7) Lost w5, 3/3, terminal | 21,904, identical |
| 54 | 24,174 (6.7) Lost w5, 3/3, terminal | 21,237 (5.9) Lost w5, 3/3, terminal | 24,174, identical |
| 56 | 24,838 (6.9) Lost w5 (charge), 3/3, terminal | 20,998 (5.8) Lost w5, 3/3, terminal | 24,838, identical |

| Tree | Median raid length | All 3 relays | Terminal reached | Extracted | Against MAIN (median within 10%, relays and terminal not lower) |
| --- | --- | --- | --- | --- | --- |
| MAIN | 22,346 ticks (6.2 min) | 7 of 7 | 7 of 7 | 0 of 7 | baseline |
| S6B | 20,998 (5.8 min), -6.0% (the capped run counted as longest) | 5 of 7 | 5 of 7 | 0 of 7 | no: relays 5 < 7 and terminal 5 < 7 |
| LANE | 22,346, 0.0% | 7 of 7 | 7 of 7 | 0 of 7 | yes: identical to MAIN on all seven seeds |

Findings, with their caveat (one scripted autopilot at one level, not human play; no wave, boss or pilot number was changed by this work):

1. The x 238 lane is what changes the runs: the three other lanes alone leave every seed identical to MAIN; with x 238, seeds 19 and 33 never reach the
   terminal. In both, one pilot dies about 26 m from relay 2 and the other stands still from about tick 9,000 at (215, y 14 to 15, 385), on a roof about
   25 m from relay 0's roof, until the raid ends or the cap. Relay 2 is reachable on foot (`HardlightUndercityRoutesTests.AMechOnFoot_ReachesAllThree...`
   passes on the S6B tree; nav 493 m from the insertion, 503 m to the terminal, as on MAIN).
2. The autopilot pair extracts 0 of 7 on every tree, MAIN included: it always loses to the boss (or never ends).
3. The solo autopilot on seed 33 loses in wave 3 at tick 7,219 (2.0 min) on MAIN without splicing a relay (S6B: wave 4 at 7,931, also 0 relays).

Stranded roof: the nav node under (215, 14, 385) is a jet-only roof (floor 23) from which relay 2, the street and the terminal are UNREACHABLE on foot, on
MAIN as well as S6B. It is being handled in the map batch. Not run: other levels, seeds past the seven, human play, why the autopilot stops there.

## Finding for kr0: enemy nav has no roof-to-street edge (reds A, 2026-11-23)
The nav graph (Nav.Neighbour) steps down at most NavMaxDrop 6 m and up at most NavMaxUp 2 m, so walkers, Bulwarks and the boss flow have no edge from a roof down to the street: an enemy that stands on a roof 7 m or more up never comes down by its own flow (a human mech simply walks off). Seen on the Twin Tank diner lot's west ledge (215, 14, 385) and on the jet-only plateaus (273, 9, 119), (499, 47, 399), (501, 47, 433), (499, 47, 495) (S6's `HardlightUndercityRoofExitTests`). Only the scripted pilot got the fix (`Nav.FlowAuto`, `DownhillAuto`, a fallback); enemy nav is unchanged, a rule decision for kr0.
