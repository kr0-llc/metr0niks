# Foundry nav measure, 2026-11-16

Foundry slice 2 (generator profile and mission sites), branch `claude/project-thread-jyzoub` at 8091c1e4.
`Hardlight.Tests.FoundryNavMeasure.FoundryAgainstUndercity` ([Explicit], run by full name), Unity 6000.6.5f1 batchmode EditMode on Ubuntu.
**These are Editor/Mono numbers** (one run, Stopwatch ms), not IL2CPP player numbers; read them as Foundry against Undercity ratios.

Refresh = `Nav.Rebake` of a 32 m box round the terminal plus a fresh flow. Flow goal = the terminal node (Undercity: the extract).

| District | Seed | Generate ms | Mesh ms | Nav bake ms | Nodes (live) | Flow ms | Nodes reached | 32 m refresh ms |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Undercity | 4 | 15 | 713 | 83 | 33,753 | 14 | 27,880 | 5 |
| Foundry | 4 | 27 | 1,470 | 144 | 65,107 | 30 | 58,367 | 7 |
| Undercity | 42 | 8 | 684 | 72 | 33,421 | 11 | 26,421 | 4 |
| Foundry | 42 | 17 | 1,429 | 157 | 66,104 | 26 | 59,994 | 8 |

Foundry against Undercity: about 2x the nav nodes, mesh time, bake time and flow time; the 32 m refresh stays under 10 ms.

Same verify pass (batchmode EditMode, 0 compile errors, 109 of 109 passed): FoundryGenTests 32/32 (grid pins 7fe35bdcdd19bf7e / 07540da84978f8bd,
draws 103/101, mission digests 2870309115b7be72 / 0c851623f57c28c1 for seeds 4/42), FoundryGenSweep (seeds 1 to 60) 32/32 in 670 s,
RaidGenTests 25/25 (pins unchanged), CityGenTests 14/14, HardlightGoldenHashTests 3/3, HardlightCoopReplayTests 3/3.
