---
id: ASSET-105
name: Foundry megafactory critique and kit gap list (megahall interior, exterior megastructures, changes to the existing kits)
category: level
status: spec
owner: art-director
lore_ids: [place.the-city, faction.government]
target: concept
size: "proposal: critique, piece list, reference plan, Blender work packages"
format: md
tool: hand
model: "none: no generation, no meshes, 0 CU. A proposal for kr0"
credit_budget: 0
reference_images: [art/levels/foundry-belt/canon/industrial-assembly-bay-v1.jpg, art/levels/foundry-belt/canon/industrial-blast-furnace-v1.jpg, art/levels/foundry-belt/canon/industrial-pipe-run-v1.jpg, art/levels/foundry-belt/canon/industrial-key-street-v1.jpg, art/levels/foundry-belt/canon/industrial-cooling-tower-v1.jpg]
canon: []
tags: [foundry, industrial, megafactory, megahall, interior, critique, gap-list, kit, blender, proposal, hardlight]
updated: 2026-11-29
---

**Proposal, nothing here is decided.** `status: spec` because `npm test` (`tests/art/spec-check.mjs`) allows only spec, drafting, review, canon, retired, and needs an `ASSET-NNN-` file name: this is the next free id, ASSET-105. Read it as "proposed". The numbers ASSET-106 to 112 below are suggestions; each package takes the next free id when it starts.

## Why

kr0, 2026-11-24, with three reference images: "I still feel like the map doesn't read like mega factory industrial dystopian. Shouldn't we be inside? For some of it. Let's do a deep critic of the zone and provide suggestions and a break down of work we can hand off. Some agents will have to use blender to create more assets or adjust the kr0 kit."

The three images are third-party and inspiration only: not in the repo, never fed to a model. What they show, in kinds and sizes:

- **Exterior:** cooling towers of 100 m and more behind a row of eight or more identical domed stoves, pipe runs 4 to 6 m across on cradles filling the ground plane, masts, a catwalk in the foreground. A person is a speck.
- **Megahall interior:** three or four overhead bridge cranes one behind the other, each with a trolley the size of a house, stacked steel platforms on a column grid, ducts down every wall, ladles, molten pits. The floor is hardly seen: the air is full of structure.
- **Melt shop:** a tilting ladle pouring, arc furnaces on plinths, a slag pot as tall as a truck, a heavy carrier, floor grates, stairs and catwalks, big ducts. People stand next to everything, so every size reads.

Common to all three: one colour family (soot, rust, steel) with fire as the only saturated colour; the same giant unit repeated; structure overhead and in mid-air; people-sized stairs and rails on every giant.

## 1. Inventory: what the Foundry kits hold today

Mech 8 m, pilot 1.8 m. "Mechs" below = height over 8. Sources: `art/hardlight/kit/foundry/pieces.json`, the `<pkg>-pieces.json` tables, `FoundryHeroes.*.cs` constants. 130 GLBs under `unity/Assets/Hardlight/Art/Meshes/FoundryKit/{Conveyor,Cranes,H,Landmarks,Pack,Pipes,Props}` plus the F and G pieces at its top level.

