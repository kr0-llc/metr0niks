# Metr0niks campaign spec

Nov 16, 2026 · @kr0 · Updated to kr0's 2026-11-16 notes: the core slot stays and each frame's heavy arm plays its own way, start with the Breaker and unlock other frames, choose frames in the garage as in Risk of Rain 2, a much simpler kit per frame, nothing defined by one boss, "garage" and "uplink node" everywhere. Status: **proposed**, design and doc stage only, nothing built. It follows the [world and depth proposal](2026-11-16-world-and-depth.md) on Claude's recommended answers to its five calls (kr0, 2026-11-16: "Continue"; the calls are still open on the Review Desk). It is written as rules, ready to fold into the [GDD](../gdd.md) once kr0 accepts the decision rows GDD-D123 to D127. Clickable loadout mockup: ASSET-064, https://claude.ai/artifact/BVsWehHaFhTnjQB9xuMuhv. Campaign map, ops and raid-type schematics: ASSET-066, https://claude.ai/artifact/4WVN2D9acfFzmqcw496ucZ; the whole-city holo map: https://claude.ai/artifact/Jh6hYSrzT4uGKgAq8roErS. Every name is a placeholder until kr0 or the lore-writer names it; every number is a tuning start.

What stays exactly as the GDD says: the raid's combat, the timing ring, heat, Netsight, enemies, the Juggernaut, destruction, pods and the extraction (activate, charge alongside the boss, extract).

## 1. The campaign at a glance

| Layer | Length | What you decide | What carries over |
| --- | --- | --- | --- |
| **Raid** | 6 to 10 min; a Convoy 15 to 20 ([GDD-D132](../../decisions/gdd-decisions.md), accepted 2026-11-17) | Fight, route, Netsight, when to extract | Scrap banks on extract |
| **Op** | One fixed route per district: 1 to 4 raids and up to 2 rest stops, 10 to 45 min | Which district next; refits in the garage before an op | Armour carries between raids; a death resumes at the last rest stop |
| **Campaign** | 6 ops, 6 uplink nodes, about 3 hours (more with Sweeps) | Which district next, frame, tree, parts and mods | Uplink nodes, frames, parts, mods, tree picks, bank |

Loop: **op 1 (First Light)** → garage and the city map open → pick an unlocked district's op → its fixed route of raids and rest stops, ending in the uplink raid → back to the garage with the district's uplink node (or after a death, resuming at the last rest stop) → the next districts unlock → …

## 2. First Light (op 1)

- **What it is:** **op 1**, the Undercity's fixed op, and nothing more: the uplink raid as it plays today, at alert 1, with a starter mech (no frame yet, no tree), the training nudges, wave 1's drones holding fire, the Juggernaut at its level-1 ease (450 health), Blackout and Decoy in the hand. kr0 answered No to a special one-time prologue, so it has no special rules (no softening after deaths, replayable like any op as a Sweep).
- **When:** a new save starts in op 1. Completing it takes the Undercity's uplink node and **opens the garage and the city map**.
- **Ending beat (stills and comms, no new tech):** the zone charges, the node's lights flip from State red to Krew pink and cyan, Dz33: "We're in." Cut to the garage.
- **It teaches, in order:** move and dash, light gun, heavy and the ring, collapses (a pillar right on the approach), Trace, a pod race, Netsight Blackout, the terminal hold, the zone. The nudges already cover this.
- **Unlocked districts stay unlocked** (kr0, 2026-11-16): once a district is open it never relocks, whatever happens afterwards.

## 3. The garage (the hub)

One bay and one mech, as kr0 asked, with three stations around it. Each station is one screen; moving between them is a camera cut.

| Station | Who | What you do there |
| --- | --- | --- |
| The bench | Spooky J | Choose your frame; pick each slot's starter or alternative; buy alternatives and Mk upgrades; pick mods at Mk III; set tree picks (free respec) |
| The rig | Dz33 | Set the Netsight hand; upgrade abilities (Mk II and III, cost only, as today); hear the next district's briefing |
| The counter | Dao Mandela | **The city map**, a **top-down** holographic overview of the whole city in the Netsight look (kr0, 2026-11-16: "a map of the entire city with holo overview", "do top down view of the map"; a tilt toggle gives the angled view): the six districts stand in their places, the rest of the city is dark, a State uplink tower is a blinking red spire until you take it and then a pink beam whose signal spreads; select a district to see its route, alert and boss and start it; records. Mockup ASSET-066 r4 |

