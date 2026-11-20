---
id: ASSET-081
name: Foundry Belt city kit, set f (Blender-scripted wall, trim, roof and clutter pieces and the trim atlas)
category: level
status: review
owner: art-director
lore_ids: [place.the-city, faction.government]
target: mesh
size: "26 pieces (17 with LOD0 and LOD1, 9 clutter pieces LOD0 only; 6 of them imported from the Quaternius Downtown City MegaKit), 2 to 100 tris each; one 2048 trim atlas"
format: glb
tool: hand
model: "Blender 5.3 bpy script (art/hardlight/kit/foundry/blender/), atlas painted with numpy and PIL; round 3 clutter from the Quaternius Downtown City MegaKit (Quaternius, CC0), retextured"
credit_budget: 0
reference_images: [art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg, art/levels/foundry-belt/canon/kit-concept-a-jsr-street-v1.jpg, art/levels/foundry-belt/canon/kit-concept-b-overwatch-street-v1.jpg]
reference_approved_by: kr0
canon: []
tags: [foundry, city, kit, modular, blender, mesh, atlas, trim, sawtooth, hardlight, quaternius, rust-roof, clutter]
canon_tags: []
updated: 2026-11-20
---

## Why

Slice 2 of the Foundry city kit, "The Foundry set" (`design/plans/2026-11-20-foundry-city-kit.md` sections 2 and 3; piece ids in `design/city-planning.md` section 13). kr0 asked whether Blender can make the kit's assets; it can, headless. kr0 on ASSET-079: "I like them all. Mix as you see fit." Slice 1's verifier listed what the code-built pieces lacked: one window for every bay, flat tooth caps, a furnace band of scattered windows, a base with no plinth or doors, no downpipes, rust or grime (`art/hardlight/playtest/2026-11-20-foundry-kit/round2/`).

## Look

