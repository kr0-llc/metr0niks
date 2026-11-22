# Convoy race playtest: ranked findings (2026-11-22)

kr0: "Do a dedicated play test of convoy. Multiple QA agents. The mission should be easy to follow. Comment on the immersion, play feel, balance, etc. Do single player and co op."

Build: main 14e693c6, Convoy race Slice A ([GDD-D161](../../../decisions/gdd-decisions.md)). The [GDD-D169](../../../decisions/gdd-decisions.md) revision (shield generator, energy cells, hackable turrets, Convoy Netsight layer, Krew radio, three acts) is accepted but **not built**, so it is judged as missing, not as bugs. Audio was off for every run.

## The four passes

| Pass | Agent | Report |
| --- | --- | --- |
| Solo, hands-on in the Editor (ace pilot driven by script, paused and read at every beat; 30 captures) | playtester | [solo](2026-11-22-convoy-playtest-solo.md), captures `art/hardlight/playtest/2026-11-22-convoy-playtest/sp-*` |
| 2-player co-op, two dev players over LAN (host and guest, rejoin, wipe; 17 captures) | co-op tester | [co-op](2026-11-22-convoy-playtest-coop.md), captures `coop-*` in the same folder |
| Break plan (18 solo, 12 co-op scenarios) and code audit | anomaly-hunter | [audit](2026-11-22-convoy-race-anomaly-audit.md), [plan](plans/2026-11-22-convoy-race-break-plan.md) |
| Fun gate from the captures and numbers | game-feel | [verdict](../game-feel/2026-11-22-convoy-playtest-build.md): **block** for Convoy as op 2's first step |

Limits: the hands are scripted bots, not a human; co-op autopilot does not escort the truck, so no co-op run reached a stop, clamp, fork, bail or dock (co-op balance is read from code and the pair tests). kr0's own play still decides.

## Verdict

- **Easy to follow:** the stops, yes (the objective chip with metres is the best UI in the mission: "GATE SHUT · CLEAR THE GUARDS · CONSOLE 52 M"). The race layer, no: nothing explains the clock, adds don't pop, clamps and the bail pickup have no marker in the world, and the Krew say nothing about the race.
- **Balance:** too hard solo. 0 of 5 honest ace runs (alerts 1 and 2) reached the fork alive; the truck melts at the furnace gate. The clock sits at its 4:00 cap for two acts, then wins by itself in act 3 (a god-mode run was impounded at the dock after 14:36). Co-op: every duo lever is tuned against the duo, and the pair test loses the truck at the dock on seeds 4 to 6.
- **Feel:** the truck crawls at 3 m/s, so you circle it; fights become one blob on the truck where the clamper vanishes; overheat lock is constant.
- **Immersion:** from the chase camera the route reads as a grey test lane; no sirens, no State radio. D169's alarms, radio and three acts target exactly this.
- **Co-op:** stable. StateHash equal on every shared tick (39 of 39), a guest rejoin works, the clock and objective match on both screens.

## Findings, by severity

| # | Sev | Finding | Fix | Status |
| --- | --- | --- | --- | --- |
| 1 | Blocker | Solo Convoy cannot be finished at alert 1 or 2 (truck aggro piles 8 to 16 enemies on the truck; the furnace gate is a cliff) | Tuning proposal P1 below | Proposal (numbers: kr0) |
| 2 | High | The clock is capped for acts 1 and 2 (35 to 90 s thrown away), then act 3 plus the dock can't beat it; the dock's 90 s unload took 154 s contested | Proposal P2 | Proposal |
| 3 | High | An impound reads MECH DESTROYED with the mech at full armour; co-op partner line says "still in the mission" | TRUCK IMPOUNDED title, partner line | Fixed |
| 4 | High | The bail pickup has no ring, beam or arrow; the edge arrow points at a repair pod while Spooky J says "get back to it" | Juicer: bail ring, beam, edge arrow with metres; Dao line | Proposal P3 (view) |
| 5 | High | Clamper and clamp have no tell (5 of 6 bolted with the pilot hunting them) | Juicer: clamp prop and bolt ring; P1's clamp knobs | Proposal P3 |
| 6 | High | The OVERHEATED toast covers the clock and OVERTIME in almost every fight | Move toasts off the clock | Fixed |
| 7 | High | Dev `convoy` in a co-op lobby is silently replaced by the op's Uplink raid | Keep the dev request until the raid starts | Fixed |
| 8 | High | A destroyed truck still loses the mission after DELIVERED (no guard after delivery) | Rule call: does a delivered truck still count? | Question for kr0 |
| 9 | Medium | Adds land silently (no "+1:45", no MAX); nothing says what 0:00 means; Krew silent on every race beat | +time pop (juicer); D169 radio | Proposal P3 / D169 |
| 10 | Medium | Delivery and bail both read EXTRACTED; no delivery, time-left or half-pay line | Receipt titles | Fixed |
| 11 | Medium | Guest who leaves keeps an idle live mech: blocks the bail, holds overtime, keeps duo numbers (suspected) | Drop a left pilot from the race checks | Needs a co-op run |
| 12 | Medium | Down banner says "IF YOUR TEAM EXTRACTS" in a Convoy and runs into the partner card | Convoy wording | Fixed |
| 13 | Medium | Lobby never names the mission; guest can't tell it is a Convoy | Lobby line | Proposal P3 |
| 14 | Medium | CONTRACT toast and "NEW MONSTER" card cover the objective mid-fight | Hold cards while a stop or clamp is live | Proposal P3 |
| 15 | Medium | Fork lock is cumulative and lane A wins ties (one pilot brushing a ring commits the team) | Drain `forkT` off the ring | Proposal (Sim) |
| 16 | Medium | No way to set the clock in a test | Dev `race SECONDS` | Fixed |
| 17 | Medium | QA autopilot ignores the truck, so automated co-op Convoy runs stall at the depot | Escort policy for `HlAutopilot` | Proposal (tooling) |
| 18 | Low | "NEW MONSTER" / "MONSTERS" for State units; rejoined guest sees "Pilot 1"; partner card stays full after a leave; `restart` in a Convoy drops an Uplink raid | Text and dev fixes | Open |

