---
id: ASSET-095
name: Foundry giant pipe set (giant pipe module, bellows, elbows, cradle, end housing, pipe racks, pipe bridge, valve cluster)
category: level
status: canon
owner: art-director
lore_ids: [place.the-city]
target: mesh
size: "11 pieces, LOD0 / LOD1 / LOD2 (28 GLBs), 24 to 584 tris"
format: glb
tool: hand
model: "Blender 5.3 bpy script (art/hardlight/kit/foundry/blender/pipes/build_pipes.py) on the ASSET-081 roles and F trim atlas; no generation"
credit_budget: 0
reference_images: [art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg, art/levels/foundry-belt/canon/kit-landmarks-sheet-v1.png]
reference_approved_by: kr0   # both references are canon by kr0's keep (ASSET-079, ASSET-085); the refs-industrial photos are kind-of-structure guides only
canon: [art/levels/foundry-belt/canon/kit-pipes-sheet-v1.png]
tags: [foundry, industrial, kit, blender, mesh, pipe, giant-pipe, bellows, elbow, cradle, pipe-rack, pipe-bridge, valve, hardlight]
canon_tags:
  - "art/levels/foundry-belt/canon/kit-pipes-sheet-v1.png | foundry kit giant pipe bellows elbows cradle racks pipe bridge valve cluster"
updated: 2026-11-22
---

## Why

Swarm package P2 of `design/plans/2026-11-22-foundry-industrial-floor.md` (sections 2 and 3): the giant pipe on cradles, racks and a bridge for the cooling zone, the East margin and the hall aprons, so the industrial floor reads huge against an 8 m mech. The references are for the kinds of structure and their scale only. Nothing is copied from them.

## Look

- **The kit rules are unchanged (ASSET-081):** each face has one role in COLOR_0 (mass, trim, glow, glass). UVs use only the existing F strips (plated, trim, pipe, plinth, panel, door, glow). There is no new strip and no material. Pipe barrels, flange bands and bellows bands have smooth normals; every other edge is hard so the ink line falls on it.
- **Giant pipe:** a 4.5 m bore. The barrel is plated rust, with Ochre half flanges at both ends, so a run shows a chunky 0.6 m double flange every 8 m. Two small lines ride the +z flank on brackets, and a manway hatch sits on the crown as a scale cue. The bellows variant has two joint plates, two convolutions and two tie rods over the crown.
- **Cradle:** a concrete saddle with a Slate steel liner on the arc and four anchor plates.
- **End housing:** an 8 x 8 x 10 plated Slate box with Ochre ribs, bands and a collar that takes the pipe. A 2.2 m door with steps under an amber lamp is the person-scale cue. A stepped roof carries a vent stack and a hood.
- **Racks:** an 8 m portal bay with Slate steel and Rust lines on shelves at 6 and 9 m. The deck at 9 or 12 m is walkable.
- **Pipe bridge:** a 24 m through truss on two lattice towers. It gives 12 m of clearance, has a walkable deck at 13 m and amber lamps on the towers.
- **Colours:** no red, pink or cyan, and no text.

## Sizes, frames, voxels

Every piece uses the same frame: +x along the run, +y up, +z across, with the origin at the centre of the footprint on y 0. The giant pipe's axis is at y 4.0, where it rests in a cradle. Triangles, bounds, budgets, recipes, voxel cells (1 m, relative to the footprint's min corner) and walkable tops are listed per piece in `art/hardlight/kit/foundry/blender/pipes/pipes-pieces.json`.

