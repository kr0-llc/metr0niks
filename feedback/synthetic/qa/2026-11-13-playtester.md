# Playtester report, 2026-11-13 (ship check: new look, Juggernaut, ticks)

Build: main at fdde7e9e, Linux development player rebuilt today (`build.sh --only linux --dev`), 1600x900 windowed, OpenGLCore, RTX 3090, audio muted, temp save dirs only.
Passes 1 and 2: kiter and ace, seeds 4-6, levels 1 and 3, 12 headless runs (`HardlightQAKiterTests`, batchmode EditMode, 0 exceptions) in `art/hardlight/playtest/2026-11-13-ship-check/runs/`.
Pass 3: 12 build runs driven by dev scenarios (timed `screenshot`, `log state`, spawns) with the sim autopilot, or with no input (mech holds still, god on) so the Juggernaut walks into the chase camera. About 470 frames captured; 18 kept plus 6 contact sheets in `art/hardlight/playtest/2026-11-13-ship-check/`.
Limits: no keyboard or mouse injection on this machine (no xdotool or Xvfb), so the build pass is autopilot plus scripted dev commands, not my hands. Stills cannot show motion, sound or flicker. Garage, briefing, title and report screens were not re-captured (see Not checked).

## Verdict

- **Moving does not avoid everything. L1 about right to hard, L3 hard.** The kiter never fires and still dies in wave 1 in 5 of 6 runs (life 34-240 s, all orbs). The ace extracts 0 of 6 (11-08: L1 2 of 6). The sim autopilot extracted L1 seed 4 at 384 s with 16.5 armour. The bots still die to things they saw coming: dodgeable share is 0.73-1.0.
- **Go/no-go for itch: NO-GO, with three view-only blockers on the Juggernaut fight (B1-B3 below).** Everything else is ready to ship as a prototype: no errors or exceptions in 12 player runs, frame rate is fine with 48 enemies, the night map reads well, the extraction loop works end to end.

## Numbers

Kiter (never fires, starter kit, cap 240 s).

| Level | Alive at cap | Life s (seeds 4, 5, 6) | Damage by source | Dodgeable | Closest m |
| --- | --- | --- | --- | --- | --- |
| 1 | 1 of 3 | 210, 240, 118 | orb 308, near-drone 7 | 0.93-1.0 | 4.9-6.9 |
| 3 | 0 of 3 | 114, 34, 84 | orb 276, near-drone 8, unattributed 8 | 0.92-1.0 | 6.7-9.7 |

Ace (kiter movement, aimed fire, timed heavies, Trace, pods; cap 900 s).

| Level | Extract | Died at wave (s) | Damage by source (sum of 3) | Dodgeable | Perfect / miss | Bandwidth earned / spent | Quiet gap with enemies s |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 0 of 3 | 5 (424), 5 (462), 2 (52) | walker-ram 244, orb 84, bulwark 7 | 1.0 | 31 / 17 (65 %) | 508 / 320 | 41, 71, 6 |
| 3 | 0 of 3 | 3 (217), 5 (378), 3 (174) | sniper 93, orb 81, walker-ram 51, collapse or unattributed 38, boss-ram 16 | 0.73-1.0 | 16 / 8 (67 %) | 566 / 365 | 59, 15, 41 |

Wave 4 clear to wave 5 start (the Get-to-Uplink walk): 144 s and 95 s (ace L1 s4, s5), 59 s (ace L3 s5), about 53 s (autopilot L1 s4).
Frame rate (probe, no captures, machine shared, load 6): base L3 avg 2.1-4.1 ms, p99 7.2-7.7, worst 17 ms. 48 mixed enemies dropped on one tick plus the boss 10 s later: avg 3.4 ms, p99 8.2 ms, worst 40.6 ms, 0 frames over 50 ms, gc0 flat (134). Runs with captures show one 60-120 ms hitch per PNG; that is the capture, not the game.
Player logs: 0 errors, 0 exceptions in 12 runs; the one warning is "The current platform does not support the raw buffer path that the GPU Resident Drawer requires".

