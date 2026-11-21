---
id: ASSET-081
name: Foundry Belt city kit, set f (Blender-scripted wall, trim, roof and clutter pieces and the trim atlas)
category: level
status: canon
owner: art-director
lore_ids: [place.the-city, faction.government]
target: mesh
size: "19 pieces (15 with LOD0 and LOD1, 4 clutter pieces LOD0 only), 2 to 100 tris each; one 2048 trim atlas"
format: glb
tool: hand
model: "Blender 5.3 bpy script (art/hardlight/kit/foundry/blender/), atlas painted with numpy and PIL"
credit_budget: 0
reference_images: [art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg, art/levels/foundry-belt/canon/kit-concept-a-jsr-street-v1.jpg, art/levels/foundry-belt/canon/kit-concept-b-overwatch-street-v1.jpg]
reference_approved_by: kr0
canon: [art/levels/foundry-belt/canon/kit-f-overview-sheet-v1.png, art/levels/foundry-belt/canon/kit-f-overview-elevations-v1.png, art/levels/foundry-belt/canon/kit-f-examples-contact-v1.jpg]
tags: [foundry, city, kit, modular, blender, mesh, atlas, trim, sawtooth, hardlight, overview, example-buildings]
canon_tags:
  - "art/levels/foundry-belt/canon/kit-f-overview-sheet-v1.png | foundry belt kit set f piece overview sheet 4 m grid ids sizes triangles"
  - "art/levels/foundry-belt/canon/kit-f-overview-elevations-v1.png | foundry belt kit set f piece front elevations"
  - "art/levels/foundry-belt/canon/kit-f-examples-contact-v1.jpg | foundry belt kit set f example buildings hall shed smelter scale house street tenement workshop pieces used"
updated: 2026-11-21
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
- **No words** anywhere; signage stays with the sign sheet (ASSET-029) and `content/text/`.

## Prompt

No image model. The scripts are the prompt: `art/hardlight/kit/foundry/blender/build_kit.py` (one function per piece id), `kit_common.py`, `paint_atlas.py`, `trim_layout.json`. Rebuild steps in `art/hardlight/kit/foundry/README.md`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-20 | Blender 5.3 bpy (headless) + numpy/PIL atlas | `art/drafts/ASSET-081/meshes/f/kit-f-*-lod{0,1}.glb` (34 files), `art/hardlight/kit/foundry/foundry-kit-f-trim.jpg`, preview `art/hardlight/kit/foundry/preview/kit-f-sheet.png` | 0 CU | 19 pieces, all inside the plan's budgets (wall bay 80/16, pier 120/24, roof 40/12, clutter 150); measured counts in `art/hardlight/kit/foundry/pieces.json`. Self-check in the README: sawtooth, furnace band, base doors and cornice read; blank bays and the LOD1 panels still read as flat boxes. |
| r2 | 2026-11-20 | Blender 5.3 bpy (headless) + numpy/PIL atlas | same 34 GLB names (28 rebuilt; clutter and cornice bytes unchanged), atlas, preview sheet | 0 CU | Round 2 on the look reviews (`feedback/synthetic/tech-artist/2026-11-20-foundry-kit-slice-2-look.md`, `feedback/synthetic/2026-11-20-foundry-kit-slice-2-review.md`): no floor belt or sill rail on middle bays, no lintel, plain-step pilasters, base service rail gone, pier shafts and buttress mass with trim at the base top and cap; atlas gains a clean `panel` strip and a `streak` strip, the `mass` strip shrinks to the base only; no painted vertical seams. Middle bays lose 8 to 22 tris. Preview: a tall plain shed. Needs in-game captures at 22, 60 and 140 m. |
| r3-overview | 2026-11-20 | Blender 5.3 bpy (headless), Cycles CPU + Freestyle; PIL compose (`art/hardlight/kit/foundry/render_overview.py`) | new: `art/drafts/ASSET-081/r3-overview-sheet.png`, `r3-overview-elevations.png`, `r3-example-{hall,shed,smelter,scalehouse,street,tenement,workshop}-{day,night}.jpg`, `r3-examples-contact.jpg` (converted from the Blender PNGs to keep the repo small) | 0 CU | Overview round for kr0's fix note (below); no mesh or atlas changed. Every set f piece on a 4 m grid in rows by role (base, middle, top, roof, trim, props), labelled with id, size and LOD0/LOD1 triangles from `pieces.json`, in 3/4 and front elevation, plain daylight. Example buildings assembled only from the kit GLBs on section 13 recipes, day and night (amber windows, sodium street light), each in a 3/4 street view and from above: foundry hall, flank shed, smelter with `smelter-stack`, scale house with `state-booth`, a street of two halls with the north-south `conveyor-bridge`, and a tenement and a workshop block from the housing set (ASSET-086). Colours: hall walls `#94775f`, trim `#5e4536` (kr0's pick), roofs Rust on the atlas roof strip, glow amber `#ffb82a` (working). Not kit pieces, labelled as such: the voxel mass box, code-built set f roof decks, the 069 street mast and barricade, a 1.8 m figure. Assembly findings: (1) corner piers do not wrap the corner: two flat pier strips meet in a 0.5 m notch from plinth to cap and the two caps read as two blocks; (2) the cornice covers bays only, so it breaks at every corner pier; (3) `pier-buttress` every 2 bays cuts the furnace band, which section 13 wants as one strip; (4) the sawtooth slope is the trim role, so with the `#5e4536` trim a roof draws dark brown, not Rust: the sheets colour it Rust, the game needs the same mapping; (5) the smelter stack (section 12 position) straddles three east bays, so two 2 m slivers of bare mass show beside it: section 13 has no rule for bays behind a landmark; (6) the bridge's ends (y 20-24) run into the top band and cornice: the sheets drop one top-band bay and its cornice on each hall, section 13 needs that rule; (7) on the 4 m scale house the 16 m corner piers squash to 4 m, so the 8 m belt lands at 1.9 m; (8) missing pieces show: no `roof-flue-stack` on the halls, no `roof-shack`, `roof-tank`, `balcony-cage`, `sign-arm` or `cable-bundle` on the tenement, no `flat-roof-plant` on the workshop. No z-fighting or floating pieces seen. |

## kr0's marks

- 2026-11-20 (Review Desk, ASSET-081 set f): fix. "Its hard to judge piece by piece id want to see a diagram of the pieces and example buildings etc using the pieces. So far I can't judge these". Answered by the r3-overview run (piece sheet, elevations, seven example buildings day and night, contact sheet).
- 2026-11-21 (Review Desk, ASSET-081 set f): keep. "This is good for now. I'll reassess the district and give more feedback." No images starred; the overview sheet, front elevations and examples contact sheet moved to canon as the kit's reference. The GLB pieces and atlas stay in `unity/Assets/Hardlight/Art/Meshes/FoundryKit/`; the day and night example renders stay in `art/drafts/ASSET-081/` as drafts.