- **A place, not a menu:** the bay shows your mech wearing its frame, parts and mods; a **test lane** beside the bench lets you fire anything you fit at dummies (and a cardboard riot shield) before you buy; each uplink node taken hangs on the wall as a trophy and the city map on Dao's counter shows the Krew's colours spreading; the cast's lines react to the last op (a death, an uplink node, a new frame).
- **First visit after First Light, revealed in stages:** you have the Breaker with its starter kit; the frame screen shows Longshot locked with its challenge; slot alternatives and Mk upgrades are open; the tree and mods appear after op 2. Dz33's rig is open from the start. Dao's counter shows the city map: op 1 done, ops 2 and 3 unlocked.
- **Between ops** the shop is where the climb's old garage rules live (buy, fit, upgrade); it is never inside an op.

## 4. The city map and the ops

kr0, 2026-11-16: "districts should have predetermined ops. district 1 is the uplink raid as is. etc. count first light as op 1. after op 1 is complete, the city map is unlocked and players can select the next unlocked district. completing the op for that district unlocks the next ones."

- **Each district has one fixed op**: a set order of raids and rest stops that always ends in the district's uplink raid. There is no random op map. **First Light is op 1**, the Undercity's op, and it is just the uplink raid as it plays today.
- **The city map opens after op 1.** From then on the garage's map shows every district as completed, unlocked or locked. You select any unlocked district's op. Completing an op **takes that district's uplink node** and unlocks the next districts.
- **Unlock order:** Undercity (op 1) → Foundry Belt (op 2) and Night Bazaar (op 3), either order → The Stacks (needs both) → Glass Quarter → Ministry Core (the finale). Six uplink nodes in all.
- **Alert** is the op's fixed difficulty, 1 to 5. It sets enemy counts, health, damage and scrap exactly as the GDD's level scale does today (alert 1 = level 1, alert 5 = level 5).
- **Sweeps stay minimal for now** (kr0, 2026-11-16): a completed district's op can be replayed as it is, at its own alert, for 60% scrap and no crate. No alert choice, no random conditions.
- **District profile** (each district is its own place): the generator's street grid, building kinds, deck or not, a landmark, its hazard prop, its enemy mix, a signature rule, its boss. Each raid draws a new layout from the profile.

| Op | District | Alert | Fixed route (raid or rest stop, in order) | Unlocks | Signature rule | Boss at the uplink node |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Undercity | 1 | Uplink raid (First Light, as today) | Ops 2 and 3, the garage and the city map | Deck spans everywhere; collapses are cheap | Juggernaut |
| 2 | Foundry Belt | 2 | Convoy → Safehouse → Strike → Safehouse → Uplink raid | Op 4 (with op 3) | Heat drains 30% slower; slag vats | A sniper team (three snipers on the perches round the slag yard; a stand-in built from the sniper) |
| 3 | Night Bazaar | 2 | Strike → Safehouse → Convoy → Bazaar stall → Uplink raid | Op 4 (with op 2) | Two extra pods a wave; enemies steal pods at any health | The Juggernaut, reused (a stand-in; the sniper pair comes later) |
| 4 | The Stacks | 3 | Strike → Convoy → Safehouse → Strike → Salvage yard → Uplink raid | Op 5 | A sniper on every block; long sightlines | A bigger sniper team (four snipers and Bulwark escorts; a stand-in) |
| 5 | Glass Quarter | 4 | Strike → Safehouse → Convoy → Bazaar stall → Uplink raid | Op 6 | Megacorp security: drones fire in pairs | The Juggernaut, reused (a stand-in; the Warden comes later) |
| 6 | Ministry Core | 5 | Strike → Safehouse → Convoy → Safehouse → Strike → Uplink raid | The endgame | Every rule above | The sniper team and the Juggernaut together (stand-ins) |

**Bosses for now** (kr0, 2026-11-16: "let's get teams of snipers for now. reuse other bosses"): the Juggernaut, reused in ops 1, 3 and 5, and **teams of snipers** (built from the sniper that already plays) in ops 2, 4 and 6. The sniper pair, the Warden and the other designed bosses stay in the backlog until they are built; each district's own look and arena still make its fight different.

**Length:** op 1 about 10 minutes, op 2 about 40 (an 18 minute Convoy, [GDD-D132](../../decisions/gdd-decisions.md), accepted 2026-11-17), op 3 about 35, op 4 about 45, op 5 about 40, op 6 about 55: the campaign is about 3 hours 45 minutes before Sweeps. Each op from 2 on holds one Convoy; if kr0 keeps the long Convoy to op 2 only, ops 3 to 6 stay at 25, 35, 30 and 45 and the campaign at about 3 hours 5.