| Set (spec, status) | Role | Pieces and sizes (m) | Biggest, in mechs |
| --- | --- | --- | --- |
| F hall walls (ASSET-081, canon) | S, skin on voxel halls | Bays 4 x 4 (blank, window, pair, deep, plated, furnace band); base bays 4 x 8 and 8 x 8; piers 2, 3, 4 x 16; buttress 1 x 16; parapet and cornice 4 x 1; sawtooth roof 4 x 8 x 3.2. Loading door opening 5.2 x 6.2 | Pier 2. A hall is 7 to 8 storeys (about 4 mechs) but solid: no interior |
| F clutter and Pack | D | Downpipe 1 x 4, pipe 4 x 1, canopy 4 x 1.1, AC 4 x 2 x 1.5, wall AC, drain, manhole | Under 0.5 |
| H housing (ASSET-086, canon) | S, skin on tenements and workshops | Bays 4 x 3 (blank, window, plated), base 4 x 4 (blank, shutter, workshop front), piers x 16, parapet, cornice, deck, canopy, fire escape | 3 m storeys: a residential read |
| G ground (ASSET-094, canon) | S and D | Plinths 4 x 4 and 4 x 8 x 0.3, loading ramp 8 x 8 x 1.65, bollard, pump stub, trench end, buffer stop, bolt plate; 8 m tile atlas | 0.2 |
| Landmarks (ASSET-085, canon) | S replace-mode | Smelter stack 8 x 8 x 60; cooling tower 34 across x 50; ladle gantry 60 x 12 x 33.6; conveyor bridge module 4 x 4 x 4; State booth 4 x 4 x 4; spire top 10 x 10 x 48 | Stack 7.5, tower 6, gantry 4 |
| Pipes (ASSET-095, canon) | S and D | Giant pipe module 8 long in a 7 x 7 envelope (barrel about 4.6 to 5.8 across), bellows, two elbows, cradle 3 x 6 x 2.5, end housing 8 x 8 x 10, racks 8 x 6 x 9.6 and 12.6, pipe bridge 24 span x 16.4, bridge tower, truss 8, valve cluster | Bridge 2 |
| Cranes (ASSET-097, canon) | S and D (turning parts) | Portal crane 18.4 x 14.4 x 16 with a 40 m jib; slewing crane 10 x 10 x 12 with a 56.5 m jib; yard gantry 30 span x 40 run x 15.2 | 2 (jib tip 3.5) |
| Conveyor (ASSET-096, canon) | S and D | Gallery module 4 x 4 x 4, trestle 2 x 6 x 16, transfer tower 10 x 10 x 24 (and 4-way), stair 6 x 2 x 5.1, hopper 6 x 6 x 8 | Tower 3 |
| Yard props (ASSET-099, canon) | S cover and D | Tanks 8 x 10 and 12 x 14, tank car 16 x 3 x 4.5, height gate 24 to 34 wide x 16, masts 16 and 20, transformer, fan unit, bund wall, sandbags, bottle rack | Mast 2.5 |
| War-machine works (ASSET-098, canon) | View-only giants, S cover in play | War machine 42 x 24 x 61.6 (three build stages, standing and lying), test stand 20 x 20 x 40, limb cradles 9 to 14 long x 7, plate rack 8 x 4 x 6, well wagon 26 x 4 x 2, line module (table says 16 x 28 x 72; check, the sheet shows a low overhead module) | Machine 7.7 |
| Code-built heroes (`FoundryHeroes.Furnace/Plant/Bay.cs`, no GLB) | **View only: no collider, no voxel** | Blast furnace works x 1.3: head frame deck about 100, chimney about 109, three stoves 26 across x 65 to the dome top, gas main 4 across at 22 up. Nuclear plant: towers 122 and 132, dome 52 across. Assembly bay 60 x 120, eave 73, ridge 81, a crane at 60 | 10 to 16 |
| kr0's kitbash (ASSET-102, canon; `art/hardlight/kit/kitbash/`) | Undercity dressing | 14 packs (modular buildings, mega skyline, megablocks, HVAC and piping arrays, barriers, skywalks). Final colour in `COLOR_0`, no UVs. Only 15 `uc-kit-*` roof meshes ship | Not used in the Foundry |

**The scale finding.** We already own reference-scale things: the chimney, the stoves, the plant towers and the assembly bay match kr0's references (100 m and more). But every one of them is a view-only backdrop off the play grid. Everything the mech can touch, stand on or hide behind tops out at 2 to 4 mechs and is built from 4 m bays and 3 m storeys:

| Thing | Ours, in play | References |
| --- | --- | --- |
| Towers and stacks | Cooling tower mesh 50 (the kept concept ASSET-089 says 115 to 140); stack 60 | 100 m and more, several in a row |
| Pipes | 4.6 to 5.8 across: right size. But laid as single runs, mostly at ground level | 4 to 6 across, in fields of five to ten, crossing over streets |
| Cranes | Yard gantry 30 span at 15 up; no bridge crane inside anything | 40 to 60 m halls, crane rails at 25 to 35 up, three or four cranes in one view |
| Stoves | Three, view only | Rows of eight and more |
| Doors | 5.2 x 6.2: an 8 m mech cannot walk through any door we have | Hall portals a mech-sized machine drives through |
| Interiors | None. Halls are solid voxel boxes with wall skins | The whole subject of two of the three references |

## 2. What reads wrong in the captures, at the asset level

Captures: `art/hardlight/playtest/2026-11-23-foundry-furnace/after/01` to `07`, `art/hardlight/playtest/2026-11-24-foundry-screencast/contact-sheet.jpg`. Checked against the kept concepts `industrial-blast-furnace-v1.jpg`, `industrial-assembly-bay-v1.jpg`, `industrial-key-street-v1.jpg`.

