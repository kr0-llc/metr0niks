# Playtester report, 2026-11-03 (run 2)

Build: main at 221e875 (dev build `Hardlight-Dev-Win64` for the hands-on and scenarios; release build `Hardlight-Win64` checked to launch). Single player. Passes 1 and 2: 36 headless runs in `feedback/synthetic/qa/runs2/` (run 1 stays in `runs/`). Pass 3: 25 kept screenshots in `art/hardlight/playtest/2026-11-03-run2/` (drive and scenario scripts in its `scenarios/` folder).
Bots are not humans. The kiter never fires and never leaves wave 1; the ace is a decent mover, not a good one.

## Verdict

- **Level 1: hard for the bot, probably about right for a human.** Ace extracts 1 of 6 (run 1: 4 of 6), 4 deaths in wave 5 to walker rams and orbs. The kiter is unchanged: 3 of 6 live to the 240 s cap.
- **Level 3: about right to hard** (ace 1 of 6, same as run 1). **Level 5: too hard** (1 of 6, was 0 of 6; seed 8 still dies in 56 s). A pure mover still beats everything only because it never meets walkers, snipers or ticks: orbs are 100 % of kiter damage on every level.
- **Go/no-go for itch: NO-GO until QA-1 (a wave that never ends) is fixed; then GO as a prototype.** Details at the end.

## What improved since run 1

- Camera: none of the frames I kept shows the mech hidden behind a wall; it now pulls in close (`18`) but still fills the view with a wall in boss frames (`20`).
- Q card no longer under SCRAP; pod labels no longer sit on the Bandwidth line or the cards (`16`, `21`). Copy resume code is readable and shows its code (`02`, `24`).
- First-raid tips fade (the key line is gone in the boss scene). Far enemies show outlines and silhouettes at 40 to 60 m (`13`), not grey smudges.
- Boss at 900 HP: about 55 s on autopilot (run 1: under 30 s); phases and weak windows fire (`BossWeak` 1 to 6 per run, boss down in all 12 runs that reached it).
- New and good: Ping on R draws yellow ink marks readable through walls (`09`, `10`); Blackout turns drones solid black and they drop (`11`, `12`; 9 of 10 off on a 30 m cast, 6 of 10 on a 15 m cast).
- Level 5 seed 4 lasted 200 s (run 1: dead at 51 s). Dodgeable share of ace damage fell from 0.86 to 0.70 at L5: boss and collapse hits are not telegraphed enough.

## Numbers

Kiter (never fires, cap 240 s; identical to run 1: deterministic, wave 1 drones only):

| Level | Alive at cap | Life s median (min-max) | Armour lost to orbs per run | Dodgeable | Dashes / run | Moving share |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 3 of 6 | 214 (124-240) | 85 | 0.9 | 176 | 1.0 |
| 3 | 0 of 6 | 84 (48-180) | 93 | 1.0 | 99 | 1.0 |
| 5 | 0 of 6 | 128 (53-206) | 109 | 1.0 | 154 | 1.0 |

Ace (kiter feet, aimed fire, heavy, Ping, Blackout, cap 600 s), run 2 (run 1 in brackets):

| Level | Extract | Dead / timeout | Time s median | Armour lost shot / ram / collapse | Dodgeable | Perfect / miss | Bandwidth earned / spent | Longest idle, enemies alive |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 1 of 6 (4) | 4 / 1 (1 / 1) | 436 (375) | 56 / 47 / 0 (40 / 36 / 0) | 1.0 | 11 / 16 | 125 / 79 | 158 s (121) |
| 3 | 1 of 6 (1) | 5 / 0 (3 / 2) | 361 (340) | 55 / 52 / 5 (70 / 27 / 20) | 1.0 | 15 / 14 | 213 / 154 | 74 s (119) |
| 5 | 1 of 6 (0) | 5 / 0 (5 / 1) | 332 (237) | 55 / 53 / 35 (60 / 21 / 20) | 0.70 | 14 / 15 | 238 / 210 | 77 s (177) |

By cause, mean armour per run: L1 walker ram 44, orb 37, sniper lock 7. L3 orb 43, walker ram 36, sniper lock 8. L5 orb 29, boss (near and ram) 39, walker ram 22, sniper lock 18, bulwark bash 8.
Events per run (L3): 18 sniper hops, 8 crouch tells, 5.8 ticks latched and 5.8 shaken off: the ace never lets one detonate.

## Combat and difficulty findings

1. **High, QA-1: a wave can stall for 7 minutes.** `runs2/ace-5-L1.json`: wave 4 uncleared from 177 s to the 600 s cap, 0 damage taken, 9 sniper hops, longest quiet gap with enemies 158 s. The player sees "N LEFT" and nothing happens. Fix: `RaidSniper.cs` and `stragglerRecall` in `RaidEnemies.cs`; `HlRoster.SniperGiveUp` 12 to 8 and a hop cap per sniper.
2. **High, QA-2: level 5 wave 2 can still end in under a minute.** `ace-8-L5.json` dead at 56 s: orbs 55, sniper lock 26 (run 1 seed 8: 58 s). Fix: `HlRoster.SniperLockAt` 0.35 to 0.5 at level 5, or no snipers in wave 2.
3. **Medium, QA-3: level 1 got harder for the ace.** 4 of 6 died in wave 5; walker ram is the top source (44 per run, all telegraphed). L1 is the teaching level. Fix: `HlTune.WalkerCooldown` 1.5 to 2.0 and `WalkerTell` 0.5 to 0.7 at level 1 only; confirm with a human first.
4. **Medium, QA-4: boss and collapse damage are not telegraphed.** L5 seeds 4, 5, 9 lost 54 to 60 armour "near the boss" (dodgeable 0.31 to 0.42); seed 9 took 120 from collapses. Fix: a ground marker before a slam and before a street collapse (`RaidBoss.cs`, `RaidCombat.cs`).
5. **Medium, QA-5: ticks cost heat, never armour.** The ace shakes off every latched tick; in the hands-on one detonation took heat 0 to 59 (`14`, `15`). The tell is good (red tint, ring under the mech) but the stake is a lockout. Say so in the briefing or add armour damage (`RaidTick.cs`).
6. **Low, QA-6: dead time with enemies alive is still 24 to 56 s median** (L1 56 s). Fix: `HlTune.MarkedRange` 18 to 30.

