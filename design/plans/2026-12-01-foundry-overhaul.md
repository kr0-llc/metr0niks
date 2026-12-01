# Foundry 2: the Foundry Belt rebuilt with the Industrial Zone pack: plan (2026-12-01)

**kr0, 2026-12-01: "the point of redoing is using the new pack. consider this foundry 2."** Foundry 2 is a new map, built from the pack's pieces first and nothing else. It sits beside the old Foundry (new `ProfileId.Foundry2`, map `Resources/Maps/foundry2.json`, its own compose source) and replaces it for op 2 only when kr0 says so; the old map, its scripted kit and its goldens stay untouched until then. The old Blender-scripted kit is not reused for Foundry 2's look. Where the sections below say "the map" or `foundry.json`, read Foundry 2 and `foundry2.json`.

kr0, 2026-12-01: overhaul the Foundry level completely with the Big Medium Small "Industrial Zone" pack; a Unity scene to open the level directly and start any mission from a panel; careful level design for Convoy, Sabotage and an Uplink raid that ends at the Warden in an open area; a plan smaller models can execute. Status: **plan, waiting for kr0's review. Nothing is built.** Level design page: linked from the thread and from BOARD.md.

Proposed decisions (rows in the logs): [GDD-D238](../../decisions/gdd-decisions.md) the new Foundry layout, [GDD-D239](../../decisions/gdd-decisions.md) Sabotage is taking zones (Accepted), [TDD-D57](../../decisions/tdd-decisions.md) the pack as Foundry 2's `iz` kit only (Accepted with a change), [TDD-D58](../../decisions/tdd-decisions.md) the Foundry 2 scene (Accepted).

## 1. What stays and what goes

| Stays | Goes |
| --- | --- |
| Voxels are the only truth for collision, sight, nav, breaking and hashes (TDD-D52). Pack meshes are a skin over stamped voxels | Nothing of Foundry 1: the current map, `foundry.json`, goldens and the scripted kit all stay and stay playable in Hardlight |
| The authored map format and loader (`Gen/Maps/MapSpec.cs`, `AuthoredMap.cs`, `FoundryMapLevel.cs`, `FoundryMapMissions.cs`): lots, prims, relays, landmarks, `ext.*` | (nothing: the pack is for Foundry 2 only; Foundry 1 keeps its kitbash) |
| Every mission rule in `Sim/` except Sabotage's capture step (section 4) | (nothing: `FoundryGen` and the bake tool stay as they are) |
| Bounds 600 x 480 x 96 m, insertion in the west, terminal 70% of the length away | (Foundry 2 only: no doubling-back Convoy route; Foundry 1 keeps its route) |
| The Undercity's kit path, reused: `shape_bake.py` (mesh to voxel runs), `KitStamp`, `HlMeshRefs`, a compose script as the map's one writer | Hand edits to `foundry.json` |

## 2. The pack

- Not on kr0-linux on 2026-12-01. kr0's Gumroad library lists 9 zips, about 26 GB. Wanted: the Blender set only, about 4 GB (`IndustrialZone_ALLBUILDINGS_2K` 772 MB, `Set_dressing` 359 MB, `Wires_and_Cables` 65 MB, `IndustrialZone_Environment_AssetLibrary3.2+` 2.8 GB). Skipped: FBX 10.7 GB, textures 4.6 GB, 4K buildings 1.6 GB, OBJ, and the Unreal demo project 5.1 GB (no Unreal Editor here; the demo scene cannot be opened, so layout ideas come from the Blender library and the promo renders).
- **Raw pack:** `~/Downloads/industrial-zone/`, never in git. **In git:** only the processed game meshes (decimated, textures stripped, palette vertex colours) under `unity/Assets/Hardlight/Art/Meshes/iz/`, inside a 40 MB and 600k-triangle budget for the whole set. The license allows game use and forbids redistributing the models as models; the repo is private and one person's. If the repo ever goes public or gains a collaborator, the `iz` meshes move out first.
- **No AI use** (the listing): no pack model or render ever goes to Scenario, Gemini, Trellis or any image or 3D model. Blender and Unity only. The ban on automated migration of AI meshes does not apply: these are bought, hand-made meshes.
- **Look:** flat shader, palette red, gunmetal, white, grey, sodium orange. The PBR textures are dropped; each pack material name maps to one palette ink in `iz_palette.json`.

