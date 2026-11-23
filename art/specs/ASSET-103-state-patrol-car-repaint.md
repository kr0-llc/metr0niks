---
id: ASSET-103
name: "State patrol car: near-future silhouette and repaint (parked street car)"
category: environment
status: retired
owner: art-director
lore_ids: [faction.government, place.the-city]
target: concept
size: 2048x1024
format: webp
tool: scenario
model: "Gemini 3.1 Flash Image on Scenario (concept), then Trellis 2 image-to-3D (mesh, a later run)"
credit_budget: 60
reference_images: [art/levels/megacity/canon/street-kit-grime-vehicles-v1.jpg, art/levels/megacity/canon/uplink-breakables-v1.jpg]
canon: []
tags: [ink, environment, street, patrol-car, vehicle, state, government, red, repaint, near-future, hardlight, district]
canon_tags: []
updated: 2026-11-22
---

**Retired 2026-11-23** (Review Desk, kr0): "remove the car for now. we will draw again some other time." Prompt moved to `art/prompts/_retired/`; the patrol car mesh is not mounted in the game for now.

## Why

Web playtest report a806c888 (2026-11-23, build 2026-11-22.d139e8a5, `feedback/human/web/20261123020311-a806c888/`): the parked State car in the district has "missing colors" and "looks weird and anachronistic". The shot shows a near-white, boxy 1950s-style sedan with wheel pods, no red lamps or stripe visible. Commit 83fcbd35 tinted it steel-violet in view code only; the baked texture and silhouette still fail the State read. This spec is the real fix: a new ink concept of the car, then a repaint or rebuild of `street-patrol-car.glb` (ASSET-069, canon, kr0 keep 2026-11-18). Not a redraw of the kept grime sheet's design language; a correction of it.

## Look

- Silhouette: low, wide, one-piece armoured hull, near-future. A wedge or bullet nose, a flat roof deck with a low lightbar spine, closed wheel arches or skirted hover pods; no separate fenders, no running boards, no chrome bumpers, no tail fins. Reads from a 45 degree top view at game zoom (the camera is high, so the roof and bonnet carry the colour).
- Length about 5 m, width 2.2 m, height 1.5 m (a door is 2 m, an 8 m mech stands over it). Pivot base centre, front +Z, as the kit.
- Colour blocks (art/style/hardlight-ink.md, State palette): dark gunmetal body `#3b4048`, a broad government red `#e0283c` roof stripe or bonnet band, white or cream door panel, slate grey underbody, hazard yellow and black chevrons on the bumper only. Lamps: red `#e0283c` lightbar and tail bar; warm white headlamps. No cyan, no pink (crew colours), no sodium orange except dim street glow.
- Ink: thick black brush outline, flat washes, light hatching on the flanks, grime streaks low on the sides. Cream-paper white must not dominate: the old texture is near-white and blows out under the game's walker look.
- Issued and identical: symmetric, a plain State sigil plate on the doors in a simple shape (no readable text; image text is never canon). A cracked or patched panel is allowed, but no crew tags.
- Parked-car use: it is an ordinary district prop, not a breakable ambush; it has dead lamps (dark red) in the district and lit lamps only if used in a patrol scene.

## Views needed

One concept sheet on cream paper, 2048x1024: three-quarter front (hero), three-quarter rear, side, and a top view (the one the game camera sees). One small row of colour swatches is optional. An 8 m mech silhouette for scale in a corner. Then, for the mesh step, the hero view cropped to 1024 px.

## Same texture for the civilian cars?

No. The State car is gunmetal, red and white; a texture shared with civilian cars would put State red on civilian vehicles, against the bible's "colour says whose street it is". Civilian parked cars (when they exist; none is on canon yet) share the hull mesh but get their own palette texture: faded, mismatched paint, no lightbar, no red, patched panels. That is a texture swap on one mesh, a cheap second asset, proposed here as a follow-up spec, not made now. The Megacorp ambulance stays on its own mesh.

## Prompt

`art/prompts/_retired/ASSET-103-r1.txt`. Canon reference image first: `art/levels/megacity/canon/street-kit-grime-vehicles-v1.jpg` (the kept patrol vehicle), used only for the ink line and the grime, with the prompt asking for a different, lower near-future hull.

## Hand-off after kr0 marks a concept keep

1. Mesh: Trellis 2 image-to-3D from the kept hero crop (`model_trellis-2`, 45 CU, 1024, texture 2048), then `art/hardlight/meshes/street-kit/fit/decimate.py` and the `m3/fix.py` steps (8k triangle budget for vehicles, pivot, yaw, metres), as in `art/hardlight/meshes/street-kit/README.md`. Needs a Blender or trimesh pass to check the footprint (5 x 2.2 x 1.5 m) and the lamp materials.
2. Texture only (cheaper, if kr0 keeps the current hull): repaint the baked atlas of `street-patrol-car.glb` with the sheet's colour blocks, with a Blender step (bake the hull UVs, paint gunmetal, red stripe, lamp islands). Silhouette would stay anachronistic, so this is the fallback, not the pick.
3. Unity (implementer, not the art director): swap the mesh, then drop the `TripoKit.StateCar` look and `StateCarTint` in `DistrictView.PlazaKit.cs` so the baked colours show as painted.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| (none) | 2026-11-22 | none available | | 0 | spec only: `GEMINI_API_KEY` is not set here, the Gemini MCP is not connected and the Scenario MCP needs sign-in; no drafts made |

## kr0's marks

None yet.