## Top 10 findings

### Combat and difficulty (Juggernaut first: it is the focus)

1. **Blocker B1, QA-1: the boss bar hides the chest core window and the Juggernaut's head at chase distance.** When the boss is within about 15 m, its chest sits exactly behind the BOSS bar and the WEAK POINT banner (`06-boss-core-behind-boss-bar.jpg`, `05-boss-close-head-under-bar.jpg`); the ricochet shield's top half too (`07`). The core window is the main damage route (outside the windows the boss takes x0.6), so the one tell you must aim at is under the UI. Breaks *perceivable feedback* (gate 1). Fix: dock the boss bar at the bottom edge or shrink it to a thin top strip above the wave counter while the boss is close; float WEAK POINT next to the core, not on top (`Runtime/HlHud.cs`, boss bar).
2. **Blocker B2, QA-2: the chase camera ends inside the Juggernaut and inside buildings in close fights.** Tank run: 3 of 9 frames show the inside of the boss's mesh (`09-camera-inside-boss.jpg`, `s4`); boss autopilot run 2 of 88 frames; ticks run about 4 of 49 (`12-camera-inside-wall-ticks.jpg`, `10`). The boss charges to melee, so this happens in every boss fight. A player sees a red or black screen while the threat acts. Breaks *readability of tells*: no tell is visible at all. Fix: camera collision against chunks and a push-out or fade for the boss body (`Runtime/HlRunner.cs` chase camera, or a near-camera dither on `BossView`).
3. **Blocker B3, QA-3: the Juggernaut renders crew pink with the runner loadout.** Same seed and script: runner (`08-boss-pink-runner-loadout.jpg`, `s2`) pink-magenta from the first frames; tank (`s4-tank-loadout-boss-red.jpg`) State red; `look neon off` changes nothing (`s3-neon-on-off-ab.jpg`). An Elite read pink in the starter L1 raid too (`14-elite-pink-night.jpg`). Pink is the crew's colour (hardlight-ink.md: government red; neon the only saturated light), so the boss reads as a friendly frame. Probably a material or grade shared between the crew mech and the government parts (`Runtime/TripoKit.cs` `GradeCrew` / `GradeGov`). Tech-artist.
4. **High, QA-4: the walker ram is still the top killer of a moving player at L1** (244 of 335 ace damage; 2 of 3 L1 deaths in wave 5 in the zone, closest approach 0.03 m). The ram lane is clear on the pale uplink plaza (`16-zone-fight-ram-lane.jpg`) but `WalkerTell` is 0.5 s, under the 0.6-0.8 s a human needs with three other threats on screen. Breaks *wind-up and recovery*. Same finding as 11-08 QA-3, not yet tuned.
5. **Medium, QA-5: the Get-to-Uplink walk is a 50-145 s quiet gap.** After wave 4 the uplink is 200-280 m away (`15-uplink-banner-wave4.jpg`, `18-get-to-uplink-walk.jpg`) with 0-2 stragglers. Breaks *challenge escalation and reward cadence*: the most tense moment of the raid follows the emptiest. Fix: place the terminal 100-150 m from the wave-4 clear, or trickle a light escort on the walk (`RaidLevel` terminal placement).
6. **Medium, QA-6: early spikes at L1 and L3.** Ace L1 seed 6 (Reinforced) dies at 52 s in wave 2: walker-ram 73 + orb 21. Kiter L3 seed 5 dies at 34 s. Sniper lock is the top L3 killer (93 of 279). Breaks the *first-raid ramp*.

### UI and UX

