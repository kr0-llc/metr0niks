# Review: Foundry kit slice 3, landmarks in replace mode (round 1)

Reviewer, 2026-11-20. Branch `claude/foundry-landmarks`, `git diff c5d993b1..HEAD` (commit 4d86248b). Read against `design/plans/2026-11-20-foundry-city-kit.md` (section 1 replace mode, section 2 landmark rows 8000 / 3000 / 800 and at most 8 casters, section 4 row 3), `design/city-planning.md` sections 12 and 13 (Landmarks, one a block; K7; rule 5), `art/specs/ASSET-082-foundry-landmarks.md` (status review, not canon) and the landmarks section of `art/hardlight/kit/foundry/README.md`. No reference-sim port: this is a view-only slice and `tests/reference-sim/sim.js` has no Foundry landmark rule to check against.

**Summary.** The slice does what it says: no file under `Sim/` or `Gen/` changed, `FoundryLandmarks.Place` reads the layout and the grid and writes nothing, the only grid writes are the existing `PlazaHide` / `PlazaRestore` pair (single thread, restored in a `finally`) and `Dirty` flags (not hashed), and GoldenHash 5/5 passed. Footprints, pivots, the tower scale (read back from FoundryGen's own `Cylinder` cells, which are exactly `[c-r, c+r)` so no stray voxel ring is left) and the bridge box all match the spec. The casters stop at 8 by construction (stack, 4 towers, gantry, spire top, bridge). LOD2 is never culled: `KitCatalog.LodFor` tops out at `LodNone` = 2 and the landmark falls back to an existing mesh. GovRed (`#e0283c`, the bible's canon hex) goes only on `State` pieces, and only the spire top is `State`. The spire top is flagged pending, and skipping the booth is right (see Should-fix 4). One must-fix: the assertion changed outside the claim weakens a plan rule.

## Must-fix

1. **`unity/Assets/Hardlight/Tests/HardlightFoundryKitTests.cs:1120-1122`: the skin-mode assertion is now a weakening, not a scoping.** Plan section 1 says skin mode remeshes no column. On the test seed the landmarks are always live (the GLBs are in `HlMeshRefs`), so the strict `AreEqual` branch never runs, and `Assert.Less(on.Triangles, off.Triangles)` would also pass if a skin bug hid voxels anywhere in the district. Restore the strict form by taking the landmarks out of that test, not the rule. Two ways (use the first; it follows the existing `PlazaKitOn` precedent):
   - Add `public static bool LandmarksOn = true` to `DistrictView` (checked first in `MountLandmarks`). The skin-mode test sets it false in a `try/finally` and keeps `Assert.AreEqual(off.Triangles, on.Triangles, "skin mode: no column is remeshed")` with no branch. Replace mode keeps its own coverage in `TheView_MountsEachLandmarkOverItsVoxels_...`.
   - Or compare column by column: expose a test getter for one column's triangle count. Every column outside every landmark's `Cx0..Cx1 x Cz0..Cz1` must be equal on and off; columns inside must be equal or fewer; and the sum must differ.

   This was also an edit outside the implementer's claimed files. Whoever owns `HardlightFoundryKitTests.cs` on `BOARD.md` should see the fix.

## Should-fix

1. **The hologram toggle remeshes about 80 columns twice, and draws the voxels and the mesh together for about 13 frames after the map closes** (`DistrictView.Landmarks.cs:328-333`). The Netsight map goes through `ColumnSwap` (`NetsightView.cs:40-42`), which was built so that the map "never re-meshes" (the old close cost 0.8 s). `LandmarkTick` now marks every landmark column dirty on open and on close. At `RemeshPerFrame` 6 that is about 13 frames each way, and from the Editor's 0.8 s for about 1140 columns, roughly 4 ms of each of those frames.
   - On open: the landmarks are gone from the hologram until their columns come through. That is acceptable on its own, since it hides inside the open.
   - On close: the meshes show at once while the columns still hold the landmark voxels. The tower voxels stand up to 2.5 m outside the mesh above 20 m (ASSET-082 "Known mismatches"), so the player sees a fat tower pop for about 0.2 s every time they close the map, and kr0 asked for the map to open and close fast.
   - It also delays a chunk-break remesh that lands in the same window.

   Fix (pick one): (a) preferred, and the cheapest: under the hologram, leave the landmarks mounted and give their renderers the hologram material, as `ColumnSwap` does for columns. No remesh happens, so there is no gap, no double draw and no cost. Check the look with the tech-artist. (b) Keep the hide, but show a landmark's mesh again on close only once none of its columns is `Dirty`.

