# S7 round 6 part two (2026-11-24): the walled lanes

Named night frames (play camera, mech in frame; `-before` beside each): `lane-x40.jpg` (station 03 pose, mech (47,1,165)), `lane-x120.jpg` (127,1,160), `lane-x140.jpg` (147,1,50), `station-05.jpg` (120,1,205), `station-02.jpg` (30,1,97). Day frames and the hero pose: `*-day-before/after.jpg`, `hero-market-*`. Draws: `stats-r6b.txt`.

## What changed (view only, no collision, no map json, no Sim)
- Lanes found from the grid (x 140 z 8..87, x 40 z 107..195, x 120 z 107..195, 14 m): `UndercityPlan.Street.cs` `FindLanes`, `LaneWalls`.
- Shop fronts open on both walls (MouthGlow, awning, counter; the lane zone counts as a street for `MouthOk`), pooled by S3's night pools.
- Overhead: densest layer (a span every 3 m: cables, laundry, lights, tarps), plus bowed swags along both walls every 7 m.
- Walls: AC units, balconies, pipes and painted sign boards (amber, orange, warm white, rare red; unlit, no words) flush to the face (embedded 0.3 m), under 1 m proud. None is a lit sign.
- Ground: crates (0.4 m), gutters, grates, oil, wet-paint dashes along both wall feet; worn paint and manholes down the middle.
- Fade over the mech: I did not clear a strip; spans are thin wires and 1 to 2 m cloth, and the existing see-through stipple dithers anything between lens and mech (visible as the halftone over the mech in lane-x120 and lane-x140). Mech stays in view in all three.
- Station 05 and 02: ground marks 30 percent more often and bigger (patches, hatch boxes, arrows, grates), market strings every 5 m, stall spill pools larger (4.6 x 3.6 m).

## Against the lead's pass line (honest)
- lane-x40: yes. Tarp and string lights break the sky, signs and lit shop fronts on both walls, painted bays and wet pools on the ground. One pink neon sign on the east wall (not mine: a Krew sign from the sign rules).
- lane-x120: yes. Two tarps, wall units, lit stalls and signs, wet pools. Ground a little sparser than x40.
- lane-x140: mostly. Densest sky, mech halftoned under two tarps; walls have shop fronts and signs; one cyan window sign at the west wall (not mine). Ground wear is modest at this camera.
- station-05 and station-02: better but still open under the camera: the foreground at 05 is outside the stall rows (stalls start 20 m ahead) and 02 has marks but no stalls or awnings in the middle. Not at the pass line.

## Tests and pins
npm test: pass. ViewTests 15/15, CollapseDressing 19/19, Look 18/21, PropsGrounded 45/50 (5 seeds: a "tag" piece off its wall at (153..163, 52.5), the Krew tag from main, next to lane x140; not an S7 piece, not checked on main), FloatLint 2 kit-near pieces (not mine).
Pin moved: `Look_UndercityOffLeavesHlDressingByteEqualToToday` now 707143:bda89fd0 (pinned 679626:3a73ff63). HlDressing.Place with the Undercity look off does not read S7 code; cause is main's change, not re-pinned.
