# Review: Undercity ads takeover slice 2, sub-slice 7 (7a + 7b, ad placement) (2026-12-06)

Reviewer, one round (kr0 2026-11-23). Branch `uc-adsites`, `git diff origin/main...HEAD` (6 commits, merge base e8a8fc6be, after c8b29aafb). Checked against BOARD.md plan 7a/7b, visual plan section 3, the audit `design/reports/2026-12-06-undercity-ad-audit.md` and the captures `art/hardlight/playtest/2026-12-06-ad-placement/`. No Unity tests re-run; the builder's results were read from the hand-off.

**Determinism and co-op:** nothing found. No file under `Sim/`, `Gen/` or `Net/` changed. Only Foundry and interiors code in `Sim/`, `Gen/` or `Net/` reads `ext` (grep), so `ext.ads` is view only. Screen `Look` is the file order, so both peers build the same 61 screens and seeds from the same file, and `HlBuild.MapTag` refuses a peer whose file differs. `Billboards.Place` now reads the map file too: same file, same boards on both peers.

## Must-fix (newest first)

1. **7b, verifier: the takeover was not re-run after the rebase.** `KrewTakeover` passed 22/22 before the rebase onto c8b29aafb. That commit and 7b both edit `UndercityLandmark.Screens.cs`, and that commit also added per-shape restored faces chosen by screen aspect. The new 12 x 3 `wall_u` screens are UltraWide, which has no restored face of its own. Run `utest --changed` on the rebased tree for HardlightKrewTakeoverTests (24), KrewTakeoverFeel, HoloAds, AdLogic, Landmark and AdScreens.
2. **7b: the site's `fac` is dropped.** `UndercityAdScreens.Plan` never reads `AdSite.Fac`. `PlanFaces` still takes the family from `FamilyOf(look)` (`look % 3 == 2` means State). In file order, the State sites (av-1w, the av-*c corners, av-8w, av-11w, pod-1w, pod-2w) mostly get megacorp faces, and every third corp site gets State faces. That breaks "a street says whose street it is", and the 9/44 faction split in the audit has no effect in the game.
   - **Fix:** carry the faction on `UndercityLandmark.Screen` and use it in `PlanFaces`.
   - **Test:** every `state` site shows State faces only, and every `corp` site Megacorp faces only.
3. **7a: heights are counted from grid row 0, not from the floor.** The street's floor top is y 1: masts stand at y 1 on a solid row 0, and the old `TryScreen` used `1 + low`. So the six `y=8` sites are 7 m over the street, under the plan's 8 m: av-6w, x4-5w, z87-8w, z195-1w, z301-5w and pod-2w. pod-1w and pod-2w may be lower still if they face the raised podium deck.
   - **Fix:** `Geometry` measures the bottom over the floor cell in front of the board. The sim-tier test `WallAndCornerBoardsStartEightToFourteenMetresUp` and the AdLogic test `..._AndWallScreensStartEightToFourteenUp` use that measure. Raise the sites that fail.
4. **7a: all 8 masts face across their street and stand back from the kerb.**
   - **Facing:** z87-2m, z87-4m, z87-6m, z301-2m, z301-4m and z301-6m face dir 2, z195-7m dir 3 and x4-7m dir 0, all at right angles to their street. Visual plan section 3: "normal along the street axis beats a wall that only faces across". A free-standing mast has no wall to excuse it. 7b deleted the test that held the old route masts to this (`RouteMasts_StandOnTheKerb_AndFaceAlongTheStreet`).
   - **Kerb distance:** every footing is 13.5 m off the axis: 3.5 m past the 20 m street edge, 5.5 m outside the lane. The plan's test asks for 3 m or less from a kerb, but the code allows 5 to 8 m outside the lane (`MastOutLo/Hi`), which is 3 to 6 m past the kerb.
   - **Fix:** face each mast along its street toward the approach. Put the footing on the 13 m line, which is 3 m past the kerb and 5 m outside the lane, so it meets both rules. Tighten `MastOutHi` to match and add a facing test.

## Minor (into the next slice's plan)

- **No wall board faces along its street.** None of the 31 arterial wall sites (avenue, x440, z87, z195, z301, z408) faces along its street, and no arterial has an end-wall site. Candidates: the podium-side wall closing z87 to z408 near x 515, and the ends of x440 and the avenue. Only the 8 small corner wraps face along, at 18 m² each, under the large-board size.
  - **What the captures show:** the before and after frames are nearly the same at a1, a2, r3 and e5. Boards read only at grazing angles or sit above the frame, as with a10's BEER board, clipped top-left. a11's corner wrap reads best.
  - **Next slice:** a large end-wall board per arterial, a test that counts the along-facing share, and the city-planner pass.
- **Seen from the chase camera (open for kr0):** boards 8 to 14 m up within about 30 m of the mech sit above the frame. They read only from 40 m or more and on corners. This is not a rule break, since the plan says the camera does not place ads. Ask kr0 whether the framing or the band should move.
- **Window and door runs are not checked.** The visual plan says no board over a window run, but the kit's windows are not in the voxel grid. a10's board sits over a window column. Give it to visual-critic.
- **The wayfinding signs point nowhere.**
  - **No arrows:** the plates carry a word only.
  - **Words not near their places:** METRO is at z 72 and z 314, HOSPITAL at z 264 and STATION at z 218, but the hospital and metro station are in the east Uplink area.
  - **The plan's Player moment** says the signs "tell you where the metro and the podium are".
  - **Next slice:** add an arrow glyph, or pick each word by the nearest real place.
  - **Still owed:** the narrative-consistency review and the native-reader Chinese check (each zh line is marked `native-reader-needed`).
- **Specialist reports are missing.** The plan names city-planner, visual-critic and narrative-consistency, and `feedback/synthetic/` has no report from any of them for this slice.
- **Scope:** the plan put `firstlight.json` out of scope, but it was recropped with 13 sites. That was needed, because without it 7b would leave First Light with no screens. No check reproduces `firstlight.json` byte for byte; add `firstlight_crop.py` to `undercity-compose-check.mjs`.
- **HardlightBoardsTests pins:** this change moves placements (the seed 4 pole), and the pins were left red with the new values in the audit. kr0's rule is that a red is fixed or deleted with a reason. Route it to the pin owner (the QA thread) under Open questions.
- **Facing rule vs Billboards:** the 40 m facing rule between sites and `Billboards.Place` boards is not checked. A State board can face a site, as the audit's 254,226 case did before the move. This also covers audit open item 2 (faction mix).
- **Takeover slot headroom:** 61 of the 64 slots are used. The next pass (roof boards) will overflow, and screens past 64 silently lose the takeover. Plan the cap before the roof pass.
- **Docs:** TDD section 9 (night draw-call budget) is not updated for +2 draws at c2 and +25.8k triangles. The plan's "Both: docs" line asks for it, and slice 8 may cover it.
- **Code nits:**
  - `UndercityAdScreens.Plan` builds `at` with two identical branches (`alongZ ? ... : ...`).
  - A wayfinding plate stands 1 m off the voxel pillar (`PierOut`), which is right on the drawn pier but floats if the kit view is off. Its comment cites the 0.3 m proud rule.
