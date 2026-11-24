# Review: Foundry worker commits 2026-11-23 (relay tour GF-1/4/5/6/8, GDD-D198, GDD-D199, map edits, furnace views, test retirements)

Reviewer, 2026-11-23. This is the slice's one review round (kr0 2026-11-23). I read it cold against `design/gdd.md` (Extraction > Relays, lines 76-82; Foundry line 672), the GDD-D197, D198 and D199 rows, `design/city-planning.md` K25, `design/prototypes/hardlight-tdd.md` (determinism, StateHash, re-record rule, relay rows 164 and 207, Protocol row 272), and the game-feel and exploit-hunter reports the commits cite. I edited no code and ran no Unity.

**Commits:** d3f4ca7b, 0d8ad146, 56bd804b, a1fafc89, 7aba8300, ba5f9878, 5920c5ca, cb8c80ee, 97a15e11.

**Verdict: concerns.** The determinism basics hold. Sim uses no System.Math trig: `planTrail` and `TourLen` use only `Math.Sqrt`, which TDD-D36 allows. Each permutation sums in a fixed order. The int casts are bounded by `total`. The tie-break (first found) is deterministic. The view code reads sim state and never writes to it. The problems:
- D199's immunity grounds more of each map than the rule says, and nothing measures how much.
- The D199 test does not cover the EX-2 attack.
- GF-4 changed a rule the GDD states, with no decision row.
- The D198 window has no test.
- The goldens are red across four sim protocols.
- The TDD is stale.

## Must-fix (back to the implementer, once)

