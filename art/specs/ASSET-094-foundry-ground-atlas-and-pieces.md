---
id: ASSET-094
name: Foundry ground, set g (channel-packed ground atlas of 8 m tiles, raised ground pieces, the loading-ramp skin)
category: level
status: canon
owner: art-director
lore_ids: [place.the-city, faction.government]
target: mesh
size: "one 2048 RGBA ground atlas (4 x 4 cells of 512 px, 480 px tiles of 8 m); 8 ground pieces, 50 to 220 tris"
format: png (atlas), glb (pieces)
tool: hand
model: "numpy and PIL painter (art/hardlight/kit/foundry/blender/ground/paint_atlas_g.py), Blender 5.3 bpy (build_ground.py, preview_ground.py)"
credit_budget: 0
reference_images: [art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg, art/levels/foundry-belt/canon/kit-concept-a-jsr-street-v1.jpg]
reference_approved_by: kr0   # both references are canon by kr0's keep (ASSET-079); the refs-industrial photos are kind-of-structure guides only
canon: [art/levels/foundry-belt/canon/kit-ground-sheet-v1.png]
tags: [foundry, ground, floor, atlas, slab, joint, trench, grate, chequer, rail, sleeper, scorch, drain, hatch, hazard, stencil, digits, plinth, bollard, ramp, blender, hardlight]
canon_tags:
  - "art/levels/foundry-belt/canon/kit-ground-sheet-v1.png | foundry kit ground set g 8 m tiles slabs trenches rails bay numerals loading ramp pieces"
updated: 2026-11-22
---

## Why

kr0 (2026-11-22): "The floor still doesn't look good and district appropriate." Package P1 of `design/plans/2026-11-22-foundry-industrial-floor.md`; the contract is the tech-artist's look paper `design/plans/2026-11-22-foundry-industrial-floor-look.md` sections 4 to 6 (it wins over the main plan: 0 new materials, the atlas rides on the existing street material), zone recipes from `design/plans/2026-11-22-foundry-industrial-floor-zones.md`.

## Look

- Poured warm concrete in 8 m slabs, one mech unit: a 0.25 m sawn joint on every tile border (6 px ink line plus a darker groove), quiet two-value stains, repours as a per-cell tone offset.
- 16 cells exactly as the look paper's table: slab A, slab B, 4 m cross, patched tarmac; trench run, L, T, hatch slab; chequer plate, rail band, scorched slab, drain slab; overlays hazard chevron edge, bay box and walk line, stencil digits 0-9, stain sheet.
- Channels built from palette-keyed paintings by one pack step: R tone (0.5 = street), G worn paint coverage, B bone or hazard, A ink. Ink lines 6 px at 60 px/m, hand-wobbled; nothing 1-2 px.
- Paint is worn bone and Ochre hazard, never a flood, never a ring of 3 m or more; GovRed only as a per-cell tint of the hazard channel on State marks.
- Trenches read as depth from the play camera: steel lips, an ink pit, a lit far wall, two shaded pipes, grating over half the run (view only, no recess).
- Raised pieces (option c) on the F atlas: stepped machine plinths with 1 m bolt plates, a bolt plate, a banded bollard, a pump stub, a trench-end housing, a rail buffer stop; all 1.1 m or lower, 0.3 m relief for plinths. Hazard bands are roles, not paint.
- The loading ramp (8 x 8, rising 1.5 m) is a skin for the F2 voxel slice only.

## Prompt

None: scripted, no model. `paint_atlas_g.py` (atlas), `trim_layout_g.json` (cells, channels, zone colours), `build_ground.py` (meshes), `compose_ground.py` and `preview_ground.py` (sampler and sheet), all under `art/hardlight/kit/foundry/blender/ground/`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-22 | numpy/PIL painter, Blender 5.3 Cycles CPU + Freestyle | `art/hardlight/kit/foundry/foundry-kit-g-ground.png` (packed), `.jpg` (colour view), `art/drafts/ASSET-094/meshes/ground/*.glb`, `art/hardlight/kit/foundry/preview/ground-sheet.png`, `art/drafts/ASSET-094/r1/` | 0 | Review. Self-check: dropped before review the first trench (pit read as mid grey inside the 0.72-1.18 tone range; now an ink pit), a wrapping trench stub at tile edges, a backface on the trench-end housing and an open pipe end on the pump stub. Kerb, trench-cover, drain, steel-plate and hatch meshes not built: the look paper puts them on the atlas |

## kr0's marks

- 2026-11-22 (Review Desk, ASSET-094): keep. No note, no images starred; the preview sheet moved to canon as `art/levels/foundry-belt/canon/kit-ground-sheet-v1.png`. The GLBs and build scripts stay where the kit pipeline writes them.