## 5. Inside an op: raids and rest stops

- **Raid types** (kr0, 2026-11-16: "make strike different than uplink with the waves ... convoy is for protection of a convoy getting somewhere. Think overwatch ... the districts need to be big enough to accommodate all the different raids"). Each raid shows its pay and danger on the op's route before you start. The three share one district but use different parts of it and play differently:

| Raid | What you do | How it differs from the waves | Pays |
| --- | --- | --- | --- |
| **Uplink raid** | Four waves, then walk to the uplink terminal, activate it, kill the boss while the zone charges, extract (the GDD's raid) | Waves drop in on you; you hold ground | Normal scrap; the district's uplink node |
| **Strike** | **Plant explosive charges at 3 guarded sites** spread across the district (4 at alert 4 and 5), then reach the pickup point and extract | No waves. The enemy is a garrison at each site; you choose the order and how loud you are | Normal scrap, +25 per charge planted |
| **Convoy** | **Escort a Krew truck** about 1,300 m through the district, from a depot to a dock, past eight stops that each ask something different (capture, gate, held control, a route choice, a loading hold, a refuel, a spill to clear, the dock); extract at the dock | The fight comes to a moving objective; you set the pace by staying near it; 15 to 20 minutes in three acts | Normal scrap, +80 × the alert scale on delivery |

- **Strike rules.** The Netsight map shows the sites from the start. Each site is a guarded compound (about 60 × 60 m: a walled yard or a building group with a pillar or support the charge will take down) held by a garrison of one half-wave's worth of enemies at the op's alert, patrolling or standing watch, plus a sniper on a nearby roof. **Guards are alerted** by sight within 25 m or by gunfire within 40 m of them; an alert makes every guard at that site hunt you and calls a **response**: one drone every 15 s, at most 4 alive, landing 40 to 70 m from you, until the site is quiet for 20 s. **Planting:** hold E for 4 s within 4 m of the site's support; the charge arms on a 25 s fuse and **brings the structure down as a collapse** (damage as the GDD's collapse, so a charge planted under enemies hurts them, and a mech caught in it takes 40). A planted charge can be disarmed by an enemy walking onto it (hold, 3 s), so a site is only done once the charge has gone off; guards stay near the charge until then. When the last charge goes off, the **pickup point** lights (far from the last site, never in the garrison's reach) and one **final response** drops once (a wave 3-sized group); hold E 2 s to extract. **Skills it rewards:** Blackout to shut off a garrison, Trace to see patrols, Decoy to pull guards away, a heavy shot to open a wall, a Breaker's Ram through a gate, a Longshot's Scope on the roof sniper. Order is free; some sites open routes to others (a collapsed span, a gate). Strike takes 6 to 8 minutes.
- **Convoy rules** ([GDD-D132](../../decisions/gdd-decisions.md), accepted 2026-11-17: kr0 asked for 15 to 20 minutes, Overwatch-escort style; the design and numbers are the architect's). The truck (the payload) starts at the **depot** and drives a fixed route of about **1,300 m** along the district's roads to the **dock**, winding through most of the district (it shares streets with the Strike and the uplink raid; only one raid plays at a time). It **moves only while at least one living mech is within 20 m of it** (3 m/s; it stops at once when nobody is near, and never rolls back; a ground ring shows the 20 m and a lamp shows moving or held). While it is stopped, ambush drops pause. Collapses, slag and friendly fire never hurt it. It has armour (600 × the alert scale; the Tender, later, can repair it) and enemies **prefer it as a target**. **Stops:** the route holds **eight stops**, each a different verb, at plazas the truck parks in: a **contested capture** (the truck waits at the plaza edge until a mech has stood 15 s in a 12 m ring with no enemy in it), **gates** (clear the garrison, hold E 3 s at the gate control), a **held control** (stand in an 8 m ring at a control 30 s; an enemy in the ring pauses it), a **route branch** (two lanes, the first entry ring held 2 s locks one; the short one has the heavy ambush and pays +30 scrap a pilot and a 25 s lull, the long one is open with faster drops and a pod that also repairs the truck 10%), a **loading hold** (three 25 s crane lifts, each starting when the last lift's wave is dead), a **refuel** (40 s, no drops, a repair pod; the truck regains 30% of its armour), a **spill** across the lane (break three quench valves; the crust then creeps along the lane at 1 m/s and the truck follows it), and the **dock** (unloading 90 s, at a third of the rate while an enemy is within 10 m of the truck, stopped while no mech is within 20 m; at 60% the **last load**: a final surge with the alert's Elite, drops every 20 s; the bar holds at 95% until the Elite is dead; at 100% the extraction point lights beside it). Each stop's control stands 30 to 45 m from the parked truck, so a pair splits into an **anchor** (keeps the ring, soaks for the truck) and a **point** (captures, holds, clears roofs). A solo pilot does both in turn: progress at a control persists when the pilot steps away, solo holds take two thirds as long, a stop's waves enter 8 s apart, and the truck is shielded 10 s when a stop's timer starts. Only enemies within 6 m of the ground contest a ring; one contesting for 45 s is pinged, and at 90 s the ring gives 5 s of credit. **Acts:** the raid runs in three acts that escalate the mix at the op's alert, one new enemy per stop (act 1: drones and walkers; act 2: the first Bulwark, then roof snipers, then tick packs; act 3: the Elite at the last load). **Between stops** one enemy group drops in every 40 s (act 1), 35 s (act 2) or 30 s (act 3) along the road ahead and behind, plus each leg's set ambushes (a half-wave from one of six named recipes, never repeated within a leg). **Rests:** every cleared stop gives a **15 s lull** with no drops, and each Convoy lays out at least two full rests and short calms so no stretch runs past about 6 minutes without one. **Checkpoints:** every cleared stop is a checkpoint, repairs the truck 10% and pays 6 scrap × the alert scale; long holds have checkpoints inside them. A mech's death mid-Convoy resumes at the last checkpoint. If the **truck is destroyed**, the raid is lost at once (kr0 2026-11-16; its scrap is lost and the op resumes at its last rest stop, so the team may start the Convoy again from the beginning). A good team takes about **18 minutes** (15 to 20); each district's Convoy lays its own stops out on its own streets (the Foundry Belt's: [district design](2026-11-16-foundry-belt-district.md) section 4).
- **District size.** One district serves every raid type, so the districts grow: from today's 400 × 336 m (about 130,000 m²) to about **600 × 480 m (about 290,000 m²)**, to be confirmed against the generator, the nav bake and the performance budget (a technical decision for the TDD). The generator places the **mission sites** for every raid in each district, none overlapping the others' key spots: the uplink raid's insertion, band path and podium; four Strike compounds in four different quarters, each reachable by street and by roof; one Convoy route of about 1,300 m (1,250 to 1,350) winding along the main streets with 8 stop plazas, a depot and a dock, and one two-lane branch ([GDD-D132](../../decisions/gdd-decisions.md), accepted 2026-11-17; the route may share streets with the other raids' sites, since only one raid plays at a time). See the schematic in ASSET-066.
- **Retired:** Demolition (bring down a marked tower on a timer) is folded into Strike, where the collapse is the charge; it stays in [the backlog](../backlog.md).

