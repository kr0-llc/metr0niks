# Undercity ads: why 276 screens look like 62 (diagnosis, 2026-12-07)

Tech-artist review, read-only on game code. Worktree `uc-neon` (branch `claude/uc-neon`, tip 456053255). Probe: a temporary PlayMode test, loaded the same way as `UndercityCritiqueCapture` (Latest Game scene, new campaign, Uplink(1), `LevelPlan.For(4242, 1)`, seed 4242, dressing rebuilt on 4242, night on, paused). The same shoulder lens for r2, a10 and a11, 16:9. The probe was deleted after the run, and the worktree is clean. Raw data: `probe.log` (one `VIS` line for each screen in frustum, a `BUR` line for each of the 276 screens), `classify.txt`. Captures are 1280x720 JPGs in this folder:

| file | what |
|---|---|
| `<st>-0a-asis-bldgOn.jpg` | the game as shipped (kit buildings on) |
| `<st>-0b-flat-bldgOn.jpg` | every screen replaced by a flat, depth-tested quad: magenta = wall board, green = corner wing, yellow = mast board, cyan = neon band |
| `<st>-1-xray.jpg` | the same quads with ZTest Always: where all the screens are |
| `<st>-2a/2b-*-bldgOff.jpg` | `look ucbldg off` (voxel massing instead of the kit buildings), as-is and flat |

## Verdict per hypothesis

| # | hypothesis | verdict | evidence |
|---|---|---|---|
| a | kit housing stands in front of the voxel walls and buries the boards | **Rejected** | A ray from 8 m out along each screen's normal back to its face hits nothing for 274 of 276 screens with the kit on. The 2 exceptions are mast #26, inside a kit building by 5.1 m, and wall #105, behind a mast post, 1.8 m. `UcHousing` (pass B) is off by default (`LookProfile.UcHousing = false`). The live kit layer is pass C (`UndercityKitView`), and its faces agree with the voxels. The flat shots with kit on and kit off show the same quads visible at every station. |
| b | screens drawn but culled or dimmed | **Rejected** (one content bug, below) | `screens` (q 2450, bounds the whole map) and `neon ad frames` (q 2000) are enabled and active. Every flat quad that shows has a drawn board at the same pixels in the as-is frame. Nothing is culled. |
| c | neon band inside shop mouths or below the kerb | **Mostly rejected** | All 60 bands sit 4.0 to 5.5 m above the street (bottom y 5.0, floor 1), clear of the kerb. With the kit on, none is covered. With `ucbldg off`, 13 of 60 are covered by the shop shutters 0.02 to 0.14 m in front (`dressing/shutters`). That is a z-fight or cover, but only in the A/B. The real problem is orientation (cause 1). |
| d | harness loads a different map or the plain-frame path | **Rejected** | Probe: `map undercity, plan 276, useKit True, kitOn True`. The plan breaks down as 122 wall, 20 corner wings, 74 mast and 60 neon. |
| e | too small at distance | **Contributes** | Many boards that do show are 12 to 25 px tall at 100 to 160 m (wall_p 3x3 is 19x19 px at about 110 m). |

## Root causes, with numbers (kit on, the shipped state)

The "screens in frame" count in `drawcalls.md` counts a board when its centre is in the frustum within 150 m. It ignores occlusion, which way the board faces and how big it is on screen. Classified properly (`classify.txt`: occluded = 0 of 9 sample points visible; back-facing; edge-on = under 12 px wide; tiny = under 600 px²):