2. **The break path has the same queue gap** (`DistrictView.Landmarks.cs:313-322`). The mesh hides on the event frame and the voxels come back up to `columns / 6` frames later. For a tower (up to 16 columns, competing with the break's own remeshes), that is 2 or 3 frames with no tower at all, right on the hit the juicer will want to sell. Use the same gate as Should-fix 1(b): keep the mesh drawn until its columns are clean, then hide it in the same `KitTick` (`Update` remeshes before `KitTick`, so nothing draws twice).

3. **The hologram test does not cover the real path** (`HardlightFoundryLandmarkTests.cs:226-242`). It sets `DistrictView.Override`, but the game's map uses `ColumnSwap`. Add one test that runs `new ColumnSwap().Begin(view.transform, holoMat)` and then `FoundryKitTick()`, and asserts the landmarks hide. Also assert that the kit probe is not on a landmark column (the probe move at `Landmarks.cs:259-260` has no test). Then `End()` and assert they come back.

4. **K7 is claimed in full but tested only in part** (`HardlightFoundryLandmarkTests.cs:38`, test name `K7_EachBlockHasExactlyItsLandmark...`). Section 13 "Landmarks, one a block" also names the quay gate's `state-booth` and `state-barrier`, the canyon north row's plate store crane, the east margin's tall perch gantry and the scrap yard's cranes. None of these is placed or asserted. Plan row 3 also lists "booth, crane". Skipping them is correct for a view-only slice, because the booth and the crane are S (structure) pieces. Shown with no voxels, they would break honest cover (rule 2), so they need sim voxels and a golden re-cut, like slice 4a's bridge. But the test should say so. Rename it to `K7_TheBuiltLandmarks_...`, or assert the missing list explicitly ("not yet: quay booth, plate store crane, perch gantry, scrap cranes"). Have the architect put them on `BOARD.md` as slice 3b/4b. Also reword `FoundryLandmarks.BoothSkipped` (`Landmarks.cs:42`): section 13 does name the booth's block (the quay gate, section 12 row 8). What is missing is its cell and its voxels, not a placement rule.

5. **There are two GovReds.** `DistrictView.LandmarkGovRed` is `#e0283c` (the bible's canon hex), but `HlPalette.GovRed` is `#e0263f` (`Runtime/Feel/HlPalette.cs:11`). The kit README tells the implementer to use "`#e0283c`, HlPalette.GovRed", so the README is wrong about one of them. Use one constant. If the palette's hex is the drift, raise it with the tech-artist rather than adding a third copy.

6. **`PlazaHide` cost now scales with tower volume** (`DistrictView.PlazaKit.cs:101-111`, unchanged code, new load). Each remesh of a column touching a tower hides and restores all of that tower's cells: the voxel tower is solid, so about 40k cells. That is under 0.1 ms each, so it is not urgent, but it is now on every landmark-column remesh. Filtering the hidden cells to the column plus a 1-cell border at mount would make it cheap everywhere. This is a perf note to record in `hardlight-tdd.md` section 11, not a blocker.

7. **The docs leave out the budget and make one false claim.**
   - Plan header: "as-built facts move to section 9 (rendering) and section 11 (budget table)". Section 11 has no kit or landmark row. Record the seed 4242 numbers from `TrianglesAndCasters_HoldThePlansBudget` (LOD0 / 1 / 2 totals, 7 or 8 casters).
   - The `FoundryLandmarks` summary says "never the sim's state", but it reads the live grid (`TowerSize`, `Cells`). Say "from the layout and the grid as it stands; it writes nothing".

8. **Small items.**
   - The bridge replaces any ink in its box (`Inks` null, `Landmarks.cs:104`). Set `{ Rust, Ochre }`, as FoundryGen draws them, so a later roof or cover piece in that box is never swallowed.
   - Only `ChunkBroken` is tested. Add one `ChunkFall` case: the stack's fall is Strike site 2's big moment, and it goes through `SpawnPiece`.
   - The tower's `MeasureY` comment says "at 12 m", but grid row 12 is design 11 m. Harmless; fix the comment.

## Scope

- The conveyor bridge in replace mode goes beyond plan section 1's list (stack, tower, gantry, spire top) and row 3. It is justified by ASSET-082 and slice 4a's voxels, and it is small. Note it on `BOARD.md` instead of reverting it.
- The `HardlightFoundryKitTests.cs` edit was outside the claim (Must-fix 1).

## Fun and readability risks (for the verifier's captures and game-feel)

- Replace mode puts meshes over shootable objectives: the gantry legs are Strike site 1's Support targets, and the stack is site 2's fall. Capture at 20 and 60 m to confirm that the legs and the stack read where their collision is. The spec admits the upper tower shell sits up to 2.5 m inside collision, and the stack has 1.2 m of air at its corners, so a shot can stop on air.
- The gantry portal posts (1.0 m wide, on the standable deck) have no collision. They pass rule 2 only on the "over 1 m wide" edge. If a mech walks through them on the deck, they read as fake.

## Questions for kr0

1. **The hologram:** is a brief gap acceptable, where the landmarks are missing from the Netsight map for about 0.2 s as it opens? Recommended: avoid it entirely by drawing the landmark meshes in the hologram material (Should-fix 1a), which also removes the pop on close.
2. **Slag glow on the gantry vats uses the kit amber.** Section 13 rule 5 keeps WinWarm/amber to furnace bands, windows and north lights, but section 12 gives the vats and pits a slag glow, already WinWarm in the voxels. Should slag count as WinWarm, or get its own role?
3. **`spire-top`:** it is placed, flagged pending. Should it become a section 13 id (the top of `control-spire`), or a variant of `control-spire`?
4. **The quay booth, plate store crane, perch gantry and scrap cranes** need sim voxels (S pieces, a golden re-cut). Should they be one slice after 4a, or wait?
