# Convoy race, solo playtest, 2026-11-22 (playtester)

kr0: "Do a dedicated play test of convoy ... The mission should be easy to follow. Comment on the immersion, play feel, balance." This is the single-player hands-on pass on main 14e693c6 (Convoy race Slice A, GDD-D161). Own Editor, audio muted, sandboxed save, Game view 1600x900. Captures: `art/hardlight/playtest/2026-11-22-convoy-playtest/sp-NN-*.jpg` (30). Run log: `feedback/synthetic/qa/runs-2026-11-22-convoy/solo-runs.txt`; JSON: `feedback/synthetic/qa/2026-11-22-playtester.json` (the checker names it by request_id). Co-op is in `2026-11-22-convoy-playtest-coop.md`; this pass confirms anomaly-audit F2, F4 and F5 by play.

**How I played.** I cannot hold keys in real time, so the hands are the QA ace pilot (it moves and kites all the time, fires aimed shots, goes for the enemy on the truck first) driven through `ScriptedInput`, with three of my own rules added: chase and shoot a clamper that still carries its clamp, shoot a bolted clamp off from 7 m behind the truck, and take the bail when told to. I paused and looked at the frame at every beat (stop start and clear, clock add, clamper, clamp, bail, overtime, delivery, report). I used `god`, `stop N` and `tp` only to reach the beats the honest runs never reached. GDD-D169 (shield, cells, turrets, Convoy Netsight, Krew radio, acts) is not built; I say where its absence hurts but do not file it.

## Verdict

- **Too hard solo at alert 1 and 2, and the clock is badly paced.** No honest run reached the fork alive: 0 of 5 (4 truck or mech losses at the furnace gate or the fork, one mech death before the fork). With god on, the full route still lost: the truck reached the dock in overtime and was impounded while unloading, 14.6 min in. Acts 1 and 2 never put pressure on the clock (it sat at the 4:00 cap after every stop); act 3 plus the dock cannot be finished in time.
- **Can a moving player avoid everything?** The pilot, yes: the ace took only 69 to 98 damage a run. The truck, no: it cannot dodge, and solo you cannot screen it from drones and walkers. Convoy is the one mission where kiting does not save you, which is good. Today it tips into unwinnable.
- **Easy to follow?** Stops, yes: the objective box and the chip with metres are the best UI in the mission. The race layer, no. Nothing explains the clock, adds never pop, the clamp and the clamper are invisible, the bail pickup has no marker, and an impound reads MECH DESTROYED.
- **Itch go/no-go: NO-GO for Convoy as op 2's first step.** Blockers: B1 (solo cannot finish), H1 (the dock loses on the clock), H2 (the impound report), H3 (the bail cannot be found).

## Numbers

| Run | Pilot, alert, seed | Result | Time | Clock after each stop (lost to the cap) |
| --- | --- | --- | --- | --- |
| A1 | ace, 2, 4 | truck lost at the furnace gate | 1:53 | weigh-gate 4:00 (12 s) |
| A2 | ace, 2, 5 | truck lost at the fork | 5:21 | 4:00 (12), 4:00 (54), 4:00 (25); fork reached at 1:49 |
| A3 | ace, 2, 6 | mech dead before the fork | 5:47 | 4:00 (3), 4:00 (33), 4:00 (2) |
| A4 | ace, 2, 7 | mech dead at the furnace gate | 1:25 | 4:00 (4) |
| A5 | ace, 1, 4 | mech dead at the fork | 5:17 | 4:00 (12), 4:00 (58), 4:00 (21) |
| G | ace + god, 2, 4 | impounded at the dock | 14:36 | 4:00 (12), 4:00 (20), 4:00 (3), fork 3:25 (bail ignored), markers 2:31 and 1:56, overtime at 11:28, dock reached in overtime (+1:45), overtime again and impounded |
| D | dock only, god, clock 4:00 | delivered, 1:26 left | 2:39 at the dock | the unload took 154 s for a 90 s bar (last load, contested, one clamp) |
| K, K2 | kiter (never fires) | mech dead at the furnace gate (no god); with god from stop 3: clamp bolts, overtime, fuse out in about 5 s, report MECH DESTROYED | | |

Leg times (run G): depot to weigh-gate 0:20, weigh-gate 0:13, to the furnace gate 0:27, gate 0:58, to the rail crossing 0:58, crossing 0:44, crossing to the fork 2:12 (barricade, first clamp), fork 0:09, **fork to the dock 5:48** (two markers, four clamps), dock lost after 2:45.
Damage, honest runs: mech 69 to 98 a run (walker ram 24 to 71, walker stomp 15 to 28, drone orbs 23 to 70; all telegraphed shots or melee). Truck 930 to 1,403 a run: drone orbs 461 to 975, walker bashes on the truck 238 to 1,069 (`TruckHit` by -1 carries no source). Clampers in run G: 6 landed, **5 bolted** (the pilot shot every one it saw), 1 killed in time; each clamp was shot off in 3.5 to 6 s.

## Findings (combat and balance first, then UI/UX)

