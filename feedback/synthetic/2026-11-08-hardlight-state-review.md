# Review: Hardlight Raid, state of the game (2026-11-08)

Reviewer, read cold, whole-prototype audit at `de87e10` (origin/main). Judged against `design/gdd.md`, `design/prototypes/hardlight.md` and `hardlight-tdd.md` (Known gaps, section 12), `BOARD.md` (Next for the crew, In flight, Open for kr0), Proposed rows in `decisions/gdd-decisions.md`, recent reports (`feedback/synthetic/2026-11-0[78]*`, `game-feel/2026-11-07-*`, `qa/2026-11-03-*`) and kr0's marks (`feedback/human/2026-11-0[78]*`). Every "not built" below was grepped in `unity/Assets/{Core,Hardlight}`; paths are relative to `unity/Assets/`. `npm test` passes today. Unity was not run for this review.

## Verdict

Hardlight is a solid, well-tested **combat and destruction sandbox** that is not yet a **climb**. Second-to-second play is strong: the timing ring, heat, collapse credit, the Blackout shutoff, a fast Netsight toggle, an ink look, synth audio and a reworked garage are all built. About 900 EditMode tests run, and the Sim is engine-free and hash-checked. What is thin is everything that makes level 2 feel different from level 1 and raid 10 different from raid 1. Every enemy kind arrives at level 1. Only 3 of 9 conditions and 3 of 10 contracts are built. There is no Wrecker, no Sniper pair and no Warden, and level 5 ends on the same Juggernaut-style boss as level 3. The salvage crate still hands out a part, so in normal play Supply and the third Netsight slot never unlock. Single-player difficulty was last measured on 11-03, when no rookie run extracted level 1, and the level scaling in code is not the GDD's. Co-op has the netcode, lobby and resync but not the GDD's core co-op rule, **partner down and revive**. Real two-house play has never been tested. The highest-value next work is progression and fairness for one player, then revive, then identity and looks.

## GDD rules not built or built differently

