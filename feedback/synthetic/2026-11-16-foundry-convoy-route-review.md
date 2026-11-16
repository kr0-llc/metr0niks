# Review: Foundry slice 2b, the GDD-D132 Convoy route (round 1)

Reviewer, 2026-11-16. Branch `foundry-s2b`, diff `396ddec..2ddf15a`, Gen files only:

- `DistrictProfile.cs`, `FoundryGen.cs`, `MissionSites.cs`, `FoundryGenTests.cs`.
- The implementer's note is on BOARD (05f41e8).
- Read against design/city-planning.md section 12 as redrawn: zones, streets, the Convoy route, the Stops table, F3, F4, F7, F13 and F15.
- Also read against build plan section 3 "Route-length change", including its point (6) on the barricade, the shunt and the dock.
- Also read against the district design section 4: the stop rows, B's pod, A's roof snipers and the lift sides.

**Verdict: pass, with changes for the next touch.** Nothing in the generator is wrong or non-deterministic. Two items need a decision before slice 4 builds on this layout:

- The furnace canyons now hold fewer halls than section 12 asks.
- B's supply-pod pad sits on the truck lane.

## What I ran
- **Build:** my own scaffold (`/tmp/claude-0/rev-s2/t2`), .NET 8 Release, compiling Gen + Sim + Core (no tests) with `FoundryGenTests` and `FoundryNavMeasure`. It builds clean, and nothing outside Gen used `Gate`, `GateAt` or `MissionLayout`.
- **Default fixture** (ten seeds, cached): **42/42 pass in 33 s**. The new pins pass: grid, draw count 100, mission digest. `npm test` passes.
- **Probe** (`/tmp/claude-0/rev-s2/p2`), seeds 1 to 10, mech walk from the insertion (11 m clear, 7 m footprint). On every seed, everything below is reachable. That is **0 problems on 10 seeds**:
  - all 20 ambush pockets;
  - the ground lift pockets;
  - every stop's truck spot, controls and guard posts;
  - every metre of lanes A and B.
- **Probe, seeds 1 to 60, halls:** see finding 1.

## Findings, worst first

### 1. The canyons hold 6 to 7 foundry halls; section 12 asks for 7 to 9 (the flank shed is counted to make up the number)
- **Counts over 60 seeds (shed excluded):** 6 halls on 38 seeds, 7 on 22. The canyon rows are always 5 halls; the rest is 1 or 2 east halls. **9 never happens.**
- **How the test passes:** `TheCanyonsHoldSevenToNineHallsOffTheStreets` passes only because `F.Halls` includes the shed (`FoundryGen.cs`, flank shed block: `F.Halls.Add(r)`).
- **Dead code:** the north row's `extra` / `Pct(HallExtraPct)` branch (`FoundryGen.cs`, canyon rows loop) never runs, because the canyon street took that column. The code says so.
- **Variety:** round 2 gave hall counts 7 to 9. Now the only variety left is the second east hall.

**Fix (city-planner or architect, then implementer):**
- Either amend section 12 to "5 canyon halls, 1 or 2 east halls, the flank shed", and have the test count `F.Halls` without `F.Shed`.
- Or give the canyon rows room for a drawn 6th hall (for example, draw `HallWLo` to 36 m in row B only).
- In either case, delete the dead `extra` branch or make it reachable.

### 2. B's pod pad is on the truck lane
- **Where:** `PodPadB = (126,206)-(134,214)` (`DistrictProfile.cs`) is centred on B's lane at x 130, and the lane is x 126-134.
- **Section 12 and the district design:** they put the refuel pod pad *beside* the route on the east lane, and B's supply pod "halfway".
- **Risk:** if slice 4 lands the pod as a solid prop, it blocks the truck on B's longest leg.
- **Fix:** move it beside the lane. x 134-142 on the west road keeps it on the street, 4 m off the truck lane and inside the mechs' lane width. Then add to `TheBranchesHaveTheirPodPadSnipersAndRoofEdges` that the pad is off the 8 m truck lane, matching how F4 treats fixtures.

### 3. Some ambush pockets sit in the open, 3 m outside the lane band
- **Spacing:** `AmbushOffLo` 14 puts the nearest pockets 14 m from the centreline. The lane band plus foot is 11 m, so they are 3 m off it.
- **Seed 4 examples:**
  - Leg 2's pockets are both on the run's aprons, (268,52) and (268,80).
  - Leg 4 on A has (186,229) and (214,229), at the canyon street's edges.
