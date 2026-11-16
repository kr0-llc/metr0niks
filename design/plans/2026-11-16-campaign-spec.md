# Metr0niks campaign spec

Nov 16, 2026 · @kr0 · Status: **proposed**, design and doc stage only, nothing built. It follows the [world and depth proposal](2026-11-16-world-and-depth.md) on Claude's recommended answers to its five calls (kr0, 2026-11-16: "Continue"; the calls are still open on the Review Desk). It is written as rules, ready to fold into the [GDD](../gdd.md) once kr0 accepts the decision rows GDD-D123 to D127. Clickable loadout mockup: ASSET-064, https://claude.ai/artifact/BVsWehHaFhTnjQB9xuMuhv. Every name is a placeholder until kr0 or the lore-writer names it; every number is a tuning start.

What stays exactly as the GDD says: the raid's combat, the timing ring, heat, Netsight, enemies, the Juggernaut, destruction, pods and the extraction (activate, charge alongside the boss, extract).

## 1. The campaign at a glance

| Layer | Length | What you decide | What carries over |
| --- | --- | --- | --- |
| **Raid** | 6 to 9 min | Fight, route, Netsight, when to extract | Scrap banks on extract |
| **Op** | 3 raids and 1 stop, 22 to 30 min | Route on the op map, refits at stops | Armour carries between raids; a death ends the op |
| **Campaign** | 6 Crowns, about 3 to 4 hours (more with Sweeps) | Which district next, frame, tree, parts and mods | Crowns, frames, parts, mods, tree picks, bank |

Loop: Chop Shop → pick an op on the city map → op map: raid, stop, raid, stop, Crown raid → back to the Chop Shop (with the Crown, or after a death) → …

## 2. First Light (the prologue)

- **When:** a new save starts in First Light. It never comes back on a death; it can be replayed from the title (Replay First Light), which pays no scrap and no crate.
- **What it is:** today's level-1 raid in the Undercity with the starter Breaker-like mech (no frame move yet, no tree), the training nudges, wave 1's drones holding fire, the Juggernaut at its level-1 ease (450 health), Blackout and Decoy in the hand.
- **Tuned to finish:** the prologue cannot be lost for good. A death restarts First Light at wave 1 with a crew comms line ("Again. Slower this time.") and the scrap kept is nothing; after two deaths the Juggernaut drops to 300 health and wave 4's Bulwark is removed.
- **Ending beat (stills and comms, no new tech):** the zone charges, the node's lights flip from State red to Krew pink and cyan, Dz33: "We're in." Cut to the Chop Shop.
- **It teaches, in order:** move and dash, light gun, heavy and the ring, collapses (a pillar right on the approach), Trace, a pod race, Netsight Blackout, the terminal hold, the zone. The nudges already cover this; First Light only guarantees each moment happens once.

## 3. The Chop Shop (the hub)

One bay and one mech, as kr0 asked, with three stations around it. Each station is one screen; moving between them is a camera cut.

| Station | Who | What you do there |
| --- | --- | --- |
| The bench | Spooky J | Pick your frame; fit the five slots; buy parts, Mk upgrades and mods; set tree nodes (free respec) |
| The rig | Dz33 | Set the Netsight hand; upgrade abilities (Mk II and III, cost only, as today); hear the next district's briefing |
| The counter | Dao Mandela | The city map: choose the next op; see alert, Crowns, records |

- **A place, not a menu:** the bay shows your mech wearing its frame, parts and mods; a **test lane** beside the bench lets you fire anything you fit at dummies (and a cardboard Juggernaut shield) before you buy; each Crown taken hangs on the wall as a trophy and the city map on Dao's counter shows the Krew's colours spreading; the cast's lines react to the last op (a death, a Crown, a new frame).
- **First visit after First Light, revealed in stages:** Spooky J offers two frames (Breaker or Runner); you pick one, the other stays available for free; the slots are pre-fitted and the tree and mods stay closed. Dao opens the city map on the Undercity. Dz33's rig opens after the first op; mods after the first Crown; the tree is shown with the first Crown but tier 1 can be set any time.
- **The first op is a short teaching op:** one Strike, a safehouse with a free repair, then the Crown raid; each node's first visit teaches its one rule (armour carries, the stop, death ends the op).
- **Between ops** the shop is where the climb's old garage rules live (buy, fit, upgrade); it is never inside an op.

## 4. The city map

