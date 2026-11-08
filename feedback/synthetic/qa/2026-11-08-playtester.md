# Playtester report, 2026-11-08

Build: main at de87e10, dev build `unity/Builds/Hardlight-Dev-Win64` built clean in the playtest worktree. Single player.
Pass 1 kiter and pass 2 ace: seeds 4-9, levels 1/3/5, 36 headless runs in `art/hardlight/playtest/2026-11-08/runs/` (EditMode `HardlightQAKiterTests`, 6 of 6 pass, no sim exception). Pass 3: the dev build driven by real keyboard and mouse events plus dev scenarios; 20 kept frames in `art/hardlight/playtest/2026-11-08/`.
Bots are not humans. Stills cannot show motion, sound or flicker.

## Verdict

- **Not too easy, and moving does not avoid everything. L1 about right, L3 hard, L5 hard.** The kiter never fires and never gets past wave 1 (waves need kills), and it still dies to orbs: L1 3 of 6 live to 240 s, L3 and L5 0 of 6 (median life 112 s and 46 s). The ace extracts L1 2/6, L3 1/6, L5 1/6. 89-100 % of every bot's damage was telegraphed, so a human who reads tells well will beat these numbers. The game punishes standing still hard: 42 armour in 4 s at L1 wave 1.
- **Go/no-go for itch: GO as a prototype, with known issues.** No blocker: title, garage, briefing, raid, Netsight cast, pause, extract and report all work. Fix QA-1 (HUD shows the wrong weapon and dash) and UX-1 (orbs read pink) first.

## Numbers

Kiter (never fires, starter kit, cap 240 s). Run 3 (2026-11-03) in brackets.

| Level | Alive at cap | Life s, seeds 4-9 | Median | Damage by source | Dodgeable | Closest m |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 3 of 6 (4) | 240, 230, 240, 240, 143, 75 | 235 (240) | orb 49-98, near-drone 7 (3 runs) | 0.92-1.0 | 1.1-9.1 |
| 3 | 0 of 6 (0) | 150, 75, 157, 85, 139, 70 | 112 (139) | orb 97 every run | 1.0 | 1.5-6.6 |
| 5 | 0 of 6 (0) | 51, 31, 40, 41, 120, 84 | 46 (74) | orb 92 every run | 1.0 | 2.2-12.1 |

Ace (kiter movement plus aimed fire, timed heavies, Netsight, pods; garage by seed, cap 900 s).

| Level | Extract | Deaths at wave | Damage by source (sum of 6) | Dodgeable | Perfect rate | Bandwidth earned / spent | Quiet gap with enemies s |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 2 of 6 (s5, s6) | 5, 5, 4, 4 | walker-ram 254, orb 154, sniper 20 | 1.0 | 57 P / 37 M = 61 % | 687 / 380 | 18-25 |
| 3 | 1 of 6 (s9) | 3, 3, 4, 2, 2 | orb 171, sniper 116, walker-ram 126, boss-ram 73 | 0.89-1.0 | 56 P / 2 G / 28 M = 65 % | 774 / 595 | 3-51 |
| 5 | 1 of 6 (s9) | 5, 4, 4, 5, 2 | sniper 177, orb 203, walker-ram 65, boss 97, tick 30 | 0.90-1.0 | 86 P / 2 G / 33 M = 71 % | 1211 / 965 | 14-67 |

Build spread: seed 8 (shotgun, cryo, strider) dies on wave 2 at L3 and L5 with 4 and 9 kills; seed 9 (minigun, buster, cryo) is the only extract at L3 and L5 (61 and 75 kills).

## Top 10 findings

### Combat and difficulty

1. **High, QA-2: snipers fire in sync and the burst doubles.** L5 wave 5 with the tank (`18-l5-final.jpg`, log): armour 185 -> 132 -> 79 -> 27 in three hits of 52.8 (two snipers at 26.4 on one tick). Ace L3 s4 and L5 s5 show the same 2x26.4 and 2x23.2 steps; sniper-alley (runner, `17-sniper-hit.jpg`) lost 43 of 75 in one beat. A player feels one hit and loses a third of the bar. Breaks *readability of tells*: two lasers, one beat. Fix: give each sniper a random phase on `SniperEvery` (`HlRoster.cs` sniper timer) or stagger by spawn index.
2. **High, QA-3: the walker ram is the top killer of a moving player at L1** (254 of 428 ace damage, 4 of 4 L1 deaths at waves 4-5, closest approach 0.03-1.4 m). The kiter never meets walkers because it never leaves wave 1. Breaks *wind-up and recovery*: the bot dodged 3-15 rams per run and still took 22-84. Fix: check how readable the ram wind-up is at chase-camera distance; a longer `WalkerRecover` or a louder wind-up cue (`Feel/FeelCues.cs`).
3. **Medium, QA-4: standing still is lethal fast at L1 wave 1.** Seed 570699893: armour 100 -> 58 in 4 s (clock 12.5-16.5) from 3 drones; my first hands-on raid died at 23 s with 0 dealt (`09-death-burst.jpg`, `10-report-destroyed.jpg`). Good for a mover, harsh for a first raid. Breaks *challenge escalation*: no ramp. Fix: wave 1 of L1 with 2 drones, or `DroneFireEvery` 2.2 -> 2.8 for wave 1 only.
4. **Medium, QA-5: the shotgun is a trap first buy.** Bought in the garage (`03`, `04`), it dealt 0 at 40 m in my L1 raid; the shotgun bot (seed 8) dies on wave 2 at L3 and L5. The drones that kill you hover 30-65 m away. Breaks *agency*: the part you chose does nothing. Fix: say "weak past 30 m vs drones" in red on the card, or raise shotgun falloff range (`Core/Campaign/Parts.cs`).
5. **Low, QA-6: kiting is a stalemate, not an exploit.** 92-100 % of kiter damage was telegraphed orbs it could not fully dodge; no walker ram, sniper or tick ever reached it. It earns nothing (0 scrap, 0 Bandwidth). Fine as design; no change needed.

