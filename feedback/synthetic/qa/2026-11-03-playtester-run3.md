# Playtester report, 2026-11-03 (run 3, the bigger district)

Build: main at 86cf674 (district 400x336 m), dev build `Hardlight-Dev-Win64` built clean (238 MB, 0 errors). Single player.
Pass 1 (kiter, seeds 4-9, levels 1/3/5): 18 runs in `feedback/synthetic/qa/runs3/kiter-*`. New snag pass (`unity/Assets/Hardlight/Tests/QA/QaSnagTests.cs`): 36 raids in `runs3/snag-*`. Pass 3: 13 kept screenshots in `art/hardlight/playtest/2026-11-03-run3/` (scenarios in its `scenarios/`). No ace pass this run (not in the brief).
Bots are not humans; stills cannot show flicker over time or sound.

## Verdict

- **Not too easy to kite: as hard as run 2, and the kiter still dies to orbs.** L1 4 of 6 live to the 240 s cap (run 2: 3), L3 0 of 6 (median 139 s, run 2: 84 s), L5 0 of 6 (median 74 s, run 2: 128 s). Dodgeable share 1.0 everywhere; the kiter never leaves wave 1, so a pure mover never meets walkers, Bulwark or boss.
- **Snags: walkers are fine, the boss is not.** Bait test (mech standing, 18 boss drops): the boss wedged 6 s or more in 10 of 18, Bulwark 5 of 36, walker 2 of 90. The unstick rule recovers them, so no wave stalls, but the boss is slow to arrive.
- **Go/no-go for itch: NO-GO on one blocker, UX-1 (the Netsight cast cursor is clamped to 190 m on a 400x336 m map).** After that, GO as a prototype.

## Numbers (kiter, never fires, cap 240 s; run 2 in brackets)

| Level | Alive at cap | Life s (seeds 4-9) | Median life | Orb armour lost | Dodgeable | Dashes | Closest approach m |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 4 of 6 (3) | 240, 217, 240, 240, 240, 75 | 240 (214) | 84 (85) | 1.0 | 90 (176) | 5.6 |
| 3 | 0 of 6 (0) | 58, 140, 157, 85, 139, 70 | 139 (84) | 97 (93) | 1.0 | 53 (99) | 6.6 |
| 5 | 0 of 6 (0) | 44, 74, 40, 41, 120, 183 | 74 (128) | 92 (109) | 1.0 | 36 (154) | 6.9 |

Snag pass (4 walkers, 2 Bulwarks, 1 boss and 1 walker dropped on 8 random street nodes 60-170 m from the mech, god on, 240 s; 6 seeds per level):

| Mode | Walker stuck 6 s+ | Bulwark stuck | Boss stuck | Redeploys (unstick) L1 / L3 / L5 | Arrived within 20 m L1 / L3 / L5 (of 48) |
| --- | --- | --- | --- | --- | --- |
| Bait (mech still) | 2 of 90 | 5 of 36 | 10 of 18 | 4 / 7 / 6 | 33 / 28 / 39 |
| Kite (mech moving) | 30 of 90 | 19 of 36 | 14 of 18 | 50 / 42 / 101 | 33 / 29 / 32 |

Kite redeploys mix real wedges with the straggler recall, so read bait first. Recurring wedge cells (bait, 16 m cells x,z): (80,160), (128,96), (0,192), (144,272). Mean path speed including standing: walker 3.0, Bulwark 2.4, boss 2.1 m/s.

## Combat and difficulty findings

1. **Medium, QA-1: the boss wedges on the new map.** 10 of 18 bait drops stood still 6 s+ while hunting, in the same cells on L1, L3 and L5 (about 88,168 / 104,80 / 144,272). Only 2, 1 and 4 of 6 reached the mech in 240 s. Fix: look at the nav around those cells or give the boss a wider clearance check (`RaidEnemies.cs` boss movement, `Nav.cs`). I did not catch a wedge in a still: the boss is off screen in `07`/`08`.
2. **Medium, QA-2: Bulwark wedges on 14 % of drops** (5 of 36), twice on the deck level (y 15) near (104,256) and (116,334). Same fix path as QA-1.
3. **Low, QA-3: a mover meets almost nothing.** Walkers need about 100 s to cross to a standing mech (median arrival L1 107 s, L3 101 s, L5 88 s from 60-170 m). A mover that never fires is still hurt only by orbs (100 % of its damage). Not easier than run 2, but the same hole: walkers need pressure (`HlRoster` spawn distance, `pickSpawn` nearer a mover) so that kiting costs something.
4. **Low, QA-4: kiter L5 got harder (74 s vs 128 s)**; 4 of 6 dead before 75 s to orbs; the 26 m clear lane under the deck gives drones clean lines. Watch L5 wave 1 with a human.

