# Warden at the Foundry Uplink: health probe (GDD-D187, 2026-11-23)

Plan: BOARD "Warden at the Foundry Uplink: plan" (tuning). Start values `HlWarden` hull 3000, legs 850, platforms 450 (from 3900 / 1550 / 600); at alert 2 the Warden's health is x0.9 (walker growth x1.2, boss ease x0.75). Rule: move only `LegHp`, by at most 20%, if off target. Target: a pair breaking the legs in about 100 s, solo median under 4 min, hull only clearly slower than parts.

Probe: `HardlightWardenMeasure.KillTimes_FoundryUplink_Level2` (Explicit; EditMode, Editor, Mono). The op-2 Uplink spec (`OpFlow.FoundryUplink(2)`, district seed `HlTune.Seed`), wave 4 cleared, the real activation and staged landing, minors removed, god on. Scripted PilotInput: walk to 24 m, hold the light gun on the target. "parts": riders, then the nearest leg, then the hull; "hull only": the hull. Kits: the starter, and an op-2 kit (`QaOpRun.LoadoutFor(Ace, seed + 500 i, 2)`, the optimizer garage at level 2). Seeds 1 to 6, cap 400 s. Times from the landing.

## Results (medians over 6 seeds)

| LegHp (alert 2) | Kit | Plan | Pair kill | Pair four legs | Solo kill | Solo four legs |
| --- | --- | --- | --- | --- | --- | --- |
| 850 (765) | starter | parts | 77.8 s | 61.3 s | 162.6 s | 125.7 s |
| 850 (765) | starter | hull only | 214.4 s | - | none within 400 s | - |
| 850 (765) | op-2 | parts | 68.6 s | 57.6 s | 159.6 s (max 200.9) | 125.3 s |
| 850 (765) | op-2 | hull only | 151.4 s | - | 345.9 s | - |
| **1020 (918), shipped** | starter | parts | 87.3 s | 71.1 s | 185.0 s | 148.3 s |
| 1020 (918) | starter | hull only | 214.2 s | - | none within 400 s | - |
| 1020 (918) | op-2 | parts | 77.8 s | 67.4 s | 182.7 s (max 235.7) | 147.9 s |
| 1020 (918) | op-2 | hull only | 156.3 s | - | 345.9 s | - |

## Decision

850 broke a pair's legs in about 60 s, well short of about 100 s, so `LegHp` went up the full 20% to 1020 (918 at alert 2). That gives about 70 s: still under the target, but the plan allows no more than 20% and no other number may move. Solo median 185 s (op-2 worst seed 236 s) stays under 4 min; hull only stays clearly slower (pair 214 s, solo never within 400 s with the starter). Open for game-feel and kr0: a longer pair fight needs a bigger leg change or hull change than this pass may make. Raw probe text: `2026-11-23-foundry-warden.txt`.

## Solo survival under the hull (2026-11-24, after the safe-spot shade and the part pips, 713752af)

Probe `HardlightWardenMeasure.SoloSurvival_UnderTheHull_Op2Kit_FoundryUplink` (Explicit): the op-2 Uplink at alert 2, solo, **no god, adds in**, an op-2 kit (QaOpRun Ace, level 2) at full 100 armour (best case; a real op carries armour from the earlier steps). The pilot stands under the hull's centre (within 3 m).

| Plan | Seed 1 | Seed 2 | Seed 3 | Wins |
| --- | --- | --- | --- | --- |
| parts only (riders, legs, hull) | dead 31.6 s | dead 36.8 s | dead 37.8 s | 0 of 3 |
| adds within 45 m first, then parts | dead 67.3 s | dead 40.3 s | dead 39.4 s | 0 of 3 |

All the damage is shots (106 a run; 24 ram on seed 1), with 1 to 4 drones and 2 walkers alive near the pilot at death; no leg broke and the hull lost 8 to 17 % before the death. Under the hull the riders cannot see, but the adds keep coming: the view-only fix (the shade, the Krew line) does not make the solo fight survivable. Tuning (RiderGap, the rider lock, leg health, the adds' cap or cadence in a solo boss wave) is kr0's call.

## GDD-D200 solo add tuning (2026-11-24, kr0: "Fewer adds in a solo boss fight")

Same probe, plan: under the hull, adds in reach first (one within 20 m is turned on), then the nearest leg, then the hull. Adds tallied by arrival.

| Solo Warden adds (cap, first, gap; patrols; trickle) | Wins | Deaths / wins (s) | Notes |
| --- | --- | --- | --- |
| today (cap 4, 3 s, 20 s; patrols in; trickle every 8-ish s) | 0 of 3 | dead 39.4 to 67.3 | all damage the adds' shots |
| cap 2, 3 s, 35 s, no early refill | 0 of 3 | dead 62.4 to 122.7 | walkers' rams now half the damage |
| cap 1, 3 s, 45 s | 0 of 3 | dead 140.4 to 155.1 | a walker every 24-32 s: the charge trickle, not the groups |
| cap 0 (no adds, bound) | 3 of 3 | wins 137.6 to 156.9 | only the hull's collapse (30) |
| **cap 1, first 100 s, gap 45 s, no patrols, the trickle on the same clock (shipped)** | **3 of 3** | **wins 137.6, 138.1, 156.9** | one walker at 135 s; lowest armour 70; no death in the first 60 s |
| the same with the first at 60 s | 0 of 3 | dead 117.6 to 127.1 | a walker at 90 s rams the probe pilot under the hull (71) |

The probe pilot cannot fight off a walker under the hull, so a human is likely better off than these numbers; 100 s keeps the shipped fight at kr0's bar (2 of 3, no death in the first 60 s) with margin.
