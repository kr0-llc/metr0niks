# Metr0niks city planning

Nov 2, 2026 · city-planner, for kr0 · Source of truth for city layout in Metro Lab (`unity/Assets/MetroLab/`, plan on `BOARD.md`). Everything here is **proposed** until kr0 accepts it; names without a lore id are in `design/proposals.md`. Not a GDD rule.

kr0's asks (2026-11-02): controls in Metro Lab to explore generation settings; highways and train lines that connect instead of stopping; defined building types (hospitals, tech conglomerate towers, cybernetic factories); ink look, cyberpunk, dystopian. Round 1 marks (`feedback/human/2026-11-02-megacity-concepts-r1.md`): a Manhattan-size city, more inner-city slums, the Undercity as the very bottom of society, larger factory and power/data districts, the precinct as the base government units deploy from.

**The city's logic.** The government built the core, the ceremonial avenue and the highways, for control: the highways bypass the core, and only the avenue and one rail line reach the plaza. Corporations built the spires, factories and data centres, for profit, along the highways and the rail. Everyone else lives in the megablocks, in the slums pressed against the spires' backs, and in the Undercity under every viaduct. Read it from the map: wide, empty, red-lit roads around power; dense, trash-strewn, pink-tagged sprawl under the concrete.

## 1. Scale

All numbers use the **8 m mech** as the unit. The macro walk is unchanged: 8 m cells, 10 m clear headroom, at most 4 m climb per cell, so every ramp below is walkable.

**City extent.** The city is a rectangle, length L along the avenue and width W across it, both multiples of 256 m. Today's `MetroPlan.Size` const becomes `SizeX`, `SizeZ` (and `NX`, `NZ` cells).

| Preset | L x W | Area | Note |
| --- | --- | --- | --- |
| Legacy size | 1536 x 1536 | 2.4 km² | Today's size; with every new system off it is today's city and goldens |
| **Default** (kr0, 2 Nov: "the scale could be larger") | 2560 x 2560 | 6.6 km² | Room for a 6 m mech and 4 crew; the 600 m slum ring, core, bases and campuses fit without relaxed rules |
| District | 3072 x 2048 | 6.3 km² | Two interchanges |
| Manhattan | 6144 x 2304 | 14.2 km² | A Manhattan-like island strip (Manhattan itself is about 21.6 x 3.7 km); three interchanges |

**Network scales with size:** one stacked interchange per 3072 m of length (rounded up), joined to each other by a trunk highway at 24 m; one government core (one capital) placed in the middle third of L; one Xenu Spire cluster per 2 km of length; one extra El cross line per 1536 m of length; one metro line per 1536 m of width or length, at most 4.

**Streaming stays in budget at any size.** Voxel chunks stream within 320 m of the camera as today, so live chunks (about 65 to 85) and chunk triangles do not grow with the city. The plan arrays grow (Manhattan: 768 x 288 cells, under 3 MB). The far skyline must not draw one box per lot past 1536 m: lots are merged per 512 m tile into one mesh (roof heights quantised to 8 m), and fog closes at 3 km. Budget at every preset: plan at most 200 ms (Legacy), 1000 ms (Manhattan); at most 1.5 M triangles and 60 fps at 1080p.

**Layer cake.**

| Layer | Deck top (m) | Underside (m) | What runs there |
| --- | --- | --- | --- |
| Metro | -24 | (underground) | Metro lines; seen as portals, vents and station entrances |
| Ground | 0 | | Arterials, locals, alleys, trams, the mech |
| Highway | 24 | 20 | Highway legs, trunk, ramps; interchange deck 1 |
| Elevated rail (the El) | 40 | 36 | El lines, stations, depot deck; the avenue viaduct rises from 32 to 40 |
| Canyon crossing | 72 or 96 | 68 or 92 | The highway leg that crosses the avenue; interchange decks 3, 4 |
| Sky bridges | 120 to 320 | | Avenue sky bridges (unchanged) |

Lines on different layers keep at least 12 m between deck tops where they cross; lines on one layer meet only at a junction. A highway leaves 20 m under it; the El clears highway traffic (24 + 6 m vehicles + 6 m gap = 36).

## 2. Networks

Every highway and rail line is a **path of nodes** and may end only at: the city edge (a portal), a junction, an interchange, a terminal station, a depot or a tunnel portal. Never a dead end in the air. Lines are axis-aligned runs joined by 90 degree bends (ring arcs, integer r-squared tests).

