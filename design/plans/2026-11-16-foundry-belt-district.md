# The Foundry Belt: district design (op 2)

Nov 16, 2026 · @kr0 · Status: **proposed**, design only, nothing built. kr0, 2026-11-16: "make the foundry belt op 2. start the design of that level." This is the first new district after First Light. Rules it relies on are in the [campaign spec](2026-11-16-campaign-spec.md) (sections 4 and 5: fixed ops, rest stops, the Strike and Convoy raids) and [GDD-D129](../../decisions/gdd-decisions.md). Names, sizes and numbers are placeholders until kr0 marks them. Older material it builds on: the legacy voxel game's Smelter Row ([level design](../level-design.md)) and the industrial belt in [city planning](../city-planning.md).

## 1. What it is

The State's armour foundry: a belt of furnace halls, slag yards and cooling towers where the security forces' plating is cast, hauled by freight rail and trucked out. It is the Krew's first push beyond the Undercity, and the first place where the raids are not just waves. Everything here runs hot: the furnaces light the sky orange, steam vents and slag spills turn the ground against you, and the tallest things on the map are chimneys that can be brought down.

| | |
| --- | --- |
| Op | 2, unlocked by First Light (op 1); with the Night Bazaar (op 3) it unlocks op 4 |
| Alert | 2 (enemy counts, health, damage and scrap as the GDD's level 2) |
| Route | **Convoy → Safehouse → Strike → Uplink raid** (about 25 minutes) |
| Signature rule | The furnaces make everything run hot: heat drains 30% slower, and the heavy weapon charges 15% faster (a heat-management district) |
| Hazard props | Slag vats on iron galleries, ladle cranes, chimney stacks, cooling towers; slag pools |
| New for the player | The first Convoy and the first Strike; the first rest stop; the first time heat is the constraint |
| Boss at the uplink node | The Juggernaut, in a slag arena: its slams spill slag |
| Look | Iron and soot, orange furnace windows, steam, sodium lamps; day to night as the boss lands |

## 2. Layout

One district of about 600 × 480 m (the proposed size for every district), built so each raid uses a different part of it. Heights: street level 0 to 8 m, iron gallery decks about 14 m, hall roofs and catwalks 24 m and up, chimneys to about 60 m.

| Zone | Where (west to east, north to south) | What is there | Used by |
| --- | --- | --- | --- |
| **Scrap yard** | South-west corner | Stacked containers, loading cranes, the freight spur; the Krew's way in | Insertion (uplink raid), Convoy depot |
| **Slag run** | The long south street | An open street; the iron gallery on three legs with its slag vats spans the junction where the run meets the main avenue | Convoy route and gate 2, uplink band 2, Strike site 1 |
| **Furnace canyons** | Centre | Seven halls of 3 to 7 m along 3 to 4 m canyons; the tallest roofs; narrow, vertical | Uplink bands 3 and 4, Convoy checkpoint 2, snipers |
| **Smelter yard** | North-west | A walled yard round the old smelter and its chimney stack | Strike site 2 |
| **Cooling towers** | North-centre | Four round towers and a pipe farm; steam | Strike site 3 |
| **Quay** | East edge | A rail loading quay and the slag barge dock | Convoy dock, Strike pickup |
| **Control spire** | North-east | The foundry's control tower with the uplink node on top; a clear slag yard at its foot | Uplink terminal, boss arena, band 5 |

**Streets and flow.** A main avenue runs west to east through the canyons; a rail spur and the slag run run along the south. Every zone connects by street and by roof, and a broken chunk can reroute enemies, as everywhere. See the top-down schematic (ASSET-067, https://claude.ai/artifact/1TAheEdgqSRsNqRBadRR5y). The generator keeps the usual checks (a walk from insertion to the uplink, streets wide enough for two mechs, clear floor under the whole 45 m zone) and adds ones for the mission sites (section 4).

## 3. The hazards

- **Slag vats and galleries:** the iron gallery over the slag run carries four vats on three legs. Break the legs and it falls as a collapse; a vat that lands spills a 4 × 4 m pool of molten slag for 8 s (25 damage a second to enemies, 10 to mechs, +15 heat a second to a mech in it). Slag lights the street at night. These rules are in [the backlog](../backlog.md) (hazard props) and need building.
- **Chimney stacks:** a chimney falls when its base breaks, across the canyon below it: rubble blocks the street and makes a bridge to the next roof.
- **Steam vents:** periodic jets in the cooling towers that hide a mech from a sniper's lock for 2 s. A readable cue 1 s before each. *(An idea, not yet a rule.)*
- **Heat:** with the signature rule, a heavy-firing Breaker runs out of room fast; vents, the Cryo parts and a Longshot's cool aim matter more here than anywhere before.

## 4. The three raids in this district

### Convoy (op 2, raid 1): "Get the plate out"

A Krew truck loaded with stolen armour plate has to reach the quay. Route (about 450 m): **depot** at the scrap yard gate → along the slag run → **checkpoint 1: the weigh-gate** (a State scale house, small garrison) → along the run to **checkpoint 2: the furnace gate** (under the gallery where the run meets the avenue: a garrison on the roofs shoots down) → up the avenue through the canyons → **checkpoint 3: the rail crossing** (a barricade across the spur; a freight train blocks it until the gate control is held) → **checkpoint 4: the quay gate** → the **dock**. The truck moves only while a mech is within 15 m (GDD-D129).

- **What it teaches:** stay near the objective, clear a gate, hold E at a control, an ambush from above. It is the first non-wave raid, so it is gentle: a half-wave garrison at each gate, one ambush per segment, no Bulwarks until checkpoint 3.
- **Set pieces:** at checkpoint 2 the gallery's vats hang over the gate: a Breaker or a Longshot can bring the gallery down on the garrison. The train at checkpoint 3 cannot be passed or shot: the gate control has to be held for 3 s while a wave rolls in.
- **Reward:** normal scrap plus the delivery bonus; the truck's plate is why the Krew wants it.

### Strike (op 2, raid 3): "Three charges"

Three guarded compounds, planted in any order, then out through the pickup at the quay's west end:

1. **Ladle gantry (the slag run):** the iron gallery itself. Charge the legs; the gallery falls on the run and the garrison under it, and spills slag across the street (a barrier for the rest of the raid). A roof sniper on the hall behind it.
2. **Smelter yard (north-west):** the old smelter's chimney. Charge the base; the chimney falls across the north canyon and opens a roof route to the cooling towers. A walled yard, a garrison of walkers, a gate.
3. **Cooling towers (north-centre):** a pipe farm and four round towers; plant at the pump house. Steam jets, a Bulwark pair and a roof sniper: the hardest site, so most players take it last.

- **The pickup point** lights at the quay's west end after the last charge; one final response drops once. Total 6 to 8 minutes.
- **What it teaches:** choosing an order, being quiet or loud (Blackout on a garrison, Decoy to pull guards off), using the city to do the work.

### Uplink raid (op 2, raid 4): "The control spire"

The GDD's raid: four waves climbing the five bands, then the terminal, the boss and the zone.

| Band | Zone | What the player sees |
| --- | --- | --- |
| 1 | Scrap yard (insertion) | Containers, cranes, freight cars; wave 1 lands in sight |
| 2 | Slag run | The long street under the gallery (rebuilt if the Strike took it down: each raid draws a new layout) |
| 3 | Furnace canyons | Narrow, vertical, snipers on the roofs |
| 4 | Gantry decks and pipes | Iron decks at 14 m; collapses everywhere |
| 5 | Control spire podium | The open slag yard at the foot of the spire |

- **The boss arena:** the **slag yard** at the foot of the control spire, a clear podium of at least 94 m square (the 45 m zone plus room to run) ringed by ladle pits and a gantry. The Juggernaut lands 18 m from the terminal as the GDD says; its pillar slams here spill **slag pools** (this district's twist on the boss), so the zone is never a safe flat floor for long.
- **Wave notes at alert 2:** drones, walkers, an Elite on wave 3, snipers on the hall roofs, tick packs, one Bulwark from wave 4, as the GDD's table. Bulwarks are strong in the narrow canyons: a good place to learn to flank.

## 5. Look

Follows [the art bible](../../art/bible.md) and the ink look; this district's own palette:

- **Day:** hazy sky over iron-grey and soot, rust-red brick and sodium lamps already lit in the halls (the furnaces never go out), steam plumes.
- **Night (after the uplink is activated):** orange furnace windows, slag glow, neon only on the Krew's side (pink and cyan tags on the truck, the charges, the gates the player holds). State red on the garrison and the gate lights; never on the Krew.
- **Building kinds** (new, for the generator's palette): foundry hall (iron grey, orange windows, sawtooth roofs), smelter (brick, chimney), cooling tower (pale concrete, steam), gantry (rusted iron), control spire (State annex grey-violet with a red stripe and the dish-and-light uplink tower on top).
- **Readability:** the gates, charges and the truck must read from 40 m in ink and haze: a lit gate frame, a charge with a pink ring, a truck with a cyan lamp.

## 6. What has to exist (for the planning, not decided here)

- **Generator:** a Foundry profile (building kinds and heights above, the three levels, a larger grid); the mission-site placement (three Strike sites, the Convoy route graph with four gates, the pickup and the dock); checks that each site is reachable by street and by roof and that the Convoy route is wide enough for a truck and two mechs; nav bake for a larger grid. *(Technical decisions go to the TDD.)*
- **Sim:** the Convoy truck, the gates and holds, the Strike charges, garrisons and alert and response (GDD-D129); slag pools and the slag-vat prop; the guarded-site AI (patrol, alert, call a response).
- **Art:** concept sheets for the foundry exterior, the canyon, the gallery with its vats, the control spire and uplink tower, the truck, the gate frames and the charge prop (art-director, then critic); building meshes for the new kinds (tech-artist); the day and night palettes for this district.
- **Lore:** who owns the foundry (see below), a briefing line from Dz33 and Spooky J, and the uplink node's entry (`place.extraction-point`) reused.

## 7. Tuning targets

| Raid | Length | What a good player feels |
| --- | --- | --- |
| Convoy | 6 to 8 min | "I kept the truck alive by staying close and using the gallery" |
| Strike | 6 to 8 min | "I planned the order and the quiet ones paid off" |
| Uplink raid | 8 to 10 min | "The slag made the boss fight move" |
| Whole op | about 25 min with the rest stop | Scrap income 150 to 250 per pilot (the spec's economy) |

## 8. Open for kr0

- **Who owns it:** the State's own foundry (the default here, with megacorp contractors) or a megacorp's? It changes the garrison skins and one line of lore (lore-writer).
- **Heat rule:** "heat drains 30% slower, the heavy charges 15% faster" (default) or a pure handicap.
- **Steam vents** as a mechanic, or only as dressing.
- **Difficulty of the first Convoy:** gentle (default) or a real test.
- **Names:** weigh-gate, furnace gate, rail crossing, quay gate, ladle gantry, smelter yard, cooling towers, control spire are working names.
