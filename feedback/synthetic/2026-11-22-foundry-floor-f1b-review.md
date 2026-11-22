# Review: Foundry floor F1b (claude/foundry-floor-f1b, 895f6e33 vs 44ecc013)

Verdict: approve with notes. No must-fix. `npm test` passes; Unity tests not run (no Unity), so every C# claim below is read, not executed.

## Checked
- View only: the diff touches no Sim/Gen/Net/Core (BOARD records an empty-diff sha1). Protocol unchanged. GroundPlan.Hash gained `Num` but is only compared with itself (same seed, another seed); no golden or pin holds it.
- FG rules: numerals only in yards/plazas (`Yardish` in NumeralFits plus a per-numeral zone assert, FG5), unique per zone, trenches never cross a numeral panel (NearNumeral + FG5 assert), FG7 (closed ends) kept; pump stub gated by PumpRunMin only drops a stub, ends stay.
- Shader: select-as-lerp/step, no new keyword, one glyph sample; the retained dead Digits branch is explained (GLCore GetBitcastOp). WebGL2 risk low but unverified here.
- Undercity: untouched (no file in diff; HallLike applies to kit buildings in the Foundry plan).

## Notes (non-blocking)
1. Missing test: "100 pieces drawn (was ~40)" and "36 trenches on 4242" are not asserted. The test checks only >= 25 trenches per seed and pieces <= 160 (`ThePieces_...Sparing`). Add an exact or floor assertion for 4242, or soften the doc claim. The 160 cap could be hit on other seeds with more trenches; check on first Editor run.
2. Renderer/material counts: the existing test (about line 559) asserts them unchanged; this diff does not alter it. Fine, but confirm it still runs green in the Editor.
3. Numeral strip packing: B10 stores centre offset in a byte (-8..17.5 m). Panel cells can put the centre about 3.4 m outside a cell; in range, but FG packing test covers only S0, not S1 strips. Add S1.
4. Float compare `c.S0.Cx == n.Cx` in FG5 is exact equality on copied values; fine, but fragile if the strip ever rounds.
5. Docs match the code (plan s10, hardlight.md, tdd line). `Overlay.Digits` is now unused but still in the enum; the comment says so.
