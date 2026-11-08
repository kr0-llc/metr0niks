# Metr0niks city planning

Nov 7, 2026 · city-planner, for kr0 · Source of truth for city layout in **Metro Lab**, a prototype that loads and shows whole levels (kr0, 2026-11-07): Hardlight's real level, the FrameMech sandbox, the procedural city, and Showcase Street, the building and object gallery (section 8). It reads Hardlight's level one way and exports nothing back. Code moved from `unity/Assets/Legacy/MetroLab/` to `unity/Assets/MetroLab/` (Slice 1); the handoff is `research/2026-11-07-metro-lab-handoff.md`. Not a GDD rule.

**Status.** Everything here is **proposed** until kr0 accepts it. That includes the old wording: "megacity", "the generated city" and the preset names are working words, not lore. Lore calls the place Metr0niks (`place.the-city`, proposed), a city that covers the whole world, so a Metro Lab map is always a slice of it, never all of it. "Manhattan" is a size label for developers only (`lore/style.md`: no real cities). Names with a lore id: `place.chop-shop`, `place.night-bazaar`, `place.uplink-crowns` (all canon, LORE-D5), `faction.government`, `faction.megacorps`, `faction.crew`. Other names are in `design/proposals.md`. What a build generates (presets, knobs, voxel sizes) belongs in `design/prototypes/metrolab.md`; rules stay here.

**The city's logic.** The State built the core, the ceremonial avenue and the highways, for control: the highways bypass the core, and only the avenue and one rail line reach the plaza. The megacorps built the spires, factories and data centres, for profit, along the highways and the rail. Everyone else lives in the megablocks, in the slums pressed against the spires' backs, and in the Undercity under every viaduct. Read it from the map: wide, empty, red-lit roads around power; dense, trash-strewn, tagged sprawl under the concrete.

## 1. Scale

Metro Lab's unit is the **6.5 m mech**, about 5 m wide, matching Hardlight (kr0, 2026-11-07; Hardlight's body radius is 1.56 m). Concept art keeps the 8 m mech. Network and zone numbers in sections 2, 3 and 7 were sized for 8 m; they stay, because a space that fits 8 m fits 6.5 m, and they sit on the 8 m plan grid. The Showcase and the spike are sized for 6.5 m (sections 8, 9). The macro walk: 8 m cells, 10 m clear headroom, at most 4 m climb per cell, so every ramp below is walkable. A generated map is a rectangle, length L along the avenue and width W across it, both multiples of 256 m. kr0 asked for a large slice (Manhattan-size); today's sizes run from 1536 m square to 6144 x 2560 m.

**Network scales with size:** one stacked interchange per 3072 m of length, joined by a trunk highway at 24 m; one core, in the middle third of L; one Xenu Spire cluster per 2 km of length; one extra El cross line per 1536 m of length; one metro line per 1536 m of width or length, at most 4. **Streaming stays in budget at any size.** Voxel chunks stream within 320 m of the camera, so live chunks do not grow with the map. Past 1536 m the skyline merges lots per 512 m tile; fog closes at 3 km. Budget: plan at most 1000 ms at the largest size, 1.5 M triangles, 60 fps at 1080p.

| Layer | Deck top (m) | Underside (m) | What runs there |
| --- | --- | --- | --- |
| Metro | -24 | (underground) | Metro lines; seen as portals, vents and station entrances |
| Ground | 0 | | Arterials, locals, alleys, trams, the mech |
| Highway | 24 | 20 | Highway legs, trunk, ramps; interchange deck 1 |
| Elevated rail (the El) | 40 | 36 | El lines, stations, depot deck; the avenue viaduct rises from 32 to 40 |
| Canyon crossing | 72 or 96 | 68 or 92 | The highway leg that crosses the avenue; interchange decks 3, 4 |
| Sky bridges | 120 to 320 | | Avenue sky bridges |

Lines on different layers keep at least 12 m between deck tops where they cross; lines on one layer meet only at a junction. A highway leaves 20 m under it; the El clears highway traffic (24 + 6 m vehicles + 6 m gap = 36).

## 2. Networks

