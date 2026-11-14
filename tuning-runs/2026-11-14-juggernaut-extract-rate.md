# 2026-11-14 Juggernaut extraction boss: autopilot extract rate (slice S)

Plain `HlAutopilot` (no pods, no dodge beyond orbs and, after S, the thrown drone's ring), seeds 1 to 20, `TheAutopilot_ExtractRate_Seeds1To20` (level 1 solo) and `TheAutopilot_ExtractRate_Level3Pair_Seeds1To20` (level 3, two pilots, starter loadouts), both in `HardlightExtractTests` (Explicit, run by name). Target (plan fun criterion e): level 1 solo not under 4 of 20, level 3 pair not under 6 of 20.

## Before (main c5cfe779: 30 m zone, Elite at wave 5 for level 1 and 2, Juggernaut at wave 3 and 5 from level 3, walk 2.18 m/s, no throw)

| Run | Extracted | Extracted seeds |
| --- | --- | --- |
| Level 1 solo | **7/20** | 1, 2, 5, 7, 12, 13, 14 |
| Level 3 pair | **5/20** | 6, 8, 11, 15, 19 |

Level 1 solo losses: 10 died in the boss phase at 0% (3, 4, 6, 8, 9, 10, 15, 16, 19, 20), 3 in the charge (11 at 54%, 17 at 48%, 18 at 4%). Level 3 pair: 8 in the boss phase at 0%, 7 in the charge.

## After (slice S: 45 m zone grown over 9 s, Juggernaut at wave 5 on every level eased x0.5 and x0.75 at levels 1 and 2, walk 5.46 m/s, gallop, charge 12.7 m/s, drone grab and throw)

| Run | Extracted | Notes |
| --- | --- | --- |
| Level 1 solo, 45 m | **11/20** (was 7) | seeds 7, 8, 9, 11, 12, 13, 15, 16, 17, 18, 20; boss life avg 30 s (activation to its death); 7 losses in the charge (best 64%) and 2 in the boss phase (5, 19) |
| Level 3 pair, 45 m | **2/20** (was 5) | seeds 3 and 6; 17 of 18 losses at 0% in the boss phase (the boss fight kills the pair: 3 to 9 rams a raid at 32 x 1.16 against 100 armour); boss life avg 87 s when it died. **Under the target of 6/20** |

Target (plan criterion e): level 1 solo not under 4 of 20: met (11). Level 3 pair not under 6 of 20: **not met (2)**. Not retuned (the brief says report, do not silently retune the boss). The knob I would turn first: `HlRoster.BossEase` for levels 3 to 5 from 1.0 to about 0.8, the same lever that makes level 1 work (a shorter fight takes proportionally fewer rams); the second: `BossDmg` 32 back toward 28 or `BossCooldown` 1.8 back toward 2.2 for levels 3 and up; the third: `BossSpeed` 5.46 down to about 4.5. The autopilot never uses a Perfect to stagger, dodges a charge only by its tell-dash, and takes no pods, so a human pair is better placed than 2 of 20, but the number is the criterion. A tuning experiment with `BossEase(3)` 0.8 was not run (the lead said not to retune silently).

### EX-3: the zone size sweep (the hold a timer at 45 m?)

The same raids with the zone cut to 30 m or 40 m (`Raid.Level.ExtractR`, the generator's 94 m pad kept; the autopilot's staying-in radii scale with `Raid.ZoneFull`):

| Zone | Level 1 solo | Level 3 pair | Charge damage per raid (solo / pair) |
| --- | --- | --- | --- |
| 30 m | 9/20 | 2/20 | 40 / 7 |
| 40 m | 13/20 | 2/20 | 38 / 11 |
| 45 m | 11/20 | 2/20 | 37 / 9 |

Read: 30, 40 and 45 m are inside each other's noise (9, 13, 11 of 20) and the damage taken in the charge does not fall as the zone grows (40, 38, 37), so the 45 m zone does not turn the hold into a timer for this autopilot: kept at 45 m, no 40 m fallback, trickle unchanged. The pair never reaches the charge, so it does not test the question.

### EX-2: mech weight (top speed 8 / (1 + 0.004 x (W - 100))), level 1 solo, seeds 1 to 10

| W | Top speed | Extracted | Boss life avg | Charge damage |
| --- | --- | --- | --- | --- |
| 60 | 9.52 m/s | 3/10 | 28 s | 35 |
| 100 | 8.00 | 3/10 | 31 s | 31 |
| 130 | 7.14 | 1/10 | 38 s | 18 |
| 160 | 6.45 | 1/10 | 33 s | 8 |

Rule applied (`Raid.bossSpeed`): the boss never goes faster than the nearest mech's own top speed (floored at its 5.46 walk, capped at `BossMaxSpeed` 8.4), so a heavy build is not outrun by the gallop and a light one is not caught except by a charge. Cost: at the default mech (8 m/s) the enraged gallop is 8.0 m/s, not 8.4. Heavy builds extract less here because they dodge and kite the wave-5 adds worse, not because the boss is faster than them (it cannot be).

### Throws (EX-5) and Bandwidth (EX-4)

Throws per raid: 0.3 at level 1 solo (the autopilot shoots drones first, nearest first, and the throw needs a drone within 16 m of the boss; the cooldown is 9.8 s there), 1.1 at the level 3 pair; lob hits on a mech 0.0 and 0.2 a raid. The plan's "4 to 6 throws a raid" was not reached by this autopilot; a human who leaves the drones alone will see more. The 12 m check applies to the throw's target only (a test). EX-4: the printed Bandwidth is the mech's meter at the end of the raid and it sat at its cap (100) in every raid but three, so the +40 for the boss kill at levels 1 and 2 is invisible in this sweep; not changed.

## Retune (coordinator's decision, 2026-11-14): only these knobs, in this order, stop at level 3 pair 5/20 with level 1 solo at least 4/20

Each row is cumulative (the earlier steps stay), 20 seeds, plain autopilot, 45 m zone. Walk 5.46, gallop 7.4 with the EX-2 cap, charge 12.74, tell range 30, the throw numbers and the D105 block rules were not touched.

| Step | Knob | Level 1 solo | Level 3 pair | Pair boss life avg | Pair charge damage |
| --- | --- | --- | --- | --- | --- |
| 0 | first cut (cooldown 1.8, dmg 32, ease 1.0 at levels 3 to 5) | 11/20 | 2/20 | 87 s | 9 |
| 1 | `BossCooldown` 1.8 to 2.2 | 8/20 | 1/20 | 66 s | 13 |
| 2 | `BossDmg` 32 to 28 | 8/20 | 2/20 | 67 s | 14 |
| 3a | `BossEase` levels 3 to 5: 1.0 to 0.85 | 8/20 | **4/20** | 51 s | 25 |
| 3b | the same at the floor, 0.8 | 8/20 | 4/20 | 51 s | 35 |

Result: **the 5/20 stop was not reached** (best 4/20; 0.8 gave nothing over 0.85, so 0.85 is kept) and the allowed knobs are spent. Level 1 solo stays at 8/20 (floor 4). Final values: `BossCooldown` 2.2, `BossDmg` 28, `BossEase` 0.5, 0.75, 0.85, 0.85, 0.85. Level 1 solo went 11 to 8 between the first cut and step 1 on the same seeds (the cooldown change reshuffles every fight; 20 seeds are noisy by a few). The remaining pair losses are still in the boss phase. A further knob, if kr0 wants the pair at 5 or more: `BossSpeed` (5.46 down to about 4.5) or the wave-5 adds; neither was touched.

Round 2 re-run (after rounding the near burst and ticking a held drone's Blackout timer): level 1 solo 8/20, level 3 pair 4/20, identical to the retune rows.