1. **The housing kit dominates.** In 04 (Uplink west leg, night) the frame is tenements with lit windows, fire escapes and neon blade signs; the furnace is a 60 px silhouette behind them. In 01 the nearest masses are two-storey shuttered blocks. Shutters, awnings, AC units and glyph signs say "shopping street". There is no industrial piece in the foreground of four of the seven frames.
2. **Bright per-building colour.** Teal, yellow, brick orange and blue blocks, one colour per building (01, 05, contact sheet frames 2 to 4). The kept concepts are one soot and rust family with fire as the only saturated colour. The heroes got the works palette on 2026-11-23; the kit buildings in front of them still take the district map (`BoardPalette.District`), so the loudest colours on screen are housing.
3. **Toy scale where the mech stands.** The mech is as tall as a hall's base band and taller than every workshop block. Shutter doors are 3 m. Nothing in play is taller than about 4 mechs, and that is a flat wall. The giants (furnace, chimney, towers) take under a tenth of the frame height from the streets.
4. **Empty sky, empty air.** Half of each frame is sky. Overhead structure appears once: the ladle gantry at the furnace gate (05), the best frame we have, and it works because something huge hangs over the mech. Nowhere else is there a pipe, bridge, crane or gallery above the mech's head. The references put structure at 10, 20 and 30 m in every view.
5. **No repetition of giant units.** One furnace, one gantry, three stoves, two towers far away. The references read as industry because the same 40 m unit repeats eight times. Our variety per block works against it.
6. **Flat open ground.** Depot and Warden arena (01, contact sheet 5) are bare asphalt with road paint: a car park. No rails in the floor, no trenches, no pits, no slag, no stock piles as cover.
7. **Nothing glows at mech level.** Heat is far away (flare, monitor). The melt-shop reference lights the whole scene from pours and furnace doors at ground level.
8. **No scale cues on big pieces in play.** Stairs, railings and ladders exist on the conveyor tower and cranes but few stand near the routes.
9. **The gantry and bridge read near State red.** The orange-red gantry in 05 sits close to GovRed. Red is the State's colour; structure should be soot rust and gunmetal with bone bands.

**Answer to "shouldn't we be inside?": yes, for the middle of the district.** A megahall the mech fights in fixes 3, 4, 5, 7 and 8 at once, because walls and roof put structure on every side of the camera. It is also the largest gap: we have no interior piece at all.

## 3. The gap list

Role: **S** = structure the mech collides with or stands on, skinned over voxels; **D** = dressing, view only. Triangle budgets are LOD0 / LOD1 / LOD2 and follow the existing classes: bay 80 / 16, clutter 150 / 0, in-play works pieces 1200 / 400 / 120, cranes 2000 / 700 / 200, landmarks 8000 / 3000 / 800. Work: **new** (new Blender script), **adjust** (change or variant of an existing script), **reuse** (no Blender work). Effort per piece for one Blender agent, built, checked and on a preview sheet: **S** under an hour, **M** one to two hours, **L** half a day. All pieces use the role colours and existing F atlas strips (no new strip).

**The first hall, as a target for sizing (proposal):** nave 40 m clear span, columns every 8 m, crane rail at 24 m, truss underside at 32 m, ridge at 40 m with an open monitor strip 8 m wide; two side aisles 16 m wide with mezzanine decks at 8 m and 16 m; 96 to 128 m long; a 16 x 16 m portal at each end. The chase camera (19 m back, 12 degrees down) sits about 4 m over the mech, well under the trusses.

### (a) Megahall interior