### UI and UX

6. **High, QA-1: the HUD footer lies.** It always reads "LMB MINIGUN ... SHIFT DASH · SPACE JETS" (`HlHud.cs:175`, `:317`), while the pause says "LMB Shotgun · no dash or jets (Siege treads)" (`14-pause-contract.jpg`, `18-l5-final.jpg`). A tank player presses Shift and nothing happens, with no reason given. Breaks *feedback for refused actions*. Fix: build the footer from the loadout as the pause does; flash "NO DASH: SIEGE TREADS" on a refused Shift.
7. **High, UX-1: drone orbs read pastel pink, the crew colour.** Pixel read on `08-orbs-read-pink.jpg`: #fec5d3. `ActorViews.cs:41` uses `GovGlow` ff2a3c at HDR x3, and bloom washes it to pink, the same family as half the neon signs. Breaks the canon rule (red belongs to the government) and *tell readability*. Fix: emission x1.2 to 1.5 with a dark red core, or a black ink rim on the orb.
8. **Medium, UX-2: the street HUD stays on top of the Netsight map.** Armour, heat, boss bar, pods strip, scrap and Ping card cover about a third of the map (`12`, `13`, `15`). Pod labels double ("REPAIRPAIR READY", "OVERCLOCK" over "OVERCLOCK READY"), and the boss marker hides under the legend. Fix: hide the combat HUD and boss bar while the map is open (`HlHud.cs`), one label per pod.
9. **Medium, UX-3: the contract strip covers the wave counter** ("WAVE 2/5" hidden in `17-sniper-hit.jpg`), and the pods line overlaps the boss bar (`18`). The pause contract's progress text is clipped behind its bar (`14`). Fix: stack the strip under the counter; move the progress text out of the bar.
10. **Low, UX-4: copy and polish.** The garage note says "Both pilots' work counts" in solo (`GarageScreen.cs:281`) and overflows the card (`19`). The shotgun preview is a flat pink block poking into a crew figure (`03`, `04`). Bars show Heat 115 with no "better" direction. The hand panel says "40 > 34 Bandwidth" with no "Mk II". The title logo reads METRONIKS with a pink O, not a 0 (`01-title.jpg`). The Resume box is an unstyled grey panel over the title card. Paired pod arrows overlap ("86 / 54 M", `18`).

Checked yes: briefing is clear (contract, condition, twist, frame, death rule; `06`). The Netsight cast takes two inputs (Tab, 1), and a refused card says "NEED 20" (`13`). Pods show expiry ("EXPIRE AT WAVE CLEAR (14 ENEMIES LEFT)", `15`) and loss ("1 POD LOST", `16`). The extract prompt shows keep, risk and timer (`16`). There is a hit vignette (`17`) and a boss bar with phase pips (`11`). Bulwark reads at 12 m: red, hazard bands (`20`). No "Brownout" in player text. The run 3 cursor clamp is fixed (`HlInput.ClampCursor`).

## Best and worst moment

- **Best:** the extract-or-Overtime card after wave 5. Keep, risk, the next wave and a timer, read in one glance; "1 POD LOST" on the side (`16-extract-prompt.jpg`).
- **Worst:** my first real raid. I bought the shotgun the garage offered, walked out, fired at a drone 40 m away for 0 damage, and was dead at 23 s. The footer still said MINIGUN (`09`, `10`).

## What to tune (suggestions, none applied)

| Knob | Now | Try | Why |
| --- | --- | --- | --- |
| Sniper fire phase (`HlRoster` sniper timer) | in sync | random 0-`SniperEvery` offset | QA-2: no stacked bursts |
| `HlRoster.SniperDmg` | 20 (x1.32 at L5) | 16 | 52.8 bursts kill a dashless tank in 3 beats |
| `HlTune.DroneFireEvery`, L1 wave 1 only | 2.2 | 2.8 | QA-4: a first-raid ramp |
| `HlTune.WalkerRecover` | 0.8 | 1.0 | QA-3: a punish window after a ram |
| Shotgun falloff (`Parts.cs`) | 30 m | 40 m, or warn | QA-5 |
| Orb emission (`ActorViews.cs:41`) | x3 | x1.3 + dark core | UX-1 |

## Resume code and not checked

Resume code from the hands-on campaign (L1, bank 256, shotgun fitted, hand Decoy/Blackout): `HL1-AgEBAAEAAHUwBCIAAA...` (shown truncated on screen; use `code` in a fresh dev session).
Not checked: the two-player loopback (time). Mouse-driven Netsight cursor and wheel zoom (`mrel` injection does not move the locked cursor). Sound. Motion and flicker. The tick-swarm and bulwark-street scenarios played by hand. Enemy kinds at 40 and 80 m (my spawns landed out of view).