| Kind | Width (m) | Layer | Grade (max) | Bend radius | Supports |
| --- | --- | --- | --- | --- | --- |
| Highway leg / trunk | 32 | 24 cruise | 1:4 | 104 | 8 x 8 m pillars every 48 to 64 m |
| Highway ramp | 16 | 24 to 0 | 1:4 | straight | Solid wall, lands on an arterial |
| Arterial | 24 (32 under a highway) | 0 | flat | | |
| Local | 16 | 0 | flat | | |
| Alley | 8 | 0 | flat | | Only in slum, Undercity and market blocks |
| El line | 12 (2 tracks) | 40 | 1:16 | 64 | 4 x 4 m pillars every 48 m |
| El station | 24 x 96 (junction 48 x 96) | 40 | flat | | Platform hall, stair tower to the street |
| Metro line | 6 m tunnel | -24 | any | any | Stations every 256 to 384 m, 2 street kiosks each |
| Tram loop | 8, arterial median | 0 | flat | 24 | Wire masts every 24 m |

**Highways.** Four legs leave each stacked interchange, one per deck, so it is a real 4-level junction: **West** leaves deck 1 (24 m) at the bottom arc's west end; **East** leaves deck 2 (48 m) at the top arc's east end and ramps to 24; the **canyon leg** (facing the avenue band) leaves the upper deck of its arc (72 or 96 m), holds that height over the avenue and both walls plus 64 m, piercing the wall towers through a 32 x 16 m portal, then ramps to 24; the **far leg** leaves the lower deck and settles at 24. Each leg runs to the city edge or, at larger sizes, becomes the **trunk** to the next interchange. Ramp pairs every 384 to 512 m, the first at least 192 m from the interchange. The ground under any highway is a 40 m arterial (the frontage road; 32 m in Legacy). No highway over the plaza disc or the plaza zone (288 m half-size) or along the avenue: interchange placement redraws x (at most 40 tries) until the canyon leg is at least 216 m from the plaza centre; failing that, the canyon leg bends (R 104) and ends at the west or east leg in a T junction at 24 m.

**El rail.**
- **Line 1, the Avenue line:** the avenue viaduct raised to 40, from the city edge along the avenue's tail and down the canyon to the **Plaza terminal** spanning the plaza mouth (buffer stops, a red government checkpoint at the stairs). The only rail into the core.
- **Line 2, the Cross line** (and one more cross line per 1536 m of L): perpendicular to Line 1, edge to edge, at least 64 m from either avenue end and from any interchange square; it meets Line 1 at the **Junction station** over the avenue (both lines at 40 m) and passes over every highway.
- **Line 3, the Freight line** (off by default): from the depot along the Foundry Belt to a junction or the edge, serving every factory and the power plant.
- **Depot:** an elevated yard deck at 40 m, 128 x 192 m, 6 sidings, shed roof 64 m, joined to an El line by a junction; slum or market fills the ground under it.
- **Stations** every 256 to 448 m on each line, at least 128 m apart, always over an arterial, each with a stair tower.

**Metro.** M1 runs under the avenue axis to **Central** under the plaza; other lines cross it at transfer stations and run edge to edge. Each station has two 16 x 8 m stair kiosks (cyan sign panel) on street cells; a vent stack every 192 m.

**Trams.** Closed loops round a 2 x 2 group of arterial blocks in residential zones, so they never dead-end; a stop under any El station they meet.

**Junctions and spacing.** Highway meets highway only at an interchange or a T junction; highways cross over arterials and locals; ramps land only on arterials, 384 m apart on a leg. The El crosses over highways; El meets El only at a junction station, junctions 384 m apart. Metro passes under everything. Tram loops 192 m apart.

## 3. Districts and zoning

A **zone map** of 128 m tiles is laid after the networks and before the lots. Each tile takes one zone by integer score (weights in section 7; d = Chebyshev metres from the plaza centre, scaled 0..1000 at the farthest corner).

