---
id: ASSET-086
name: Foundry Belt city kit, housing set h (tenement and workshop block walls, base fronts, piers, caps, roof deck, canopy, fire escape and the H trim atlas)
category: level
status: canon
owner: art-director
lore_ids: [place.the-city, faction.crew]
target: mesh
size: "14 pieces (12 with LOD0 and LOD1, 2 clutter pieces LOD0 only), 2 to 90 tris each; one 2048 trim atlas (foundry-kit-h-trim.jpg)"
format: glb
tool: hand
model: "Blender 5.3 bpy script (art/hardlight/kit/foundry/blender/build_housing.py), atlas painted with numpy and PIL (paint_atlas_h.py); layouts from the Quaternius Downtown City MegaKit, rebuilt and retextured"
credit_budget: 0
credit: "Quaternius, CC0"
reference_images: [art/levels/foundry-belt/canon/kit-concept-b-overwatch-district-v1.jpg, art/levels/foundry-belt/canon/kit-concept-c-dystopia-street-v1.jpg, art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg]
reference_approved_by: kr0
canon: [art/levels/foundry-belt/canon/kit-housing-sheet-v1.png]
tags: [foundry, city, kit, modular, housing, tenement, workshop, blender, mesh, atlas, brick, shutter, shopfront, awning, fire-escape, roof-deck, rust-roof, quaternius, hardlight]
canon_tags:
  - "art/levels/foundry-belt/canon/kit-housing-sheet-v1.png | foundry kit housing set h tenement workshop block walls base fronts piers roof deck canopy fire escape"
updated: 2026-11-21
---

## Why

Slice 4b of the Foundry city kit ("Structure", BOARD.md slice 4 plan, 4b views): H1 to H6 are real tenements and workshop blocks (kr0, 2026-11-20, Review Desk, `q-foundry-kit-housing`: real buildings, Slum lots, shop neon on the base). Piece ids and recipes: `design/city-planning.md` section 13 (Pieces, Recipes, the housing roof deck); naming and budgets: `design/plans/2026-11-20-foundry-city-kit.md` sections 2 and 3. Source meshes: the CC0 Quaternius Downtown City MegaKit kr0 imported and accepted (`research/2026-11-20-quaternius-downtown-megakit.md`), refitted to our pivots and retextured to our roles; no pack texture ships.

## Look

- **Housing, not halls:** a tenement is a brick block of 3 m floors with two small framed windows a bay, a shop base (lit shopfronts, roller shutters, striped awnings), a parapet and a rusty roof deck; a workshop block is the same grammar, lower, with AwnTeal shutters. Told apart from halls at 100 m by the floor rhythm and the window grid (concept B district, right side).
- **Brick as value, colour by role:** the walls are painted brick drawn in the atlas (faint 0.25 m courses, worn patches where the paint is gone, rust under the sills, soot at the head); mass, trim, glow and glass come from vertex colour, so Rust, Ochre or AwnTeal mass costs no material.
- **Trim marks structure, not storeys** (ASSET-081 rule): plinth, base top belt, corner piers, window frames and sills, the parapet coping. Middle floors carry no belts.
- **Base at street level:** shopfront display and transom in the glow role (WinWarm at night or shop neon, base only), a blank sign board for a picture-only sign, a 2.3 m door; roller shutters in the trim role so workshops colour them AwnTeal.
- **Kowloon accretion on tenements only:** fire escapes (one a face), canopies over shops; never on halls or State pieces.
- **Rust roof deck:** the housing roof is the Rust roof texture from the H atlas (tar paper rolls, rusted sheet patches, ponding stains), never a flat fill.
- **Ink:** steps and bevels of 0.12 to 0.5 m with hard normals where the ink pass must draw; the atlas carries the fine lines.
- **No words, no faction colours:** no text anywhere; no red, pink or cyan in the meshes (shop neon is the implementer's colour on the glow role, base only).

## Prompt

None: no generation. Scripts: `art/hardlight/kit/foundry/blender/build_housing.py`, `paint_atlas_h.py`, `preview_housing.py`; README `art/hardlight/kit/foundry/blender/README-housing.md`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-20 | Blender 5.3 bpy + numpy/PIL; Quaternius Downtown City MegaKit (CC0) layouts | 14 pieces `kit-h-*` (26 GLBs) in `art/drafts/ASSET-086/meshes/h/` (same bytes in `unity/Assets/Hardlight/Art/Meshes/FoundryKit/H/`), atlas `foundry-kit-h-trim.jpg`, sheet `art/hardlight/kit/foundry/preview/housing-sheet.png` | 0 | All pieces inside their budgets and boxes. Self-check: pass on palette roles, no text, no faction colour, silhouette (window grid, shop base, awnings, fire escape read at street distance). Open: the preview places raw GLBs, so worn brick patches and roof deck patches repeat per storey and per tile; in game the per-instance U shift (k x 4 m) varies them. The preview's piece borders are Freestyle lines between separate objects, not mesh lines. Nothing dropped. |

## kr0's marks

- 2026-11-21 (Review Desk, ASSET-086): keep. No note, no images starred; the housing preview sheet moved to canon as the reference. The GLBs and atlas stay in `unity/Assets/Hardlight/Art/Meshes/FoundryKit/` and the build script's output in `art/drafts/ASSET-086/meshes/`.