## UI and UX findings

1. **High, UX-1: the Netsight cursor is clamped to 0-190 m.** `HlInput.cs:66`: `c.x = Mathf.Clamp(c.x, 1, 190); c.z = Mathf.Clamp(c.z, 1, 190);` on a 400x336 m district. Blackout, Decoy and Supply cannot be cast east of x 190 or south of z 190, roughly 60 % of the map. Found in code; I could not drive the locked mouse to confirm in Play. Fix: clamp to `RaidGen.L` and `RaidGen.D`. Breaks agency: a cast that silently goes nowhere.
2. **Medium, UX-2: Netsight pans into a black void.** WASD pan reaches 240 m from the mech (`ChaseCamera.NetPanMax`), past the edge of the district (`04`): only a lone blue cursor diamond and edge arrows show where the map is. Fix: clamp the pan to the district or draw its edge.
3. **Medium, UX-3: the mouse wheel did not zoom in my injected test** (`02` equals the start frame); `-` and `=` do (`05`, `06`). Probably the injection, not the build (run 2 could not confirm it either): a human must try the wheel.
4. **Low, UX-4: pod labels drift over other HUD.** "REPAIR 0.2" prints on the CONTRACT card (`10`) and "REPAIR" is doubled ("REPAIRPAIR", `08`).
5. **Low, UX-5: the translucent grey strip behind "PODS 2" is still there** on every raid frame (`07`, `10`, `11`) and on the map; the Netsight legend still covers the east edge of the map (`06`).
6. **Low, UX-6: the far camera hides the mech under the deck** (`07`): reticle and signs, no mech, boss off screen. Fix: `ChaseCamera.cs` occluder fade.

Checked yes: boss health bar with phase pips exists (`07`); hand cards and a BANDWIDTH 100/100 bar stay docked while panning (`03`); the cast preview says "2 INSIDE" (`05`); legend, N compass and "90 M" scale are readable.

## Netsight at the new size

Reads well zoomed out to the whole district (`06`): avenue deck with amber trusses, enemies as red icons with orange smears, pods and pillars readable, all 400 m visible. A dark ellipse (fog-like shadow) dims the middle band, but pods and walkers stay readable on it; fog does not hide enemies. Pan works (`03`). Problems: UX-1 to UX-3 and UX-5.

## Ink look on the streets (look pass 7)

- A walker at 12 m is clearly readable: pale grey body, thick ink outline against a blue facade (`09`, `13`). The mech silhouette read against every facade I shot.
- Facades are busier (many neon signs, stacked air-conditioners) but nothing swallowed the mech. At 60-90 m enemies are small red dots on roofs (`11`); I could not tell kinds apart at that range. Floor debris (big pale paper sheets) is noisy and close in value to the pale reticle ring; it never hid an enemy in my frames.
- Flicker: frames 0.2 s apart in a frozen scene differ in 4.9 % and 2.6 % of mid-screen pixels (line boil); no strobing seen, but stills cannot rule flicker out. Needs one human look.

## Feel findings

- **Walkers and Bulwark path fine on streets** (2 of 90 and 5 of 36 wedged in bait): no "stuck on a building" moments for the common enemies.
- **Boss:** the new bar and phase pips give agency over phases (`07`); the boss must also arrive (QA-1), else a quiet gap before the fight.
- **Netsight:** a clear tell-and-cost layout (cost chips, Bandwidth, inside-count preview) that suits the perception-action cycle; UX-1 breaks the action half on the east and south.

## Best and worst moment

- **Best:** the zoomed-out whole-district Netsight map with the "2 INSIDE" preview, `06-netsight-whole-district.jpg`.
- **Worst:** panning off the map into black with nothing to orient by, `04-netsight-pan-into-void.jpg`.

## What to tune (suggestions only, none applied)

| Knob | Now | Try | Why |
| --- | --- | --- | --- |
| `HlInput.cs` cursor clamp | 190 | `RaidGen.L` / `RaidGen.D` | UX-1 |
| `ChaseCamera.NetPanMax` | 240 | district bounds | UX-2 |
| Boss clearance or nav near the wedge cells | n/a | check cells above | QA-1 |
| `HlTune.DroneShotSpeed` / `DroneFireEvery` | 10 / 2.2 | leave | kiter damage is all orbs and dodgeable |

## Go/no-go for an itch push

**NO-GO until UX-1 is fixed** (more than half the map cannot be cast on). With it fixed: **GO** as a prototype. Ship QA-1 to QA-4 and UX-2 to UX-6 as known issues; fix UX-2 then QA-1 first. A human should try the mouse wheel and a real cast at x > 190 (not checked).

## Not checked

Ace pass this run, wheel zoom, a real mouse cast, a still of a wedged boss, flicker over time, sound, co-op, the release build.
