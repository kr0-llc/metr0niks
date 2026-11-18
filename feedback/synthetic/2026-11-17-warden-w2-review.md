# Reviewer: Warden W2 (mesh rig and crab gait), round 1

2026-11-17. Diff `7960f4b8..HEAD` on `claude/sweet-lalande-166277` (4 tech-artist commits). Read against the BOARD Warden plan (W2 bullet, Tests "View", Claims, fun criterion f), the W2 tech-artist note, GDD-D133, canon `art/characters/warden/canon/turnaround-v1.jpg` and `art/hardlight/meshes/warden/warden.rig.json`. Unity was not run. `npm test` passes. Nothing changed under `Hardlight/Sim/`, `Core/` or `EnemyViewRoster.cs`. W2 ports no sim rule, so there is nothing to compare with `tests/reference-sim/sim.js`.

**Verdict: changes requested.** The math is right. Four must-fix items: a test that was silently disabled, slip that no test covers, a joint test that is too loose, and W2 pose features that were not built.

## What I checked and found correct

- **glTF to Unity flip.** A point becomes (-x, y, z) and a rotation becomes (x, -y, -z, w). Reflecting a rotation's axis as a pseudovector gives exactly this. A part's local mirror commutes with the flip. `Local()` flips, then mirrors, then scales. The `_r` parts sit at Unity -X, which is the Warden's own left, because glTF's right is -X. `SideX` and `SwingStart {0, .75, .5, .25}` therefore give LF, RH, RF, LH as the plan asks.
- **`TwoBone.Solve` / `Rotations`.**
  - The law of cosines is right.
  - The clamp is `|l1-l2|+1e-4 .. l1+l2-1e-4`.
  - A posed tip is `mid + dL(c0-b0) = end`, and the knee pivot is `a0 + dU(b0-a0) = mid`, so both are seated by construction.
  - The bend normal from `cross(u1, l1)` agrees with the rest normal because the pole sits on the rest bend side.
- **`ProcGait.Drift`.** I re-derived it: the body path is `B = (ux C + uz S, -ux S + uz C)`, and the point in the new frame is `R(-kσ)(h - B)`, which reduces to the code's `x -= ux C - uz S; z -= ux S + uz C`. The small-angle series is right. The stance mapping `σ = (T-0.5)·Duty·Stride` holds a foot fixed in the world for a constant twist. Lift-off and touch-down points match the stance ends.
- **Hull lean.**
  - `Euler(pitch, 0, roll)`: positive Z raises +X, so a lifted -X leg rolls the hull toward it.
  - Positive X pitch drops the nose, toward a lifted front leg.
  - The stomp's `-StompPitch` about +X raises the nose, pivoting on the rear hips.
- **`Apply`.** It converts hull-frame poses to parent-local correctly (pivots carry no scale; the seat holds scale and mirror). The rig test checks this at rest, where the lower legs have a non-identity parent rotation, so a conversion bug would show.
- **Purity of input.** `Evaluate(in, rest, pose)` writes all 17 parts, plus Target, Tip, Stance and LegT. No reads of the sim, the engine clock or history.
- **Per-frame allocations.** None found. `Evaluate` and `Apply` work in place. The lab clip lambdas capture nothing. `Ready` iterates an array.
- **D133 numbers met.** Height 22 m. Hull width 26.3 m (D133: 26). Belly 8.6 m up (D133: 8).

## Must-fix

1. **`unity/Assets/Hardlight/Tests/Lab/LabShowroomTests.cs:40`: the Tripo-part count assertion is commented out.** The new `// Breaker, drone, ...` comment runs into `Assert.That(parts, Is.EqualTo(...))` on the same line, so that check is dead.
   - **Do:** put the comment on its own line and restore the assertion.
