---
id: ASSET-085
name: Foundry Belt landmarks (Blender-scripted smelter stack, cooling tower, ladle gantry, State booth, spire top, conveyor bridge)
category: level
status: canon
owner: art-director
lore_ids: [place.the-city, faction.government]
target: mesh
size: "6 landmarks, LOD0 / LOD1 / LOD2 each (18 GLBs), 8 to 2742 tris; budget 8000 / 3000 / 800"
format: glb
tool: hand
model: "Blender 5.3 bpy script (art/hardlight/kit/foundry/blender/build_landmarks.py) on the ASSET-081 roles and trim atlas; no generation in r1"
credit_budget: 0
reference_images: [art/levels/foundry-belt/canon/kit-concept-a-jsr-street-v1.jpg, art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg, art/levels/foundry-belt/canon/kit-concept-b-overwatch-street-v1.jpg]
reference_approved_by: kr0
kr0_ok: "Review Desk q-foundry-kit-spend, 2026-11-20: up to 270 Scenario CU for generated landmarks (any later spend on this spec draws on it)"
canon: [art/levels/foundry-belt/canon/kit-landmarks-sheet-v1.png]
tags: [foundry, city, kit, landmark, blender, mesh, smelter, stack, chimney, cooling-tower, ladle, gantry, state-booth, checkpoint, spire, dish, conveyor-bridge, hardlight]
canon_tags:
  - "art/levels/foundry-belt/canon/kit-landmarks-sheet-v1.png | foundry kit landmarks sheet smelter stack cooling tower ladle gantry state booth spire conveyor bridge"
updated: 2026-11-21
---

## Why

Slice 3 of the Foundry city kit, "Landmarks, view only (replace mode)" (`design/plans/2026-11-20-foundry-city-kit.md` sections 1, 2, 3 "Generated landmarks", 4 row 3; ids in `design/city-planning.md` section 13). The voxel landmarks are boxes and stepped cylinders; concept A and B (kr0: "I like them all. Mix as you see fit") show tapered banded stacks, hyperbolic cooling towers, a portal gantry with a hanging ladle and a red-trimmed checkpoint booth. The coordinator asked for Blender first; the Scenario connection on this machine is not authorized, so r1 spends nothing.

## Look

