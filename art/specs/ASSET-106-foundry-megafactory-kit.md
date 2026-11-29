---
id: ASSET-106
name: Foundry megafactory kit (enclosed melt hall shell, overhead ladle crane, melt and cast floor machines, catwalks and grated floors, pipe walls and fume ducts, outdoor pipe sea and skyline, works faces for the kr0 kit)
category: level
status: canon
owner: art-director
lore_ids: [place.the-city, faction.government]
target: mesh
size: "7 Blender packages (PA to PG), about 60 pieces, LOD0 / LOD1 / LOD2; one optional concept run (P0, 4 images)"
format: glb
tool: hand
model: "Blender 5.3 bpy scripts on the ASSET-081 roles and the F trim atlas (no new atlas in round 1); P0 only: Gemini or Scenario Nano Banana 2.1 concept"
credit_budget: 20
reference_images: [art/levels/foundry-belt/canon/industrial-blast-furnace-v1.jpg, art/levels/foundry-belt/canon/industrial-assembly-bay-v1.jpg, art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg, art/levels/foundry-belt/canon/kit-landmarks-sheet-v1.png]
reference_approved_by: kr0   # all four are canon by kr0's keep (ASSET-079, ASSET-085, ASSET-093); kr0's own megafactory refs (art/hardlight/refs/2026-11-24-megafactory-kr0/) are the direction for kinds of structure and scale only, never copied
canon: [art/levels/foundry-belt/canon/kit-megahall-sheet-v1.png, art/levels/foundry-belt/canon/kit-fume-ducts-sheet-v1.png, art/levels/foundry-belt/canon/kit-megaworks-sheet-v1.png]
tags: [foundry, industrial, megafactory, interior, melt-hall, crane, ladle, eaf, caster, catwalk, grating, pipe-wall, fume-duct, pipe-sea, gas-holder, chimney, skyline, kit, blender, mesh, hardlight]
canon_tags: []
updated: 2026-11-29
---

## Why

kr0 (2026-11-24): "I still feel like the map doesn't read like mega factory industrial dystopian. Shouldn't we be inside? For some of it. Let's do a deep critic of the zone and provide suggestions and a break down of work we can hand off. Some agents will have to use blender to create more assets or adjust the kr0 kit." References: `art/hardlight/refs/2026-11-24-megafactory-kr0/` (01 smog skyline over a sea of pipes; 02 an enclosed melt hall with overhead ladle cranes and catwalk layers; 03 a casting floor at human scale). This spec is the asset and kit half of the answer: the pieces Blender agents build and the changes to the kr0 kit. Map, camera and palette code are listed under "Not Blender" for the architect, city-planner and tech-artist.

## Critique of the zone today (art side)

From `art/hardlight/playtest/2026-11-24-foundry-screencast/contact-sheet.jpg` and `2026-11-23-foundry-playthrough/*.jpg`:

