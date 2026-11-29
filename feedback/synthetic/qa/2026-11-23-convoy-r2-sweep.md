# Convoy round 2 sweep (verifier, numbers only), 2026-11-23

Probe: `unity/Assets/Hardlight/Tests/QA/QaConvoyRound2Sweep.cs` (one `[Test]`, about 18 min wall: 30 runs, the solo ace runs 45 to 100 s each). Foundry Convoy, alert 2, seeds 4 to 13, protocol 81, no knob changed, nothing asserted. Raw rows: `tuning-runs/2026-11-23-convoy-r2-sweep.jsonl` (30 lines).
Pilot: `QaOpPilot` ace plus the playtester's clamp hands (as `QaConvoyFunProbe`). **Hazard hands:** the ace trips an armed hazard (`DevTripHazard`) when 3 or more State enemies stand in its rects or arm band, the pilot is within 70 m of it and is not inside the area (+2 m). The pair is `ConvoyBot` (2 pilots, immortal mechs). Honest armour for the ace.

**Reading note.** The ace dies before delivery in 19 of 20 solo runs (the 20th loses the truck), so every "delivered" criterion fails at the root, and the hazard numbers come from the first 2 to 7 minutes only: the ace never reaches H4, H5 or H6 and reaches H1/H7/H8 only before dying. Read the hazard rows as "what the hazards did before the pilot died", not as a verdict on the hazard kit.

## 1. Solo winnable (criterion 1) and duo (criterion 2)

| | Reached cp 2 | Cleared cp 2 | Delivered | Pilot deaths | Median run (min) | Truck armour min (mean) | Truck armour end (mean) | Dock clock |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Ace with hazard hands | 4 / 10 (seeds 4, 5, 9, 13) | 3 / 10 | **0 / 10** | 9 / 10 (seed 12: truck destroyed, pilot alive) | 4.9 (died 1.7 to 6.6) | 0.647 | 0.652 | none reached |
| Ace without hands | 3 / 10 (4, 5, 9) | 1 / 10 | **0 / 10** | 9 / 10 (seed 12 as above) | 3.7 (1.7 to 8.3) | 0.671 | 0.672 | none reached |
| Scripted pair | 10 / 10 | 10 / 10 | **10 / 10** | 0 (immortal) | 11.7 | 0.536 | 0.536 | 0:52.7 left at the dock, every seed (clock at the dock 202.7 s) |

Targets: cp 2 in at least 6 of 10 (hands: 4, **fail**); delivered 2 to 8 of 10 (0, **fail**); hands deliver at least 2 more than no hands (0 more, **fail**, though hands reach cp 2 once more and clear it twice more); pair delivers at most 9 of 10 (10, **fail**: the pair is never harder than solo, but its delivery is certain and its dock clock is the same 52.7 s in all ten seeds, a clock model, not a fight). Run lengths for the pair, 11.7 min, are inside 10 to 12.
Per seed, hands run minutes: 4: 6.6, 5: 5.3, 6: 4.6, 7: 2.3, 8: 1.8, 9: 6.6, 10: 1.7, 11: 2.7, 12: 5.4, 13: 6.6. Seeds 7, 8, 10, 11 die inside 3 minutes (the furnace-gate leg, the known pilot-killer); seed 12 loses the truck at 5.4 min with the pilot alive.

## 2. Truck damage split

| | Total TruckHit damage (10 runs) | By runners | By others | Hits (runner / other) |
| --- | --- | --- | --- | --- |
| Ace with hands | 5,349 | **0** | 5,349 | 0 / all |
| Ace without hands | 4,815 | **0** | 4,815 | 0 / all |
| Pair | 6,243 | **0** | 6,243 | 0 / 69 per run |

