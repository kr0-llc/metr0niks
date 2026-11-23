# Game feel: Convoy race build, 2026-11-22

**Verdict: block** for Convoy as op 2's first step. Two rubric zeros: fair (no honest solo run passed the fork) and readable (an impound reads MECH DESTROYED; the bail pickup cannot be found). Evidence is a scripted ace pilot, captures and tuning numbers, not a human hand. Co-op balance is on paper plus the pair tests. I did not run `node tests/crew/report-check.mjs` (no Bash); the JSON follows the previous report's shape.

Rubric (0 to 2): readable 0 (bail, impound), responsive 2, satisfying 1, on-theme 1, fair 0 (solo).

## What I saw first (images and numbers)

- The stop layer reads well: red GATE SHUT chip, then HOLD E ring, metres on the chip (sp-05, sp-08, sp-15). Best moment in the build.
- The race layer does not read: clock 2:58 under a tiny "IMPOUND" (sp-04), 3:51 after a clear with no add pop (sp-07), toasts sit on the clock and on OVERTIME (sp-26, coop-03).
- Solo runs: 0 of 5 past the fork; god run impounded at 14.6 min. Clock capped at 4:00 after every stop of acts 1 and 2 (3 to 58 s thrown away each), then 5:48 of act 3 against about 4:00 plus 2 x 1:00.

## (1) Legibility by beat

| Beat | Goal | Threat | Clock meaning |
| --- | --- | --- | --- |
| Depot | yes (HOLD E AT THE CAB) | no | no: 3:00 with no explanation |
| First stop | yes | yes | no |
| Clamps | chip says shoot it off | no tell, no prop | no |
| Furnace gate | yes, best beat | truck melts unseen | no |
| Fork and bail | A/B lane yes; bail no marker (GF-3) | none | the bail offer sits beside "truck is stalled" |
| Markers | no pop on the add | none | no |
| Dock, overtime | bar yes | blob hides the truck | OVERTIME hidden by a toast |
| Impound, deliver | wrong title (GF-4); no pay lines (GF-8) | | |

## (2) Pacing and challenge

Acts 1 and 2 waste 35 to 90 s a run at the cap; act 3 has no slack (GF-2). Quiet gaps: 5:48 fork to dock, broken only by clamps of about 5 s. The curve is a ramp that is flat, then a cliff at the furnace gate (truck gone in 40 s), then a wall at the dock (16 enemies, unload 154 s for a 90 s bar, GF-7). Fix order: armour and response first (GF-1), then bank time (GF-2), then dock.

## (3) Reward and agency

A stop clear is silent (GF-8). The player can play around clamps only if there is something to play: no tell, 5 of 6 bolted under a pilot that shot every one it saw (GF-6). Kiting does not save the truck, which is right for an escort; today it tips into unwinnable.

## (4) Immersion

The Foundry reads from the report camera; from the chase camera it is grey slabs and a dark box (sp-04). No sirens or State radio, one Dz33 Convoy line in total, and I could not judge audio (muted). Run time 14.6 min against 10 to 12. See GF-10.

## (5) Co-op

No desync in 9 min, rejoin inside 60 s passes, call-outs sync. But every duo lever is set against the duo and the pair bot loses the truck at the dock on seeds 4 to 6 (GF-9). A split duo gets no cue who is holding; the strip says "GET IN THE RING" with no ring drawn. Lobby does not name the mission; the down banner is cut by the strip and says "extracts".

## (6) D169 ranked, impact per effort

1. Krew radio at key events (low effort): fixes clock, clamp, bail, dock, impound legibility.
2. Three acts with banner, +time and top-up (medium): fixes cap waste and gives stops a win.
3. Convoy Netsight layer, 5 s drop marker (medium): which enemy matters.
4. Shield generator (medium to high): only after the armour knob proves tuning.
5. Energy cells (high): a solo fetch loop that parks the truck; hold until a solo run is winnable.
6. Hackable turrets (highest): a threat that out-damages drones; last.

## Land BEFORE D169 (small)

| Change | Where | Value |
| --- | --- | --- |
| TRUCK IMPOUNDED title; drop partner "still in mission" | ReportScreen | GF-4 |
| Bail ring, beam, arrow with metres, Dao line | ConvoyView, MissionHud | GF-3 |
| +time pop, MAX line, first-roll subtitle, toasts off the clock | HlHud | GF-5 |
| Clamp prop, bolt ring, Dz33 line | ConvoyView | GF-6 |
| SoloTruckArmor 1.25 to 1.5; SoloGateRespEnd 0 to 1; solo truck pull 1.0 | MissionTune | GF-1 |
| RaceCap 240 to 300; RaceMarkAddSolo 60 to 75; solo dock add 105 to 150 | MissionTune | GF-2 |
| ClampBolt 2 to 3, ClampAhead 40 to 60 (solo) | MissionTune | GF-6 |
| DockUnload 90 to 70; DockContestFill 0.33 to 0.5; LastLoadDropsCap 4 to 2 (solo) | MissionTune | GF-7 |
| Duo TruckArmor x1.15, rerun pair seeds 4 to 9 | MissionTune | GF-9 |
| Receipt lines: delivery, time, bail; lobby mission name | ReportScreen, LobbyScreen | GF-8, GF-9 |

Verifier after the knobs: same ace, seeds 4 to 7, alerts 1 and 2. Target: fork reached in at least 3 of 5, one full delivery with no god, no overtime before the dock on a clean run, route 10 to 13 min.

## Not checked

A human at the controls; audio; a human duo through stops, fork, bail and dock; branch B; exploit paths (exploit-hunter).
