# Game feel audit: map pressure, helipad extract, onboarding (2026-11-08)

Audit at `b98a8af`, on paper plus the playtester's 2026-11-08 pass (36 bot runs, 20 stills read through its report). Brief: `2026-11-08-map-pressure-onboarding.brief.yaml`. Record: the `.json` beside this file.

## Verdict: concerns

| Q | Verdict | One line |
| --- | --- | --- |
| A. Why the centre | **warn** | Every spawn, pod, boss and straggler resolves toward the mechs, scrap magnets to your feet and Enter extracts where you stand; nothing in Sim reads the Extract mark or the Route past the insertion. Standing still is the best play (GF-1 to GF-3). |
| B. Helipad extract | **warn** | Right idea: the generator already has the pad and a Route. As a plain walk it is 50 to 95 s of dead air on a game whose longest quiet gap is already 18 to 67 s. Ok with GF-4 to GF-7 built in. |
| C. First five minutes | **warn** | Five moments where a new player does not know what to do or why they were hit (GF-8 to GF-12). Block for a public, unlocked build until GF-8 and GF-9 land. |

No 0 on readable, responsive or fair in a rubric, so no block; GF-8 scores satisfying 0 (dead with 0 dealt).

## A. The loop that keeps them put (GF-1, high; GF-2, GF-3, medium)

Stand anywhere. The wave drops in sight 40 to 115 m away (`Raid.cs:649-672`) on a flow field whose only goals are the mechs (`:794`); when the band is far, `nearestShare` drops it at the band's near edge (`:695-709`). Anything not there after 20 s is marked and closes to 18 m (`:580`, `HlTune.cs:78,89`); anything still 55 m out for 15 s is dropped in again 42 to 72 m from you, the boss included (`RaidEnemies.cs:61-76`). Scrap magnets from 30 m (`HlTune.cs:97`). Wave 5 clears, Enter extracts anywhere and the floor scrap teleports to the nearest mech (`Raid.cs:605-618`). The title card says it out loud: "Hold the street" (`HlHud.cs:186`). The podium finale the GDD promises (`gdd.md:500`) cannot happen: from the avenue every podium node is past `SpawnMaxPath` 115, so wave 5 and its boss come down to the street. Pods (40 to 85 m along the path) are the one movement ask and cost nothing to skip: the ace took 3 of 10 (`ace-9-L3.json`).

## B. Helipad extract, how to make it not a chore (GF-4, high; GF-5 to GF-7, medium)

- **Geometry:** pad centre at x 378, z 24 or 312, the corner diagonally opposite the insertion street (`RaidGen.cs:280-290`). Insertion to pad: about 445 m straight, 700 to 800 m along the Route (ramp, deck, skybridge, plaza, walkway). Avenue centre to pad about 400 m; plaza to pad about 300 m.
- **Walk time at 8 m/s:** insertion 90 to 100 s (75 to 80 with dashes); avenue 50 s; plaza 38 s.
- **Perceivable:** the 3 m pink corner posts vanish at 400 m. A 20 m beacon column at the Extract mark, seen from the insertion, and the mark on the Netsight map with a distance read-out.
- **Interpretable:** one line in the pod-marker language under the wave counter: "LIFT INBOUND · GET TO THE PAD · 312 M".
- **Timely:** no global countdown. The hold starts when the first mech is within 18 m of the mark.
- **Starting numbers:** breath 8 s after wave 5 clears; trickle 1 drone every 8 s dropped 50 to 80 m **ahead** on the Route in sight, cap 4; 1 sniper perched on the civic strip when the team passes AvB; no walkers in the trickle (2.4 m/s never catches 8 m/s). Pad hold 20 s: 2 drones + 1 walker every 10 s, cap 6, last 2 marked; the lift lands at 20 s, leaves at 25 s, Enter boards early once landed. Route scrap: 3 to 5 cubes per Route waypoint from the ramp top on, 20 to 30 scrap in all (a trail, not a payoff).
- **Where it would be a chore:** enemies spawned behind a running mech (GF-5); a 6 s card, then a walk, then a hold, three waits in a row (GF-6: move the Extract-or-Overtime card to the lift landing, F = hold the pad for wave 6 at x1.5; kr0's call); the straggler recall running during the walk, which turns the walk back into the standing fight.
- **Co-op (GF-7, kr0):** the lift waits up to +15 s while a living mech is within 40 m; a dead partner banks (GDD). A living mech off the pad at lift-off: left behind or banks what it holds, kr0 decides, and the prompt says it.
- **Measure in the ace runs:** add metres travelled and max distance from insertion per mech (the run JSON has neither); WaveCleared(5) to Extracted, target 60 to 110 s from the avenue, red above 150; longest gap with no enemy within 60 m in the lift phase, under 12 s; lift-phase damage 10 to 20 % of the raid; L1 ace extract not below today's 2 of 6; max distance over 350 m in every extracted run; loopback: how often the lift wait triggers.

## C. The first five minutes, in order (GF-8, GF-9 high; GF-10 to GF-12 medium)

| # | Moment | Why it fails | Smallest fix |
| --- | --- | --- | --- |
| 1 | 6 to 23 s: dead standing still, 0 dealt | 3 drones x 7 dmg / 2.2 s after a 6 s grace; orbs read pink (#fec5d3); the tip never says "move" | Tip line "Orbs are slow: keep walking"; one-shot toast on the first DroneTell; dark red orbs with a rim; L1 wave 1 at 2 drones or `DroneFireEvery` 2.8 |
| 2 | Shift does nothing on treads | Footer is one fixed string (MINIGUN, SHIFT DASH, F9 AUTOPILOT, `HlHud.cs:175`); `Raid.cs:273` guards DashDenied with `!NoDash`, so no event fires | Footer from the loadout, no F9; emit DashDenied reason 4 and toast "No dash: Siege treads" |
| 3 | Shotgun hits nothing at 40 m | `ShotgunRange` 30 vs `DroneRange` 40.6; drones hold there until marked; no range bar in the garage | Red card line "Drones hold at 40 m: close in"; a Reach chip; or range 45 (architect) |
| 4 | "40 > 34 Bandwidth", "BANDWIDTH 0" | No sentence anywhere says what Bandwidth is or how it fills (`GarageScreen.cs:303`, `HlHud.cs:333`) | "40 Bandwidth · Mk II 34"; one line under the hand title; "+10" pulse on the bar |
| 5 | "What now?" has no answer; Tab shows a covered map | The HUD's only instruction is "WAVE 1/5 · 3 LEFT"; the street HUD covers a third of the map while the mech is braced | Phase objective line under the wave counter (wave, pad distance, hold timer); hide the combat HUD and boss bar while the map is open; one label per pod |

## Top 5 fixes

1. GF-4: the pad phase with the trickle ahead, the beacon, the hold on first step, route scrap (architect plan; GDD Extract and Bands rows for kr0).
2. GF-9: footer from the loadout and a DashDenied reason for treads (implementer, small).
3. GF-8: "keep walking" in the tip, a first-orb toast, dark red orbs, a gentler L1 wave 1 (implementer, juicer; the wave number is kr0's).
4. GF-1 and GF-2: band drops honest for waves 3 to 5, the wave 5 boss exempt from the straggler recall, title card copy (architect).
5. GF-12: an objective line and a clear map (implementer).

## Not checked

No position log exists for the "stayed in the centre" observation; stills not viewed; co-op two-house play; alternative pressure mechanics (lockdown sweep from the west, vault scrap cache, uplink spike) as rule changes for kr0; lore and art queries for the lift and the pad; sound cues for the lift.