Runners seen (distinct ids ever flagged `Runner`): ace hands 38, no hands 33, pair 147 (about 15 a run). **Runner share of truck damage: 0% in all 30 runs.** Runners were flagged when the hit landed (flag read from the live enemy, or any id ever seen as a runner). Runners never reach the truck as runners: a pilot inside 4 m or any hit peels them (GDD-D195 (9), EX-1), the ace is truck-first and the pair stays near the truck, so a runner is either peeled or killed before it bashes. The rule is invisible in the damage numbers with these pilots. Whether a pilot who ignores the truck sees runner damage is untested.

## 3. Hazards (criterion 4)

The map has 8 hazard groups (H1, H2 = H2a and H2b, H3 to H8), not 6. Fired = group has any record fired.

| Hazard | Kind, stop | Ace with hands: runs fired (of 10) | State kills (walkers, drones) | Hurt (distinct) | Hazard kills per run | Pilot hurt by it | Ace without hands | Pair (bot never trips) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| H1 | pour, stop 2 | 0 | 0, 0 | 0 | 0 | 0 | 0 | 0 |
| H2a | pour, stop 3 | 1 | 2, 0 | 3 | 0.2 | 0 | 0 | 0 |
| H2b | pour, stop 3 | 2 | 0, 0 | 1 | 0 | 0 | 0 | 0 |
| H3 | drop, stop 4 (shuts D4) | 4 | 13, 0 | 13 | **1.3** | 0 | 0 | 0 |
| H4 | drop, stop 5 | 0 (never reached) | 0 | 0 | 0 | 0 | 0 | 0 |
| H5 | pour, stop 4 | 0 (never reached) | 0 | 0 | 0 | 0 | 0 | 0 |
| H6 | pour, stop 7 | 0 (never reached) | 0 | 0 | 0 | 0 | 0 | 0 |
| H7 | pour, stop 2 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| H8 | sweep, stop 3 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |

- **Groups fired per run (hands):** 1, 1, 1, 0, 0, 1, 0, 0, 0, 2 (seeds 4 to 13); 2 distinct groups ever fire (H2, H3). Target at least 4 of 6 per run: **fail** (max 2 of 8; the ace dies first). Without hands: 0 fire (nothing in the kit trips unless pilots shoot it).
- **Hazard kills as a share of route kills:** hands 15 of 252 kills = **6.0%** over all runs; 15 of 189 (7.9%) in the five runs where one fired. No run was delivered, so the delivered-run criterion (15 to 40%) is unmeasured; the figure is below the band either way. Every hazard kill is a walker (13 from H3, 2 from H2a); no drone has died to a hazard in any run.
- **Hazard kills the pilot who fired it:** 0 of 20 solo runs (no hazard hit on a pilot, `MechHit` B 8 or 9, anywhere). Target at most 1 of 10: pass (the hands pilot also skips a hazard it stands in, 0 times needed).
- Hazard hits on a runner: 5 of H3's 13 kills (a runner killed by a drop reads as crossed and killed), 1 of H2a's 2.

### Runner paths through hazard bands (distinct runners entering the area while armed or tripped, and while a pour is live)

| Hazard | Ace hands: armed/tell | live | Ace no hands: armed/tell | live | Pair: armed/tell | live |
| --- | --- | --- | --- | --- | --- | --- |
| H1 | 5 | 0 | 5 | 0 | 0 | 0 |
| H2a | 9 | 2 | 9 | 0 | 14 | 0 |
| H2b | 8 | 0 | 7 | 0 | 16 | 0 |
| H3 | 7 | 0 | 6 | 0 | 18 | 0 |
| H4, H5 | 0 | 0 | 0 | 0 | 0 | 0 |
| H6 | 0 | 0 | 3 | 0 | 13 | 0 |
| H7 | 4 | 0 | 4 | 0 | 0 | 0 |
| H8 | 8 | 0 | 7 | 0 | 16 | 0 |