| station | in frustum (boards + neon) | occluded by buildings | back-facing | edge-on | tiny | no picture | **readable** |
|---|---|---|---|---|---|---|---|
| r2 | 32 + 8 = 40 | 26 | 2 | 8 | 1 | 1 | **2** (corner #212 18x38 px, neon #219 54x21 px) |
| a10 | 25 + 0 = 25 | 13 | 0 | 4 | 0 | 0 | **8** (wall #38 92x255, wall #78 111x117, six mast boards 19 to 32 px) |
| a11 | 25 + 9 = 34 | 18 | 1 | 3 | 8 | 0 | **4** (wall #54 29x140, corner #212 56x117, corner #213 25x112, mast #192 18x34) |

That matches what the captures show: 1 to 3 boards that read in each chase-cam frame.

1. **Occlusion by the buildings themselves (about half of what is in the frustum).** These are ordinary line-of-sight blocks, not burial. The boards are on cross streets and around corners, behind the street-front blocks. The voxel-grid ray test agrees with the mesh test (voxel-blocked r2 27, a10 13, a11 23; mesh-occluded 26, 13, 18), and the kit-off flat frames show the same set. The frustum count inflates because a 150 m frustum from a street lens covers 2 to 3 parallel streets. The x-ray frames show rows of cyan neon and magenta boards on streets the lens cannot see into (`a10-1-xray.jpg`, the line along the horizon).
2. **Orientation: almost every wall board and every neon band faces across its street, so the chase lens, which looks down the street, sees it edge-on.** From `ext.ads`: 114 of the 122 wall sites, on the avenue, x440, z87, z195, z301 and z408, have a normal at 90 degrees to their street's axis. Only the 3 end walls at x 515 and the plaza walls face down a street. All 60 neon bands face ±x on the avenue and x440. Examples at r2: walls #54 to #56, 4x8 m at 110 m, draw 4 px wide; walls #60 and #61 at 50 m draw 2 px wide; the neon bands draw 3 to 13 px wide. `WallCantFor` tilts a board down about its bottom edge. It never turns the board toward the street's approach.
3. **Masts are single-sided and all face one way along the street.** All 10 avenue masts face +z. z195 has 15 facing +x and 1 facing -x. Travelling the other way, you see the backs of the kit frame boxes: the 5-board pole at x440 z138 is 0 of 5 readable from r2.
4. **Wide, short boards have no picture (a layout bug in `ScreenPicsMesh`).** `fw = max(0.18, W*0.05)` is used as the frame width on all four sides. Room for the picture is `H - 4fw - bandH`:
   - wall_u (12x3): -0.6 m, so no picture at all. r2's biggest on-screen board, #28 at 200x51 px, is a blank grey glass with a white strip (see `r2-0a-asis-bldgOn.jpg`, right side).
   - corner_w (6x3): a 0.6 m sliver; the "CASH" board at r2 is the word band only.
   - wall_w (8x4): a 1.2 m sliver.

   Together that is 6 wall_u, 13 wall_w and 12 corner_w wings: 31 screens (11 percent) whose face does not show.
5. **Small at range** (cause e). Even facing and unoccluded, boards past 100 m are 12 to 25 px tall.

## Fix, ranked by look bought per cost

1. **Turn the boards toward the lens. Placement data only, no new draw.** In `tools/maps/undercity_compose.py` and `UndercityAdScreens.Plan`, add a **blade** mount: a board perpendicular to the facade, sticking 2 to 6 m out over the pavement and facing along the street, with a picture on both sides (two back-to-back faces sharing one kit frame). This is the Neon demo's main read: vertical blades stacked up the facades. Convert most wall_v sites on the arterials to blades. Keep flush wall boards only where the wall faces down a street (the end walls and junction terminations) and on the near faces of corners at the 8 X junctions, where the approach sees them face-on.
   - Expected: from the a11 and r2 lenses, roughly 8 to 14 more readable boards. That is an estimate from the counts above and was not rendered.
   - Cost: about +1 quad of picture per blade, 0 draws (same two meshes), a few k tris.
   - Risk: blades over the pavement need the 8 m mech clearance (bottom at 8 m or more, like the masts) and must stay out of the 6 m lane.
2. **Make the masts double-sided.** Draw the picture on both faces of the frame (back-to-back panels), or alternate a pole's boards ±along the street. Cost: +74 picture quads, 0 draws. That alone turns 2 to 5 back-facing boards a station into readable ones.
3. **Fix the picture layout for short boards** in `UndercityLandmark.ScreenPicsMesh`:
   - Frame width from the short side: `fw = max(0.18, min(W, H) * 0.06)`.
   - No word band when `H < 4`, so the picture takes the full inner box.

   31 screens get a face. Cost: none. The change is one file, owned by this thread.
4. **Neon band.** Make the shopfront neon a projecting vertical or angled blade at the shop mouth (2.5 to 4 m out, facing along the street). Alternatively, put it on the underside or front lip of the kerb awning so the lens sees it from above. A flush 1.5 m strip on a wall that faces across the street can only be seen from across the street. Also move `NeonStand` past the shutters (0.15 m to about 0.3 m), or skip the bands over shuttered mouths, for the `ucbldg off` A/B.
5. **Minimum size by range.** Use wall_p (3x3) only below about 40 m from the arterial's centre line, and wall_v or larger elsewhere.
6. **Harness honesty.** Replace the centre-in-frustum count in `UndercityCritiqueCapture.Render` with the readable count: at least one of 9 samples unoccluded, facing the lens, at least 12 px wide, at least 600 px². Otherwise the next pass will overstate the same way. Occlusion can use the voxel grid DDA, which matched the mesh test here and needs no mesh access.

**Not the fix:** pushing the standoff past the housing face, or taking wall positions from the housing plan. The kit faces and the voxel faces agree, and the boards are not buried.

## Caveats

- In the kit-off pass, the probe's mesh caster was built before DistrictView remeshed the kit lots' voxels (it remeshes lazily, and timeScale was 0). So the kit-off mesh-occlusion numbers in `probe.log` (r2 0 occluded) are wrong. Use the voxel-DDA count and the kit-off flat frames, which do show the voxels.
- The readable thresholds (12 px, 600 px²) are my calls.
- The fix gains above are estimates. Nothing was built or rendered.
