# Industrial Zone pack (Big Medium Small), kr0's purchase 2026-12-01

Raw pack: `~/Downloads/industrial-zone/` (never in git). Here: the Blender scripts and the census tables only (names, sizes, triangle counts; no geometry, no textures, no renders).
The listing marks the pack no AI use: never send a pack model or render to Scenario, Gemini, Trellis or any image or 3D model. The license forbids redistributing the models; only decimated game meshes may be committed, under `unity/Assets/Hardlight/Art/Meshes/iz/`.
Plan: `design/plans/2026-12-01-foundry-overhaul.md` (section 2.1 has the findings).

    blender --background --disable-autoexec <file.blend> --python blender/iz_census.py -- census/<name>.json [stills dir]
    blender --background --disable-autoexec <file.blend> --python blender/iz_sheet.py -- <out dir> "<collection>" [min size m]
