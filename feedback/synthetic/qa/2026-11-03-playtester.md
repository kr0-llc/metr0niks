# Playtester report, 2026-11-03 (first run)

Build: main at ede5887 (dev build `Hardlight-Dev-Win64`). Single player. Passes 1 and 2 are bot runs (seeds 4 to 9, levels 1, 3, 5; 36 runs in `feedback/synthetic/qa/runs/`); pass 3 is the dev build played with scripted input and 23 kept screenshots in `art/hardlight/playtest/2026-11-03/`.
Bots are not humans. The kiter is a blunt mover; a good player will dodge more than it did.

## Verdict

- **Level 1: about right to slightly easy.** The ace extracts 4 of 6 (median 386 s). The kiter, which never fires, lives to the 240 s cap in 3 of 6 runs.
- **Level 3: too hard for the bot (1 of 6 extract), level 5: too hard (0 of 6).** Deaths come from snipers, the boss, orbs and street collapses, not from walkers alone.
- **Can a mover avoid everything? No, not drones.** The kiter never lost to walkers or snipers because it never got past wave 1, but orbs alone killed it in 15 of 18 runs (L3 median 86 s, L5 173 s). Of the ace's armour loss, 85 to 97 % came from attacks it could see coming: a human will avoid more.

## Numbers

Kiter (never fires, 240 s cap; waves cannot end without kills, so only wave 1 drones were met):

| Level | Alive at cap | Life s median (min-max) | Armour lost to orbs | Hit while an orb was in view | Dashes / run | Moving share |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 3 of 6 | 240 (124-240) | 85 | 94 % | 176 | 0.97 |
| 3 | 0 of 6 | 86 (48-180) | 93 | 96 % | 99 | 0.98 |
| 5 | 0 of 6 | 173 (53-206) | 109 | 99 % | 154 | 0.99 |

Ace (kiter feet, aimed fire, heavy on near enemies, Q, R Ping, Netsight casts when safe, optimizer garage; cap 600 s):

| Level | Extract | Dead / timeout | Time s median | Armour lost shot / ram / collapse | Dodgeable | Perfect / miss | Bandwidth earned / spent | Longest idle with enemies |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 4 of 6 | 1 / 1 | 386 | 40 / 36 / 0 | 97 % | 15 / 14 | 219 / 146 | 53 s |
| 3 | 1 of 6 | 3 / 2 | 340 | 70 / 27 / 20 | 85 % | 12 / 23 | 218 / 155 | 53 s |
| 5 | 0 of 6 | 5 / 1 | 278 | 60 / 21 / 20 | 86 % | 8 / 10 | 172 / 140 | 57 s |

By cause (ace, mean armour per run): L1 walker ram 34, orb 26, sniper lock 10. L3 orb 51, sniper lock 16, boss 15, walker ram 21. L5 orb 28, sniper lock 26, boss ram 8.
"Dodgeable" = armour lost while a telegraphed attack (orb in flight, sniper laser, wound-up ram) was in view the tick before.

## Combat and difficulty findings

1. **High - Level 5 can end in under a minute.** Seeds 4 and 8 died in wave 2 at 51 s and 58 s (seed 4: sniper locks 53, orbs 30, collapse 60; seed 8: orbs 46, sniper 26, ram 58). Fix: `HlRoster.SniperLockAt` 0.35 to 0.5 at level 5 only, or hold snipers out of wave 2 (`RulesProfile.Roster`).
2. **High - Street collapse hits for 30 each and arrives in pairs.** 6 of 12 ace runs at L3 and L5 took 30 or 60 collapse damage. Players cannot tell their own rubble from the enemy's. Fix: a ground marker before a collapse lands, or 15 damage (`HlTune` collapse damage, `RaidCombat.cs`).
3. **Medium - Dead time with enemies alive.** Longest idle 120 s (L1 seed 9), 119 s (L3 seed 5), 177 s (L5 seed 9); the ace timed out at 600 s in 4 of 18 runs. Marked or perched enemies do not come to the player. Fix: `HlTune.MarkedRange` 18 to 30, shorter `SniperGiveUp` (12 to 8).
4. **Medium - A pure mover is punished, but only by drones.** Orbs are 100 % of kiter damage. Orbs hit about once per 10 to 15 s even with 100 to 170 dashes. Tune with the knobs below; do not make wave 1 harder (opening grace works).
5. **Medium - The boss falls in about 25 s.** Autopilot on the tank build, god on: boss gone before t=30 (alive in `12-boss-phase1`; the log at t=30 shows boss 0). Fix: `HlRoster.BossHp` 600 to 900. Phases were not seen (not checked).
6. **Low - Ticks cost heat, not armour.** No run lost armour to ticks, so the recorder cannot score them. Add a heat-from-ticks field to `QaRecorder`.