| Id | Size (m) | Role | Budget | Work | Pri | Effort | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `hall-column-32` | 2 x 2 x 32 | S | 300 / 80 / 24 | new | P0 | M | Built-up column, impact guard at the foot, crane corbel at 24, ladder cage as scale cue |
| `hall-truss-40` | 40 x 1 x 6 | D | 600 / 160 / 40 | new | P0 | M | Nave roof truss, underside at 32 |
| `hall-truss-16` | 16 x 1 x 3 | D | 240 / 64 / 16 | new | P0 | S | Aisle truss |
| `hall-roof-deck-8` | 8 x 8 | D | 24 / 8 | new | P0 | S | Roof panel seen from below, purlins; rust roof strip |
| `hall-roof-monitor-8` | 8 x 8 x 4 | D | 120 / 24 | new | P0 | S | Raised monitor with an open slot and glazed sides: sky, rain and light shafts come in |
| `hall-crane-rail-8` | 8 x 1 x 1.6 | D | 60 / 12 | new | P0 | S | Runway girder and rail, sits on the corbels |
| `hall-bridge-crane-40` | 40 x 8 x 6 | D (moves) | 2000 / 700 / 200 | new, from `cranes_common.py` | P0 | L | Double girder, end trucks, walkway and rails, festoon. Two or three per hall |
| `hall-crane-trolley` | 10 x 8 x 5 | D | 700 / 200 / 60 | new | P0 | M | Machinery house on the bridge, drum, cab below |
| `hall-ladle-hung` | 6 across, 12 with the lifting beam | D, glow | 600 / 180 / 50 | adjust (ladle from `build_landmarks.py`) | P0 | M | Hook block, lifting beam, ladle with a glowing top |
| `hall-portal-16` | 24 x 20 frame, 16 x 16 opening | S | 300 / 60 / 20 | new | P0 | M | The door a mech walks through. Rolled door box, hazard header, a 2 m personnel door beside it for scale |
| `hall-gable-40` | 40 x 8 | S | 60 / 12 | new | P0 | S | Gable end over the portal, louvre |
| `hall-pier-32` | 2 x 32 | S | 120 / 24 | adjust (`corner-pier`) | P0 | S | The 16 m pier doubled, belts at 8 and 24 |
| Inner wall lining | 4 x 4, 4 x 8 | S | as built | reuse | P0 | 0 | `bay-plated`, `bay-blank`, `bay-blank-base` on the inside faces |
| `mezz-deck-8` | 8 x 8 x 1 | S | 160 / 32 | new | P0 | S | Steel deck the mech stands on: the indoor roof-jump. Edge beam, chequer plate, grating bay |
| `mezz-leg-8` | 1 x 1 x 8 | S | 60 / 16 | new | P0 | S | Deck column, stacks to 16 |
| `mezz-rail-8` | 8 x 1.2 | D | 80 / 0 | new | P0 | S | Pilot-height railing: the scale cue on every deck edge |
| `mezz-stair-8` | 8 x 2 x 8 | D | 220 / 30 | adjust (`conveyor-stair`) | P1 | S | Pilot stair, deck to deck |
| `mezz-ramp-16` | 16 x 8 x 8 | S | 120 / 30 | new | P1 | S | Mech ramp, if the architect wants a walk-up as well as a jet-up |
| `wall-duct-stack` | 4 x 3 x 24 | D | 400 / 100 / 24 | new | P0 | M | Three fat ducts up the wall with elbows into a header: the wall rhythm of the megahall reference |
| `wall-duct-header-8` | 8 x 2.5 x 2.5 | D | 120 / 30 | new | P1 | S | Horizontal duct at 20 to 28 up |
| `hall-lamp` | 1 x 1 x 1.2 | D, glow | 40 / 0 | new | P0 | S | High-bay lamp on a drop rod, in rows |
| `furnace-front-arc` | 16 x 16 x 14, electrodes to 20 | S, glow | 2500 / 900 / 250 | new | P0 | L | Arc furnace: shell 10 across on a tilting platform, three electrode masts, glowing slag door, fume elbow into the duct, stair and rails |
| `furnace-front-converter` | 12 x 12 x 16 | S, glow | 2000 / 700 / 200 | new | P1 | L | Pear vessel on trunnions under a hood, glowing mouth |
| `tap-pour` | 8 x 4 x 4 | D, glow | 200 / 60 | new | P0 | S | Tap hole, runner and a falling stream into a ladle or pit. Any damage from it is a rules question, not art |
| `casting-pit` | 16 x 8 x 1.2 | S kerb, glow | 220 / 40 | new | P0 | S | Kerbed pit with a glowing pool and a grate walkway. A true sunken pit needs ground relief (`GroundPlan.Relief`) |
| `slag-channel-8` | 8 x 2 x 0.4 | D, glow | 60 / 12 | new | P0 | S | Floor runner with a glow line and cover plates |
| `slag-channel-elbow` | 4 x 4 x 0.4 | D, glow | 60 / 12 | new | P1 | S | |
| `slag-pot` | 5 across x 5 | S cover, glow | 350 / 100 / 30 | new | P0 | S | Pot on a cradle: cover at half mech height |
| `coil-stack` | 8 x 4 x 5 | S cover | 400 / 120 / 40 | new | P0 | S | Coils 2.5 across, three over two |
| `slab-stack` | 8 x 4 x 4 | S cover | 80 / 24 / 12 | new | P0 | S | |
| Plate rack | 8 x 4 x 6 | S cover | as built | reuse (`plate-rack`) | P0 | 0 | |
| `ladle-car` | 12 x 6 x 6 | S cover | 500 / 150 / 40 | new | P1 | M | Transfer car on floor rails with a ladle |
| `mill-stand` | 8 x 6 x 12 | S | 800 / 250 / 80 | new | P1 | M | Rolling stand housing, rolls, screw-down on top |
| `roller-table-8` | 8 x 4 x 1.5 | S low | 300 / 60 | new | P1 | S | Glowing slab on it as a variant |
| `control-pulpit` | 6 x 4 x 4 on 8 m legs | S | 250 / 60 | new | P1 | S | Glazed box over the floor, stair |
| `charging-bucket` | 6 across x 7 | S cover | 300 / 90 / 30 | new | P2 | S | |
| `hall-chain-set` | 1 x 1 x 12 | D | 60 / 0 | new | P2 | S | Hanging chains and festoon loops |
| Interior floor tiles | 8 x 8 tiles | ground atlas | none | adjust (G atlas, its owner only) | P1 | M | Steel plate, grating over a trench, rail in the floor, scorched concrete |

