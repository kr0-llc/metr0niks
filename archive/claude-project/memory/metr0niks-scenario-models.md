---
name: metr0niks-scenario-models
description: Scenario model study (2026-11-02): which models fit Metr0niks needs, CU costs, review page with marks
metadata:
  type: reference
  modified: 2026-11-02T20:32:45.684Z
---

Study page (db marks, collection `marks`, doc id = model slug): https://claude.ai/artifact/C1DiUKqTCsRUVwRGL83fa9

Suggested default stack (catalog medians, CU per asset): Nano Banana 2.1 for sheets/concepts/decals (13 CU 2K, 24 CU 4K, 21:9), cheaper than Gemini 3.1 (~20 CU 2K) we used; Krea 3 (~3 CU) for cheap thumbnails; Tripo P2 (~220 CU) + Tripo Retopology v3 (~78 CU) for meshes; PartCrafter (~90 CU, deprecated) for part-split mechs; Mirelo SFX 2.0 (~3 CU) for sound; Gemini Omni 1.1 Flash (80 CU 1080p) for video. Avoid premium 3D agents (700-1,300 CU) and Seedance (up to ~850 CU). Training our own ink model on canon sheets is an untested idea.

**How to apply:** read kr0's marks (ArtifactData list `marks`) before choosing models for art runs; record picks in `art/README.md` tool table once kr0 decides. Related: [[metr0niks-art-reference]], [[metr0niks-review-marks]].

**Bake-off 2026-11-02 21:20Z (470 CU, drafts in `art/drafts/scenario-bakeoff-2026-11-02/`, marks page https://claude.ai/artifact/EVE67dBf8czx2HtEq1rBNW, collection `marks`, ids `r-*`):** Nano Banana 2.1 best for sheets (13 CU, no labels), city mood (12 CU 2K) and tiling textures (8 CU); Wan 2.7 best-value city layouts (6 CU) but draws a border on textures; Krea 3 / Edgy / Expressive LoRAs off-style; Turnaround LoRA (runs on model_bfl-flux-2-dev with loras) turns quadrupeds humanoid. Meshy T2.5 60 CU vs Tripo P2 220 CU at ~21k tris. kr0 skipped premium 3D and own-LoRA training until later; wants fun synthwave music. Scenario MCP needs team_pG6MaimfJd9b9PTLYKkYR7fQ + proj_Qey5XfhNQ5eSm5cbRWQvUR9D; jobs_wait often times out at 60s, just call again. Artifacts don't serve .glb: convert to embedded glTF saved as .json for model-viewer.

**Round-2 marks (kr0, 2026-11-02):** start 3D with Meshy (cheap), polish with Tripo (look is much better); give a 360 multi-view as 3D input; Edgy Comic LoRA maybe for characters; Expressive dropped. Own-ink LoRA and premium 3D later.

**Hardlight soundtrack (2026-11-02, ~290 CU):** 12 music cues + 14 SFX on main in `art/drafts/hardlight-soundtrack-2026-11-02/` (README manifest maps to game states and HlSynth.Sfx names). Marks page https://claude.ai/artifact/XpSsAarVnD3xXhjaPQ8Hv1 (db marks, ids = file slug). Hookup to HlAudio/new HlMusic is for the Hardlight lead thread; coordinator was asked to relay (lead thread takes no messages from threads). Next: move Keep files to unity/Assets/Hardlight/Audio/.