2. **Slip at every gait transition is untested and large.**
   - **Where:** `WardenGait.cs:82-84`. `u` and `k` are the instantaneous velocity direction, scaled by `move`.
   - **What is fine:** above 0.4 m/s, speed changes do not slip, because the gait is driven by travel.
   - **What slips:**
     - A stop: the `move` fade slides every planted foot back to `Home`, up to `half = 2.25 m`, while the body moves about 0.2 m.
     - Walk to turn-in-place, walk to crab, and walk to back-up: the planted feet rotate to new Drift positions.
   - **The test misses this:** `PlantedFeet_SlipUnderTenCentimetres` (`HardlightWardenViewTests.cs:150-186`) only runs steady twists, so it would pass while every stop slides the feet about 2 m. Fun criterion (f), "no visible foot slide", will fail in the raid, where the Warden stops for claws and the stomp.
   - **Do:**
     - Add slip tests for stop and start (1.5 to 0 m/s over a 0.5 s and a 1 s ramp), walk to turn, and walk to crab, each with a stated budget.
     - Then pick a mitigation. Options: on a stop, let stance feet hold and only swing feet return; or let the fade drive the cycle to an all-down phase. Either needs a caller-held settle value or a pure "stop travel" input.
3. **`HardlightWardenViewTests.cs:204`: the seating tolerance is `CupR * Mpu`, about 0.7 to 0.9 m for the hips and knees.** A joint 80 cm out of its cup passes.
   - **Do:** tighten it to `(CupR - BallR) * Mpu + 0.01` or a flat 0.02 m.
   - **Do:** add the check this test cannot make by construction: the hips' upper-leg axis must stay within a cone around the hull cup axis (`hull.cups.hip_f/hip_r.axis` in the rig json). The rig's `clearance_to_hull` is 0.0005 to 0.0014 units, about 1 to 4 cm at rest, so any knee motion risks the upper leg cutting into the hull.
4. **W2 pose features are missing from the gait.**
   - **What the plan asks:** the W2 bullet asks for broken legs that drag and a 6-degree hull list toward them, stack recoil of 0.6 m per shell, the belly hatch, eye glow while weak, seated riders, and feet planted on the voxel floor.
   - **What was built:** `WardenGaitInput` (`WardenGait.cs:6-18`) has no input for any of these, and every foot targets y 0. The BOARD note moves them to "W1 WardenView owes the caller side". Drag, list, recoil, the hatch and the per-foot floor height are pose functions and belong in this pure gait; the caller only reads the sim.
   - **Do:** add a per-leg broken weight and the list, a stack recoil weight (per stack, or one), a hatch weight, and a per-foot ground height in the root frame. Test each one. Or have the coordinator re-plan the split on the BOARD and let the BOARD say so.

## Should-fix

5. **The phase source contradicts the plan.**
   - **Where:** `WardenGait.cs:8-9` says the caller integrates `TravelRate`.
   - **What the plan says:** "phase from the sim's distance walked" and "pose pure of the snapshot".
   - **Why it matters:** a view-side integral of a smoothed velocity depends on frame rate, so two co-op machines show different leg phases.
   - **Do:** define `Travel` as the sim's walked distance plus `TurnRadius × |sim heading turned|`, both accumulated per tick in the snapshot. That is one more field for W1; ask the implementer.
   - **Do:** add the plan's missing "two rigs agree" test: two `WardenRig`s fed the same inputs give the same transforms.
6. **The plan's View test "feet within 1.5 m of the sim's leg ends" cannot be written yet,** and is at risk.
   - **The numbers:** the rig's footprint is 22 by 18 m (`StanceOut = 0`, `WardenGait.cs:49`). GDD-D133 says feet on a 32 by 24 m footprint. If W1 bakes D133's offsets, the feet sit about 5 m off.
   - **Do:** settle this before W1, either by changing D133 to the canon rig or by widening the stance (which bends the legs away from the canon turnaround). It goes under Open questions for the architect and kr0.
   - **Also:** fun criterion (b) needs the footprint to be at least twice the Juggernaut's, so measure that against 22 by 18.
