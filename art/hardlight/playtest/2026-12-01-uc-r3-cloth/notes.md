# uc-r3-cloth (seed 4242, night, noday: a8 a9 c6 r7 a5)

Rule (kr0 2026-12-01): side-lane cloth hangs 9.5 m clear (absolute y 10.5 on the 1 m floor), lowest point counts (garments 1.1 m, tarp drop x1.1, sag).
- UndercityPlan.Street.cs: new ClothLow = 10.5; cloth `lo` = ClothLow + sag + drop*1.1 + hang + 0.05 (was HangLow 12 + ... + 0.2); tie margin under the wall top 0.7 -> 0.5; ClothRows 3 -> 1 (every row of a cloth lane is a candidate).
- UndercityPlan.cs: LaundryGap 30 -> 14 m (the gap rule now does the thinning; candidates are ~10 lanes). Arterials, market, wires, lights, swags unchanged.
- Result: 8 spans on seed 4242 (4 laundry, 4 tarps), 8 on seeds 7 and 99. Lowest point 9.5 m clear (test).
- Tests: W1StreetTests 20/20 (new R3_ClothHangs9_5mClearAndCountsOnOtherSeeds; Fix_Cloth... now 8 to 14; C2 and A1 floors use ClothLow), ClutterCuts 10/10, LookTests Overhead rule 1/1 (floor for cloth = ClothLow).
- Draw calls before (uc-w2-final) -> after: r7 1197->1198, c6 1354->1356, a5 1229->1231, a8 517->517, a9 541->541. Tris +0.1%.
- Frames: a8 (looking up) shows two taut wires with small faded garments (grey, blue) hung high between the tall walls; dark at night but cloth-shaped. a9 shows the tarp wire. r7, c6, a5 are arterial/plaza poses and carry no cloth by design (side lanes only). The harness has no station over the new spots (146,60..74; 46,136; 126,125; 277,255; 278,363; 82,378), so those are not yet seen by eye.
- Housekeeping: worktree HardlightHudTests.cs was committed broken (comment swallowed code, compile error); I took main's fixed copy of that one file so the Editor would compile.