- **The kit's rules, unchanged (ASSET-081):** one flat colour per role (COLOR_0 mass, trim, glow, glass), the value-only trim atlas `foundry-kit-f-trim.jpg` (no new strip), hard normals with smooth rings on round shells, bevels and chamfers of 0.15 m or more where the ink line should fall.
- **Smelter stack:** a riveted steel stack on a square brick plinth, tapering 7.4 to 5.8 m across, Ochre bands at FoundryGen's 12, 24, 36 and 48 m, a flared cap with a dark throat (concept B's brick stacks, concept A's banding).
- **Cooling tower:** a pale Stone hyperbolic shell, two ink rings, a rolled lip, a lattice of raking legs over a dark gap at the foot, a dark core seen from above (concept A district).
- **Ladle gantry:** FoundryGen's gallery (deck 12 to 14 on three legs, four vats) dressed: girder grid under the deck, 1 m rails, the vats as ladle tubs with slag glow; a portal frame on the deck ends with truss girders, a trolley and a hanging ladle (concept A and B street).
- **State booth:** Slate kiosk, glass on three sides, gunmetal roof slab, GovRed only as the sill band, the barrier arm housing and the beacon (bible: red is the State's; never pink or cyan).
- **Spire top:** the uplink tower as a set-back Slate mast with slit windows, the GovRed light ring at 90 m with lamp blocks, a gunmetal drum and a dish looking 40 degrees up, an antenna with a red tip.
- **Conveyor bridge:** a 4 m module of the 4 x 4 m gallery: Ochre truss sides over Rust cladding with a window band, the flat top at 4 m as the standable walk in the hall roof texture.
- No text, no logos; no faction colour off its owner.

## Sizes, pivots and how each maps onto FoundryGen

Frame: metres, +X = world +x, +Z = world +z, +Y up (glTF Y-up; the ASSET-081 README's glTFast X-mirror caveat applies). Pivot at the footprint's lower-left (min x, min z) on the ground it stands on. Numbers from `unity/Assets/Hardlight/Gen/FoundryGen.cs` and `DistrictProfile.Foundry`.

| Id | Footprint x by z, height (m) | FoundryGen voxels it replaces | Pivot (world) | Scaling |
| --- | --- | --- | --- | --- |
| `smelter-stack` | 8 x 8, 60 | `Stack` (132, 368)-(140, 376), `ChimneyH` 60, Ochre course every 12 m | (132, 0, 368) | none |
| `cooling-tower` | 34 x 34, 50 (reference) | 4 towers at (218 or 322, 350 or 440), drawn r 16-17, h 40-55 | (cx - r, 0, cz - r) | X, Z by 2r / 34; Y by h / 50 |
| `ladle-gantry` | 60 x 12, 33.6 | `Gallery` (170, 82)-(230, 94), deck top `DeckY` 14, 2 thick; legs 2 x 2 at x 172, 214, 226, z 92; vats 4 x 4 x 4 at x 172, 180, 216, 224, z 86 | (170, 0, 82) | none |
| `state-booth` | 4 x 4, 4 | none yet (section 13: a gate fixture section 12 names; front +Z, housing on +X) | where the plan puts it | none |
| `spire-top` (pending id) | 10 x 10, 48 | uplink tower 8 x 8 at (508, 433), 48 to 94, GovRed ring 10 x 10 at 90 | (507, 48, 432) | none; tops at 96 (section 13 "tower to 96"), 2 m over the voxels |
| `conveyor-bridge` | 4 x 4, 4 (module) | none yet (Gen builds its voxels in slice 4; section 13: 4 wide, span up to 25, 4 high, underside 14 or more) | module lower-left on the underside | n = round(span / 4) modules, X by span / (4 n) |

Known mismatches against the voxels (replace mode: collision stays voxel):
- **Cooling tower:** the mesh is 16.9 m in radius at the foot (voxel 17) but 13.2 at the waist; the voxel column is 15 above 0.6 h, so from about 20 m up the drawn shell sits up to 2.5 m inside the collision. Fine at mech height; a shot at the upper shell stops short of it. A closer fit (waist 14.6) read as a bucket, not a cooling tower.
- **Ladle gantry:** the portal posts stand on the deck's ends (x 0.2 to 1.2 and 58.8 to 59.8) and the girders, trolley and ladle sit above the deck (ladle underside 23.6 m, 9.6 m over the deck), view only with no collision. In the concept the portal stands on the street over the road; that would put legs in the run band, so it is not done.
- **Smelter stack:** round inside the square voxel column (corners up to 1.2 m of air at the top).
- **`spire-top`** is not a section 13 id (section 13 has `control-spire` for the whole building); listed as pending.

## Scenario or Trellis candidates (not spent)

The script gets the stack, the towers, the booth, the spire top and the bridge close to the concepts: their shapes are revolutions and boxes. It cannot get close on:

| Candidate | Why | CU (Trellis 2, about 45 each) |
| --- | --- | --- |
| Ladle with bail and hook (the gantry's hanging ladle and the four vats, one mesh, instanced) | The concept's ladle is a heavy cast vessel with ribs, trunnions, a pour lip and a forged bail; the script gives a plain tub | 45 |
| Plate store gantry crane (`GantryLegs`, deck 14) and the scrap yard loading crane (`CraneAt`, 30 m, jib 28) | Not scripted in r1; lattice cranes read better generated and re-mapped | 45 |
| State booth (optional) | Close already; a pass would add the concept's chunky pressed-steel detail | 45 |

Proposed spend: ladle and crane, 90 CU, plus one fix round on each, 180 CU, inside the 270 kr0 approved. Each generated mesh would be re-mapped in Blender to our roles and atlas strips (as the Quaternius clutter was) and kept inside the LOD budgets. The dish and light ring do not need it.

## Prompt

No prompt: r1 is scripted. Script: `art/hardlight/kit/foundry/blender/build_landmarks.py`; preview `art/hardlight/kit/foundry/blender/preview_landmarks.py`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-20 | Blender 5.3 bpy, headless | `art/drafts/ASSET-085/meshes/kit-f-<id>-lod<0-2>.glb` (copies in `unity/Assets/Hardlight/Art/Meshes/FoundryKit/Landmarks/`), sheet `art/hardlight/kit/foundry/preview/landmarks-sheet.png` | 0 | Tris LOD0 / LOD1 / LOD2: smelter-stack 1776 / 576 / 184, cooling-tower 2742 / 1318 / 178, ladle-gantry 2200 / 1016 / 520, state-booth 232 / 208 / 66, spire-top 712 / 464 / 146, conveyor-bridge 90 / 28 / 12 (a 4 m module). All inside their footprints, COLOR_0, TEXCOORD_0 and NORMAL present. Self-check: the r1 tower (waist 14.6) read as a bucket, refit to waist 13.2; the bridge showed back faces end on, given dark end caps. Still weak: the gantry's ladle is small and plain next to the concept, and the portal stands on the deck, not the street |

## kr0's marks

- 2026-11-21 (Review Desk, ASSET-085): keep. No note, no images starred; the landmarks preview sheet moved to canon as the reference. The GLBs stay in `unity/Assets/Hardlight/Art/Meshes/FoundryKit/` and the build script's output in `art/drafts/ASSET-085/meshes/`.
