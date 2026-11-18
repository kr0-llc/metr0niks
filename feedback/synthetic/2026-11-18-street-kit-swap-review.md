# Review: street-kit swap + wreck hulks (commit 4ad5ed4b), 2026-11-18

Verdict: **fix (small)**. I found no compile errors and no determinism breaks by reading, but one placement bug (hulk height) and two spec/test slips should be fixed. I could not run Unity; findings are from reading the diff against the surrounding code.

## Problems, newest first

1. **Wreck is checked for 2 m of headroom, not 4.4 m.** `unity/Assets/Hardlight/Runtime/Dressing/StreetProps.cs` `Spot` (about line 196): the fit loop only requires `g.Get(qx, y+2, qz) == 0`. A hulk (row Size.y 4.4) can be placed under a deck slab, awning or overhang at y+3 or y+4, and the mesh clips through it. The Avenue and Undercity bands "under the deck" are where this happens. Fix: give `Spot` a `height` argument (row.Size.y for a wreck, 2 for the rest so existing placement is unchanged) and test `y+1 .. y+ceil(height)-1` free across the span. Add a test: no voxel in the hull box for every wreck on 8 seeds.

2. **"Whole hull outside the clear disc" is off by about 0.6 m.** `PlaceWrecks` (about line 140): `clear = ExtractR + ClearDiscPad + Size.x*0.5` uses the half-length 5. The hull is 10 x 5, so its corner is hypot(5, 2.5) = 5.6 from the centre and can sit inside the 63 m disc by up to 0.6 m. Fix: use `Mathf.Sqrt(sx*sx + sz*sz)*0.5f` (5.59), and the same in `Wreck_OnlyUndercityOrAvenueBelowThePodium_OutsideTheClearDisc` (~line 465).

3. **`Glb_StreetKitMeshesAreInTheRefsWithTheirTextures` will fail until Rebuild Mesh Refs runs.** The two `*-derelict.glb` files have no `.meta` in the commit and are not in HlMeshRefs. The commit message owes this on kr0's PC. The verifier must run it before calling the suite green, and BOARD.md should list it under Open. `Place_*`, fallback-box and cap tests do not depend on it. The new `b.x` width assertion on Vending 1.7, Kiosk 3.4 and Mast 2.8 matches the README table, but it is a new assertion on imported bounds: watch it on the first run.

4. **`Place_EveryKindShowsUpOverEightSeeds` now requires a wreck, which I could not prove.** The wreck needs a wall foot in Undercity or Avenue, below `RaidGen.PodY` (20), with FreeRun >= LaneWidth+2+5 and 11 m of flat floor and wall. That is stricter than the mast (3.8 m span), which shows up today. Most likely it passes, but if seed luck fails it, widen `span` slack or loosen the test to `Greater(total over seeds, 0)` only after checking `HLPROPS Wreck N over 8 seeds` in the log. Verifier: read that log line.

5. **Low: `var with` in `Wreck_NeverMovesAnotherProp`** (~line 494). `with` is a contextual keyword in C# 9. It is legal here, but rename it to `withWrecks` so no Unity compiler version trips on it.

6. **Low: the Foundry profile has `PodY = 0`** (`Gen/DistrictProfile.cs:171`), but placement reads `RaidGen.PodY` (20), the same as the existing podium test. Wrecks are therefore not placed per profile. That matches the existing `plaza` logic, so it is not a regression. Note it in the TDD if Foundry districts ever drive `StreetProps`.

7. **Low: `HlDressing.StreetGlbOn` is a public static test hook in runtime code.** It is fine for EditMode serial tests; keep it out of shipping toggles.

## Checked and fine

- Compile: `in StreetProp p` receives a foreach variable (legal for `in`); tuple `foreach (var (h,x,y,z,dir) in cands)` matches the `(uint,int,int,int,int)` list; `out var at` leaks to the enclosing scope and no name clashes; `Variant` is a byte with `%` on int; `Object.DestroyImmediate`, `Band` (Runtime.Dressing) and `RaidGen` (fully qualified in tests) all resolve; `rows[w].Cap = 0` is legal on an array element of struct; sibling scopes for `mesh/tex/b` are fine.
- Determinism: wreck pass walks the same sorted `cands` (hash, then x/z/dir tie-break), uses `HashSet.Contains` only, no UnityEngine.Random, no Dictionary iteration, variant from the hash.
- Existing props do not move: `Spot` is a straight extraction of the old checks in the same order; wrecks go in a second pass after all others; `count` array is sized by the enum, so Wreck does not collide; `Wreck_NeverMovesAnotherProp` pins it.
- Size and cap tests: Wrecks nat (4.9/3.5/10, 4.1/4.4/10) fit row (10, 4.4, 5); GlbSlots 10 >= 8+2-1; barricade scale 1.861 on all axes; patrol 5/6.5 = 0.77 on x, y = 1; ambulance 4.3 wide (<=5); metroliner 5/6.4 x and 5/6 y (all scales in [0.5, 2], heights <= MaxHeight and >= half).
- Layering: all changes are in Runtime/Dressing, PlazaKitTable and Tests; no Sim/ or Gen/ touched; wreck is not in the trample list in both the GLB and box paths. Magenta: only the vending tint is applied; the other m3 meshes are untinted by design (README says baked violet is 40+ degrees off crew pink); the existing `CommerceTint.r < b` test still guards vending.
- Docs: `design/prototypes/hardlight-tdd.md` does not mention street props, so no TDD claim became false. The spec row and BOARD line were updated.

## Hand back to the implementer

Items 1 and 2 (code and tests), item 5 (rename). Items 3 and 4 go to the verifier.