### (b) Exterior megastructures

| Id | Size (m) | Role | Budget | Work | Pri | Effort | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `stove-unit` | 12 across x 44 | S base | 1800 / 600 / 160 | new | P1 | M | Domed hot-blast stove with ring platforms, ladder, burner box. Laid in rows of 4 to 8 in play; the three code-built ones stay as backdrop |
| `stove-flue-arch` | 12 span x 8, 3.5 across | D | 400 / 120 / 32 | new | P1 | S | Curved flue, stove to main |
| `giant-pipe-16` | 16 long | D | 400 / 120 / 28 | adjust (`pipes`) | P1 | S | Long module, fewer flanges, for fields of pipes |
| `giant-pipe-tee`, `giant-pipe-riser-16` | 8 x 8 x 7; 7 x 7 x 16 | D | 420 / 120 / 32 | new | P1 | S each | |
| `pipe-pier-12` | 3 x 6 x 12 | S | 160 / 40 | new | P1 | S | Concrete pier with a saddle: pipes cross a 24 m street with 12 m clear, over the mech's head |
| `pipe-bridge-40` | 40 x 6 x 20 | S towers, D span | 900 / 280 / 70 | adjust (`pipe-bridge`) | P1 | M | Two giant pipes over a 32 m street |
| `gas-holder` | 40 across x 48 | S base | 3000 / 1000 / 250 | new | P1 | L | Telescoping tank in a lattice guide frame, spiral stair |
| `coke-battery-8` | 8 x 14 x 12 module | S | 300 / 80 / 24 | new | P1 | M | Oven block, tall narrow doors, one in six glowing; tiles to 100 m and more |
| `coke-larry-car`, `coke-quench-tower` | 8 x 6 x 5; 16 x 16 x 40 | S; S | 400 / 120 / 30; 800 / 250 / 80 | new | P2 | S; M | |
| `conveyor-incline-16` | 16 x 4, rising 8 | D | 300 / 60 / 20 | adjust (`conveyor`) | P1 | S | Inclined gallery for sinter and coke lines |
| `conveyor-trestle-24` | 2 x 6 x 24 | S | 480 / 100 / 50 | adjust | P1 | S | |
| `flare-stack` | 4 x 4 x 72 | D, glow | 500 / 160 / 40 | new | P1 | S | Guyed lattice stack with a pilot flame |
| `cooling-tower-120` | 88 across x 120 | far backdrop | 3000 / 1300 / 180 | adjust (`build_landmarks.py`) | P1 | M | Authored at true scale: lattice skirt, ladder and rings do not survive scaling the 50 m mesh 2.4 times |
| `mast-light-40` | 4 x 4 x 40 | D, glow | 250 / 80 / 24 | new | P1 | S | Lattice mast with a flood crown; the 16 and 20 m masts stay for yards |
| `torpedo-car` | 20 x 4 x 5 | S cover | 500 / 150 / 40 | new | P1 | M | Hot metal car on street rails, glowing mouth |
| Stack rows | 8 x 8 x 60, Y scale to 100 | S | as built | reuse (`smelter-stack`) | P1 | 0 | Rows of three to five |
| `dust-catcher` | 10 across x 30 | S base | 700 / 220 / 60 | new | P2 | M | |
| `ore-bridge-60` | 60 span x 24 | D | 2000 / 700 / 200 | new | P2 | L | |
| `tank-24` | 24 across x 20 | S | 500 / 80 | adjust (`props`) | P2 | S | |

