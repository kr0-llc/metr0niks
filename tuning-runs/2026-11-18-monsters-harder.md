# Monsters harder (GDD-D138), 2026-11-18

Measured by the implementer, 2026-11-18, in the Editor (6000.6.5f1, headless EditMode `HardlightQAKiterTests`, kiter cap 240 s, ace cap 900 s), on main 1a6a3494 (Crackdown, dread kit, Strike) merged into `monsters-harder`. Evidence: `feedback/synthetic/qa/2026-11-18-playtester.md`. Probe: QaRunner `kiter` and `ace`, seeds 4 to 6, levels 1, 3, 5.

| Knob | Before | After | Notes |
| --- | --- | --- | --- |
| `HlTune.DroneFireEvery` | 2.2 | 1.7 | |
| `HlTune.DroneShotSpeed` | 10 | **10** | 12 tried and backed off in the review round: level-5 kiters died in 26 to 38 s (main 51 to 117) |
| `HlTune.DroneBurstFrom` / `DroneBurstGap` | none | level 3 / 0.6 s | new |
| `HlTune.OpeningGrace` | 6 | 4 | |
| `HlTune.WalkerSpeed` | 1.3 x SpeedK | **1.3 x SpeedK** | 1.6 tried and backed off: level-1 ace died before wave 3 in 2 of 3 runs, all to walker rams (see cut 1) |
| `HlTune.WalkerCooldown` | 1.5 | 1.1 | tell 0.5 kept |
| `HlTune.EliteDmg` / `EliteCooldownMul` | 1.25 / none | 1.4 / 0.5 | |
| `HlRoster.TickLatchRange` / `TickBlastDmg` | 3.2 / 6 | 4.0 / 10 | |
| `HlRoster.SniperEveryHard` (level 3 up) | 4.0 | 3.2 | `SniperEvery` kept for the Warden |
| `HlRoster.BulwarkSpeed` | 1.1 x SpeedK | 1.4 x SpeedK | |
| `RulesProfile.Waves` rows 1 and 2 | {3,0,0} {3,1,0} | {3,1,0} {4,1,0} | the wave-1 walker only at levels 1 and 2 (`RulesProfile.Wave1WalkerMaxLevel` 2, game-feel GF-1): from level 3 wave 1 is drones only, as before |

Before (playtester, ace, armour lost over 3 runs): L1 near-boss 160, orb 100, walker-ram 28; L3 walker-ram 128, orb 106; L5 walker-ram 171.
Targets: kiter loses armour to something other than orbs at L3; ace L1 extract 1/3 to 1/3 or 2/3 with at least 100 armour lost before wave 5; L1 waves 1 and 2 land at least one hit on a pilot who never dodges; L5 not worse than 2/3 dead before wave 4 (spiky today).
## After

Three probes on the same base and seeds (4, 5, 6): **main** = today's main with the pre-D138 numbers (checked: it reproduces the old goldens bit for bit); **cut 1** = D138 as planned (walker 1.6); **final** = D138 with the walker walk backed off to 1.3. "before" = the playtester's 2026-11-18 table (an older main, before Crackdown).

| Pass | Lvl | Extract (before / main / cut 1 / final) | Survival s, final (main) | Ace died in wave, final (main) | Armour lost by source, final (sum of 3) |
| --- | --- | --- | --- | --- | --- |
| kiter | 1 | 0/3 all | 212, 136, 120 (202, 159, 240 timeout) | n/a | orb 217, walker-ram 101, near-drone 7 (main: orb 259) |
| kiter | 3 | 0/3 all | 70, 55, 94 (175, 119, 201) | n/a | orb 260, walker-ram 24 (main: orb 276, others 16) |
| kiter | 5 | 0/3 all | 25, 30, 28 (51, 117, 60) | n/a | orb 139, walker-ram 104, near-walker 9 (main: orb 277) |
| ace | 1 | 1/3, 0/3, 0/3, 0/3 | 446, 449, 362 (224, 454, 360) | 5, 5, 5 (3, 5, 5) | orb 126, near-boss 94, boss-ram 38, walker-ram 35, bulwark-bash 15, near-bulwark 7, near-walker 7, tick-latched 7 |
| ace | 3 | 0/3 all | 281, 535, 326 (359, 456, 204) | 5, 4, 3 (4, 5, 4) | walker-ram 144, orb 138, bulwark-bash 17, near-drone 16 |
| ace | 5 | 0/3 all | 401, 115, 16 (448, 385, 82) | 5, 2, 1 (5, 4, 2) | orb 176, walker-ram 86, boss-ram 50, sniper-lock 26, bulwark-bash 20 |

