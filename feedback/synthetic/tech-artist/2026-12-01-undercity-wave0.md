# Undercity wave 0 (K2 + K3): art and fit critique, 2026-12-01

Tech-artist (review mode) and visual-critic briefs combined. Read-only. I judged from the captures and the code only: no Editor was opened. Before is `art/hardlight/playtest/2026-12-01-undercity-k1-baseline/`, after is `art/hardlight/playtest/2026-12-01-undercity-k2/` (seed 4242, same stations). I compared them side by side at a2, a5, a7, r1, r3, r7, c6, c7, c8, e1, e4, h1, t0 and the day frames (r1, a7, c1, h1). Canon used: ASSET-100 `art/levels/megacity/canon/undercity-fight-street-v1.jpg` (the fight street), ASSET-102 (the kitbash palette), `art/style/hardlight-ink.md` and `art/bible.md` (palette). ASSET-101 is still in review, so it is not a target.

## Layer table (canon vs game, after K2)

| Layer | Canon (ASSET-100 fight street) | Game after wave 0 | Verdict |
| --- | --- | --- | --- |
| Line | Even brush outline on every piece; wires are thin ink strokes | Outlines unchanged; wires read as ink strokes | ok, unchanged |
| Tone and texture | Two bands; hatching in shadow | Unchanged (hatching and dither show on a7 and e4 walls) | ok, unchanged |
| Colour | State red, white and gunmetal; neon only on shop signs; sodium lamps | State banner and "UNITY IS MANDATORY" board are red and white. The NIGHT MKT commerce poster (c7) uses Krew pink and cyan | mostly ok; see finding 8 |
| Overhead | 2 to 3 cables and 1 to 2 laundry lines across the street, with small dark garment shapes high up | Grey panels are gone. 27 to 34 wires are still in each slum view (cap 8), and there is no laundry at all | better, not yet canon |
| Wall dressing | AC units, pipes, balconies and an awning on every shopfront | AC 267 to 171, pipe 235 to 131, trim 1 311 to 779. Walls are still busy on r3 and c8 | ok (watch for bareness) |
| Ground | One dashed centre line, kerbs, puddles that reflect the signs | Ground marks went from 128 to 258 per view down to 45 to 87 (cap 25). The centre lines are now broken, random dashes | calmer but incoherent (finding 5) |
| Shopfront life | A lit interior, a stall, a blade sign and people at every shop | Mouths, counters, awnings, stalls and string lights kept (r1, r3, e4, a2) | ok |

## Findings

1. **Wave 0 meets its main goal.** No grey or dark cloth square is left in a2, a7, c7, c8, r7 or e4. The floating tan sail is gone from a5 and r7 (its lone pole went with it), and so is the tarp bridge in e4. The daytime crate on the r1 crossing is gone. Of the shopfront pieces, only the 2 lane-blocking mouths went, so the life stays. Triangles fell 7 to 15% and draws 2 to 4%, as the audit predicted. h1 and t0 show no visible change, which is expected. Severity: none.

2. **Must-fix now: the K2 thinning leaks into the `undercity off` A/B.** `HlDressing.cs:286` and `Billboards.Place.cs:614` gate on the level's profile only. So with `LookProfile.Set("undercity", false)` the old dressing is no longer the reference, and `HardlightUndercityLookTests.Look_UndercityOffLeavesHlDressingByteEqualToToday` can never go green again by fixing its other cause. Cause: the gate ignores the look switch. Smallest fix: `bool uc = ... == ProfileId.Undercity && LookProfile.Undercity;` at both lines. Then re-check the two re-pinned hashes (`HardlightDressingRuleTests`, `HardlightBoardsTests`), which run with the look on.

3. **Must-fix now: K2's own accept line says "drop anything the float lint flags", but the lint is still red.** `HardlightFloatLintTests.cs:160` has 2 kit near pieces. `HardlightDistrictScaleTests.cs:158` has a crate in a lane at (110, 115). The builder left both as pre-existing, but they are exactly K2's scope. Smallest fix: the crate is an `HlDressing` crate (`HlDressing.cs:408`); require `FreeRun >= LaneWidth + 2` on both sides, or skip a crate cell within 6 m of the street's middle (reuse `UndercityPlan.InLane`). For the 2 kit pieces, run `Seated` or the float test in the kit-near placer, or name them on BOARD.md with an owner if they are not dressing.

4. **Fold into C2/A1: the swag lights grew from 35 to 52 because a skipped cloth swag frees its spacing slot.** In `UndercityPlan.Street.cs:368` the `return` comes before `last[key]` is set. So the next roll in the same slot can be a lights swag. a5 now has 8 swag lights in view (cap 3), and r3 and r7 have 6 to 7. The same thing happens for spans at `:271`. Smallest fix: record `last[key] = v` before the `ClothOn` return at both lines. A1 must also know that setting `ClothOn = true` will move these counts again, so it should re-run the census.

