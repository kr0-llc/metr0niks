---
id: ASSET-114
name: Undercity edge kit (State shutter gate, checkpoint gantry 24 and 32 m, jersey barrier, mesh fence, podium parapet and corner, rubble plug, podium freight door)
category: level
status: canon
owner: art-director
lore_ids: [place.the-city, faction.government]
target: mesh
size: "10 pieces, LOD0 / LOD1 each (20 GLBs): shutter bay 58 / 10, jamb 56 / 12, gantry 24 m 248 / 48, gantry 32 m 296 / 48, barrier 26 / 10, fence 52 / 8, parapet 62 / 22, parapet corner 98 / 38, rubble 255 / 67, podium door 80 / 32"
format: glb
tool: hand
model: "Blender 5.3 bpy script (art/hardlight/kit/undercity/blender/build_edge.py) on the ASSET-081 roles and F trim atlas; no generation"
credit_budget: 0
reference_images: [art/levels/foundry-belt/canon/kit-landmarks-sheet-v1.png, art/levels/megacity/canon/undercity-fight-street-v1.jpg]
reference_approved_by: kr0
canon: [art/levels/megacity/canon/undercity-edge-kit-sheet-v1.png]
canon_tags:
  - "art/levels/megacity/canon/undercity-edge-kit-sheet-v1.png | undercity edge kit sheet state shutter gate checkpoint gantry jersey barrier mesh fence podium parapet rubble plug freight door lod0 lod1"
tags: [undercity, edge, kit, state, checkpoint, gantry, shutter, barrier, fence, parapet, rubble, podium-door, blender, mesh, hardlight]
updated: 2026-12-01
---

## Why

Task M2 of `design/plans/2026-12-01-undercity-visual-plan.md` (wave 2 edge, wave 4 table): kr0 approved the recommended edge concept on 2026-12-01 (16:26Z). West: a megablock wall with shut State shutters at the 4 street mouths. North and south: State checkpoint gantries with barriers and fences, the avenue deck and x440 running on as a viaduct. East: a parapet along the podium rim over a canyon drop, State gates or freight lifts where the E-W streets (20 to 30 m wide) meet the 20 m podium wall at x 515. Every street that meets the edge ends in a visible reason to stop. kr0's rules: new models are built in Blender, no Scenario credits, nothing is canon until kr0 marks it on the Review Desk.

## Look

Ink and cel, chunky forms that read at the gameplay camera (mech 6.5 m, chase camera). State pieces: red, white, gunmetal, grey and sodium, as roles, never baked colour:

- `mass` = State grey and off-white concrete and steel; `trim` = State red, only on State marks (bands, plates, boom stripes, hazard stripes); `glass` = gunmetal (frames, rails, lamp housings, fence mesh); `glow` = sodium (lamp heads, signal strips, booth beacon). No pink, no cyan, no text.
- F atlas strips only, no new strip: roller (shutter curtain, freight leaves), panel, plated, plinth, trim, glazing (fence mesh), glow. Hard normals, no material.

## Pieces

Frame (free-standing, as the cranes): metres, +X across the opening or along the piece, +Y up, +Z out toward the street (west edge, gantries) or the drop (parapet); origin at the footprint centre on y = 0 (the parapet corner: the corner post centre).