7. **Untested reach outside the walk.** `reach` is asserted only for planted feet at the walk. The stomp (`home + (0, 4, 1.5)` while the hull pitches 16 degrees) and the collapse (splay x1.25 to a hull at 0.3 m) can clamp silently.
   - **Do:** assert the tip-to-target distance at `Stomp = 1` and `Collapse = 1`.
8. **The claws can swing into the hull.** With every weight at 1 (`PoseInputs`), the arm's raise is `25 + 30 + 70 = 125` degrees (`WardenGait.cs:158`), and nothing checks it against the hull.
   - **Do:** either clamp the summed raise or add a clip check.
9. **Stance flags are wrong at a standstill (`WardenGait.cs:108`).** At `move = 0`, one leg still reports `Stance = false` while its foot is on the ground. W3 footfall dust and thuds keyed on stance changes would fire while the Warden stands still.
   - **Do:** report all four feet down when `move` is about 0, or expose `move`.
10. **Claims and BOARD.**
    - The diff touches files the BOARD W2 claims do not list: `Hardlight/Lab/{LabAnim,LabPanel,ShowroomApp,ShowroomCatalogue}.cs`, `Tests/Lab/LabShowroomTests.cs`, `Resources/HlMeshRefs.asset` and `Art/Meshes/Tex/warden-*.jpg`. The brief allowed a gated preview, but these need to be added to the Claims line.
    - The W2 note was inserted at `BOARD.md:340`, inside the older Juggernaut/extraction plan. Move it under "Warden, the Uplink boss: plan".
11. **The TDD is not updated.** `design/prototypes/hardlight-tdd.md` has no W2 rendering and animation row (the new `Runtime/Anim` helpers, purity, the 6 meshes and about 126k triangles). It is the architect's claim; it stays open until written.
12. **The rider position differs between GDD-D133 and the rig.** D133 puts the riders "at the front corners". The rig sockets are at mid-sides (`z -0.01`), which matches the canon turnaround's front and side views. The architect should reword D133 or move the sockets; the canon art favours the rig.

## Nits

- **Mutable tunables.** `WardenGait.cs:43-57` are `public static` fields. Purity depends on nobody writing them. Make them `const` or `readonly`, or mark them as lab tunables.
- **Comments that overclaim.**
  - `WardenGait.cs:36` says "same pose on any machine". `Mathf` trig on floats does not guarantee that. Harmless in a view, but do not let the claim travel into `Sim/`.
  - `TwoBone.cs:36-37` says "normal kept on the same side". No such check exists; it holds only because the pole is on the rest side.
- **NaN input.** `Velocity` or `TurnRate` NaN still produce a NaN pose, because `Clamp01(NaN)` returns NaN. Only `Travel` is guarded.
- **Leaked materials.**
  - `LabAnim.Spawn`, through `TripoKit.MakeMaterial`, creates 6 materials per spawn and never destroys them.
  - The test `Build` (`HardlightWardenViewTests.cs:83`) leaks its materials the same way.
- **Lab walk clip.** It rescales travel by about 1.1% to close the loop, which makes about 5 cm of planted slip in the preview. Fine, but note it so nobody mistakes it for a gait bug.

## Captures (`art/hardlight/playtest/warden/w2-*.jpg`)

- **Labels.**
  - `w2-walk-side-40m` is a true flank view. I checked it against `renders/warden-hull-views.png`: the rail and the grille are on the hull's side. Correctly labelled.
  - In `w2-stomp-rear-40m`, "rear" means the rear-up pose; the view is a three-quarter flank. Renaming it `stomp-rearup` would avoid confusion.
  - The showroom grey capture is labelled honestly.
- **"40m" cannot be confirmed from the stills.** The 22 m Warden fills about 70% of the frame height, which implies about 27 m at a 60-degree vertical FOV. The verifier should record the camera distance and FOV; criterion (a) depends on a real 40 m.
- **Criterion (f) cannot be shown with stills.** The verifier needs a side frame strip over one cycle (8 frames or more, with a ground mark under each planted foot), and the same for a stop.
- **Against the canon turnaround.**
  - Matches: the silhouette, the eye cluster and teeth, the stacks, the claws under the front, and the spiked lower legs.
  - Does not match: InkLit's facade grid shows as blue lines on the hull and the leg blades in every raid-look capture (tech-artist look fix, already noted as open). The riders are absent, as expected for W2.

