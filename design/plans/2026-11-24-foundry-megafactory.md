# Foundry as a mega factory: critique, plan and hand-off (2026-11-24)

kr0: "I still feel like the map doesn't read like mega factory industrial dystopian. Shouldn't we be inside? For some of it. Let's do a deep critic of the zone and provide suggestions and a break down of work we can hand off. Some agents will have to use blender to create more assets or adjust the kr0 kit."

References: `art/hardlight/refs/2026-11-24-megafactory-kr0/` (01 smog skyline over a sea of pipes; 02 an enclosed melt hall with ladle cranes and catwalk layers; 03 a casting floor at human scale). Today's game: `art/hardlight/playtest/2026-11-24-foundry-screencast/`.

Another thread ran the same critique the same morning (d3ce7d61): `design/reports/2026-11-24-foundry-megafactory-critique.md`, `design/reports/2026-11-24-foundry-interior-feasibility.md`, `art/specs/ASSET-105-foundry-megafactory-gaps.md` (and a 2D mock of the furnace gate in `art/hardlight/playtest/2026-11-24-foundry-megafactory/`). They agree on the diagnosis; this plan's slices, coordinates and Blender packages complement them, and the two should be merged into one hand-off list with kr0.

Sources here (three separate critics, read-only):
- Look: `feedback/synthetic/tech-artist/2026-11-24-foundry-megafactory-look-worker.md` (the other thread's is at `...-look.md`)
- Layout and interiors: `feedback/synthetic/city-planner/2026-11-24-foundry-megafactory-layout.md` (rules I1-I7, coordinates)
- Assets and kit: `art/specs/ASSET-106-foundry-megafactory-kit.md` (about 60 pieces, packages P0, PA-PG)

## Why it reads as a town, not a mega factory

1. **A nice day.** Blue sky, white cumulus and a cream sun; a bright day key (1.15) and thin day fog (30% of night's, from 160 m). The refs are about 80% dark, with molten orange as the only strong colour.
2. **Cheerful colours everywhere.** The kit's brick, teal, mustard and blue sit in full sun. Only the furnace works wear kr0's soot rust and gunmetal.
3. **Streets between blocks.** 17 housing and workshop blocks against 6 halls and 1 shed of about the same footprint. Each hall stands alone with a 25 m street on every side, and about 82% of the play core is open sky.
4. **Halls dressed as apartments.** Window grids, wall AC units, cables and shop-like base bays.
5. **Nothing overhead, nothing inside.** One pipe run, on the north edge where no mission goes. No player ever goes into a building, and the one open hall is lit like the street.
6. **No scale and no process.** Hero pieces appear once each, the floors are empty 8 m slabs, there are no railings, ladders, doors or workers, and no molten pour is visible from play.

## The answer to "shouldn't we be inside?": yes, for some of it

Roof the lane, not the halls: the solid halls become the interior's walls. A roof needs **at least 28-30 m clear** (the chase lens 7.5 m over an 8 m mech, a 14 m interior deck, margin). At pitch 12 and FOV 60 the roof then fills the top quarter to third of the frame, which is what reads as inside. Roofs are solid voxels, can't be destroyed and can't be stood on.

| Interior | Where (foundry.json) | What it carries |
| --- | --- | --- |
| **Casting hall** (first) | over the Convoy run, x 244-316, z 42-102 (72 x 60 m), 30 m clear | two overhead ladle cranes; the ladle pour H2b, the crane sweep H8 and spawn door D3 end up inside |
| Rolling-mill aisle | over the canyon street, x 182-220, z 160-272, 30 m clear | the conveyor deck at 12-14 m becomes the interior catwalk; hopper hazard H5 inside |
| Pump hall | Sabotage site 3, x 240-300, z 366-424, 26 m clear | the service tunnel arrives inside; the roof route ends at an upper door |
| Link bays | canyon gaps (x 262-287, z 140-193; x 260-285 and 325-349, z 218-271) | the halls read as one works block |
| Assembly bay | first east hall, x 444-490, z 206-250 | door D11 becomes the bay door; a half-built frame inside |

The Uplink yard and the three relays stay outdoors. The rules that hold: the Convoy lane's 24 m walls and 16 m chokes, relays 90 m apart, K25 with the furnace exception (every roof 34 m or lower).

## Work breakdown, in hand-off slices

Order: **S1 first** (cheap, no decisions beyond the toggle, shows kr0 the direction), then S2 and the Blender packages that need no map change in parallel, then the inside slices once kr0 says yes.

| Slice | What | Who | Size | Needs kr0 | Depends on |
| --- | --- | --- | --- | --- | --- |
| **S1 Smog day** | Foundry day key: teal-grey sky, no cumulus or sun, fog `#6a7676` 60-360 m, day share 0.3 → 0.7, key 1.15 → 0.75; layered distance haze; Foundry night nearer the Undercity's. Behind a `LookProfile` toggle for an A/B | tech-artist | S | no (A/B for kr0) | none |
| **S2 Sooted works palette** | Foundry-only: brick → `#7a4636`, teal → `#3f5f66`; mustard kept for crane steel and hazard trims; pink, cyan and State red become the only loud colours | tech-artist | S-M | **yes** (changes the canon kit's look in one district) | none |
| **S3 Skyline and outdoor density** | Blender PF (pipe-sea modules, 90 m chimneys and clusters, skyline cards, tank banks, gasholder, flare stack) + the painted skyline band; then placement: a 3-tier pipe rack on the north bund and street crossings at least 14 m up, something overhead at least every 64 m of lane | art-director/Blender (PF), then implementer (`kitPieces`), tech-artist (band) | M | no | none |
| **S4 Works faces** | Blender PG (cladding, louvre, fan and duct bays, steel corner column, roof flue and extract hood) + the hall recipe: no AC, cables or window grids on halls, a clerestory band only | art-director/Blender (PG), implementer (KitPlan recipe), city-planner (K4) | M | **yes** (narrows kr0's 2026-11-20 hall marks) | none |
| **S5 Housing becomes works** | H1 substation, H3 tank farm, H4 bunker row, H5 compressor house, H6 bag house; H2 stays as fenced company barracks. Footprints and height caps unchanged | implementer (lot swaps), art-director/Blender (works kit) | M | **yes** (reverses the 2026-11-20 housing choice) | S3/S4 pieces |
| **S6 Hall kit and cranes** | Blender PA (melt hall shell, new set `m`: columns, buttresses, wall bays inner and outer, mech portal, trusses at 32/40/48 m, roof deck, ridge lantern, crane runway), PB (overhead ladle crane), PD (grated floors, catwalks, stairs, ladders, operator cab) | art-director/Blender, 3 runs | L | no (assets only) | none (PB and PD on PA's frame) |
| **S7 Casting hall** (the first inside) | Roof over the run x 244-316, z 42-102; interior rules I1-I7; nav and walk treat the floor under a roof as floor; drones fly in through the portals; nothing spawns or drops under a roof; the camera and the roof fade generalised from the furnace bay; interior light (S8) | architect → implementer, juicer; city-planner rules; full crew (Sim and map) | L | **yes** (a roofed Convoy lane) | S6 |
| **S8 Interior light** | Up to 4 box volumes where the sun key drops to 8%, ambient near-black, warm smoke fog, molten light pools (`#ff7a1e`, core `#ffd08a`, at most 8 on web), heat columns; an EditMode test | tech-artist | M | no | S7's volumes |
| **S9 Melt and cast floor** | Blender PC (ladle, pour stream, arc furnace hero, converter, tundish car, caster, runout tables, slag pot car, scrap bucket, ingot stack) + placement inside the casting hall; a ladle pour cycle, sparks and steam (juicer) | art-director/Blender, implementer, juicer | M-L | a pour as a hazard is a GDD rule (kr0) | S7 |
| **S10 More interiors** | Rolling-mill aisle, pump hall, link bays, assembly bay, each a slice like S7 | full crew | L each | the east halls at 40 m (kr0) | S7 |
| **S11 Pipe walls and ducts** | Blender PE (duct wall, pipe bundle, fume duct with elbow and riser, fume hood) for the interiors | art-director/Blender | M | no | S6 |
| P0 (optional) | 4 ink-look concept images (melt hall at the chase camera, casting floor, pipe sea, works faces) | art-director (credits, at most 20) | S | **yes** (skip if the refs are enough) | none |

Ready to hand off now, with no decision needed: **S1**, **S3**, **S6** and **S11** (Blender asset runs cost no credits, about 1-2 h each, and one at a time per kit folder).

## Decisions for kr0

1. **Inside:** start with the casting hall on the Convoy run (a roofed Convoy lane), then decide on more?
2. **Palette:** soot the kit colours in the Foundry only (S2)?
3. **Hall faces:** halls lose window grids, AC and cables (S4)?
4. **Housing:** turn H1, H3-H6 into works (S5), keeping H2 as barracks?
5. **Day:** should op 2 still start in a sunny day, or in smog (S1)?
6. **People:** tiny State worker silhouettes in the halls, yes or no?
7. **Concepts:** run P0 (4 images, at most 20 credits) before the Blender packages, or go straight from your refs?

## Risks

- **Web budget:** about 25-40k triangles per interior, plus more skyline and pipes. The tech-artist measures each slice against the 30 fps web floor; shadows can't carry interiors (shadow distance is 50 m), so the interior light is a volume model.
- **Co-op:** roofs, cranes and pours are world and sim changes, so each gets a protocol bump and a co-op replay check.
- **Kit rules:** city-planning freezes hall heights today; I1-I7 and the K8/K21 amendments are the city-planner's to write.

## Slice e0: interior record (architect, 2026-11-24; TDD-D55 Proposed)

kr0 chose to put a big part of the Foundry map inside halls, the Convoy run included. Slice e0 is slice 1 of `design/reports/2026-11-24-foundry-interior-feasibility.md`: the data and the queries, no geometry, no rule change.

- **What:** `ext.interiors` on an authored map, one item per roofed hall: `id`, `rect` [x0,z0,x1,z1], `floorY`, `ceilY` (underside of the trusses; 40 m clear on the Foundry), `roofY`, `bays` (flat, 4 ints each: open roof bays) and `portals` (flat, 6 ints each: x0,z0,x1,z1,floorY,h). Metres, map y (street top = 0), rects half-open. Flat lists because an ext item holds integers, strings and flat int arrays only (`MapExt`), so no `AuthoredMap` parser change and no format bump.
- **Where:** `Gen/Interiors.cs` (`IRect`, `IPortal`, `Interior`, `InteriorSet` and its queries), `Gen/Maps/MapInteriors.cs` (validating reader), `RaidLevel.Interiors` (never null; `InteriorSet.Empty`), set in `FoundryMapLevel.Finish` and in `AuthoredMap.Build`'s Undercity path. No `RaidGen` pass-through is needed. `AuthoredMap` only reads, so there is no serializer to round-trip; the tests parse inline JSON and also build the real Foundry with a hall added in memory.
- **Not hashed:** nothing reads it in a rule yet, so no grid, state or Hello hash moves. `foundry.json` gets no record here, so its text hash and the pinned `GridHash` stand and there is no protocol bump. Slice 2 adds the record and the hall prims to `foundry.json`: that changes the authored-maps hash and bumps the protocol (kr0 owns the bump).
- **How later slices use it:** slice 3 (spawn cap): `CeilingAt` / `UnderRoof` cap the start height of spawns and drops that land inside a rect; open bays and portals stay exempt (the rule hashes what it reads). Slice 4 (immune shell): `Rect` and `RoofY` mark the shell voxels for `District.Immune`. Slices 5 and 6 (roof cut, camera): views read `InteriorAt` and `UnderRoof`. Slice 7: rain mute, interior light and relay beam clamp read `UnderRoof` / `InOpenBay`.
- **Tests (sim tier, `Gen/Tests/InteriorTests.cs`):** empty map, parse of every field, each query and its edges, bad records throw with the id, parse is repeatable, and the real Foundry builds the same grid hash with and without a record. `FoundryMapBakeTests` and `FoundryMapLintTests` stay green.
- **Out of scope:** hall geometry, `foundry.json`, `undercity.json`, views, `Net/`, palette and look files, any rule that reads the record.
- **Specialists:** none (data only, no Player moment).
