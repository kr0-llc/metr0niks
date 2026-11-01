# Metr0niks board

Read first, update last. Keep it to one page; trim it with the decision logs.

## Goal

Start the new build in `game/` from scratch, using `design/gdd.md` as the rules and `tests/reference-sim/` as the reference.

## In flight

| Thread | Owns files | Status |
| --- | --- | --- |
| Voxel cityscape exploration | `research/2026-10-31-procedural-voxel-cityscapes.md`, `art/city-concepts/` | Concepts delivered, awaiting kr0's pick |
| City Lab (procedural level explorer POC) | `unity/Assets/CityLab/`, `unity/Assets/Scenes/CityLab.unity`, `art/city-lab/` | Built and reviewed; verifying in Unity |
| Unity prototype | `unity/`, `art/unity-proto/`, `decisions/2026-10-31-unity-multiplayer-prototype-plan.md` | Core loop playable in Unity with four looks; findings in `research/2026-10-31-unity-prototype-findings.md`, awaiting kr0's pick |

**City Lab plan (architect).** A scene for exploring generated levels; a tool, not a rule change, so no decision row.
- `CityLab/Gen` (asmdef `Metr0niks.CityLab.Gen`, no engine types): seeded `CityGen` turns one of the five concepts (A to E in `art/city-concepts/`) into boxes in metres, rasterised into a `VoxelGrid` at 1, 2 or 4 voxels per metre; `GreedyMesher` meshes one 16x16 column chunk at a time.
- `CityLab/Runtime`: `CityLabRunner` draws chunks with the existing `Metr0niks/Voxel` shader and `Looks`, has an orbit camera (iso by default), and an on-screen panel: concept, seed, size (GDD 216x48x8 m or a 128x128x24 m sandbox), resolution, look, and stats (voxels, chunks, triangles, generate and mesh ms). Click blasts a sphere to show chunk remeshing.
- `CityLab/Tests` (EditMode): same seed gives the same grid, seeds differ, every concept fills cells, map stays in bounds, greedy beats per-face meshing, one voxel gives 6 quads, blast only dirties the chunks it touches.
- Out of scope: the GDD support rule, collapses, gameplay, and changing `MapGen.cs` or any `Metr0niks/` file.
- Overlap: the Unity prototype row claims all of `unity/`. City Lab touches only `unity/Assets/CityLab/` and `Scenes/CityLab.unity`, plus one added scene row in `ProjectSettings/EditorBuildSettings.asset`. It reads `Metr0niks/Runtime` (Looks, Models) and the Voxel shader but changes neither.
- Review: 14 items in the thread; fixed 1 to 9, 11, 14. Not done: a golden-hash test (10) and a separate ground material (13).

## Open questions for kr0

- Level concepts are to be redone in `level-concepts/`.
- Still open from tuning pass 1: Overtime at levels 1 and 2, the spawn ring, the Redline cost, the Warden's rider damage.
- GDD-D58 (phones as an exploration) is Proposed.
- Move the build to Unity with client-hosted co-op over Relay? Proposed TDD-D22 to D24 in `decisions/2026-10-31-unity-multiplayer-prototype-plan.md`; M3 also needs the project linked to Unity Cloud.
- Which cityscape concepts (A to E in `art/city-concepts/`) should become proposals? Suggested: A base, C for Glass Quarter, D for Terminus Yard.

## Last 5 decisions

- 2026-10-31: New Metr0niks-only project: four agents, trunk-based, decision logs trimmed to 10, all art checked in, Tim-o canon is the v4 hero frame + exploded sheet.
- GDD-D57 (2026-10-29): tuning pass 1 (Bulwark wave 5 on level 3, Warden 1,000 hp, combo decay 16 s).
- GDD-D56 (2026-10-28): Overpass Sector 4, five districts, 216 x 48 x 8 m.
- GDD-D55 (2026-10-28): rerolls removed, income trimmed, GDD is rules only.
- GDD-D46 (2026-10-28): voxel first, renderer swappable, rules in the sim.
