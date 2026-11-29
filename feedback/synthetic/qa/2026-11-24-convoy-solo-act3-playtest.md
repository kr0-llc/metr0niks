# Convoy solo act 3, hands-on playtest (playtester, 2026-11-24)

Build: main as merged (Library copied from a pool project, Editor in Play mode, sandbox save at /tmp/hl-playtest-solo, audio muted, Editor closed after). Seed 4242, level 1, `truckgod off`, solo, honest armour. Captures: `art/hardlight/playtest/2026-11-24-convoy-solo-act3/` (21 PNG, numbered as quoted below).

## Verdict
No human-style run delivered: 0 of 4 plays (1 full run, 3 act 3 attempts, plus a failed pod fetch at checkpoint 2). Act 3 is not only a bot problem: the lane pack out-damages the truck before the pilot can kill it, and a pilot who leaves the truck's 12 m ring burns an IMPOUND clock with about 40 s of slack.
Caveat, read first: my hands are coarse (QaLive steps of 1 to 4 s, one dash per step, `fire aim nearest`, no cover use, no roof or jet play). A real player reacts at 0.2 s, so these runs bound what a careful but slow pilot gets. They do not prove a twitch player cannot win. The lane walls below are numbers, not reflexes.

## Runs
| Run | Start | Result | Where / why | Walkers alive | Clock |
| --- | --- | --- | --- | --- | --- |
| 0 full run | depot | MECH DESTROYED, 12 kills | stop 3 rail crossing (truck x 330), 05/06 | 4 walkers + 3 drones at the box | died 258 s; impound 2:12 left |
| 1a act 3, escort hands | stop 4, cleared, armour 100, truck 1200 | pilot dead in 15 s, truck 1017 | truck z 247 to 265, about 150 m past cp, 11/12 | 15 enemies listed, 4 within 40 m | impound 103 at death |
| 1b act 3, honest cp (garrison alive) | stop 4 | pilot dead at cp ring | sniper 40 + 20, then a walker while fetching a pod (13) | 6 | impound 231 |
| 2 act 3, 1 to 2 s steps | cleared, armour 100 | TRUCK destroyed, pilot 24/100 | truck z 294, 90 s into the leg, 16, 15 | 7 | impound 152 |
| 3 act 3, tried to fight ahead of the truck | cleared, armour 100 | pilot dead, truck 761 | z 232, 76 s into the leg, 18 | 7 | impound 166 |
Delivered: none. Dock approach captured by dev jump only (20).

## Act 3, per the questions
- **What kills.** A fixed pack, same every attempt: door at (173,313) drops 3 walkers + 3 drones at clock ~68, a second lane group of 4 to 5 walkers sits at z 276 to 313, 2 snipers cover x 215 to 225, a clamper comes out. All arrive at the truck within ~20 s of each other. Runner walkers go for the truck, not me.
- **Truck.** 1200 armour (800 x 1.5). With 4 walkers on it it loses 35 to 45 per second (run 2: 1157 at clock 84, 0 at 118; run 1a: 1096 to 1017 while I fought two others). It dies in about 30 s. A pilot's kill rate cannot beat that.
- **Pilot.** Two walkers adjacent take 50 to 85 armour in 5 to 6 s (stomp 14, ram 22, plus drone orbs 7 each). Run 1a: 100 to 15 in 15 s.
- **Time to kill one walker.** 112 hp. Minigun about 20 dps while firing, heat +15 per second: 80 hp fell in 4 s at 82% heat. A heat bar buys 1.2 walkers, then 3 to 4 s of cooling (or a heat lock, shot 03: "Heat lock. Stop strangling the trigger."). Real kill rate is about one walker per 8 s. Pack of 8 walkers plus drones is about 70 s of work against a 30 s truck.
- **Does the truck stall when I kite?** Yes, every time I am past 12 m: banner flips to orange `GET BACK TO THE TRUCK 13 M` (19, 17 M in later shots, 14/19/20), the truck stands, the clock drains 1 s per second. IMPOUND after checkpoint 2 reads 242 s (clock 28), 202 at the first lane step. Truck speed measured 3 m/s, cp to dock is roughly 600 m (my estimate from stop coordinates), so about 200 s of rolling: only about 40 s of kiting slack for the whole leg. Readings: 242 (clock 28), 190 (clock 80), 152 (118), 166 (104), 103 (167).
- **Hazards.** None fired in any attempt. The act 3 hazards H5 (trigger lamp (188,238) y 12, band x 160 to 186, z 234 to 246) and H4 (264,327) are not on the path of the pack (it comes up x 168 to 196 from z 308 to 313). Aiming at H5 from the truck (19) did nothing: the lamp sits behind a wall, and the band is a side street. A human cannot trip a hazard that no walker walks through.
- **Pods.** Two repair pods at the checkpoint (225,109 and 233,123): each gave +26 armour; fetching the second killed me (a garrison walker stood on it, 13). Mid-leg the HUD says `2 PODS - 134 M` and `REPAIR 155 M` (11, 15): too far to use once the pack has arrived. Markers lay pods only after the pack is on you.
- **Fair?** No. Run 2 lost the truck with 24 armour left; run 1a and 3 felt like a damage race decided before input (the cause is the arrival of 8 bodies in 20 s, not a dodge I missed). Death 0 was partly mine: a tool bug (decimal seconds) sent me 70 m west and the truck lost 900 armour while I was gone.

