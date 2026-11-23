---
id: ASSET-096
name: Foundry conveyor set (Blender-scripted conveyor gallery, trestle, transfer tower, stair, hopper)
category: level
status: canon
owner: art-director
lore_ids: [place.the-city]
target: mesh
size: "5 pieces, LOD0 / LOD1 / LOD2 (stair LOD0 / LOD1), 14 GLBs, 12 to 1174 tris"
format: glb
tool: hand
model: "Blender 5.3 bpy script (art/hardlight/kit/foundry/blender/conveyor/build_conveyor.py) on the ASSET-081 roles and F trim atlas; no generation"
credit_budget: 0
reference_images: [art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg, art/levels/foundry-belt/canon/kit-landmarks-sheet-v1.png]
reference_approved_by: kr0   # both references are canon by kr0's keep (ASSET-079, ASSET-085); the refs-industrial photos are kind-of-structure guides only
canon: [art/levels/foundry-belt/canon/kit-conveyor-sheet-v1.png]
tags: [foundry, city, kit, conveyor, gallery, trestle, transfer-tower, hopper, stair, lattice, blender, mesh, hardlight]
canon_tags:
  - "art/levels/foundry-belt/canon/kit-conveyor-sheet-v1.png | foundry kit conveyor gallery trestle transfer tower stair hopper"
updated: 2026-11-22
---

## Why

Swarm package P3 of the Foundry industrial floor plan (`design/plans/2026-11-22-foundry-industrial-floor.md` section 3): the conveyor system that ties the yards together, matching the canon `conveyor-bridge` landmark section (ASSET-085). Kind of structure and scale from `art/hardlight/kit/foundry/refs-industrial/ref-7-conveyor-gantry.jpg` (reference only, nothing copied).

## Look

- **Kit rules (ASSET-081/085):** one flat role per face in COLOR_0 (mass, trim, glow, glass), F atlas strips only (plated, trim, plinth, roof, panel, glazing, glow), no new strip, hard normals, chunky forms (bars 0.14 m and up, chamfers 0.15 m).
- **Recipe:** Foundry Rust mass (sheets, legs, chute), Ochre trim (lattice, belts, stairs, roof decks on the roof strip), kit amber glow (control-room band, hanging lamps), Vault glass (belt, openings, inside). No red: nothing here is State-marked.
- **conveyor-gallery:** the 4 x 4 bridge section, open-sided: truss on both sides, belt on idlers with an ore mound, inner walkway with a handrail, flat roof as the walk. LOD0 has no end caps (they would show at every joint through the open side); LOD1/LOD2 are closed tubes.
- **conveyor-trestle:** a tapering lattice bent, 2 x 6, 16 m (scale Y for 12 to 16), concrete feet, a head the gallery sits on.
- **transfer-tower:** four legs with X lattice, switchback stairs inside, a 10 x 10 house from 14 to 24 with sheet courses, a lit control-room band on the z faces, gallery openings on the x faces (y 16 to 20, z 3 to 7), a funnel chute to y 6.
- **conveyor-stair:** a 4 m rise flight with a top landing and handrails (the 2 m person scale cue).
- **hopper:** a 6 x 6 x 8 bin on braced legs, funnel and gate, an intake grid in the walkable top.
- **In play:** every piece lists its 1 m voxel boxes and walkable tops in `conveyor-pieces.json`; stairs, chute, landings and the gallery's inner walk are view only.

## Prompt

None (scripted). Build and preview:

```
blender -b -P art/hardlight/kit/foundry/blender/conveyor/build_conveyor.py
blender -b -P art/hardlight/kit/foundry/blender/conveyor/preview_conveyor.py -- --out <scratch>
python3 art/hardlight/kit/foundry/blender/conveyor/preview_conveyor.py --compose <scratch>
```

## Pieces

| Id | Footprint x by z, height | tri0 / tri1 / tri2 | Budget | Pivot |
| --- | --- | --- | --- | --- |
| `conveyor-gallery` | 4 x 4, 4 (module, tile along X) | 166 / 34 / 12 | 600 / 120 / 16 | underside lower-left, as conveyor-bridge |
| `conveyor-trestle` | 2 x 6, 16 (Y scale to 12) | 376 / 76 / 42 | 800 / 220 / 60 | ground lower-left; gallery at (x, 16, z + 1) |
| `transfer-tower` | 10 x 10, 24 | 1174 / 316 / 60 | 4000 / 1500 / 400 | ground lower-left |
| `conveyor-stair` | 6 x 2, 5.1 (4 m rise) | 218 / 28 / - | 400 / 80 | ground lower-left, foot of the flight |
| `hopper` | 6 x 6, 8 | 310 / 118 / 50 | 800 / 220 / 60 | ground lower-left |

Files: `art/drafts/ASSET-096/meshes/kit-f-<id>-lod<n>.glb`, `art/hardlight/kit/foundry/blender/conveyor/conveyor-pieces.json`, preview `art/hardlight/kit/foundry/preview/conveyor-sheet.png` (copy `art/drafts/ASSET-096/r1/conveyor-sheet.png`). The build is byte-deterministic and exits 1 on a box, attribute, triangle-count or budget break. Not copied into `unity/` (integration does that).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-21 | Blender 5.3 script | 5 pieces, 14 GLBs | 0 | Self-check: palette roles and silhouettes read at the gameplay camera; no text, no red. Known: a LOD0 gallery run's open end shows its inside (back faces) unless it docks on a tower opening or a hall wall; the preview mech is a block stand-in; Freestyle lines, not `HlInkLit`, so in-game captures are owed |
| r2 | 2026-11-22 | Blender 5.3 script (slice E asks, `design/plans/2026-11-22-foundry-industry-e.md` s5) | `transfer-tower-4way` (S, 10 x 10 x 24, gallery openings y 16-20 on all four faces; tri 1214 / 336 / 100), voxels and walk top as r1. GLBs `art/drafts/ASSET-096/r2/meshes/`, sheet `art/drafts/ASSET-096/r2/conveyor-r2-sheet.png`, script `conveyor/build_conveyor_r2.py` | 0 | **Review** (r1 stays canon). Self-check: T2's turn (in on x 0 at z 3-7, out on z 0 at x 3-7) docks on the plan's coordinates; unused openings read as dark hatches; the build checks a dark opening on every face; no text, no red |

## kr0's marks

- 2026-11-22 (Review Desk, ASSET-096): keep. No note, no images starred; the preview sheet moved to canon as `art/levels/foundry-belt/canon/kit-conveyor-sheet-v1.png`. The GLBs and build scripts stay where the kit pipeline writes them.
