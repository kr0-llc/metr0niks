---
id: ASSET-099
name: Foundry yard props (tank farm, tank car, gate, masts, clutter)
category: level
status: canon
owner: art-director
lore_ids: [place.the-city, faction.government]
target: mesh
size: "11 props, 2 LODs each"
format: glb
tool: hand
model: "P6 Blender 5.3 bpy build, Cycles CPU and Freestyle ink preview, 0 CU"
credit_budget: 0
reference_images: [art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg, art/levels/foundry-belt/canon/kit-landmarks-sheet-v1.png]
reference_approved_by: kr0   # both references are canon by kr0's keep (ASSET-079, ASSET-085); the refs-industrial photos are kind-of-structure guides only
canon: [art/levels/foundry-belt/canon/kit-props-sheet-v1.png]
tags: [foundry, industrial, props, tank-farm, tank-car, height-gate, yard-mast, hardlight]
canon_tags:
  - "art/levels/foundry-belt/canon/kit-props-sheet-v1.png | foundry yard props tank farm tank car gate masts transformer clutter"
updated: 2026-11-22
---

## Why

Package P6 of the Foundry industrial floor plan (design/plans/2026-11-22-foundry-industrial-floor.md section 3): the yard props that make a mech-scale industrial yard. Drafts only; kr0 marks them on the Review Desk.

## Look

- Chunky, ink-friendly forms read at the gameplay camera; F atlas strips only (plated, plinth, trim, panel, roof, glow, glazing); roles mass, trim, glow, glass, one a face.
- `tank-car` carries no red and no glow role (tank cars are not State, K24). `yard-mast-16` and `-20` heads have a glow underside and lens (Sodium glow role).
- `height-gate`: 24 m wide, 14 m clear under the beam, nothing inside |x| < 10 below y = 14 (the build fails otherwise), hazard bands are alternating trim and mass geometry, four glow lamps.
- Frame: footprint centre on y = 0, +X along, +Z forward. No new atlas strip, no material.

## Pieces

| Id | Size x z y (m) | Tris LOD0 / LOD1 | Class |
| --- | --- | --- | --- |
| bottle-rack | 2 x 1 x 1.5 | 136 / 10 | clutter |
| bund-wall | 8 x 1.2 x 2 | 92 / 18 | set |
| fan-unit | 3 x 3 x 3 | 154 / 32 | set |
| height-gate | 24 x 3 x 16 | 376 / 28 | large |
| sandbags | 4 x 1 x 1.2 | 66 / 10 | clutter |
| tank-car | 16 x 3 x 4.5 | 380 / 68 | large |
| tank-farm-tank-12 | 12 x 12 x 14 | 476 / 72 | large |
| tank-farm-tank-8 | 8 x 8 x 10 | 432 / 72 | large |
| transformer | 4 x 3 x 4 | 218 / 34 | set |
| yard-mast-16 | 4 x 2 x 16 | 174 / 64 | large |
| yard-mast-20 | 4 x 2 x 20 | 184 / 64 | large |

Budgets: clutter 150 / 20-40, set pieces 300 / 60, large 700 / 150, masts 400 / 100. Voxel boxes and walkable tops are in `art/hardlight/kit/foundry/blender/props/props-pieces.json`.

## Files

- Build: `blender -b -P art/hardlight/kit/foundry/blender/props/build_props.py` (deterministic; exit 1 on a contract break); preview: `preview_props.py -- --out <dir>` then `--compose <dir>`.
- GLBs: `art/drafts/ASSET-099/meshes/props/<id>-lod<n>.glb`. Sheet: `art/hardlight/kit/foundry/preview/props-sheet.png`, copy `art/drafts/ASSET-099/r1/props-sheet.png`.

## Runs

| Run | What | Result | kr0's marks |
| --- | --- | --- | --- |
| r1 | Blender build, 22 GLBs, day and night preview | for review | |
| r2 | Blender build (slice E asks, `design/plans/2026-11-22-foundry-industry-e.md` s5): modular height gate, D. `height-gate-post` (1 x 1, 14; tri 90 / 28 / 10), `height-gate-beam-4` (4 m, 14-16; tri 46 / 12 / 8), `height-gate-beam-end` (over a post; tri 34 / 18 / 8), assembly rows `height-gate-24` and `height-gate-32` (posts just outside the street). 9 GLBs `art/drafts/ASSET-099/r2/meshes/`, sheet `art/drafts/ASSET-099/r2/props-r2-sheet.png`, script `props/build_props_r2.py`; the build checks the street stays clear under 14 and the beam is unbroken | **review** (r1 stays canon). Known: a lone beam-4 tile shows its open ends (closed by the ends in a gate) | |

## Prompt

None: Blender-scripted geometry (no image or mesh generation). The build script is the source.

## kr0's marks

- 2026-11-22 (Review Desk, ASSET-099): keep. No note, no images starred; the preview sheet moved to canon as `art/levels/foundry-belt/canon/kit-props-sheet-v1.png`. The GLBs and build scripts stay where the kit pipeline writes them.