| Zone (proposed names) | Where and why | Height band | Wealth / surveillance |
| --- | --- | --- | --- |
| Government core (Ministry Core) | Plaza, avenue walls, ring: d under the core radius (384 m) | 160 to 416 m | High / highest |
| Corporate spires (Xenu Spire) | The avenue's far half, along cross lines, beside highway ramps; d 300 to 650 | 120 to 416 m | Highest / high |
| Inner-city slum (part of the Undercity) | Patches pressed against the backs of the core and Xenu Spire; see below | 16 to 64 m, rooftop shacks to +16 | Lowest / low (no lamps, only spires watching) |
| Industrial belt (Foundry Belt) | Beside highway legs, the depot and Line 3, away from the core; d over 500 | 32 to 96 m, chimneys to 200 | Low / medium (corporate security) |
| Residential stacks (The Stacks) | Between corporate and industry, within 256 m of a station | 64 to 240 m | Low to middle / medium |
| Medical | One campus per 768 m of city side, on an arterial within 384 m of a ramp | 48 to 160 m | Middle / medium |
| Undercity sprawl and markets (The Undercity) | Under and beside every highway and El line (64 m band), round the interchanges, at the edges | 8 to 48 m shacks on stumps | Lowest / lowest |
| Infrastructure | Power plant at the edge on the industrial side; data centre campuses next to Xenu Spire on a highway | see section 4 | Fenced, red-lit |

**Inner-city slum rules.** The Undercity is the bottom of society: poverty, trash, many small shops. Slums sit inside the city, not only at its edge.
- **Share:** 15 to 25 percent of the tiles with d under 600 (default 20); at least one patch per 1.5 km² of city.
- **Patches:** 2 to 6 tiles (256 to 768 m across), each touching at least one core or Xenu Spire tile (the contrast is the point) but never the plaza disc, the avenue floor or a hospital.
- **Density (unchanged by the scale pass):** lots 8 to 24 m, 80 to 90 percent of ground built; 8 m alleys every 32 m; tenements 16 to 64 m with shacks stacked on roofs; cables, laundry and signs only above 12 m so the alleys keep mech headroom.
- **Room to fight:** a 24 m street through the middle of every big slum block (every slum tile keeps one; alleys stay 8 m, crew only), and a 32 x 32 m market square (trash heaps 4 to 8 m tall and burning barrels as cover) in every tile.
- **Shops:** each stall or ground-floor front draws one of 8 kinds: noodle bar, chop shop (second-hand cyber limbs), pawn and scrap dealer, pharmacy stall, water seller, signal and repair booth, bar, shrine. Each kind has its own awning colour and sign shape (no words).
- **Light:** almost no sodium lamps (the government does not light it); WinWarm windows, pink and cyan crew tags, neon only on shops.

**Adjacency and gradients.** Industry never touches the core; medical never sits in a slum or Undercity tile; markets touch an El station or ramp; slum and Undercity tiles are never upgraded. Outward from the core: height falls, wealth and surveillance fall, crew tags rise; density stays high except in industry.

## 4. Building types

Every lot gets a **use** from its zone's table. Footprints and heights in 8 m multiples; one silhouette and one colour block must read at 3 to 4 px per metre. Palette uses `Ink` names plus two proposed MetroLab glows, **GovRed** (`#e0283c`) and **Sodium** (`#ff9a2e`), appended after Ink's 26 so Raid Lab hashes stay. **Sites** are placed like `District`s (reserved square, 16 m apron street) before the arterials; **campuses** take a whole block.

