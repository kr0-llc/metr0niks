---
name: metr0niks-blender
description: How the Metr0niks crew builds Foundry kit pieces in headless Blender 5.3 - the kit pipeline, the frame, role and UV contract, the trim atlases, budgets, deterministic builds, GLB checks and preview sheets. Load before any Blender work under art/hardlight/kit/.
---

# Metr0niks Blender

Blender 5.3 at `/snap/bin/blender`, always headless (`blender -b -P script.py -- args`). The full contract and history live in `art/hardlight/kit/foundry/README.md`; this is the short version every Blender agent follows.

## 1. Where things go

| What | Where |
| --- | --- |
| Shared helpers (read-only unless your brief says otherwise) | `art/hardlight/kit/foundry/blender/kit_common.py` (grid, budgets, the `Piece` builder: faces, bevelled extrusions, frames, pipes; strip UVs; role colours; custom normals; glTF export; GLB read-back) |
| Your package's scripts | `art/hardlight/kit/foundry/blender/<pkg>/` (your own folder; import `kit_common` by adding its folder to `sys.path`) |
| Your measured piece table | `art/hardlight/kit/foundry/blender/<pkg>/<pkg>-pieces.json` (never the shared `pieces.json`) |
| Your GLBs | `art/drafts/ASSET-NNN/meshes/<pkg>/<id>-lod<n>.glb` (drafts until kr0 keeps them on the Review Desk) |
| Your preview sheet | `art/drafts/ASSET-NNN/r1/<pkg>-sheet.png` |
| Your spec | `art/specs/ASSET-NNN-<slug>.md` (status `review`, never canon) |
| Unity | Not yours. Never write under `unity/`; the integrator copies GLBs into `unity/Assets/Hardlight/Art/Meshes/FoundryKit/` later |

## 2. The contract (do not break it)

- **Units and frame:** metres. glTF frame: +X along the face, +Y up, +Z out of the wall; origin at the lower-left corner on the wall plane; no vertex at z < 0. Ground and roof pieces: +X along, +Z across, +Y up, on y = 0 (ground decals sit 0.02 m over y = 0). Free-standing structures (pipes, gantries, cranes): origin at the footprint's centre on y = 0, +Z forward.
- **Grid:** the 8 m chunk and 1 m voxel cell. Sizes snap to whole metres; bay rhythm is 4 m.
- **Roles in `COLOR_0`** (linear float RGBA), one role per face: mass (1,0,0), trim (0,1,0), glow (0,0,1), glass and dark recess (0,0,0). The game colours roles per district palette (Slate mass, Rust trim, glow amber or crew neon); never bake final colour into the mesh.
- **UVs (`TEXCOORD_0`)** on horizontal strips of the 2048 atlas at 128 px per metre, U tiles, V inset 4 px inside the strip. Strip rows are in `blender/trim_layout.json` (F atlas: mass, panel, streak, glazing, glow, roller, trim, plinth, plated, roof, pipe, door). The F atlas has **no free rows**: only the package that owns a new atlas paints one, everyone else maps onto existing strips.
- **Normals:** hard everywhere (faces own their vertices) except pipe barrels and collars, which are smooth.
- **No materials exported** (`export_materials NONE`); the game assigns `HlInkLit`.
- **LODs:** LOD0 full, LOD1 a silhouette-only version for the far ring; clutter under 1.2 m has no LOD1.
- **Budgets:** stay inside your brief's triangle budget per LOD; `kit_common` budgets are the default.

## 3. The look (ink and cel, grimy cartoon dystopia)

Read `art/bible.md` and `art/CANON.md` first. Chunky shapes that read at the gameplay camera (8 m mech, chase camera 19 m back at 12 degrees down, FOV 60): fewer, bigger forms; bevels and steps that throw ink lines; no detail smaller than about 0.15 m unless it is a decal on the atlas. Scale cues on big pieces: stairs, railings, ladders, doors, 1.8 m pilot height. Red is the State's colour: use it only on State marks. Reference images are for kinds of structure and scale, never copy a model or texture (`art/hardlight/kit/foundry/refs-industrial/README.md`).

## 4. Build, check, preview

```
blender -b -P art/hardlight/kit/foundry/blender/<pkg>/build_<pkg>.py -- --out art/drafts/ASSET-NNN/meshes/<pkg>
blender -b -P art/hardlight/kit/foundry/blender/<pkg>/preview_<pkg>.py -- --out <scratch dir>
```

- **Deterministic:** no unseeded random; the same command makes the same bytes.
- **Fail the build (exit 1)** when a piece leaves its box, a GLB lacks `COLOR_0`, `TEXCOORD_0` or `NORMAL`, the GLB's triangle count differs from the built one, or a count is over budget (use `kit_common`'s GLB read-back).
- **Preview sheet:** Cycles CPU, the unlit role shader and Freestyle ink as in `blender/preview.py`; every piece LOD0 and LOD1 with its id, size and triangles, plus one assembled scene with an 8 m mech block and a 1.8 m pilot for scale, at the gameplay camera and a 3/4 view. Compose to one PNG.
- Keep runs short: render at 960 px, 32 samples, unless the brief asks for more.

## 5. Hand-back

Report: piece ids, sizes, triangles per LOD, the files written, the preview path, anything that needs a new atlas strip or a Unity-side change, and what you could not do. Do not commit unless your brief says so; never push.