Cut 1 (walker 1.6), for the record: kiter L1 162, 102, 42 s (orb 140, walker-ram 131); ace L1 died in waves 4, 2, 3 (walker-ram 241, orb 63); ace L3 waves 5, 2, 3; ace L5 waves 5, 4, 1.

**Read against the targets.** Kiter now loses armour to walker rams as well as orbs at every level (target met). Ace L1 reaches wave 5 in 3 of 3 with 100 or more armour lost before the boss; it extracts 0 of 3, as main already does (main moved from the playtester's 1/3 before this change). Level 3 is about where it was. **Level 5 is spikier at the start:** the ace dies in wave 1 at 16 s on seed 6 (main: wave 2 at 82 s; this seed was already the spiky one) and a kiter lasts 25 to 30 s (main 51 to 117). The cause is wave 1's new walker, which level 5 scales to 2 walkers beside 5 drones. Not backed off here (the plan's L5 trigger, "extract to 0 with more deaths before wave 5", does not fire: main is 0/3 with 2 deaths before wave 5, final 0/3 with 2). Next knob if game-feel calls it: keep the wave-1 walker to levels 1 and 2 (or cap wave 1 at one walker), then the burst gap.

## Review round (2026-11-18, after the reviewer and game-feel; main 59598391 merged)

Fixes: the wave-1 walker at levels 1 and 2 only (`RulesProfile.Wave1WalkerMaxLevel` 2); a drone that loses sight (or is lured) mid-burst drops the burst and runs the full cooldown; protocol 15. Then the L5 kiter still died in 26 to 38 s on 2 of 3 seeds (orbs only, 277), so two drone knobs were probed on L5 kiter seeds 4 to 6: `DroneBurstGap` 0.8 gave 61, 38, 28 s (no help); **`DroneShotSpeed` back to 10 gave 128, 33, 86 s** and was kept. Final sweep, same seeds (main = today's main without D138, from the table above):

| Pass | Lvl | Extract (main / final) | Survival s, final (main) | Ace died in wave, final (main) | Armour lost by source, final (sum of 3) |
| --- | --- | --- | --- | --- | --- |
| kiter | 1 | 0/3 / 0/3 | 102, 43, 63 (202, 159, 240 timeout) | n/a | walker-ram 146, orb 140 |
| kiter | 3 | 0/3 / 0/3 | 43, 124, 71 (175, 119, 201) | n/a | orb 292 |
| kiter | 5 | 0/3 / 0/3 | 128, 33, 86 (51, 117, 60) | n/a | orb 286 |
| ace | 1 | 0/3 / 1/3 | 297, 468 (extracted), 363 (224, 454, 360) | 4, 5, 5 (3, 5, 5) | orb 218, near-boss 68, near-drone 7, walker-ram 7 |
| ace | 3 | 0/3 / 0/3 | 308, 368, 167 (359, 456, 204) | 5, 4, 3 (4, 5, 4) | walker-ram 118, orb 114, near-boss 72, sniper-lock 23 |
| ace | 5 | 0/3 / 0/3 | 386, 66, 62 (448, 385, 82) | 5, 2, 2 (5, 4, 2) | orb 206, walker-ram 77, sniper-lock 26, near-bulwark 9 |

Read: level 5 kiters are back near main (2 of 3 past 50 s; seed 5 still 33 s, main 117); the level-5 ace on seed 6 clears wave 1 and dies in wave 2 at 62 s (main 82 s); level-5 deaths before wave 5 are 2 of 3, as on main. Level 1 is the hardest it has been for a kiter (a walker in wave 1 rams it; 43 to 102 s) while the ace extracts 1 of 3, as in the playtester's before. Level 3 kiters fall faster (43 to 124 s, all orbs: the burst). The burst and the Elite double ram are still not captured (GF-4).

## Catch-up (QA-1 stall, 2026-11-18, after main a2b35fd6 merged)

`HardlightQA1Tests.TheAutopilotOnSeed5Level1_NeverGoesQuietForMoreThan30Seconds_WithEnemiesAlive` was red (39.8 s quiet, limit 30): after wave 4, while the autopilot walks to the terminal (207 to 246 s), two Crackdown patrol units 58 to 62 m away and two trickle drones 161 to 285 m away never reached a mech that walks at 8 m/s (drone 4.4 m/s). New rule: `HlTune.CatchUpRange` 40 m, `CatchUpMul` 2: a trickle or Crackdown unit farther than that from its target moves at 2x (`Raid.catchUp`, drone and walker AI; wave units unchanged). The test and its 30 s limit are untouched and pass. It moves every golden that has a trickle or patrol in play: the co-op Tandem and revive pair is re-pinned (root cause above), see `HardlightCoopReplayTests`.
