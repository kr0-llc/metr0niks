# The Foundry Belt: district design (op 2)

Nov 16, 2026 · @kr0 · Status: **proposed**, design only, nothing built. kr0, 2026-11-16: "make the foundry belt op 2. start the design of that level." This is the first new district after First Light. Rules it relies on are in the [campaign spec](2026-11-16-campaign-spec.md) (sections 4 and 5: fixed ops, rest stops, the Strike and Convoy raids) and [GDD-D129](../../decisions/gdd-decisions.md). Names, sizes and numbers are placeholders until kr0 marks them. Older material it builds on: the legacy voxel game's Smelter Row ([level design](../level-design.md)) and the industrial belt in [city planning](../city-planning.md).

## 1. What it is

The State's armour foundry: a belt of furnace halls, slag yards and cooling towers where the security forces' plating is cast, hauled by freight rail and trucked out. It is the Krew's first push beyond the Undercity, and the first place where the raids are not just waves. Everything here runs hot: the furnaces light the sky orange, steam vents and slag spills turn the ground against you, and the tallest things on the map are chimneys that can be brought down.

| | |
| --- | --- |
| Op | 2, unlocked by First Light (op 1); with the Night Bazaar (op 3) it unlocks op 4 |
| Alert | 2 (enemy counts, health, damage and scrap as the GDD's level 2) |
| Route | **Convoy → Safehouse → Strike → Safehouse → Uplink raid** (about 40 minutes with the 17 minute Convoy of [GDD-D132](../../decisions/gdd-decisions.md), proposed; the second rest stop is a checkpoint before the boss) |
| Signature rule | **Furnace draft** (Strike and uplink raid only; the Convoy runs at normal heat): the heavy weapon charges 15% faster, but heat drains 30% slower. A heat-management district: the buff arrives with the pressure |
| Hazard props | Slag vats on iron galleries, ladle cranes, chimney stacks, cooling towers; slag pools |
| New for the player | The first Convoy (a real test), the first Strike, steam and heat as constraints, and a boss that is a team of snipers |
| Boss at the uplink node | **A sniper team** (a stand-in until the real bosses exist): three snipers on the perches round the slag yard, fighting in turn; see section 4 |
| Look | Iron and soot, orange furnace windows, steam, sodium lamps; day to night as the boss lands |

## 2. Layout

One district of about 600 × 480 m (the proposed size for every district), built so each raid uses a different part of it. Heights: street level 0 to 8 m, iron gallery decks about 14 m, hall roofs and catwalks 24 m and up, chimneys to about 60 m.

| Zone | Where (west to east, north to south) | What is there | Used by |
| --- | --- | --- | --- |
| **Scrap yard** | South-west corner | Stacked containers, loading cranes, the freight spur; the Krew's way in | Insertion (uplink raid), Convoy depot |
| **Slag run** | The long south street | An open street; the iron gallery on three legs with its slag vats spans the junction where the run meets the main avenue | Convoy act 1 (weigh-gate, furnace gate, rail crossing), uplink band 2, Strike site 1 |
| **Furnace canyons** | Centre | Seven halls of 3 to 7 m along 3 to 4 m canyons; the tallest roofs; narrow, vertical | Uplink bands 3 and 4, Convoy canyon run and branch, snipers |
| **Smelter yard** | North-west | A walled yard round the old smelter and its chimney stack | Strike site 2; Convoy branch B passes its wall |
| **Cooling towers** | North-centre | Four round towers and a pipe farm; steam | Strike site 3; Convoy plate store and refuel on the north street |
| **Quay** | East edge | A rail loading quay and the slag barge dock | Convoy quay gate and dock, Strike pickup |
| **Control spire** | North-east | The foundry's control tower with the uplink node on top; a clear slag yard at its foot | Uplink terminal, boss arena, band 5; Convoy slag spill on the quay road at its west foot |

**Streets and flow.** A main avenue runs west to east through the canyons; a rail spur and the slag run run along the south. Every zone connects by street and by roof, and a broken chunk can reroute enemies, as everywhere. See the top-down schematic (ASSET-067, https://claude.ai/artifact/1TAheEdgqSRsNqRBadRR5y). The generator keeps the usual checks (a walk from insertion to the uplink, streets wide enough for two mechs, clear floor under the whole 45 m zone) and adds ones for the mission sites (section 4).

## 3. The hazards

- **Slag vats and galleries:** the iron gallery over the slag run carries four vats on three legs. Break the legs and it falls as a collapse; a vat that lands spills a 4 × 4 m pool of molten slag for 8 s (25 damage a second to enemies and their tick drones, 10 to mechs, +8 heat a second to a mech in it); pools never hurt the Convoy truck or block the pickup route. Slag lights the street at night. These rules are in [the backlog](../backlog.md) (hazard props) and need building.
- **Chimney stacks:** a chimney falls when its base breaks, across the canyon below it: rubble blocks the street and makes a bridge to the next roof.
- **Steam vents (a mechanic, kr0 2026-11-16):** periodic jets in the cooling towers and pipe farm. A jet hides a mech standing in it from a sniper's lock for 2 s and from enemy sight at range (guards lose you; Trace still shows them), with a readable cue (a hiss and a white warning plume) 1 s before each jet, then 4 s of steam, then 6 s of calm. Steam never hides the Convoy truck, and a steam jet vents heat: a mech standing in one sheds 10 heat a second. It is a place to hide, to cool down and to plant quietly, and the snipers' perches are mostly above the steam.
- **Heat (Furnace draft):** the heavy weapon charges 15% faster, so Perfects come quicker, but heat drains 30% slower: a heavy-firing Breaker runs out of room fast, and vents, the Cryo parts and a Longshot's cool aim matter more here than anywhere before. Dz33's briefing leads with the buff. The two numbers need a heat sweep (the plan has no baseline yet).

## 4. The three raids in this district

### Convoy (op 2, raid 1): "Get the plate out"

A Krew truck has to cross the whole foundry: out of the scrap yard empty, loaded with stolen armour plate at the plate store halfway, and out by barge from the quay. kr0, 2026-11-16: "The convoy mission should be relatively long and interesting like overwatch escort mission. We're expecting like at least 15-20 minutes with different stops etc." This is [GDD-D132](../../decisions/gdd-decisions.md) (Proposed: kr0 asked for the length; the stops, the route and every number are the architect's), which replaces the 450 m, 6 to 8 minute Convoy of [GDD-D129](../../decisions/gdd-decisions.md).

**Kept from D129:** the truck moves at 3 m/s only while a living mech is within 20 m (its lamp is cyan while it moves and amber while held; a ground ring shows the 20 m), never rolls back, has armour (600 x the alert scale), enemies prefer it, and collapses, slag and mechs never hurt it. Ambush drops pause while it is stopped. A mech's death resumes at the last checkpoint. Normal heat rules: the Furnace draft starts in the Strike.

**The route** (about **1,300 m** on the short branch, about 1,430 m on the long one, against 450 m before): a serpentine that crosses the district three times, west to east along the **slag run**, east to west along the **avenue through the furnace canyons**, west to east along the **north street** under the cooling towers, then down the **quay road** past the control spire's foot to the **quay**. It shares streets with the Strike (site 1 is the gallery on the run) and the uplink raid (bands 2 to 4, the slag yard's west edge): only one raid plays at a time, and each raid draws its own layout. The city-planner redraws [city planning](../city-planning.md) section 12's route to this.

**Three acts.** Act 1, **the run** (stops 0 to 3): drones and walkers; a drop every 40 s. Act 2, **the canyons** (stops 4 to 7): the first **Bulwark**, **roof snipers** on the hall roofs and tick packs join; a drop every 35 s. Act 3, **the quay** (stops 8 to 10): everything, and the alert's **Elite** at the last load; a drop every 30 s. Every cleared stop gives a **15 s lull** with no drops, and two stops are rests (the load-out and the refuel), so the raid breathes between fights.

| # | Phase | Where (section 12 coordinates, approximate) | What happens | Good team | Player moment |
| --- | --- | --- | --- | --- | --- |
| 0 | **Load-out** (rest) | Depot, scrap yard (88, 66) | No enemies. Dz33's briefing, the route on Netsight with every stop marked. The truck starts when a pilot holds E 2 s at the cab, or after 45 s | 0:45 | "We know the road" |
| 1 | **Weigh-gate: take the plaza** (contested capture) | Slag run, x 150 (50 m out) | The State holds the scale house: a full wave-1 garrison. The truck rolls to the plaza edge and waits until a mech has stood **15 s** in the 12 m capture ring with no enemy in it (an enemy in the ring freezes it; it never drains). Then the barrier lifts | 1:35 | "Push in, plant the flag, wave the truck through" |
| 2 | **Furnace gate under the gallery** | Slag run, x 150 to 330; the gate at x 200 under the gallery | A light garrison at the gate (hold E **3 s**), two flank ambushes on the run. The **ladle crane** swings containers over the lane: shoot the hook to drop one on the ambush as a collapse. The gallery itself stays up (its collapse is the Strike's) | 1:30 | "The crane did the work" |
| 3 | **Rail crossing** (held control) | Where the run meets the spur, x 350 | A freight train stands across the lane and cannot be passed or shot. The **signal box** is across the tracks, about 35 m from the parked truck: hold its 8 m ring for **30 s** (an enemy in the ring pauses it) while two half-waves come down the spur from both ends. The train is shunted away (8 s) and the barrier lifts | 1:30 | "One of us holds the box, one holds the truck" |
| 4 | **Canyon run** (ambush) | East along the run to the spine (x 416), north 50 m, then west along the avenue through the canyons to x 200 | Act 2 begins. Walkers drop off the hall roofs in a pincer, the first **Bulwark** stands in the avenue ahead, a roof sniper paints the truck from the halls. The truck keeps moving if someone stays with it | 2:10 | "The canyon closed on us and we kept it rolling" |
| 5 | **The branch** (team choice) | Avenue at x 200 | The truck stops at a fork; Netsight shows both lanes and their threat; standing 2 s in a lane's entry ring picks it. **A, the canyon street** (about 190 m north between the halls, 24 m wide): short, a heavy ambush with tick packs and a roof sniper on both sides. **B, the west road** (about 330 m: on west past the smelter yard wall, north, then back east on the north street): open sightlines, lighter drops, a **supply pod** halfway | A 1:50, B 2:20 | "We chose the fight" or "we chose the long way and it paid a pod" |
| 6 | **Plate store** (loading hold) | North street, x 260, a hall's loading bay on the south side, the cooling towers across the street | The truck stands **75 s** under a gantry crane while the plate is loaded (the bar fills only while a mech is within 20 m). Three waves come from the pipe farm, the towers and the roofs. Steam jets across the street hide a mech, never the truck | 1:35 | "We held the truck still under fire and it came out heavy" |
| 7 | **Refuel at Spooky J's cache** (rest) | North street at the east lane, x 384 | **40 s**, no drops. A **repair pod** lands; the truck regains **30%** of its armour. A Dz33 line: the last stretch is hot | 1:20 | "Breathe, patch up, look at the quay" |
| 8 | **Slag spill** (clear the lane) | Quay road, x 440, z about 230, below the control spire's west yard | Act 3 begins. A ladle on the spire's yard tips and a slag spill crusts across the lane (about 24 m). Break the **three quench valves** on the pipe along the road (spread over about 40 m); the lane crusts and clears 8 s after the last. Drops land from the spire side. The spill never hurts the truck | 1:30 | "Shoot the valves, watch it steam and harden" |
| 9 | **Quay gate** | Quay road meets the rail band, x 480, z 160 | A full garrison with a Bulwark; hold E **3 s** | 1:30 | "Last door" |
| 10 | **Dock defence** (overtime) | Dock, x 552, z 104 | The truck unloads onto the barge for **90 s**. The bar fills only while a mech is within 20 m and pauses while an enemy is within **10 m** of the truck. At **80%**, **LAST LOAD**: the final surge (wave-3 sized, with the alert's Elite) and a drop every 20 s until the bar is full. Then the extraction point lights beside the dock | 2:15 | "Overtime, every enemy on the truck, and we hold" |
| | **Total** | about 1,300 m (A) | | **17:30** (B 18:00) | |

**Timing budget (good team of two, branch A).** Driving 1,286 m at 3 m/s is 7:09; the truck held about 10% of its moving time adds about 0:45; the stops (load-out 45 s, capture 75 s, gate 25 s, signal box 75 s, branch fight 45 s, loading 75 s, refuel 40 s, spill 45 s, quay gate 50 s, dock 105 s) add about 9:40. A sharp team that never loses the truck finishes in about 15 minutes; a team that keeps getting pulled off it, or resumes once, takes 20 or more.

**Route strip** (minutes are cumulative for a good team on branch A):

```
 ACT 1: THE RUN                         ACT 2: THE CANYONS                                  ACT 3: THE QUAY
 0:00      0:45      2:20     3:50     5:20        7:30     9:20       10:55     12:15      13:45     15:15    17:30
 [DEPOT]---[WEIGH]---[FURN]---[RAIL]---canyon run--[FORK]---A canyon---[PLATE]---[REFUEL]---[SPILL]---[QUAY]---[DOCK]=>extract
  rest     capture   gate+    signal   ambush,      choose  \--B west--/ load 75s  rest 40s   valves    gate     unload 90s
  45s      15s ring  crane    box 30s  Bulwark,     2s ring   road +0:30                                         LAST LOAD 80%
  SW yard  run x150  run x200 run x350 sniper       av. x200            north st  north st   quay rd   quay     dock
 |-- 50m --|- 200m (incl. gate) -|- 332m -----------|- 190m (B 330m) -|-60m-|-120m-|- 135m --|- 110m -|- 90m -|
```

- **It is a real test** (kr0, 2026-11-16: "let convoy be a real test"): garrisons are full wave-1-sized at alert 2, the stay-near rule is never softened, and each leg carries its set ambushes. The fairness: every cleared stop is a **checkpoint** (a death resumes there) and repairs the truck 10%; the refuel repairs 30%; if the **truck is destroyed** the raid resumes at the last checkpoint with the armour it had there, at most **2 times** a raid, and only the third loss loses the raid. A 17 minute raid cannot hang on one mistake.
- **Co-op roles.** An **anchor** keeps the ring and soaks for the truck (enemies prefer it; a Breaker's Ram clears walkers out of the lane), and a **point** runs ahead to capture, hold the controls and kill the roof snipers (a Longshot's Scope). Every stop puts its control 30 to 45 m from the parked truck (the capture ring, the gate controls, the signal box, the valves), so a pair splits and has to talk; a solo pilot does both in turn, since the truck is parked at a stop anyway.
- **Readability.** Each stop has its own signal: the capture ring fills cyan and freezes red when contested; gates are red while locked and cyan when open; the signal box ring shows a 30 s dial; the plate store shows a loading bar over the truck; the valves glow white until broken; the dock bar turns pink at the last load. The route ahead is drawn on the ground in faint cyan and on Netsight, with the next stop's icon.
- **Reward:** normal scrap (a long raid with many kills), plus the delivery bonus of **80 x the alert scale** (was 40); the plate is why the Krew wants it.

### Strike (op 2, raid 3): "Three charges"

Three guarded compounds, planted in any order, then out through the pickup at the quay's west end:

1. **Ladle gantry (the slag run):** the iron gallery itself, the first site by design: a light garrison and **no sniper**, and Dz33 narrates the alert and the response the first time a guard sees you. Charge the legs; the gallery falls on the run and the garrison under it, and spills slag pools for 8 s each.
2. **Smelter yard (north-west):** the old smelter's chimney. Charge the base; the chimney falls across the north canyon and opens a roof route to the cooling towers. A walled yard, a garrison of walkers, a gate.
3. **Cooling towers (north-centre):** a pipe farm and four round towers; plant at the pump house. Steam jets, a Bulwark pair and a roof sniper: the hardest site. It has **two ways in**: over the roofs if the chimney fell, or through the east service tunnel, so no order is forced.

- **The pickup point** lights at the quay's west end after the last charge; one final response drops once. Total 6 to 8 minutes.
- **What it teaches:** choosing an order, being quiet or loud (Blackout on a garrison, Decoy to pull guards off), using the city to do the work. **Quiet pays:** +15 scrap for each site planted without raising the alert, on top of the +25 per charge; a second alert at one site doubles its response.

### Uplink raid (op 2, raid 4): "The control spire"

The GDD's raid: four waves climbing the five bands, then the terminal, the boss and the zone.

| Band | Zone | What the player sees |
| --- | --- | --- |
| 1 | Scrap yard (insertion) | Containers, cranes, freight cars; wave 1 lands in sight |
| 2 | Slag run | The long street under the gallery (rebuilt if the Strike took it down: each raid draws a new layout) |
| 3 | Furnace canyons | Narrow, vertical, snipers on the roofs |
| 4 | Gantry decks and pipes | Iron decks at 14 m; collapses everywhere |
| 5 | Control spire podium | The open slag yard at the foot of the spire |

- **The boss: a sniper team** (kr0, 2026-11-16: "let's get teams of snipers for now. reuse other bosses"). A stand-in until the real bosses exist, built from the sniper that already plays. Three snipers land on the perches round the **slag yard** at the foot of the control spire (hall roofs and the gantry, 25 to 45 m up), each with two thirds of a sniper's health (scaled to alert 2) and 9 cubes; they **fire in turn** so one is always telling, **never perch within 8 m of each other**, and hop to a new perch every 6 to 9 s. **Killing all three** is the boss: the charge trickle and the extract wait for it, as for any boss. A perch is a structure: bring the gantry down (its legs, or a charge from the Strike's lesson) and the sniper falls with it. The Mag-winch yanks one off its perch; a Longshot's Scope cannon and Brace are made for this; a Breaker has to climb with jets or collapse the roof. Steam jets in the yard hide a mech from a lock for 2 s: the team's counterplay. The slag yard is a clear podium of at least 94 m square (the 45 m zone plus room to run) ringed by ladle pits; the team lands at the activation as the boss does (GDD).
- **Wave notes at alert 2:** drones, walkers, an Elite on wave 3, snipers on the hall roofs, tick packs, one Bulwark from wave 4, as the GDD's table. Bulwarks are strong in the narrow canyons: a good place to learn to flank.

## 5. Look

Follows [the art bible](../../art/bible.md) and the ink look; this district's own palette:

- **Day:** hazy sky over iron-grey and soot, rust-red brick and sodium lamps already lit in the halls (the furnaces never go out), steam plumes.
- **Night (after the uplink is activated):** orange furnace windows, slag glow, neon only on the Krew's side (pink and cyan tags on the truck, the charges, the gates the player holds). State red on the garrison and the gate lights; never on the Krew.
- **Building kinds** (new, for the generator's palette): foundry hall (iron grey, orange windows, sawtooth roofs), smelter (brick, chimney), cooling tower (pale concrete, steam), gantry (rusted iron), control spire (State annex grey-violet with a red stripe and the dish-and-light uplink tower on top).
- **Readability:** orange is everywhere here (windows, lamps, slag), so each thing that matters gets its own signal: a **slag pool** has a white-hot pulsing rim and a hiss; a **gate** is red while locked and cyan when open, with a ring that fills while E is held; a **charge** has a pink ring, a fuse countdown and a blast ring on the ground; the **truck** has a cyan lamp (moving) or amber (held). Steam never hides the truck. A 40 m capture mock comes before any art.

## 6. What has to exist (for the planning, not decided here)

- **Generator:** a Foundry profile (building kinds and heights above, the three levels, a larger grid); the mission-site placement (three Strike sites, the Convoy route of about 1,300 m with its two-lane branch, eight stop plazas, the depot and the dock, [GDD-D132](../../decisions/gdd-decisions.md); the pickup); checks that each site is reachable by street and by roof and that the Convoy route is wide enough for a truck and two mechs; nav bake for a larger grid. *(Technical decisions go to the TDD.)*
- **Sim:** the Convoy truck, its stop kinds (capture, gate, held control, branch, loading hold, refuel, spill, dock with the last load), acts and checkpoints, the Strike charges, garrisons and alert and response (GDD-D129); slag pools and the slag-vat prop; the guarded-site AI (patrol, alert, call a response).
- **Art:** concept sheets for the foundry exterior, the canyon, the gallery with its vats, the control spire and uplink tower, the truck, the gate frames and the charge prop (art-director, then critic); building meshes for the new kinds (tech-artist); the day and night palettes for this district.
- **Lore:** who owns the foundry (see below), a briefing line from Dz33 and Spooky J, and the uplink node's entry (`place.extraction-point`) reused.

## 7. Tuning targets

| Raid | Length | What a good player feels |
| --- | --- | --- |
| Convoy | 15 to 20 min, about 17:30 for a good team of two on branch A (18:00 on B); a sharp team about 15; at most 2 truck resumes ([GDD-D132](../../decisions/gdd-decisions.md), proposed) | "Every stop asked something new, we split and rejoined round the truck, and the last load at the dock was overtime" |
| Strike | 6 to 8 min | "I planned the order and the quiet ones paid off" |
| Uplink raid | 8 to 10 min | "The slag made the boss fight move" |
| Whole op | about 40 min with the two rest stops | Scrap income about 220 to 350 per pilot (the spec's 150 to 250 plus the longer Convoy's kills and its 80 delivery; the economy needs a look once built) |

## 8. Game-feel review (2026-11-16)

[Report](../../feedback/synthetic/game-feel/2026-11-16-foundry-belt-district.md): concerns, no block. Applied: a second Safehouse before the boss (GF-1), onboarding phased one idea at a time and the Furnace draft only from the Strike on (GF-2, GF-6), a quiet bonus and an alternate way into site 3 (GF-3, GF-4), a different boss attack so op 2 is not First Light again (GF-5), the gallery collapse kept for the Strike (GF-7), the Convoy near rule at 20 m with a ring and lamp, drops that pause while stopped, a retry from the last gate (GF-8, GF-9), readability signals (GF-10) and a fixed route (GF-12). Not checked: heat baselines, real feel, co-op scaling.

## 9. kr0's answers (2026-11-16, thread)

1. **The foundry is State owned** (with megacorp contractors as colour). The garrison wears State red; one line for the lore-writer.
2. **Steam is a mechanic** (section 3).
3. **Op 2 gets a different boss: a team of snipers**, and other bosses are reused for now (see the campaign spec's boss table).
4. **Sweeps stay minimal** for now (the campaign spec, section 4).
5. **The Convoy is a real test** (section 4).

## 10. Still open

- **Heat rule:** "the heavy charges 15% faster, heat drains 30% slower" starts in the Strike and the uplink raid; it needs a sweep once built.
- **Names:** weigh-gate, furnace gate, rail crossing, quay gate, ladle gantry, smelter yard, cooling towers, control spire are working names; so are the Convoy's plate store, signal box, quay road and Spooky J's cache.
- **The 15 to 20 minute Convoy** ([GDD-D132](../../decisions/gdd-decisions.md), proposed): kr0's questions are in the [build plan](2026-11-16-foundry-belt-build-plan.md) section 16 (13 to 18).
- **Sniper team numbers** (three snipers, two thirds health, fire in turn, 8 m apart) are Claude's, taken from the old sniper pair; they need a sweep.
