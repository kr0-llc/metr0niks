# Metr0niks campaign spec

Nov 16, 2026 · @kr0 · Updated to kr0's 2026-11-16 notes: the core slot stays and each frame's heavy arm plays its own way, start with the Breaker and unlock other frames, choose frames in the garage as in Risk of Rain 2, a much simpler kit per frame, nothing defined by one boss, "garage" and "uplink node" everywhere. Status: **proposed**, design and doc stage only, nothing built. It follows the [world and depth proposal](2026-11-16-world-and-depth.md) on Claude's recommended answers to its five calls (kr0, 2026-11-16: "Continue"; the calls are still open on the Review Desk). It is written as rules, ready to fold into the [GDD](../gdd.md) once kr0 accepts the decision rows GDD-D123 to D127. Clickable loadout mockup: ASSET-064, https://claude.ai/artifact/BVsWehHaFhTnjQB9xuMuhv. Every name is a placeholder until kr0 or the lore-writer names it; every number is a tuning start.

What stays exactly as the GDD says: the raid's combat, the timing ring, heat, Netsight, enemies, the Juggernaut, destruction, pods and the extraction (activate, charge alongside the boss, extract).

## 1. The campaign at a glance

| Layer | Length | What you decide | What carries over |
| --- | --- | --- | --- |
| **Raid** | 6 to 9 min | Fight, route, Netsight, when to extract | Scrap banks on extract |
| **Op** | 3 raids and 1 stop, 22 to 30 min | Route on the op map, refits at stops | Armour carries between raids; a death ends the op |
| **Campaign** | 6 uplink nodes, about 3 to 4 hours (more with Sweeps) | Which district next, frame, tree, parts and mods | Uplink nodes, frames, parts, mods, tree picks, bank |

Loop: garage → pick an op on the city map → op map: raid, stop, raid, stop, uplink raid → back to the garage (with the node, or after a death) → …

## 2. First Light (the prologue)

- **When:** a new save starts in First Light. It never comes back on a death; it can be replayed from the title (Replay First Light), which pays no scrap and no crate.
- **What it is:** today's level-1 raid in the Undercity with a starter mech (no frame yet, no tree), the training nudges, wave 1's drones holding fire, the Juggernaut at its level-1 ease (450 health), Blackout and Decoy in the hand.
- **Tuned to finish:** the prologue cannot be lost for good. A death restarts First Light at wave 1 with a crew comms line ("Again. Slower this time.") and the scrap kept is nothing; after two deaths the Juggernaut drops to 300 health and wave 4's Bulwark is removed.
- **Ending beat (stills and comms, no new tech):** the zone charges, the node's lights flip from State red to Krew pink and cyan, Dz33: "We're in." Cut to the garage.
- **It teaches, in order:** move and dash, light gun, heavy and the ring, collapses (a pillar right on the approach), Trace, a pod race, Netsight Blackout, the terminal hold, the zone. The nudges already cover this; First Light only guarantees each moment happens once.

## 3. The garage (the hub)

One bay and one mech, as kr0 asked, with three stations around it. Each station is one screen; moving between them is a camera cut.

| Station | Who | What you do there |
| --- | --- | --- |
| The bench | Spooky J | Choose your frame; pick each slot's starter or alternative; buy alternatives and Mk upgrades; pick mods at Mk III; set tree picks (free respec) |
| The rig | Dz33 | Set the Netsight hand; upgrade abilities (Mk II and III, cost only, as today); hear the next district's briefing |
| The counter | Dao Mandela | The city map: choose the next op; see alert, uplink nodes, records |

- **A place, not a menu:** the bay shows your mech wearing its frame, parts and mods; a **test lane** beside the bench lets you fire anything you fit at dummies (and a cardboard riot shield) before you buy; each uplink node taken hangs on the wall as a trophy and the city map on Dao's counter shows the Krew's colours spreading; the cast's lines react to the last op (a death, an uplink node, a new frame).
- **First visit after First Light, revealed in stages:** you have the Breaker with its starter kit; the frame screen shows Longshot locked with its challenge; alternatives, Mk upgrades and the tree open after the first op. Dao opens the city map on the Undercity. Dz33's rig opens after the first op; mods after the first uplink node; the tree is shown with the first uplink node but tier 1 can be set any time.
- **The first op is a short teaching op:** one Strike, a safehouse with a free repair, then the uplink raid; each step's first visit teaches its one rule (armour carries, the stop, death ends the op).
- **Between ops** the shop is where the climb's old garage rules live (buy, fit, upgrade); it is never inside an op.

## 4. The city map

