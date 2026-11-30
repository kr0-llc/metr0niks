# FLAT vs Flat Kit toon: Undercity, 2026-11-30

These captures answer kr0's ask from 2026-11-30: "show me the effect of the Flat Kit toon shader from my Unity assets". FLAT is still the production look. Nothing here changes a default, and no Flat Kit file is committed (`unity/Assets/FlatKit/` is gitignored).

- **Build:** branch `d1-uclook`, Unity 6000.6.5f1, batchmode with graphics (Vulkan, DISPLAY :1), `-noaudio -hlnosave`. The harness is `Tests/PlayMode/UndercityToonCapture.cs` (Explicit, `UCTOON_OUT`, `UCTOON_NIGHT=1`, `UCTOON_ACTORS=1`).
- **Package:** the Dustyroom "Flat Kit Toon Shading and Water" package was imported by batchmode `-importPackage` into this worktree, then its `[Render Pipeline] Universal (URP)` sub-package. The import changed no file in `ProjectSettings/` or `Assets/Settings/`.
- **Frames:** each sheet is FLAT on the left and Flat Kit on the right. Both come from the same play session, the same camera (the chase pose: 21 m back, 17 m up, FOV 52, looking east at the chest) and the same look state (the District 1 switches at their defaults).
- **Day and night:** the four day sheets use `look night off`. The five night sheets use `look night on` with rain off.
- **Draws:** `draws.txt` gives draws and triangles per frame. They are read one frame late, so the first frame's 28 is a warm-up and not a real count.

## What was swapped

- **The scope:** every `Renderer` in the scene, actors included (mechs and enemies; `UCTOON_ACTORS=1`). In total 3414 renderers took a new material.
- **Which materials:** each opaque material (`renderQueue < 2450`) on `Hardlight/InkLit`, URP Lit or URP Simple Lit got a **new** `FlatKit/Stylized Surface` material, one per source material. Assets were never edited, and the copies died with play mode.
- **What was kept:** emissive materials (`_EMISSION`, or `_EmissionFromVertex 1`), transparent ones, neon, halos, Netsight, zone fields, particles and UI keep their own shaders. The night lights and the ink outline passes stay.
- **The recipe:** SailOut's toon recipe (`SailOut/Editor/SoMaterials.cs`, `Toon`):
  - one cel band (`_CELPRIMARYMODE_SINGLE`);
  - `_ColorDim` = the base colour times 0.4, pushed 45 % toward night violet (#170f2e);
  - `_SelfShadingSize 0.5`, `_ShadowEdgeSize 0.05`, `_Flatness 0.6`;
  - `_BaseMap` and `_BaseColor` carried over.

## Vertex colour

The kit buildings and every `HlDressing` and Undercity mesh carry their colour per vertex (`_UseVertexColor 1`). Flat Kit's Stylized Surface has a vertex-colour switch, `[Toggle(DR_VERTEX_COLORS_ON)] _VertexColorsEnabled`. The harness turns it on for every source material that used vertex colour: 63 materials. The mean-colour fallback was not needed.

The dressing stores its vertex colours already in linear space, which HlInkLit reads raw. Flat Kit also reads them raw, so the hues match. Their brightness then goes through Flat Kit's own lighting instead.

## What it shows (honest read)

- **Shadows:** Flat Kit draws no received shadow at this setting. The mech's and the buildings' cast shadows are gone (`market-lane-day`, `state-plaza-day`), and the street reads flatter and greyer-violet.
- **Kit windows:** the lit kit windows go out. The panes are made in `HlInkLit` (`InkKitWindows`), so a Flat Kit wall has no panes (`night-street-night`, `drop-point-night`).
- **See-through:** the see-through stipple is gone. Flat Kit has no `HlClipColour`, so a building between the lens and the mech stays solid. In `drop-point-night` the corner block that FLAT cuts away is drawn whole.
- **Night grade:** there is no FLAT coloured shadow and no Undercity night grade (`_HlFlat`, `_HlFlatShadow`). At night the street goes slate-blue instead of FLAT's warm sodium night.
- **Textured props blow out:** the derelict truck goes white at night (`night-street-night`). Its material carries a texture that Flat Kit lights with no night tint.
- **Actors:** the mechs change little. Their pink and cyan read the same, with slightly harder shading. The outline pass is unchanged.
- **What it does better:** the white podium paint and the kerb lines read crisper by day. Flat Kit's single band gives a clean light and dark split on the kit's walls.

To make Flat Kit the look, the project would need a port of `InkKitWindows`, the see-through clip, the FLAT night grade and the shadow receive. That is a shader fork, not a material swap. It is not recommended as it stands. FLAT stays.

## Caveats

- These are batch captures on kr0-linux. GPU cost is not measured.
- Flat Kit's own outline, specular, rim and gradient options were left at their defaults (off). A tuned Flat Kit material could look better than this first-pass recipe.
- The insertion (drop point) moves with the campaign seed: (313, 1, 418) in this run.
