# Review: Undercity visible pass, sub-slice A (view only), round 1

Reviewer, 2026-11-22. Branch `district`, `git diff origin/main...HEAD` (9 commits, 2a92b05d to 834e1b14). Read cold against BOARD "Undercity visible pass: plan" with the implementer and tech-artist notes, `design/plans/2026-11-22-undercity-improvement.md` Decided, `hardlight-tdd.md` s9 and s11, and the metr0niks-unity skill. Captures viewed: `wave1-street-on.png`, `wave1-night-on.png`.

**Verdict: pass with fixes.** Nothing blocks. Items 1 to 4 should go back to the implementer or tech-artist before the verifier step.

## What holds

- **Sim, Gen, Net and Core:** the diff touches none of them. Protocol, hashes and goldens are untouched, and GoldenHash passes 5/5.
- **Off is today:** with `builtUc` false, `PlaceUndercity` returns early, `SetSignLevel` takes today's branch, `Roofs` is not trimmed, and `HlFogRules.At/RainShown/FogShown` take today's path. The seed-4 pin on `Place` and `PlaceRoofs` passes.
- **Determinism (a view-side concern only):** the plan uses its own hash stream and no `UnityEngine.Random` or clock. Dictionary keys are sorted before iteration (`UndercityPlan.Street.cs:44`). The `best.Values` loop only sets a flag.
- **Pieces ride their chunk:** `UcTake` marks regions dirty, and `DrawUndercity(key, chunk)` meshes the falling copy. Lines snap when either end goes. Tested in `Chunk_PiecesRideTheirChunkDownAndLeaveTheRegion`.
- **Per-frame cost:** `TickUndercity` does not allocate (`Item` is a struct).
- **Shader:** no new keyword, pragma, property or variant. The negative uv1.z flags do not collide with the panel's z > 0. Depth priming is 0 on both renderers, so clipping only in the prepass is safe.
- **DevConsole:** one line changes (`DevConsole.cs:203`). `git merge-tree` with origin/main is clean. The live branches u0zl01, 55x1et and 6jrx0u touch other lines.

## Findings, newest problem first

1. **The day floor applies to every sign on the map (medium, round 1).** `HlDressing.cs:443`: the neon material is shared, so on the Undercity level `DaySignFloor` 0.8 also lifts the old blades, graffiti, megacorp faces and civic-band signs by day. This works against the day-to-night arc in `hardlight.md:24`, where signs are dim by day, and the plan's "mouths at the sign level by day". The only test, `HardlightUndercityViewTests:219`, checks that the constant is in range.
   - Fix: get game-feel or kr0 to confirm a map-wide floor is intended, and record it in the hardlight.md Look bullet.
   - Add a test: `_Intensity` stays exactly `2.4*glow` with the look off and on the Foundry.
2. **`KeepOldNeon` departs from the plan (medium, round 1).** `UndercityDressing.cs:69` keeps the old neon, so the BOARD "How" line ("old shop neon steps aside") is now false and `StepsAside` is dead code. The test `StepAside_OldShopNeonAndRoofPropsGoWhenOn` now asserts 0. The pink-allowance rule is only tested on new pieces.
   - Fun risk: in `wave1-*-on.png`, a pink blade stack sits at the mech's shoulder, and pink is the player's colour.
   - Fix: the architect records the deviation on BOARD, the test gets a new name, and game-feel checks mech readability against pink stacks.
3. **Allocations on a collapse (low to medium).** `UndercityDressing.cs:147,169,174,241,253,313` allocate a `new[]` for each piece on every region rebuild, and a chunk fall triggers rebuilds. That works against the fun criterion "no hitch on a collapse".
   - Fix: use `static readonly` arrays.
4. **Docs now false (low).** `hardlight.md:24` still says `look rain` is off by default, which no longer holds for the Undercity at night. `LookProfile.cs:322` still reports `auto (op 2 at night)`.
   - Fix: update both.
5. **Kit swap point (low).** `Kit` is a clean drop-in. Three gaps:
   - `kitCache` (`:410`) is never cleared, so a reimported mesh keeps stale vertices.
   - A mesh without Read/Write silently falls back to the placeholder.
   - Fix for both: clear the cache when `Kit` changes, and log a warning once.
   - The "fill before Build or Rebuild" rule belongs in the TDD bullet.
6. **WebGL fragility (low).** Flicker needs vertex alpha of at least 2, which only works with Float32 vertex colours. A Color32 or compressed path would clamp alpha and quietly fall back to the old hum. If depth priming is ever turned on, lines past 60 m disappear.
   - Fix: note both in TDD s9.
7. **Dead code and lost state (low).** The uv1.z -3 Decal branch is unused since round 2, so remove it or mark it reserved. Trampled counters return on any `look` or quality rebuild (`:456`).
8. **Missing evidence.** No web frame and no GPU ms were captured, and triangles rose by 70k to 80k. This goes to the verifier.
