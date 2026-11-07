# Review: Showcase Street fix pass (56b603b), round 1

Nov 7, 2026 · reviewer (synthetic, read cold) · diff `git diff -M db481e3..56b603b` · against `feedback/synthetic/city-planner/2026-11-07-metro-lab-showcase.md` (H1, H3, M1 to M6), `feedback/synthetic/game-feel/2026-11-07-metro-lab-showcase-build.md` (GF-1 to GF-7), BOARD Slice 3 implementer note, `design/city-planning.md` sections 2, 4, 8, `design/prototypes/metrolab-tdd.md` sections 4 and 7. Captures `art/metro-lab/showcase-fix-*.png` (9), canon `uplink-tower-v1.jpg`. `npm test` exit 0 (metrolab layering and manifest check pass). No Unity run.

## Verdict

Most findings are really fixed and tested. H1 portals match section 2's numbers (72 wide, 64 deep, wall 64 = deck top 40 + 24, opening 830..846 = 16 m, lintel at 56 = 16 m clear, solid under the deck, sign on the face, pillars removed inside). H3 backdrop stays out of every slot (16 m), the 816..864 corridor and the base ring (1488..1808, -292..28 matches the 64 m ring; the 128 m cap keeps the 192 m base spire 64 m over everything). Spire, HQ blade, market and GF-1, GF-3, GF-4, GF-5, GF-7 hold. Zero edits under `Assets/Hardlight`, `Assets/Core` and `Assets/FrameMech`. Only `MetroShowcaseTests` and `ShowcasePlayTests` changed among tests, so the city's goldens are untouched. The `MetroChunks` market condition and both new `MetroMesh.Skyline` branches open with `p.Gallery != null`. The marker re-drop is right: `MetroCamera.LookFrom` sets the transform at once, `Begin()` runs inside the first `Frame()`, and `PlaceMarker` now runs after it.

Seven items block Done. They are listed newest problem first.

## Findings (newest problem first)

**R1 must-fix. Tall-row eye shots are blocked by other rows, and no test checks for it.** `ShowcaseShots.Eye` puts a tall row's eye at `FaceX - min(1.2 h, 400)` in the near lane. `TallRows_ShowTheWholeBuilding...` checks only angles, not line of sight.
- `showcase-fix-crown.png`: the eye at x 1304 looks through the HQ blade (1568..1664), which hides the Crown's lower half and its 44 m base.
- `showcase-fix-hq.png`: the Crown stands right behind the HQ, so the two silhouettes merge into one shape.
- `showcase-fix-megablock.png`: the Junction hall and the Cross line deck cut across the lower half of the frame.
- Row 11 (ordinary block, h 160, FaceX 1032) puts its eye at (840, 16, z -12). That point is inside the Junction slot (808..856, -72..24) and under the station deck. It was not captured.
- Fix (implementer): for each tall row, choose the lane or side (or the east approach) where `ShowcaseInfo.Occluded(eye, point on the row)` is false at foot, mid-height and top. Add that as a test over all nine tall rows, plus a test that no eye stands under a deck or inside the Junction footprint. Capture rows 11, 15, 17, 18 and 19.

**R2 must-fix. The 6.5 m outline is out of frame on along-street eye shots (GF-6 not met).** `OutlineAt` for `Out == 0` stands 20 m ahead of an eye 16 m up. That is 38.7 degrees below the horizon, against a 25 degree half lens, and `showcase-fix-junction.png` shows no outline. On tall rows the outline is 240 to 400 m off, so it is a few pixels tall and gives no scale. The PlayMode test checks only that the outline is within 60 m of its row. Fix (implementer): place each outline inside its eye shot's frustum, feet and head both. For tall rows, place it in the near foreground. Test it with `WorldToViewportPoint` from `EyeAt`/`EyeLook` for every stop.

**R3 must-fix. The backdrop breaks section 8's open ground on the N side.** `MetroShowcase.Backdrop`/`Free` reserve only slots, lots and reserved cells. Section 8 says "x 640-760 on the N side stays open under the highway's bend". The Stage 2 interchange east leg also bends north there to a tunnel portal at the N edge. Nothing reserves either. By the code (north band 0 starts at z 52 and runs from x 576 on), blocks fill that ground, and the overview capture shows blocks there. Fix (implementer): reserve x 640..760 from the strip to the N edge, plus the east leg's corridor and portal cell. Add a test that no backdrop lot touches them.

**R4 must-fix. Floating trig in Gen while the TDD says integer maths.** `metrolab-tdd.md` section 4: "Determinism: Integer maths". Three places in `Gen/` now use double `Sin`/`Cos`/`Atan2`/`Sqrt`, and their results feed `PlanHash` and the showcase golden:
- `MetroShowcase.Bowl`, with a floored float accumulator `u += .75`.
- `ShowcaseShots.PickDX`.
- The Junction stand scan through `ShowcaseInfo.PillarInView`.