| Type | Zone | Footprint (m) | Height (m) | Silhouette cue | Palette and light | Faction |
| --- | --- | --- | --- | --- | --- | --- |
| Ministry tower | Core | 48 to 96 square | 240 to 416 | Stepped ziggurat podium, blank slab tower, red lamp rings at each setback | Slate, Stone; GovRed rings; Sodium floods | Government |
| Security base (precinct) | Core edge, Stacks, slum and Undercity edges | Site 192 x 192 to 256 x 320 | Bunker 48 to 72; hive 96 to 128; spire 128 to 192 | See below | Slate, gunmetal; GovRed; hazard bands | Government |
| Police post | Stacks, Undercity | 32 x 48 | 24 to 40 | Small bunker, roof drone cradle, one red beacon | Slate; GovRed | Government |
| Surveillance spire | Every zone, by gradient | 8 x 8 | 64 to 160 | Mast crowned by a cluster of many searchlights and red camera eyes | Slate; GovRed eyes; white search beams | Government |
| Tech conglomerate HQ | Xenu Spire | 48 to 96 square | 280 to 416 | Glass blade on a podium, hologram crown, sky lobby notch | Glass, Cream; Holo crown; WinCyan; neon ads | Corporate |
| Data centre campus | Infrastructure | Site 192 x 192 to 256 x 384 | Halls 48 to 64, cooling stacks 96 | 3 to 6 windowless halls, roof fan rows, cooling stacks, cable trunks to a substation | Indigo, Slate; cyan status strips; red fence lamps | Corporate |
| Cybernetic factory | Foundry Belt | Site 192 x 256 to 384 x 512 | Halls 48 to 96, chimneys 120 to 200 | Sawtooth halls, 4 to 8 chimneys, gantries of robot arms over loading yards, a rail siding, a showroom with a giant holo limb | Rust, Ochre; Sodium yards; WinWarm furnace slots; cyan holo limb | Corporate |
| Power plant | Edge, industrial side (1 per 6 km²) | Site 384 x 384 to 512 x 512 | Halls 48; 3 or 4 cooling towers 160 to 200 | Hyperboloid cooling towers, reactor dome, switchyard, pylons along a highway | Stone, Slate; steam plume; GovRed beacons | Government |
| Hospital | Medical | 96 x 96 campus | Podium 24, ward tower 120 to 160 | Ambulance ramp, cross-shaped ward tower, helipad ring | Cream, AwnTeal; cyan ring glyph (never a red cross); a queue of shacks at the gate | Corporate |
| Residential megablock | The Stacks | 64 to 96 campus | 120 to 240 | Courtyard or twin slabs with skybridges, dense balcony and AC grid | Stone, Indigo; WinWarm; low crew tags | Crew-friendly |
| Slum tenement and stalls | Inner-city slum, Undercity | 8 to 24 | 16 to 64 (+16 rooftop shacks) | Leaning stacks, lean-tos, trash heaps, hanging cables | Rust, AwnRed, AwnTeal; WinWarm; pink and cyan tags | Crew-friendly |
| Market and shacks | Undercity, under viaducts, station feet | 16 to 32, packed | 8 to 48 on stumps | Stacked containers, awnings, the 8 shop kinds | As slum | Crew-friendly |
| El station / depot | El lines | Section 2 | Hall 56; shed 64 | Arched hall, glass stair tower; deck of tracks and a gantry | Slate, Glass; cyan sign; Sodium | Government |
| Ordinary block | Any (filler) | 16 to 48 | Zone band | Today's lots | Today's facade draw | none |

**Security base (the precinct).** Where government units come from. Parts on one site: a **command bunker** (sloped armoured skirt); a **drone port** (a hive tower or roof deck with 6 to 12 launch cradles, 8 m each, red landing lights); a **mech hangar block** of 3 to 6 bays, each 16 to 24 m wide with doors 24 m tall, and one heavy bay with a 40 m door for the 28 m Warden; a **surveillance spire** on top of the bunker with the cluster of many searchlights (kr0: keep it); a vehicle apron and a 32 m gate onto an arterial or a highway ramp within 192 m, so units deploy straight onto the network. At least one base touches the core, and one faces a slum patch.

**Minimum counts per 2.4 km²** (the Legacy area; scale with area, round up): 1 Ministry tower (exactly one per city), 1 security base, 2 police posts, 6 spires, 2 HQs, 1 data centre campus, 1 factory, 1 hospital, 3 megablocks, 2 slum patches, 3 markets, every station the lines need, 1 depot when rail is on; 1 power plant per 6 km², at least 1.

## 5. Battle spaces in the network

- **Avenue canyon**, the ceremonial axis: Line 1 on its viaduct, the Junction station across it, the canyon leg's highway span overhead at 72 or 96 m. No new clutter on the 120 m floor.
- **Plaza siege**, the core's heart: no highway or El over the disc, the Plaza terminal at the mouth, metro Central beneath (kiosks on the rim as cover); the Ministry tower, a security base and HQs on the ring. The 288 m disc stays clear for 4 crew mechs and the 28 m Warden.
- **Stacked interchange**: four legs meet, one per deck; the Undercity market fills the ground under it.
- **New spaces, no new rule:** the Junction station hall, the depot deck, slum market squares, the factory and power plant yards, the security base apron (where a wave can pour out of the hangars). Each fits 4 mechs and is reached by the macro walk.

## 6. Generator rules