Every highway and rail line is a **path of nodes** and may end only at a portal, junction, interchange, terminal station, depot or tunnel portal. Never a dead end in the air. An edge end must be **built**: a **run-out** (the deck carries on 256 m past the map on pillars into the fog over a skyline card), a **tunnel portal** (an opening 32 m wide for a highway, 16 m for the El, 16 m clear above the deck, cut into an edge wall at least 64 m wide that rises to deck top plus 24 m: 48 m for a highway, 64 m for the El, 24 m for a ground or metro portal; the world has no hills, so the wall is the next block's face) or a **State checkpoint gantry** on the deck (highways only). A run-out is legal only where the plan holds its 256 m outside the walkable plot and fog hides the deck's end from every camera the level offers; otherwise the end is a tunnel portal (or a gantry on a highway). A gallery or any plot an overview camera sees whole uses portals (ruling 2026-11-07). Today's lines are axis-aligned runs joined by 90 degree bends; the district spike (section 9) adds graph edges at a district's angle.

| Kind | Width (m) | Layer | Grade (max) | Bend radius | Supports |
| --- | --- | --- | --- | --- | --- |
| Highway leg / trunk | 32 | 24 cruise | 1:4 | 104 | 8 x 8 m pillars every 48 to 64 m, on a median |
| Highway ramp | 16 | 24 to 0 | 1:4 | straight | Solid wall, lands on an arterial |
| Arterial | 40 (guard 24) | 0 | flat | | Frontage under a highway is 40 |
| Local | 24 (guard 18) | 0 | flat | | |
| Alley | 8 | 0 | flat | | Only in slum, Undercity and market blocks |
| El line | 12 (2 tracks) | 40 | 1:16 | 64 | 4 x 4 m pillars every 48 m |
| El station | 24 x 96 (junction 48 x 96) | 40 | flat | | Platform hall, stair tower to the street |
| Metro line | 6 m tunnel | -24 | any | any | Stations every 256 to 384 m, 2 street kiosks each |
| Tram loop | 8, arterial median | 0 | flat | 24 | Wire masts every 24 m |

**Highways.** Four legs leave each stacked interchange, one per deck, so it is a real 4-level junction: **West** leaves deck 1 (24 m); **East** leaves deck 2 (48 m) and ramps to 24; the **canyon leg** leaves the upper deck of its arc (72 or 96 m), holds that height over the avenue and both walls plus 64 m, piercing the wall towers through a 32 x 16 m portal, then ramps to 24; the **far leg** leaves the lower deck and settles at 24. Each leg runs to the edge or becomes the **trunk**. Ramp pairs every 384 to 512 m, the first at least 192 m from the interchange. No highway over the plaza disc or plaza zone (288 m half-size) or along the avenue; if the canyon leg cannot clear the plaza by 216 m it bends (R 104) and ends in a T at 24 m.

**El rail.** **Line 1, the Avenue line:** the avenue viaduct raised to 40, from the edge down the canyon to the **Plaza terminal** at the plaza mouth (buffer stops, a State checkpoint at the stairs); the only rail into the core. **Line 2, the Cross line** (one more per 1536 m of L): perpendicular to Line 1, edge to edge, at least 64 m from either avenue end and any interchange square; it meets Line 1 at the **Junction station** over the avenue and passes over every highway. **Line 3, the Freight line** (off by default): from the depot along the Foundry Belt to a junction or the edge, serving every factory and the power plant. **Depot:** an elevated yard deck at 40 m, 128 x 192 m, 6 sidings, shed roof 64 m, joined to an El line by a junction; slum or market fills the ground under it. **Stations** every 256 to 448 m on each line, at least 128 m apart, always over an arterial, each with a stair tower.

**Metro.** M1 runs under the avenue axis to **Central** under the plaza; other lines cross it at transfer stations and run edge to edge. Each station has two 16 x 8 m stair kiosks on street cells; a vent stack every 192 m. **Trams.** Closed loops round a 2 x 2 group of arterial blocks in residential zones; a stop under any El station they meet. **Junctions and spacing.** Highway meets highway only at an interchange or a T; highways cross over arterials and locals; ramps land only on arterials, 384 m apart on a leg. The El crosses over highways; El meets El only at a junction station, junctions 384 m apart. Metro passes under everything. Tram loops 192 m apart. Nothing stands in a travel lane except a pillar row on a median.

## 3. Districts and zoning

Today a **zone map** of 128 m tiles is painted after the networks; section 9 tests replacing it with districts grown first. Height bands are hard caps, not weights. d = Chebyshev metres from the plaza centre, scaled 0 to 1000 at the farthest corner.

| Zone (proposed names) | Where and why | Height band (m) | Wealth / surveillance |
| --- | --- | --- | --- |
| State core (Ministry Core) | Plaza, avenue walls, ring: d under the core radius (384 m) | 160 to 416 | High / highest |
| Corporate spires (Xenu Spire) | The avenue's far half, along cross lines, beside highway ramps; d 300 to 650 | 120 to 416 | Highest / high |
| Inner-city slum (part of the Undercity) | Patches pressed against the backs of the core and Xenu Spire | 16 to 64, rooftop shacks to +16 | Lowest / low |
| Industrial belt (Foundry Belt) | Beside highway legs, the depot and Line 3, away from the core; d over 500 | 32 to 96, chimneys to 200 | Low / medium |
| Residential stacks (The Stacks) | Between corporate and industry, within 256 m of a station | 64 to 240 | Low to middle / medium |
| Medical | One campus per 768 m of side, on an arterial within 384 m of a ramp | 48 to 160 | Middle / medium |
| Undercity sprawl and markets (The Undercity) | Under and beside every highway and El line (64 m band), round interchanges | 8 to 48 on stumps | Lowest / lowest |
| Infrastructure | Power at the edge on the industrial side; data campuses next to Xenu Spire on a highway | see section 4 | Fenced |

**Inner-city slum rules.** The bottom of society: poverty, trash, many small shops, inside the city and not only at its edge. **Share:** 15 to 25 percent of the tiles with d under 600 (default 16, as built in `SlumShare`); at least one patch per 1.5 km². **Patches:** 256 to 768 m across, each touching core or Xenu Spire (the contrast is the point), never the plaza disc, the avenue floor or a hospital. **Density:** lots 8 to 24 m, 80 to 90 percent of block ground built; 8 m alleys every 32 m; tenements with shacks stacked on roofs; cables, laundry and signs only above 12 m so alleys keep mech headroom. **Room to fight:** a 24 m street through every big block, and a 32 x 32 m market square (trash heaps 4 to 8 m, burning barrels) per 128 m tile. **Shops:** each front draws one of 8 kinds: noodle bar, limb stall (was "chop shop"; that name now belongs to the Krew garage), pawn dealer, pharmacy stall, water seller, repair booth, bar, shrine. **Light:** almost no sodium (the State does not light it); WinWarm windows, crew tags, neon only on shops.

**Adjacency and gradients.** Industry never touches the core; medical never sits in a slum or Undercity tile; markets touch an El station or ramp; slum and Undercity tiles are never upgraded. Median roof runs core > corporate > Stacks > industry > slum, with a step of at least 48 m between core and Stacks; at least 70 percent of lots in a zone use its palette. Map edge: two sides sea wall and piers, two sides outer sprawl on skyline cards.

## 4. Building catalogue

Every type, landmark and point of interest, in Showcase order (section 8). Footprints and heights in 8 m multiples; a silhouette and one colour block must read at 3 to 4 px per metre. **Sites** are placed before the arterials, with a 16 m apron; **campuses** take a whole block.

**Palettes** (`Ink` names plus proposed glows **GovRed** `#e0283c`, **Sodium** `#ff9a2e`, **Magenta** `#e23dd0`, still proposed: kr0 has not answered). **State:** Cream, Stone and Slate (clinical white and blue, `faction.government`), Vault as gunmetal; GovRed rings and lamps; Sodium floods; hazard bands. **Corp:** Glass, Cream; WinCyan; Holo crown; Magenta ads. **Foundry:** Rust, Ochre; Sodium yards; WinWarm furnaces. **Infra:** Indigo, Slate, Stone. **Stacks:** Stone, Indigo; WinWarm; low tags. **Slum:** Rust, Ochre, AwnTeal; WinWarm; shop neon; AwnRed only as awning cloth, never roofs (it reads as State red from above). **Krew:** Slum plus crew pink and cyan.

**Colour roles** bind every row; a test asserts them (section 9, check 6).
- **Red:** State units, lasers, lamps, posters and State-owned buildings. Nothing corporate or crew; corporate chimneys and fences use Ochre. **Sodium:** street and yard light only; bollards are unlit.
- **Brand pink `#ff4f9a`** (`NeonPink` and `PadPaint` both): crew tags, crew holograms, the light of a Krew place, a hacked panel, shop neon, and the 0 of the kr0 sign. Never on a State or corporate lot except as a tag decal. **Magenta:** corporate ads and accent light (vending machines, kiosks, HQ bollards); a separate entry, never `#ff4f9a`.
- **Cyan:** holograms (HQ crown, the hospital's ring glyph and helipad ring, factory limb, Crown signal), Netsight, metro and El signage, corporate ad panels, WinCyan windows on Corp lots, shop neon, and crew tags (the ink guide and ASSET-032 allow them).
- **Shop neon allowance (kr0, 2026-11-07: keep the drawn colours):** shop signs and stall fronts keep the pink, cyan and orange drawn on ASSET-029 and the market art, with no tint at cut. It covers shop fronts on Slum, Market, Bazaar and Undercity lots only.

**Kit codes.** Trim, ASSET-031: tank, dish, ant (antennas), esc (fire escapes), shut, balc, ac, vent, pipe, cable, corn (cornices), grille. Signs, ASSET-029: **E** everyday (`shop-signs-v1`), **U** underbelly (`underbelly-signs-v1`). Boards, ASSET-030: **a** State posters (`state-propaganda-v1`), **b** megacorp ads (`megacorp-ads-v1`), never mixed; **f** frames and torn boards (`billboards-v1`). Shop signs are **picture-only** (kr0, 2026-11-07): cut the pictogram and frame, never model-drawn words. State posters, megacorp ads, billboards and crew tags may keep their drawn words (kr0, 2026-11-08: "the ads can have words", "words are ok"). The kr0 sign is rebuilt in engine, a white tube with its 0 in `#ff4f9a`. Never cut the walker poster (kr0's Star Wars note). Canon images are in `art/levels/megacity/canon/`, each with `-v1.jpg` unless shown. Slot: N or S side, x in metres, stage in section 8.

| # | Item | Slot (stage) | W x D (m) | H (m) | Spec, canon image | Silhouette cues | Palette | Trim | Signs | Boards | May stand in |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | Stacked interchange | x 0-384, over the street (2) | 384 x 384 | Decks 24 to 96 | 003 `stacked-interchange-v6.jpg` | Four curving tiers; one broken span tilted as a ramp; pillar forest | Deck, Pillar; Sodium | cable, pipe | E under it | a gantries, b facing decks | One per 3072 m |
| 2 | Street under highway and El | x 400-640 (1 El, 2 highway) | Street section | Decks 24, 40 | 019 `undercity-valley` | Decks overhead; tarps tied to pillars; trash river | Slum; pillar lamps only | cable | E | f torn | Under any viaduct |
| 3 | El terminal station | Over S 416-512 (1) | 24 x 96 | Deck 40, hall 56 | 025 `junction-station` (nearest) | Arched glass hall; stair tower; buffer stops | State; cyan transit sign | grille | none | a | Line ends, over an arterial |
| 4 | Night Bazaar (`place.night-bazaar`) | S 400-560 (1) | 160 x 64 | 8 to 24 | 028 `black-market-street`, `black-market-stall` | Stacked containers; patched tarps; one crowd lane under the El | Slum | cable, vent, shut | U, E; kr0 sign once, rebuilt in engine | none | Under the El, at a station stair |
| 5 | Chop Shop (`place.chop-shop`) | S 576-640 (1) | 64 x 64 | 24 | 026 `crew-garage` | 16 x 10 m shutter with a tag (a 6.5 m mech walks in standing), light spilling out; side stair; roof lookout with dish | Krew | esc, shut, dish, cable | Tag only (032) | none | Under a viaduct, away from State lamps |
| 6 | Market and shacks | S 656-720 (1) | 64 x 64, stalls 16-32 | 8 to 32 here, 8 to 48 elsewhere | 019 `undercity-market` | Awning rows; stalls on stumps; hung laundry | Slum | cable, vent | E | none | Station feet, ramps, under viaducts |
| 7 | Slum tenement and stalls | N 400-560, square N 528-560 (1) | 160 x 64, lots 8-24 | 16 to 64, +16 | 019 `undercity-stacks` | Leaning stacks; rope bridges and ladders; rooftop shacks; trash chute | Slum | esc, balc, dish, cable, ac | E | f torn | Slum, Undercity |
| 8 | Junction station | x 808-856, hall on z -24 (1) | 48 x 96 | Deck 40, hall 56 | 025 `junction-station` | Two lines crossing inside a glass hall over the street; glass footbridges | State; cyan transit sign | grille | none | a | Where two El lines meet |
| 9 | Metro kiosk | N 768-784, plinth strip (1) | 16 x 8 | 6 | No canon art | Stair canopy; cyan panel | State | vent | none | none | Street cells at a station |
| 10 | Residential megablock | N 896-992 (1) | 96 x 96 | 120 to 240 (200) | 025 background, 019 `undercity-stacks` | Courtyard or twin slabs; dense balcony and AC grid; skybridge | Stacks | balc, ac, tank, esc | E at foot | b at the top | The Stacks |
| 11 | Ordinary block | N 1008-1056 Stacks, N 1744-1792 Corp (1) | 48 x 48 | Zone band (96, 200) | 021 `tech-hq` foreground | Plain mass, setback, varied roof | Zone | tank, ac, vent, corn | Zone | Zone | Any (filler) |
| 12 | Depot | S 896-1024 (2) | 128 x 192 | Deck 40, shed 64 | No canon art | Deck of six sidings; long shed; gantry | State | grille, pipe | Transit sign | none | Off an El line by a junction |
| 13 | Police post | S 1040-1072 (1) | 32 x 48 | 24 to 40 | 024 `security-base` (nearest) | Small bunker; roof drone cradle; one red beacon | State | ant, vent | none | a | Stacks, Undercity, gates |
| 14 | Surveillance spire | S 1088-1096 (1) | 8 x 8 | 64 to 160 (128) | 024 `security-base` | Mast; cluster of many red searchlights; red banners | State | ant | none | none | Every zone, by gradient |
| 15 | Cybernetic factory | N 1152-1344 (1) | 192 x 256 | Halls 48-96, chimneys 120-200 | 022 `cyber-factory` | Sawtooth roofs; chimneys with plumes; robot-arm gantries; holo limb | Foundry | pipe, vent, tank | none | b showroom | Foundry Belt |
| 16 | Data centre campus | N 1360-1552 (1) | 192 x 192 | Halls 48-64, stacks 96 | 023 `power-data` | Windowless buttressed halls; roof fan banks; cable trunks | Infra; WinWarm status strips | ac, pipe, cable | none | none | Next to Xenu Spire, on a highway |
| 17 | Power plant | S 1152-1536 (1) | 384 x 384 | Halls 48, towers 160-200 | 023 `power-data` | Hyperboloid towers with rings of beacons; steam; pylons; switchyard; towers in the west half | Infra; megacorp-owned (kr0), so Ochre beacons, no GovRed | pipe, tank | none | b at the gate | Map edge, industrial side |
| 18 | Security base | S 1552-1744 (1) | 192 x 192 | Bunker 48-72, hive 96-128, spire 192 | 024 `security-base`, `drone-port`, `mech-hangar` | Walled compound with corner turrets; stepped bunker under the spire, spire at z -168 or further south; red-lit bays | State | ant, grille | none | a on the wall | Core edge; facing slum |
| 19 | Hospital | S 1808-1904 (1) | 96 x 96 | Podium 24, wards 120 to 160 (120) | 020 `hospital` | Cross-plan ward tower; curved ambulance ramp; helipad ring; queue canopy and gates | Cream, AwnTeal; cyan ring glyph | ac, vent | none | b health | Medical; not beside slum |
| 20 | Tech conglomerate HQ | N 1568-1664 (1) | 96 x 96 | 280 to 416 | 021 `tech-hq` | Glass blade on a guarded podium; hologram ring crown; forecourt projector | Corp | ant, vent | none | b on the podium | Xenu Spire |
| 21 | Uplink Crown, megacorp (`place.uplink-crowns`) | N 1680-1728 (1) | 48 x 48 plinth | 560 to 640 | 027 `uplink-tower` | Tapering lattice on a concrete plinth; stacked dishes under one giant dish; guy cables | Corp; Ochre beacons; cyan signal rings | dish, ant, cable | none | b panel; pink when hacked | 96 m over all within 512 m; Crowns 512 m apart |
| 22 | Avenue canyon | x 1936-2192 (2) | 120 wide, walls 56 deep | Walls 200 to 400 | 002 `avenue-canyon-v4.jpg` | Tower walls to the horizon; sky bridges; overturned trams | State walls | corn | none | a on the walls | The core's axis |
| 23 | Plaza | x 2192-2504 (2) | Disc R 152 | Domes 40 to 64 | 004 `plaza-siege-v3.jpg` | Open disc; domed towers; hologram projector; collapsing skybridge | State; Holo | corn | none | a on plinths | One per map |
| 24 | Uplink Crown, State | N 2320-2368, z 304 (2) | 48 x 48 plinth | 560 to 640 | 027 `uplink-tower` | As 21, with rings of red beacons | State; cyan signal rings | dish, ant, cable | none | a panel; pink when hacked | As 21 |
| 25 | Ministry tower | x 2520-2616 on the axis (2) | 96 x 96 | 240 to 416 | No canon sheet | Stepped ziggurat podium; blank slab; red rings at each setback | State | corn | none | a on the podium | Exactly one, in the core |
| 26 | Line ends: run-out, tunnel, gantry | Cross line (1), legs of row 1 (2) | Section 2 | Deck height | No canon art | Portal wall as a block's face; red gantry; deck into fog only where section 2 allows a run-out (not here) | State at the gantry | none | none | a gantry | Every map edge |

**Security base.** Where State units come from. One site holds a **command bunker** (sloped armoured skirt); a **drone port** (roof decks or a hive, 6 to 12 launch cradles of 8 m, red landing lights); a **mech hangar block** of 3 to 6 bays 16 to 24 m wide with doors 24 m tall, and one heavy bay with a 40 m door for the 28 m Warden; a **surveillance spire** on the bunker with its cluster of many searchlights sweeping **red** beams (kr0: keep it; canon draws them red, not white); a 16 m wall with a turret every 48 m; an apron and a 32 m gate onto an arterial or ramp within 192 m. A 64 m ring round the site caps buildings at 48 m, and the spire stands at least 64 m over anything within 192 m. At least one base touches the core, and one faces a slum patch. **Minimum counts per 2.4 km²** (scale with area, round up): 1 Ministry tower (exactly one per map), 1 security base, 2 police posts, 6 spires, 2 HQs, 1 data campus, 1 factory, 1 hospital, 3 megablocks, 2 slum patches, 3 markets, every station the lines need, 1 depot when rail is on, 1 Chop Shop and 1 Night Bazaar per slum district, 1 Uplink Crown per 2 km of length; 1 power plant per 6 km², at least 1.

## 5. Battle spaces in the network

**Avenue canyon:** Line 1 on its viaduct, the Junction station across it, the canyon leg overhead at 72 or 96 m; no new clutter on the 120 m floor. **Plaza siege:** no highway or El over the disc, the Plaza terminal at the mouth, metro Central beneath, the Ministry on the axis opposite the mouth; the 288 m disc stays clear for 4 crew mechs and the 28 m Warden. **Stacked interchange:** four legs meet, one per deck; the Undercity market fills the ground under it, keeping a 40 m lane loop clear. **Also:** the Junction hall, the depot deck, slum squares, factory and power plant yards, the base apron. Each fits 4 mechs and is reached by the macro walk.

## 6. Generator rules

**Order.** Every system draws from its own `Rng(seed * 1000003 + systemId)`. Steps today: areas; sites; interchanges and highways; El, stations and big sites; metro; trams; arterials; locals; zone map and slum patches; lots; types with minimum counts; details. Section 9 changes this order for the spike. Integer maths only (r-squared arcs, integer heights, `Geo` angles); weights 0 to 100, chances per mille. Highway corridors reserve `RHighway`, El lines `RRail` (pillar cells only); lots never claim a pillar cell. Elevated decks are macro `Box`es with nav on top; ramps and stair towers add nav. Legacy parity (the old 1536 m city byte-identical) ends when Metro Lab leaves Legacy, if the architect accepts the review's advice to freeze it as a golden.

**Checks to keep through the move (seeds 1 to 8, 42, 1234).** Network: every end legal; one graph component; crossing decks 12 m apart; stations over arterials, 256 m apart; junctions 384 m apart; interchange count and trunk. Zones: one core in the middle third; minimum counts; one Ministry in the core radius; no factory beside core; markets touch a station or ramp. Slum: share within the knob plus or minus 5 points; patches touch core or Xenu Spire; square and local in reach; nothing below 12 m over an alley; 6 of 8 shop kinds per patch. Sites: minimum footprints; 3 or more cooling towers of 160 m; base has 6 cradles, 3 bays, one 40 m door, the light cluster, a gate in reach. Walk: insertion reaches every leg, platform, depot deck, hospital ramp and square. Budget as in section 1.

**Review items still failing (2026-11-02 captures):** H1 built ends, H2 hard height caps and palettes, H3 a real slum, H4 base ring and spire, H5 colour roles, and M3 kerb cover every 48 to 64 m. Their rules are in sections 2 to 4; add a test when each is built.

## 7. Generation controls

Street and density numbers for the procedural city, sized for 8 m and kept for 6.5 m: arterials 40 m, locals 24, alleys 8; blocks 128 to 192 m; lots 48 to 80 m along the street; setback 8; building gap 16 (slum, avenue walls and districts exempt); 12 percent of non-slum lots stay open; towers at least 96 m apart. The live knob table and presets are build detail: see `design/prototypes/metrolab.md`.

## 8. Showcase Street

A hand-laid level in Metro Lab's picker (`design/prototypes/metrolab.md`). One straight street, a walk through society: from the Krew's garage under the concrete, up past the factories, to the Ministry. Each row of section 4 stands once, at true scale, with its trim, signs and boards. It is a gallery, so section 3's adjacency is waived; colour roles, the base's ring (section 4) and the line-end rule are not. Plot 2816 x 1024 m; x runs along the street, N is +z, S is -z. About 5.5 minutes on foot at 8 m/s.

**Street section** (the axis sits on a cell centre, so every edge is on the 8 m grid):

| Band | From the axis (m) | Holds |
| --- | --- | --- |
| Median | 0 to 4 | Highway pillars only; otherwise painted |
| Lanes | 4 to 20 | 16 m each way, always clear: Hardlight's two-mechs-abreast square, about 3 widths of the 6.5 m mech; 4 mechs fit abreast across both |
| Pavement and kerb | 20 to 28 | Kerb line at 20, flush in voxels; lamps 6 m tall (about a mech) every 32 m on the street side (x over 880) |
| Plinth strip | 28 to 36 | Plinths and kiosks; a label stop for each row |
| Lot | 36 onward | Standard depth 64 or 96; sites use their true depth |

Face to face is 72 m, about 11 mech heights, so a 6.5 m mech reads small against every front, as in the concepts. Widths stay on the 8 m grid; a narrower street would need 4 m cells. Lots sit 16 m apart. Headroom over lanes, pavement and alleys is at least 12 m (Hardlight's `NavClear` 11). Over x 400-640 the highway runs on the median; the El runs at z -60 to -48 over the S lots, so nothing under it passes 32 m. x 640-760 on the N side stays open under the highway's bend, and the east leg's 32 m corridor from the bend north to its portal is reserved from Stage 1 on: no row, filler or backdrop block stands in either. From x 1904 the street flares over 32 m to the 120 m avenue floor, and it ends at the Ministry. **Networks on the street** (all ends legal): the El runs from the terminal (row 3) to the Junction station (row 8); the Cross line passes through it at x 832 and ends in a tunnel portal at each plot edge, with the depot on a junction at z -132. The interchange's east leg bends north (R 104) at x 640 and ends in a tunnel portal at the N edge; its other legs end in a tunnel portal and a checkpoint gantry. No run-out on the Showcase (section 2: its overview sees both edges of the 1024 m plot); the run-out is reviewed on the procedural city. Each portal wall is the end face of a backdrop block at least 64 m wide, 64 m deep and 64 m tall (El) or 48 m (highway), not a lone wall.

**Stages.** Stage 1 builds rows marked 1: the street, x 400-1904, with the El and Cross line. Stage 2 adds the interchange and highway, depot, avenue, plaza, State Crown and Ministry. **Stops.** Each row is a stop: a key jumps to it; the eye shot stands 48 m out at 16 m up; for a row over 96 m tall it stands in the street lane about 1.2 x the row's height back (at most 400 m), aimed at mid-height. Every eye shot has a clear line of sight to its row. The hero shot pulls back until the top fits. The label (set in engine) shows row, name, spec id and status, marking proposed names as proposed.

**Objects on plinths.** 8 x 8 m plinths, 2 m tall, 24 m apart, each by the zone it belongs to, at true scale with a 6.5 m mech outline beside the first. Sign kinds on the street: the 8 everyday kinds on rows 6 and 7 (shrine and water seller have no matching art yet); cyber cafe, VR escape room, adult VR parlour, hugging lounge, hostess club, karaoke, capsule hotel, mahjong den and cyber clinic in the Bazaar.

| Zone stretch | Objects (height or size in m) | Source |
| --- | --- | --- |
| Undercity, x 400-880 | Trash heap 4-8; burning barrel 1.5; steaming manhole 2 across; bench 2; crew tags and fist-in-gear mural on a wall panel | 032 |
| Stacks, x 896-1136 | Lamp post 6; three vending machines 2.5; kiosk 3.5; open-lot set N 1072-1136: parking, car 10 x 3 x 5 | 032, generator |
| Foundry, x 1152-1552 | Container 12 x 6 x 6; pipe run; water tanks 8; AC bank 2-4; dish 4-8; antennas 6-12; vent; cable reel; pylon 24 | 031, 023, generator |
| Facade wall, x 1360-1552 | One wall panel with fire escape, balcony, shutters, cornice and grille | 031 |
| Base, x 1552-1744 | Red barricade 1.5; stencilled barrier 12 x 3 x 2; bollard 1.5; drone charging post 8; wall turret | 032, 024 |
| Corp, x 1568-1800 | Billboard frame with an ad; rooftop frame; torn tagged board | 030 |
| State, x 1936 on | Overturned tram 24 x 6 x 8; plaza plinth 16 x 16 x 6 with a State poster; planter 12 x 12 x 6 | 002, 004, generator |

## 9. District spike

One district built districts-first, beside the old method, to decide the architecture (review of 2026-11-03). **Pick: a Slum against the core's edge**, not Stacks. A Stacks district is a regular grid, so it would hardly differ from what we have and would prove little. The slum has the biggest gap to canon (H3; the city map's slums are irregular and fill the loops round the red core), answers kr0's ask for more of them, uses the sign and trim kits hardest, and gives the strongest contrast. It also climbs from the Undercity to a podium, like Hardlight's five bands, so captures can sit beside Hardlight's level in the picker (section 10).

**Plot.** 1024 x 1024 m, seed 4. A State core strip 192 m deep on the old grid runs along the south side, then a **wall road** (40 m arterial, Sodium-lit) with a 16 m State wall on its slum side, broken by 1 or 2 **gates** 32 m wide, at least 256 m apart. GovRed only at gates. Stacks filler on the old grid surrounds the rest, so captures compare old and new directly.

**Order** (own `Rng`, every step integer). (1) Core edge and gates. (2) **Network graph before streets.** Node kinds: Portal (RunOut, Tunnel, Checkpoint), Interchange, Junction, Station, Terminal, Depot, Landing, Gate; only Portal, Terminal, Depot and Gate may have degree 1. (3) **Region growth** on a 32 m lattice from a seed 256 m off the wall: cheapest-first flood, step cost 32 plus a hash of 0 to 24, blocked by the road, plot margin and corridors, until the area reaches 0.30 to 0.45 km²; fill holes; trim spurs under 64 m wide. (4) A **ring arterial** (40 m) follows the region's outer edge, with bends of 45 degrees or less; a **spine** arterial (40 m) runs from a gate to the ring at the district's angle. (5) Reserve POIs, then **fight streets**, then **alleys**, then lots and types, then dressing.

**Street grammar.** **Grid angle:** integer direction (3, 1) or (2, 1), 18 or 27 degrees off the core grid, drawn from the seed, with its perpendicular. **Fight streets:** 20 m clear measured across the line (Hardlight's side street, 4 widths of the 6.5 m mech), every 160 to 224 m along the spine and every 224 to 320 m across it. **Blocks:** 96 to 128 m by 64 to 96 m between them. **Alleys:** 8 m at a 32 m pitch, jittered by one cell; dogleg so no straight run passes 96 m; every alley joins a street or alley at both ends; rasterise edges 4-connected, so no link is corner-to-corner. **Lots:** 8 to 24 m, slightly off-square; at least 80 percent of block ground built.

**Height.** Tenements 16 to 64 m, rooftop shacks to a hard cap of 80, median at most 48; 8 to 32 m under the El. Core strip stays 160 m or more, so the step at the wall reads. **Palette.** Slum (section 4); no Sodium inside the ring except pillar lamps; tags thicken away from the wall.

**What crosses it, with its graph ends.** El, 12 m at 40 m: across the district, one station over the spine; run-outs at both plot edges. Highway leg, 32 m at 24 m: along the outer ring, one ramp pair landing on it; a tunnel portal and a run-out. Metro: under the spine, one station, two kiosks; tunnel portals. Spine: a gate (checkpoint) and a ring junction.

**POI placement.** One Night Bazaar, at least 96 x 48 m, in the El's 64 m band, touching the station stair. One Chop Shop under the El or highway, on a fight street, at least 192 m from any gate, police post and wall-road lamp. One 32 x 32 m square per 128 x 128 m of district. A police post at each gate; surveillance spires on the wall road only, one per 256 m. One Uplink Crown on the core strip, at the end of the spine's sightline. No hospital; no security base in this plot. State posters on the wall facing in, every 48 m; megacorp ads only on faces toward the highway.

**Checks that become EditMode tests (8; seeds 1 to 8; determinism stays on the existing plan-hash goldens and is not counted):**
1. **Region:** one 4-connected piece; area 0.30 to 0.45 km²; at least 256 m along the wall road; no cell in the core strip.
2. **Grammar:** every fight street and alley edge runs along the district's direction or its perpendicular, doglegs excepted; that direction is 15 degrees or more off the core grid; no straight alley run over 96 m.
3. **Walk:** all street and alley cells form one 4-connected set reached from a gate by the macro walk; every lot touches one; fight streets 20 m clear; nothing below 12 m over any of them.
4. **Network ends:** the graph is one component; every degree-1 node is a Portal, Terminal, Depot or Gate; every Portal has its built object; the El and highway cross only with 12 m between decks.
5. **Height:** no roof over 80 m; median at most 48; core strip median at least 160; block coverage at least 80 percent.
6. **Colour roles:** no brand pink emissive (`NeonPink` or `PadPaint`) outside crew tags, crew holograms, Krew lots and shop fronts under the shop-neon allowance; no GovRed on any non-State object, the power plant included; cyan emissive only in section 4's list (shop fronts included); no Sodium inside the ring but pillar lamps; 70 percent of lots on the Slum palette. Runs on the Showcase too.
7. **POIs:** Bazaar under the El and touching the stair; Chop Shop under a deck and 192 m clear; square count; a post at each gate; at least 6 of 8 shop kinds.
8. **Showcase manifest:** every row of section 4 built so far stands in each of its slots and nowhere else, with a spec id and an existing canon file (or marked no art); no two slots overlap on the same layer (ground or deck; the terminal and junction hall stand over other rows on purpose); lanes hold nothing but median pillars.

## 10. Hardlight scale

The flow is one way (kr0, 2026-11-07): Metro Lab loads Hardlight's real level to show it, and nothing goes back. Hardlight's level, `RaidGen` and the GDD's generated district do not change, and Metro Lab exports nothing.

**Hardlight's scale, for reference.** Its district is 400 x 336 x 96 m, with 1 m voxels, 20 m side streets and a 34 m transit deck. Its walk from insertion to podium crosses five bands, with waves landing 60 to 100 m along it; the GDD asks for 75 percent of the street clear for two mechs abreast (16 m). Its gaps: 3 m for the mech, 5 m for walkers and Bulwarks, 7 m for Elites, 9 m for the boss.

**Use in planning.** The Showcase lanes and the spike's fight streets are sized from these numbers (sections 8, 9). A city-planner review of Hardlight's level in the picker checks its street, gap and headroom sizes and colour roles against section 4, and writes findings to `feedback/synthetic/city-planner/`, not changes.