### 2.1 Census findings (2026-12-01, `art/hardlight/kit/iz/census/*.json`, Blender 5.3, real-world metres)

The Blender set is on kr0-linux (`~/Downloads/industrial-zone/`, `buildings`, `set`, `wires`, `library`; the library file has no assembled scene, only the same pieces as an asset library). The demo is a catalogue laid out on a plane, not a level. `iz_census.py` lists every object; `iz_sheet.py` renders one flat still each with a 4 m post beside it.

- **Scale is big.** 10 hero assemblies and 47 parts, 26.2M triangles in all (heroes 0.3M to 2.9M each). Steel refinery assembly 117 x 172 x 91 m; mega factory 88 x 115 x 136 m (a whole-hall variant is 351 m long); cooling tower 55 x 76 x 74 m; mega pipes assembly 283 x 24 x 13 m; clarifier assembly 150 x 103 x 23 m; generator B 132 x 50 x 74 m; warehouse 01-02 134 x 76 x 26 m; crane 9 x 60 x 20 m.
- **The 96 m height limit:** the mega factory (136 m) exports at 70% (62 x 80 x 95 m). Every other hero fits at 100%.
- **Set dressing:** 38 props, 0.3 to 28 m (barriers, barrels, crates, lights, vents, pipe supports, a crane); cheap, 1k to 134k triangles each. **Cables:** 11 sets, 682k triangles in all: skip for now, rebuild as simple tubes if wanted.
- **Ground slabs** (Ground_01 to 08, up to 215 x 215 m, 12 to 35 m of relief with pits and ramps, 0.1M to 3.5M triangles): not used in the first pass; their relief does not match a flat voxel street. Decision for K1.
- **Materials:** 273 names with a clear suffix (`rust_panel`, `metal_panel`, `yellow_panel`, `red_panel`, `concrete_main`, `details_trim`, `basic_*`), so `iz_palette.json` maps about 10 classes to palette inks, not 273.
- **Pilot result (2026-12-01): mesh decimation fails, voxelizing works.** The steel refinery (2.9M triangles) cut to 58k by planar dissolve, collapse and loose-part removal comes out shredded (flying panels, missing walls; the cooling tower, 650k to 31k, is fine). So a pack piece's game look is its **1 m voxel massing** in the palette inks, drawn by the greedy mesher like every other voxel in the district: `iz_voxelize.py` samples every triangle, fills vertical gaps up to 6 m, and writes per-column runs (the `UcKitShapes.g.cs` format). The refinery voxelizes in 18 s to 129k voxels (319 KB of runs) and reads clearly: stove columns, furnace tower, casting hall, pipes; the cooling tower is 35k voxels (92 KB). Both are committed under `art/hardlight/kit/iz/shapes/` (derived runs only). GLB skins are optional, from the pack's small hand-picked parts, later.
- **Layout v2 (this plan, section 3 and the page) is redrawn to these sizes:** pipe canyon 283 m (the pack's own run), furnace zone 117 x 172 m, cooling tower 55 m, bay a 70% mega factory, hall the warehouse assembly (76 x 134 m), tank farm two 54 m clarifier basins. Convoy about 770 m.

### 2.2 Critique pass (Fable, 2026-12-01) and what was taken

Report: [feedback/synthetic/level-design/2026-12-01-foundry2-critique.md](../../feedback/synthetic/level-design/2026-12-01-foundry2-critique.md), 12 findings, judged from the script and the top-down (not played). Taken into **layout pass 1** (Sonnet, compose script only): the Warden's four perches moved out of the 63 m disc and lowered to 9 m (a jet's reach); Convoy door D8 moved and a dock door D10 added so the held checkpoint and the finale have doors ahead; walls on the canyon's north side and the north lane's east side so the Convoy stays a corridor; every hazard moved to the mouth of a spawn door; a 20 m street south past the casting hall; tank-farm bunds and tanks instead of plateaus; a door recess in the bay, the bridge crane at 26 m over the apron and a flare stack in the west; rails cleaned up; and the steel refinery placed as a real pack lot (`iz/Steel_refinery_assembly`) at its true 118 x 174 m footprint, with site B slid to open floor if needed. Taken into a **voxel cleanup** (Sonnet, Blender only): drop thin loose parts, remove 1-voxel teeth, fill pinholes. Not taken: the Sabotage site move (site A to the conveyor yard) because the plan's west-to-east spread across the whole map is kept; the palette finding was already fixed (gunmetal leads, orange on pipes only).