- **Districts and order:** Undercity (open from the start) → Night Bazaar and Foundry Belt (open after the Undercity uplink node; take them in either order) → The Stacks (after both) → Glass Quarter → Ministry Core (the finale). Six uplink nodes in all.
- **A district's op:** each district offers one **uplink op** until its uplink node is taken, then **Sweep ops**.
- **Sweep ops** replay a taken district for scrap: you pick their alert (1 up to the current alert); each draws one sector condition, contract and twist from the GDD's lists; they pay 60% scrap and carry no crate.
- **Retry:** after a death in an uplink raid, the district offers a short **retry op**: a safehouse, then the uplink raid. A death in a Strike ends the op as usual.
- **Alert (1 to 5)** is city-wide and replaces the level number: alert = 1 + the most uplink nodes ever held at once (a high-water mark, so losing an uplink node never eases the game), capped at 5 (the Ministry Core is alert 5). It sets enemy counts, health, damage and scrap exactly as the GDD's level scale does today (alert 1 = level 1, alert 5 = level 5).
- **District profile** (each district is its own place): the generator's street grid, building kinds, deck or not, a landmark, its hazard prop, its enemy mix, a signature rule, its boss. Each raid draws a new layout from the profile.

| District | Signature rule | Enemy mix (in addition to drones and walkers) | Boss at the uplink node | Built today? |
| --- | --- | --- | --- | --- |
| Undercity | Deck spans everywhere; collapses are cheap | Snipers, ticks | Juggernaut | Yes (today's district) |
| Night Bazaar | Two extra pods a wave; enemies steal pods at any health | Ticks in bigger packs, snipers | Sniper pair (backlog; built with this district) | Profile and boss needed |
| Foundry Belt | Heat drains 30% slower; slag vats | Bulwarks, Wrecker (backlog) | Juggernaut in a slag arena: its slams spill slag; enraged from its first phase | Profile, props needed |
| The Stacks | A sniper on every block; long sightlines | Snipers, Bulwarks | Sniper boss (backlog) | Profile needed |
| Glass Quarter | Megacorp security: drones fire in pairs | Elite drones, Bulwarks | The Warden (backlog) | Profile, boss needed |
| Ministry Core | Every rule above | All | Warden, then the Juggernaut | Last |

**Boss count:** First Light, the Undercity, the Foundry Belt's slag arena and the finale; every other uplink node has its own boss, so the campaign never repeats one fight back to back.

## 5. Ops and the op map

- **Shape:** an op map has three columns and the uplink raid. Columns 1 and 2 each offer two raids (Strike, Convoy or Demolition); column 3 offers two stops (always a safehouse, and a Bazaar stall or a Salvage yard); you pick one per column; then the uplink raid. So an op is two raids, one stop and the uplink raid, about 22 to 30 minutes. A Sweep op has the same shape with a Strike in place of the uplink raid. Every step shows its pay and its danger (the alert it runs at and the enemy mix) before you pick.
- **Step kinds:**

| Step | What it is | Pays |
| --- | --- | --- |
| **Strike** | 3 waves (the GDD's waves 1 to 3), then extract at a pickup point that lights when wave 3 clears (hold E 2 s, no zone, no boss) | Normal scrap |
| **Convoy** | A State scrap truck crosses the district in 90 s while waves come; stop it (400 health) to burst it open | A cache of 40 × the alert scale |
| **Demolition** (slice 3) | Bring down a marked tower before 4 minutes run out | Double collapse scrap |
| **Safehouse** (stop) | Refit from your stash (swap parts, mods, hand, frame); repair armour for 1 scrap per 4 armour | — |
| **Bazaar stall** (stop) | Three alternatives or Mk upgrades you don't own, at 30% off; buy at most one. The stock changes only when an uplink node is taken, so leaving and restarting doesn't reroll it | — |
| **Salvage yard** (stop) | A salvage crate item, paid out when you extract the next raid, which runs one alert higher (never above 5). Leaving the op forfeits the item | — |
| **Uplink raid** | The GDD's raid: four waves, the terminal, the boss, the zone | Normal scrap; taking the district's uplink node |

- **Armour carries** from raid to raid within an op (it no longer refills at each raid), as an absolute number, clamped to the frame's max after a frame swap. The safehouse repairs it; a Field repair pod heals it as usual. An op starts at full armour; the garage repairs for free between ops.
- **Crates:** one salvage crate per op, on the first Elite of the op's uplink raid (none in Sweeps); its pool holds slot alternatives you don't own, Supply and the third Netsight slot.
- **Scrap only counts if you get out:** each raid's scrap banks on its own extract, as today.
- **A death ends the op:** you lose that raid's scrap and any crate item from it, keep everything banked before it, and return to the garage. The district stays as it was; the uplink op can be tried again at once. Nothing is reset: no level 1, no lost parts. Leaving an op from a stop ends it the same way, keeping your armour as it stands until the garage.
- **Leaving an op** between raids (from a stop) is allowed and costs nothing but the op.

## 6. Frames

A frame is the mech: base stats, a trait, **a heavy arm that plays its own way** (kr0, 2026-11-16), a signature move on **F**, a co-op role, its own small kit and its own tree. **Every pilot starts with the Breaker; the other frames are unlocked, and you choose your frame in the garage before each op, as in Risk of Rain 2** (kr0, 2026-11-16).

| Frame | How it unlocks | Armour | Speed | Heat rating | Trait | Heavy arm (right mouse) | Signature move (F) | Co-op role |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Breaker | Start | 140 | 80 | 100 | Immune to walker shoves | **Strike:** the timing-ring melee spike, pile-bunker or bunker-buster | **Ram:** a 0.4 s shoulder charge, 14 m. Enemies hit take 30 damage and fly 12 m; one slammed into a wall or pillar is stunned 2 s and the chunk takes 150 damage. 12 s recharge, 15 heat | Up close: holds the big threats and brings the city down |
| Longshot | Take your first uplink node | 100 | 95 | 80 | Steady aim: the torso turns 25% faster | **Scope:** hold right mouse to scope and charge a shot; release in the glowing sweet spot for a Perfect (see section 7) | **Brace:** plant for up to 6 s (F again to end): light guns pierce armour and reach 50% further; you can't move; heat drains 30% faster. 10 s recharge | At range: clears snipers and hits weak points |
| Runner, Tender | Later, each with its own challenge | | | | | | | |

- **Choosing:** the garage's frame screen shows every frame; a locked one shows its silhouette and the challenge that unlocks it. You switch frames only at the garage, never inside an op.
- Speed 100 is today's 8 m/s; armour is max armour; heat rating as the GDD defines it.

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

Three tiers, two picks each, one pick per tier. Tier 1 is open from the start, tier 2 after 1 uplink node, tier 3 after 2. Picks are free and respec is free at the garage. Every pick changes a verb.

| Frame | Tier 1 | Tier 2 | Tier 3 |
| --- | --- | --- | --- |
| Breaker | **Shieldbreaker:** Ram breaks any front shield it hits · **Scrap plow:** Ram drags cubes within 8 m along | **Follow-through:** a Perfect pile-bunker kill refunds half the ATB · **Rubble eater:** a collapse you cause heals 10 armour | **Shoulder block:** Ram into a raised shield drops the block (no weak-point window) · **Double ram:** Ram again within 1 s, double damage |
| Longshot | **Spotter:** while braced, Trace costs half and lasts twice as long · **Perch:** Brace on a roof, +20% damage | **Eviction:** braced shots knock a sniper off its perch · **Cold barrel:** braced, light gun heat halved | **Weak-point shot:** braced hits on an open weak point deal triple · **Rail line:** braced rail shots hit every enemy in a 3 m wide line |

## 10. Economy

- **One currency, scrap.** Sinks: slot alternatives (13, about 1,330, cores included), weapon Mk upgrades (10 weapons, about 1,900, mods included at Mk III), Netsight Mk upgrades (4 abilities × 105 = 420), safehouse armour repair, Bazaar buys. About 3,200 in all, plus repairs for good.
- **Income targets:** a Strike at alert 1 banks 40 to 60 per pilot; an uplink raid 70 to 110; a whole uplink op 150 to 250. Taking all six uplink nodes banks about 1,800 to 2,500, so a pilot owns most of both frames' kits at the finale, and Sweep ops and the endgame fill the rest.
- **Crates:** one per op (section 5), no longer once per climb.
- **Sweep ops pay 60%** at the alert you pick, so they top up a bank without beating the uplink path (about 400 scrap an hour on uplink ops, about 350 on Sweeps at alert 5).

## 11. Co-op

- **The room plays the host's op** at the host's alert. Each pilot brings their own frame, parts, mods and tree, banks their own scrap and keeps their own crate items.
- **An uplink node counts for a pilot present** at its extract when the district is open on that pilot's own map (or the next one after it), and the pilot was alive when the terminal was activated. Friends progress together; a fresh save can't be carried through six uplink nodes.
- **Revive and death:** as the GDD says per raid (revive at wave clears, no revive in wave 5, the team's extract carries a downed pilot). A team wipe ends the op for both.
- **Frames in co-op:** two pilots may pick the same frame; a Breaker up close and a Longshot at range is the intended pair.

## 12. Endgame

- **After the Ministry Core:** the State strikes back. Each time you return to the garage, one liberated uplink node may be **contested** (one in three chance, never two at once), shown on the map with its timer: its district offers a **Hold** sortie (defend the node through four waves; pays a bonus of 1.5× scrap). Ignore it and the node goes back to the State after two more ops; retaking it is a short retry op. Unlocks never go back, and alert stays at its high-water mark.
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

**Content counts (full campaign):** 1 prologue, 6 districts (5 profiles + the finale), 6 uplink nodes, 6 step kinds (Strike, Convoy, Demolition, Safehouse, Bazaar, Salvage yard; Hold in the endgame), 2 frames (2 more later), 12 tree picks, 5 slots, 22 items (10 starters, 12 alternatives), 20 mods, 3 bosses (Juggernaut built; sniper pair and Warden in the backlog), 4 hazard props.

## 14. Build slices (when kr0 moves past the doc stage)

1. **First Light and the garage shell**, with saving to disk (the campaign needs a save file, not a resume code).
2. **The city map and ops** with Strike, Convoy, Safehouse and the uplink raid, on the Undercity profile; alert in place of level.
3. **Frames** Breaker (start) and Longshot (unlock), the frame screen, five slots with alternatives, the Longshot's scope cannon, Mk with mods at Mk III; wear removed.
4. **The Night Bazaar profile, the sniper pair boss,** and the Bazaar and Salvage stops.
5. **Trees.** Runner and Tender later.
6. **Demolition, the other districts, the Warden and props, the endgame.**

## 15. Crew review (2026-11-16)

Game-feel ([report](../../feedback/synthetic/game-feel/2026-11-16-campaign-spec.md)) and exploit-hunter ([report](../../feedback/synthetic/exploit-hunter/2026-11-16-campaign-spec.md)) reviewed the first draft: concerns, no block. Applied: fewer Juggernaut fights (GF-1), real choices on the op map from slice 2 with pay and danger shown (GF-2), the Retry op (GF-3), cheaper repair and a free garage repair (GF-4, EX-6), unlocks spread to uplink node 5 (GF-5), Sweeps at 60% with a chosen alert and a random condition (GF-6, GF-10, EX-1), a staged first visit and a teaching op (GF-7), a test lane and trophies in the garage (GF-8), one op length (GF-9), a visible, optional Hold (GF-11), one crate per op (EX-2), the Salvage yard paying after the next raid (EX-3), co-op uplink node rules (EX-4), a fixed Bazaar stock (EX-5), Patch, pulse and share limits (EX-7, EX-8), Afterimage and Overdrive limits (EX-9), the Breaker's 12 s Ram and a tackle that doesn't open the core (EX-10), absolute armour carry (EX-11), and First Light replays paying nothing (EX-12). Not checked yet: mod numbers, Convoy, Demolition and Hold payouts; they need a sweep once built.

## 16. kr0's marks
- 2026-11-16, thread: "no i liked the core items slot. i think the different frames should have different heavy arm capabilities specific to their play style. like the longshot should probably get a scope on right click with a fun skill like charging shot to optimal for a perfect combo." Applied: the Core slot is back (five slots), each frame's heavy arm plays its own way (Breaker's melee Strike, Longshot's Scope cannon), sections 6 to 8.
- 2026-11-16, Review Desk (sub-20261116033809-131): q-city-map **Yes**; q-frames **Yes**: "players start with breaker. they can unlock the others. frame selection can happen in garage. like risk of rain 2. simplify the loadouts a lot." Applied: sections 3, 6 to 8, 10, 13, 14.
- 2026-11-16, thread: "let's make breaker and longshot the first 2. leave the other 2 for later. i think the different frames should have different items. let's not define things in terms of 'the juggernaut.' let's get rid of 'garage' it should be 'garage' everywhere. lets rename 'crowns' to Uplink nodes everywhere. they are the same towers. simplify." Applied: sections 2 to 9 and every name.

- 2026-11-16, Review Desk: GDD-D125 (frames) **accepted**. GDD-D126 **changed**: "Keep legs slot. Good simplification with mods. Keep the mk upgrades for parts." Applied above: five slots, Mk upgrades kept, mods on top, wear still removed.

## 17. Open for kr0

The five Review Desk calls (q-city-map, q-op-death, q-frames, q-first-light; q-simple-loadout is now ASSET-064), and these smaller ones, each with Claude's default:

- **District names** (lore-writer to propose): default the placeholders above.
- **Armour carries between raids in an op:** default yes; it makes the safehouse matter.
- **Frame move on F:** default yes (Q stays the shoulder).
- **Sweep ops pay full scrap:** default yes, at the current alert.
- **Endgame contested uplink nodes:** default as section 12.
