# Review: DetMath, Batch 3 commit 1 (TDD-D36), branch `detmath`

Reviewer, 2026-11-16, round 1. Diff `origin/main...detmath` (ca83c1a, 43d483f). Plan: BOARD.md "Batch 3 plan: platform-proof sim math"; decision row TDD-D36.

**Verdict: changes needed (small).** The math is right and the pins check out. What is missing is cheap insurance against a runtime that keeps floats wider than float32, and a ban list that actually ratchets.

## What I checked independently

- Wrote a separate numpy float32 model (`/tmp/claude-0/detrev/m.py`) that does not use the Node model. It parses the C# literals and table and reproduces both pins exactly: `GoldenBits 0x2515E38B41ACBE89`, `FingerprintBits 0x7B482185304D0141`. `node tests/core/detmath-table.mjs` and `detmath-ban.mjs` both pass.
- Table: all 4097 entries equal `float32(double sin(2 pi i/4096))`. The generator's tie guard (`slack`) covers the cases where a double could misround. The table is symmetric. Entries 0, 2048 and 4096 are exactly 0.
- Cody-Waite: `TwoPiHi` = 6.28125 has 8 significant bits and `TwoPiMid` has 11, so `n*Hi` and `n*Mid` are exact for n < 2^13. The claim "exact for n < 2^12" is conservative and true. Exactness only matters for accuracy. Determinism needs nothing beyond IEEE single ops plus an exact `Floor`, and the code has both. Measured max error for |x| < 25,000 is 6.6e-7. `Sin(25000)` is off by 1.2e-7. `Sin` and `Cos` of 2^24, 1e20 and ±MaxValue are finite and in [-1, 1], never NaN.
- Monotonicity: across the n flip at 2πk (k up to 4000, ±80 ulps) there are 0 reversals. Linear interpolation is monotone because `hi - lo` is exact (Sterbenz).
- The fingerprint's FMA probe sees the difference in 32 of its 64 terms.
- Atan2 vs `math.atan2` over {±0, ±1, ±inf, ±1e-39}²: the only differences are the documented `(-0, x<0)` → +π, plus three zero-vector cases (next section).
- Compile check by reading, under C# 9 / .NET Standard 2.1 / noEngineReferences:
  - `BitConverter.Int32BitsToSingle`: already used by `StateHasher`.
  - `Math.Floor(float)`: binds to `double`, because there is no implicit float→decimal conversion.
  - `SplitMix(int)` and `Range(float, float)` exist.
  - `foreach (var (y, x) in (float, float)[])`, NUnit `AreEqual(object, object)` and the `uint`→`ulong` call to `h.U` are all fine.
  - No name clashes.
  - Nothing found that would fail to compile.

## Findings, newest problem first

1. **Floats kept wider than float32 (medium).** `DetMath.cs:592-610`, `:637-647`, `:676-688`.
   - ECMA-335 I.12.1.3 lets locals, arguments and return values use a wider internal type. Only a `conv.r4` forces float32 rounding.
   - Older Mono and possibly Unity's Mono fork have a non-`float32` JIT mode. In that mode `q` could reach `Floor` unrounded, and the fingerprint probe `p + c` would fuse in effect.
   - "One op a statement" only protects you if the store to the local rounds.
   - **Fix:** wrap every arithmetic result in an explicit cast, e.g. `float q = (float)(a * InvTwoPi);`, `return (float)(lo + p);`, `h.F((float)(p + c));`. Roslyn emits `conv.r4` for these, and the cast is free under RyuJIT, IL2CPP and float32-mode Mono. Do the same in the test sweeps (`DetMathTests.cs:210-214`).
   - The pins already catch this in a Unity EditMode run. The verifier should treat a pin failure there as this finding, not re-pin.
2. **The PENDING list does not ratchet (medium).** `tests/core/detmath-ban.mjs:43` only logs when a file drops below its count, so a stale higher cap lets calls creep back in.
   - **Fix:** fail when `seen < PENDING`.
   - Also assert that the PENDING total is ≤ 90 and that its keys are a subset of today's nine.
3. **The ban regex has gaps (low).** `detmath-ban.mjs:23`:
   - An alias evades it: `using M = System.Math;` then `M.Sin`.
   - Whitespace evades it: `Math . Sin`.
   - It is missing `Asinh`, `Acosh`, `Atanh` and `ScaleB`.
   - A `//` inside a string literal hides the rest of that line from the check (`strip`, `:26`).
   - **Fix:** use `Math\s*\.\s*`, ban `using \w+\s*=\s*(global::)?System\.Math\b`, add the missing functions, and strip string literals before stripping comments.
4. **The fingerprint has no denormal probe (low).** `DetMath.cs:671`. If a native plugin sets FTZ/DAZ on x64, or the build is ARMv7 NEON, then `Sin(1e-39f)` and tiny `Atan2` ratios change bits, and the fingerprint does not notice. **Fix:** hash something like `1e-38f * 0.01f` and `Sin(1e-39f)`.
5. **Zero-vector Atan2 is under-documented (low).** `DetMath.cs:613-624`. `(+0,-0)` gives 0 where Math gives π, `(-0,-0)` gives 0 where Math gives -π, and `(-0,+0)` gives +0 where Math gives -0. **Fix:** list all four signed-zero results in the comment and in the TDD-D36 row.
6. **Docs have drifted from the code (low).**
   - The TDD-D36 row (`decisions/tdd-decisions.md:7`) and the BOARD plan bullet still describe `Floor(|x| * 4096/2pi)` and "Taylor at 2^-96". The code uses Cody-Waite and 2^-320. Update both.
   - The ban is live in commit 1, while the plan says it goes live in commit 2. That is fine, but say so in the plan.
   - `hardlight-tdd.md` §7 and §12 and `design/tdd.md` Determinism are still owed. Commit 2 is acceptable for those.
7. **Note for commit 2, not this commit.** The `-ffp-contract=off` IL2CPP flag and a 32-bit x86 Mono (x87) build are not covered here. Keep x86 out of the supported platforms, or rely on the fingerprint to catch it.

## Open questions

None for kr0. These items go back to the implementer.
