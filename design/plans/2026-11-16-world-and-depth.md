# Metr0niks: world and depth pass

Nov 16, 2026 · @kr0 · Status: **proposal**, superseded in its details by the [campaign spec](2026-11-16-campaign-spec.md) after kr0's 2026-11-16 notes (Breaker and Longshot first, each frame its own items, "garage" and "uplink node" everywhere). Written by Claude with the gdd-designer skill from kr0's ask: "Right now it is a single level we play over and over again. The garage is something you return to at the end of the raid. We want to make the world larger, more in depth character loadouts, easier loadout tree and upgrades, what comes after the first Hardlight level that essentially onboards new users to controls and gameplay." Rules today: [GDD](../gdd.md). Content already designed and waiting: [backlog](../backlog.md). Five calls for kr0 are at the end and on the Review Desk.

## 1. Critique: why it feels like one level played over and over

| # | Finding | Why it hurts fun or depth |
| --- | --- | --- |
| C1 | **Every raid is the same district.** The generator runs on one fixed district; the seed changes spawns, pods and the contract, never the streets. Levels 1 to 5 differ only by numbers (+35% walkers, +20% health). | No sense of place or travel. Learning the map is done after two raids, so the climb is five replays with harder numbers. |
| C2 | **Every raid has the same shape.** Four waves, walk to the uplink, Juggernaut, hold the zone. | The only decisions are build and route-in-fight. Nothing to plan between raids except shopping. |
| C3 | **A death resets the climb to level 1, and level 1 is the onboarding level.** | Veterans replay the tutorial after every death; new players never get far from it. Death is the most common way a run ends, so level 1 is most of the game's playtime. |
| C4 | **The garage is a menu between raids.** No Krew, no story, no choice made away from the shop. Nothing in a raid changes your build. | The garage, Dao, Dz33 and Spooky J exist in the lore and nowhere in play. Builds are decided once and never adapted. |
| C5 | **Loadouts are wide but shallow.** 6 slots and 5 stats, 22 parts that are mostly stat swaps, every part for sale from level 1. Upgrades are +10% damage per Mk on 9 weapons plus 4 Netsight abilities plus repairs: 13 upgrade tracks and a wear tax. | Many small numeric choices, few that change how you play. No build identity ("I play a Breaker"). A new player can't read the tree; a veteran solves it. |
| C6 | **Progress has no shape.** Banked scrap and owned parts are the only persistence. Every part is buyable at once, so there is no next unlock to chase. | Nothing pulls a player into "one more raid" beyond a bigger number. |
| C7 | **Netsight is strong but separate.** It upgrades on its own track, in its own currency of Bandwidth, with no tie to the build. | A fourth layer of choices that doesn't interact with the mech. |

What is already good and must stay: the timing-ring heavy hit, collapses, Netsight Blackout and Trace, the uplink climax with day turning to night, scrap that only counts if you get out, co-op Tandem and revives.

## 2. The proposal in one paragraph