**B1 Blocker: a solo Convoy cannot be finished at alert 1 or 2.** sp-10, sp-14, sp-21; runs A1 to A5. *Feels:* you clear three stops with the clock full, then the truck melts in 40 s at the furnace gate, or drones strip it on the barricade leg, and the mission is gone with no warning. Enemies pile up (8 at the fork, 16 at the dock, a wall of drones in sp-21) because truck aggro pulls them all onto one point you cannot leave. Breaks *challenge escalation*: the step from the weigh-gate to the gate is a cliff, not a ramp. *Fix:* rungs R2 and R3 of the gate-tuning plan, plus the knobs below; `MissionTune.cs`, `RaidConvoyStops.cs`.

**H1 High: the clock does nothing for 6 minutes, then wins by itself at the dock.** Run G, sp-07, sp-20, sp-21. Every add in acts 1 and 2 hits the 4:00 cap (35 to 90 s thrown away a run), so the clock never drops below about 2:40 until the long barricade leg, where it falls to about 1:48 by the fork. Act 3 is 5:48 of driving against 4:00 plus 2 x 1:00 from the markers, so the truck reaches the dock at 0:00. The dock gives 1:45 plus 1:00 of overtime for a 90 s unload that crawls at 0.33 while any enemy is within 10 m. *Feels:* the race is fake for two acts, then rigged. Breaks *tension curve*: no rising pressure, only a wall at the end (confirms audit F4). *Fix:* the knobs in "What to tune".

**H2 High: an impound says MECH DESTROYED.** sp-27 (mech 100/100, truck alive). GDD: "A truck lost to the clock reads TRUCK IMPOUNDED". `ReportScreen.Snapshot` sets `TruckLost` only from `!Truck.Alive` (`ReportScreen.cs:370`). *Feels:* "I didn't die?" The game tells you the wrong reason you lost. *Fix:* add `Impounded` to the snapshot from `HlEv.Impounded` or the race state and add `PlayerWords.TruckImpounded`. Repro: `convoy 5; god on; stop 3`, never shoot the clamp, stand more than 12 m from the truck at 0:00.

**H3 High: the bail pickup has no marker in the world.** sp-16, sp-17; no Convoy view reads `BailX/BailZ` (grep). The only sign is two small pink lines under the clock: "BAIL OUT · HALF PAY · ALL HOLD E 30S (0/1)" and "PUSH ON · FULL PAY + TIME LEFT". The edge arrow points at the REPAIR pod, and Spooky J says "Truck is stalled. Get back to it." at the same moment. *Feels:* an offer you cannot take. Breaks *perceivability*. *Fix:* a pink Krew ring and beam at the pickup, an edge arrow with metres and a hold ring (copy `StrikeHud` pickup), a Dao line when it lights; `ConvoyView.cs`, `MissionHud.cs`, `Comms.cs`.

**H4 High: the clamper and the clamp have no tell, so a clamp is a time tax, not a skill check.** sp-12, sp-13. The clamper is a plain red walker; nothing shows a clamp on the truck, a bolt timer or the clamp's armour; the only sign is the chip "CLAMPED · SHOOT IT OFF". An aimbot that hunts it still let 5 of 6 bolt. Breaks *readable wind-up*: the 2 s bolt has no tell. *Fix:* a clamp prop on the clamper and the truck, a bolt ring filling over 2 s, a clamp armour bar, a Dz33 line on the drop (audit F5); `ConvoyView.cs`.

**H5 High: the OVERHEATED toast covers the IMPOUND clock and OVERTIME.** sp-09, sp-20, sp-26: "Overhea**0:08** no jets", "Overhea**OVERTIME**s locked". It happens in almost every fight capture, because the solo pilot is always at heat. *Feels:* the one number the mission is about can't be read when it matters. Already on the BOARD; it is worse than it sounds. *Fix:* move refusal toasts under the reticle or the heat bar while a Convoy clock shows; `HlHud.cs` toast anchor.

**M1 Medium: nothing explains the clock, and adds land silently.** sp-04, sp-07, sp-19. The clock starts at 3:00 under a tiny "IMPOUND" while Dao says only "Stay close. The truck only rolls with you." A stop clear jumps it from 2:20 to 3:51 with no "+1:45", no MAX for the 12 to 58 s lost, and nothing at a marker. *Feels:* a countdown to what? Breaks *feedback timing*: the reward lands with no feedback. *Fix:* the +time pop and MAX (GDD Convoy clock), a one-time subtitle "THE STATE IMPOUNDS THE TRUCK AT 0:00 · CLEAR STOPS FOR TIME", and the D169 Dz33 lines (clock start, 0:30, overtime).