### (c) Changes to existing pieces

| What | Change | Work | Pri | Effort |
| --- | --- | --- | --- | --- |
| Works palette on the kits in the works zone | One family, by role: mass soot rust `#643834`; base and plinth hearth `#4a2c2a`; trim, frames and cranes gunmetal `#5c6074`; roofs, lattice and recesses `#22232e`; domes, tanks and ducts grey `#8a8f9c`; bands and numbers bone `#e8dcc4`; glow kit amber. No teal, yellow or blue block in the works | Code side (role to colour map, as the heroes got on 2026-11-23): tech-artist and implementer, not Blender. No mesh changes: roles are already in `COLOR_0` | P0 | S to M |
| Gantry, conveyor bridge, cranes | Rust and Ochre mapping to soot rust and gunmetal with bone bands, so structure never sits near GovRed | Code side, same map | P0 | S |
| Housing as worker barracks | Housing stays at the district fringe only. New H variants: `bay-barracks` (4 x 3, small repeated window), `bay-barracks-gallery` (4 x 3 access balcony), `bay-barracks-base` (4 x 4 blank base with one door). No shopfront, shutter, awning, fire escape or neon blade sign in the works. Gunmetal walls, soot rust trim, sparse amber windows | adjust (`build_housing.py`), 3 pieces at 80 / 16 | P1 | M |
| Hall doors | Halls on the route get `hall-portal-16` in place of `bay-loading-door` | new piece (a) and code | P0 | - |
| Hall height | Works halls rise to 32 with `hall-pier-32`; the 16 m pier stays for sheds | adjust | P0 | S |
| Cooling tower | Replace the scaled 50 m mesh with `cooling-tower-120` | adjust | P1 | M |
| Yard gantry | `yard-gantry-40` (40 span, 24 up) for stock yards | adjust (`cranes`) | P2 | M |
| kr0's kitbash, HVAC and piping pack | Export 4 to 6 duct and pipe arrays as Foundry wall dressing, recoloured to the works palette (final colour in `COLOR_0`, as that kit works) | adjust (`kitbash/blender/resign.py` export list) | P1 | M |
| kr0's kitbash, mega skyline and megablocks | Dark gunmetal far skyline behind the works | adjust | P2 | M |

**P0 total:** 26 pieces (24 new or adjusted, 2 reuse) plus the code-side palette. About three agent-days of Blender in parallel packages.

## 4. Reference sheets kr0 must keep before meshing

`art/README.md`: no mesh spec without kr0-approved 2D reference images. `refs-industrial/ref-1` to `ref-8` are kr0's own references for kinds and scale (third-party renders, never copied); all eight are exteriors or yard props. Nothing kept shows an arc furnace, a converter, a casting pit, a rolling mill, stock stacks, mezzanine decks or wall ducts.