## Open after round 1

Items 1 to 4 go back to the tech-artist. Items 5 and 6 need the implementer (the snapshot field) and the architect (the footprint, D133's rider wording, the TDD row). Round 2 should re-check items 1 to 4, 7, 8 and 10.

# Round 2 (2026-11-17, commits c8835fca and 09f03af2)

Read against the code and tests, not the BOARD note. `git diff 7960f4b8..HEAD` still touches nothing in `Hardlight/Sim/`, `Core/` or `EnemyViewRoster.cs`. Unity was not run by me.

**Verdict: pass.** The open items below go to the BOARD and the architect, not back to the tech-artist.

## Round 1 items

1. **Lab assertion: fixed.** `LabShowroomTests.cs`: the comment is on its own line and both asserts run.
2. **Slip across transitions: fixed and tested.**
   - **The fix:** a caller-held `WardenFeet` (`WardenGait.cs:30-40`) pins each planted foot in the world (`:142`). A swing foot is set down where it is when the body stops (`:166-171`) and resumes from `SwingFrom`. A touch-down is interpolated to the exact touch-down travel (`:143-150`), so frame rate does not move it.
   - **The test:** `PlantedFeet_HoldAcrossStopsStartsAndModeSwitches` integrates the sim side at 600 Hz, plays it at 30 fps and measures world slip of the solved tip under 0.1 m and reach under 0.05 m. It covers stop and start over 0.5 s and 1 s, walk to turn, walk to crab, walk to back-up, and a chained walk, stop, turn, crab. A broken hold would fail it.
   - **Still pure without feet:** `Evaluate` with no `WardenFeet` is still pure; the old steady test stays.
3. **Seating: fixed.**
   - The tolerance is now 0.02 m (`SeatTol`).
   - New `UpperLegs_StayInTheirHipCupCones` is a 100-degree regression envelope; the measured worst is 96.8.
   - New `UpperLegs_DoNotCutIntoTheHull_AtTheirHighestPoses` uses a generalised winding number against the hull mesh's triangles, with a 0.1 m graze limit and a 0.093 m measured worst.
   - The new knee ceiling is `TwoBone.Solve(..., ceilingY, away)`. I checked the circle math: the height on the circle is `c.y + hA cos(f - f0)`, the boundary angles are `f0 ± acos(q)`, and it falls back to the lowest point when `q <= -1`. `SolvePrefer` maximises `k·prefer` on the circle and returns the rest knee at the rest target. Both are correct.
4. **Missing pose features: partly fixed, rest re-assigned.**
   - **Built and tested:** `Broken` per leg (drag on the floor, no lift, not stance, 6-degree list toward that corner; I checked the axis sign) and `Ground` per foot (standing and planted).
   - **Re-assigned:** stack recoil, the belly hatch, eye glow and seated riders. The reason holds: stacks and hatch are inside the one hull mesh, the eye is a material, and riders need `SniperView`.
   - **Still open:** the plan's W2 bullet still lists those four. The architect or coordinator should move them into the W1 and W3 bullets so they are not lost (Open).
7. **Reach in poses: fixed.** `StompAndCollapse_FeetReachTheirTargets` covers full and half stomp and collapse, walking and standing, under 0.05 m.
8. **Claws into the hull: fixed.** The raise is clamped at `ClawRaiseMax = 75` (`:243`). `Claws_NeverSwingIntoTheHull` checks the palm, the pincer pivots and the pincer tips against the hull's bounding box over every weight combination at 3 clock times. It is a coarse box, but the right check for a front-hung claw.
9. **Stance at a standstill: fixed.**
   - `Stance = (leg.Stance || standing) && b < 0.5` (`:184`), and `pose.Move` is exposed.
   - `Standstill_AllFourFeetAreDown_AndTheWalkHasThree` checks it.
10. **Claims and BOARD: partly fixed.**
    - Fixed: the note moved under the Warden plan, and it lists the extra files.
    - Not fixed: the plan's **Claims** line was not updated. Add `Hardlight/Lab/{LabAnim,LabPanel,ShowroomApp,ShowroomCatalogue}.cs`, `Tests/Lab/LabShowroomTests.cs`, `Resources/HlMeshRefs.asset` and `Art/Meshes/Tex/warden-*.jpg` to the tech-artist's claims when the BOARD is next updated. This is small and does not block.

## Round 1 nits

All fixed:
- The tunables are documented as lab-only, and `StandMove` and `ClawRaiseMax` are `const`.
- The overclaiming comments were corrected (`WardenGait.cs:58-62`, `TwoBone.Rotations` doc).
- NaN `Velocity`, `TurnRate`, `Time`, `Heading`, `Broken` and `Ground` are guarded and tested.
- Materials are freed in `LabAnim.Despawn` and the test `Destroy`.
- The lab loop comment notes the 1% rescale.

Per-frame allocations: still none in `Evaluate` and `Apply`.

## New, round 2 (nits, no block)

- **The hull cut test only measures the first few inside vertices.** `HardlightWardenViewTests.cs:503` measures depth for only the first 6 inside strut vertices, so a deeper vertex later in the list would be missed.
  - **Do:** measure all inside samples (it is a test, so cost is fine), or also fail on an inside count above a set number.
- **A swing can pop after a long stop.** At `WardenGait.cs:154`, a foot held while standing does not update `SwingFrom`. If travel creeps while the Warden stands and the leg's phase passes from stance into swing, `SwingFrom` stays 0. On restart the foot jumps `SwingEase(leg.T)` of the way to its target in one frame. This only matters if the sim's travel can creep at a standstill.
  - **Do:** set `SwingFrom = leg.T` in that branch when `!leg.Stance`.
- **A visual risk to watch.** A strut swings up to 97 degrees off its cup axis after a switch to back-up. The test shows it only grazes, but it may read oddly up close. Game-feel or the playtester should look at it in a back-up capture.
- **The strip's planted-foot markers are hard to see.** In `w2-strip-walk-cycle-and-stop-side-d45-fov50.jpg` the pink discs are barely visible at strip scale. Larger discs or a close crop of the feet band would help game-feel judge criterion (f). The test is the stronger evidence.

## Captures (round 2)

- **Names:** they now carry the camera distance and FOV: `d40-fov50`, and `d45-fov50` for the strip.
- **The strip:** it is a true flank view. The hull moves about 7% of the tile width over 3.5 s, which matches 5 m at 45 m, so the camera is fixed and the walk is real.
- **The gait in the strip:**
  - Three feet are down in each walk frame, with a clear lift-off and reach.
  - The stopped frames at 5.0 s and 6.5 s are identical: no settle slide.
- **The collapse capture:** it reads as a set piece. The belly is down, the legs are splayed flat and the claws rest on the floor.
- **Against canon:** it still matches the turnaround. The InkLit grid on the hull is unchanged (open, tech-artist look).

## Open for the BOARD and the architect (not W2 blockers)

- The footprint is 22 by 18 m (rig) against D133's 32 by 24 m. This blocks W1's test "feet within 1.5 m of the sim's leg ends", so settle it before W1.
- D133 says the riders are at the front corners; the rig puts them mid-side.
- `hardlight-tdd.md` needs a W2 row. It should cover the `Runtime/Anim` helpers, `WardenFeet` as caller-held view state, the snapshot fields W1 owes (Travel = walked + 14 m x |heading turned|, Position, Heading, body Velocity, TurnRate, Broken, Ground), and about 126k triangles.
- Move stack recoil, the hatch, eye glow and seated riders from the W2 bullet into W1 and W3.
- Add the extra preview and import files to the Claims line.