1. **Order.** The plan Rng draws only today's steps, in today's order (areas, Raid and City sites, arterials, locals, lots); every new system draws from its own `Rng(seed * 1000003 + systemId)`. Steps: (1) areas, with the core in the middle third of L; (2) Raid and City sites; (3) interchanges, highway legs, trunk, ramps; (4) El lines, stations; depot, power plant, factory, data centre and security base sites; (5) metro; (6) trams; (7) arterials, highway frontage and El streets forced in first, others kept 96 m away; (8) locals; (9) zone map, then slum patches grown tile by tile from a seed tile touching core or Xenu Spire; (10) lots: each block asks `Rng(seed * 1000003 + 600000 + blockIndex)` whether it is a campus; slum blocks split into 8 to 24 m lots with alleys; others split as today; (11) types from `Rng(seed * 1000003 + 700000 + lotId)`, minimum counts topped up from the best-scoring ordinary lots; (12) details.
2. With every new system off and the size at 1536 x 1536, the plan equals today's (same `PlanHash` goldens). New settings mix into `PlanHash` only when they differ from that legacy set.
3. Integer maths only (r-squared arcs, `24 * t / L` heights, `Geo` angles); weights 0 to 100, chances per mille.
4. Highway corridors reserve `RHighway` (ground = arterial), El lines `RRail` (pillar cells only); lots never claim a pillar cell.
5. Elevated decks are macro `Box`es with nav on top; ramps and stair towers add nav.

**Checks (EditMode; seeds 1 to 8, 42, 1234 at Legacy size, seeds 1 and 4 at District and Manhattan):**
- Every highway and El endpoint is an edge, junction, interchange, terminal or depot; the network graph is one component.
- Crossing decks differ by 12 m or more except at junctions; nothing over the plaza disc but the Plaza terminal at the mouth.
- Stations over arterials, 256 m apart on a line; junctions 384 m apart.
- Interchanges = ceil(L / 3072); the trunk joins every interchange; one government core, in the middle third of L.
- Minimum counts per type, scaled by area; exactly one Ministry tower, inside the core radius; no factory tile next to a core tile; every market touches a station or ramp.
- Slum: share of tiles with d under 600 within the knob plus or minus 5 points; every patch 2 to 6 tiles, touching core or Xenu Spire, not touching the plaza disc, avenue floor or a hospital; every slum tile has a 32 x 32 m market square and a 16 m local within 96 m; nothing hangs below 12 m over an alley; at least 6 of the 8 shop kinds per patch.
- Campuses: factory, power plant and data centre sites meet their minimum footprints; the power plant has 3 or more cooling towers of 160 m or more.
- Security base: has a drone port with 6 or more cradles, a hangar with 3 or more bays and one 40 m door, a spire with the light cluster, and a gate within 192 m of an arterial or ramp; the macro walk from its hangar gate reaches the insertion.
- The macro walk from the insertion reaches every highway leg, El platform, depot deck, hospital ramp and slum market square.
- Legacy settings give today's `PlanHash` for seeds 1, 4, 42.
- Budget: plan at most 200 ms at Legacy, 1000 ms at Manhattan; live chunks at any preset no more than at Legacy plus 10 percent; skyline at most 1.5 M triangles at Manhattan.

## 7. Generation controls

**Scale and density for an 8 m, 6 m wide mech (kr0 and the coordinator, 2 Nov).** Streets: arterials 40 m (guard: at least 4 mech widths, 24 m), locals 24 m (guard 3 widths, 18 m, so 24 on the 8 m grid), frontage 40 m, slum alleys 8 m. Blocks 128 to 192 m (arterials 256 to 352 m apart); lots 48 to 80 m along the street, which is a building of 24 to 64 m plus a 16 m gap; setback 8 m from the street; building gap 16 m (guard: at least 2 mech widths, 12 m, so 16 on the grid, non-slum lots; slum, avenue walls and districts exempt); 12 percent of non-slum lots stay open (plaza, parking yard, freight yard, rubble lot, courtyard); towers at least 96 m apart. Ground coverage by buildings per zone group, measured by `MetroStats` (gross of the zone including streets; blocks only in brackets): core and corporate 33 percent (59), residential 32 (60), industrial 31 (52), slum 29 (86); Legacy-scale before: 41 (92), 31 (86), 41 (93), 32 (79). Targets were at most 50, 55 and 45 percent gross. The `Mech` knob turns the guards on (Default and every preset but Legacy); the panel's sliders take the guards as their floor and the plan clamps whatever a settings string asks for.