- **Why it matters:** a drop that close lands in the crew's face, in full view, with no approach. The district design's six recipes (roof pincer, flank pair, ...) read better from cover.
- **Fix:** this is game-feel's call, not a rule break. Consider `AmbushOffLo` about 20, preferring a cell with a building between it and the lane. Note it for slice 4's game-feel plan.

### 4. hardlight-tdd section 4 is not updated
The commit is Gen-only, but the `FoundryGen` line in `design/prototypes/hardlight-tdd.md:65` still describes the 4-gate Convoy. Add:

- `Stop` and `StopKind`;
- `ConvoyBranchB`, fork and rejoin;
- the integer fillet arcs (`LengthMm`, `ArcMm`, `PointAt`, `FilletCutPpm`);
- the nine appended `FoundryMarkKind`s and the hookup's by-name map;
- the TDD-D39 draw order: Convoy posts now draw before the Strike sites, which is why the site digest moved.

### 5. Plan text vs the barricade: the implementer is right
Plan section 3 point (6) says "about 155 m from the rail crossing's truck spot (arc about 409 m) ... at about (388,116)", which contradicts itself:

- 155 m along the route from (330,66) lands at about x 376, only 18 m from the spur band, which fails the 30 m clear rule.
- (388,116) is 143 m along: 86 + 50 + 28 m, less two 10.3 m fillets.

`BarricadeAt` 143 keeps the architect's spot and both 30 m clears, and the test pins (388,116). **Architect:** correct the plan's numbers to 143 / 397.

### 6. Literals (low)
These numbers are still written into the code:

- the ambush offset step `o += 2`;
- the ambush shift step, which reuses `PostScanStep`;
- the 3 x 3 level test in `RoofSouth`;
- the `+2` offsets of the roof-edge marks;
- the shed's band at y 3.

All are drawing or search details. Make the ambush steps fields if game-feel tunes the pockets (finding 3).

### 7. Process note
GDD-D132 is still **Proposed**. This commit makes the D132 route the Foundry's only layout. It also fixes the order of nine new `FoundryMarkKind` members, which becomes the `MarkKind` append order at the hookup. The geometry is all T and reversible, but the enum order is not, once it is merged with `plaza`'s `MarkKind`. Keep `foundry-s2b` off main until kr0 marks D132, or merge knowing a rejection means another enum edit.

## Deviations (BOARD note), judged

| Deviation | Verdict |
| --- | --- |
| Avenue ends at x 528 on the dock (section 12: 504) | Accept (F12). City-planner: update the line. |
| Yard apron from x 430 (was 428), where the spill plaza ends | Accept. |
| East halls at (444-490, 206-250) and (520-576, 204-248) (section 12: second at z 208-256) | Accept. z 256 would stand within 2 m of the perch at (545,262), and the first hall stays 104 m from T. City-planner: write both into section 12. |
| Plate store north legs at z 323 (section 12: 325, the plaza edge) | Accept. The legs stay off the 24 m street and under the 12 m clear deck (F2 holds). |
| Shed counted as a hall | **Not accepted as a silent change:** see finding 1. |
| Refuel cache as paint | Accept for Gen. Slice 4 needs a cache prop that does not block the east lane. |
| Canyon gap max 25 (was 26) | Accept. |
| Plate store arc 814 against the table's 813 | Accept: integer rounding, and the test allows 1 m. |
| Barricade 143 (plan 150 or 155) | Accept: finding 5. |

## Checked and fine
- **Rules met:**
  - Route A is 1,276 m and B 1,416 m (+140) filleted, with exact integer arcs. Only right angles are allowed, and anything else throws. The float cross-check in F3 matches.
  - Every arc in the stop table matches to within 1 m, and stops stay out of fillets.
  - The spur is crossed twice, with the train at the run.
  - The 64 m shunt runs south and west.
  - Every plaza is clear but for its fixtures. The scale house and gantry legs stay off the lane, and the scale house carries the State red (in `StateRects`).
  - Controls are 30-45 m from the truck on standable floor, and F15 walks them within 1.6x.
  - The lane and plazas stay 90 m or more from T and off the supports, pads and pits (F7).
  - Branch B's snipers have sight lines; A has roof edges on both sides.
  - There are three lift pockets 60 degrees or more apart, one of them on a roof.
  - There are two ambush pockets a leg, one each side.
  - Guard posts sit off the lane.
- **Determinism:** all integer. `FilletCutPpm` is 429204, which is (2 - pi/2) x 10^6. No new floats, no `System.Math` trig in Gen, and no draws for pockets or marks; the posts draw on the mission stream in a fixed order.
- **Tests:** they compile against Unity's NUnit 3.5 API (same idioms as round 2). The default fixture takes 33 s in Release.