**M2 Medium: Krew comms are silent on every race beat.** Heard: Dao "Stay close. The truck only rolls with you.", Spooky J "Truck is stalled. Get back to it." (also while the bail is lit and while walking to the gate's console), Spooky J "Heat lock. Stop strangling the trigger.", Spooky J "Tick pack. They latch on. Dash and they fly." In code but not caught on screen: Dz33 "Fork. Stand in lane A or B.", Dao "Cargo is ours. Get to the exit." No line for: the clock start, stop clears, the clamper, the clamp, 0:30, overtime, the bail, markers, truck armour low, the dock, the last load, the impound. Dz33 has one Convoy line in total. The D169 radio plan covers this; until then, add "Clamp inbound" and "Pickup is lit" (bail) at least. `Comms.cs`, `krew-comms.json`.

**M3 Medium: the report hides the race.** sp-18, sp-24. A delivery and a bail both read EXTRACTED; there is no delivery pay, no "time left 1:26 = 10 scrap" and no "bail · half pay" line (audit F16). *Feels:* the clock never paid you. *Fix:* receipt lines from `ConvoyDelivered`, `RaceTimePay` and `BailOut`; `ReportScreen.cs`.

**M4 Medium: pop-ups cover the objective.** sp-15: the CONTRACT toast covers the stop strip and chip at the fork. sp-08: "NEW MONSTER: POLICE WALKER" lands over the truck ring in the middle of the furnace gate fight. *Fix:* hold first-sight cards and contract toasts while a stop or a clamp is live; `HlHud.cs`, the Collection card.

**L1 Low: terms.** "NEW MONSTER" calls State units monsters (Collection tab "MONSTERS"); the terminology audit uses State unit and Police walker. No "BOSS" and no "Brownout" seen on any Convoy screen. "IMPOUND" alone under a clock does not say what happens.
**L2 Low (dev only): `restart` and `level N` in a Convoy drop an Uplink raid** (sp-03, `DevConsole.cs`); `stop N` leaves the mech 90 m behind the truck, which takes damage while you walk.
**L3 Low: the camera sits inside a wall or a mech in tight spots** (sp-25, known). **The fork gives no reason to pick A or B** (sp-15).

## Immersion and play feel

- **World:** the Foundry reads from the report camera (cooling towers, pink cranes, brick sheds in sp-10, sp-27). From the chase camera the route is mostly flat grey slabs with lane dashes (sp-04, sp-06). The truck is a dark box until the dock shows three crates (sp-22). No sirens, no State radio, no depot crew: it reads as a test lane, not a heist (D169's alarms and radio would fix most of this; I played muted).
- **Pace:** the truck moves at 3 m/s and the mech is several times faster, so on every leg you outrun it, turn back and circle inside the 12 m ring. Stops are short (13 to 58 s); the 5:48 act-3 leg is the longest quiet stretch, broken only by clamps that stop the truck for about 5 s. The route took 14.6 min, against the GDD's 10 to 12.
- **Combat around the truck:** truck aggro (1.25) pulls every enemy onto one spot you must stand in, so fights turn into a blob of walkers, drones and smoke on the truck (sp-14, sp-21). The truck and the clamper disappear inside it. Overheat lock is constant. Hits read (MISS stamps, smoke, chunks); what the player cannot see is *which* enemy matters.

## Best and worst moment

- **Best:** the stops' own guidance. "GATE SHUT · CLEAR THE GUARDS · CONSOLE 52 M" (red) changes to "HOLD E AT THE CONSOLE · CONSOLE 28 M", the weigh-gate's cyan ring fills, and the fork's "A" lane sits on the road (sp-05, sp-08, sp-15). You always know what the *stop* wants.
- **Worst:** run G at the dock. The truck arrives in overtime behind a wall of 11 drones; "Overheated, guns locked" sits on the 1:42; the bar crawls while contested; then the receipt says MECH DESTROYED with 100 armour (sp-21, sp-26, sp-27).

## What to tune (MissionTune; suggestions, not applied)

| Knob | Now | Try | Why |
| --- | --- | --- | --- |
| `RaceCap` | 240 | 300 | Acts 1 and 2 throw away 35 to 90 s at the cap; let a clean early game bank time for act 3 |
| Dock arrival add (`RaceStopAdd` for the dock), solo | 105 | 150 | A 90 s unload plus the last load and a clamp needs more than 1:45 |
| `DockUnload` solo / `DockContestFill` | 90 / 0.33 | 70 / 0.5 | Contested, the bar takes about 270 s; one pilot cannot clear a 16-enemy dock |
| `SoloTruckArmor` (truck x) | 1.25 | 1.5 (gate plan R2) | The truck died in 40 s at the furnace gate and to drone orbs on the barricade leg |
| `TruckAggro` solo | 1.25 | 1.0 | Fewer enemies pick the truck over the pilot; the pilot can pull them off |
| `ClampAhead` / `ClampBolt` solo | 40 m / 2 s | 60 m / 3 s | 5 of 6 clampers bolted under an aimbot: give a moving pilot a real window |
| `LastLoadDropsCap` solo | 4 | 2 | The dock pile reached 16 alive |
| `RaceStart` | 180 | 150 | With the cap at 300, a shorter start makes act 1 feel like a race from the depot |

Hand-off: `convoy 4` at alert 2 (`level 2` first) reproduces runs A1 and G; `convoy 5; god on; stop 3` reproduces H2.
