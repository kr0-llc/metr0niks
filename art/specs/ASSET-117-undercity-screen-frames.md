---
id: ASSET-117
name: Undercity ad-screen frames (wall screen on bracket, rooftop board on truss, mast screen with footing, corner wrap), 10 pieces
category: level
status: review
owner: art-director
lore_ids: [place.the-city, faction.government, faction.megacorps]
target: mesh
size: "10 pieces, LOD0 / LOD1 each (20 GLBs): wall v 110 / 20, wall w 110 / 20, wall u 130 / 24, wall s 110 / 20, roof w 220 / 40, roof u 240 / 40, mast v 170 / 32, mast s 150 / 28, corner v 240 / 48, corner w 240 / 48 (budgets; measured counts go in the Runs row)"
format: glb
tool: hand
model: "Blender 5.3 bpy script (art/hardlight/kit/undercity/blender/build_screens.py, beside build_edge.py) on the ASSET-081 roles and F trim atlas; no generation, zero credits"
credit_budget: 0
reference_images: [art/levels/megacity/canon/undercity-edge-kit-sheet-v1.png, art/levels/megacity/canon/undercity-fight-street-v1.jpg]
reference_approved_by: kr0
canon: []
canon_tags: []
tags: [undercity, ads, screens, billboard, frame, wall-screen, rooftop-board, mast, corner-wrap, truss, bracket, blender, mesh, hardlight, kit]
updated: 2026-12-05
---

> **Superseded where a Neon kit fits (2026-12-07, slices 3b-1 to 3c).** The Undercity screens now wear steel frames baked from the Neon Ads pack into the git-ignored `NeonAdKit` (vertical, wide, ultra, square, three corners, beams), one opaque vertex-coloured mesh, with the strip, picture and Krew takeover in the screen mesh (`design/prototypes/hardlight-tdd.md` section 9). These drafts stay as the plain-frame look the game falls back to when the kit is not baked and as the reference for the mast footing. Nothing here is canon; nothing new is generated from it.

## Why

kr0 approved the Undercity ads takeover on 2026-12-05 (step 4 of 4): the district's State and megacorp ads become lit screens that draw the ASSET-107 faces (`art/specs/ASSET-107-sailout-lore-ads.md`, canon 2026-11-30) through the `Hardlight/Screen` shader (`unity/Assets/Hardlight/Shaders/Holo/HlScreen.shader`). The game dresses walls, roofs and kerbs with these frames; `design/gdd.md` (Economy) makes every wall, rooftop and pole board a target. The frame mesh carries only structure plus one screen quad (uv 0..1) per face. The Neon Ads pack meshes are not shipped, copied or traced (kr0 2026-11-30: the pack's images were only looked at for format).

## Look

Ink and cel, same family as the edge kit (ASSET-114): chunky State and commerce hardware that reads at the gameplay camera (mech 8 m, chase camera 19 m back at 12 degrees down). The ad is the colour; the frame is the dull steel around it.

- Roles, never baked colour: `mass` = State grey and off-white concrete and steel (back box, truss, footing, bracket plates); `trim` = State red, only on marks (one 0.3 m inspection band along the bottom bezel edge and bolt plates, never more than about 8% of the frame faces); `glass` = gunmetal (bezel, mast pole, truss chords, and the screen quad itself, which the shader overrides); `glow` = sodium only (floodlight heads on rooftop and mast pieces, one small status strip on the bezel). No cyan and no Krew pink anywhere on the frames: those belong to the ad faces and the crew.
- Bezel 0.4 m all round, 0.6 m deep over the screen plane, so the screen reads as a lit window with an ink line at its edge. Back boxes are plain slabs with one bevel; no detail under 0.15 m, no cable bundles, no text, no logos.
- Scale cues in the geometry: a service catwalk plank (0.6 m) under the bottom bezel on rooftop boards, a ladder-rung strip on the mast pole (1.8 m pilot reads against it), bolt plates at the footing.
- F atlas strips only, no new strip: `mass`, `panel`, `plated`, `plinth` (footings), `pipe` (poles, truss chords), `trim`, `glow`. Hard normals; pole barrels may be smooth (kit rule). The screen quad is the one exception to strip UVs (below).
- Mood: cold, issued, symmetric. The same bezel serves State and megacorp ads; the faction shows on the face, not on the frame.