(The pair's 147 runners cross H2, H3, H6 and H8 and none of H1, H4, H5, H7; the pair never trips a hazard.) Runners cross H2, H3, H8 and H1 in numbers; they do so with the hazard armed and nobody shooting it, so a hazard is "in the way" of runners more often than the pilots use it. H7 is crossed only by the solo runs (the pair never goes near it).

## 4. Scripted pair

Delivered 10 / 10, run 11.7 min (11.8 once), dock clock 0:52.7 in every seed, truck armour end 0.44 to 0.65 (mean 0.536). The bot is a timing model with immortal mechs; kill and hazard counts for it are 0 because it consumes the event list itself (kills are not read from it).

## Hazards killing under 1 walker per run (the Foundry map thread's list)

Measured on the ace-with-hands runs (10 seeds, died before most of the route). Door = nearest spawn door by mouth centre. Coordinates are x, z in metres from `foundry.json` (`ext.hazards`, `ext.doors`).

| Hazard | Walkers per run | Trigger (x, y, z) | Kill band | Nearest door (mouth rect x0,z0,x1,z1; route m; distance) | Note |
| --- | --- | --- | --- | --- | --- |
| H1 | 0 (fired 0; 5 runners crossed armed) | 218, 18, 88 | rects 214,83 to 230,89 | D1 196,94 to 204,100; 154 m; 25 m | Ace never trips it: fewer than 3 State enemies in the 16 x 6 m band at once, or out of the 70 m hands range |
| H2a | 0.2 (1 run) | 350, 10, 102 | rects 342,84 to 358,98 | D2 346,91 to 354,97; 274 m; 3 m | Band sits on D2's mouth: walkers appear inside it, so it only kills a door burst if tripped right at the door |
| H2b | 0 (fired in 2 runs, 1 hurt) | 262, 10, 103 | rects 252,82 to 288,100 | D3 281,87 to 287,95; 523 m; 14 m | Fires, but the 36 x 18 m slag pool hurt 1 walker in 2 fires: walkers had left it or came from D3 (its mouth is at the band's east edge) |
| H4 | 0 (never reached) | 264, 11, 327 | rects 248,321 to 272,333 | D7 248,340 to 254,348; 818 m; 19 m | Untested by this ace |
| H5 | 0 (never reached) | 188, 13, 240 | rects 160,234 to 186,246 | D5 148,236 to 154,244; 699 m; 22 m | Untested by this ace |
| H6 | 0 (never reached) | 434, 2, 230 | rects 430,210 to 444,250; seconds 12 | D10 437,226 to 443,234; 1,031 m; 3 m | Untested; only 13 pair runners crossed it |
| H7 | 0 (fired 0; 4 runners crossed) | 221, 9, 76 | rects 222,74 to 238,82 | D1 196,94 to 204,100; 36 m | Band is 16 x 8 m off the lane's north side: runners cross it armed but the ace rarely has 3 enemies in it |
| H8 | 0 (fired 0; 8 runners crossed) | 270, 12, 92 | pivot 270,0,91; arm 10 m; sweep 0 to 180 deg; band 4 m | D3 281,87 to 287,95; 523 m; 14 m | Same lane x 252 to 288 as H2b; the 10 m half-disc is small next to H2b's 36 m pool |

H3 (drop, trigger 168,12,130; rects 148,104 to 184,128; door D4 148,112 to 154,120) is the only hazard above 1 a run (1.3 walkers, 13 kills in 4 fires), and it kills at D4's mouth where the door shuts, so its walkers are in the band by construction.

## What this means against the round 2 fun criteria

1. Solo winnable: **fail** (4 of 10 cp 2, 0 of 10 delivered). The pilot-killer legs are before checkpoint 2 (furnace gate, rail crossing), as in round 1b; the map and hazard changes have not moved it.
2. Hazards are tools: **fail** on fired (max 2 of 8) and share (6%); no hazard hurts a pilot.
3. Runner share of truck damage: **0** in every run; the runner rule has no effect on armour for these pilots.
4. Duo: delivers 10 of 10 with a fixed 52.7 s at the dock; the "at most 9" check fails and the scripted pair does not reflect fights.
5. Hand-played confirmation still needed: the ace's hands trip hazards with `DevTripHazard` and never aim, so every number above is an upper bound for how often a real pilot trips them.

Caveats: attribution by event order within a tick (a hazard's EnemyHit by the same pilot inside its area; slag pulses by position inside a live pour's rects); no `Sim/` change, nothing in the probe writes game state except `DevTripHazard`. The first utest of the probe reported FAIL from NUnit's default 180 s timeout (the run completed all 30 rows); the test now has `[Timeout(1800000)]`.

## Rerun B (2026-11-23 22:40-23:15Z, protocol 86, moved H1/H7/H8 bands ba5f9878; tuning-runs/2026-11-23-convoy-r2-sweep-b.jsonl)

Fixed before this run: truck damage from rams and tick blasts now names its attacker (the first run's "runners 0%" was this gap); each run builds its own tune (the first run's 9c switch leaked through the shared default); the ace fetches repair pods under 70%.

| Group (10 runs, seeds 4-13) | cp2 | delivered | pilot died | truck end (median) | runners' share of truck damage | hazard kills / route kills |
| --- | --- | --- | --- | --- | --- | --- |
| ace, hazard hands, accepted peel (10 m, 4 m band) | 3 | 0 | 7 (2 truck lost, 1 impounded) | 0.95 | 26% | 11 / 235 (5%) |
| ace, hands, 9c (peel on hit only) | 3 | 0 | 7 | 0.95 | 27% | 11 / 253 (4%) |
| ace, hands, solo leg walkers x0.75 | 3 | 0 | 7 | 0.95 | 26% | 11 / 235 (5%) (0.75 rounds to the same counts) |
| ace, hands, solo leg walkers x0.5 | 5 | 0 | 10 | 0.83 | 34% | 5 / 240 (2%) |
| scripted pair (timing model) | 10 | 10 | 0 | 0.50 | 3% | n/a |

Readings:
- Runners: with the honest attribution, the accepted peel already lands in the 15-40% target (26%); 9c adds 1 point. 9c is not needed.
- Solo: the walker scale is not the lever. 0.75 changes nothing; 0.5 (below the 0.6 floor) lifts cp2 to 5/10 but still delivers 0 and the pilot dies 10/10. Half the solo deaths come under 3 minutes (seeds 4, 6, 10, 11, 13: the weigh-gate to furnace-gate legs). SoloLegWalkerScale stays 1 (no play change).
- Hazards per hazard (accepted-peel group, 10 runs; all trips are the probe's hazard hands, never the pilot's own fire): H3 fired 3, 8 walkers; H2a fired 1, 3 walkers; H1 fired 1, 0 kills; H2b, H7, H8 never fired though 5-6 runners crossed each while armed; H4-H6 never reached. Hands only trip with 3+ enemies inside, so runners walking through one at a time never set them off: a human would trip on a single runner to save the truck.
- Ace skill: dash-dodges rams, orbs and sniper locks, jets out of melee, Netsight, fetches pods; no cover, and its truck tether overrides some dodges. Not uniquely weak (the deep playtest's agents died the same way).

## Rerun C (2026-11-24 00:45-01:40Z, protocol 89 tree: knobs off by default, set per run; hazard hands also trip on one runner; tuning-runs/2026-11-23-convoy-r2-sweep-c.jsonl)

| Solo ace, 10 seeds | cp2 | delivered | pilot died | death times (s) | truck end (median) | runners' share | hazard kills |
| --- | --- | --- | --- | --- | --- | --- | --- |
| base | 4 | 0 | 10 | 109, 112, 112, 134, 154, 164, 414, 431, 456, 519 | 0.78 | 36% | 22/275 (8%) |
| armour x1.5 | 7 | 0 | 9 | 122, 285, 289, 329, 403, 424, 432, 435, 477 | 0.34 | 28% | 34/386 (9%) |
| marker pods (kr0's pick, now live) | 4 | 0 | 9 | 109, 112, 112, 134, 154, 164, 414, 431, 516 | 0.78 | 35% | 22/303 (7%) |
| armour x1.5 and pods | 7 | 0 | 9 | 122, 285, 289, 329, 403, 424, 432, 435, 483 | 0.34 | 31% | 34/423 (8%) |

- Pods alone miss the target by the whole margin: cp2 4/10 (target 6), delivered 0/10 (target 2 to 8). Route markers only exist in act 3, after most deaths, so the pods almost never reach a solo pilot.
- Armour x1.5 meets cp2 (7/10) but still delivers 0/10; with the pilot alive longer the truck now ends at 0.34 (real damage). No overshoot.
- Opening pressure on a solo pilot, per minute over the first 3 minutes (Convoy base vs Undercity op 1, the Uplink): walkers 2.2/2.1/1.3 vs 3.0/1.9/1.0, rams landed 0.3/1.4/1.0 vs 0.0/0.4/0.0, shots landed 0.3/1.6/1.3 vs 0.0/1.2/0.2. Walkers are about the same; rams landed are about 3x op 1's in minutes 2-3. The pilot is tied to the truck, so walkers reach him: the leg's ram pressure, not the walker count, is the likely fix.
- Hazards (hands trip on one runner): H1 fired 5 (5 walkers), H2a 7 (6 walkers, 1 drone), H3 3 (8 walkers), H7 5 (1 walker), H8 1 (1 walker), H2b, H4-H6 0. 7-9% of kills, below 15%.

## Rerun D, the solo lever sweep (2026-11-24 00:48-01:55Z, protocol 94 tree: main with the truck-nose slide (cedb5f84) and the solo marker pods live; levers set per run, off on main; tuning-runs/2026-11-23-convoy-r2-sweep-d.jsonl)

| Solo ace, 10 seeds | cp2 | delivered | pilot died | death times (s) | truck end |
| --- | --- | --- | --- | --- | --- |
| base (main as it plays) | 10 | 0 | 8 (2 truck lost) | 306, 362, 374, 386, 404, 415, 430, 437 | 0.36 |
| ram wind-up x1.5 on legs 1-2 | 9 | **1** | 7 | 83, 362, 386, 404, 415, 437, 440 | 0.37 |
| half walkers on legs 1-2 | 10 | 0 | 8 | same as base | 0.36 |
| early pod at metre 95 | 6 | 0 | 6 (4 truck lost) | 245, 252, 402, 414, 419, 428 | 0.50 |
| wind-up x1.5 and early pod | 6 | 0 | 7 | 107, 252, 296, 414, 419, 428, 448 | 0.58 |
| half walkers and early pod | 6 | 0 | 6 | 245, 252, 402, 414, 419, 428 | 0.50 |
| solo roll ring 18 m (GDD rule, measured only) | 7 | 0 | 8 | 84, 232, 383, 383, 386, 387, 464, 474 | 0.52 |

- The opening wall is gone on main: the truck-nose slide (the ace was standing behind the truck at the weigh-gate) and the live pods give cp2 10/10. Legs 1-2 levers now change nothing (half walkers) or little.
- The late wall: every late death is on the act 3 leg, rolling from checkpoint 2 to the dock (stop 9), at route metres 740-840, 4 to 8 walkers within 30 m, killed by rams (70-110 of the pilot's ram damage after cp2, shots 8-50). Clamps are rarely on; the truck is still at 400-900 when the pilot dies. Walkers pile up on that long leg faster than a solo pilot can kill them, and the 12 m ring keeps the pilot in their reach.
- The early pod hurts: the detour costs the truck (4 of 10 trucks destroyed). The 18 m ring does not help either (8 deaths).
- Only ram wind-up x1.5 delivered once (1/10).

## Rerun E, act 3 levers (2026-11-24 02:16-03:20Z, protocol 96 tree, Unity batchmode (Mono) through utest; levers off on main; tuning-runs/2026-11-23-convoy-r2-sweep-e.jsonl)

| 10 seeds | cp2 | delivered | pilot died | trucks lost | truck end | runners' share | dock clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| solo base | 10 | 0 | 8 | 2 | 0.36 | 25% | - |
| a1: solo act 3 drops 0.75 (count and interval) | 10 | 0 | 10 | 0 | 0.47 | 23% | - |
| a2: solo act 3 drops 0.5 | 10 | 0 | 8 | 2 | 0.47 | 21% | - |
| b: solo ram wind-up x1.5 all mission | 7 | 0 | 7 | 3 | 0.41 | 25% | - |
| a1 + b | 7 | 0 | 9 | 1 | 0.59 | 30% | - |
| c4: solo act 3 live leg-walker cap 4 | 10 | 0 | 7 | 3 | 0.44 | 22% | - |
| pair base (ConvoyBot) | 10 | 10 | 0 | 0 | 0.56 | 4% | 203 s every run |
| pair a1 + b | 10 | 10 | 0 | 0 | 0.56 | 4% | 203 s (identical: the knobs are solo-gated) |

- No config lands solo delivery in 2 to 8 of 10: every group delivers 0. Halving act 3's drops or capping live leg walkers at 4 does not stop the deaths, so the act 3 drop rate is not the wall either.
- Walkers do accumulate on that leg (no live cap existed; drops come on their timer), but capping them at 4 changes deaths only from 8 to 7.
- Next question for the design: what else is on the act 3 leg for a solo pilot (garrisons ahead, set ambushes, the sniper, act 3 markers' drops, clampers), and whether the scripted ace's truck tether makes act 3 unwinnable for it rather than for a person. A hands-on solo playtest of act 3 is the cheapest next check.

## Rerun F, the solo act 3 stagger (GDD-D195 (11) Proposed; 2026-11-24 07:52-08:42Z, protocol 101, Unity; tuning-runs/2026-11-24-convoy-r2-sweep-f.jsonl)

| Solo, 10 seeds | cp2 | delivered | died | trucks lost | truck end | runners | dock clock | seed 4 act 3 pieces (s) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| base | 9 | 0 | 9 | 1 | 0.62 | 24% | - | 355, 361, 393, 396, 430, 440, 453, 463, 475 |
| stagger 30 s | 9 | 1 | 6 | 3 | 0.40 | 24% | 292 | 355, 385, 431, 461, 491, 521, 582, 602 |
| stagger 20 s | 9 | 0 | 10 | 0 | 0.64 | 21% | - | 355, 375 |
| stagger 30 s and ram wind-up x1.5 | 7 | 2 | 5 | 2 | 0.59 | 24% | 292, 300 | 353, 383, 427, 457, 490, 520, 583, 603 |

- The stagger spaces the pieces (30 s steps through 521; one 20 s gap at 582-602 is a piece outside the gate, likely a marker or stop drop). Deaths move later (400-614 s). 30 s with the slower wind-up reaches 2/10, the bottom of the target; the clock is not the limit (292-300 s at the dock).

## Rerun G, with H5 and H7 moved (7ceba132, protocol 102; hands trip on one runner; tuning-runs/2026-11-24-convoy-r2-sweep-g.jsonl)

| Solo, 10 seeds | cp2 | delivered | died | trucks lost | truck end | runners | hazard kills |
| --- | --- | --- | --- | --- | --- | --- | --- |
| base | 9 | 0 | 10 | 0 | 0.50 | 25% | 39/477 (8%) |
| stagger 30 s | 9 | 0 | 7 | 3 | 0.40 | 25% | 36/460 (8%) |
| stagger 30 s and ram wind-up x1.5 | 7 | 1 | 6 | 2 | 0.75 | 23% | 30/477 (6%) |

Per hazard (base; fires, kills, runners crossing armed): H1 2, 3, 2; H2a 8, 8, 8; H2b 5, 0, 12; H3 4, 12, 5; H4 0; H5 4, 1, 17; H6 2, 3, 5; H7 3, 0, 2; H8 7, 12, 12. H8 now works (12 kills). H5 sits on the pack (17 runners crossed armed) but kills 1 in 4 fires: the pour (25 a second, 8 s) does not kill a 192 hp walker that walks through it. With the stagger, H5 never fired (the pack arrives in smaller groups, under the hands' threshold).
- H5 alone does not get solo into 2-8/10 (0/10); H5 with the stagger and the slower wind-up gives 1/10 (2/10 in rerun F: noise at 10 seeds).

## Rerun H, the pour x2 (GDD-D195 (12) Proposed; 2026-11-24 10:15-10:54Z, protocol 103, Unity; tuning-runs/2026-11-24-convoy-r2-sweep-h.jsonl)

| Solo, 10 seeds | cp2 | delivered | died | trucks lost | truck end | runners | hazard kills | walker seconds in a live pour (median) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| base | 9 | 0 | 10 | 0 | 0.50 | 25% | 39/477 (8%) | 3.6 (35 walkers) |
| stagger 30 s | 9 | 0 | 7 | 3 | 0.40 | 25% | 36/460 (8%) | 4.5 (21) |
| pour x2 | 9 | 0 | 7 | 3 | 0.24 | 31% | 39/526 (7%) | 2.8 (32) |
| **stagger 30 s and pour x2** | 9 | **3** | 6 | 1 | 0.50 | 19% | 33/558 (6%) | 2.8 (16) |

- Walkers spend 2.8 to 4.5 s in a live pour (measured), so 25 a second does 70-110 of a walker's 192: the pour alone cannot kill what crosses it; x2 does 140-225.
- Stagger 30 s with pour x2 is the first config in target: 3/10 solo deliveries, the truck still ends at half (0.50) and runners deal 19% (inside 15-40%).
- The hazard share stays 6-8%: H5's lamp is behind the lane wall (playtest) and it only fires under the bot's crowd rule; that is the Foundry map thread's fix.

## Rerun I, live rules after H5's and H1's lamps moved (c4d605bf, protocol 105, Unity; stagger live, pour x2 by override; tuning-runs/2026-11-24-convoy-r2-sweep-i.jsonl)

| 10 seeds | cp2 | delivered | died | trucks lost | truck end | runners | hazard kills |
| --- | --- | --- | --- | --- | --- | --- | --- |
| solo, live rules (stagger 30 s) | 9 | 0 | 8 | 2 | 0.42 | 28% | 36/472 (8%) |
| solo, live rules and pour x2 (now live, GDD-D195 (12)) | 9 | 1 | 6 | 3 | 0.42 | 29% | 32/508 (6%) |
| pair (ConvoyBot), live rules | 10 | 10 | 0 | 0 | 0.59 | 4% | 0 (the bot trips none) |

Per hazard, solo live rules (fires, kills): H1 2, 3; H2a 8, 8; H2b 5, 0; H3 4, 12; H4 0; H5 6, 0; H6 2, 1; H7 3, 0; H8 7, 12. With pour x2: H1 2, 3; H2a 7, 8; H2b 4, 0; H3 5, 11; H5 5, 0; H6 1, 0; H7 3, 0; H8 6, 10.
- H5 now fires (5-6 runs; its lamp is shootable) but kills nothing even at x2: the pack passes its band before the pour builds, or walks the band's edge. H2b and H7 also kill nothing. H3 and H8 do most of the hazard work.
- Solo deliveries on live rules: 0/10, and 1/10 with pour x2 (rerun H's 3/10 for stagger and pour x2 was on the tree before the lamp moves; 10 seeds swing by two either way).