An Editor-recorded golden can drift under IL2CPP or another CPU when a cube lands on a floor boundary. Fix (implementer): make them integer (a lookup table, or fixed point). Otherwise the architect records the exception in the TDD's section 4 and in the fix-pass table. Today the TDD claim is false.

**R5 must-fix. `Stop.EyeDX`/`ShowcaseShots.PickDX` has no test.** The note says every fix has a test that fails without it. Only the golden hash covers `EyeDX`, and a golden does not check the behaviour. Fix (implementer): for every low row, assert that `PillarInView(eye, look, 20, dist-4)` is false, or that `EyeDX == 0` with a logged reason.

**R6 must-fix. Parts of M3, M4 and M5 were dropped without being listed.**
- M4's hospital fix is not built and is missing from "Not done": cross glyph in cyan on the ward face, queue canopy and gates on the podium edge.
- M3 asked for glazed walls 16 m above the deck; `GlassWall` builds 12 m.
- M5's guard posts on the podium are not built.

Fix (implementer): build them, or list each one under "Not done" on BOARD with the reason.

**R7 must-fix (architect). The rule and the prototype spec disagree.** `design/prototypes/metrolab.md` now describes the tall-row eye shot and the Crown hero at .45 x its height. `city-planning.md` section 8 "Stops" still says 48 m out, 16 m up, and that the hero pulls back until the top fits. The game-feel report gave GF-2 to the architect. Fix: the architect updates section 8 (or opens a decision row) before Done.

**N1 nit (fun). The Crown still reads as a mast.**
- `showcase-fix-hero.png`: no base, no cables, the mid-size dishes do not read, and the giant dish shows as a saucer. Its normal (40 degrees toward -z) is nearly edge-on to the hero camera, with a dot product of about -0.07.
- All five guy cables fan north, behind the tower as seen from the street. Canon cables spread all round the tower.

Consider cables on every side, a steeper tilt or a dish aimed at the hero camera, and a hero shot that frames the plinth.

**N2 nit (fun). Pillars still frame the Junction eye shot.** The Junction stop's pillar check uses a 14 degree half angle, but the lens is about 41 degrees each side horizontally. `showcase-fix-junction.png` still shows three Line 1 pillars in frame, one large in the right foreground.

**N3 nit (cost). `ShowcaseInfo.Occluded` allocates on every call.** It allocates a `List<int>` per call, and `BoxesIn` sorts and dedupes when the search spans several tiles. A 200 m box near the Crown gathers about 2,000 bowl cubes, then skips them as non-Macro. Labels refresh four times a second for the stops within 200 m, about 8 calls, so this is cheap but makes steady garbage. Reuse one static list. The 0.25 s refresh can also make labels pop while flying fast; that is acceptable.

**N4 nit. The far skyline still draws market windows.** `MetroMesh.Skyline` still calls `Lights()` for Market lots, so from beyond 320 m the market shows the window strips it lost up close. Skip Market there, behind `Gallery`.

**N5 nit. The marker re-drop change is not behind `Gallery`.** The `MetroLevelHost` re-drop affects every level. `CityLevel.Frame` and `FrameSandboxLevel.Frame` are empty and `LevelReady` has no subscribers, so for them nothing changes. `HardlightLevel.Frame` calls `Hold()`, which may move the camera, so its marker spot can shift, and no test covers it. This is fine as a behaviour fix; say so in the TDD.

**N6 nit. The city check in `FarSkyline_...` is weak.** It asserts only `cityTile.Triangles > 0`. Pin the city tile's triangle count or hash so a future edit outside `Gallery` fails.

**N7 nit. M4 asked for a 64 m threshold.** M4 asked for rows over 64 m to open differently; GF-2's 96 m was built. Rows 7 (64 m) and 16 (96 m) keep the 48 m wall-of-windows shot. Note this for the city-planner.

## Must-fix list

1. R1: give tall-row eye shots a clear line of sight; test it; capture rows 11, 15, 17, 18 and 19 (implementer).
2. R2: put the outline in every eye shot's frustum; add a frustum test (implementer).
3. R3: reserve x 640..760 N and the Stage 2 east-leg corridor and portal from the backdrop; add a test (implementer).
4. R4: use integer maths in Gen, or record the exception in TDD section 4 (implementer or architect).
5. R5: add a test for `EyeDX`/`PickDX` (implementer).
6. R6: build the M4 hospital pieces, the 16 m glass walls and the guard posts, or list each as not done on BOARD (implementer).
7. R7: the architect updates `city-planning.md` section 8 "Stops" to match the spec, or opens a decision row.
