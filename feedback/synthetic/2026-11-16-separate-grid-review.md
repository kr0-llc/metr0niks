# Review: Separate() spatial grid (TDD-D35, branch `grid`, 1f4d7e8..e8d7926)

Reviewer, 2026-11-16, round 1. Read cold; no compiler, so the compile check is by reading.

**Verdict: changes needed (one small fix, two doc and test notes).** The exactness argument holds and a float32 model could not break it.

## 1. Exactness

The proof in `RaidWorld.cs:122-131` holds:
- `Push` (`RaidWorld.cs:186`) returns before it writes anything when `d2 >= min*min`, so skipping a pair that is not near changes nothing.
- Pair `(i, j)` moves only `Enemies[i]` and `Enemies[j]`. `PushMechs` moves only `a`, and `a` never comes back as a candidate, because a gather takes indices `> i`.
- When a later body `b` moves, it is re-bucketed (`:153`). When `a` changes cell, the gather runs again for indices `> j` (`:156`). Bodies above `j` have not moved since the last gather, so a stale candidate list is still exact while `a` stays in its cell.
- The filters match: `Pushable` is the brute force's `b` filter, and nothing in the pass changes `Alive`, `Dropping`, `Latch` or `Climbing`. `Kind`/`Armored` is checked in the loop. The visit order is ascending and has no duplicates, because each body sits in exactly one list.
- Cell bounds: reach `<= 2 maxR`, and the cell is `2 maxR + 1`. That leaves at least 1/33 of a cell of margin, against a rounding error of at most about 0.002 of a cell at 16 km when `maxR = 0`. Clamping and `MaxSide` merge cells but never split neighbours.
- Edge cases all fall back or are harmless: NaN, `|v| >= 16384`, `R < 0` and `R > 16` fall back to the brute force. `R = 0` gives `min = 0`, so nothing is pushed. A pass that moves a body past `Far` is clamped, which is safe. Crossing `SeparateGridMin` is safe because both paths are exact.
- `PushMechs` is a verbatim extraction and runs in the same place in the loop.

Float32 model (`/tmp/claude-0/gridrev/model.py`): a numpy port of `Push`, `Build`, `Axis`, `Gather` and `Move`. It ran 300 seeds x 15 passes, with piles and coincident bodies, R in {0, 0.01, 0.6..3.7, 15.9}, bases at 0, 500 m and +/-16 km, spreads up to 3 km, `MaxSide` set to 256, 4 or 2, walls that block one side of a push, and dead, dropping, latched, climbing and sniper bodies. **0 mismatches.** Two mutants (no re-bucket; no re-gather) each fail 12 seeds, so the model can tell a broken grid from a correct one.

## 2. Determinism and Sim rules

- **Fix (must): `RaidWorld.cs:95,97`.** `internal static bool SeparateBruteOnly` and `internal static int SeparateGridMin` are the only static mutable fields in `Sim/`. A co-op host and client sim in one process, or replay tests, share them. The outputs are equal, so this cannot desync, but it breaks the no-shared-state rule and sets a precedent. Make both instance fields: `internal bool SeparateBruteOnly; internal int SeparateGridMin = 24;`. Then the tests set `brute.SeparateBruteOnly = true` once, the per-tick toggling in `Lockstep` (`HardlightSeparateGridTests.cs:146-149`) goes away, and the SetUp/TearDown restores are no longer needed.
- The rest passes:
  - No UnityEngine and no LINQ.
  - `sepGrid` is per instance.
  - The arrays grow only when the enemy count passes capacity.
  - `Array.Sort<int>(T[], int, int)` does not allocate.
  - `foreach` over `List<Mech>` uses the struct enumerator.
  - The grid's own floats affect only which pairs are looked at, never a position.

## 3. Compile

Everything checked compiles:
- `InternalsVisibleTo("Hardlight.Tests")` is in `Sim/AssemblyInfo.cs:3`.
- `SepGrid` is internal, and an internal field of an internal type is consistent.
- `BitConverter.SingleToInt32Bits` is already used in `Core/Det/StateHasher.cs`.
- These signatures match the code: `Raid(seed, players, waves, districtSeed, mechSpeed, loadouts, level)`, `SpawnAt`, `Forward`, `HlAutopilot(int).Next(Raid)` and `Dev.God`.
- `UnityEngine.Debug` is allowed in Tests.
- The `out latched` assignment happens before the `try`.

## 4. Tests

- **The tests prove equality.** Both raids are built from the same seed and hash-checked at start. Each tick compares every enemy's X and Z bits, plus `StateHash`, which covers the mechs, so `PushMechs` is covered too. The tests assert that a re-bucket and a re-gather actually happened. The model shows that either mutant would fail.
- **Note:** the plan's proof is 20 seeds x 3,600 ticks, which is `[Explicit]` (`:186`). The verifier must run it once and record the result in the TDD-D35 row before kr0 accepts.
- **Optional:** add a test that the fallbacks (NaN, R > 16, |x| >= 16384) return `SeparateGridPasses == 0`.

## 5. Docs

The TDD-D35 row is accurate, including the fallbacks. Two small additions:
- The row should also list NaN and negative R as fallbacks.
- `hardlight-tdd.md` line 236 states bitwise equality as fact. Add "unverified until the EditMode run", as the row already does.