- **Districts and order:** Undercity (open from the start) → Night Bazaar and Foundry Belt (open after the Undercity Crown; take them in either order) → The Stacks (after both) → Glass Quarter → Ministry Core (the finale). Six Crowns in all.
- **A district's op:** each district offers one **Crown op** until its Crown is taken, then **Sweep ops**.
- **Sweep ops** replay a taken district for scrap: you pick their alert (1 up to the current alert); each draws one sector condition, contract and twist from the GDD's lists; they pay 60% scrap and carry no crate.
- **Crown retry:** after a death in a Crown raid, the district offers a short **retry op**: a safehouse, then the Crown raid. A death in a Strike ends the op as usual.
- **Alert (1 to 5)** is city-wide and replaces the level number: alert = 1 + the most Crowns ever taken at once (a high-water mark, so losing a Crown never eases the game), capped at 5 (the Ministry Core is alert 5). It sets enemy counts, health, damage and scrap exactly as the GDD's level scale does today (alert 1 = level 1, alert 5 = level 5).
- **District profile** (each district is its own place): the generator's street grid, building kinds, deck or not, a landmark, its hazard prop, its enemy mix, a signature rule, its Crown boss. Each raid draws a new layout from the profile.

| District | Signature rule | Enemy mix (in addition to drones and walkers) | Crown boss | Built today? |
| --- | --- | --- | --- | --- |
| Undercity | Deck spans everywhere; collapses are cheap | Snipers, ticks | Juggernaut | Yes (today's district) |
| Night Bazaar | Two extra pods a wave; enemies steal pods at any health | Ticks in bigger packs, snipers | Sniper pair (backlog; built with this district) | Profile and boss needed |
| Foundry Belt | Heat drains 30% slower; slag vats | Bulwarks, Wrecker (backlog) | Juggernaut in a slag arena: its slams spill slag; enraged from its first phase | Profile, props needed |
| The Stacks | A sniper on every block; long sightlines | Snipers, Bulwarks | Sniper boss (backlog) | Profile needed |
| Glass Quarter | Megacorp security: drones fire in pairs | Elite drones, Bulwarks | The Warden (backlog) | Profile, boss needed |
| Ministry Core | Every rule above | All | Warden, then the Juggernaut | Last |

**Juggernaut count:** First Light, the Undercity, the Foundry Belt's slag arena and the finale; every other Crown has its own boss, so the campaign never repeats one fight back to back.

## 5. Ops and the op map

- **Shape:** an op map has three columns and a Crown node. Columns 1 and 2 each offer two raids (Strike, Convoy or Demolition); column 3 offers two stops (always a safehouse, and a Bazaar stall or a Salvage yard); you pick one per column; then the Crown raid. So an op is two raids, one stop and the Crown raid, about 22 to 30 minutes. A Sweep op has the same shape with a Strike in place of the Crown raid. Every node shows its pay and its danger (the alert it runs at and the enemy mix) before you pick.
- **Node kinds:**

| Node | What it is | Pays |
| --- | --- | --- |
| **Strike** | 3 waves (the GDD's waves 1 to 3), then extract at a pickup point that lights when wave 3 clears (hold E 2 s, no zone, no boss) | Normal scrap |
| **Convoy** | A State scrap truck crosses the district in 90 s while waves come; stop it (400 health) to burst it open | A cache of 40 × the alert scale |
| **Demolition** (slice 3) | Bring down a marked tower before 4 minutes run out | Double collapse scrap |
| **Safehouse** (stop) | Refit from your stash (swap parts, mods, hand, frame); repair armour for 1 scrap per 4 armour | — |
| **Bazaar stall** (stop) | Three parts or mods you don't own, at 30% off; buy at most one. The stock changes only when a Crown is taken, so leaving and restarting doesn't reroll it | — |
| **Salvage yard** (stop) | A salvage crate item, paid out when you extract the next raid, which runs one alert higher (never above 5). Leaving the op forfeits the item | — |
| **Crown raid** | The GDD's uplink raid: four waves, the terminal, the boss, the zone | Normal scrap; taking the Crown |

- **Armour carries** from raid to raid within an op (it no longer refills at each raid), as an absolute number, clamped to the frame's max after a frame swap. The safehouse repairs it; a Field repair pod heals it as usual. An op starts at full armour; the Chop Shop repairs for free between ops.
- **Crates:** one salvage crate per op, on the first Elite of the op's Crown raid (none in Sweeps); its pool holds parts, Supply, the third Netsight slot and, at half the weight, mods.
- **Scrap only counts if you get out:** each raid's scrap banks on its own extract, as today.
- **A death ends the op:** you lose that raid's scrap and any crate item from it, keep everything banked before it, and return to the Chop Shop. The district stays as it was; the Crown op can be tried again at once. Nothing is reset: no level 1, no lost parts. Leaving an op from a stop ends it the same way, keeping your armour as it stands until the Chop Shop.
- **Leaving an op** between raids (from a stop) is allowed and costs nothing but the op.

## 6. Frames

A frame is the mech's chassis: base stats, a frame trait, one signature move on **F**, a co-op role and its own tree. Legs stay a slot (kr0, 2026-11-16). Frames are free; they unlock with Crowns.

| Frame | Unlock | Armour | Speed | Heat rating | Frame trait | Signature move (F) | Co-op role |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Breaker | Start | 140 | 80 | 100 | Immune to walker shoves | **Ram:** a 0.4 s shoulder charge, 14 m. Enemies hit take 30 damage and fly 12 m; one slammed into a wall or pillar is stunned 2 s and the chunk takes 150 damage. 12 s recharge, 15 heat | Holds the Juggernaut's attention |
| Runner | Start | 80 | 125 | 95 | Light on its feet: dashes cost 25% less heat | **Slipstream** (passive): legs that dash get a second dash charge; a Perfect refunds one | Grabs pods, kites the trickle off the zone |
| Longshot | 2 Crowns | 100 | 95 | 80 | Steady aim: the torso turns 25% faster | **Brace:** plant for up to 6 s (F again to end): light guns pierce armour and reach 50% further; you can't move; heat drains 30% faster. 10 s recharge | Clears snipers, hits the core window |
| Tender | 4 Crowns | 110 | 100 | 100 | A fourth Netsight hand slot | **Patch beam** (hold F, up to 6 s, then 6 s to recharge): repairs your partner 6 armour a second within 20 m (solo: you, 3 a second, broken by damage, never above 50% of your max in a raid). 10 heat a second | Keeps the zone charging |

- Speed 100 is today's 8 m/s; armour is max armour; heat rating as the GDD defines it.
- **Rules:** one frame per raid; you switch frames only at the Chop Shop or a safehouse; parts and mods fit every frame.
- **Crown 5** unlocks each frame's alternate signature move (one more choice per frame, picked at the bench), so every Crown up to the finale gives something: tier 1 at the start, tier 2 at 1 Crown, Longshot at 2, tier 3 at 3, Tender at 4, alternate moves at 5.

## 7. The five slots and the parts

Light arm (left mouse), Heavy arm (right mouse), Shoulder (Q), Legs, Core (kr0, 2026-11-16: "Keep legs slot"). The GDD's parts map onto them:

| Slot | Parts (price in scrap) |
| --- | --- |
| Light arm | Minigun (starter), Shotgun 44, Rail rifle 192 |
| Heavy arm | Pile-bunker (starter), Plasma cutter 79, Mag-winch 96, Bunker-buster 158 |
| Shoulder | Empty, Salvage magnet 35, Cryo flash-vent 70, Uplink antenna 96, Twin-pod siege mortar 175 (the Cryo-vent heatsink becomes a Core) |
| Legs | Jump-jets (starter), Strider servo-legs 88, Siege treads 122 (Grav-skids from the backlog later) |
| Core | Standard reactor (starter), Composite frame 26, Cryo-vent heatsink 52, Slag plating 140, Hot reactor 150 (today's Mk2 and Mk3 merged), Nanite core 166, Cold-fusion cell 245 |

- **Three stats** on screen: Armour, Speed, Heat rating. Power and weight stay inside each part's numbers; the garage shows the change in the three bars only.
- **Mk upgrades stay** (kr0, 2026-11-16: "Keep the mk upgrades for parts"): every weapon goes Mk I to Mk III for +10% damage a level at today's prices (common 35 and 70, rare 61 and 122, epic 105 and 210); mods come on top of them.
- **Wear and repair of parts** are removed. Armour repair at a safehouse is the in-op cost instead.

## 8. Weapon mods

Each weapon has two mods. A mod is bought once and fitted one at a time per weapon, free to swap at the Chop Shop or a safehouse. Mods sit on top of the Mk upgrades: Mk sharpens a weapon, a mod changes how it plays. Netsight keeps its Mk track at Dz33.

| Weapon | Mod A | Mod B |
| --- | --- | --- |
| Minigun | **Armour piercer** (70): spins up 0.6 s slower; ignores armour | **Shredder** (60): wider spread; triple damage to the city |
| Shotgun | **Slug** (70): one 30-damage slug, 60 m reach | **Breacher** (80): blasts a mech-sized hole; shoves enemies 6 m |
| Rail rifle | **Overcharge** (110): hold up to 1.5 s for up to double damage | **Chain** (110): each slug arcs to one more enemy within 8 m |
| Pile-bunker | **Quake** (80): a Perfect also staggers everything within 4 m | **Harpoon** (80): 8 m reach; pulls the enemy in before it strikes |
| Plasma cutter | **Torch** (80): twice the reach, twice the cutting | **Arc** (90): the beam jumps to a second enemy within 6 m |
| Mag-winch | **Grapple** (90): reel yourself to any roof edge within 40 m | **Throwback** (100): a reeled drone becomes a thrown bomb (26 within 3 m) |
| Bunker-buster | **Cluster** (110): three smaller blasts in a line | **Wrecking shell** (100): twice the hole, half the damage to enemies |
| Siege mortar | **Airburst** (100): shells burst in the air and drop drones | **Incendiary** (100): each shell leaves a 4 s burning pool (10 a second) |
| Cryo flash-vent | **Deep freeze** (80): enemies freeze 1 s instead of slowing | **Vent jump** (70): the blast also launches you 15 m up |

Eighteen mods, 1,550 scrap for all of them.

## 9. Frame trees

Three tiers, two nodes each, one pick per tier. Tier 1 is open from the start, tier 2 after 1 Crown, tier 3 after 3 Crowns. Two Tenders in one room don't stack the same node. Picks are free and respec is free at the Chop Shop. Every node changes a verb.

| Frame | Tier 1 | Tier 2 | Tier 3 |
| --- | --- | --- | --- |
| Breaker | **Shieldbreaker:** Ram breaks a Bulwark's shield from the front · **Scrap plow:** Ram drags cubes within 8 m along | **Follow-through:** a Perfect pile-bunker kill refunds half the ATB · **Rubble eater:** a collapse you cause heals 10 armour | **Juggernaut tackle:** Ram into the raised shield drops the block (the core does not open) · **Double ram:** Ram again within 1 s, double damage |
| Runner | **Magnet sprint:** dashing through a cube pulls every cube within 10 m · **Pod thief:** take pods from 3× as far; enemies can't steal a pod you're dashing to | **Hit and run:** a dash within 1 s of a Perfect costs no heat · **Afterimage:** a dash leaves a 2 s decoy drones shoot at (one at a time; snipers and the Juggernaut ignore it) | **Overdrive loop:** a Perfect at ×4 refills one dash charge · **Wall run:** dash along a facade; ticks can't latch while you run |
| Longshot | **Spotter:** while braced, Trace costs half and lasts twice as long · **Perch:** Brace on a roof, +20% damage | **Eviction:** braced shots knock a sniper off its perch · **Cold barrel:** braced, light gun heat halved | **Core shot:** braced hits on an open chest core deal triple · **Rail line:** braced rail shots hit every enemy in a 3 m wide line |
| Tender | **Coolant:** Patch drains your partner's heat 20 a second · **Relay:** your casts can land at your partner from anywhere | **Shared bandwidth:** a quarter of your Bandwidth gains also go to your partner (not boosted by their antenna; at most 40 a raid) · **Zone anchor:** the zone charges 15% faster while you stand in it | **Blackout pulse:** every 20 s of Patch that heals sends a 6 m Blackout round its target · **Nanite cloud:** Patch heals everyone within 6 m of its target |

## 10. Economy

- **One currency, scrap.** Sinks: parts (18 to buy, about 2,100), weapon Mk upgrades (9 weapons, about 1,760), mods (18, about 1,550), Netsight Mk upgrades (4 abilities × 105 = 420), safehouse armour repair, Bazaar buys. About 5,800 in all, plus repairs for good.
- **Income targets:** a Strike at alert 1 banks 40 to 60 per pilot; a Crown raid 70 to 110; a whole Crown op 150 to 250. Taking the six Crowns banks about 1,800 to 2,500, so a pilot owns roughly half the parts and mods at the finale, and Sweep ops and the endgame fill the rest.
- **Crates:** one per op (section 5), no longer once per climb.
- **Sweep ops pay 60%** at the alert you pick, so they top up a bank without beating the Crown path (about 400 scrap an hour on Crown ops, about 350 on Sweeps at alert 5).

## 11. Co-op

- **The room plays the host's op** at the host's alert. Each pilot brings their own frame, parts, mods and tree, banks their own scrap and keeps their own crate items.
- **A Crown counts for a pilot present** at its extract when the district is open on that pilot's own map (or the next one after it), and the pilot was alive when the terminal was activated. Friends progress together; a fresh save can't be carried through six Crowns.
- **Revive and death:** as the GDD says per raid (revive at wave clears, no revive in wave 5, the team's extract carries a downed pilot). A team wipe ends the op for both.
- **Frames in co-op:** two pilots may pick the same frame; the trees' co-op nodes (Tender's especially) only act on a partner.

## 12. Endgame

- **After the Ministry Core:** the State strikes back. Each time you return to the Chop Shop, one liberated Crown may be **contested** (one in three chance, never two at once), shown on the map with its timer: its district offers a **Hold** sortie (defend the node through four waves; pays a bonus of 1.5× scrap). Ignore it and the Crown goes back to the State after two more ops; retaking it is a short retry op. Unlocks never go back, and alert stays at its high-water mark.
- **Heat levels** (from proposals.md): restart the city at a chosen heat for a scrap multiplier and records; frames, parts, mods and trees are kept.

## 13. What changes in the GDD

| GDD section | Change |
| --- | --- |
| Overview, Pillars | "Lose the run, keep the garage" becomes "Lose the op, keep the city" |
| Core loop | Raid inside op inside campaign, as section 1 |
| The raid: Levels | Alert replaces level; same scale |
| The raid: Death, victory and the climb | Ops and the campaign replace the climb; First Light replaces the level-1 start |
| Contracts, conditions, twists | Kept per raid; districts add their signature rule on top |
| The mech, Parts, Weapon upgrades, Wear | Frames, five slots (legs kept), three stats, Mk upgrades kept, mods added; wear removed |
| Garage | The Chop Shop and the safehouse |
| Co-op | Crowns count for every pilot present |
| Content | Counts below |

**Content counts (full campaign):** 1 prologue, 6 districts (5 profiles + the finale), 6 Crowns, 5 node kinds (Strike, Convoy, Demolition, Safehouse, Bazaar, Salvage yard; Hold in the endgame), 4 frames, 24 tree nodes, 5 slots, 22 parts, 18 mods, 3 bosses (Juggernaut built; sniper pair and Warden in the backlog), 4 hazard props.

## 14. Build slices (when kr0 moves past the doc stage)

1. **First Light and the Chop Shop shell**, with saving to disk (the campaign needs a save file, not a resume code).
2. **The city map and ops** with Strike, Convoy, Safehouse and the Crown raid, on the Undercity profile; alert in place of level.
3. **Frames** Breaker and Runner, five slots, three stats, mods for the starter weapons; wear removed.
4. **The Night Bazaar profile, the sniper pair boss,** and the Bazaar and Salvage stops.
5. **Trees, Longshot and Tender.**
6. **Demolition, the other districts, the Warden and props, the endgame.**

## 15. Crew review (2026-11-16)

Game-feel ([report](../../feedback/synthetic/game-feel/2026-11-16-campaign-spec.md)) and exploit-hunter ([report](../../feedback/synthetic/exploit-hunter/2026-11-16-campaign-spec.md)) reviewed the first draft: concerns, no block. Applied: fewer Juggernaut fights (GF-1), real choices on the op map from slice 2 with pay and danger shown (GF-2), the Crown retry op (GF-3), cheaper repair and a free Chop Shop repair (GF-4, EX-6), unlocks spread to Crown 5 (GF-5), Sweeps at 60% with a chosen alert and a random condition (GF-6, GF-10, EX-1), a staged first visit and a teaching op (GF-7), a test lane and trophies in the Chop Shop (GF-8), one op length (GF-9), a visible, optional Hold (GF-11), one crate per op (EX-2), the Salvage yard paying after the next raid (EX-3), co-op Crown rules (EX-4), a fixed Bazaar stock (EX-5), Patch, pulse and share limits (EX-7, EX-8), Afterimage and Overdrive limits (EX-9), the Breaker's 12 s Ram and a tackle that doesn't open the core (EX-10), absolute armour carry (EX-11), and First Light replays paying nothing (EX-12). Not checked yet: mod numbers, Convoy, Demolition and Hold payouts; they need a sweep once built.

## 16. kr0's marks

- 2026-11-16, Review Desk: GDD-D125 (frames) **accepted**. GDD-D126 **changed**: "Keep legs slot. Good simplification with mods. Keep the mk upgrades for parts." Applied above: five slots, Mk upgrades kept, mods on top, wear still removed.

## 17. Open for kr0

The five Review Desk calls (q-city-map, q-op-death, q-frames, q-first-light; q-simple-loadout is now ASSET-064), and these smaller ones, each with Claude's default:

- **District names** (lore-writer to propose): default the placeholders above.
- **Armour carries between raids in an op:** default yes; it makes the safehouse matter.
- **Frame move on F:** default yes (Q stays the shoulder).
- **Sweep ops pay full scrap:** default yes, at the current alert.
- **Endgame contested Crowns:** default as section 12.
