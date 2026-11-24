# Review: Foundry interiors slice e0 (TDD-D55, commit 8572db9d)

Verdict: ship. No must-fix. Six minor items fold into slice 2.

Checked against the plan: all fields are present (id, rect, floorY, ceilY, roofY, bays, portals). The four queries match the spec (`InteriorAt`, `UnderRoof`, `CeilingAt`, `InOpenBay`). Rects are half-open, integer, in file order. The record is read after the level is built and nothing hashes it. The diff leaves foundry.json, undercity.json, views and Net/ alone and does not touch `HlBuild.Protocol`. `RaidLevel.Interiors` defaults to `Empty`, so it is never null. Determinism is fine: it uses lists and integer reads, with no dictionary iteration or float math in the reader.

## Minor
1. **TDD-D55 and the plan overclaim that bad records throw "naming the id".** A missing `floorY`, `ceilY`, `roofY` or `rect` throws from `MapSpec.Int` / `AuthoredMap` with text like "ext item: floorY missing", and no hall id. Only the checks inside `MapInteriors` name the id. The test only asserts `'h'` for the bay-of-3 case. Either wrap the reads in a try/catch that adds the id, or soften the claim.
2. **`UnderRoof` ignores `FloorY`.** Any y below the floor, such as a point under the street, counts as under the roof. This is harmless while nothing calls it with sub-floor y. Slice 3 callers should know it, or the query should check `y >= FloorY`. No test covers it either way.
3. **Portals are only checked for h > 0.** There is no check that `FloorY` is at least the hall's `FloorY`, that `FloorY + H <= CeilY`, or that the slab touches the hall rect. Letting a portal straddle the rect edge is correct (the test portal at x 18..22 straddles x 20) and should stay legal. A portal nowhere near its hall, or taller than the hall, is accepted silently. The slice 2 lint against the prims is the right place, but TDD-D55 should say that portals are deliberately unchecked here.
4. **Bays can overlap each other and can fill the whole rect.** Both are harmless for the queries, so I would not reject them. A hall that is entirely bay is just open ground. This is a note, not a defect.
5. **Test gaps.**
   - The Undercity path (`AuthoredMap.Build` setting `ulv.Interiors`) has no test, although the TDD row claims it.
   - `MapInteriors.Read` is not called through `FoundryMapLevel.Finish` with a bad record, so it is unproven that the throw surfaces from `Build` rather than being swallowed.
   - The "moves no hash" test compares only `Grid.Hash()`, Extract[0] and counts. It does not compare a sim state hash. That is acceptable because nothing reads the record yet.
   - There is no edge test for adjacent halls sharing an edge. The overlap check is strict `<`, so adjacent halls are legal, which is correct but unpinned.
   - There is no test for a map with `H == 0` or `L == 0`, where the bounds checks are skipped.
6. **Wording on authored-maps hash.** The TDD row says adding a record to foundry.json "changes the Hello's authored-maps hash and bumps `HlBuild.Protocol`". That is correct only if the hash covers the map text and a protocol bump is policy, which the plan says kr0 owns. Phrase it as "will need a bump" rather than as automatic.

## Checks that came back clean
- Half-open rect edges are tested at both ends, so `InteriorAt(100, ...)` is -1.
- The bay-inside-rect check uses `<=`/`>=` against the half-open rect, so a bay flush with the hall edge is legal.
- The overlap check is strict, so halls that touch at an edge are legal.
- A zero-height or reversed rect throws.
- `roofY <= H` is skipped when H is 0, which is correct for specs that do not set bounds.
- No false claim found about foundry.json or undercity.json being unchanged: the diff does not touch them.