- **Rest stops** (a place to breathe and repair between raids; each is a checkpoint; no refits mid-op, kr0 2026-11-18):

| Rest stop | What you do there |
| --- | --- |
| **Safehouse** | Repair armour for 1 scrap per 4 armour. No refit here: frame, parts, hand and upgrades change only in the garage before an op (kr0 2026-11-18, "Only before the op"; `Campaign.CanRefit`) |
| **Bazaar stall** | Three alternatives or Mk upgrades you don't own, at 30% off; buy at most one. The stock is fixed per op, so leaving and returning doesn't reroll it |
| **Salvage yard** | A salvage crate item, paid out when you extract the next raid, which runs one alert higher (never above 5). Leaving the op forfeits the item |

- **Armour carries** from raid to raid within an op, as an absolute number, clamped to the frame's max after a frame swap. A rest stop can repair it; a Field repair pod heals it as usual. An op starts at full armour; the garage repairs for free between ops.
- **Crates:** one salvage crate per op, on the first Elite of its uplink raid (none in Sweeps); its pool holds slot alternatives you don't own, Supply and the third Netsight slot.
- **Scrap only counts if you get out:** each raid's scrap banks on its own extract, as today.
- **Checkpoints and death:** reaching a rest stop saves the op there. A death loses that raid's scrap and any crate item from it, keeps everything banked before it, and returns you to the garage; relaunching the op resumes at the last rest stop you reached (or its start), with armour as it was. Nothing resets: no level 1, no lost parts. Quitting from a rest stop saves the op there too.
- **Taking the node:** extracting the uplink raid completes the op, takes the district's uplink node for good and unlocks the next districts.

