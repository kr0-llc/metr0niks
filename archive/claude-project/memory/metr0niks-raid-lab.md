---
name: metr0niks-raid-lab
description: Raid Lab (2026-11-01): procedural Ink-style Hardlight Raid districts; Unity RaidGen.cs + web twin raidgen.js with shared seed hashes; phone page link
metadata:
  type: project
  modified: 2026-11-01T01:57:46.165Z
---

Raid Lab explores procedurally generated Hardlight Raid levels in the ink look (kr0 asked 2026-11-01).

- Unity: `unity/Assets/RaidLab/` (Gen/RaidGen.cs, Ink.cs palette, Runtime/RaidLabRunner.cs, Tests), scene `Scenes/RaidLab.unity`. Reuses City Lab's VoxelGrid, Rng and GreedyMesher (palette overload added).
- Web twin: `level-concepts/ink-raid/` (raidgen.js, ink.js three.js ink renderer + Netsight view). Checked by `tests/raid-lab/raidgen-check.mjs` in `npm test`. Captures in `art/raid-lab/`.
- The C# and JS generators must stay bit-identical (integer maths, same SplitMix64 draw order); both test files share four seed hashes.
- Phone page (artifact, owner-only): https://claude.ai/artifact/CFUGdFRqi8P3TbFwWw4uCD (gallery + live lab).
- Scale: mechs ~10 m tall (kr0, 2026-11-01); districts 192x192x96 m, 12 m streets, walk test 11 m headroom + 5 m footprint.
- Verified in Unity 2026-11-02 (12/12 tests, hashes match, ink render stack, Netsight via RaidLab/Netsight + NetMark shaders). kr0's PC worktree: F:\Developer\Metr0niks-raidlab (Remote Control). Open: route variety, cover outside the plaza, chunk seams in Netsight.

**Why:** a later thread continuing level generation needs to know the twin rule and where things live.
**How to apply:** change RaidGen.cs and raidgen.js together and re-run `npm test`; update hashes in both tests if the layout changes on purpose. Related: [[metr0niks-six-concepts]].

Update 2026-11-02 ~19:00Z: Metro Lab (`unity/Assets/MetroLab/`, `Scenes/MetroLab.unity`) is now the only level lab (kr0). Raid Lab and City Lab scenes and runners moved to `unity/Assets/_Archive/`; their Gen code stays as shared libraries for Hardlight and Metro Lab. Metro Lab: 1.5 km city, avenue canyon, plaza siege, stacked interchange, Raid/City Lab districts, ink night look, 99 EditMode tests with golden hashes, Unity only (no web twin). Worktree F:\Developer\Metr0niks-metrolab.