| Pieces | Kept image that covers them | Enough to mesh? |
| --- | --- | --- |
| Columns, trusses, crane rail, bridge crane, hung load, height gates | `industrial-assembly-bay-v1.jpg` (ASSET-092); crane kinds in `kit-cranes-sheet-v1.png`, ref-4, ref-8 | Yes for a block-out. It shows an arched glazed roof, not a monitor roof, and no trolley detail: a structure sheet is still wanted |
| Hung ladle | `kit-landmarks-sheet-v1.png` (ladle gantry) | Yes |
| Tap hole and pour, stoves and domes, curved flues, chimney | `industrial-blast-furnace-v1.jpg` (ASSET-090), ref-1 | Yes |
| Giant pipes, cradles, pipe bridges, piers | `industrial-pipe-run-v1.jpg` (ASSET-091), `kit-pipes-sheet-v1.png`, ref-3, ref-6 | Yes |
| Conveyor incline and trestle | `kit-conveyor-sheet-v1.png`, ref-7 | Yes |
| Cooling tower at 120 | `industrial-cooling-tower-v1.jpg` (ASSET-089), ref-2 | Yes |
| Masts | `kit-props-sheet-v1.png`, ref-4 | Yes |
| Floor trenches, grates | ref-5, `kit-ground-sheet-v1.png` | Yes for trenches; no interior floor |
| Megahall as a place: nave, aisles, mezzanines, monitor roof, portal, wall ducts, lamps | none | **No. New ref** |
| Arc furnace, converter, casting pit, slag pot and channel, ladle car | none | **No. New ref** |
| Mill stand, roller table, coil and slab stacks, pulpit | none | **No. New ref** |
| Gas holder, coke battery, flare stack, torpedo car | none | **No. New ref** |
| Works palette on the kit buildings; barracks | none (the palette is kr0's words, 2026-11-23; no image of it on buildings) | **No. New ref** |

**Proposed reference runs** (Scenario project "Metr0nik", Nano Banana 2.1 at 2K, 13 CU an image as in `art/spend.md`; first reference image the kept ASSET-092 or ASSET-090 concept; each sheet with an 8 m mech and a 1.8 m pilot; no words in the image):

| Spec (suggested id) | Sheets, two drafts each | First runs | Fix reserve | Budget |
| --- | --- | --- | --- | --- |
| ASSET-106 megahall interior refs | Key shot at the chase camera inside the hall; structure sheet (column, truss, rail, monitor, portal); mezzanine, stair and wall duct sheet | 78 | 22 | 100 |
| ASSET-107 hot end and mill refs | Bridge crane, trolley and ladle; melt shop (arc furnace, converter, pour, pit, slag pot); mill stand, roller table, stock stacks | 78 | 22 | 100 |
| ASSET-108 exterior and palette refs | Stove row, gas holder, coke battery, flare stack; pipes over a street with barracks; works palette on a hall street | 78 | 22 | 100 |

**Ask: 300 CU** (234 for first runs, 66 held for one fix round). `art/spend.md` stands at 312 of kr0's 1,000 CU allowance, so this takes it to at most 612. Each spec stays at 100 or under. Check Scenario `usage` before the first run. Blender is 0 CU.

**A 0 CU path to start now:** the P0 structure pieces the table marks "Yes" (columns, trusses, rail, bridge crane, ladle, pier, gable, portal by way of the height gates, tap pour) can be blocked out in Blender under the kept ASSET-092 and ASSET-090 concepts while the refs run, as ASSET-093 r1 did. Arc furnace, casting pit, slag pieces, mezzanine decks, wall ducts and stock stacks wait for a kept sheet.

## 5. Work packages for Blender agents

Four packages, no shared file. All load `.claude/skills/metr0niks-blender/SKILL.md`. `kit_common.py`, `trim_layout.json`, the shared `pieces.json` and every existing package folder are read-only (import, never edit). No new F atlas strip. Nothing under `unity/`. GLBs are drafts until kr0 marks them.

| Package | Owns (under `art/hardlight/kit/foundry/blender/`) | Pieces | Outputs | Waits on |
| --- | --- | --- | --- | --- |
| **WP-A Hall shell and decks** (ASSET-109) | `hall/build_hall.py`, `hall/hall_common.py`, `hall/preview_hall.py`, `hall/hall-pieces.json` | `hall-column-32`, `hall-truss-40`, `hall-truss-16`, `hall-roof-deck-8`, `hall-roof-monitor-8`, `hall-crane-rail-8`, `hall-portal-16`, `hall-gable-40`, `hall-pier-32`, `hall-lamp`, `mezz-deck-8`, `mezz-leg-8`, `mezz-rail-8`; then `mezz-stair-8`, `mezz-ramp-16`, `hall-chain-set` | `art/drafts/ASSET-109/meshes/hall/`, `art/drafts/ASSET-109/r1/hall-sheet.png` | Shell: kept ASSET-092 (start now). Decks: ASSET-106 |
| **WP-B Hot end** (ASSET-110) | `hot/build_hot.py`, `hot/hot_common.py`, `hot/preview_hot.py`, `hot/hot-pieces.json` | `hall-bridge-crane-40`, `hall-crane-trolley`, `hall-ladle-hung`, `tap-pour`, `furnace-front-arc`, `casting-pit`, `slag-channel-8`, `slag-pot`; then `furnace-front-converter`, `slag-channel-elbow`, `ladle-car`, `charging-bucket` | `art/drafts/ASSET-110/meshes/hot/`, `.../r1/hot-sheet.png` | Crane, ladle, pour: kept refs (start now). The rest: ASSET-107 |
| **WP-C Mill, stock, ducts and barracks** (ASSET-111) | `mill/build_mill.py`, `mill/preview_mill.py`, `mill/mill-pieces.json`; and the housing files `build_housing.py`, `preview_housing.py`, `paint_atlas_h.py`, `trim_layout_h.json` | `coil-stack`, `slab-stack`, `wall-duct-stack`; then `wall-duct-header-8`, `mill-stand`, `roller-table-8`, `control-pulpit`, the three barracks bays | `art/drafts/ASSET-111/meshes/{mill,h}/`, `.../r1/mill-sheet.png`, `.../r1/barracks-sheet.png` | ASSET-107 and ASSET-108 |
| **WP-D Megaworks exterior** (ASSET-112) | `megaworks/build_megaworks.py`, `megaworks/megaworks_common.py`, `megaworks/preview_megaworks.py`, `megaworks/megaworks-pieces.json` (new variants of pipe, conveyor, crane and tower pieces are built here from imports; the old scripts are not edited) | `stove-unit`, `stove-flue-arch`, `giant-pipe-16`, tee, riser, `pipe-pier-12`, `pipe-bridge-40`, `conveyor-incline-16`, `conveyor-trestle-24`, `flare-stack`, `mast-light-40`, `cooling-tower-120`, `gas-holder`, `coke-battery-8`, `torpedo-car`; then the P2 pieces | `art/drafts/ASSET-112/meshes/megaworks/`, `.../r1/megaworks-sheet.png` | Stoves, pipes, conveyor, tower, masts: kept refs (start now). Gas holder, coke, flare, torpedo car: ASSET-108 |

**Checks, every package** (the skill's section 4): the build exits 1 if a piece leaves its box, a GLB lacks `COLOR_0`, `TEXCOORD_0` or `NORMAL`, the GLB triangle count differs from the built one, or a count is over the budget in the tables above; same command, same bytes; LOD1 and LOD2 authored, not decimated.

**Preview sheet, every package:** every piece at each LOD with id, size and triangles, day and night; and one assembled scene with an 8 m mech block and a 1.8 m pilot at the chase camera and a 3/4 view. WP-A's scene is the first hall (five bays of nave and one aisle with decks at 8 and 16); WP-B and WP-C place their pieces in WP-A's hall once its GLBs exist, or in a plain box of the same size until then; WP-D's scene is a 24 m street with a stove row on one side and pipes crossing overhead.

**Not Blender, for the orchestrator to route:** the works palette on kit roles and the gantry recolour (tech-artist, implementer); the kitbash HVAC export (whoever holds `kitbash/blender/resign.py`); interior floor tiles (the ground set's owner); Unity copies and `KitCatalog` ids (integrator).

## Open questions (for kr0 and the architect, before WP-A's hall is placed)

1. **Go inside?** A fightable interior changes more than art: roofed voxels, the chase camera against walls and columns, sky beams, relays and drops under a roof, and decks as the indoor roof-jump. That is a full-crew slice and likely a decision row. This paper only sizes the pieces.
2. **Which hall first?** A melt hall (arc furnace, pour, pit: the most fire at mech level) is assumed above. A rolling mill hall or a walk-in version of the assembly bay are the alternatives.
3. **Roof open or shut?** An open monitor strip keeps sky, rain and beams readable. Assumed open.
4. **Housing in the works:** fringe only as barracks (assumed), or none at all?
5. **No new lore names here.** The hall and the plants are unnamed; any name needs a lore entry first.

## Look

For the pieces this proposal would start, against `art/bible.md`:

- One colour family in the works: soot rust `#643834`, hearth `#4a2c2a`, gunmetal `#5c6074` and `#22232e`, dome grey `#8a8f9c`, bone bands `#e8dcc4`. Fire and kit amber are the only saturated colours.
- Red only on State marks. No pink or cyan on any structure.
- Giant units repeat: columns, cranes, stoves and ducts in rows of four and more.
- Structure overhead and in mid-air in every view: rails at 24 m, trusses at 32 m, decks at 8 and 16 m, pipes 12 m over streets.
- A scale cue on every giant: pilot stair, 1.2 m railing, ladder cage or a 2 m door.
- Chunky ink shapes, nothing under 0.15 m, readable at the chase camera next to an 8 m mech.
- Heat at mech level: pours, pits, slag channels and furnace doors glow on the floor the mech fights on.
- No words on any mesh or sheet.

## Prompt

None. This spec generates nothing. The reference runs in section 4 get their own specs and prompt files.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| - | 2026-11-24 | none | - | 0 | Critique and gap list written from the kit tables, the preview sheets and the 2026-11-23 and 2026-11-24 captures. No generation, no meshes |

## kr0's marks

- 2026-11-29 (Review Desk, ASSET-105): keep. No note. This is a proposal with no images, so nothing moves to canon and the status stays `spec`; read it as kr0's accepted critique and gap list for the Foundry mega factory work, which stays on hold.
