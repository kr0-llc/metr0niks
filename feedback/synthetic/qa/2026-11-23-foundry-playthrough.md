# Foundry (op 2) playthrough, 2026-11-23 (playtester)

Editor play on runner folder Metr0niks-run-6 (main 5920c5ca, protocol 88), chase camera, audio off, sandboxed dev save. Driven over `unity command eval` with `Tests/QA/QaLive` (Goto, Act, Pilot ace, Escort) plus nav-path legs, in short observe-act steps with screenshots. Screens: `art/hardlight/playtest/2026-11-23-foundry-playthrough/` (README lists them).

**How I reached the Uplink:** `op 2` starts the Convoy; I abandoned it, then `op next` x4 from the garage to stand on step 5 (Uplink) and DROP IN. Because of that, the build was the starter (Minigun, Pile-bunker, 0 scrap). A real player gets here with Convoy and Sabotage scrap, so read the Warden numbers with that in mind. Runs 2 to 4 jumped with `relays splice all; wave 4; clear queue; killall; tp 510 352`. Run 5 used **god** (said here) to see the Warden end, the charge and the extract.

## Verdict

- **Waves 1 to 4 and relays: about right, a bit easy.** 0 damage in waves 1 and 2, 8 in wave 4. Relays are clear on the HUD and in the sky, and the roof relay is a good beat. Danger comes from the relay guards, and only while you stand still to splice.
- **The Warden: too hard for a solo starter build, and it does not show your progress.** I died 3 times out of 3 without god (17, 100 and 92 armour at landing, dead in 6, 30 and 20 s). Moving does not save you, because the zone pins you under the Warden's riders and claws.
- **Convoy (M4 lane, 4242): playable, and the hazards sit on the runners' paths.** I died once at the crane gate after 100 s of door walkers (my driver ran no objective there). H1 and H7 rects caught runners; H8 caught nobody I saw.
- **Is the Foundry good enough for a playthrough? Not yet: one blocker, the Warden solo.** Everything up to the terminal is good enough. Itch push: **no-go** until W1 below is tuned or the op hands the player a real build before step 5.

## Numbers (Uplink run 1, played start to terminal, no god)

| Stretch | Time | Armour lost | By source | Notes |
| --- | --- | --- | --- | --- |
| Waves 1 to 2 | 0 to 60 s | 0 | none | ace movement; the waves die fast |
| Wave 3 + roof relay | 60 to 110 s | 60 | drone orbs 60 | all of it during the 5 to 6 s splice hold |
| Wave 4 | 110 to 169 s | 8 | drone orbs | armour refilled to 100 by pods and cubes |
| Street + gantry relays (Approach) | 169 to 293 s | 45 | drone orbs | the guard drones again, while splicing |
| Gantry to terminal | 293 to 452 s | 38 | drone orbs | my nav driver stuck on a corner by the gantry for about 60 s under fire |
| Warden (run 1, 17 armour) | +6 s | 17 | boss and 9 adds within 40 m | died |
| Warden (run 3, 100 armour, held the ring) | +30 s | 100 | sniper 22 a shot, claw/ram 19, drone 15 | died |
| Warden (run 4, tank 92/185) | +20 s | 92 | sniper 43, boss 19, rest | died |
| Warden (run 5, god) | 77 s | n/a | legs at 158 and 230 of 918, hull 2700/2700 | about 19 dps on the parts; then `killall` |

Mission to terminal: 452 s, of which about 330 s is walking between relays (they are 310 to 390 m apart). Kills 57 for the op so far. Convoy: 185 armour lost at stop 2 in 100 s (walker melee 66, walker shots 70, drones 49).

## Top findings (combat and difficulty first)