## 6. Frames

A frame is the mech: base stats, a trait, **a heavy arm that plays its own way** (kr0, 2026-11-16), a signature move on **F**, a co-op role, its own small kit and its own tree. **Every pilot starts with the Breaker; the other frames are unlocked, and you choose your frame in the garage before each op, as in Risk of Rain 2** (kr0, 2026-11-16).

| Frame | How it unlocks | Armour | Speed | Heat rating | Trait | Heavy arm (right mouse) | Signature move (F) | Co-op role |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Breaker | Start | 140 | 80 | 100 | Immune to walker shoves | **Strike:** the timing-ring melee spike, pile-bunker or bunker-buster | **Ram:** a 0.4 s shoulder charge, 14 m. Enemies hit take 30 damage and fly 12 m; one slammed into a wall or pillar is stunned 2 s and the chunk takes 150 damage. 12 s recharge, 15 heat | Up close: holds the big threats and brings the city down |
| Longshot | Complete op 2 (the second uplink node) | 100 | 95 | 80 | Steady aim: the torso turns 25% faster | **Scope:** hold right mouse to scope and charge a shot; release in the glowing sweet spot for a Perfect (see section 7) | **Brace:** plant for up to 6 s (F again to end): light guns pierce armour and reach 50% further; you can't move; heat drains 30% faster. 10 s recharge | At range: clears snipers and hits weak points |
| Runner, Tender | Later, each with its own challenge | | | | | | | |