## UI and UX findings

1. **Medium, UX-1: Netsight hand cards are tied to the mech marker.** Pan or zoom out and they vanish (`08`); no Bandwidth number anywhere in Netsight (only costs and "READY 20" on Ping); no Blackout radius preview at the zoomed-out cursor; a real mouse cast was not confirmed (injected click). Fix: `NetsightView.cs`, dock the hand and a Bandwidth bar to the screen edge and always draw the radius ring. Breaks: perceivable, interpretable.
2. **Medium, UX-2: no boss health or phase bar** (`19`: only "9 LEFT"); weak windows are not echoed by the HUD. Fix: a bar plus a "WEAK" flash in `HlHud.cs`.
3. **Medium, UX-3: the camera still fills the frame** with a wall (`20`, dev `cam far`) or the mech's fist (`18`). Fix: `ChaseCamera.cs`, clamp the near distance and fade occluders.
4. **Medium, UX-4: garage clipping persists:** the Netsight hand heading runs under the panel and "PICKED." is cut (`02`).
5. **Low, UX-5: a translucent grey strip behind "PODS 2"** crosses the right of every raid frame (`05`, `20`) and the Netsight map (`06`).
6. **Low, UX-6: Netsight labels pile up** ("PINGED 8s" over "SNIPER" and "WALKER", "REPAIR" printed twice, `07`); the legend covers the map's right edge.
7. **Low, UX-7: the title Resume box is a default grey IMGUI box** that overlaps the panel edge (`01`); the key line shows "HOUSE AIM" for "MOUSE AIM" at small size (`04`).
Checked yes: pink 0 in METR0NIKS; Extract or Overtime prompt (`23`) and report (`24`) are clear; refusals say why; WASD pan works (`07`); the release build launches, exit 0, 0 error lines, no console (`25`).

## Feel findings (game-feel terms)

- **Blackout is the best cast in the game:** wind-up (banner), a black cage, drones go solid black then drop; mechanical, audiovisual and emotional layers align (`11`, `12`). Keep it.
- **Ping:** feedback is timely (marks the frame it is pressed) and the chip counts down ("coming 2.4 s"); stills cannot show sound or hit-stop, so those stay unchecked.
- **Tick latch:** a good tell (red tint, ring), then a heat spike with no armour loss: a big audiovisual cue with little stake, "all flash, little substance". Dead time of 24 to 56 s median with enemies alive is a quiet gap that breaks escalation.
- **Boss:** 55 s is a fair length, but without a bar the player has no agency over phases; the weak window is a tell the HUD does not echo.
- **Sniper:** the laser line is readable and the crouch tell exists (8 per run); the leap is confirmed by events and one airborne frame (`17`), not by a clean still.

## Best and worst moment

- **Best:** Blackout on a drone pack, `12-blackout-drones-falling.jpg`.
- **Worst:** a 7-minute wave 4 with nothing to shoot (`ace-5-L1`), and a boss frame filled by a wall (`20-boss-camera-in-wall.jpg`).

## What to tune (suggestions only, none applied)

| Knob | Now | Try | Why |
| --- | --- | --- | --- |
| `HlRoster.SniperGiveUp` | 12 | 8, plus a hop cap | QA-1 |
| `HlRoster.SniperLockAt` | 0.35 | 0.5 at L5 | QA-2 |
| `HlTune.DroneShotSpeed` / `DroneFireEvery` | 10 / 2.2 | 12.5 / 1.8 at L3+ | kiter damage is all orbs, 90 to 100 % seen coming |
| `HlTune.WalkerTell` / `WalkerCooldown` | 0.5 / 1.5 | 0.7 / 2.0 at L1 | QA-3 |
| `HlTune.MarkedRange` | 18 | 30 | QA-6 |

## Go/no-go for an itch push

**NO-GO now, one blocker:** QA-1 (stalled wave, 7 minutes, no damage). With it fixed: **GO** as a prototype. Ship QA-2 to QA-6 and UX-1 to UX-7 as known issues; fix first, in order: UX-1 (Netsight hand and Bandwidth), UX-2 (boss bar), QA-2. Before the push a human should play level 1 once (QA-3) and try the mouse wheel and a real Netsight cast (not checked).

## Not checked

Mouse-wheel zoom and a real mouse Netsight cast, Bulwark from behind (autopilot killed it in one second), co-op, sound, outline flicker over time, a clean sniper-leap still, the boss weak-window HUD, the release build past 35 s.