| Id | Size x by z, h | tri0 / tri1 / tri2 | Budget | Truth |
| --- | --- | --- | --- | --- |
| `giant-pipe` | 8 x 7, 7 | 338 / 116 / 28 | 400 / 120 / 40 | S (4 x 4 cell core, top y 6) |
| `giant-pipe-bellows` (pending id) | 8 x 7, 7.2 | 396 / 116 / 28 | 400 / 120 / 40 | S |
| `giant-pipe-elbow` | 8 x 8, 7 | 380 / 116 / 32 | 400 / 120 / 40 | S |
| `giant-pipe-elbow-v` (pending id) | 8 x 8, 8 | 380 / 116 / 32 | 400 / 120 / 40 | S |
| `pipe-cradle` | 3 x 6, 2.5 | 102 / 30 / - | 150 / 40 / - | S |
| `pipe-end-housing` | 8 x 8, 10 | 424 / 110 / 52 | 1200 / 400 / 120 (P2's own) | S |
| `pipe-rack-2` (pending id) | 8 x 6, 9.6 | 214 / 50 / 24 | 300 / 80 / 24 | S legs and deck (top 9) |
| `pipe-rack-3` (pending id) | 8 x 6, 12.6 | 274 / 68 / 24 | 300 / 80 / 24 | S legs and deck (top 12) |
| `pipe-bridge` | 24 x 6, 16.4 | 584 / 184 / 48 | 1500 / 500 / 150 (P2's own) | S towers, deck (13), top chords (16) |
| `valve-cluster` (pending id) | 3 x 2, 2.4 | 236 / 56 / - | 300 / 60 / - | D |

## Build

```
blender -b -P art/hardlight/kit/foundry/blender/pipes/build_pipes.py            # GLBs + pipes-pieces.json; exit 1 on a contract break
blender -b -P art/hardlight/kit/foundry/blender/pipes/preview_pipes.py -- --out art/drafts/ASSET-095/r1
python3 art/hardlight/kit/foundry/blender/pipes/preview_pipes.py --compose art/drafts/ASSET-095/r1   # preview/pipes-sheet.png
```

The build is deterministic: two builds give identical bytes.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-22 | Blender 5.3 script | `art/drafts/ASSET-095/meshes/kit-f-*-lod*.glb` (28), sheet `art/hardlight/kit/foundry/preview/pipes-sheet.png`, renders `art/drafts/ASSET-095/r1/` | 0 | For review. Open items: side lines stop at elbows and pass through the bellows plates. The ends of a lone rack bay and the bridge lines are open, so the preview shows magenta back faces there; in a run the next piece covers them. A pipe-bridge with cradles carries a giant pipe at axis 17, which no elbow chain reaches on the 8 m grid (rises are 8 + 8k). The voxel legs of the racks are 2 cells wide around 1 m columns. LOD1 facets (10) do not line up with the elbow-v's turned frame. |
| r2 | 2026-11-22 | Blender 5.3 script (slice E asks, `design/plans/2026-11-22-foundry-industry-e.md` s5) | `pipe-bridge-tower` (S, 4 x 6, walk 15; tri 644 / 70 / 44), `pipe-bridge-truss-8` (D, 8 m module, underside 14, deck 15, top 18.5; tri 270 / 114 / 32), assembly row `pipe-bridge-long` (32 m: 4 modules, 40 m: 5). GLBs `art/drafts/ASSET-095/r2/meshes/`, sheet `art/drafts/ASSET-095/r2/pipes-r2-sheet.png`, script `pipes/build_pipes_r2.py` | 0 | **Review** (r1 stays canon). Self-check: underside 14 checked by the build, tower walk flush with the truss deck, voxels cover the tower; no text, no red. Known: a pipe-rack-3 feeder (deck 12) meets the tower 3 m under its walk (the lines step up there); line ends open between modules (closed in a run), so tiles show magenta at the cut |

## kr0's marks

- 2026-11-22 (Review Desk, ASSET-095): keep. No note, no images starred; the preview sheet moved to canon as `art/levels/foundry-belt/canon/kit-pipes-sheet-v1.png`. The GLBs and build scripts stay where the kit pipeline writes them.

## Prompt

None: Blender-scripted geometry (no image or mesh generation). The build script is the source.
