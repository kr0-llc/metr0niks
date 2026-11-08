# Hardlight: state and next steps (2026-11-08)

kr0 asked: "review the current game and suggest next steps". Main at de87e10. Two separate crew reads:

- Reviewer, whole game against the GDD, spec and lore: [feedback/synthetic/2026-11-08-hardlight-state-review.md](../feedback/synthetic/2026-11-08-hardlight-state-review.md) (code read, no Unity).
- Playtester, single player in a dev build on kr0's PC (kiter and ace bots on seeds 4 to 9 at levels 1, 3 and 5, then a hands-on run with 20 screenshots): [feedback/synthetic/qa/2026-11-08-playtester.md](../feedback/synthetic/qa/2026-11-08-playtester.md), captures in `art/hardlight/playtest/2026-11-08/`. Not covered: two-player, sound, Netsight mouse cursor.

## Where it stands

The full loop works: title, garage, briefing, raid, Netsight cast, pause, extract or Overtime, report. Playtester verdict: **GO for an itch prototype build, no blockers.** Level 1 is about right; levels 3 and 5 are hard (the ace bot extracts 1 of 6). Moving alone does not beat the game, and 89 to 100% of damage taken was telegraphed, so a human who reads tells should do better than the bots.

It does not play as a climb yet. Every enemy kind shows up at level 1, the per-level growth numbers in code differ from the GDD, there is one boss and no Warden, and only 3 of 10 contracts and 3 of 9 conditions are built. The salvage crate still drops a part, so Supply and the third Netsight card never unlock in normal play. Co-op has no partner revive (the GDD's main co-op rule): a dead pilot watches a wreck until the raid ends.

## Proposed order (kr0 marks on the Review Desk, `q-next-hardlight-2026-11-08`)

| # | Slice | Why now | Size | Crew route | Needs |
| --- | --- | --- | --- | --- | --- |
| 1 | **Fix pass before the next itch build**: HUD footer shows the fitted parts (says MINIGUN, SHIFT DASH whatever is fitted); snipers fire on their own timing (two shots land on one tick, 52 damage); drone orbs back to State red (they read crew pink); Netsight map hides the street HUD; HUD overlaps (contract strip over WAVE, pods over the boss bar, "REPAIRPAIR"); pause contract text clipped; solo garage note says "Both pilots"; title logo 0; commit the three missing `.meta` files | Cheapest big win; every tester hits these in the first minute | S | small fix: implementer, reviewer, verifier | nothing |
| 2 | **Readable threats**: walker ram wind-up (254 of 428 damage and every level 1 death), sniper tells, torso diamond under decks; re-run the ace bot at level 1 | Deaths should feel fair; this is the fun gate | S to M | juicer and tech-artist, reviewer, verifier, playtester re-run | nothing |
| 3 | **First raid and garage clarity**: show weapon range on the card (the shotgun does 0 at 40 m and is a trap first buy), explain the Bandwidth discount, a gentler wave 1 opener at level 1 | Single player first; the first five minutes decide it | S | architect, implementer, juicer, reviewer, verifier | nothing |
| 4 | **Salvage crate unlocks Supply, then slot 3** (GDD-D84 order), Uplink antenna | Without it two of the GDD's progression rules never happen | M | full crew plus exploit-hunter | GDD-D81 values |
| 5 | **Co-op revive and spectate** (partner returns at a wave clear for a scrap price, 30% armour; dead pilot follows the survivor) | Co-op is a must; this is its main rule and it is missing | M | full crew | none (GDD rule exists) |
| 6 | **Co-op proof**: two-player loopback check, a real two-house Relay session, guest PlayMode tests, fresh itch build | Single player first, then double-check co-op (kr0's rule) | S to M | verifier-led | kr0's time on two PCs; ok before an itch push |
| 7 | **The climb**: per-level enemy unlocks from the GDD, level growth numbers settled, the Wrecker, more contracts (push `hold/contracts-3b` to origin, it lives on one machine) and the Night condition | Makes level 3 feel different from level 1 | L | architect first | `q-hardlight-level-scaling` |
| 8 | **The Warden finale and the Sniper pair** | The climb's ending; the GDD's level 5 | L | art-director spec, then full crew | slice 7 |
| 9 | **Board hygiene**: trim BOARD (its "Next for the crew" lists Blackout and Netsight upgrades as to-do though they are built), release stale claims, refresh `hardlight.md` known gaps | Agents plan from the board | S | none (doc tidy) | nothing |

Other parked work is unchanged: multiplayer dev console and middle-click marker (controls thread), Metro Lab slum district decision, and the Review Desk marks on GDD-D86/D87, kit cuts and sounds.

## Decisions kr0 owns

- **Order** (`q-next-hardlight-2026-11-08`): recommended 1, 2, 3 then 4 and 5.
- **Level growth** (`q-hardlight-level-scaling`): code grows walkers +35%, walker HP +20%, drones +15%, drone HP +10%, damage +8%, scrap +20% per level (`RulesProfile.cs:52-53`); the GDD says counts +25%, health +15%, damage +15%, scrap +10%. There is no decision row for the difference, and the reference sim follows the GDD.
- **Repair pod heal** (`q-hardlight-repair-pod`): code heals 50%, GDD says 40%.

## Round 2 (kr0, 2026-11-08: art gaps, helipad extraction, pressure, onboarding)

- **Art pipeline audit:** [art/audits/2026-11-08-art-gap-audit.md](../art/audits/2026-11-08-art-gap-audit.md). Every named unit has a canon sheet, but only 3 of 9 built enemy kinds have a mesh (walker, drone, Elite as the walker); the sniper, tick, Bulwark and the wave-3 boss are primitives, and the boss has no sheet or lore id. No skeletons or clips anywhere: every animation is C# on transforms, so the missing tells (walker ram wind-up, sniper lock, Bulwark bash) are code work, not credits. Garage NPCs are blocks; the other crew frames do not exist in game. Walker, drone and Breaker are documented part by part and kept. Questions `q-art-crew-frames`, `q-art-boss-sheet`, `q-art-garage-npcs`, `q-art-enemy-meshes`.
- **Helipad extraction:** GDD-D89 (Proposed) in `decisions/gdd-decisions.md`; plan on `BOARD.md` "Extraction at the helipad". The generator already draws the H pad with its posts on the far podium corner and a Route to it (`Gen/RaidGen.cs:280-294`); nothing in the sim reads it, so the work is Sim and HUD. Game-feel audit (`feedback/synthetic/game-feel/2026-11-08-map-pressure-onboarding.md`, verdict concerns): the centre wins because every system resolves toward the mechs; the pad works if the run is never dead air (trickle ahead on the route, beacon, breadcrumb scrap, hold on first step).
- **Pressure and challenge mechanics:** `design/proposals.md` section 3 (on the desk as Questions): the wave is where you aren't, Overwatch sweep, pods and crate land ahead, hack the uplink to open the boss wave, the deck comes down at wave 3, the boss arrives from the pad, standing still kills the combo; and the cooked shot, Tandem, Trace.
- **Onboarding:** GDD-D90 (Proposed): level 1 wave 1 is 2 drones 6 s apart, the first in front within 40 m. Fixes needing no rule (plan "First raid onboarding" on `BOARD.md`): HUD footer from the loadout and "NO DASH · SIEGE TREADS" on a refused Shift, six staged tip cards taught by the level, range chip on weapon cards ("30 m, weak vs drones"), "Mk II" beside "40 > 34", briefing line "Clear five waves, then get to the pad". No tutorial screen.

## Superseded (2026-11-08, after kr0's marks)

This doc is the morning's record. kr0 rejected the helipad (GDD-D89) for "extraction after the boss" (GDD-D94, a State freight lift), adopted five of the ten calls (GDD-D95 to D99) and chose "1-2-3 polish first, then crate and revive". The plan in force is [design/plans/2026-11-08-hardlight-plan.md](../design/plans/2026-11-08-hardlight-plan.md).