5. **Fold into R1/R2: road paint is random wear, not markings.** Dashes are a 70% hash roll per cell (`UndercityPlan.Street.cs:809`), so after the cut the centre lines break:
   - c8: the right half of the centre line is gone.
   - e1: the insertion apron lost its centre line and keeps one orphan dash.
   - a5: one dashed line survives, but the arrows that marked lanes are gone.

   The canon street has one continuous dashed centre line. Smallest fix in R1/R2: take `Mark.Dashes` and `Mark.Arrow` out of the random `GroundMarks` mix altogether, and draw the centre line, stop lines and arrows from the street rectangles by rule. Keep patch, oil and manhole as the only random wear. That also brings the view count toward the cap of 25 (still 75 to 87 in c6, c7, c8 and r7).

6. **Fold into C2: there are still too many wires in each view.** After K2 there are 27 to 34 wires per slum view, against the audit's cap of 8 and the canon's 3 to 5:

   | Station | Lane wire | Span cable | String lights |
   | --- | --- | --- | --- |
   | c7 | 16 | 8 | not counted |
   | r7 | 12 | 13 | not counted |
   | c8 | 9 | 7 | 10 (span) |

   K2 cut shares across the map; it did not cap per view. Smallest fix: `LaneWireKeep` 40 to 25 and lane wire only on a street with no span cable within 12 m (`:336`). Cap span cables at one per 20 m of street, not by share.

7. **Fold into A3 (kr0 should know now): Commerce wall boards render as flat cream slabs, and K2 added some.** The board census shows Wall Commerce going from 3 to 5, because the thinned paste-ups freed wall faces. In r3 there is now a second blank lit rectangle at shopfront height, behind the lamp head on the right wall. In day r1 there is a blank white square on the right building, before and after. They read as a missing texture, the same complaint that removed the grey cloth. The cause is probably lit-board emission clipping the picture to cream, or no picture cut; I did not probe it. Smallest fix now: in `Billboards.Place.cs`, keep Wall Commerce at today's count for the Undercity (cap it at `3`), or skip a Commerce wall face whose bottom sits below 8 m. A3 should then site them by wall logic and check that the picture survives at night.

8. **Fold into A5: palette.** The NIGHT MKT commerce poster (c7, a2) uses Krew pink (a star and clothing) and cyan. Megacorp art must sit at least 35 degrees off `#ff4f9a`, and should not use cyan. State pieces in frame are clean: red and white banner, red sunburst, red and white board.

9. **kr0 call: the slum is calmer but now reads under-dressed overhead next to canon.** The canon fight street has laundry and garments across every street. With the cloth off, r1 lost its only span over the junction, and a5 and e1 read as empty asphalt with no overhead layer. Laundry should come back in A1, not before, but A1's target should match the canon: 1 to 2 laundry lines per view, small dark garment silhouettes (shirts, trousers, towels in faded State-grey, ochre and dull blue, never pink or cyan) on the high part of the wire (11 m or more). Not square panels, and not on every span. Also suggest moving `UndercityPlan.ClothOn` (`UndercityPlan.cs:102`) into `LookProfile` (`look uccloth`) so kr0 can A/B it in game like every other look switch.

10. **Fold into wave 1: what still does not serve its street.**
    - Roof dishes repeat 5 times in view (r3, c8).
    - The deck State camera masts stay in the lane (7; not in K2's files; A4 or a State task).
    - The sodium lamp heads sit at mech height, huge in the foreground in r3 and a7 (L1).
    - The orange and blue boxes in the middle of the c7 market lane look like loose crates. They are probably raid pickups; if they are dressing, move them to the kerb.

    I found no new floating, sunk or hole pieces in the after frames, and no gap where cloth was (the wires the cloth hung on went with it, or stay as plain wire).

11. **Code check (no action): the rest of the diff is sound.**
    - Scoping is safe: `StreetProps.Place` returns for other profiles (`StreetProps.cs:68`), so the shared `Rows` caps only bite in the Undercity, and the Foundry constants are unchanged and pinned by a test.
    - Placement stays deterministic: hash-only, and `Ctx.Piles` fills in a fixed order.
    - `ClothOn` is reset in the new tests' SetUp and TearDown.
    - The `HardlightFloatingPropsTests` change (count the hidden AC units against the floating AC units) compares like with like and is not a loosening.
    - Small risk: `Seated` (`UndercityPlan.Roofs.cs:240`) needs two solid voxels under the footprint and samples only the centre and four corners. It will reject one-voxel canopies, which is fine, but it can miss a hole inside a footprint wider than 2 m. Acceptable for now.

## Must-fix before push

Finding 2 (one line, twice) and finding 3 (the lane crate plus the 2 float-lint pieces, or put them on BOARD.md with an owner).

Verdict: pass-with-fixes