## 3. The layout ("The Works")

Numbers below are the first sketch; where section 2.1 and the page (v2) differ, they win.

One map, seven zones, three missions that each own a spine and share the landmarks. x runs west to east (0 to 600), z south to north (0 to 480). Numbers are the design intent; the compose source is the truth once M2 lands.

| Zone | Rect (x0, z0, x1, z1) | What it is | Pack pieces (to confirm in the census) |
| --- | --- | --- | --- |
| Rail depot | 10, 30, 115, 130 | Insertion (32, 80). Sidings, tank cars, the Convoy depot | ground slabs, tank cars, height-limit gate, light poles |
| Tank farm | 20, 175, 150, 325 | Six 32 m tanks in bunds, a catwalk deck at 9 m over them | tanks, catwalk and stair modules, pipe racks |
| Pipe canyon | 130, 40, 335, 100 | A 16 m lane between trestle legs under the double pipe run, 200 m long; the run's top (12 m) is a roof route | long pipe run, trestles, filter box |
| Blast furnace | 230, 130, 350, 265 | Furnace, three stove halls, the 80 m chimney, a casting floor with slag channels | blast furnace hero, stove halls, chimney |
| Casting hall | 378, 100, 422, 205 | An interior the lane drives through (TDD-D55 interiors): ladle crane overhead | modular hall walls and roof, gantry crane |
| Conveyor yard | 170, 290, 410, 400 | Ore piles, the raised conveyor on trestles with three transfer towers, a slewing crane | conveyor gantry, transfer towers, slewing crane |
| Reactor block | 400, 360, 590, 470 | Cooling tower (76 m across), pump house, transformer yard | cooling tower hero, transformer cabinets, fan units |
| Assembly apron | disc at (490, 255), r 63 | The Uplink terminal and the Warden's floor: clear slabs, crane rails round the edge | ground slabs, gantry crane, forklifts, bottle racks |
| Assembly bay | 556, 150, 596, 330 | The war-machine hall, its 60 m door open onto the apron; the Convoy dock in its north end | hero hall, modular walls |

Filler between zones (warehouses west of the furnace, worker blocks in the south-east, the scrap yard in the north-west) keeps every street 20 m and every lane the width its mission asks for.

### 3.0 Look targets (kr0's references, 2026-12-01)

