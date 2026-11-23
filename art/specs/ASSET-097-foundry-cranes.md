---
id: ASSET-097
name: Foundry cranes (Blender-scripted slewing crane on a stepped plinth, portal crane, stop 5 yard gantry; jibs, frame and bridge as turning parts)
category: level
status: canon
owner: art-director
lore_ids: [place.the-city, faction.government]
target: mesh
size: "3 cranes in 7 parts, LOD0 / LOD1 / LOD2 each (21 GLBs); slewing 2451 / 654 / 180 (budget 4000 / 1500 / 400), portal 1962 / 558 / 140 (5000 / 1800 / 500), yard 1649 / 310 / 114 (3000 / 1000 / 300)"
format: glb
tool: hand
model: "Blender 5.3 bpy script (art/hardlight/kit/foundry/blender/cranes/build_cranes.py) on the ASSET-081 roles and F trim atlas; no generation"
credit_budget: 0
reference_images: [art/levels/foundry-belt/canon/kit-landmarks-sheet-v1.png, art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg]
reference_approved_by: kr0   # both references are canon by kr0's keep (ASSET-085 2026-11-21, ASSET-079 2026-11-20); the refs-industrial photos are kind-of-structure guides only
canon: [art/levels/foundry-belt/canon/kit-cranes-sheet-v1.png]
tags: [foundry, city, kit, crane, slewing-crane, portal-crane, gantry, yard-gantry, plate-store, jib, lattice, hook, festoon, quay, blender, mesh, hardlight]
canon_tags:
  - "art/levels/foundry-belt/canon/kit-cranes-sheet-v1.png | foundry kit slewing crane portal crane yard gantry"
updated: 2026-11-22
---

## Why

Package P4 of the Foundry industrial floor plan (`design/plans/2026-11-22-foundry-industrial-floor.md` sections 2 and 3): in-play cranes for the quay, the scrap yard and the stop 5 plate store (`design/city-planning.md` s12 stop 5: gantry crane, deck 14, legs 2 x 2 at (246,285), (274,285), (246,323), (274,323)). ASSET-097 was free on origin/main when written. Refs (kinds of structure and scale only, nothing copied): `art/hardlight/kit/foundry/refs-industrial/ref-8-slewing-crane.jpg`, `ref-4-props.png` (gantries), and the ASSET-092 r2 painting (a draft, reference only).

## Look

- **The kit's rules, unchanged (ASSET-081, ASSET-085):** one role a face in COLOR_0, F atlas strips only (plinth, plated, trim, roof, roller, glazing, glow, door, panel; no new strip), hard normals, no material, chunky members of 0.15 m or more.
- **Slewing crane:** a two-tier stepped concrete plinth (10 x 10, tiers at 2 and 4 m) with a 16-step stair cut into its +x side and railings, an octagonal pedestal with a gallery (y 8) reached by a steel stair, a hazard-striped collar and an Ochre slew ring at 11-12. On it the turning part: turntable, a plated machinery house with a dark louvre band, a counterweight with Ochre and black hazard bands, a cab with a lit window toward the jib, an A-frame mast with pendants, and a 40 m box-lattice jib (bottom chords level at world 15) with a head, beacon, floods and a festoon cable in sagging loops. The lifting frame (trolley, four ropes, hazard-striped spreader, two side bars, two C hooks) is its own part.
- **Portal crane:** 16 m gauge (rails at x +-8, travel along z), four legs on Ochre bogies with hazard ends and dark wheels, knee braces and an X brace on each rail side, a 14 m deck (Ochre plate, hazard band, railing, ladder), 12 m clear under it; the turning part has a house, cab, counterweight, A-frame topping out at 30 m, and a luffing lattice boom (28 m at 18 degrees) with a hook block over the water side.
- **Yard gantry:** four 1.6 m legs on 2 x 2 concrete feet at the s12 leg cells (centres 28 x 38), hazard-striped leg feet, two runway girders and two end girders with their tops at 14 (deck), crane rails, end stops, railings, a ladder, a festoon on the east runway, yard floods; the bridge (double girder, end trucks, trolley, hook beam with two hooks) is its own part and travels z -17..17.
- **Colour roles (recipes in the json):** Rust mass (steel), Slate mass on the slewing plinth (concrete), Ochre trim (rails, stairs, plates, trolleys, hooks, hazard light stripes), glass gunmetal (hazard dark stripes, vents, ropes, cable, wheels), kit amber `#ffa940` glow (floods, beacon, cab windows). No GovRed: these are works plant, not State marks (K24). No text.
- **Scale:** at the gameplay camera the slewing crane's jib passes over an 8 m mech at world 15 and its hooks hang at the mech's knee; the person-sized stairs, rails and ladders read as small cues beside the mech.

## Pieces