1. **It reads as a colourful warehouse district, not a works.** Saturated brick Rust, Ochre, AwnTeal and a bright blue shed under a clean blue sky with cartoon clouds. Only the furnace works (kr0's soot rust and gunmetal, 2026-11-23) reads industrial.
2. **Hall faces are window grids.** `bay-window` rows on halls and sheds read as offices or tenements. Real works faces are cladding, louvres, ducts, buttresses and one high clerestory band.
3. **Nothing is over your head.** Every shot is open sky. Ref 02's scale comes from structure overhead: crane runways, trusses, catwalk layers, ducts. We have no enclosed volume, so we have no "inside".
4. **No mid-ground density.** The streets are wide and flat, with boxes and containers between them. Ref 01's pipe sea, tank banks and chimney forest are missing, and the horizon is empty: no skyline of stacks fading into smog.
5. **No process you can see.** Nothing molten is visible from play: no ladle, pour, slag pot or glowing slab. The war machine (ASSET-098) says what is made, but nothing shows the making.
6. **Human scale cues are rare.** Catwalks, stairs, ladders, pulpits and railings at 1.8 m make the 8 m mech, and the hall around it, read huge (ref 03).

## Look

- **The kit's rules, unchanged (ASSET-081, `.claude/skills/metr0niks-blender/SKILL.md`):** one role per face in COLOR_0 (mass, trim, glow, glass and dark recess). UVs on existing F atlas strips only (panel, plated, streak, roof, roller, pipe, plinth, trim, glow, door, glazing): no new strip in round 1. Hard normals; smooth only on barrels, collars and round shells. Use chamfers of at least 0.15 m (0.3 m on big pieces) where the ink should fall. Export no material. Every build is deterministic and fails on a budget or box breach.
- **Works palette (bible, kr0 2026-11-23 "Soot rust and gunmetal"):** recipes target soot rust `#643834` mass, hearth `#4a2c2a` and gunmetal `#3b4048` trim. Ochre is for crane steel, hazard bands and stair stringers only. Glow is melt amber (kit amber `#ffa940`) for melt, pours, slag, monitor glazing and pulpit windows. No GovRed on plant (K24): red only on State marks, which are out of scope here. No pink or cyan. No text.
- **Shape language:** works plant is State-built, so it should look heavy, repeated, symmetric and bolted. Few big forms read at the chase camera (19 m back, 12 degrees down, FOV 60). Stack detail in layers (column, runway, crab, ropes, hook) rather than as small parts.
- **Mech scale (8 m mech, 1.8 m pilot):** the melt hall nave is at least 40 m clear across, the crane hook rides at least 16 m clear over the floor, the runway rail tops out at 26 m and the roof truss underside sits at 34 m. The mech portal is 16 x 20 m. A ladle stands about one mech tall.
- **Inside reads by its ceiling:** trusses, the monitor's glow strips, runway girders and the crane make the roof layer, catwalks and pipe walls make the middle layer, and grates, slag pots and floor glow make the floor layer. Each layer must still read at LOD1 as a silhouette.
- **Outside reads by density and skyline:** the pipe sea between halls, tank banks and gas holders in the middle ground, and a chimney forest and skyline cards fading into smog at the edge.
- **In-play pieces** carry voxel boxes and walkable tops (`truth S`, as in ASSET-098). Moving parts (`truth D`) carry mount points and travel ranges in their pieces json.

## Contract additions for this spec

- **Interior faces:** the wall-bay contract (+Z out, no vertex at z < 0) stays. A melt hall wall is an outer bay and an inner bay placed back to back, 0.6 m apart. The inner bays are their own ids (`m-bay-*-in`), so the interior gets ducts, galleries and brackets the outside does not.
- **Span-parametric pieces** (trusses, crane bridge, hanging catwalk) are built at spans 32, 40 and 48 m from one script, with the span in the id (`-s40`).
- **Free-standing frame** for every structure, crane and machine: origin at the footprint centre on y 0, +Z forward. Wall and roof pieces keep the ASSET-081 frames.
- **Budgets:** wall bays `bay` 80 / 16 and piers `pier` 120 / 24 from `kit_common`. Clutter under 1.2 m has no LOD1. Structures use LOD0 / LOD1 / LOD2 as in ASSET-095 to ASSET-098, with the numbers below as caps.
- **Drafts:** `art/drafts/ASSET-106/meshes/<pkg>/`, sheets `art/drafts/ASSET-106/r1/<pkg>-sheet.png` (r1 sheets now canon in `art/levels/foundry-belt/canon/`). Every sheet adds one assembled scene: an 8 m mech block and a 1.8 m pilot inside a 40 m melt hall bay at the gameplay camera, plus a 3/4 view.

## Packages (one Blender agent run each)

### P0 Concept gate, optional (credits; before PA to PD)

One ink-look concept run so kr0 approves "inside" at the gameplay camera before about five Blender runs are spent: (a) the melt hall at the chase camera with a mech under a ladle crane, (b) the casting floor with a pour, (c) an outdoor pipe sea with a chimney skyline in smog, (d) a hall exterior with works faces in the soot palette. 4 images, Nano Banana 2.1 (Scenario) or Gemini. Cap 20 credits; check `usage` first. The canon `industrial-blast-furnace-v1.jpg` and `industrial-assembly-bay-v1.jpg` go first as references, and kr0's three refs inform the composition only. The prompt goes to `art/prompts/ASSET-106-r1.txt`. Skip P0 if kr0 says the refs are enough.

### PA Melt hall shell (new set `m`, folder `blender/melthall/`), priority 1

| Id | Size (m) | Frame | Budget LOD0 / 1 / 2 | Brief |
| --- | --- | --- | --- | --- |
| `m-column-40` | 2 x 2, 40 | free | 300 / 90 / 24 | Built-up H column with a stepped base, a crane corbel at 24 to 26 m and a knee brace at the top. Columns stand on a 16 m grid (4 bays) |
| `m-buttress-40` | 2 wide, 40, relief 4 | wall | 200 / 40 | Outside: a stepped steel buttress with a diagonal strut to the plinth, Ochre-free gunmetal |
| `m-bay-base-8` | 4 x 8, relief 0.5 | wall | 80 / 16 | Concrete plinth wall, with a dark refractory band 0 to 2 m on the plinth strip and a heavy top course |
| `m-bay-clad-8` | 4 x 8, relief 0.3 | wall | 80 / 16 | Vertical corrugated cladding (the roof strip on its side, so the ribs run vertical) with one girt line |
| `m-bay-louvre-8` | 4 x 8, relief 0.4 | wall | 80 / 16 | A 3 m louvre band at the top (roller strip; a dark recess behind the blades), with cladding under it |
| `m-bay-duct-8` | 4 x 8, relief 2.4 | wall | 120 / 24 | A 1.8 m vertical duct in front of the cladding, with a collar every 4 m. It tiles vertically into a riser |
| `m-bay-clad-8-in`, `m-bay-duct-8-in`, `m-bay-gallery-8-in` | 4 x 8 | wall (inner) | 80 / 16; 120 / 24; 120 / 24 | Inner faces: plain soot cladding, a duct, and a bay with gallery brackets at 12 m (PD hangs the walk on them) |
| `m-portal-16x20` | 16 x 20, relief 1.2 | wall | 320 / 60 | Mech portal: heavy jambs with hazard-banded edges (trim), a lintel box girder, and a roller door rolled up into a drum. The pilot door beside it is the scale cue |
| `m-truss-s32`, `-s40`, `-s48` | span x 4 deep x 1 | free | 420 / 120 / 30 | Pratt roof truss, bottom chord at 34 m on the columns, with a drop for the monitor at mid-span |
| `m-roof-deck-4x8` | 4 x 8 | roof | 40 / 12 | Roof sheeting seen from below (a dark recess underside) and from above (the roof strip), with purlins as trim |
| `m-monitor-16` | 16 x 12, 6 high | roof | 320 / 90 / 24 | Ridge lantern: glazed long sides in the glow role (light shafts at night), louvred ends and a cap. This is the interior's key light read |
| `m-runway-16` | 16 x 1.4, 2.6 | free | 200 / 60 / 16 | Box girder on the corbels with a crane rail, a 1 m service walk with railing on the wall side, and stiffeners every 2 m |
| `m-runway-stop` | 2 x 3, 2 | free | 150 / - | End buffer block with hazard bands |

Hand-off: "Build set m in `blender/melthall/` per ASSET-106 PA. Use ASSET-081 frames and F strips. Build the trusses at spans 32, 40 and 48 from one function. Write the pieces json with voxel boxes for columns, base and portal. Make a sheet plus a 40 x 48 m hall bay assembled with a mech and pilot inside at the chase camera."

### PB Overhead travelling ladle crane (joins set `cranes`, `blender/cranes/build_ladle_crane.py`, appends `cranes-pieces.json`), priority 1

| Id | Size (m) | Truth | Budget LOD0 / 1 / 2 | Brief |
| --- | --- | --- | --- | --- |
| `ladle-crane-bridge-s32`, `-s40`, `-s48` | span x 10, 5 | D | 1800 / 600 / 150 | Twin box girders (3 m deep) in Ochre crane steel, end carriages with wheels on the PA rail, a walkway with railing, the crab rails, a festoon, and an operator cab hung under one end with an amber window. It travels along the runway |
| `ladle-crane-crab` | 10 x 12, 6 | D | 1200 / 400 / 100 | Main trolley: gunmetal machinery house, the round drum hood from ref 02 (one big readable disc), motors and a railing. It travels across the bridge |
| `ladle-crane-beam` | 10 x 2, 3 | D | 500 / 160 / 40 | Lifting beam with two C hooks (sized to the PC ladle trunnions) and hazard-banded ends |
| `ladle-crane-ropes` | 1 x 1 unit | D | 48 / 16 / - | Four rope falls built 1 m tall to be scaled on Y in game, so the hook height is free |

Hand-off: "Build the ladle crane in `blender/cranes/` per ASSET-106 PB. Reuse `cranes_common.py` and record mount points: bridge on the runway at y 26, crab on the bridge, beam under the crab through the scaled ropes. Give travel ranges in json. Make the sheet with the PC ladle stand-in hooked at 16 m clear over a mech."

### PC Melt and cast floor machines (new set `meltshop`, `blender/meltshop/`), priority 1 (converter 2)

| Id | Size (m) | Truth | Budget LOD0 / 1 / 2 | Brief |
| --- | --- | --- | --- | --- |
| `ladle` | 7 dia, 8 | S | 600 / 200 / 50 | Tapered riveted bowl, two trunnions, a rim spout, a thick lip, and a slag crust in the glow role on top. It stands on the floor or hangs from PB |
| `ladle-pour` | 2 x 4, 14 | - | 120 / 40 / - | Glow-role pour stream with a splash collar at the foot. Pose it with the ladle tilted 35 degrees |
| `eaf` | 16 x 16, 20 | S | 2400 / 800 / 200 | Hero: an electric arc furnace shell on a rocker platform with a working deck and railings, a domed roof, three electrode columns poking up 8 m, mast arms, a tap spout and a glow seam at the shell joint |
| `converter` | 14 x 12, 18 | S | 1800 / 600 / 150 | Pear vessel in a trunnion ring between two pedestals with a hood stub above. Priority 2 (it repeats the EAF's job) |
| `tundish-car` | 12 x 4, 4 | S | 400 / 120 / 40 | Trough with glow-role nozzles on a rail car |
| `caster-segment-8` | 8 x 6, 10 | S | 700 / 240 / 60 | Curved strand on roll frames with a glowing slab in it, a spray-chamber box and a walk on top. Modules chain |
| `runout-table-8` | 8 x 4, 1.5 | S | 220 / 60 / - | Roller table, plus a `-hot` variant with a glowing slab in the glow role |
| `slag-pot-car` | 7 x 4, 5 | S | 400 / 120 / 40 | Bowl on a carrier with a slag glow crust. Cover-height for a mech |
| `scrap-bucket` | 6 x 6, 5 | S | 300 / 100 / 30 | Clamshell charging bucket with a scrap heap in it |
| `ingot-stack` | 4 x 4, 2 | S | 150 / - | Clutter: stepped ingots |

Hand-off: "Build set meltshop in `blender/meltshop/` per ASSET-106 PC, using the ASSET-098 truth and voxel rules. The eaf is the hero: a chunky silhouette, with the electrodes as the read. Use glow only where molten. Make a sheet plus an assembled casting floor: eaf, ladle under the PB stand-in, slag pot, caster segment, mech and pilot."

### PD Grated floors, catwalks and stairs (new set `walks`, `blender/walks/`), priority 1

| Id | Size (m) | Truth | Budget | Brief |
| --- | --- | --- | --- | --- |
| `grate-deck-4x4` | 4 x 4, 0.3 | S | 60 / 12 | Raised deck with grating bars of at least 0.15 m (trim) over a dark recess. Mech-walkable |
| `grate-pit-8x8` | 8 x 8, 0.3 | S | 120 / 24 | Pit lid with a glow-role underlight through the bars (the casting floor's glow, ref 03) |
| `catwalk-4` | 4 x 1.5, 1.2 | - | 120 / - | Pilot-scale walk: grated deck, two railings, toe plates |
| `catwalk-corner`, `catwalk-tee` | 1.5 x 1.5 | - | 100 / - | Joints |
| `catwalk-stair-4` | 6 x 1.5, 4 | - | 150 / 30 | Stair with stringers in Ochre and treads |
| `ladder-cage-8` | 1 x 1, 8 | - | 150 / 30 | Caged ladder |
| `wall-gallery-16` | 16 x 2, 1.4 | - | 240 / 60 | Cantilever gallery on the PA inner brackets at 12 or 20 m. Layering two levels gives ref 02's balconies |
| `hang-walk-s40` (s32, s48) | span x 1.5 | - | 300 / 90 / 24 | Catwalk hung from the PA trusses by rods |
| `operator-pulpit` | 4 x 4, 12 | S | 300 / 100 / 30 | Glazed cab (glow amber) on legs with a stair. A good scale cue next to the eaf |
| `mech-platform-8` | 8 x 8, 12 | S | 400 / 120 / 30 | Steel deck on four X-braced columns with a stair and heavy railings. Walkable top at y 12 for a mech perch |

Hand-off: "Build set walks in `blender/walks/` per ASSET-106 PD. Make the pilot-scale pieces snap on a 0.5 m grid to PA's brackets. Include voxel boxes for grate-deck, grate-pit, pulpit and mech-platform. Make a sheet plus a stacked catwalk scene: two gallery levels, a stair and a ladder, with mech and pilot."

### PE Pipe walls and fume ducts (joins set `pipes`, `blender/pipes/build_pipes_r3.py`), priority 2

| Id | Size (m) | Truth | Budget LOD0 / 1 / 2 | Brief |
| --- | --- | --- | --- | --- |
| `duct-wall-8` | 8 x 16, relief 3 | S | 420 / 120 / 30 | Four vertical pipes, 0.8 to 2 m bore, with collars and two cross headers, tiling side by side and stacked. Ref 02's walls of ducts, inside or outside a hall |
| `pipe-bundle-8` | 8 x 2, 2 | - | 300 / 90 / 20 | Six lines (0.6 to 1.2 m) on a bracket shelf, for wall runs and rack tops |
| `fume-duct-8` | 8 x 3.2, 3.2 | - | 220 / 60 / 16 | 3 m extraction duct with hangers and a seam band |
| `fume-duct-elbow`, `fume-duct-riser-16` | 4 x 4; 3.2 x 16 | - | 220 / 60 / 16 | Turn and riser to the roof |
| `fume-hood-12` | 12 x 12, 6 | - | 400 / 120 / 30 | Canopy hood over the eaf with a duct collar |

Hand-off: "Extend set pipes per ASSET-106 PE with build_pipes_r3 (ASSET-095 rules, pipe strip, smooth barrels). Make a sheet plus a duct wall on a PA inner face with the fume hood over an eaf stand-in."

### PF Outdoor density and skyline (new set `skyline`, `blender/skyline/`; the incline joins `conveyor`), priority 1 (cards, pipe sea, chimneys), 2 (spheres, gas holder, incline)

| Id | Size (m) | Truth | Budget LOD0 / 1 / 2 | Brief |
| --- | --- | --- | --- | --- |
| `pipe-sea-16` | 16 x 16, 6 | S | 900 / 300 / 80 | Five to seven parallel pipes (1.5 to 4 m) on sleepers at staggered heights, with one crossing. Rough walkable top. Ref 01 |
| `pipe-sea-16-turn`, `pipe-sea-16-riser` | 16 x 16, 6; 16 x 16, 14 | S | 900 / 300 / 80 | The field turns 90 degrees, or turns up into a rack |
| `chimney-thin-90` | 4 dia, 90 | S | 320 / 90 / 24 | Thin riveted stack with two platform rings, a ladder and amber obstruction lamps |
| `chimney-cluster-3` | 12 x 12, 90 | S | 760 / 220 / 60 | Three stacks on a shared plinth with linking platforms |
| `skyline-card-128` | 128 x 1, 60 to 120 | - | 400 / - | Far silhouette strip in three depths (near, mid, far): stacks, cooling towers, gas holders and roofline as flat, slightly relieved shapes, mass role only. The tech-artist fogs and tints the depths |
| `flare-stack-60` | 3 x 3, 60 | S | 200 / 60 / 16 | Lattice-guyed flare with a glow tip |
| `domed-tank-bank-3` | 30 x 10, 14 | S | 700 / 240 / 60 | Three domed tanks on one plinth with a top walkway and a stair. Ref 01's row |
| `sphere-tank-12` | 12 dia, 16 | S | 500 / 160 / 40 | Sphere on legs with a stair |
| `gas-holder-44` | 44 dia, 48 | S | 1800 / 500 / 120 | Column-guided gasholder: lattice guide frame around a drum. A far-ring silhouette |
| `conveyor-incline-16` | 16 x 4, 4 to 8.3 | S | 300 / 100 / 24 | ASSET-096 gallery at 15 degrees, chaining to `transfer-tower` |

Hand-off: "Build set skyline in `blender/skyline/` per ASSET-106 PF. Skyline cards are one-LOD far meshes, so keep the silhouette the read. Give pipe-sea modules voxel boxes and walkable tops. Make a sheet plus a 64 x 64 m pipe-sea block with a chimney cluster and cards behind it at the chase camera."

### PG kr0 kit adjustments: works faces (new package `fworks`, `blender/fworks/`, F atlas, set-f frames), priority 1

| Id | Size (m) | Budget | Brief |
| --- | --- | --- | --- |
| `bay-clad` | 4 x 4, relief 0.3 | 80 / 16 | Vertical corrugated sheet (roof strip on its side) to replace `bay-window` on halls and sheds |
| `bay-louvre` | 4 x 4, relief 0.4 | 80 / 16 | Louvre band (roller strip, dark recess) |
| `bay-vent-fan` | 4 x 4, relief 0.6 | 80 / 16 | 2.6 m extract fan in a square shroud |
| `bay-duct` | 4 x 4, relief 1.8 | 120 / 24 | Vertical 1.4 m duct segment with a collar that tiles up a face. A row of risers reads "works" from the street |
| `pier-steel-16` | 1 x 16, relief 0.8 | 120 / 24 | Exposed H column with a knee brace, for hall corners instead of brick piers |
| `roof-flue-stack` | 2 x 2, 8 | 150 / 30 | Already named in `design/city-planning.md` s13 (pending id): a hall roof flue with a rain cap |
| `roof-extract-hood` | 4 x 4, 3 | 150 / 30 | Roof extract box with louvres |
| `smelter-stack-90` | 8 x 8, 90 | 2400 / 700 / 160 | A taller variant of ASSET-085 `smelter-stack`, with two platform rings, so the skyline gets stacks over 60 m |

Hand-off: "Build fworks in `blender/fworks/` per ASSET-106 PG. Use the set f wall frames exactly so KitPlan can swap them for bay-window on halls with no layout change. Make a sheet plus the ASSET-081 example hall re-faced: clad, louvre, duct risers, a clerestory `bay-furnace-band` only at the top, steel piers."

## Not Blender (hand to others; needs kr0 where marked)

- **Palette for the whole works (tech-artist, kr0's yes):** extend 2026-11-23's soot rust and gunmetal from the furnace to the halls, sheds and smelters (`KitPlan` recipes: Hall Slate/Rust, Shed Rust/Ochre). Ochre would stay on crane steel and hazard trims only. AwnTeal, and bright Rust housing, would come off the works core and stay on the housing edge, toned down. The crew's pink and cyan tags then pop as the bible intends.
- **Hall faces (implementer, view only):** stop placing `bay-window` rows on halls and sheds, and place the PG bays instead.
- **Sky and smog (tech-artist):** a teal-grey height fog and a smog layer in place of the clean blue sky, with the PF skyline cards at the map edge.
- **Going inside (architect and city-planner, kr0's yes):** one or two halls become enterable melt shops. They need a nave of at least 40 m, hook clearance of at least 16 m and a roof of about 38 to 40 m. Today's halls are 40 to 46 x 44 to 53 x 24 to 31 m, and section 12 freezes hall heights, so this is a map and rule change. Interior views also need a camera occluder fade for roofs and walls, interior light (monitor shafts, melt glow) and nav through the portals. A moving crane over play is dressing; a pour or crane hazard would be a GDD rule for kr0.

## Order, cost, time

P0 (optional, at most 20 credits, one run) comes first. PG and PF have no map dependency, so they run in parallel straight away. PA follows, then PB, PC and PD in parallel on PA's frame, and PE last. The Blender packages cost 0 credits. Each is one agent run of about 1 to 2 hours (build, GLB checks, Cycles sheet at 960 px and 32 samples). Integration into Unity comes after kr0's keep, by the implementer or tech-artist.

## Prompt

None yet. P0's prompt will be saved as `art/prompts/ASSET-106-r1.txt` before any run.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |

## kr0's marks

- 2026-11-29 (Review Desk, ASSET-106): keep. No note, no images starred; the three r1 preview sheets moved to canon as `art/levels/foundry-belt/canon/kit-megahall-sheet-v1.png` (hall), `kit-fume-ducts-sheet-v1.png` (ducts) and `kit-megaworks-sheet-v1.png` (megaworks). The GLBs stay in `art/drafts/ASSET-106/meshes/` where the kit pipeline wrote them. The Foundry mega factory stream stays on hold.