## Findings (most important first)
1. **High, combat.** Act 3 pack stacks at one door and the lane: 3 walkers + 3 drones from one point (173,313) plus 4 to 5 more in the lane, runners aimed at the truck. Feel principle: no quiet gap, no escalation, the challenge arrives as a spike. Fix: stagger the door drop by 10 to 15 s per group and split walkers between two doors (foundry.json door records on the leg, Sim/RaidConvoyDoors.cs).
2. **High, combat.** Truck dies before the pilot can kill: 35 to 45 armour per second from 4 walkers vs 20 dps pilot with heat. Fix: `TruckRunShare` 0.5 to 0.35 solo, or give solo truck extra armour only while the pilot is alive (`SoloTruckArmor` 1.5 to 2.0 as a measured knob: untested, the sweep used 1.5 only).
3. **High, combat.** Impound slack on the long leg is about 40 s after cp 2, so kiting costs the run. The GDD allows kiting; the clock does not. Fix: add time at checkpoint 2 for solo (the clock reads 242 s), or add a mid-leg extension on the act 3 console/markers (Sim/RaidConvoy.cs race clock).
4. **High, combat.** Hazards are off the pack's path on act 3, so no skilled play can use them (H5 band is a side street, trigger behind a wall; H4 and H6 not reached by the pack). Fix: move H5's band to x 190 to 210, z 276 to 313 and its lamp to the lane wall; ask the Foundry kit thread (foundry.json).
5. **Medium, combat.** Heat is the true limit (kill rate 1 walker per 8 s). Nothing to spend on it: a heat lock with 8 enemies is lethal and cooling costs the same seconds. Fix to try first: 20% faster cooling out of dash/jet, or a heavy ring that actually hits packs (my "heavy aim nearest" did no visible damage in 17).
6. **Medium, combat.** Pods arrive late. Fix: lay a pod at the door drop (before the pack), not after.
7. **Medium, UI.** In a pile-up the mech, reticle and nearest threat cannot be seen together: red walkers and drone discs cover the mech (06, 15). Camera needs pull-back or a thicker mech outline when 3+ enemies are within 8 m (juicer, ChaseCamera.cs).
8. **Medium, UI.** The mech disappears behind buildings with only a pink dither (09, 13): I stood 17 m from a ring thinking I was blocked. The ring and path needs a marker through walls, and QA `Goto` is a straight line (tooling).
9. **Low, UI.** `GET BACK TO THE TRUCK` appears but not what the stall costs: the truck stands and the clock drains. No line says the clock is the price (14, 19). Fix: one-line toast on first stall.
10. **Low, text.** The IMPOUND label has no hint at 0:00 (carried from 2026-11-22 UX-1).

Best moment: stop 2 gate (03): the drone orbs and the red guard come in, the `SHOOT` pip, Spooky J's heat-lock line, and a clear lane to the console. Worst moment: run 2, the truck at 24 armour pilot alive and 72 truck armour, watching four walkers on the truck I could not reach (16).

## What to tune (proposals, none applied)
- `TruckRunShare` (0.5, MissionTune.cs:200): 0.35 for solo, so fewer walkers hit the truck while the pilot fights.
- `SoloAct3Drops` (1): the sweep only reached 0.5, which still left the first door drop (3 + 3). Needs a per-door stagger, not a rate.
- `SoloTruckArmor` (1.5): untried above 1.5; 2.0 would give the 60 s the pilot needs.
- Checkpoint 2 clock: +60 s solo (race time after the hold, now 242 s total for ~200 s of rolling).
- Hazard band H5 on the pack path (foundry.json).
- Heat: faster cooling after a dash, or a working heavy (`HlTune`).

## Not checked
Roofs, jets and cover play; a human's reaction dodging rams; Netsight casts on the pack (bandwidth was 0 to 48, the one try came after death); the dock unload and delivery (reached by `stop 9` only); armed hazards H4, H6, H8 on the act 3 route; two-player. The first two act 3 attempts used a dev jump (`stop 4`, `clear`, `tp`): the cp garrison was removed, armour is a clean 100, a best case compared to the ace's arrival.