| Id (pending) | Box in its frame (m) | tri0 / tri1 / tri2 | Budget | Truth | Pivot and mount |
| --- | --- | --- | --- | --- | --- |
| `slewing-crane` | x, z -5..5; y 0..12 | 726 / 136 / 52 | 1400 / 500 / 150 | S | footprint centre on y 0 |
| `slewing-crane-jib` | x -4.5..4.5, y 0..15.5, z -11.5..45 | 1456 / 378 / 82 | 2200 / 800 / 200 | D (rest-pose house box in `voxels_rest`) | slew axis on the bearing; mounts at (0, 12, 0) of the plinth, turns about +Y |
| `slewing-crane-frame` | x -4.6..4.6, y -13..0, z -1.6..1.6 | 269 / 140 / 46 | 400 / 200 / 50 | D | trolley on the bottom chords; mounts at (0, 3, 30) of the jib, travel z 8..40 |
| `portal-crane` | x -9.2..9.2, y 0..16, z -7.2..7.2 | 958 / 264 / 60 | 3000 / 1000 / 300 | S | footprint centre on y 0 |
| `portal-crane-jib` | x -3.6..3.6, y -14..14, z -9..31 | 1004 / 294 / 80 | 2000 / 800 / 200 | D (rest-pose box) | slew axis; mounts at (0, 16, 0), top at world 30 |
| `yard-gantry` | x -15..15, y 0..15.2, z -20..20 | 1328 / 220 / 72 | 2000 / 700 / 200 | S | footprint centre (world (261, 305)) on y 0 |
| `yard-gantry-bridge` | x -15..15, y -6.5..4.8, z -2.6..2.6 | 321 / 90 / 42 | 1000 / 300 / 100 | D | runway rail top; mounts at (0, 14.2, z), travel z -17..17 |

Voxel boxes (1 m cells, pivot frame, `[x0, y0, z0, x1, y1, z1]`), walkable tops and the world placement are in `art/hardlight/kit/foundry/blender/cranes/cranes-pieces.json`. Part budgets are a split of the plan's per-crane budget.

## Prompt

None: scripted geometry. Build and preview:

```
blender -b -P art/hardlight/kit/foundry/blender/cranes/build_cranes.py
blender -b -P art/hardlight/kit/foundry/blender/cranes/preview_cranes.py -- --out <scratch>
python3 art/hardlight/kit/foundry/blender/cranes/preview_cranes.py --compose <scratch>
```

The build exits 1 on a vertex outside its box, a GLB without COLOR_0, TEXCOORD_0 or NORMAL, a GLB triangle count that differs from the built one, or a count over budget. Two builds give the same bytes (checked).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-22 | Blender 5.3 script | 7 parts x 3 LODs: `art/drafts/ASSET-097/meshes/kit-f-<id>-lod<n>.glb`; sheet `art/hardlight/kit/foundry/preview/cranes-sheet.png` (copy `art/drafts/ASSET-097/r1/cranes-sheet.png`) | 0 | Self-check: palette roles and hazard as geometry pass; silhouettes hold at LOD2; no text, no red; back faces found in the preview (house and turntable undersides, girder ends, bogie and wheel bottoms) closed before the sheet. Weak: the night tiles are dim and the floods are small (0.6-0.8 m) at sheet scale; the slewing LOD2 jib is a solid tapered box |
| r2 | 2026-11-22 | Blender 5.3 script (slice E asks, `design/plans/2026-11-22-foundry-industry-e.md` s5) | `yard-gantry-parked` (S, skin fitted to FoundryGen's Stop 5 boxes: legs 2 x 2 to 12, closed 30 x 40 deck 12-14; tri 992 / 136 / 44), `yard-gantry-bridge-parked` (D, trolley centred, hook hoisted, lowest point world 14.3, parked at z 16.6; tri 319 / 82 / 42). GLBs `art/drafts/ASSET-097/r2/meshes/`, sheet `art/drafts/ASSET-097/r2/cranes-r2-sheet.png`, script `cranes/build_cranes_r2.py` | 0 | **Review** (r1 stays canon). The build fails if the voxels differ from Gen's boxes, anything but a leg sits under 12, or the bridge passes the stops. Known: r1's ring voxels do not match Gen's closed slab, so r2 shows the slab closed (grated infill); r1's knee braces, festoon and side ladder (under 12 over the plaza, K10) are dropped; the ladder runs up a leg to a hatch |

## Open

- **For the integrator (code side):** pending ids need a `KitCatalog` yes; GLBs go to `FoundryKit/Cranes/` (not copied); turning parts are parented at the mounts above (the frame to the jib, so it slews with it). glTFast mirrors one axis: check one crane against its bounds first. Plan site moves: the s13 O3 portal crane site overlaps the water (plan section 2); the quay and scrap-yard sites are the city-planner's.
- **Casters:** the plan has 0 new casters (8 of 8 used); the tech-artist rules on the jibs' shadows.

## kr0's marks

- 2026-11-22 (Review Desk, ASSET-097): keep. No note, no images starred; the preview sheet moved to canon as `art/levels/foundry-belt/canon/kit-cranes-sheet-v1.png`. The GLBs and build scripts stay where the kit pipeline writes them.
