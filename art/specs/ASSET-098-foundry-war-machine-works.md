---
id: ASSET-098
name: Foundry State war-machine works (Blender-scripted limbs on cradles, plate rack, test stand, line module, frame at 3 stages, finished machine standing and lying, well wagon)
category: level
status: canon
owner: art-director
lore_ids: [place.the-city, faction.government]
target: mesh
size: "12 pieces, LOD0 / LOD1 / LOD2 each (36 GLBs), 54 to 1912 tris; budgets per piece in works-pieces.json (machine 6000 / 2000 / 600)"
format: glb
tool: hand
model: "Blender 5.3 bpy script (art/hardlight/kit/foundry/blender/works/build_works.py) on the ASSET-081 roles and F trim atlas; no generation"
credit_budget: 0
reference_images: [art/levels/foundry-belt/canon/kit-landmarks-sheet-v1.png, art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg]
reference_approved_by: kr0   # both canon by kr0's keep (ASSET-085 2026-11-21, ASSET-079 2026-11-20) for the kit look; the machine itself has no kr0-approved 2D reference yet: the ASSET-092 and ASSET-093 r2 paintings (drafts, under review) were subject guides only
subject_references: [art/drafts/ASSET-092/r2-ink/assembly-bay-r2.jpg, art/drafts/ASSET-093/r2-ink/key-street-r2.jpg]
canon: [art/levels/foundry-belt/canon/kit-works-sheet-v1.png]
tags: [foundry, industrial, kit, blender, mesh, war-machine, state, assembly-line, production-line, limb, cradle, plate-rack, test-stand, gantry, well-wagon, train, hardlight]
canon_tags:
  - "art/levels/foundry-belt/canon/kit-works-sheet-v1.png | foundry state war-machine works limbs cradles plate rack test stand line frame finished machine well wagon"
updated: 2026-11-22
---

## Why

Package P5 of the Foundry industrial plan (`design/plans/2026-11-22-foundry-industrial-floor.md` section 2 "Mega factory story" and section 3 row P5): the State's war-machine production line, so the works tell what the Foundry makes. The machine is **unnamed State dressing pending kr0** (open item 4 of the industrial scale plan, `design/city-planning.md` "Industrial scale"); nothing here names it. The two reference paintings are drafts under review (not canon) and were used for the kinds of things in the works only. The machine's silhouette is the one slice D draws (`FoundryHeroes.Bay.cs` `WarMachine`, read only: a 56 m design at 1.1, 61.6 m to the collar).

## Look

- **The kit's rules, unchanged (ASSET-081):** one role a face in COLOR_0 (mass, trim, glow, glass and recess), F atlas strips only (panel, plated, plinth, trim, glow; no new strip), hard normals with smooth joint balls, chamfers of 0.3 m or more where the ink should fall, no material exported.
- **Government shape language (bible):** hard angles, symmetric, matching panels, hazard bands, many small red eyes. Red only on State marks: the machine's, limbs' and plates' bands (trim) and the State lamps (glow). The game colours the roles; the recipe for each piece is in `works-pieces.json`.
- **The machine:** slice D's legs (feet with toe claws, shins with two red bands, ball knees, thighs, ball hips), pelvis with its red band, torso, shoulders and arms at slice D's numbers. Stage 1: feet, bare leg struts, joints, pelvis frame and a spine post. Stage 2: plated legs and the open torso cage with the reactor block, no arms. Stage 3: slice D itself (one arm, one chest plate, the dark lamp bar with three lamps, loose cables, the empty shoulder mount). Finished: closed chest, both chest plates, a red lamp band with six lamps, both arms with knuckles, pauldrons with red rims and two eyes each, a squat head hood sunk between the shoulders with a dark visor and four small red eyes, a back pack with vents and two stacks. The top stays at 61.6 m.
- **Lying:** the finished machine on its back, sole to collar along +X (61.6 m), front up, 42 m wide across the arms.
- **Parts yard (in play, cover):** a thigh (14 m), shin (12 m) and forearm (9 m) each lying on two steel saddle cradles, a red band on each limb; an A-frame rack of leaning armour plates, every other plate banded red.
- **Test stand:** a 20 x 20 x 40 m four-post gantry, X-braced on three sides, decks every 8 m, an Ochre stair, an Ochre and Slate hazard front girder, two clamp arms and a clamp beam that close on the machine's pelvis back, cable looms over the top and down to junction boxes, State red beacons on the corners.
- **Line module (16 m):** two cast track beds with rails under the frame's feet, Ochre hazard edges, a cable duct; overhead, a box girder at 63-66 m hung from the bay truss, a trolley with a hazard-banded hoist block and hook, Sodium work lights, a power festoon.
- **Well wagon (26 m):** two bogies with wheels, end decks, fishbelly well girders, a well floor with two saddles, Ochre hazard buffer beams, State red marker lamps.

## Sizes, frames, truth

Frame: the landmark frame (`art/hardlight/kit/foundry/README.md` "Landmarks"): metres, +X = world +x, +Z = world +z, +Y up, pivot at the footprint's lower-left on the ground. The machine faces +Z; its design axis sits at x 21, z 10. Voxel boxes are `[x0, y0, z0, x1, y1, z1]` in 1 m cells. The build checks that every vertex of an S piece lies inside its voxel boxes.

