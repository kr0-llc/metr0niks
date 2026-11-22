# District kitbash (ASSET-102)

kr0's district kitbash, made by another of kr0's agents (handoff `~/.gemini/antigravity/worktrees/kr0-home/character_quality_architecture/comfyui/output/cyberpunk_kitbash_handoff/`, read only; its `UNITY_AGENT_HANDOFF.md` and `manifest.json` were a guide, our rules won). Spec, provenance, every sign replaced and every number: `art/specs/ASSET-102-undercity-kitbash-import.md` (status review, not canon).

## Rebuild

From the repo root (Blender 5.3 at `/snap/bin/blender`, headless; about a minute):

```
art/hardlight/kit/kitbash/blender/run_all.sh
```

then in Unity: Hardlight > Build > Kitbash (ASSET-102), or batchmode `-executeMethod Hardlight.Kitbash.KitbashBuilder.BuildAll -quit`.

| Path | What |
| --- | --- |
| `blend/*.blend` | The handoff's 14 source blends, copied unchanged (never saved by the script). **Not in git** (kr0, 2026-11-22: kept on disk only because they carry the old lettering): copy them from the handoff's `blend/` folder (`/home/kr0/.gemini/antigravity/worktrees/kr0-home/character_quality_architecture/comfyui/output/cyberpunk_kitbash_handoff/blend/`) before running |
| `blender/resign.py` | The record of every change: drop UCX hulls, rename BMS sign words, replace lettering and emblems with ASSET-101 glyphs and our pictograms, change the three reference-matched buildings, merge coplanar faces and decimate small props, our palette as `COLOR_0` on three materials, export the pack GLBs and the Undercity kit meshes |
| `blender/run_all.sh` | Runs it on every blend |
| `report/<pack>.json` | Triangles before and after per piece, renames, sign faces, reference changes, kit meshes |
| `previews/*.jpg` | The handoff's renders (the source, before our changes), JPG 85. **Not in git** (kr0, 2026-11-22), on disk only |
| `unity/Assets/Hardlight/Art/Kitbash/<pack>/<pack>.glb` | Our GLBs (normals and `COLOR_0`, no UVs; `KB_Lit`, `KB_Glow`, `KB_Glass`) |
| `unity/Assets/Hardlight/Art/Kitbash/{Prefabs,Materials,Editor}` | Prefabs on our three InkLit materials, the materials, the builder and the UCX postprocessor (Editor only) |
| `unity/Assets/Hardlight/Art/Meshes/UndercityKit/uc-kit-*.glb` | The 15 kit meshes `UndercityDressing.Kit` takes (through `HlMeshRefs`; the only kitbash bytes in a build) |
| `unity/Assets/Hardlight/Lab/KitbashPreview.unity` | Every pack laid out, the master city behind (not in Build Settings) |

## Contract

- Metres; Blender +Z up, -Y front (glTF +Y up, +Z out). Pieces keep the handoff's layout positions inside their pack GLB; the kit meshes are centred on their box.
- `COLOR_0` is the **final** colour (linear), not a role: the Undercity dressing's lit material reads vertex colour as colour. Glow faces in the pack GLBs carry their neon colour; on the kit meshes they are unlit tubes (`3b4048`).
- Collision is the voxel grid (TDD-D52): no `UCX_` hull is exported.