## Screen shapes and pieces

Panel aspect ratios are the four Neon Ads shapes and the ASSET-107 image sizes: Vertical 1:2 (768x1536), Wide 2:1 (1536x768), UltraWide 4:1 (2048x512), Square 1:1 (1024x1024). The screen size in the table is the lit quad, in game metres; box includes bezel, back box, truss and footing.

Frame (glTF, metres, kit contract): +X along the face, +Y up, +Z out of the mount.

- **Wall pieces** (wall screen, corner wrap): origin at the lower-left corner of the back box on the wall plane; no vertex at z < 0.
- **Free-standing pieces** (rooftop board, mast): origin at the footprint centre on y = 0; +Z is the face direction (toward the street); the footprint's back is at z < 0 only as far as the footprint requires.
- **Corner wrap:** origin on the building's outer vertical edge at the mount's bottom. The building occupies x <= 0, z <= 0. Wing A lies along -X with its face toward +Z; wing B lies along -Z with its face toward +X. Nothing sits in the building quadrant: no vertex with x < 0 and z < 0 together.

| Id (pending) | Box (m) W x H x D | Screen (m) | Shape | tri0 / tri1 (budget) | Build |
| --- | --- | --- | --- | --- | --- |
| `uc_scr_wall_v` | 4.8 x 8.8 x 1.4 | 4 x 8 | Vertical 1:2 | 110 / 20 | Slab back box, bezel, two bracket arms at the top and two at the bottom, bolt plates |
| `uc_scr_wall_w` | 8.8 x 4.8 x 1.4 | 8 x 4 | Wide 2:1 | 110 / 20 | As above, three brackets along the top |
| `uc_scr_wall_u` | 12.8 x 3.8 x 1.4 | 12 x 3 | UltraWide 4:1 | 130 / 24 | As above, four brackets, one status strip |
| `uc_scr_wall_s` | 5.8 x 5.8 x 1.4 | 5 x 5 | Square 1:1 | 110 / 20 | As above, two brackets top and bottom |
| `uc_scr_roof_w` | 11 x 9 x 2.5 | 10 x 5 at y 3.5..8.5 | Wide 2:1 | 220 / 40 | Two truss legs with X braces, catwalk plank, two sodium floodlight heads on a boom |
| `uc_scr_roof_u` | 17 x 8 x 2.5 | 16 x 4 at y 3.5..7.5 | UltraWide 4:1 | 240 / 40 | Three truss legs, catwalk, three floodlights |
| `uc_scr_mast_v` | 3.6 x 12.6 x 1.6 | 3 x 6 at y 6..12 | Vertical 1:2 | 170 / 32 | 1.6 x 1.6 x 0.6 plinth footing with four bolt plates, 0.5 m pole with rung strip, yoke arms to a bezel, one floodlight |
| `uc_scr_mast_s` | 4.6 x 10.6 x 1.6 | 4 x 4 at y 6..10 | Square 1:1 | 150 / 28 | As the vertical mast |
| `uc_scr_corner_v` | wing A 3.8 x 6.8 x 1.2 plus wing B 1.2 x 6.8 x 3.8 | two 3 x 6 | Vertical 1:2 (x2) | 240 / 48 | Two bezels meeting at a 0.6 m square corner post, two L-brackets at top and bottom |
| `uc_scr_corner_w` | wing A 6.8 x 3.8 x 1.2 plus wing B 1.2 x 3.8 x 6.8 | two 6 x 3 | Wide 2:1 (x2) | 240 / 48 | As above |

Budget totals: LOD0 1720, LOD1 320 triangles. Mast screens sit with the bottom bezel at 6 m so an 8 m mech does not clip them; roof boards sit 3.5 m above the roof surface so crew and drones read under them.

### The screen quad