Live knobs in the Metro Lab panel. A plan knob regenerates the plan and flushes chunks; a view knob only redraws. The panel shows a copyable **settings string** (seed plus non-default knobs) and presets: Default (2560 m, new systems on), Legacy (1536 m, new systems off: today's city), District (3584 x 2560), Manhattan (6144 x 2560), Dense core, Sprawl (3072 square), Industrial.

| Knob | Range | Default |
| --- | --- | --- |
| Seed | 0 to 2,147,483,647, reroll and lock | 4 |
| City length L / width W | L 1280 to 6144 m, W 1280 to 3072 m, steps of 256 | 2560 / 2560 |
| Areas: avenue, plaza, interchange | on or off each (dependants fall back: Line 1 ends at a plain terminal, highways meet at a T) | on |
| District mix | Weight 0 to 100 per zone; core radius 192 to 512 m | 50 each; 384 |
| Inner-city slum share | 0 to 40 percent of tiles with d under 600; patch size 2 to 6 tiles | 20; 2 to 6 |
| District sites (Raid, City) | 0 to 4 | 4 |
| Highways | on or off; legs per interchange 2 to 4; ramp spacing 384 to 768 m | on; 4; 448 |
| Arterial spacing / block size | 128 to 256 m / 64 to 128 m | 128 to 192 / 96 |
| El rail | on or off; cross lines 1 to 4; station spacing 256 to 448 m; Freight line and depot on or off | on; 1 per 1536 m; 320; off, on |
| Metro / trams | lines 0 to 4, station spacing 256 to 384 m / loops 0 to 3 | 1 per 1536 m, 320 / 1 |
| Campus scale | 50 to 150 percent of the factory, power plant and data centre site sizes | 100 |
| Security bases | 0.5 to 2 per 2.4 km² | 1 |
| Building-type weights | 0 to 100 per type (0 removes it; its minimum relaxes) | 50 |
| Height gradient | Core cap 160 to 416 m; edge cap 24 to 160 m; linear or steep | 416; 64; linear |
| Tower chance / density | 0 to 20 percent / park chance 0 to 15 percent, lot width 16 to 96 m | 5 / 4, 48 to 80 |
| Street width / local width / block size | arterial 24 to 64 m / local 16 to 40 m / block 64 to 256 m | 40 / 24 / 192 |
| Setback / building gap / open space / tower spacing | 0 to 16 m / 0 to 32 m / 0 to 30 percent / 0 to 256 m | 8 / 16 / 12 / 96 |
| Mech-scale guards | on or off | on (Legacy off) |
| Surveillance, neon, tags | Spire spacing 96 to 384 m in the core; neon 0 to 50 percent; crew tag gradient 0 to 100 | 128; 18; 50 |
| Trash and shops (slum, Undercity) | Trash heaps per tile 0 to 12; shop kinds 4 to 8 | 6; 8 |
| Overlays (view) | Network colours, zone tint, type labels, network graph in Netsight cyan | off |
| Show layers (view) | Skyline, chunks, metro x-ray | on, on, off |

## 8. Concept art (for the art-director, at most 8; round 2 after kr0's marks)

Hardlight ink look: ink line, flat watercolour wash, cream paper grain, indigo night haze, sodium street light, government red lamps, pink and cyan only as crew tags and holograms, an 8 m crew mech for scale, no text or logos. Keeps (canon references): ASSET-020 hospital, 021 tech HQ, 025 Junction station.

1. **City map, Manhattan scale (fix 018):** a 6 x 2.3 km island-strip city, three interchanges on a trunk highway, the core mid-length, inner-city slum patches pressed against the spires.
2. **Undercity, slum alley (fix 019):** poverty and trash, 8 m alleys between leaning tenements, cables above, a mech squeezing through.
3. **Undercity, market square:** a 32 m square of stalls of many kinds (noodle bar, chop shop, pawn, water seller, shrine), trash heaps and burning barrels.
4. **Undercity under the layer cake:** shacks on stumps between highway (24 m) and El (40 m) pillars, much larger scale than 019.
5. **Cybernetic factory district (fix 022):** a 400 m site of sawtooth halls, a forest of chimneys, robot-arm gantries and a freight siding.
6. **Power plant and data campus (fix 023):** four 200 m cooling towers, a switchyard, rows of windowless data halls.
7. **Security base, drone port (fix 024):** the hive tower with launch cradles and red landing lights, the surveillance spire with its many searchlights on top.
8. **Security base, mech hangars:** a row of hangar bays with the heavy 40 m door open, government walkers and drones pouring onto the apron and the arterial.
