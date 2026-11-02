# Metr0niks city planning

Nov 2, 2026 · city-planner, for kr0 · Source of truth for city layout in Metro Lab (`unity/Assets/MetroLab/`, plan on `BOARD.md`). Everything here is **proposed** until kr0 accepts it; district and building names without a lore id are listed in `design/proposals.md`. Not a GDD rule.

kr0's ask (2026-11-02): controls in Metro Lab to explore generation settings; a city with consistent planning, highways and train lines that connect instead of stopping; more defined building types (hospitals, tech conglomerate towers, cybernetic factories); ink look, cyberpunk, dystopian.

**The city's logic.** The government built the core, the ceremonial avenue and the highways, for control: the highways bypass the core, and only the avenue and one rail line reach the plaza. Corporations built the spires, the factories and the data centres, for profit, along the highways and the rail. Everyone else lives in the megablocks and in the Undercity that grows under every viaduct. Read it from the map: wide, empty, red-lit roads around power; dense, pink-tagged sprawl under the concrete.

## 1. Scale and the layer cake

All numbers use the **8 m mech** as the unit. The macro walk is unchanged: 8 m cells, 10 m clear headroom, at most 4 m climb per cell (a 1:2 slope), so every ramp below is walkable.

| Layer | Deck top (m) | Underside (m) | What runs there |
| --- | --- | --- | --- |
| Metro | -24 | (underground) | Metro lines; seen only as portals, vents and station entrances |
| Ground | 0 | none | Arterials, locals, alleys, trams, the mech |
| Highway | 24 | 20 | Highway legs and their ramps; interchange deck 1 |
| Elevated rail (the El) | 40 | 36 | El lines, stations, the depot deck. The avenue viaduct rises from 32 to 40 |
| Canyon crossing | 72 or 96 | 68 or 92 | The one highway leg that crosses the avenue; interchange decks 3 and 4 |
| Sky bridges | 120 to 320 | | Avenue sky bridges (unchanged) |