1. **High, W1: the Warden zone hold is unsurvivable solo on a starter build** (08, 09). The ring keeps you within about 30 m of the hull, so the two riders (22 a shot), the claws (18 + shove) and up to 4 adds all reach you, and the starter Minigun does about 19 dps. The parts total 4482 HP and the hull 2700 (half damage while riders ride), so a kill takes about 6 minutes. What it feels like: you cannot dodge out of anything, because leaving the ring stops the charge. That breaks agency: the tells are there, but you have no room to act on them. Fix (kr0's call): in `HlRoster`/`MissionTune`, scale the Warden for solo at op 2 (legs 918 to about 600, riders' lock longer, or claws only when you are under 8 m), or make the zone charge without the boss dead and let the Warden be a "survive 90 s" hold. Check it with the build a player really has at step 5 (`setup` with Convoy and Sabotage scrap spent).
2. **High, W2: the Warden bar does not move while you break legs** (09). After 77 s, two legs are at 17% and 25%, but the WARDEN bar is still full and pale. You get no feedback that the plan "strip riders, break legs" is working, so you have no reason to change targets. Fix (`Runtime/Ui` boss bar): show leg and platform pips under the bar (the three dots at its left might be meant for this, but they do not change), and flash the bar on each part hit.
3. **Medium, R1: splicing is a 5 to 6 s stand-still under guards.** Nearly all the damage before the Warden (60 + 30 + 15) landed during splice holds. A good player clears the guards first, but the "HOLD E" prompt draws you in at once. Fine as tension, but the roof relay's 2 drones plus wave 3 took 45 armour in 6 s. Knob: the splice hold time, or the guards waking only on the hold.
4. **Medium, R2: relays are far apart and walked mostly empty.** About 330 s of the 452 are walking (the street relay 336 m, then 300 m to the gantry, then 245 m to the terminal), with only the guards on the way. That is a long quiet gap at the end of the op. Breathers are short (`WAVE 4 IN 5`), so the relays get done in Approach, not between waves. Consider moving the street relay (60,400) closer to the route, or letting the breather wait while a relay is in reach.
5. **Medium, C1: H8 caught nobody, and doors did not open after `stop 3`.** In run 2 (`convoy 4242; stop 3`), no runner and no DoorOpen event came in 100 s at the rail crossing, and no enemy came within H8's 12 m arm (pivot 270,91). H1's rect had 2 runners and 3 walkers pass while it was armed; H7's pour (I tripped it at 314 s) burned 1 runner and 1 walker. So H1 and H7 work; H8 is unproven. Repro: `convoy 4242`, `stop 3`, `tp 318 72`, watch 100 s. Check whether the `stop N` dev jump skips the door timers (that would be a dev-tool bug, not a game one).
6. **Medium, C2: the truck blocks the lane behind it.** At stop 1 a pilot standing behind the truck (128,67) and walking straight at the ring cannot pass; the `check` oracle logged `FAIL softlock ... 179 to 185 s (wave 0, phase Waves)` while the QA ace pilot sat there. A human steps sideways, so this is low risk for people but a real trap for the autopilot (`HlAutopilot`) and QA pilots. Repro: `convoy 4242`, stand at 128,67, walk to 170,66.

## UI and UX

7. **Medium, U1: text on top of text.** "WAVE 4 IN 5: 4 drones, 1 walker" is drawn over "OVERHEATED: GUNS LOCKED" (06), and the JET · SPACE chip overlaps the RELAY 8 M label (04). Fix: one toast lane with a queue (`RelayFx.Tip` and the wave call share a slot).
8. **Low, U2: the Krew call box sits where tells land.** At the Warden it covers the left middle and the bottom-centre (08, and the "big one is here" box at the bottom). Move calls to the top left under the HUD while a boss is up.
9. **Low, U3: two rings at a Convoy capture** (11). HOLD THE RING · 42 M while the truck's white ring is under you; the capture ring has no beam or marker on screen. Give the capture ring the relay beam treatment.
10. **Low, U4: small text.** The garage refit warning runs off the panel (01); DZ33 says "Hot floor. Let them walk in." for H8, a swinging arm, not a pour (12); and her "I installed those powers. TAB. Use them." comes after the Warden dies.

**What reads well:** GF-1 works. SPLICE RELAYS n OF 3 with NEXT RELAY metres from wave 1's clear, the sky beams (seen from 300 m), the RELAY chips with metres, Netsight's RELAY · ROOF tag with "2 DRONES", the jet ring and the JET chip at 12 m, and the jet itself (one 0.9 s burst gets you from the ground to y 15, then you drift onto the 10 m deck). The roof relay is the beat to keep.

## Best and worst moment

- **Best:** jetting onto the furnace catwalk, HOLD E · SPLICE RELAY with the beam overhead, drones closing on both sides and the city laid out below (05).
- **Worst:** the Warden ring. You stand in a pink square, the riders tick you down 22 at a time, and after 77 s of fire the boss bar has not moved (08, 09).

## What to tune (suggestions, not applied)

- Warden leg Hp 918 to about 600 at op 2 solo, or the hull's "half while riders ride" rule only in co-op: the fight then fits in about 3 minutes on a starter Minigun.
- The Warden's riders: lock time (the sniper's `SniperLockAt` 0.5) to 0.8 on riders, or one rider at a time while a solo pilot is in the zone.
- The relay splice hold: 5 to 6 s down to 3 s solo, or the guards wake on the first E.
- The breather after the wave with a relay in reach: 5 s up to 20 s, so the relay is done between waves as GF-1 intends.

## Bugs with repro

- **W2 boss bar:** `op 2`, abandon, `op next` x4, DROP IN, `god on; relays splice all; wave 4; clear queue; killall` until Approach, `tp 510 352`, hold E, fire at the legs 60 s: legs drop, the bar stays full.
- **U1 overlap:** splice the roof relay as wave 3 ends while the gun is overheated (`relays tp 1; heat 100`).
- **C2 lane block / softlock oracle:** `convoy 4242`, `tp 128 67`, walk straight east to 170,66.
- **C1 doors after a jump:** `convoy 4242; stop 3; tp 318 72`; no DoorOpen in 100 s.

Not done: no JSON (`tools/schemas/qa-report.schema.json` wants a `<date>-playtester` name and the brief named this file), no kiter or ace sweeps, no co-op, and no Sabotage step (skipped by `op next`). Uplink seed 457074153 (run 1).