Turn the climb into a **campaign across the city**. After a one-time prologue raid ("First Light", today's level 1), the Krew's **garage** opens as the hub and the **city map** opens: districts of Metr0niks, each with its own streets, enemies and a signature rule, each crowned by an **uplink node** the Krew can take. A run is an **op**: two to four raids in one district, chosen on a small route map, with a **safehouse** between raids where you can refit. Taking a district's uplink node is permanent: the node goes Krew, the map turns pink and cyan, and the State's **alert** rises across the city. Builds start from a **frame** (Breaker, Runner, Longshot, Tender), each with a signature move and a short upgrade tree, plus four part slots instead of six. Death ends the op, not the campaign.

## 3. A larger world: the city map

**Rules (proposed)**

- The city map shows five districts in the order the Krew pushes in: Undercity → Night Bazaar → Foundry Belt → The Stacks → Glass Quarter, with the Ministry Core as the finale. The names reuse `place.night-bazaar`, the city-planning zones and the Undercity band; all proposed until kr0 names them (lore-writer).
- **Each district is its own place.** It has a generator profile (street grid, building kinds, deck or no deck, height), a landmark, a hazard prop from the backlog, an enemy mix and one **signature rule**. Each raid inside it draws a new layout from the district's profile, so streets change raid to raid, but a district always reads as itself.
- **Each district holds one uplink node.** Its op ends in the uplink raid we have today (activate, Juggernaut or the district's boss, hold the zone). Winning it liberates the uplink node for good.
- **State alert** (1 to 5) replaces the level number. It rises by one with each uplink node taken, and sets enemy counts and health exactly as the level scale does today. New enemy types arrive with the district, not with a number.

| District | Plays like | Signature rule | New enemy | Hazard prop | Boss at the uplink node |
| --- | --- | --- | --- | --- | --- |
| Undercity | Tight streets under the transit deck | Spans everywhere: collapses are cheap | (the starter roster) | Deck spans | Juggernaut |
| Night Bazaar | Crowded market, signs, roofs close together | Pods spawn more often; enemies steal them faster | Tick drone packs as standard | Container stacks | Sniper pair |
| Foundry Belt | Furnace canyons, vertical | Heat drains slower everywhere | Wrecker | Slag vats | Juggernaut, enraged from the start |
| The Stacks | Megablock towers, long sightlines | Rooftop snipers on every block | Bulwark squads | Water towers | Sniper boss |
| Glass Quarter | Megacorp towers, open plazas | Megacorp security: drones fire in pairs | Elite riot drones | Billboards | The Warden |
| Ministry Core (finale) | The State's centre | Every rule above, at alert 5 | All | All | Warden, then the Juggernaut |

**Content counts:** 5 districts + finale, 5 generator profiles, 4 hazard props (all in the backlog), 3 bosses (1 built, 2 in the backlog). Metro Lab and `design/city-planning.md` already hold the district and network rules this needs.

## 4. What comes after the first level

**First Light (the prologue).** Today's level 1, played once, solo or co-op: the Undercity, the starter mech, two drones that hold fire, then the full loop with the nudges we have. It ends with a weaker Juggernaut (its level-1 ease) and the first extraction. Then:

1. **Cutscene beat (stills and comms, no new tech):** Dz33 patches the node; the uplink node on the skyline flips to Krew colours; Dao brings you to the garage.
2. **The garage opens** with the cast: Spooky J (frames, parts and the tree), Dz33 (Netsight), Dao Mandela (the city map, ops, the market).
3. **You pick your first frame** (Breaker or Runner; Longshot and Tender unlock with the first two uplink nodes).
4. **The city map opens** on the Undercity's first op.

First Light can be replayed from the map, but nothing ever sends you back to it. A death in a later op returns you to the garage, never to the prologue.

**The first hour, as a player sees it:** First Light (12 min) → garage and frame pick (3 min) → Undercity op, three raids with a safehouse between (30 min) → the Undercity uplink node falls, alert 2, the Night Bazaar opens, Longshot unlocks.

## 5. Runs: ops, a route map and the safehouse

- **An op** is two to four raids in one district, chosen on a small branching route map before you drop: each node is a raid type or a stop. The op's last node is always the uplink node raid.
- **Raid types** (so raids stop having one shape; each reuses the current sim):
  - **Uplink takeover**: today's raid; always the op's final node.
  - **Strike**: three waves, then extract at a pickup point. No boss. Short.
  - **Convoy**: a State scrap truck crosses the district; stop it before it leaves and its cargo pays out (from proposals.md).
  - **Demolition**: bring down a marked State tower before the timer ends; waves keep coming.
  - **Hold**: defend a liberated uplink node against a counterattack (from alert 3).
- **Stops between raids:** **Safehouse** (refit from your stash, repair, swap the Netsight hand), **Bazaar stall** (buy one of three random parts or mods at a discount), **Salvage yard** (a free crate, at the cost of +1 alert for this op).
- **Scrap only counts if you get out**, unchanged: each raid's scrap banks on extract. **A death ends the op**: you lose that raid's scrap and the op's progress; the district stays as it was; you're back at the garage with everything you own. This replaces "the climb goes back to level 1".
- **Endgame** after the Ministry Core: the State retakes uplink nodes at random (Hold raids), and **Heat levels** (proposals.md, option G) give a harder replay for a scrap multiplier and records.

## 6. The garage leaves the menu

- **The garage is a place**, still one bay and one mech (kr0's "keep it simple"), with three stations round it: Spooky J, Dz33 and Dao. Each station is one screen; walking between them is a camera cut, not a level.
- **The safehouse is the field garage:** at every stop on the op's route you can refit from your **stash** (the parts you own), repair and swap your Netsight hand. Parts can't be bought there, only fitted.
- **In-raid finds:** the salvage crate gives a part or a mod you don't own, kept if you extract. With ops, a crate can come in every op (not once per climb), so builds change during a run.
- **Optional, later:** a **Krew drop** call-in during the approach: one pod that swaps a single slot from your stash, as an answer to a district's boss.

## 7. Deeper, simpler loadouts

**Frames give identity; four slots give choices; one small tree per frame replaces 13 upgrade tracks.**

**Frames** (the lore already has the names; all placeholders until kr0 names them):

| Frame | Fantasy | Base | Signature move (frame ability, on Q's neighbour key) | Co-op role |
| --- | --- | --- | --- | --- |
| Breaker | The brawler | Armour high, speed low | Shoulder charge that knocks enemies into walls and pillars | Holds the Juggernaut's attention |
| Runner | The skirmisher | Speed high, armour low | Two dash charges; a Perfect refunds one | Grabs pods, kites the trickle |
| Longshot | The marksman | Heat cool, armour mid | Brace: a planted stance where light guns pierce armour | Clears snipers, hits the core window |
| Tender | The support | Balanced, more Bandwidth | Repair beam on a partner (or self-repair solo); a fourth hand slot | Keeps the zone charging |

**Four slots instead of six:** Light arm, Heavy arm, Shoulder and **Core** (Core merges the old Core and Reactor). Legs come from the frame (Runner has jets and dash, Breaker has treads-like stability). Most current parts survive: guns and heavies unchanged; shoulders unchanged; the reactors become cores.

**Three stats on screen:** Armour, Speed, Heat (the garage already shows only these). Power is folded into each weapon's damage, weight into Speed. The formulas stay inside the game, not in front of the player.

**One tree per frame, picked as you go:** six nodes in three tiers, two choices per tier, you take one per tier. Each node changes a verb, not a number. Example, Breaker:

| Tier | Choice A | Choice B |
| --- | --- | --- |
| 1 | Charge breaks a Bulwark's shield | Charge pulls scrap cubes in its wake |
| 2 | A Perfect pile-bunker kill refunds half the ATB | A collapse you cause heals 10 armour |
| 3 | Charge into the Juggernaut's shield drops its block | Charge chains into a second charge within 1 s |

Tiers unlock with uplink nodes taken (tier 1 at the start, tier 2 after the first uplink node, tier 3 after the third). Respec is free at the garage.

**Weapon upgrades become mods.** Drop the +10% Mk II and III. Each weapon has two **mods** (from proposals.md, option C), bought once with scrap, one fitted at a time, each a sidegrade that changes how it plays (for example a minigun mod that spins up slower but ignores armour). Netsight keeps its four abilities, and their Mk upgrades move into Dz33's station as a third short track, or into the Tender's tree. **Wear and repair** go away, or stay only as a cost of dying in an op (open call).

**Result:** a player reads the build as "Breaker, charge-into-shield, pile-bunker with the quake mod, mortar". That's four choices that matter, against today's thirteen tracks of +10%.

## 8. Pillars, checked

| Pillar | Effect of this proposal |
| --- | --- |
| Every part is a tradeoff | Kept, and sharper: frames and mods trade verbs, not numbers |
| The city is a weapon | Stronger: each district has its own collapse targets and hazard prop |
| Drive in real time, hit on the beat | Unchanged |
| Scrap only counts if you get out | Unchanged per raid |
| Lose the run, keep the garage | **Changed:** you lose the op, not the campaign. uplink nodes taken stay taken. This is kr0's call (Call 2) |
| Better with a partner | Stronger: frames give co-op roles |

## 9. Build order (smallest playable slices first)

1. **First Light and the garage shell:** the prologue flag, the end beat, a hub screen with three stations, saving to disk (today the climb lives in a resume code; a campaign needs a save file).
2. **District profiles for two districts** (Undercity, Night Bazaar) and the city map with uplink node persistence and alert. Reuse Metro Lab's generator work.
3. **Ops and the route map** with Strike and the uplink raid, and the safehouse refit.
4. **Frames (Breaker and Runner first) and four slots;** port parts; mods for the starter weapons.
5. **Trees and the other two frames.**
6. **More raid types, the rest of the districts, the backlog bosses (sniper pair, Warden) and props.**

**Risks:** generator profiles per district are the biggest cost (art and city planning); co-op campaigns need a rule for whose map advances; save-to-disk is a new system; cutting slots and Mk upgrades re-tunes the economy (sweep); trees need content for four frames. Each slice is playable on its own.

## 10. Calls for kr0

1. **City map and districts** in place of the five-level climb on one district? (Recommended: yes, starting with two districts.)
2. **Death ends the op, not the campaign;** uplink nodes taken stay taken? (Recommended: yes. It changes the pillar "Lose the run, keep the garage" to "lose the op, keep the city".)
3. **Frames** (Breaker, Runner, Longshot, Tender) with a signature move and a co-op role? (Recommended: yes, two frames first.)
4. **Simpler loadout:** four slots, three stats, one six-node tree per frame, weapon mods instead of +10% Mk upgrades, and drop wear and repair? (Recommended: yes.)
5. **First Light** as a one-time prologue that opens the garage and the city map? (Recommended: yes; it's the cheapest slice and fixes "veterans replay the tutorial".)

Not decided here, for later: district names, cutscene format, whether co-op shares one campaign or each pilot's own, the Ministry Core finale's shape.