| Id (pending) | Box (m) | tri0 / tri1 | Budget | Use in the map |
| --- | --- | --- | --- | --- |
| `uc_edge_shutter_bay` | 4 x 14 x 1.6 | 58 / 10 | 80 / 16 | West edge: 4 to 7 bays plus a jamb at each end close a 20 to 30 m street mouth (4 + 2 jambs = 20 m, 7 + 2 = 32 m). Curtain 0.6..12 on the roller strip, roller box 12..13.6, coping to 14, red band y 6..7.4 |
| `uc_edge_shutter_jamb` | 2.4 x 14 x 2 | 56 / 12 | 120 / 24 (pier) | West edge: the frame piece at each end of a bay run, State plate y 8..10, hazard foot band. May be buried in the megablock wall |
| `uc_edge_gantry_24` | 24.6 x 15 x 6.4 (z -2.3..4.1) | 248 / 48 | 420 / 110 | North and south mouths: legs 3 x 4 m, 12 m clear height, 18 m clear span, beam y 12..15 with haunches, 4 sodium heads, closed boom barrier at z +3.2 (red and white), 3 x 3 m guard booth inside the right leg (lane 15 m) |
| `uc_edge_gantry_32` | 32.6 x 15 x 6.4 | 296 / 48 | 480 / 130 | As the 24 m, 26 m clear span, 6 sodium heads |
| `uc_edge_barrier` | 4 x 2 x 1.6 | 26 / 10 | 80 / 16 | Jersey barrier (the 0.8 m real size scaled to a mech's cover), red top band both faces; rows across lanes, alley mouths |
| `uc_edge_fence` | 4 x 6 x 0.8 | 52 / 8 | 80 / 16 | The five short alleys, flanks of a gantry; half posts at each end so two panels share one post; double-sided dark mesh on the glazing strip |
| `uc_edge_parapet` | 8 x 2.9 x 1.3 | 62 / 22 | 120 / 24 (pier) | East edge: podium rim at x 768, drop on +z; body 1.4 m, coping 1.7 m, handrail to 2.9 m, red band on the +z face |
| `uc_edge_parapet_corner` | 4.65 x 2.9 x 4.65 | 98 / 38 | 120 / 40 | East edge: a 90 degree outside corner, arms 4 m toward -x and -z from the corner post; straights join at x -8 and (on the z arm, turned 90 degrees) z -8 |
| `uc_edge_rubble` | 16 x 6 x 8 | 255 / 67 | 320 / 72 | West edge: a blocked street mouth in place of a shutter row. Sloped mound, seven slabs, three chunks, six rebar spikes, leaning State plate on +z. 16 m wide: a wider mouth takes two plugs or a fence at each side |
| `uc_edge_podium_door` | 20 x 16 x 2.15 | 80 / 32 | 220 / 48 | East edge: where an E-W street meets the podium wall at x 515. 20 m frame (piers 2 m, header 14..16), closed 16 x 14 m freight leaf in two halves behind a 0.8 m reveal, red band, hazard feet, sodium signal strip |

Budgets: shutter bay, barrier and fence use the `kit_common` bay defaults (80 / 16) and the jamb and parapets its pier default (120 / 24); the corner's LOD1 (38) and the gantries, rubble and podium door are over the defaults because they are 15 to 32 m structures, not wall bays; the brief set no number for them, kr0 accepted these budgets on 2026-12-01 (22:18Z, "go with your suggestions").

## For the integrator

Copy the GLBs from `art/drafts/ASSET-114/meshes/edge/` once kr0 marks them. The measured table is `art/hardlight/kit/undercity/blender/edge-pieces.json` (bounds, triangles, recipe, use). glTFast mirrors one axis converting to Unity (see the ASSET-081 README); check one piece against its bounds first. Preview: `art/drafts/ASSET-114/r1/edge-sheet.png` (every piece LOD0 and LOD1, then a gantry over a 24 m mouth by day and night, a shutter row beside a rubble plug, the podium door with a parapet run). Rebuild: `blender -b -P art/hardlight/kit/undercity/blender/build_edge.py`, then `preview_edge.py -- --out DIR` and `--compose DIR`.

## Prompt

None: scripted geometry. Build and preview:

```
blender -b -P art/hardlight/kit/undercity/blender/build_edge.py
blender -b -P art/hardlight/kit/undercity/blender/preview_edge.py -- --out <scratch>
python3 art/hardlight/kit/undercity/blender/preview_edge.py --compose <scratch>
```

The build exits 1 on a vertex outside its box, a GLB without COLOR_0, TEXCOORD_0 or NORMAL, a GLB triangle count that differs from the built one, or a count over budget. Deterministic: no random.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-12-01 | Blender 5.3 script | 10 pieces x 2 LODs: `art/drafts/ASSET-114/meshes/edge/<id>-lod<n>.glb`; sheet `art/drafts/ASSET-114/r1/edge-sheet.png` | 0 | Built, all inside budget; sheet checked by eye (back faces closed, fence mesh coplanar fix) |

## Open

- Pending ids need a yes before the Undercity edge file takes them. Budgets over the kit defaults (gantries, rubble, podium door, corner LOD1) were accepted by kr0 on 2026-12-01 (22:18Z).
- The tunnel mouth and the deck continuation span of plan row M2 are not built here (the brief named six pieces).
- Preview figures show a 6.5 m mech and an 8 m mech block; kit scale is whichever kr0 keeps.

## kr0's marks

- 2026-12-01 (Review Desk, sub-20261201205654-355, art-asset-114): keep, no note, no images starred. The edge kit is canon: the preview sheet moved to `art/levels/megacity/canon/undercity-edge-kit-sheet-v1.png`; the GLB pieces stay in `art/drafts/ASSET-114/meshes/edge/` (source of the Unity copies) and the Blender scripts under `art/hardlight/kit/undercity/blender/`.