## Proposals (not built; need kr0 or the full crew)

- **P1 Solo survival (`MissionTune`, Sim, protocol bump):** `SoloTruckArmor` 1.25 to 1.5; solo `TruckAggro` 1.25 to 1.0; `SoloGateRespEnd` on; solo `ClampAhead` 40 to 60 m and `ClampBolt` 2 to 3 s; solo `LastLoadDropsCap` 4 to 2. Duo: truck armour x1.15, then rerun pair seeds 4 to 9. Target (game-feel): fork reached in 3 of 5 solo runs and at least one full delivery.
- **P2 Clock shape:** `RaceCap` 240 to 300; solo dock add 105 to 150; `DockUnload` 90 to 70 and `DockContestFill` 0.33 to 0.5 solo; keep `RaceStart` 180 until P1 lands (then try 150).
- **P3 Readability, views only (juicer):** bail ring, beam and edge arrow; clamp prop and bolt ring; "+1:45" and MAX pops by the clock; lobby mission name; hold cards during live stops; clamp and bail lines from the Krew.
- **D169 build order (game-feel, impact per effort):** 1 Krew radio at key events, 2 three acts with a banner, +time and a top-up, 3 Convoy Netsight layer with the 5 s drop marker, 4 shield generator (after P1 proves the armour), 5 energy cells (after a solo run is winnable), 6 hackable turrets last. Land P1 to P3 and the fixes before D169.

## Fixes shipped in this pass

Quick-fix track (views, text and dev console only; no Sim, Net, save or protocol change). EditMode: `HardlightConvoyPlaytestFixTests` 8/8 (new), `HardlightConvoyFixTests` 21/21, `HardlightOp2QuickFixTests` 6/6, `HardlightReportReceiptTests` 24/24, `HardlightSpectateTests` 16/16, `HardlightHudTests` 12/12, `HardlightHudLayoutTests` 34/34, `HardlightUiBuildTests` 91/91; `npm test` green.

1. **TRUCK IMPOUNDED** on the destroyed card and receipt when the clock wins with a mech alive (a destroyed truck keeps TRUCK LOST, a wipe keeps MECH DESTROYED) (`ReportScreen.cs`, `PlayerWords.cs`).
2. Co-op partner line after a lost raid says "truck impounded" or "mission lost", never "still in the mission".
3. Receipt titles: **DELIVERED** and **BAILED OUT · HALF PAY** (other extracts stay EXTRACTED).
4. Toasts drop below the clock, its OVERTIME line and the bail card while a Convoy clock is up (`HlHud.ToastY`); checked on screen: `art/hardlight/playtest/2026-11-22-convoy-playtest/fix-01-toast-banner.png`.
5. Down banner in a Convoy: "IF YOUR TEAM DELIVERS, YOU GO WITH IT", and it moved low on the screen, off the partner card and objective panel (`PartnerCard.BannerY`). Not yet seen rendered in a real co-op down: check on the next co-op play.
6. Dev `convoy` / `strike` in a co-op lobby now wins over the op's room spec until that raid starts (`HlGame.DevSpecPending`). Unit-tested; not yet run in a two-player lobby.
7. Dev `race SECONDS` sets the IMPOUND clock in a solo Convoy (dev-marks the raid, off in co-op); runbook line in `design/prototypes/hardlight.md`. Checked in the Editor: `race 75` → "IMPOUND clock 75 s".
