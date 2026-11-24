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