| Id | x by z, height (m) | Truth | tri LOD0 / 1 / 2 | Budget | Voxel boxes; walkable top |
| --- | --- | --- | --- | --- | --- |
| `limb-cradle-thigh` | 14 x 8, 7 | S | 292 / 192 / 108 | 1200 / 400 / 120 | [0,1,0,14,7,8] [5,0,0,7,4,8] [9,0,0,11,4,8]; y 7 |
| `limb-cradle-shin` | 12 x 8, 7 | S | 280 / 180 / 96 | 1200 / 400 / 120 | [0,1,0,12,7,8] [3,0,0,5,4,8] [7,0,0,9,4,8]; y 7 |
| `limb-cradle-forearm` | 9 x 7, 6 | S | 240 / 156 / 72 | 1200 / 400 / 120 | [0,1,0,9,6,7] [2,0,0,4,3,7] [6,0,0,8,3,7]; y 6 |
| `plate-rack` | 8 x 4, 6 | S | 198 / 144 / 54 | 600 / 200 / 60 | [0,0,0,8,4,4] [0,4,1,8,6,3]; y 6 (z 1-3) |
| `test-stand` | 20 x 20, 40 | view | 1344 / 776 / 228 | 2500 / 900 / 250 | none |
| `line-module` | 16 x 28, 72 | view | 412 / 316 / 100 | 1500 / 500 / 150 | none |
| `war-machine-stage-1` | 42 x 24, 61.6 | view | 604 / 276 / 168 | 6000 / 2000 / 600 | none |
| `war-machine-stage-2` | 42 x 24, 61.6 | view | 1108 / 564 / 348 | 6000 / 2000 / 600 | none |
| `war-machine-stage-3` | 42 x 24, 61.6 | view | 1494 / 702 / 460 | 6000 / 2000 / 600 | none |
| `war-machine-finished` | 42 x 24, 61.6 | view | 1912 / 832 / 560 | 6000 / 2000 / 600 | none |
| `war-machine-lying` | 62 x 42, 24 | view | 1912 / 832 / 560 | 6000 / 2000 / 600 | none |
| `well-wagon` | 26 x 4, 2 | view | 388 / 132 / 60 | 600 / 200 / 60 | none |

Placement notes for the integrator are in each row's `world` and `pivot` fields of `works-pieces.json` (test stand to machine offset, the frames turned 90 degrees on the line's beds, the wagon's saddles).

## Rebuild

```
blender -b -P art/hardlight/kit/foundry/blender/works/build_works.py            # GLBs, works-pieces.json (exit 1 on a contract break)
blender -b -P art/hardlight/kit/foundry/blender/works/preview_works.py -- --out <dir>
python3 art/hardlight/kit/foundry/blender/works/preview_works.py --compose <dir>  # preview/works-sheet.png and r1/works-sheet.png
```

Deterministic: two builds give the same bytes (checked 2026-11-22).

## Open for kr0 and the integrator

- **The machine is unnamed State dressing** until kr0 says what it is (industrial scale plan, open item 4). Narrative-consistency still has to check the works before G (plan section 3, "Lore and look owed").
- **The lying machine does not fit a wagon.** It is 61.6 m long and 42 m wide across the arms (26 m at the pelvis). A 26 x 4 m well wagon cannot carry it: as drawn it lies across three coupled wagons (78 m) and overhangs both sides by about 19 m. kr0 picks one: keep that overhang (view only, past the edge), ship it in sections (torso on one wagon, limbs on cradles on others), use a wider heavy transporter, or move it by barge (O3's portal crane). The stop 3 train's sim box does not change in this package.
- **No approved 2D reference of the machine.** The kit look references are canon; the machine's subject guides (ASSET-092 and ASSET-093 r2) are drafts on the Review Desk. kr0's keep of ASSET-092 r2 (or a machine concept) would cover the rule of 2026-11-03 for this subject.
- **The finished machine is 1912 triangles** of a 6000 budget; LOD0 has room for more panel steps if the look review asks for them.
- No Unity files were touched; the GLBs are drafts in `art/drafts/ASSET-098/meshes/`.

## Prompt

None: hand-built in Blender. The scripts are the recipe.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-22 | Blender 5.3 (`build_works.py`, `preview_works.py`) | 12 pieces x 3 LODs, `art/drafts/ASSET-098/meshes/kit-f-<id>-lod<n>.glb`; sheet `art/hardlight/kit/foundry/preview/works-sheet.png` (copy `art/drafts/ASSET-098/r1/works-sheet.png`), scene renders in `art/drafts/ASSET-098/r1/renders/` | 0 | Self-check: every piece within its box and budget; no back faces seen in day or night renders after all prisms were closed (the first pass left open ends that showed through on the lying machine and under the pauldrons); red only on bands and lamps; the frames read at slice D's silhouette; the lying machine overhangs its wagons (see open items). For review. |

## kr0's marks

- 2026-11-22 (Review Desk, ASSET-098): keep. No note, no images starred; the preview sheet moved to canon as `art/levels/foundry-belt/canon/kit-works-sheet-v1.png`. The GLBs and build scripts stay where the kit pipeline writes them.