Clearances: a highway leaves 20 m under it (2 mechs' headroom); the El clears highway traffic (24 + 6 m vehicles + 6 m gap = 36). Any two crossing lines on different layers keep at least 12 m between deck tops. Two lines on the same layer only meet at a junction (section 2).

## 2. Networks

Every highway and rail line is a **path of nodes**. A line may end only at: the city edge (a portal), a junction with another line, an interchange, a station that is a terminal, a depot, or a tunnel portal. Never a dead end in the air. Lines are axis-aligned straight runs joined by 90 degree bends (ring arcs, integer r-squared tests, as the interchange decks).

| Kind | Width (m) | Layer | Grade (max) | Bend radius (centre line) | Supports |
| --- | --- | --- | --- | --- | --- |
| Highway leg | 32 (3 lanes each way) | 24 cruise | 1:4 (24 m over 96 m) | 104 | 8 x 8 m pillars every 48 to 64 m on the centre line |
| Highway ramp | 16 | 24 to 0 | 1:4 | none (straight) | Solid ramp wall, last 8 m on the arterial |
| Arterial | 24 (32 under a highway) | 0 | flat | none | none |
| Local | 16 | 0 | flat | none | none |
| Alley | 8 | 0 | flat | none | Only inside Undercity and market blocks |
| El line | 12 (2 tracks) | 40 | 1:16 | 64 | 4 x 4 m pillars every 48 m, cross beam on top |
| El station | 24 x 96 | 40 | flat | none | Platform hall, stairs tower to the street |
| Metro line | (6 m tunnel) | -24 | any | any | none; stations every 256 to 384 m, 2 entrances each |
| Tram loop | 8 (in the arterial's middle) | 0 | flat | 24 at block corners | Overhead wire masts every 24 m |

**Highways.** Four legs radiate from the stacked interchange, each on a different deck, so the interchange is a real 4-level junction and every leg is connected through the helix:

- **West leg** leaves deck 1 (24 m) at the bottom arc's west end (x = XM - R, z = ZB), runs west to the city edge.
- **East leg** leaves deck 2 (48 m) at the top arc's east end (x = XM + R, z = ZT), ramps 48 to 24 over 96 m, runs east to the edge.
- **Canyon leg** (the one facing the avenue band; south if the city is not flipped) leaves the upper deck of its arc (deck 3 at 72 m or deck 4 at 96 m), holds that height over the avenue band and both walls plus 64 m, then ramps down to 24 at 1:4 and runs on to the edge. It pierces the wall towers through a portal (a 32 x 16 m hole in the podium above the setback), the dystopian image of a highway through a tower.
- **Far leg** (the other N-S leg) leaves the lower deck of its arc (24 or 48), settles at 24 and runs to the edge.
- **Ramps:** each leg drops one ramp pair (on and off, either side of the deck) every 384 to 512 m, landing on an arterial. The first ramp pair sits at least 192 m from the interchange edge.
- **Ground under a highway** is always a 32 m arterial (the frontage road), so the highway corridor is also a ground route and the Undercity has a street.
- **The core is bypassed:** no highway deck over the plaza disc or the plaza zone (Plaza.Zone, 288 m half-size), nor along the avenue. Placement redraws the interchange x (at most 40 tries, plan Rng) until the canyon leg's line is at least Plaza.R + 64 m from the plaza centre; if every try fails, the canyon leg bends 90 degrees (R 104) before the plaza zone and ends at the west or east leg in a T junction at 24 m.

**El rail.** Kept to two or three lines so each reads:

- **Line 1, the Avenue line:** the avenue's tram viaduct (deck top raised to 40). It runs from the city edge along the avenue's tail, down the canyon, and ends at the **Plaza terminal**, a station building spanning the plaza mouth (buffer stops, platform hall, a red government checkpoint at the stairs). The only rail into the core.
- **Line 2, the Cross line:** perpendicular to Line 1, edge to edge, at an x inside the avenue span (at least 64 m from either avenue end, and at least 64 m from the interchange square). It meets Line 1 over the avenue at the **Junction station** (a 48 x 96 m cross-platform hall at 40 m, both lines on one level). It passes over every highway leg it meets.
- **Line 3, the Freight line** (control, off by default): from the depot along the industrial belt to a junction with Line 2, or to the edge.
- **Depot:** an elevated yard deck at 40 m, 128 x 192 m, with 6 sidings and a maintenance shed (roof 64 m), joined to Line 2 (or 3) by a junction. The ground under it is a cybernetic-factory or market block (the sprawl grows under the deck).
- **Stations:** every 256 to 448 m along each El line, never within 128 m of another station on the same line, always over an arterial, each with a stair tower to the street.

**Metro.** One or two straight lines, edge to edge, underground. Line M1 runs under the avenue's axis and stops at **Central** under the plaza; M2 crosses it at a transfer station. Stations every 256 to 384 m; each has two street entrances (a 16 x 8 m stair kiosk with a cyan sign panel) on street cells, and a vent stack every 192 m. Metro crosses everything (it is underground) and ends at the edge or at Central (a terminal).

**Trams.** Zero to three closed loops, each the ring of arterials around one 2 x 2 group of arterial blocks in the residential zones, so a loop can never dead-end. A loop that meets an El station gets a tram stop under it.

## 3. Junctions and spacing

| Meeting | How | Minimum spacing |
| --- | --- | --- |
| Highway and highway | Only at the stacked interchange (or the T fallback, one level, 24 m) | One interchange per city |
| Highway and arterial or local | Highway over, 20 m clear | none |
| Highway ramp and arterial | Ramp lands on the arterial, never on a local | 384 m between ramp pairs on one leg |
| El and highway | El over (40 over 24) | none |
| El and El | Same level, at a junction station only | 384 m between junctions |
| El station and avenue | Junction station over the avenue (Line 2); never a plain El span low across the plaza | |
| Metro and anything | Under, at -24 | Stations 256 m apart on one line |
| Tram and arterial | At grade, signal masts | Loops 192 m apart |

## 4. Districts and zoning

The plan lays a **zone map** of 128 m tiles over the city after the networks and before the lots. Each tile takes one zone by an integer score (weights in section 7, distance d = Chebyshev metres from the plaza centre, scaled to 0..1000 at the farthest corner):

| Zone (proposed names) | Where and why | Height band | Wealth / surveillance |
| --- | --- | --- | --- |
| Government core (Ministry Core) | Plaza, avenue walls, ring: d below the core radius (default 384 m) | 160 to 416 m | High / highest: red lamps, spires every 128 m |
| Corporate spires (Glass Spine) | Along the avenue's far half, the Cross line and next to highway ramps; d 300 to 650 | 120 to 416 m, towers 200+ | Highest wealth / high |
| Industrial belt (Foundry Belt) | Next to the highway legs and the depot, on the side away from the core; d over 500 | 24 to 96 m, chimneys to 160 | Low / medium (corporate security) |
| Residential stacks (The Stacks) | Between corporate and industry, within 256 m of an El or metro station | 64 to 240 m megablocks | Low to middle / medium |
| Medical | One campus per 768 m of city side, on an arterial within 384 m of a highway ramp | 48 to 160 m | Middle / medium |
| Undercity sprawl and markets | Under and beside every highway leg and El line (64 m band), around the interchange, at the edges | 8 to 48 m shacks on 16 to 32 m stumps | Lowest / lowest: crew tags, pink and cyan |
| Infrastructure | Power plant at the edge on the industrial side; data centres next to corporate; water and cooling works on the edge | 24 to 160 m | Fenced, red-lit |

Adjacency: industry never touches the government core (at least one tile between); a medical campus never sits in the Undercity band; markets touch at least one El station or highway ramp; the Undercity band is never upgraded to corporate (the sprawl is permanent). Gradients from the core outward: height falls (core cap 416, edge cap per control), density stays high (lot widths 16 to 32 m everywhere but industry, 48 to 96 m), wealth falls, surveillance falls, crew tags rise.

## 5. Building types

Every lot gets a **use** (type) from its zone's table. Footprints and heights in 8 m multiples. "Read at game zoom" means a 3 to 4 px per metre camera: one silhouette and one colour block. Palette roles use `Ink` names; **GovRed** (`#e0283c`, glow) and **Sodium** (`#ff9a2e`, glow) are new MetroLab palette entries (proposed; appended after Ink's 26 so Raid Lab hashes do not move).

| Type | Zone | Footprint (m) | Height (m) | Massing and silhouette cue | Palette and light | Faction |
| --- | --- | --- | --- | --- | --- | --- |
| Ministry tower | Government core | 48 to 96 square | 240 to 416 | Symmetric stepped ziggurat podium, a blank slab tower, a ring of small red lamps at each setback | Slate and Stone; GovRed lamp rings; Sodium floodlights at the base | Government |
| Police precinct | Core, Stacks, Undercity edge | 32 to 48 x 48 to 64 | 40 to 72 | Squat bunker, sloped armoured skirt, a drone pad on the roof with a mast, vehicle bay doors | Slate; GovRed bay lights and roof beacon; hazard bands | Government |
| Surveillance spire | Every zone, density by gradient | 8 x 8 | 64 to 160 | Thin mast with a cluster of red camera eyes at the top, guy cables | Slate; GovRed eye cluster | Government |
| Tech conglomerate HQ | Corporate spires | 48 to 96 square | 280 to 416 | Glass blade or twisted stack on a 3-storey podium, a hologram crown or halo ring at the top, a sky lobby notch at a third of the height | Glass and Cream; Holo crown; WinCyan lattice; pink or cyan neon ads on the podium | Corporate |
| Data centre | Next to corporate, on a highway | 64 to 96 x 64 to 128 | 32 to 64 | Windowless box, rows of roof fans, a cooling stack, cable trunks into the ground | Indigo and Slate; cyan status strips; red security lamps at the fence | Corporate |
| Cybernetic factory | Industrial belt | 64 to 96 x 96 to 160 | 32 to 64, chimneys to 160 | Sawtooth roof, 2 to 4 chimneys (discs), an external gantry with robot arms over a loading yard, a showroom block with a giant arm or limb sign | Rust and Ochre; Sodium yard light; WinWarm furnace slots; one cyan holo limb on the sign | Corporate |
| Power plant | Edge, industrial side (1 per city) | 128 to 192 square (site) | Halls 48, 2 cooling towers 96 to 128 | Hyperboloid cooling towers (stacked shrinking discs), a reactor dome, pylons striding out along a highway leg | Stone and Slate; a pale steam plume; GovRed beacons on the towers | Government |
| Hospital | Medical (1 or more) | 96 x 96 campus (whole block) | Podium 24, ward tower 120 to 160 | Wide podium with an ambulance ramp to the arterial, a cross-shaped ward tower, a rooftop helipad ring | Cream and AwnTeal; a cyan cross-free ring glyph (never a red cross); WinWarm wards; queue of shacks at the gate | Corporate (for profit) |
| Residential megablock | Residential stacks | 64 to 96 square | 120 to 240 | Courtyard slab or twin slabs joined by skybridges; balconies, cages and AC units as a dense grid; washing lines | Stone and Indigo; WinWarm lattice; crew tags low down; Sodium courtyard light | Crew-friendly |
| Market and shacks | Undercity, under viaducts, at station feet | 16 to 32 lots, packed | 8 to 48 (stacked on stumps under decks) | Stacked containers and lean-tos, awnings, hanging signs, cables strung to the pillars | Rust, AwnRed, AwnTeal; pink and cyan neon tags; WinWarm | Crew-friendly |
| El station | On El lines, over arterials | 24 x 96 (junction 48 x 96) | Hall to 56, stair tower 48 | Arched platform hall on the viaduct, a glass stair tower down to the street, a ticket gate with turnstiles | Slate and Glass; cyan line sign panel; Sodium platform light; red checkpoint at the Plaza terminal only | Government (transit) |
| Depot | El, industrial belt (1 per city) | 128 x 192 deck | Deck 40, shed roof 64 | Elevated yard of 6 parallel tracks with parked trams, a long shed, a gantry crane | Deck and Rail; Sodium yard light; trams with WinCyan windows | Government (transit) |
| Ordinary block | Any zone (the filler) | 16 to 48 | Zone band | Today's lots (podium, setback, caps) | Today's facade draw | none |

Each city must hold at least: 1 Ministry tower, 2 police precincts, 6 surveillance spires, 2 tech conglomerate HQs, 1 data centre, 2 cybernetic factories, 1 power plant, 1 hospital, 3 megablocks, 3 market blocks, every El station the lines need, 1 depot (when rail is on).

## 6. Battle spaces in the network

- **Avenue canyon** is the ceremonial axis: from the edge (Line 1 tail) to the plaza, with Line 1 on its viaduct along one side, the Junction station across it, and the canyon leg's highway span crossing overhead at 72 or 96 m. A fight under a highway span and a train junction, no new clutter on the 120 m floor.
- **Plaza siege** is the government core's heart: no highway or El over the disc, the Plaza terminal at the mouth, metro Central beneath (two entrance kiosks on the rim as cover), Ministry tower, precinct and HQs on the ring. The 288 m clear disc stays clear for 4 crew mechs and the 28 m Warden.
- **Stacked interchange** is where the four highway legs meet, one per deck; the Undercity market fills the ground under it and around its pillars. Each leg is a long elevated fight lane (32 m wide) out of it.
- New spaces this plan makes (no new rule): the Junction station hall, the depot deck (40 m up, 128 x 192 m open), the power plant yard. Each has room for 4 mechs and is reached by the macro walk.

## 7. Generator rules

1. **Order** (the plan Rng draws only today's steps 1, 2, 7, 8, 10, in today's order; every new system details itself from its own `Rng(seed * 1000003 + systemId)`): (1) areas, as today; (2) Raid and City district sites, as today; (3) highway legs and ramps; (4) El lines, stations, and the depot and power plant sites (`District`-style reserved squares with a 16 m apron street); (5) metro lines and stations; (6) tram loops; (7) arterials, with every highway frontage and El street forced into the arterial lists first and other lines kept 96 m from them; (8) locals; (9) zone map; (10) lots: each block first asks its own `Rng(seed * 1000003 + 600000 + blockIndex)` whether it is a campus (hospital, factory, data centre, megablock, HQ, precinct) and, if so, becomes one lot; other blocks split as today; (11) building types for the remaining lots from the zone table, each from `Rng(seed * 1000003 + 700000 + lotId)` (weights section 8), with minimum counts topped up by converting the best-scoring ordinary lots of the right zone; (12) details.
2. With every new network off and type weights off, the plan must equal today's plan (same `PlanHash` as the current goldens). New settings are mixed into `PlanHash` only when they differ from that legacy set.
3. Integer maths only: arcs by r-squared tests, heights by integer division (`24 * t / L`), angles from `Geo`. Weights are integers 0 to 100, chances are per mille.
4. Network reserve: a highway corridor reserves its 32 m of cells as `RHighway` (ground = arterial street), an El line `RRail` (ground stays whatever the lot is; only pillar cells are taken). Lots never claim a pillar cell.
5. Elevated decks become macro `Box`es with `Macro = true` and nav nodes on their tops; ramps and stair towers add nav, so the macro walk reaches every highway leg and every El station platform.

**Checks a test can assert (EditMode, seeds 1 to 8, 42, 1234, default settings unless named):**

- Every highway and El line endpoint is a city edge, a junction, the interchange, a terminal station or the depot. No endpoint is anything else.
- The network graph (legs, lines, junctions, stations, interchange decks, ramps' arterial landings) is one connected component, and every line is reachable from every other.
- Every crossing keeps its vertical gap (section 1): at each cell where two decks overlap, their tops differ by at least 12 m, unless the cell is a junction.
- No highway or El deck cell lies over the plaza disc; only Line 1's terminal touches the plaza mouth.
- Every El station is over an arterial; stations on one line are 256 m or more apart; junctions are 384 m or more apart.
- Each type in section 5 reaches its minimum count; the Ministry tower is within the core radius; no factory tile touches a core tile; every market touches an El station or a ramp.
- The macro walk from the insertion reaches every highway leg top, every El platform, the depot deck and every hospital ramp.
- All-off settings give today's `PlanHash` for seeds 1, 4, 42.
- Budget: plan at most 200 ms at 1536 m and 600 ms at 2560 m.

## 8. Generation controls

Live knobs in the Metro Lab panel. A plan knob regenerates the plan and flushes the chunks; a view knob only redraws. The panel shows a **settings string** (seed plus every non-default knob) to copy and paste, and presets (Default, Legacy = all new systems off, Dense core, Sprawl, Industrial).

| Knob | Range | Default | Kind |
| --- | --- | --- | --- |
| Seed | 0 to 2,147,483,647, reroll and lock | 4 | Plan |
| City size | 1280 to 2560 m, steps of 256 (avenue length clamps to fit) | 1536 | Plan |
| Areas: avenue, plaza, interchange | on or off each (off removes what depends on it: Line 1 ends at a plain terminal, highways meet at the T fallback) | on | Plan |
| District mix | Weight 0 to 100 for each zone in section 4; core radius 192 to 512 m | 50 each; 384 | Plan |
| District sites (Raid, City) | 0 to 4 | 4 | Plan |
| Highways | on or off; legs 2 to 4; ramp spacing 384 to 768 m | on; 4; 448 | Plan |
| Arterial spacing | 128 to 256 m | 128 to 192 | Plan |
| Block size (locals) | 64 to 128 m | 96 | Plan |
| El rail | on or off; lines 1 to 3; station spacing 256 to 448 m; depot on or off | on; 2; 320; on | Plan |
| Metro | on or off; lines 1 or 2; station spacing 256 to 384 m | on; 2; 320 | Plan |
| Trams | loops 0 to 3 | 1 | Plan |
| Building-type weights | 0 to 100 for each type in section 5 (0 removes it; minimum counts then relax for that type) | 50 | Plan |
| Height gradient | Core cap 160 to 416 m; edge cap 24 to 160 m; falloff linear or steep | 416; 64; linear | Plan |
| Tower chance (ordinary blocks) | 0 to 20 percent | 5 | Plan |
| Density | Park chance 0 to 15 percent; lot width 16 to 48 m; alleys in the Undercity on or off | 4; 16 to 40; on | Plan |
| Surveillance gradient | Spire spacing 96 to 384 m in the core, doubling per zone outward | 128 | Plan |
| Neon and tags | Neon chance 0 to 50 percent; crew tag gradient 0 to 100 | 18; 50 | Plan (lot look) |
| Overlays | Network colours, zone tint, type labels, network graph (Netsight-style cyan lines) | off | View |
| Show layers | Skyline boxes, chunks, metro (x-ray), each on or off | on, on, off | View |

## 9. Concept art (request for the art-director, at most 8)

All in the Hardlight ink look: black ink line, flat watercolour wash, cream paper grain, indigo night with blue haze, sodium orange street light, government red lamps, pink and cyan only as crew tags and holograms, an 8 m crew mech (Tim-o sheet as reference) for scale, no text or logos.

1. **City map board:** a top-down ink map of the 1.5 km megacity: the stacked interchange with four legs at four levels, the two El lines meeting over the avenue, the plaza core, zones as wash tints.
2. **The layer cake:** street-level view under a highway leg (24 m) with the El crossing over it (40 m), a market of shacks on stumps between the pillars, a mech walking the frontage road.
3. **Hospital:** a cream and teal for-profit hospital podium with an ambulance ramp, cross-shaped ward tower and helipad ring, a queue of shacks at the gate, a cyan ring glyph (no red cross).
4. **Tech conglomerate HQ:** a glass blade tower over 300 m with a hologram crown, pink and cyan ads on its podium, the canyon highway leg piercing a neighbouring tower.
5. **Cybernetic factory:** sawtooth roofs, chimneys, an external gantry of robot arms over a sodium-lit yard, a giant cyan holo limb on the showroom.
6. **Power plant and data centre:** cooling towers with red beacons and steam, a windowless data hall with roof fans, pylons striding along a highway.
7. **Police precinct and surveillance spire:** a squat armoured bunker with red bay lights and a drone pad, a mast of red camera eyes above megablocks.
8. **Junction station over the avenue:** the cross-platform hall at 40 m spanning the canyon, Line 1 trains below the sky bridges, a megablock face behind.