- A separate mesh node named exactly `screen` (corner pieces: `screen_a` for wing A, `screen_b` for wing B), a single quad of 2 triangles, faces the piece's +Z (wing B: +X), flush at the bezel's inner plane, role `glass` (0,0,0).
- **UV 0..1 over the whole quad**, U along the viewer's right, V up (wing A: U along +X; wing B: U along -Z, so each wing reads left to right from outside). This is the only face in the kit that does not use atlas strips; the screen shader samples a full ad image, not the trim atlas. The build script marks it and the checks below allow it only for nodes named `screen*`.
- The quad is the exact aspect of the shape in the table (Vertical 1:2, Wide 2:1, UltraWide 4:1, Square 1:1), so an ASSET-107 image drawn on it is never stretched. Corner wraps show two separate images, never one image across the corner.
- No ad image, text or colour is baked into any mesh; the game feeds the image and glow colour to `Hardlight/Screen`. The back of every frame is plain mass.

## Anchor and pivot rules (for placement code)

| Mount | Anchor | Rule |
| --- | --- | --- |
| Wall screen | A wall plane (the face a street sees) | Piece origin = lower-left of the back box on the wall plane: x along the face (+X to the viewer's right), z = 0 on the wall, +Z out. Place so the screen centre is 8 to 14 m above the street and the bottom bezel is at least 6 m up, clear of the shopfront band. Size under 70% of that wall face: width <= 0.7 x wall width and height <= 0.7 x wall height; pick the largest of the four shapes that fits, else place none. Keep 1.5 m from any wall edge and from windows and doors; snap x to whole metres. Brackets pass into the wall, so the wall must be solid 1.4 m deep behind the plane. |
| Rooftop board | A roof edge | Origin = footprint centre on the roof surface (y = 0 = roof top). Face = the street-side edge normal, yaw snapped to the roof edge. Set the footprint front 1 m back of the parapet or edge so the catwalk never overhangs. Needs a flat roof run of at least 1.4 x the box width along the edge; width <= 0.7 x that edge's length. Roof only, never on a deck over open air. Truss legs stand on the roof surface, so the roof must be at least 2.5 m deep behind the edge. |
| Mast screen | A kerb point | Origin = footprint centre on y = 0 on the pavement, 0.8 m back of the kerb edge (footing edge 0 m from the kerb line is not allowed: mechs and vehicles clip it). +Z toward the road; yaw snapped to 90 degrees; pole centred 1.5 m or more from any wall. One mast per kerb run per 24 m at most, and not within 12 m of a junction corner wrap. |
| Corner wrap | A building's outer vertical corner at a street junction | Origin = the outer vertical edge at the mount's bottom (bottom bezel at 8 m or higher, top at most 14.8 m for the vertical, 11.8 m for the wide). Wing A on the wall whose outward normal is +Z after the piece is rotated to the corner, wing B on the perpendicular wall; rotate by multiples of 90 degrees only, so the corner post wraps the building edge. Both wings need their wall at least 1.2 m deep; each wing width <= 0.7 x its wall width. Only at corners where two streets meet. |

Placement code owns the yaw, the snap and the wall, roof and kerb queries; this spec only fixes what the mesh gives it. Hit rules, scrap credit and which ad each screen shows are GDD and Sim, not this asset.

## Budgets and size gate

- Triangles per LOD0 / LOD1 as in the table; clutter-like LOD rule: all ten pieces ship a LOD1 silhouette (box, bezel, truss or pole, no brackets, no floodlight, no catwalk), since every piece is over 1.2 m.
- **Total GLB size for all 20 files at most +0.3 MB** (300 000 bytes). Faces own their vertices, so expect about 100 bytes per triangle: roughly 0.19 MB. The build script sums the 20 file sizes and fails if the total is over 300 000 bytes.
- No Neon Ads pack mesh, texture or screenshot is a source. Frame shapes come from the plain forms above.
- Files: `art/drafts/ASSET-117/meshes/screens/<id>-lod0.glb` and `-lod1.glb`; measured table `art/hardlight/kit/undercity/blender/screens-pieces.json`; preview sheet `art/drafts/ASSET-117/r1/screens-sheet.jpg`.

## Prompt

None (no model run). The recipe is the build script and the tables above; the build and preview commands are the ones in `.claude/skills/metr0niks-blender/SKILL.md` section 4, with `build_screens.py` and `preview_screens.py`. Preview: every piece LOD0 and LOD1 with id, size and triangles; one assembled street scene (8 m mech block, 1.8 m pilot, one wall screen on a 14 m wall, one rooftop board, one mast at a kerb, one corner wrap at a junction) at the gameplay camera and a 3/4 view; each screen quad filled with a flat ASSET-107 image for scale (a preview aid, not baked into the GLBs). Render at 960 px, 32 samples.

## Self-check (before the run is handed to the Review Desk)

- [ ] Every piece stays inside its box; no vertex at z < 0 (wall pieces); corner wraps have no vertex with x < 0 and z < 0 together; footings sit on y = 0.
- [ ] Each GLB has `COLOR_0`, `TEXCOORD_0`, `NORMAL`; GLB triangle count equals the built count and is within budget; no materials exported.
- [ ] Each LOD0 has the nodes `screen` (or `screen_a` and `screen_b`), 2 triangles each, uv exactly 0..1, aspect equal to the table (1:2, 2:1, 4:1, 1:1).
- [ ] Only the `screen*` nodes use non-strip UVs; every other face maps onto an existing F strip.
- [ ] Roles: no `trim` (State red) beyond about 8% of the faces and only on a band or bolt plates; `glow` only on floodlight heads and the status strip; nothing cyan or pink (roles only, so confirm no role is used for a neon look).
- [ ] Read at game zoom: at the chase camera the screen is a clear lit window with a dark bezel and one ink line; the silhouette (truss, pole, brackets) reads at 40 m without the face.
- [ ] Scale: a 1.8 m pilot beside a mast footing reads against the rung strip; an 8 m mech clears the lowest mast bezel (6 m) and the lowest wall bezel (6 m).
- [ ] Sizes in the table: wall variants under 70% of a 20 x 24 m reference wall face (the largest, wall_u, 12.8 wide, is checked against wall width in placement); masts footed at kerb, not floating; roof legs reach y = 0.
- [ ] Total of the 20 GLBs is at most 300 000 bytes.
- [ ] Deterministic: a second build gives identical bytes. No text, logos or pack-derived shapes.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-12-05 | Blender 5.3 script (`build_screens.py`, `preview_screens.py`) | 10 pieces x 2 LODs: `art/drafts/ASSET-117/meshes/screens/<id>-lod<n>.glb` (162 304 bytes in all 20); table `art/hardlight/kit/undercity/blender/screens-pieces.json`; sheet `art/drafts/ASSET-117/r1/screens-sheet.jpg` | 0 | Built, all inside budget, second build byte-identical. Tris LOD0 / LOD1: wall_v 68 / 18, wall_w 60 / 18, wall_u 70 / 18, wall_s 68 / 18, roof_w 136 / 32, roof_u 182 / 38, mast_v 148 / 26, mast_s 148 / 26, corner_v 112 / 42, corner_w 112 / 42. Screen nodes 2 tris, uv 0..1, exact aspect (checked from the GLBs). Notes for kr0: (1) mast boxes are 3.8 and 4.8 wide, not 3.6 and 4.6 in the table, since the 0.4 m bezel on a 3 and 4 m screen needs it; (2) mast screens follow the table (screen y 6..12 / 6..10), so the bottom bezel is at 5.6, not 6; (3) LOD1 has no reveals, so its screen sits flush with the bezel front (0.6 m forward of LOD0); (4) preview faces are ASSET-107 canon State and megacorp images on the quads, not in the GLBs; (5) at the chase camera the upper part of a screen 8 to 14 m up on a wall over about 30 m away is cropped by the frame. Dropped earlier in the run: LOD1 magenta back faces (open sides), fixed before the sheet. |

## kr0's marks

None yet. Nothing here is canon until kr0 marks keep on the Review Desk.