kr0's picks, links only (no image is copied into the repo or sent to any image model): Daniel Sklar's [foundry hall](https://cdnb.artstation.com/p/assets/images/images/003/634/643/large/daniel-sklar-foundry.jpg?1475846635) and [projects](https://danielskl.artstation.com/projects) ([The Core Must Fall](https://danielskl.artstation.com/projects/JrLg1D), [Corridor A113](https://danielskl.artstation.com/projects/rlnyyL)), Oleg Zherebin's [refinery depths](https://cdna.artstation.com/p/assets/images/images/050/052/482/large/oleg-zherebin-frame10.jpg?1653956054) and [casting floor](https://cdnb.artstation.com/p/assets/images/images/050/053/089/large/oleg-zherebin-highres3.jpg?1653957911), the [pack's own key art](https://blenderartists.org/uploads/default/original/4X/d/3/5/d35badfa7a8cc22b0b778db13e536692ed9237e1.jpeg), an [industrial canyon](https://media.fab.com/image_previews/gallery_images/cc94a0e8-8b2c-4503-a569-0f855c59c30e/756c0819-dae2-4e2b-9273-ba508afd62ab.jpg), a [stack skyline](https://media.craiyon.com/2025-07-21/WyJhhME7QeObhyy4b20T8A.webp) and a [Pinterest pin](https://www.pinterest.com/pin/88453580157363868/). Mining reads right; space-station gleam does not ("too spacey").

What that means for Foundry 2, in our flat palette and 1 m voxels:
- **Skyline:** a forest of tall thin stacks and chimneys receding into haze on every horizon, smoke columns from some; nothing cleaner than gunmetal and grey. Build: 60 to 90 m stack prims along the map's inner edge and in the filler blocks, the existing smog and fog for depth.
- **Pipe canyon:** a deep slot, not an open lane: walls 30 to 50 m on both sides, pipes crossing overhead at several heights (14, 22, 32 m), cold grey light with warm sodium points. Build: raise the canyon fillers, add crossing pipe prims above the 12 m headroom.
- **Casting hall and furnace:** a dark gunmetal interior lit by molten sodium orange from below: hanging ladles and crane hooks, catwalks at two levels, light shafts from a clerestory, vehicles and props at mech scale. Build: ladle and hook prims under the hall roof, two catwalk decks, the slag pours as the hall's light.
- **Refinery depths:** dense layered decks round round vessels, warm light down in the gaps, dark tops. The voxelized refinery already has the decks; the look pass adds the warm glow.
- **Avoid:** teal or neon light strips, clean white panels, sci-fi gloss, open empty plazas outside the Warden's floor.

### 3.1 Convoy: "The Slag Run", about 820 m (today 1,248 m)

Route: depot (60, 80), east through the pipe canyon to (400, 80), north through the casting hall to (400, 340), east along the north lane to (578, 340), south into the assembly bay dock (578, 305). Three legs, two turns, no doubling back. At 3 m/s the truck rolls for 4:35; with five stops the target is the GDD's 10 to 12 minutes.

| Stop | Where | Space |
| --- | --- | --- |
| Depot | 60, 80 | Open yard, the only wide space before the dock |
| Weigh-gate (minor) | 125, 80 | Height-limit gate at the canyon mouth |
| Checkpoint 1, furnace gate | 345, 80 | The filter box as the crane gate, covered truck bay, console 30 m off under the furnace |
| Rail crossing (minor) | 400, 108 | The slag-cart rail at the hall's south door |
| Barricade | 400, 165 | Inside the hall, 20 m wide, no way round |
| Checkpoint 2 (held) | 400, 310 | Under transfer tower 3, garrison on the tower deck, sniper on the slewing crane |
| Markers | 460, 340 and 530, 340 | The north lane, 24 m, conveyor trestles north, the apron fence south |
| Dock | 578, 305 | Walled bay inside the assembly bay, two gates, crane deck 14 m over the truck |

Lane widths: canyon 16 m, hall 20 m, north lane 24 m, the pinch (10 m) at the hall's north door. Cover every 60 to 80 m outside the truck's 8 m band. Spawn doors only ahead of the truck: canyon side doors, hall mezzanine doors, trestle-base doors on the north lane.

Usable hazards (existing kinds only: pour, drop, burst, live): H1 tank-car burst in the canyon (190, 92); H2 pipe-section drop (265, 80); H3 slag pour at the furnace gate (318, 96); H4 ladle drop in the hall (400, 140); H5 slag pour at the hall's north door (392, 195); H6 hopper dump under tower 3 (410, 300); H7 transformer live floor on the north lane (470, 352); H8 tank burst before the dock (540, 350). One hazard every 80 to 120 m, each in front of a door.

### 3.2 Sabotage: three zones to take

Sites form a triangle across the whole map so any order works: **A tank farm** (85, 250): low maze of bunds, the catwalk deck above. **B blast furnace** (300, 200): the chimney's base on the casting floor, slag pools round it. **C generator hall** (460, 420): under the cooling tower, the hall roof as the alternate entry. Insertion in the west (32, 80), pickup pad in the south-east worker blocks (520, 70), so the last run crosses the map.

Rule change ([GDD-D239](../../decisions/gdd-decisions.md), Accepted by kr0 2026-12-01: "keep it simple for the sake of visuals. we don't want to show explosions"): in Foundry 2 a Sabotage is **taking zones**. At each site a pilot takes the zone (a 20 m ring fills in 25 s with a living pilot inside, pauses while a guard contests it, never drains) and the site turns Krew: lamps and marker go pink. Nothing is planted or set off, and no player text says so: the objective reads TAKE THE ZONES, a site reads TAKE then HELD. Guards and the quiet bonus stay; the mission ends when all three are held (default: an immediate extract at the pickup pad). Foundry 1 keeps its own Sabotage.

### 3.3 Uplink raid and the Warden

Insertion (32, 80). Relays, exactly 3, one per kind of space: **R1 tank-farm catwalk** (85, 250, y 9; a roof one jump up), **R2 transfer tower 1 deck** (290, 365, y 9), **R3 casting hall floor** (400, 150, y 0; under the ladle). The shortest whole walk is insertion, R1, R2, R3, terminal: about 770 m in an S across every zone. Terminal (490, 255): 76% of the map's length from the insertion.

**The apron:** a 63 m clear disc of slabs (zone 55 m). Nothing stands on it but the terminal at the foot of the Uplink mast. Round the edge: four crane-leg decks at 14 m (perches the jets reach, level with the rider platforms), tank cars on a siding to the south (bursts, a quarter damage to the Warden), forklifts and bottle racks as breakables. An overhead bridge crane crosses at 26 m, above the Warden's 22 m, carrying a hull plate: a drop hazard that staggers nothing but hits for a quarter of 600. The assembly bay's open door fills the east side with a half-built war machine; the cooling tower stands over the north. The Warden's 32 x 24 m footprint fits anywhere on the disc and a mech can walk under it. Adds and the trickle land in pockets outside the edge band: the north lane, the bay door, the hall's north door.

## 3.9 Foundry v2 in SailOut with the pack's real meshes (kr0, 2026-12-01 12:41Z)

kr0: "foundry v2 should use the industrial environment bundle pack i got from gumroad", after asking whether we were changing the Hardlight Foundry or "the new sailout foundry (foundry v2)" and expecting "way better quality". So **Foundry v2 is a SailOut level** built from the pack's real meshes and materials, the way SailOut's Neon levels use the Neon City packs. What sections 4 and 5 describe in Hardlight (the FoundryLab scene, `foundry2.json`, the `iz` voxel kit, the Foundry 2 view look) stays on main as the **layout and mission testbed**: its zones, Convoy route, stops, doors, hazards, relays, Sabotage sites and the Warden's floor are the blueprint the SailOut level follows. Hardlight's Foundry 1 is untouched throughout.

| Id | Task | Where | Model | Accept |
| --- | --- | --- | --- | --- |
| V1 | Export every pack object (heroes, parts, ground, set dressing, cables) to FBX plus textures, full quality, origin at the footprint centre on the ground, with a manifest | `~/Downloads/industrial-zone/unity-export/` (outside git) | S | Every object exported; textures present or the gap named; manifest lists size and triangles |
| V2 | Import into the shared SailOut Editor as `Assets/_IndustrialZone/` (gitignored, restore steps in `SailOut/SOURCES.md`), materials converted to URP and SailOut's toon look | shared SailOut worktree, agreed with the SailOut thread | S | No pink materials; one prefab per object; Editor compiles clean |
| V3 | `SoFoundry` builder in `SailOut/Foundry/` (own assembly): reads `foundry2.json`, places each `iz/<piece>` lot as its pack prefab at the lot's footprint centre, each box prim as a plain toon box (later pack modular parts), the ground slabs; registers one level in SailOut's switcher | `unity/Assets/SailOut/Foundry/` | S | Pack pieces sit exactly on their voxel footprints (check against the top-down); Bell-E walks from the insertion to the Warden's floor |
| V4 | Look pass in SailOut's toon look: night, haze, sodium light, section 3.0's targets | SailOut look files the SailOut thread agrees | S + tech-artist | Captures for kr0 against the references |
| V5 | Replace the grey boxes zone by zone with pack modular parts (canyon walls, the casting hall, fillers) | V3's builder data | S | Before and after captures |
| V6 | Missions in SailOut (Convoy, Sabotage, Uplink with the Warden): a later plan; Hardlight's FoundryLab keeps testing the layouts meanwhile | | Opus plan first | |

Axis check for V3: the voxelizer maps Blender x to map x and Blender y to map z; the FBX export is Y-up, forward -Z, so a piece may come in mirrored or turned. V3 verifies one hero against its voxel footprint before placing the rest.

## 3.10 Foundry v2 layout for SailOut: huge, vertical, a war works (kr0, 2026-12-01 17:58Z)

kr0: "I looked the concept art where the factory had more usable vertical space. The level should be huge. Remember at least one section should read as the state is making war machines. Feel free to use protofactor assets or neon bundle assets as needed." So SailOut's Foundry v2 gets **its own layout** (`unity/Assets/SailOut/Foundry/FoundryV2Layout.json`, written by `tools/maps/foundry_v2_compose.py`); `foundry2.json` stays Hardlight's testbed. Units are SailOut world metres, x east, z north, y up, origin at the south-west corner. Bell-E jumps about 3.7 m and jet-jumps about 8 m, so the tiers are **ground (0)**, **deck (8 m, one jet-jump up)** and **high deck (16 m, by ramps or stairs)**, plus a **sunken pit (-15 m)**.

| Zone | Rect (x0, z0, x1, z1) | Pieces | Vertical play |
| --- | --- | --- | --- |
| Rail depot, insertion | 0, 0, 180, 220 | tank cars, sidings, Lights_C | ground |
| Pipe canyon | 150, 110, 660, 180 | pack buildings both sides 30 to 50 m, stacked pipe racks (Mega_pipes, Steel_refinrey_pipes) | catwalks at 8 m on both sides, crossings at 16 m, stairs every 120 m |
| Refinery quarter | 280, 240, 440, 440 | Steel_refinery_assembly, Steel_refinery_01-02, Steel_refinery_03..09 | the stove platforms and casting deck at 8 m, the furnace gallery at 16 m |
| **War works (assembly hall)** | 540, 290, 900, 420 | Mega_factory_assembly_02 (351 x 115 x 136, long axis east-west) as the hall shell; inside, an assembly line of ProtoFactor war machines | gantry walkways at 8 and 16 m along both long walls, stairs at each end, an overhead crane bay; the hall's north face opens onto the Warden's floor |
| Warden's floor | disc at (720, 520), r 63 | clear floor; finished war machines parked round the rim (ProtoFactor quadrupeds in Army tint), Crane pieces | four perch decks at 8 m outside the disc, a 16 m crane walk |
| Conveyor bridge | from (440, 430) to (700, 700) | Grain_terminal_assembly (86 x 285 x 38) | a raised route at 16 m linking the refinery to the reactor, ramps at both ends |
| Reactor | 900, 600, 1180, 880 | Cooling_tower_assembly x2, Generator_B_assembly, Generator_A parts | the generator roofs at 8 m |
| Tank farm | 60, 560, 260, 740 | Clarifier_assembly, Oil_plant | a catwalk at 8 m over the basins |
| Slag pit | 700, 40, 915, 190 | Ground_04_a (215 x 145, relief) | a sunken lower tier at -15 m with ramps |
| Edge and skyline | the whole rim | Mega_factory_assembly, Mega_pipes_01-06_assembly, Antenna, tall stacks | landmarks only |

Map 1200 x 900 m. Convoy: depot (90, 145), east through the canyon to (660, 145), north along the hall's west side (x 520) to (520, 470), east along the floor's south rim to the dock at (1000, 470). Uplink relays: tank-farm catwalk (8 m), the conveyor bridge top (16 m), the war works floor (0). Sabotage zones: tank farm, the refinery's stove platform (8 m), the reactor.

**The war works** must read at a glance as "the State is making war machines": a 300 m line along the hall with six stations: (1) frame jigs with bare ProtoFactor frames (armour and weapons hidden), (2) a crane lowering armour plates onto a frame, (3) weapon fitting (separate cannon, missile-rack and gatling prefabs on racks beside half-armed mechs), (4) paint and inspection in red light, (5) a test bay with a finished quadruped under lights, (6) rows of finished war machines rolling out through the north doors onto the Warden's floor. Sparks (particles), sodium and red light, State signage from the Neon bundle (no teal).

Tasks: **F1** layout data and compose script (Sonnet, no Editor); **F2** builder reads the new layout, decks, ramps, stairs with colliders (Sonnet); **F3** the war works dressing in its own file (Sonnet); **F4** build, captures, a Bell-E walk check of every tier (shared Editor turn).

## 4. Architecture

- **Kit provider `iz`.** `art/hardlight/kit/iz/blender/iz_census.py` (list every pack object: size, triangles, materials) and `iz_export.py` (pick list in `iz_pieces.json`: decimate to budget, drop textures, palette vertex colours, origin at the footprint centre on the ground, GLB out). `shape_bake.py` gains an `iz` target and writes `Gen/Kit/IzKitShapes.g.cs` (`iz/<set>/<piece>`, the same v1 runs format as `UcKitShapes.g.cs`). `KitShapeSet` adds the provider. Views mount `iz-bldg-<piece>` through `HlMeshRefs`, as the Undercity kit does.
- **Breaking.** Hero structures (furnace, cooling tower, bay, tanks) are stamped in an unbreakable ink, as relay spots and Sabotage supports are. Breakables stay voxel-native: walls, bund walls, cover, the chimney, supports, crates. To confirm in K3: how the Undercity kit view hides a broken lot's mesh; the `iz` view follows it.
- **Map source and writer.** `tools/maps/foundry_compose.py` is the only writer of `Resources/Maps/foundry.json`, from `design/levels/foundry/` (one file a zone, one a mission: `zones/*.json`, `convoy.json`, `sabotage.json`, `uplink.json`). `tools/maps/foundry_topdown.py` renders the top-down PNG with a mission overlay for the page and for review.
- **Blockout first.** M2 builds the whole layout from voxel prims in the palette inks, so all three missions are playable in grey box before any pack piece is processed. Zones swap to `iz` lots one at a time (Z1 to Z8).
- **Scene** ([TDD-D58](../../decisions/tdd-decisions.md)). `Assets/Scenes/FoundryLab.unity`, menu `Hardlight > Play Foundry`, boot `Lab/FoundryLevelApp.cs` on the Lab's pattern (not in Build Settings). It builds the district from `foundry.json` and opens in Walk. Panel (F3, `Lab/FoundryPanel.cs`): Walk as the Breaker (no enemies, god on) or free cam; start **Convoy**, **Sabotage**, **Uplink raid**, **Warden now** (relays spliced, standing at the terminal); tuning 1 to 5; restart; teleport to any named spot; overlays (routes, stops, doors, hazards, relays, zones, the clear disc); top-down capture. Mission starts go through the same `RaidSpec` calls the dev console uses (`DevSpecRaid`), with `Boss = Warden` for the Uplink. Editor only: the scene reloads when `foundry.json` changes.
- **Tests.** Tier 1 (`npm run simtest`): `FoundryMapLintTests` re-pointed at the new map (walk from insertion to terminal, 12 m headroom, two mechs wide, lane widths, cover spacing, doors ahead only, relay rules, clear disc, Warden footprint, Sabotage plant spots), `IzKitShapesTests`, Convoy, Strike, relay and Warden suites. Tier 2 (`utest --class`): scene boot, panel, kit view. Goldens and the protocol are re-recorded once, at M9.
- **Protocol and saves.** The map change breaks Foundry goldens and the protocol (no backwards compatibility). One bump when the blockout replaces the old map (M2), one at M9.

## 5. Tasks for smaller models

One task is one commit (or one zone). Each names its files, so two tasks never share a file. Model: S = a Sonnet-class coder, H = a Haiku-class worker for data and lint. Gates G1 to G3 are a Fable review of captures plus kr0's hands-on try.

| Id | Task | Files | Needs | Model | Accept |
| --- | --- | --- | --- | --- | --- |
| K0 | Pack census | `art/hardlight/kit/iz/blender/iz_census.py`, `art/hardlight/kit/iz/census.json`, contact sheets in `art/drafts/iz/` | the download | S | Every object listed with size in metres, triangles, materials; sheets render; `git status` shows no pack file |
| K1 | Pick list and palette map (about 45 pieces: 8 heroes, 22 modular, 15 props), each tied to a zone | `iz_pieces.json`, `iz_palette.json` | K0 | Fable | Every zone in section 3 has its pieces; sizes fit the rects |
| K2 | Voxelizer: `iz_voxelize.py` (done for the refinery and the cooling tower), run for every picked piece; palette tuning (orange is too dominant: rust panels map to Rust ink) | `art/hardlight/kit/iz/blender/iz_voxelize.py`, `art/hardlight/kit/iz/shapes/` | K1 | S | Each picked piece has a shape json; preview sheet (`voxel_preview.py`); sizes within the map's zone rects |
| K3 | Bake the shape jsons into `Gen/Kit/IzKitShapes.g.cs` (the `iz/<piece>` ids, the `IKitShapes` provider) and register it | `Gen/Kit/IzKitShapes.g.cs`, `Gen/Maps/AuthoredMap.cs` (provider hook), `Gen/Tests/IzKitShapesTests.cs` | K2 | S | Hash per shape; a mech fits every door and underpass; simtest green |
| K4 | Foundry 2 lots: `compose` emits `iz/...` lots for a zone in place of its box prims (the lot is the voxels, so collision and look agree) | `tools/maps/foundry2_compose.py` | K3 | S | Lint still green; before and after capture |
| S1 | Scene and boot | `Assets/Scenes/FoundryLab.unity`, `Lab/FoundryLevelApp.cs`, `Lab/Editor/FoundrySceneSetup.cs` | none | S | Menu opens the scene; Play walks the Breaker on today's map; no enemies |
| S2 | Panel and mission start | `Lab/FoundryPanel.cs` | S1 | S | Each of the four buttons starts its mission in under 5 s; restart and tuning work; `utest --class FoundryPanelTests` |
| S3 | Free cam, teleports, overlays, top-down capture | `Lab/FoundryOverlay.cs`, `Lab/FoundryCam.cs` | S1 | S | Overlays match the map file; capture lands in `art/hardlight/playtest/` |
| S4 | Reload on map change (Editor) | `Lab/Editor/FoundryMapWatch.cs` | S1 | H | Edit a prim, the scene rebuilds within 2 s |
| M1 | Compose and top-down tools; `ProfileId.Foundry2` and `foundry2.json` beside the old map (District, DistrictProfile, MapNames; the scene's Foundry2 switch) | `tools/maps/foundry2_compose.py`, `foundry2_topdown.py`, `design/levels/foundry2/`, `Sim/District.cs`, `Gen/DistrictProfile.cs`, `Lab/FoundryLevelApp.cs` | none | S | Compose of an empty source gives a valid format-1 map; the tool is deterministic (same bytes twice) |
| M2 | Blockout: ground, perimeter, the nine zones and filler as prims | `design/levels/foundry/zones/*.json` | M1 | S | Lint green (walk, headroom, widths); top-down matches section 3; protocol + 1. **Gate G1** |
| M3 | Convoy data: route, stops, doors, ambush pockets, cover, H1 to H8 | `design/levels/foundry/convoy.json` | M2 | S | Route 780 to 860 m; lane and pinch widths; cover spacing; doors ahead only; Convoy suites green |
| M4 | Sabotage data: sites, supports, posts, entries, pickup | `design/levels/foundry/sabotage.json` | M2 | H | M7 plant lints green on the new sites |
| M5 | Sabotage as zone-taking (GDD-D239, accepted) | `Sim/RaidStrike*.cs` (Foundry 2 profile only), `MissionTune`, `Runtime/MissionViews/StrikeView.cs`, `StrikeHud.cs`, tests | M4 | S, full crew | A rule test per line of 3.2; Foundry 1 Sabotage hashes unchanged; protocol + 1 |
| M6 | Uplink data: relays, terminal, clear disc, edge band, perches, pockets, crane drop | `design/levels/foundry/uplink.json` | M2 | H | Relay, disc and Warden lints green; walk about 770 m. **Gate G2: all three missions in grey box** |
| Z1 to Z8 | Swap one zone's prims for `iz` lots (depot, tank farm, canyon, furnace, hall, conveyor yard, reactor, apron and bay) | that zone's file only | K4, G2 | S | Lint still green; before and after capture; visual-critic pass has no broken item |
| D1 | Set dressing, cables, sodium lamps | `design/levels/foundry/dressing.json` | Z1 to Z8 | H | Props grounded test; frame time within budget on kr0-linux |
| D2 | Look pass | tech-artist claims | D1 | tech-artist | Flat palette only; **Gate G3** |
| M9 | Close out: re-record goldens, protocol, GDD fold (gdd-keeper), INDEX, BOARD | as listed | G3 | S | `npm test`, simtest, `utest --final` once |

Order: S1 to S4 and M1 to M6 need no pack and start at once; K0 to K4 run beside them once the download is in. Three workers at most at a time (scene, map, kit), one Unity Editor each.

## 6. Ways of working

- A task brief is its row plus the section it cites. The worker reads `BOARD.md`, this plan and the files in its row, nothing else.
- Small commits to main after scoped tests; pull and rebase before each push (Alert Level, Ops Orbit and Undercity threads are live). `npm test` before every push; `node tools/utest/utest.mjs --class X` for view tests; `npm run editor:slot` before any Unity start; after a batch run `git checkout -- unity/ProjectSettings/ unity/Assets/Settings/`.
- One review round per gate, not per task. The reviewer and visual-critic are separate agents; the planning thread (Fable) reviews layout captures at G1, G2, G3 and writes the next briefs.
- Every map task attaches a top-down and two street-level captures; the level design page is updated at each gate.
- No release, no nightly runs, no Scenario spend in this plan.

## 7. Settled

All four calls are settled (kr0, page comments and Review Desk, 2026-12-01): zones are taken, never blown (GDD-D239, wording included); the Convoy is shorter; hero structures are unbreakable (architect's call); the pack is for Foundry 2 only and Foundry 1 keeps its kitbash and stays playable in Hardlight (TDD-D57).