- **The mix:** structure from B (Overwatch: chunky oversized trims, readable bay lines, stepped cornice with brackets, deep sills), surface from A (JSR: one flat colour per mass, a second for trims, thick ink lines), mood from C (dystopia: grime rising from the street, rust streaks, plated patches, the furnace glow).
- **Trim marks structure, not storeys** (round 2, 2026-11-20, from the tech-artist and reviewer look reviews against concept A): the base top, the cornice, corners, window reveals and door jambs. A middle floor is mass only. A hall reads as a tall plain shed: big flat mass, one glazed band, thick lines; floor rhythm belongs to the tenements. Corner piers carry trim at the foot, the base top and the cap only. Grime and splash live on the base and plinth only; rust streaks are 0.25 to 0.4 m wide shapes hanging from the cornice and sills, so they survive at 40 m.
- **Grid:** bays exactly 4 m, middle floors 4 m, hall base 8 m (two floors, the mech's height), top band 4 m. Piers authored at 16 m and stretched by the implementer.
- **Colour by role, not texture:** every vertex carries one role (mass, trim, glow, glass); the atlas is value and ink only, so the district recipe (hall: slate mass, rust trim, WinWarm band) costs no material. No faction colour in the kit: no red, pink or cyan.
- **Silhouette at game zoom:** sawtooth teeth with a steep glazed face (glow), a continuous furnace clerestory, a stepped cornice, corner piers with a groove and bands, buttresses, a roller door with a roller box, a personnel door (2.3 m, the bible's door scale cue) under a hood.
- **Ink:** hard normals and bevels or steps of 0.15 to 0.5 m wherever the screen-space ink pass must draw; the atlas carries the fine lines (mullions, slats, rivets) and never doubles a geometric line (no painted seams on pilasters or bay lines).
- **Variety without new meshes:** glazing patterns sit one per 4 m U segment and the mass streaks avoid the bay lines, so an instance U shift of k x 4 m changes the window and the grime with no seam.
- **Rust roofs are a texture** (round 3, kr0 2026-11-20, Review Desk: "rust is more of a texture no?"): hall and shed roofs read as weathered corrugated sheet metal in the Rust colour, never a flat salmon fill and never clay tile (round 4): long ribs down the slope, oxidised sheets as full-length darker columns, straight laps with rivet rows, rust streaks and patches running down the slope. North lights may glow at night.
- **Plating comes in courses** (round 4, tech-artist change 6): a plated bay is whole-bay sheets in the wall's mass colour with one lap seam and one trim batten, laid in runs of neighbours on one floor; never single patches or stickers.
- **Amber is the kit's warm light** (round 4, proposed working hex `#ffa940`): the furnace band, north lights and lit windows glow a deep amber, the warmest thing in the frame as in concept A, kept a step off Sodium `#ff9a2e` (street lamps only). Waits on kr0.
- **Clutter so nothing floats** (round 3): wall AC units, risers, canopy posts, a side door, drains and manholes, imported from the Quaternius Downtown City MegaKit (Quaternius, CC0) and retextured to the roles and atlas: no pack texture, no brick, no brand, bevels under 0.15 m folded.
- **No words** anywhere; signage stays with the sign sheet (ASSET-029) and `content/text/`.

## Prompt

No image model. The scripts are the prompt: `art/hardlight/kit/foundry/blender/build_kit.py` (one function per piece id), `pack_pieces.py` (round 3 pack imports), `kit_common.py`, `paint_atlas.py`, `trim_layout.json`. Pack credit: Quaternius, CC0 (`art/hardlight/kit/packs/quaternius-downtown/`). Rebuild steps in `art/hardlight/kit/foundry/README.md`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-20 | Blender 5.3 bpy (headless) + numpy/PIL atlas | `art/drafts/ASSET-081/meshes/f/kit-f-*-lod{0,1}.glb` (34 files), `art/hardlight/kit/foundry/foundry-kit-f-trim.jpg`, preview `art/hardlight/kit/foundry/preview/kit-f-sheet.png` | 0 CU | 19 pieces, all inside the plan's budgets (wall bay 80/16, pier 120/24, roof 40/12, clutter 150); measured counts in `art/hardlight/kit/foundry/pieces.json`. Self-check in the README: sawtooth, furnace band, base doors and cornice read; blank bays and the LOD1 panels still read as flat boxes. |
| r2 | 2026-11-20 | Blender 5.3 bpy (headless) + numpy/PIL atlas | same 34 GLB names (28 rebuilt; clutter and cornice bytes unchanged), atlas, preview sheet | 0 CU | Round 2 on the look reviews (`feedback/synthetic/tech-artist/2026-11-20-foundry-kit-slice-2-look.md`, `feedback/synthetic/2026-11-20-foundry-kit-slice-2-review.md`): no floor belt or sill rail on middle bays, no lintel, plain-step pilasters, base service rail gone, pier shafts and buttress mass with trim at the base top and cap; atlas gains a clean `panel` strip and a `streak` strip, the `mass` strip shrinks to the base only; no painted vertical seams. Middle bays lose 8 to 22 tris. Preview: a tall plain shed. Needs in-game captures at 22, 60 and 140 m. |
| r3 | 2026-11-20 | Blender 5.3 bpy (headless) + numpy/PIL atlas; Quaternius Downtown City MegaKit (Quaternius, CC0) | new: `art/drafts/ASSET-081/meshes/f/pack/kit-f-{wall-ac,pipe-stack,canopy-post,drain,manhole}-lod0.glb`, `kit-f-door-metal-side-lod{0,1}.glb`, `art/drafts/ASSET-081/meshes/f/kit-f-bay-window-deep-lod{0,1}.glb`; rebuilt (new UVs, same tris): base bays, piers, `bay-plated`, `canopy`, `roof-ac-cluster`, sawtooth; atlas, preview sheet | 0 CU | kr0's desk answers. Six pack clutter pieces, all pending ids: `wall-ac` 28, `pipe-stack` 36, `canopy-post` 35, `door-metal-side` 80/16 (a base bay: the pack frame and leaf are 425 tris with sub-0.15 m mouldings, so the frame is rebuilt chunky from the pack's layout), `drain` 2, `manhole` 14. Rust roofs as texture: the `roof` strip grows to 256 px (corrugation, sheet values, laps, patches, streaks, patched hole), the sawtooth slope moves to the trim role (a hall's Rust); `plinth` shrinks to 128 px, `plated` moves; the four strips the code reads keep their rows. `bay-window-deep` (pending id): 0.4 m deep reveal for lit windows at mech height. Lit windows per instance confirmed in `KitMeshes` (glass role on window pieces). Self-check: roof reads as patched rust sheet from the high view; AC, drain and manhole are real size, so they are scale cues at street level and vanish past 40 m; the side door is small on an 8 m base by design (2.2 m leaf). Needs in-game captures. |
| r4 | 2026-11-20 | Blender 5.3 bpy (headless) + numpy/PIL atlas | rebuilt: `art/drafts/ASSET-081/meshes/f/kit-f-bay-plated-lod{0,1}.glb` (and the Unity copies); atlas (`roof` and `plated` strips repainted, same rows); `trim_layout.json`, `pieces.json`, preview sheet | 0 CU | Tech-artist slice 2b look review, changes 1, 2 (roof half only) and 6. Roof strip as corrugated rust sheet metal: r3's 1 m sheets with staggered laps made a brick bond on the 2 m deck repeat, so it read as clay tile from 90 m; r4 runs every feature down the slope (0.5 m ribs with trough lines, full-length oxidised sheets, one straight lap with a rivet row, streaks and patches down the slope). `bay-plated` rebuilt as two whole-bay mass sheets with a lap seam and one trim batten, 20 / 6 tris (was 40 / 6), no stickers. Proposed kit glow amber `#ffa940` (working). Wall colour roles unchanged (warm walls are kr0's call). Self-check: tiled at deck scale and shrunk to 90 m, the roof reads as ribbed sheet, not tile; the plated bay reads as cladding in the preview. Needs in-game captures at 22 and 90 m. |

## kr0's marks

None yet.