## UI and UX findings

1. **High - The camera hides the mech.** `17-camera-in-wall`, `14-camera-hides-mech`: the mech is behind a wall and only an X-ray circle shows. Checklist item "see mech, reticle, threat together": no. Fix: `ChaseCamera.cs` collision pull-in and a mech silhouette pass.
2. **Medium - The Q ability card is covered by the SCRAP counter** (`20-bulwark-shield-q-card-clipped`, `16-hud-pod-label-overlap`). Fix: move Q left of the card row in `HlHud.cs`.
3. **Medium - Pod labels collide with the HUD.** `16-hud-pod-label-overlap`: "OVERCLOCK 0.6" over the Decoy card; "REPAIR 19" over the Bandwidth line. Fix: clamp world labels outside the bottom HUD rect.
4. **Medium - The First Raid tip stays all raid** (still on at wave 5, `21-pod-expiry-text-perfect`) and covers the mid-right. Fix: hide after 20 s or the first kill.
5. **Medium - Copy resume code is unreadable.** Dark text on a dark button, code cut off with "AA..." (`02-garage`, `23-report-screen`); the garage Netsight-hand heading is clipped by the next panel.
6. **Medium - Enemies at 40 m or more are grey smudges** (`10-far-enemies-40-80m`, `15-sniper-laser-far`): kinds cannot be told apart. Fix: a coloured pip or brighter outline floor in the outline shader.
7. **Medium - No boss health or phase bar** (`12-boss-phase1`: only "9 LEFT").
8. **Low - Netsight.** Works: hand cards and Bandwidth visible, WASD pan and `-` zoom confirmed (`07`, `08`), refusals say why ("NOT ENOUGH BANDWIDTH", "OVERHEATED: NO DASH"). Default zoom hides most enemies (`09`: 13 left, one cluster); the legend covers the map's right side; the mouse wheel zoom did not respond to injected input (tool limit, retest by hand).
Title, briefing, Extract prompt and report are clear; the 0 in METR0NIKS is pink.

## Best and worst moment

- **Best:** the Extract or Overtime prompt (`22-extract-or-overtime`): keep 120, level 2 to 3, the Overtime risk in one line, a timer. Also the briefing.
- **Worst:** a wall-clipped camera in a fight (`17-camera-in-wall`): no mech, no enemy, just geometry, while a laser line cuts the screen.

## What to tune (suggestions only, none applied)

| Knob | Now | Try | Why |
| --- | --- | --- | --- |
| `HlTune.DroneShotSpeed` | 10 | 12.5 (levels 3+) | 94 to 99 % of orb hits were seen coming; faster orbs make dodging a skill |
| `HlTune.DroneFireEvery` | 2.2 | 1.8 (levels 3+) | movers face too little pressure from drones after wave 2 |
| `HlRoster.SniperLockAt` | 0.35 | 0.5 at L5 | two L5 runs died in wave 2 to locks |
| `HlRoster.BossHp` | 600 | 900 | boss gone in about 25 s |
| `HlTune.MarkedRange` | 18 | 30 | idle gaps up to 177 s |

## Not checked

Boss phase changes and the slam, tick detonation, sniper leap, Bulwark from behind, outline flicker over time (stills only), mouse-wheel zoom, co-op, sound, real mouse feel.