- **Choosing:** the garage's frame screen shows every frame; a locked one shows its silhouette and the challenge that unlocks it. You switch frames only at the garage, never inside an op.
- Speed 100 is today's 8 m/s; armour is max armour; heat rating as the GDD defines it.
- **Unlocks with uplink nodes** (First Light's node is the first): Longshot at 2, tree tier 2 at 3, tier 3 at 4, each frame's alternate signature move at 5 (one more choice per frame, picked at the bench). The sixth node ends the campaign.

## 7. The kit: five slots, a starter and a few choices

Loadouts are deliberately small (kr0, 2026-11-16: "simplify the loadouts a lot"). Each frame has five slots: **Light arm, Heavy arm, Shoulder, Legs and Core** (kr0, 2026-11-16: "i liked the core items slot"). Light arm, Heavy arm, Shoulder and Legs hold the frame's starter or **one alternative**; **Core, the build-defining slot, holds the starter or one of two alternatives**. Everything is bought once at the garage. There is no shop list and no part stats to compare: the frame sets the base stats, and the three bars (Armour, Speed, Heat rating) show what a choice changes.

| Slot | Breaker: starter / alternative (price) | Longshot: starter / alternative (price) |
| --- | --- | --- |
| Light arm | Minigun / Shotgun (44) | Marksman carbine (new) / Rail rifle (192) |
| Heavy arm | Pile-bunker / Bunker-buster (158) | **Scope cannon** (new) / Mag-winch (96) |
| Shoulder | Cryo flash-vent / Twin-pod siege mortar (175) | Uplink antenna / Cryo-vent heatsink (52) |
| Legs | Jump-jets / Siege treads (122) | Jump-jets / Strider servo-legs (88) |
| Core | Standard reactor / Slag plating (140) / Nanite core (166) | Standard reactor / Cold-fusion cell (245) / Composite frame (26) |

- **Cores:** Standard reactor (the starter: no change); Slag plating (armour +60, speed −20: a wall of a Breaker); Nanite core (after 3 s without damage, repairs 2 armour a second); Cold-fusion cell (more damage and a faster ATB, running cool); Composite frame (armour −15, speed +10: a lighter Longshot).
- **Scope cannon** (Longshot's heavy arm, new): hold right mouse to **scope**: the view zooms to 2.5×, the torso steadies, you move at 60% speed, and a charge meter fills. A glowing **sweet spot** sweeps onto the meter after 1.0 s: release inside it for a **Perfect**, near it for a **Good**, early or too late for a **Miss** (the same windows and ×2, ×1, ×0.5 damage as the ring: Perfect ± 0.086 s, Good ± 0.31 s). A Perfect pierces every enemy in line and up to three walls, staggers everything it hits for 1 s, and raises the combo; a Good holds it; a Miss drops it. It uses the ATB bar, 28 heat, reaches 120 m, and a braced shot (the F move) widens the sweet spot by half. Tandem, Bandwidth and combo rules work as for any heavy.
- **Marksman carbine** (Longshot's starter): a 16-damage round three times a second out to 60 m, 6 heat a shot, full damage to armour while braced.
- **Upgrades, one track per weapon** (cores and legs have none) (kr0 kept the Mk upgrades and liked the mods): Mk I → **Mk II** (+10% damage) → **Mk III** (+10% more and a choice of one of the weapon's two mods, switchable free at the garage). Prices as today: common 35 and 70, rare 61 and 122, epic 105 and 210.
- **Wear and repair of items** are removed. Armour repair at a safehouse is the in-op cost instead.
- The GDD's other parts (the Salvage magnet, the plasma cutter, the hot reactor and Mk3, Grav-skids) leave the loadout for now; they can return as alternatives for Runner and Tender, or as crate finds, later.

## 8. Mods (at Mk III)

| Frame | Weapon | Mod A | Mod B |
| --- | --- | --- | --- |
| Breaker | Minigun | **Armour piercer:** spins up 0.6 s slower; ignores armour | **Shredder:** wider spread; triple damage to the city |
| Breaker | Shotgun | **Slug:** one 30-damage slug, 60 m reach | **Breacher:** blasts a mech-sized hole; shoves enemies 6 m |
| Breaker | Pile-bunker | **Quake:** a Perfect also staggers everything within 4 m | **Harpoon:** 8 m reach; pulls the enemy in before it strikes |
| Breaker | Bunker-buster | **Cluster:** three smaller blasts in a line | **Wrecking shell:** twice the hole, half the damage to enemies |
| Breaker | Cryo flash-vent | **Deep freeze:** enemies freeze 1 s instead of slowing | **Vent jump:** the blast also launches you 15 m up |
| Breaker | Siege mortar | **Airburst:** shells burst in the air and drop drones | **Incendiary:** each shell leaves a 4 s burning pool (10 a second) |
| Longshot | Marksman carbine | **Burst:** three-round bursts, more damage per trigger, more heat | **Scope:** braced, every shot is a headshot for +50% |
| Longshot | Rail rifle | **Overcharge:** hold up to 1.5 s for up to double damage | **Chain:** each slug arcs to one more enemy within 8 m |
| Longshot | Scope cannon | **Steady breath:** the sweet spot is half as wide again, the charge 0.4 s slower | **Piercer:** a Perfect also pierces buildings without limit and staggers 2 s |
| Longshot | Mag-winch | **Grapple:** reel yourself to any roof edge within 40 m | **Throwback:** a reeled drone becomes a thrown bomb (26 within 3 m) |

## 9. Frame trees

Three tiers, two picks each, one pick per tier. Tier 1 is open from the start, tier 2 after 3 uplink nodes, tier 3 after 4. Picks are free and respec is free at the garage. Every pick changes a verb.

| Frame | Tier 1 | Tier 2 | Tier 3 |
| --- | --- | --- | --- |
| Breaker | **Shieldbreaker:** Ram breaks any front shield it hits · **Scrap plow:** Ram drags cubes within 8 m along | **Follow-through:** a Perfect pile-bunker kill refunds half the ATB · **Rubble eater:** a collapse you cause heals 10 armour | **Shoulder block:** Ram into a raised shield drops the block (no weak-point window) · **Double ram:** Ram again within 1 s, double damage |
| Longshot | **Spotter:** while braced, Trace costs half and lasts twice as long · **Perch:** Brace on a roof, +20% damage | **Eviction:** braced shots knock a sniper off its perch · **Cold barrel:** braced, light gun heat halved | **Weak-point shot:** braced hits on an open weak point deal triple · **Rail line:** braced rail shots hit every enemy in a 3 m wide line |

## 10. Economy

- **One currency, scrap.** Sinks: slot alternatives (13, about 1,330, cores included), weapon Mk upgrades (10 weapons, about 1,900, mods included at Mk III), Netsight Mk upgrades (4 abilities × 105 = 420), safehouse armour repair, Bazaar buys. About 3,200 in all, plus repairs for good.
- **Income targets:** a Strike at alert 1 banks 40 to 60 per pilot; an uplink raid 70 to 110; a whole uplink op 150 to 250. Taking all six uplink nodes banks about 1,800 to 2,500, so a pilot owns most of both frames' kits at the finale, and Sweep ops and the endgame fill the rest.
- **Crates:** one per op (section 5), no longer once per climb.
- **Sweeps pay 60%** and stay minimal (section 4), so they top up a bank without beating the uplink path.

## 11. Co-op

- **The room plays the host's op** at the host's alert. Each pilot brings their own frame, parts, mods and tree, banks their own scrap and keeps their own crate items.
- **The team is what matters** (kr0 2026-11-18, q-foundry-node-down): when the team extracts, every pilot in the raid advances their own op, and takes the uplink node on the op's last step, even if down or dead at the extract (no revive in the raid itself; they come back for the next raid). A pilot who died in the raid loses that raid's unbanked scrap and any crate item from it: they bank nothing from it, but still move on. A pilot who was not in the raid moves nothing. The node counts for a pilot present when the district is open on that pilot's own map, and for a guest only when every earlier raid step of that op is paid on their own save (a fresh save can't be carried through six uplink nodes). A raid that is not the pilot's own step pays at Sweep rates, and only when that op is open on their map. A co-op raid never refills armour.
- **Revive and death:** as the GDD says per raid (revive at wave clears, no revive in wave 5, the team's extract carries a downed pilot). A team wipe returns both to the garage, and the op resumes at the last rest stop.
- **Frames in co-op:** two pilots may pick the same frame; a Breaker up close and a Longshot at range is the intended pair.

## 12. Endgame

- **After the Ministry Core:** the State strikes back. Each time you return to the garage, one liberated uplink node may be **contested** (one in three chance, never two at once), shown on the map with its timer: its district offers a **Hold** sortie (defend the node through four waves; pays a bonus of 1.5× scrap). Ignore it and the node goes back to the State after two more ops; retaking it means replaying that district's uplink raid. Unlocks never go back.
- **Heat levels** (from proposals.md): restart the city at a chosen heat for a scrap multiplier and records; frames, parts, mods and trees are kept.

## 13. What changes in the GDD

| GDD section | Change |
| --- | --- |
| Overview, Pillars | "Lose the run, keep the garage" becomes "Lose the op, keep the city" |
| Core loop | Raid inside op inside campaign, as section 1 |
| The raid: Levels | Alert replaces level; same scale |
| The raid: Death, victory and the climb | Ops and the campaign replace the climb; First Light replaces the level-1 start |
| Contracts, conditions, twists | Kept per raid; districts add their signature rule on top |
| The mech, Parts, Weapon upgrades, Wear | Frames chosen in the garage (Breaker at the start), five slots with a starter and one or two alternatives, a frame-specific heavy arm, Mk upgrades with a mod at Mk III; wear removed |
| Garage | The garage and the safehouse |
| Co-op | Uplink nodes count for every pilot present (with the section 11 limits) |
| Content | Counts below |

**Content counts (full campaign):** op 1 is the prologue, 6 districts (5 profiles + the finale), 6 uplink nodes, 6 ops with fixed routes (2 raid kinds besides the uplink raid: Strike, Convoy; 3 rest stops: Safehouse, Bazaar stall, Salvage yard; Hold in the endgame), 2 frames (2 more later), 12 tree picks, 5 slots, 22 items (10 starters, 12 alternatives), 20 mods, 3 bosses (Juggernaut built; sniper pair and Warden in the backlog), 4 hazard props.

## 14. Build slices (when kr0 moves past the doc stage)

1. **First Light and the garage shell**, with saving to disk (the campaign needs a save file, not a resume code).
2. **Ops, the city map and rest stops:** op 1 (First Light) opens the garage and the map; the fixed route of op 2, the Foundry Belt (Convoy, Safehouse, Strike, Uplink raid), on the first new profile ([design](2026-11-16-foundry-belt-district.md)); checkpoints at rest stops; alert fixed per op. Needs the district generator to place mission sites (section 5).
3. **Frames** Breaker (start) and Longshot (unlock), the frame screen, five slots with alternatives, the Longshot's scope cannon, Mk with mods at Mk III; wear removed.
4. **The Night Bazaar profile (op 3), the sniper pair boss** and the Salvage yard.
5. **Trees.** Runner and Tender later.
6. **The other districts, the Warden and props, the endgame.**

## 15. Crew review (2026-11-16)

Game-feel ([report](../../feedback/synthetic/game-feel/2026-11-16-campaign-spec.md)) and exploit-hunter ([report](../../feedback/synthetic/exploit-hunter/2026-11-16-campaign-spec.md)) reviewed the first draft: concerns, no block. (Superseded in part by kr0's fixed ops: the op-map choices and retry op are now a fixed route with checkpoints at rest stops, and alert is fixed per op.) Applied: fewer Juggernaut fights (GF-1), real choices on the op map from slice 2 with pay and danger shown (GF-2), the Retry op (GF-3), cheaper repair and a free garage repair (GF-4, EX-6), unlocks spread to uplink node 5 (GF-5), Sweeps at 60% with a chosen alert and a random condition (GF-6, GF-10, EX-1), a staged first visit and a teaching op (GF-7), a test lane and trophies in the garage (GF-8), one op length (GF-9), a visible, optional Hold (GF-11), one crate per op (EX-2), the Salvage yard paying after the next raid (EX-3), co-op uplink node rules (EX-4), a fixed Bazaar stock (EX-5), Patch, pulse and share limits (EX-7, EX-8), Afterimage and Overdrive limits (EX-9), the Breaker's 12 s Ram and a tackle that doesn't open the core (EX-10), absolute armour carry (EX-11), and First Light replays paying nothing (EX-12). Not checked yet: mod numbers, Convoy, Demolition and Hold payouts; they need a sweep once built.

## 16. kr0's marks
- 2026-11-16, thread: "1. state owned 2. sure steam can be a mechanic 3. op 2 should get a different boss. we don't have it yet. let's get teams of snipers for now. reuse other bosses. 4. keep sweeps minimal for now. let convey be a real test." Applied: the Foundry Belt design, the boss table and Sweeps in section 4.
- 2026-11-16, thread: "make the foundry belt op 2. start the design of that level." Applied: the Foundry Belt is op 2 and the Night Bazaar op 3 (both unlock after op 1, both unlock op 4); its district design is [2026-11-16-foundry-belt-district.md](2026-11-16-foundry-belt-district.md).
- 2026-11-16, thread: "Let's make strike different than uplink with the waves. Maybe they have to place explosive different part of the district in guarded areas. Convoy is for protection of a convoy getting somewhere. Think overwatch. The dinner goes through different check points, players must be near by for convoy to move. The districts need to be big enough to accommodate all the different raids." Applied: section 5 raid types, op routes in section 4 (Demolition retired into Strike), district size; Claude's numbers inside it (sites, ranges, fuses, truck speed and armour, 600 × 480 m) are proposals for kr0. I read "the dinner" as the convoy truck.
- 2026-11-16, thread: "districts should have predetermined ops. district 1 is the uplink raid as is. etc. count first light as op 1. after op 1 is complete, the city map is unlocked and players can select the next unlocked district. completing the op for that district unlocks the next ones. show me a mockups. give me like a diagram showing the progression of levels and rest stops." Applied: sections 1 to 6 and 9; mockup ASSET-066. Claude's calls inside it: fixed per-op alert (no high-water mark), a rest stop is a checkpoint (death resumes there), unlock graph 1 → 2 and 3 → 4 → 5 → 6, node thresholds shifted by one because First Light is node 1.
- 2026-11-16, thread: "no i liked the core items slot. i think the different frames should have different heavy arm capabilities specific to their play style. like the longshot should probably get a scope on right click with a fun skill like charging shot to optimal for a perfect combo." Applied: the Core slot is back (five slots), each frame's heavy arm plays its own way (Breaker's melee Strike, Longshot's Scope cannon), sections 6 to 8.
- 2026-11-16, Review Desk (sub-20261116033809-131): q-city-map **Yes**; q-frames **Yes**: "players start with breaker. they can unlock the others. frame selection can happen in garage. like risk of rain 2. simplify the loadouts a lot." Applied: sections 3, 6 to 8, 10, 13, 14.
- 2026-11-16, thread: "let's make breaker and longshot the first 2. leave the other 2 for later. i think the different frames should have different items. let's not define things in terms of 'the juggernaut.' let's get rid of 'garage' it should be 'garage' everywhere. lets rename 'crowns' to Uplink nodes everywhere. they are the same towers. simplify." Applied: sections 2 to 9 and every name.

- 2026-11-16, Review Desk: GDD-D125 (frames) **accepted**. GDD-D126 **changed**: "Keep legs slot. Good simplification with mods. Keep the mk upgrades for parts." Applied above: five slots, Mk upgrades kept, mods on top, wear still removed.

## 17. Open for kr0

The five Review Desk calls (q-city-map, q-op-death, q-frames, q-first-light; q-simple-loadout is now ASSET-064), and these smaller ones, each with Claude's default:

- **District names** (lore-writer to propose): default the placeholders above.
- **Armour carries between raids in an op:** default yes; it makes the safehouse matter.
- **Frame move on F:** default yes (Q stays the shoulder).
- **Sweeps:** minimal for now (kr0, 2026-11-16), 60% scrap.
- **Endgame contested uplink nodes:** default as section 12.
