# Smarter mobs (GDD-D145, D146, D147), 2026-11-19

Measured by the implementer in review round 2, in a .NET 8 harness (the engine-free Sim, Core and Gen built outside Unity; no Unity here), so the verifier's Unity sweep decides. **main** = `ee31f9d0` (the plan commit, before slice A; the reviewer's scratch build). **head** = the round-2 commit on `claude/project-thread-6n8wub` (A, B, C plus the reviewer's F1 to F7 and F10). Runner: `QaRunner.Run(persona, seed, level, 600 s)`, seeds 1 to 10, one pilot.

## Round 2 changes that move the numbers

| Knob | Round 1 | Round 2 | Why |
| --- | --- | --- | --- |
| Fire turn (GDD-D145) | one wind-up at a time per mech, the next `SquadFireGap` after the last orb left; a burst held the turn | only the **starts** of wind-ups are `SquadFireGap` 0.35 s apart per mech (`Mech.LastTellAt`); nothing is held | F1: the turn throttled the squad; F2: a burst drone out of range held it |
| `HlTune.SprintHi` / `SprintTime` | 55 m / 3 s | 40 m / **4.6 s** | F5: from 55 m a run stopped 37 m short. 4.5 s (the orchestrator's pick) fell 4 cm short from exactly 40 m (5.82 x 4.5 + 13.75 = 39.96), so 4.6 (40.5 m) |
| Walker stomp | whenever beside or behind | only while the ram cools down (`Cd > 0`) | F5: the ram (22) stays the answer to a mech beside it |
| `HlRoster.HurlLead` | `LobLead` 0.6 | 0 | F10: the slab's ring sits on the mech |
| Boss camping speed-up | any mech camping | the nearest mech camps (leap, smash); a camper within the hurl's reach (hurl) | F4 |

## Camper and ace, levels 1 and 3, seeds 1 to 10

The camper is the same policy on both builds: the autopilot's aim and fire, never a dash or jet, and it **stands while any enemy is in sight** (it walks the route only when nothing is). The round-1 camper (and the reviewer's `camperx`) stood only while firing, so it took the autopilot's new sidesteps out of sprint lanes and stomp and hurl rings: on head it dodged the new moves. With that policy, head round 2 measured camper L1 218 s mean, 2 of 10 dead before wave 4, 63.9 armour/min (main 131 s, 6 of 10, 102.6), which is the persona dodging, not the drones.

| Persona | Level | Build | Mean time (s) | Armour lost / min | Died | Died before wave 4 | Mean end wave | Longest quiet with enemies, max / mean (s) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| camper | 1 | main | 108 | 106.6 | 10 of 10 | 8 of 10 | 2.6 | 41.2 / 18.1 |
| camper | 1 | head | 120 | 111.0 | 10 of 10 | 8 of 10 | 2.6 | 43.9 / 16.1 |
| camper | 3 | main | 36 | 208.5 | 10 of 10 | 10 of 10 | 1.8 | 31.5 / 6.8 |
| camper | 3 | head | 51 | 195.8 | 10 of 10 | 10 of 10 | 1.7 | 34.5 / 8.7 |
| ace | 1 | main | 332 | 24.1 | 9 of 10 | 1 of 10 | 4.5 | 38.6 / 26.4 |
| ace | 1 | head | 352 | 23.2 | 9 of 10 | 0 of 10 | 4.6 | 44.2 / 23.8 |
| ace | 3 | main | 290 | 37.0 | 9 of 10 | 4 of 10 | 3.6 | 48.5 / 29.3 |
| ace | 3 | head | 283 | 48.0 | 9 of 10 | 4 of 10 | 3.4 | 48.4 / 28.0 |
Per seed (outcome, wave, seconds):

- ace L1 head: s1 dead w5 556 s, s2 dead w4 314 s, s3 dead w5 357 s, s4 dead w4 297 s, s5 dead w5 452 s, s6 dead w5 334 s, s7 dead w5 375 s, s8 dead w4 178 s, s9 dead w4 237 s, s10 extracted w5 419 s
- ace L1 main: s1 dead w5 424 s, s2 dead w5 408 s, s3 dead w5 400 s, s4 dead w4 217 s, s5 dead w3 232 s, s6 dead w5 343 s, s7 extracted w5 394 s, s8 dead w4 205 s, s9 dead w4 313 s, s10 dead w5 384 s
- ace L3 head: s1 timeout w5 600 s, s2 dead w2 94 s, s3 dead w4 224 s, s4 dead w4 223 s, s5 dead w4 433 s, s6 dead w2 40 s, s7 dead w4 379 s, s8 dead w2 181 s, s9 dead w5 482 s, s10 dead w2 172 s
- ace L3 main: s1 extracted w5 482 s, s2 dead w2 203 s, s3 dead w4 262 s, s4 dead w4 269 s, s5 dead w5 399 s, s6 dead w3 177 s, s7 dead w4 391 s, s8 dead w2 144 s, s9 dead w5 444 s, s10 dead w2 132 s
- camper L1 head: s1 dead w2 49 s, s2 dead w3 157 s, s3 dead w4 334 s, s4 dead w2 53 s, s5 dead w2 65 s, s6 dead w3 139 s, s7 dead w2 60 s, s8 dead w1 22 s, s9 dead w3 129 s, s10 dead w4 197 s
- camper L1 main: s1 dead w2 35 s, s2 dead w2 96 s, s3 dead w4 203 s, s4 dead w2 54 s, s5 dead w3 140 s, s6 dead w3 150 s, s7 dead w3 126 s, s8 dead w1 24 s, s9 dead w4 202 s, s10 dead w2 53 s
- camper L3 head: s1 dead w1 21 s, s2 dead w2 33 s, s3 dead w3 194 s, s4 dead w2 34 s, s5 dead w2 81 s, s6 dead w2 26 s, s7 dead w1 38 s, s8 dead w1 19 s, s9 dead w1 31 s, s10 dead w2 30 s
- camper L3 main: s1 dead w1 21 s, s2 dead w2 33 s, s3 dead w2 48 s, s4 dead w2 34 s, s5 dead w2 29 s, s6 dead w2 27 s, s7 dead w2 83 s, s8 dead w1 18 s, s9 dead w2 34 s, s10 dead w2 30 s
**Read:** the camper now loses armour about as fast as on main at level 1 (111 against 107 a minute) and a little slower at level 3 (196 against 209). It is not clearly faster: the plan's bar ("at least twice as fast", "dies before wave 4 on most seeds") is met for the second half only (8 of 10 at L1, as main). The ace is unchanged at level 1 and loses about 30% more armour a minute at level 3 (48 against 37), the same survival.

## Controlled probes (no persona)

- **A still pilot** (autopilot aim and fire, no move at all, armour set huge), `DevJumpWave`, 90 s, seeds 1 to 10, damage taken mean: L1 wave 2: main 23.3, head 24.0. L1 wave 3: main 132, head 179 (+36%: rams 46 to 108, the sprint). L3 wave 2: main 466, head 471. L3 wave 3: main 461, head 420 (orbs 296 to 201, rams 161 to 197).
- **Four drones at a still mech** (seed 4's crossing and two more spots, 30 s each): orbs fired L1 main 142, head 130; L3 main 194, head 170; hit rate 92% against 88 to 89%. Ready drones on head wait about 5 ticks per orb for the 0.35 s start spacing (on main none wait). That spacing is the squad's remaining cost, 8 to 12% of the orbs at a still mech.
- **`SquadFireGap` 0.2 (not set, for the architect):** camper L1 127 armour/min (main 107, +19%), 114 s mean, 8 of 10 before wave 4; L3 203 (main 209).
- **A walker against a still mech** (open street, 40 s, hits): from 40 m first hit at 6.7 s on head (main 13.2), 12 hits (10); from 60 m 16.3 s (21.7), 8 hits (7).

## The level-3 boss under the autopilot

Seeds 1 to 20, wave 5 jumped to, autopilot (not god): the boss reached phase 3 on **8 of 20** on main (2, 5, 8, 9, 10, 12, 16, 19) and **2 of 20** on head (16, 19). `HardlightEnemyTests.Autopilot_AtLevelThree_FightsTheWaveFiveBoss_AndTheLogShowsAllThreePhases` is a coverage test of the three phases, so its pilot is now god (seeds 1 to 6, as before); the difficulty is this line. Game-feel judges "still falls on some seeds".

## The QA1 quiet gap (not loosened)

`HardlightQA1Tests.TheAutopilotOnSeed5Level1_NeverGoesQuietForMoreThan30Seconds_WithEnemiesAlive`: main 25.8 s, round 1 36.4 s, round 2 **38.5 s** (fails). Worst quiet with enemies alive, autopilot, level 1, seeds 1 to 8: round 2 20.2, 37.6, 19.1, 16.1, 38.5, 32.0, 38.9, 31.7 (mean 29.3 s); main 34.3, 26.6, 11.1, 18.8, 25.8, 22.6, 28.5, 14.8 (mean 22.8 s). Every long gap is Marked hunters on the x = 137 viaduct: drones follow the flow field at viaduct height (y 16 + hover) and walkers walk it at y 16, out of the mech's sight, as on main (main seed 1, 34.3 s, is the same pattern). No drone is in cover in any of them (Marked drones leave the squad). Open for the architect (Marked hunt pathing is outside the plan).

**Round 3 (architect's fix, not a loosened test):**
- **Change:** a Marked hunter counts as near only within `StragNear` 35 m horizontally and `StragNearDy` 10 m in height. `StragStall` is now 18 s (was 25), and `SquadFireGap` is 0.2 (orchestrator, `ff1c375d`).
- **Result:** worst quiet with enemies alive, autopilot, level 1, seeds 1 to 8:

  | Seed | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | Mean |
  | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
  | Round 3 (s) | 20.2 | 13.7 | 19.1 | 11.3 | 15.8 | 13.4 | 19.4 | 20.0 | **16.6** |
  | Main (s) | 34.3 | 26.6 | 11.1 | 18.8 | 25.8 | 22.6 | 28.5 | 14.8 | 22.8 |

  All eight are under 30 s, and the QA1 quiet test passes.
