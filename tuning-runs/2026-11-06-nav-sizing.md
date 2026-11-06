# Nav sizing for the 6.5 m mech (TDD-D28 part 2), 2026-11-06

Question: should `NavClear` drop from 11 to 8 (the Bulwark's 8 cells; walker 7, mech 7)? Measured first, on current main (60f881b plus QA counters).

## Measurement: nodes at each clear (level 1, seeds 4 to 8, `Nav(grid, clear)`)

| Seed | Nodes at 11 | at 10 | at 8 | Gain at 8 | Reachable floor at 11 | at 8 |
| --- | --- | --- | --- | --- | --- | --- |
| 4 | 33729 | 33731 | 33774 | +45 (0.13 %) | 27413 | 27454 |
| 5 | 33019 | 33020 | 33050 | +31 (0.09 %) | 25208 | 25235 |
| 6 | 33172 | 33173 | 33203 | +31 (0.09 %) | 25467 | 25494 |
| 7 | 32888 | 32889 | 32918 | +30 (0.09 %) | 24224 | 24251 |
| 8 | 33015 | 33016 | 33046 | +31 (0.09 %) | 24501 | 24528 |

Reachable = flow from the mech's start node; floor = nodes at street, deck or podium level. Clear 8 adds under 0.15 % of nodes and under 0.15 % of reachable floor on every seed, below the plan's 1 % gate. **Decision: keep `NavClear` 11, no value change, no `WalkClear`, no golden or `hash3600` re-record, no AFTER run** (nothing changes the sim). Shipped: `NavRules` (derivation), `HardlightNavRulesTests`, corrected comments. `Nav.FitElite` is not built (see below).

## Baseline QA (main + redeploy counters; 6 personas, seeds 4 to 8, levels 1 and 3, 60 runs)

Per-run lines in `2026-11-06-nav-sizing-baseline.jsonl`. `redeploys` = enemies put back (`unstuck` StuckT 6 s, `stall` near-stall rule, `far` StragAfter rule); the counters are diagnostics only and are not hashed.

| Group | Runs | Median first contact (s) | Median longest quiet gap (s) | Extracted | Dead | Timeout | Deaths | Redeploys unstuck / stall / far |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| All | 60 | 3.25 | 24.7 | 18 | 38 | 4 | 43 | 77 / 221 / 55 |
| Level 1 | 30 | 2.7 | 25.8 | 15 | 12 | 3 | 13 | 44 / 107 / 26 |
| Level 3 | 30 | 3.25 | 20.4 | 3 | 26 | 1 | 30 | 33 / 114 / 29 |
| rookie | 10 | 10.9 | 24.7 | 1 | 9 | 0 | 9 | 17 / 19 / 20 |
| optimizer | 10 | 2.4 | 16.5 | 5 | 5 | 0 | 5 | 10 / 32 / 15 |
| coop | 10 | 2.5 | 30.3 | 7 | 2 | 1 | 7 | 31 / 60 / 13 |
| feel | 10 | 2.4 | 18.8 | 1 | 9 | 0 | 9 | 5 / 11 / 4 |
| kiter | 10 | 58.9 | 76.3 | 0 | 7 | 3 | 7 | 5 / 69 / 0 |
| ace | 10 | 2.4 | 23.4 | 4 | 6 | 0 | 6 | 9 / 30 / 3 |

Notes: the kiter never fires, so its first contact and gaps are long by design. Coop seed 7 level 3 times out at 900 s (the test asserts after writing, which stopped the rest of that case; seed 8 level 3 was run again alone, so 60 files exist). Four timeouts: 3 kiter, 1 coop.

## Open: Elite fit

An Elite walker is 7x7 and 10 cells, wider than the nav's 5x5 nodes, and follows the plain walker flow field. `Nav.FitElite` (like `FitBoss`) would route it only over nodes it fits. It is independent of `NavClear`, but it changes Elite routes and so the golden hashes; kr0 said yes, the plan's gate skipped the value commit with it. Needs a go-ahead as its own slice (golden re-record, `hash3600`, QA before/after).