| Rule | GDD section | State in code | Size |
| --- | --- | --- | --- |
| Partner down: revive at wave end for 40 x level scrap, return at 30% armor; the dead player's camera follows the survivor | Raid rules, Partner down and revive | **Not built.** No `revive`, `respawn`, `survivor` or spectate anywhere in `Hardlight/` or `Core/`. A dead mech is `Dead = true` for the rest of the raid (`Hardlight/Sim/Raid.cs:329`) | M |
| Salvage crate unlocks Supply, then slot 3, then blueprints (GDD-D84, D85) | Garage and drop pods, Salvage crate | Built differently. The crate draws from `Parts.OfSource(PartSource.Crate)` (`Hardlight/Sim/RaidItems.cs:301`). `SalvageRules.cs` (BOARD plan) does not exist, and only `unlock supply\|slot3` in the dev console opens them | M |
| Level scaling: counts +25%, health +15%, damage +15%, scrap +10% per level | Raid rules, Levels | Different numbers: walkers +35%, walker HP +20%, drones +15%, drone HP +10%, damage +8%, scrap +20% (`Core/Profile/RulesProfile.cs:52-53`; the comments say "tuned" and "EX-2"). No decision row puts these in the GDD | S (doc) |
| Waves 3; 4+1; 4+boss; 6+2; 5+1+boss. Boss on waves 3 and 5 at every level | Raid rules, Waves; Bosses | Waves are `{3,0,0},{3,1,0},{3,0,1},{4,1,0},{4,1,1}` (`RulesProfile.cs:41`). The boss is on wave 3 only from level 3 and on wave 5 only at level 5 (`:49`); an Elite holds the slot below that. `sim.js:134` matches the GDD, not the code | S (doc) or M |
| Level threats: ticks at L2, Bulwark at L3, Wrecker at L4, Elites at L5 | Raid rules, Level threats | Every roster kind is in level 1: snipers and ticks in wave 2, a Bulwark in wave 4 (`RulesProfile.cs:48`). kr0 accepted the build order "for now" (GDD-D71), but the GDD table still says otherwise | S (doc) to M |
| Wrecker enemy | Enemies and AI | **Not built.** `EnemyKind` is `Drone, Walker, Sniper, Tick, Bulwark, Boss` (`Hardlight/Sim/Raid.cs:10`) | M |
| Boss draw per level: sniper, Sniper pair, Juggernaut, Warden; level 1 wave 3 is the sniper | Enemies, Bosses; The Warden | One boss kind, Juggernaut-style (`Hardlight/Sim/RaidBoss.cs:6`). No Sniper pair and no Warden; level 5 wave 5 is the same boss | L |
| Sector conditions (9), no two levels share one, level 1 draws only mild ones | Raid rules, Sector conditions | 3 built: `Reinforced, HeatWave, ScrapStorm` (`Core/Rules/Levels.cs:7`). With 3 conditions, 5 levels cannot all differ, so only back-to-back repeats are avoided (`:33`). Heat wave also speeds the ATB by 15%, which the GDD does not say (`RulesProfile.cs:64`) | M |
| Contracts (10), no two levels of a climb share one | Raid rules, Contracts | 3 built (`Levels.cs:6`). The other 7 are on `hold/contracts-3b`, a branch **missing from origin** (`git branch -a`), so it exists on one machine only | M |
| Drop pods: 4 types (Repair 50%, Overclock 20%, Cache 15%, Strike 15%); a Repair heals 40% | Garage and drop pods | 2 types (`Core/Rules/PodRules.cs:5`), 70/30 odds, heal **50%** (`RulesProfile.cs:56`). The comment at `Hardlight/Sim/RaidPods.cs:16` says 40% | S |
| Night condition | Sector conditions | Not built (hardlight.md gap) | M |
| Netsight Mk III effect step (30 m circle, 12 s Decoy and Ping, Supply in 1.5 s) | Netsight, Upgrades (GDD-D81 Proposed) | Costs only. `BlackoutRadius` and the timers are consts (`Hardlight/Sim/HlTune.cs:126-137`) | S |
| The map stays up 0.4 s after a cast | Netsight, Casting | Not built (juicer note 2026-11-05, unchanged) | S |
| Ability locks enforced | Netsight | Only the save checks them; the sim does not (TDD section 12) | S |
| Overtime in co-op: the host chooses | Raid rules, Overtime | Every living pilot must vote (`Raid.cs:31,607`, "kr0-pending plan 8c") | S + kr0 |
| Leaving co-op: "the room closes when the raid ends" | Leaving a co-op room | The room returns to its lobby (776d106, kr0's default). The GDD text and decision log were not updated | S (doc) |
| Callouts "SPAN DOWN", "CRUSHED xN" and multi-kill text (DOUBLE KILL to DEVASTATING) | Feel | Not found: no such strings in `Hardlight/Runtime` | S |
| Victory screen with a New climb button | Player journey | The report says "CLIMB COMPLETE" (`Hardlight/Runtime/Ui/ReportScreen.cs:54`). No separate screen | S |
| Garage shows five stat bars | Garage | Three bars built ahead of kr0's mark (GDD-D87 Proposed); the contract left the HUD under D86 (Proposed) | kr0 |

## Core loop and fun risks

- **Levels feel the same.** Every enemy kind is in level 1, and the same three contracts, three conditions and one boss repeat. The pillar "each level adds one new enemy" is not felt, and level 5 has no finale. A player sees everything the game has in two raids.
- **The Netsight hand stays at two cards.** Supply and slot 3 are reachable only through the dev console. The garage shows a "LOCKED, salvage crate" card that no crate opens. Players will read this as broken, not as "later".
- **The first raid is the cliff.** On 11-03, 0 of 6 rookie level 1 runs extracted, and a death banks nothing (`qa/2026-11-03-summary.md` items 1, 2, 6). No difficulty pass has run since the district grew to 400 x 336 m and the roster changed. The level scaling also differs from the GDD (table above).
- **The city-is-a-weapon payoff is quiet.** The collapse warning is good now (aafa406). But a crush kill gets no CRUSHED xN callout, a dropped span gets no SPAN DOWN and multi-kills get no text, so the biggest moments land without a reward beat.
- **What kr0 will see first (look).** The torso diamond is still drawn from the eye pitch, not along the line from muzzle to aim point (`Hardlight/Runtime/Feel/HlFeel.cs:331-342`, game-feel GF-1, still open). The mech hides under the HUD and the "PODS 2" band is dark (QA item 5, GF-8). The Breaker reads as one pink-mauve tone (ink v2 open). The sniper head has not been recaptured since 9296a8f.
- **The fiction is absent in play.** No Krew name, bark or radio line is in `Hardlight/Runtime`; the garage crew are anonymous figures. GDD Story and the lore premise (tear the block down on the way out) have no in-game beat. All text is still proposed.

## Single-player risks

1. Supply and slot 3 cannot be unlocked (see above), so a solo climb loses a third of the Netsight design.
2. The difficulty and scaling data are from before the big district and the current roster. Re-run the playtester (rookie, kiter, ace) before tuning anything.
3. The boss wedged 6 s or more in 10 of 18 bait drops (`qa/2026-11-03-playtester-run3.md`). The unstick rule hides it, but the boss arrives late.
4. The itch tester build is from 11-07 (`5fa96bd`). Its preflight `hash3600` pin is stale and later preflight runs quit without a report (BOARD, Next for the crew).

## Co-op risks

1. **No revive and no spectating.** A dead partner watches a wreck until the raid ends, which is the worst co-op experience the GDD meant to remove.
2. **Two real houses never played.** Relay smoke ran on one PC only, and loopback is the only proof. Float determinism across machines is unverified (TDD section 12). One build id is required.
3. **The guest path after a raid is unproven.** Report, then Continue, then the co-op garage, then Ready, then a second Setup has no guest-side PlayMode test (R2-5, GF-4). Leaving from the Dropped overlay after the room has ended still counts as a death (R2-3). The host gets two toasts.
4. The Overtime vote and the room returning to its lobby both differ from the GDD text without a decision row (table above).
5. `MaxPilots` = 2 (`Hardlight/Net/NetSession.cs:56`). The GDD's two-player scope is met; the 3 and 4 pilot skins in `hardlight.md` are unused.

## Tech and test health

- **Stale docs.** In BOARD "Next for the crew", rows 1 to 3 (Blackout, Netsight upgrades, the Structural mark) are built and verified but still read as to-do. BOARD is 471 lines (110 KB), well past the "trim at each milestone" rule. `hardlight.md` is dated Nov 6. The TDD test counts say 850; the latest run is 901 (889 passed). `level-design.md` and `city-planning.md` still describe the voxel map. TDD-D29 names the wrong folder.
- **Claims left over in In flight.** "Hardlight music and sounds" still owns `HlGame.cs` hooks, `HlMusic.cs` and `BriefingScreen.cs` and says "not yet compiled", though the project has compiled since. "Ink look v2" lists files although it is Done and released. "Hardlight phase 2" and "Hardlight lab" are stale.
- **Missing `.meta` files** for `Core/Campaign/NetsightRules.cs`, `Core/Tests/NetsightUpgradeTests.cs` and `Hardlight/Tests/HardlightNetsightUpgradeTests.cs`. Every checkout gives them new GUIDs, and kr0's Windows tree will show untracked metas.
- **Untested hot spots.** `LobbyScreen` has no test. `GarageScreen` (439 lines) has 1 test file and `HlHud` (529 lines) has 4. Only `NetPlayTests` and `NetsightPlayTests` were run in PlayMode last; the other 10 PlayMode suites have no recent result on BOARD. No CI runs Unity tests.
- **Test that hides a stall.** `NetsightPlayTests.cs:74` passes with `|| frames <= 1`, which lets one long frame through (GF-2).
- **Determinism.** Sim and Core read no clock, no Unity and no `System.Random` (grepped). Hashed Blackout `Hit` is a `List`, so iteration order is stable. The risks are cross-machine floats and the `RulesProfile` missing from the hash (TDD section 12). Neither bites until a second profile or a second machine.
- **Build.** The Hardlight build ships 6 prototype assemblies plus `Assembly-CSharp` and is 114 MB zipped (BOARD). Neither is fixed.

## Ranked next slices

| # | Title | Why now | Size | Crew route | Depends on |
| --- | --- | --- | --- | --- | --- |
| 1 | Salvage crate unlocks Supply and slot 3 (D84 order, crate payload replaced) | The Netsight hand is stuck at 2 in real play. The plan is already on BOARD | M | Full: architect (refresh plan), implementer, juicer, reviewer, verifier; exploit-hunter (crate farming) | GDD-D84, D85 accepted. Crate scrap value and Uplink weight wait on GDD-D81; build the unlock without Uplink |
| 2 | Single-player difficulty and first-raid pass: fresh playtester run, wave 1 prompt, scaling decision | kr0: single player first. The last data is from before the big district | M | Playtester, then architect (decision row), implementer, juicer, reviewer, verifier; game-feel gate | kr0: GDD scaling and waves, or the tuned values (new GDD row) |
| 3 | Co-op partner down: revive at wave end, the dead player's camera follows the survivor | Core co-op rule, not built | M | Full; exploit-hunter (revive price, wallet) | kr0: Overtime host-choice vs vote (new row) |
| 4 | Co-op proof: two-house Relay session, guest-side PlayMode for Continue to the co-op garage, R2-3, R2-5 double toast, re-record `hash3600`, fresh itch build | Co-op is a must and has never been played across two houses | S to M | Small fix: implementer, reviewer, verifier on kr0's PC | kr0's time for a two-PC session |
| 5 | Collapse and kill payoff: SPAN DOWN, CRUSHED xN, multi-kill text | The biggest moments have no reward beat; GDD Feel already defines them | S | Juicer-led: implementer (any missing event), juicer, reviewer, verifier; game-feel | none |
| 6 | Look and readability pass: torso diamond along muzzle to aim, mech under the HUD, PODS band, Breaker two-tone, sniper head recapture | kr0 wants better looks; all are known and view-only | S to M | Tech-artist and juicer, reviewer, verifier; playtester screenshot pass | kr0 marks on the Breaker tone |
| 7 | Level identity: level threats per the GDD table, the level 1 wave 3 sniper boss, the Wrecker | Makes each level new; the Wrecker is a whole enemy missing | L | Full; exploit-hunter; game-feel | kr0: does the GDD level-threat table stand (GDD-D71 "for now")? |
| 8 | Contracts 3b and two more conditions (Night first, then Brittle city or Pod rain) | Variety per climb. Push `hold/contracts-3b` to origin **now** so it is not lost | M | Full; exploit-hunter (contract farms) | kr0: "keep it simple" still holds? |
| 9 | The Warden finale (one entity with hit zones, TDD-D14) plus the Sniper pair | Level 5 has no climax | L | Full; tech-artist for the model; game-feel | Slice 7; art spec for the Warden |
| 10 | Netsight Mk III effect step, 0.4 s map hold, sim-enforced locks | Small, already designed | S | Small fix: implementer, reviewer, verifier | GDD-D81 accepted |
| 11 | Pods to the GDD: Scrap cache and Strike beacon pods, 40% heal, odds 50/20/15/15 | Fixes a rule mismatch and adds a race reason | S to M | Small fix plus juicer | kr0: keep the 50% heal (tuned) or follow the GDD |
| 12 | Hygiene: trim BOARD, release stale claims, refresh `hardlight.md` and the TDD counts, commit the 3 missing `.meta` files, strip prototype assemblies from builds, sync the GDD co-op room text | Keeps the next threads from tripping on stale state | S | Architect (docs), implementer, verifier | none |
