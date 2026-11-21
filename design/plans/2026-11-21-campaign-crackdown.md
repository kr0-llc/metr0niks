# Campaign Crackdown: one meter for the whole campaign

Proposal, 2026-11-21. Decision row: [GDD-D154](../../decisions/gdd-decisions.md), **Accepted by kr0 2026-11-21** with these answers, which override the recommendations below: tiers every 1,250 (300, 1,550, 2,800, 4,050, 5,300); a death keeps the points; **Stolen plans** (the new name) add +1,250 (one whole tier; kr0 changed it from +2,500 on a follow-up card) with a trade-off warning before the pilot confirms; **Expunge records** (the new name for Wipe the file) takes 1,000 off. Source: kr0's Review Desk answer to `q-plans-heat`: "The crackdown meter is for the whole campaign actually fix that. It's like risk of rain 2."

## What changes

Today ([GDD-D137](../../decisions/gdd-decisions.md), [GDD-D152](../../decisions/gdd-decisions.md)) the Crackdown meter starts at 0 in every mission and climbs to tier 5 (750 points) inside it. Risk of Rain 2's difficulty clock is the model kr0 named: one clock for the whole run, it only goes up, and every minute you linger makes the rest of the run harder. Crackdown becomes that clock.

## The proposal (recommended answers in bold, open calls on the Review Desk)

1. **One meter a campaign.** NEW CAMPAIGN starts it at 0. It carries across every mission, op, Sweep, quit and resume, and travels in the save code. It never falls, except through Wipe the file (6). Like vows, it is never carried into a new campaign.
2. **It rises only inside missions, by today's rules.** One point a second of mission time, two a second once wave 4 is clear, and the same noise (kills 1 to 6, chunks 1, spans 15, guard sites 10, boards 2). Time at an Unknown stop, in the garage, on the city map or paused does not count.
3. **Tiers on a campaign scale** (open call `q-crack-pace`). The patrol table per tier stays as it is (patrol every 40 s down to 12 s, Elites from tier 4), and so does the cap of 2 patrol units alive before the Uplink lights. Only the thresholds move:

   | Tier | Today (one mission) | **Proposed (campaign)** | Harsher option |
   | --- | --- | --- | --- |
   | 1 | 150 | **300** | 300 |
   | 2 | 300 | **2,800** | 1,550 |
   | 3 | 450 | **5,300** | 2,800 |
   | 4 | 600 | **7,800** | 4,050 |
   | 5 | 750 | **10,300** | 5,300 |

   Estimate (not measured): a 6 to 9 minute mission adds about 600 points (time plus noise), a 15 to 20 minute Convoy about 1,300. A team on pace meets tier 1 late in First Light, tier 2 in op 2, tier 3 in op 3, tier 4 in op 4 and tier 5 in op 5 or 6. A team that farms past wave 4, replays Sweeps or dies a lot gets there sooner, which is the point. The harsher option reaches tier 5 around op 3. Alerts still set how strong each enemy is; Crackdown sets how often the State sends more.
4. **A death keeps the points** (open call `q-crack-death`). Time spent is spent: a lost mission's points stay on the meter, and a quit keeps them too, so quitting never dodges the clock. The option is to roll the meter back to the last Unknown stop with the op. Risk: a death spiral (die, meter up, die again). Wipe the file is the relief valve, and this should be checked by play.
5. **Taking Plans adds 1,000 points at once, for good** (open call `q-crack-plans`). That is about a mission and a half of time. FLAGGED, "the next solo mission starts at tier 2" and "until a solo extract" all go: the cost is on the meter, where the player sees it, for the rest of the campaign. A pilot who buys all eight Plans types carries 8,000 extra points, about three tiers. Options: 500, or 2,500 (a whole tier step).
6. **Wipe the file takes 1,000 points off the meter** (open call `q-crack-wipe`), never below 0, at its current price. It is the only way the meter falls, and it cancels one Plans exactly (a visit sells one deal, so the same stop cannot sell both). The option is to keep today's effect: the next mission's clock runs at half speed, worth roughly 300 points. A Sweep of op 2 adds about 2,600 points for at most one Defector, so Wipe can never be farmed into a net drop.
7. **Co-op:** a room plays at the host's meter, as the host's vows will apply ([GDD-D144](../../decisions/gdd-decisions.md), Planned), shown to every pilot on the drop splash. Every pilot adds the mission's points to their own meter. The Defector's deals stay solo only.
8. **The climb** (a co-op host with no op) keeps one meter a climb, set to 0 when the climb starts over at alert 1.
9. **Seeing it:** the HUD meter shows the campaign's tier and a bar to the next one; the mission report shows "+N Crackdown"; the garage and the city map show the meter, so the cost of time reads before a drop. Dao's "Crackdown rising" comms fire on a tier change, as now.

## Why this shape

- It keeps [GDD-D137](../../decisions/gdd-decisions.md)'s intent (pressure to leave after wave 4) and makes it bite harder: farming now costs the whole campaign, not just this mission.
- It changes thresholds and where the number lives, not the patrol rules, so the build is small and the tuning knobs are the ones that exist (`HlTune.Crack*`).
- Plans and Wipe become two sides of one number instead of two special timers.

## Build notes (for the slice, after kr0 answers)

Full crew: it touches `Sim/`, the save format and co-op. Do not start until the weak-point test run on kr0-linux reports.

- `CampaignSave.Crackdown` (int), carried by `CampaignCode`; save version and code version bump, no migration ([no backcompat](../../CLAUDE.md)).
- The raid starts at the campaign's points: `RulesProfile.CrackStart` already sets `CrackdownPts` in the `Raid` constructor, so it becomes the general start value; the raid's end (extract, death, quit) writes the meter back. The tier thresholds move to the new `HlTune.Crack*` values.
- Plans: `Campaign.TakePlans` adds the points; `OpProgress.Heat`, `HeatFlag` and the FLAGGED tag go. Wipe: subtracts instead of `CrackTimeEvery`.
- Co-op: `RaidSetup` carries the host's start points (protocol bump). Goldens and replays that start above 0 move: re-record.
- Tests: the meter survives extract, death, quit, resume and the code; a new campaign is 0; Plans adds and Wipe subtracts, never below 0; stop and garage time add nothing; a co-op room starts at the host's points and every pilot banks the mission's points.
- Verifier: one tuning run of op 1 and op 2 at pace to check the points-per-mission estimate before the thresholds are final.