7. **Medium, UX-1: the Juggernaut's plain block is a dark maroon slab at night.** Readable as a shape at chase distance (`01`, `04`), and the ricochet block is clearly brighter red (`03`), so block vs ricochet is learnable. But the plain block has no rim or neon edge, so against dark facades it loses its outline past about 30 m. Fix: a thin warm rim or the 6 px actor line on the plates (`BossView` plates).
8. **Medium, UX-2: dust and rubble puffs swamp tick packs.** Pale lilac puffs fill the lower third around a latched pack (`11-tick-pack-in-dust.jpg`); the red domes still read, the legs do not. Ticks on the street are readable at 10-20 m in clear frames (`s5`). Fix: darker, shorter-lived chunk dust near the mech (`Feel/` dust FX).
9. **Low, UX-3: Netsight labels.** Pod labels still stack ("REPAIR" over "REPAIR · READY"), and the legend's last line is clipped ("Blackout, Trace, Deco") (`13-netsight-night.jpg`). Bandwidth, the three cards with costs and "NEED n", and the key strip read at a glance. Fix: one label per pod; widen the legend (`Runtime/Ui/NetsightScreen.cs`).
10. **Low, UX-4: carried over.** Drone orbs still read salmon pink (`16`, `07`; 11-08 UX-1). Pod labels sit on top of enemies in the zone ("REPAIR" over a walker, `17-zone-paused.jpg`). "PAUSED · NOBODY IN THE ZONE" is clear, but on the pale plaza the zone ring's edge is hard to find when the dome is behind you (`17`).

Checked yes: the HUD footer now matches the loadout ("LMB SHOTGUN · RMB ... BUNKER-BUSTER", `01`; 11-08 QA-1 fixed). Refused actions say why ("Overheated: guns locked", "Overheated: no dash", "Dash cooling: 0.5 s", `s2`, `16`). The block cycle is regular and readable over time (`s1`: block, drop, core open, ricochet). PERFECT, combo and WEAK POINT land on the beat (`07`). Wave counter, contract strip, uplink distance banner and "Charging 63 % · 1/1 in zone" are clear (`15`, `s6`). The night map is dark but never too dark to fight: street lamps, lit windows and neon signs outline every block; red enemies read against blue streets and the pale plaza (`16`). Rain never hid a threat in my frames. No "Brownout" in player text. No limb crossing on the Juggernaut in idle, walk or block in my stills; slam and charge poses were not caught.

## Best and worst moment

- **Best:** wave 5 on the uplink plaza at night. Red walkers, a lit ram lane, the cyan dome and "Charging 63 %" in one glance; the State red finally owns the screen (`16-zone-fight-ram-lane.jpg`, `s6`).
- **Worst:** the Juggernaut at arm's length. The core opens, WEAK POINT flashes, and the core is behind the boss bar; a second later the camera is inside its body (`06`, `09`).

## What to tune (suggestions, none applied)

| Knob | Now | Try | Why |
| --- | --- | --- | --- |
| `HlTune.WalkerTell` | 0.5 s | 0.7 s | QA-4: ram is 73 % of L1 ace damage |
| `HlTune.WalkerRecover` | 0.8 s | 1.0 s | a punish window after a dodged ram |
| `HlRoster.SniperLockAt` | 0.35 s | 0.5 s | QA-6: sniper is the top L3 killer |
| `HlRoster.BossTellRange` | 22 m | 18 m | charges start from inside the camera's blind range; fewer melee hugs (QA-2) |
| `HlRoster.CoreTime` | 2 s | 2.5 s | the core window is short and partly hidden (QA-1); keep until the bar moves |
| Uplink placement after wave 4 (`RaidLevel`) | 200-280 m | 100-150 m | QA-5: quiet gap 50-145 s |

## Resume code and not checked

No resume code: no garage session this pass. Use `scenario wave3-boss` with `loadout runner` to repro B3 and `cam chase` with the boss in melee for B2.
Not checked: garage, briefing, title and report screens (the `-shot` flag opens the co-op lobby after 2 s; captured lobby, not title). The slam wind-up and red pillar line, and the charge tell, in a still. Ticks climbing walls in a clear frame (one tick on a roof edge in `11`). Kiter and ace at L5. Sound, motion, flicker. Co-op.