| # | Where | What | Fix |
| --- | --- | --- | --- |
| M1 | `Sim/RaidRelays.cs:153-163` with `Sim/District.cs:279-283` | `immuneRelaySpot` puts every non-Ground chunk in the relay's 3 x 3 m column, up to the top of the grid, into `District.Immune`. `Settle` then grounds each immune chunk **and runs its BFS through every link**, so everything joined to a relay spot can never creak and fall. That covers the catwalk chunk's wall, catwalk and pad on the Foundry, the gantry legs hanging from the slab, and on the Undercity the slum roof's building and the overpass deck with whatever it touches. D199 says "the floor under each relay and anything over its spot", not "everything attached". Nobody measured the reach on either map, and the Undercity goldens are red (M6), so nothing caught it. | Count the chunks that only relay immunity grounds on foundry.json and undercity.json (run Settle with and without the relay ids). Either pin a small bound in a test, or ground only the column's chunks without propagating from them. Also confirm the Undercity's D196 "breakable chunk by chunk" still reads true in play. |
| M2 | `Tests/HardlightRelayTests.cs:697` | `TheFoundrysRelaySpots_SurviveSustainedFire_AndNoRelayIsCut` calls `Damage` and `Break` on the immune chunks themselves, so it passes by construction (both return early on `Immune`). It never runs EX-2 (shoot out the plate gantry's 4 legs so the slab buries the Under relay) or the fail-safe path (`reseat`, then `Cut`). | Add the attack test: break the gantry legs, step 6 s or more (the check plus Unreach), and assert the slab stands, `Moves == 0`, `!Cut`, and that the relay is still reachable. Do the same for the catwalk relay's off-centre floor cells. |
| M3 | `design/gdd.md:76` vs `Sim/RaidRelays.cs:476-515`, `Sim/HlAutopilot.cs:307` | GF-4 makes the trail walk the **shortest whole tour** planned at the wave-4 clear. The GDD still says "it runs to the nearest, then the next, then the terminal". RelayGoal also now skips AH-7's Roof rule whenever `TrailGoalRelay` is set, and TDD line 164 still describes that rule. No decision row covers this. | Have gdd-keeper reword line 76 with kr0's OK (a GDD-D row if kr0 counts it as a rule), or put it under Open questions on `BOARD.md`. |
| M4 | `Tests/HardlightRelayTests.cs:593` | `TheTrail_GoesToTheNearestRelay_WithTodaysCubeTotal` still asserts that the first leg goes to the nearest relay. Under GF-4 that holds only when the best tour happens to start at the nearest relay on this seed. GF-4 and GF-5 have no fast test; the per-leg log is Explicit only. | Rewrite it: the planned first stop equals the minimum over all 6 orders of `TourLen`, the leg shares sum to `total` and follow leg length, and an out-of-order splice still lays the same total. |
| M5 | `Sim/RaidRelays.cs:113`, `Runtime/HlHud.cs:1486,1510`, `Runtime/Feel/Tests/HardlightRelayFeelTests.cs:68` | D198 is a GDD rule with no test. Nothing checks the `RelaysShown` window: off in wave 1's fight, on in wave 1's breather, on through waves 2 to 4, off after the last splice, off outside Uplink. The strip and sub lines during the waves are not tested either. The beacon test is still named "FromWave4sClear" and only checks wave 0. | Add the boundary test and a HUD strip/sub test for the waves, then rename and extend the beacon test. |
| M6 | `Tests/HardlightGoldenHashTests.cs:134`, `Tests/HardlightCoopReplayTests.cs:39` (and GoldenHash x5) | Protocols 86 (map edits), 88 (GF-1 autopilot in breathers, D199 immunity, the gantry step) and the pad move the goldens. They are "left for the Undercity thread's one re-record", so four sim protocols have landed with no golden guard. TDD row 57: "a move without a rule change is a bug" and re-records go with the rule change. | Re-record GoldenHash x5, FoundryConvoyPair and TandemRevivePair with cause lines in one `npm run utest --final`, or name an owner and a date under Open questions on `BOARD.md` before more Sim lands. |
| M7 | `design/prototypes/hardlight-tdd.md:164, 207, 272` | The TDD still says nothing about D198 (`RelaysShown`, the guide set every 30 ticks in the waves, autopilot splices in breathers) or D199 (relay spots in `District.Immune`, filled lazily in `initRelays`). It also omits GF-4/5 (`trailOrder`, `trailShares`, `trailLeg`, which are unhashed) and the view's sky beam and jet ring. The Protocol row reads 75; the code is at 88. | Update those rows. |

## Minor (fold into the next slice's plan)

| # | Where | What | Fix |
| --- | --- | --- | --- |
| m1 | `Runtime/Feel/RelayFx.cs:248-249, 296-302` | `Rebuild` never resets `breatherCalled`, `jetChipShown` or `jetChipFor`. If a raid ends with `breatherCalled == 1`, the next raid skips its first breather call. | Reset all three in `Rebuild`. |
| m2 | `Runtime/Feel/RelayFx.cs:367` | The jet ring's `new Material` is never destroyed: one leaks per Rebuild for each Roof relay. | `Kill` it with the mast's other materials. |
| m3 | `Runtime/Feel/RelayFx.cs:527, 568` | `ShowOpen` and the segment flash need `Phase == Approach`. Now that D198 invites splicing in waves 1 to 3, a last splice there gets no payoff beat. | Allow the Waves phase too, with wording that the terminal opens at wave 4's clear. |
| m4 | `Sim/RaidRelays.cs:476-515, 536` | The plan is fixed at the wave-4 clear, from slot 0. After an out-of-order splice the guide stays on the planned next relay, which can point back across the map. Shares are indexed by leg count, not by relay. In co-op, pilot 2's NEXT RELAY can name a relay that is near pilot 1. | Re-plan at each splice from the splicer's position (3 relays means 6 orders). |
| m5 | `Sim/RaidRelays.cs:91, 594-603` | `trailOrder`, `trailLeg` and `trailShares` are not in `HashRelays`. A divergence would only show later, through scrap positions. | Hash them at the next golden re-record. |
| m6 | `Sim/RaidRelays.cs:99, 130-147` | `initRelays` is lazy (the `Relays` getter can run it from a view) and now writes `District.Immune`. It is safe today because nothing breaks before tick 1. This is the same fragility as vault review R4. | Call it eagerly from the constructor, next to `initHazards`. |
| m7 | `Sim/RaidRelays.cs:153` | EX-1 fix (a) named the jet cell. A Roof relay's jet cell floor is not made immune. | Confirm both maps' jet cells are Ground, or add them. |
| m8 | `foundry.json` hazards H1 `[194,86,206,100]` and H7 `[212,84,228,96]` | The pools now lie 14-18 m in plan from their triggers (218,18,88) and (221,9,76). `ConvoyHazardTells.PlaceSheet` draws the slag sheet from the trigger to the pool centre, so it slants at about 45 degrees and may pass through walls, which weakens the cause-and-effect read. | Check in a capture, or move the triggers. Consider a lint that limits the trigger-to-pool distance in plan. |
| m9 | GF-5 | Game-feel asked for at least 1 cube per 15 m. Splitting the same total by length keeps the total but long legs can still thin out. | Log cubes per metre per leg in the Explicit tour test, and take it to game-feel. |
| m10 | `Sim/District.cs:279` | Every Uplink raid now runs the Immune pre-pass over all chunks on each `Break` (the 768 x 512 Undercity). | Measure Settle in the perf trace. |
| m11 | `Runtime/HlHud.cs:1438-1440`; `Runtime/Dressing/Kit/FoundryHeroes.Furnace.cs:38, 44` | Stale comments: "in the approach, until min(placed, 2)", and furnace heights 48/53/70 (now 55/60/77). | Update the comments. |
| m12 | `Runtime/Dressing/Kit/FoundryHeroes.cs` `Build(worksPalette = false)` | The pins and most tests build a palette the game never shows; only `TheWorks_WearSootRustAndGunmetal...` covers the live path. | Accept this, or pin the live path as well. |

## Retired and re-pinned tests: does any hide a regression?

- **Gas main** (`HardlightFoundryIndustryTests.cs:100`): honest. `SpotX` scans each module at 1 m steps and finds no street floor under the main, which proves there is no gap. The new branch then asserts the column is solid, and the walk lint covers routing. One weakness: X0+3 may land on a cradle, so the solid check adds little. Not a hidden regression.
- **Landmark lip / StructureSim lip x2**: the retirement is correct (no generated maps). The new authored-bridge test checks the K7 joint (1-3 m) and that no lip is drawn. Fine.
- **District grid** (`HardlightFoundryDistrictTests.cs`): it now compares against `AuthoredMap.Build(foundry.json)`. That proves the raid uses the authored map, but it cannot catch a bad map; GridHash in FoundryMapBakeTests does that. Fine.
- **Walk tops > 45** (was > 50): justified by M4's 49 solid pieces. A pin of `== 49` would catch losses better.
- **97a15e11** (4 FoundryGen sweeps ignored, mesh cap 12 to 13 MiB): fine. The cap rise is view-only and noted.
- **Chimney sight exception dropped** (5920c5ca, H1 narrowed): plausible, since the test still asserts each part is in sight from 2 of its 3 points.

## Map edits against the lints

The posts move (site 0 at 176,64, about 29 m from support 173,93) is covered by the new hearing lint; site 1's post at 226,78 is covered by `Site1sCharge_..._AndThePostedGroundGuardBurns`. The plank `CatwalkPlank` joins the CraneGate obstacles. The gate in the north wall at 54-66 x z 453 has a lintel at y 10. The GF-6 pad and the plank sit outside or inside the catwalk relay's column as the exploit-hunter described (the plank, z 44-54, is outside the 41-43 column). The gantry step (262-274, z 359-361) is outside the Under relay's column. The commits report the lints green (89/89); I did not rerun them. I found no lint breach by reading. See m8 for the hazard pools.

## Furnace (56bd804b, 0d8ad146, 7aba8300)

View only. The K25 exception is recorded in city-planning.md s13 with kr0's card, and the shader change is night-gated. The art bible row is kr0's pick. No Sim and no Unity-in-Sim. Only the stale comments in m11.

## Open questions for kr0 (if M3 is not settled by the gdd-keeper)

- GF-4: the trail and guide follow a tour planned once at the wave-4 clear, not the nearest next relay. Keep it, or re-plan at each splice (m4)?
- D199's reach (M1): should a relay spot also hold up everything attached to it (whole buildings, the overpass deck), or only its own column?
