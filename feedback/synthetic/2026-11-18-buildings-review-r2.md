# Buildings look pass, review round 2 (reviewer, 2026-11-18)

Diff: 9a75a1e7 (code) and eb041c86 (captures, build note). Read cold, no Editor, no tests run. Round 2 of 3.

## Verdict: pass-with-fixes (no blocker; the remaining items are cross-platform proof and docs)

## Round-1 findings

1. State-dusk ribbon regression: CLOSED. `after-state-dusk.png` now shows paired framed panes with ink frames; reads as windows at 40 m. Faint horizontal tone bands remain (build note admits it). Minor.
2. Words on street signs: CLOSED for undercity shops. `after-closeup-night.png` shows "VR ESCAPE ROOM" legible on three shutters and the vertical sign. In `after-state-dusk.png` the shutter signs are still radicals (crew tags outside shops, by design) and tickers are still small at that camera. Not a blocker; see R2-3.
3. Atlas cross-platform: DEFERRED, still unproven on Metal/D3D11 (needs Mac and Windows smoke). Mitigated: UI/Default (fileID 10770 is in Always Included Shaders), `_TextureSampleAdd (1,1,1,0)` is the right setup for an alpha-only font texture, falls back to `new Material(font.material)` if the shader is missing, and a blank or all-zero atlas returns null so the radical glyphs stay. Font and ms are logged.
4. Main-thread cost: CLOSED for memory (one `byte[]`, no Color32 arrays); 28-79 ms measured on Linux, logged.
5. kr0 Noodle egg: CLOSED. Dropped whenever neon is not pink, `bkey == 0` included; `ShutterWord` also needs the building's own neon pink. Checked: with `rule` and no key, neon is `Color.clear`, so the egg is dropped (safe).
6. Tests: mostly CLOSED (pinned word ids, two Place calls, `ShaderHasError`). The atlas upright and ticker tests still `Assume`-skip without a CJK font. Seed-42 pin never re-run: verifier to run `--filter HardlightDressing`.
7. TDD: DEFERRED (not updated; `hardlight-tdd.md` still lacks the facade material property, include, atlas, `look` names). Dev console route for `facadefade|sodium|roofvariety|grime`: CLOSED (one line, `SetFacadeValue` exists and is tested).
8. Shader: CLOSED (`streak` renamed `glint`). New ribbon code uses only existing helpers (`HlFBox`, `HlFFrame`); nothing compile-risky seen.
9. Perf: DEFERRED (no GPU number; needs Mac Profiler).
10. Palette shift teal to indigo: no answer recorded; ask kr0 (Open questions).

## New items from the fixes (newest first)

- R2-1 MINOR, `SignWords.cs` ~L283: `if (placedN == 0 || blank > 0) return null` is all-or-nothing. One entry with a glyph the chosen font lacks (e.g. a rare hanzi on Windows "Microsoft YaHei" or an Apple fallback quirk) turns off every sign word on that machine, silently except one warning. Safe, but it hides the whole feature. Do: either drop only blank entries (mark their word unavailable so `WordUv` fails for it) or keep all-or-nothing and make the warning name the first blank word.
- R2-2 MINOR, `HlDressing.cs` ~L289: `ShutterWord()` is called twice per Graffiti item (colour and Word). It is deterministic and memoised through `ctx.WordOf`, so no bug; compute it once into a local for clarity.
- R2-3 MINOR (fun/look), `after-closeup-night.png`: three adjacent shutters carry the same shop name, and the first collides with the vertical sign's base. Reads as a shop-repeat gag but also as a generator tell. Do: one word per building run (already keyed per building), so repetition across one frontage is expected; consider one shutter in three taking the crew tag. Optional.
- R2-4 NOTE, readback: `GetRawTextureData<byte>` after `Apply(false)` then `DestroyImmediate` is safe because the red bytes are copied into `px` first. Flip detection and the all-zero check cover vertical flip and empty draw; a mirrored-winding cull would be caught as empty (falls back). Fine.
- Determinism: no clock reads feed output (Stopwatch only in the log line), no Sim/Gen/Core change in the two commits. Colour roles unchanged: megacorp cyan/magenta, State red, pink only on kr0 Noodle on pink neon.

## Hand-back
Before merge: verifier runs `--filter HardlightDressing` and the `SignAtlas_*` tests; one Mac and one Windows smoke screenshot (or ship with the radical fallback and log it as Open question on BOARD.md); add the TDD wording from the build note; kr0 answers the palette question.
