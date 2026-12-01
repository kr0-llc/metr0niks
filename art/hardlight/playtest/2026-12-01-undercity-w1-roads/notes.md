# Undercity wave 1: R1 + R2 (street layer east, marking rules) - task w1-roads

Frames: night a1, a4, c6, c8, e1 (+e1b), r1, r2, r3, r6, t0 (seed 4242). Before: ../2026-12-01-undercity-k2/.

## What changed (all view only)
- `Undercity/UndercityFloor.cs` `Lay`: the plan now covers the whole map (was x < AvA = 306). The street network comes from the authored map's street rectangles
  (`AuthoredMap.LoadCached("undercity")`, 16-24 m wide, 60+ m long; falls back to the old grid classification if the map is missing). The old grid pass read every alley gap as a
  junction: on the spine (z 195) it found only 10 to 30 lane cells in 768 m, so the slum never had a real centre line there. Now a cell in a street rect is lane (sidewalk within
  `SidewalkWidth` of the long edges), the square where a cross street meets a full-length street is a junction, a plaza on a street is a junction. Kerbs, sidewalks, covers, drains, patches
  follow the new plan unchanged; `Owns` is now the whole map (the scattered grime/crack/dash of `HlDressing.PlaceGround` are off east too, Undercity only).
- `Mark(Plan, RaidLevel, chunk)` (new, pure): the one marking set, drawn from the plan, merged into the ground decal meshes (+0 draws, +0 objects; decal verts 134k -> 171k in one mesh):
  zebra crossings on cells 2-4 from each junction (one 3 m stripe quad per stripe), a 0.5 m stop line on cell 5 across the approach (right-hand) half, centre line on streets of 18 m+
  (whole 4 m dashes every 10 m, off from 6 cells before a junction), a continuous double line (0.16 m, 0.6 m apart) on `lv.PlazaSt` (spine) and `lv.InsertSt` (insertion street),
  one straight arrow (shaft + 3 stepped head quads, axis aligned) per approach lane on arterials only, 9 cells before the junction and only where the stop line exists.
  `ToJunction` now reaches 12 cells and `Plan.JDir` gives the side.
- Tests: `HardlightUndercityFloorTests` (+7): plan covers the map, kerbs/sidewalks/crossings east, no centre/arrow/stop in a crossing (3 seeds), every crossing has one stop line, double line only on
  spine+insertion and no dashes there, whole dashes only, arrows only with a stop line. Two old assertions updated (Less(AvA) removed; "other bands untouched" now "east is cleared too").

## Numbers (seed 4242)
Crossings 50, stop lines 50, stripes 400, dashes 183, double-line quads 18, centre-line runs eligible only on lane cells 7+ from a junction.
Draw calls per station, k2 -> now (other wave 1 builders and the wave 0 cuts are in the same tree, so this is not only my change; my layer adds 0 renderers, the decal
census shows the same 1 + 43 renderers): a1 4346 -> 3018, a4 3348 -> 2614, c6 1826 -> 1392, c8 5492 -> 4856, e1 372 -> 330, r1 4611 -> 3964, r2 4677 -> 3288, r3 5274 -> 4374, r6 2907 -> 2158, t0 7545 -> 7029.

## Looks
- r2 (avenue junction x440): kerbs, crossings, stop lines, lane arrow now all read; before: only random dashes.
- r1 (spine): continuous double line, kerbs both sides, sidewalk bands; a4 (megablock): crossing and kerb at the left mouth; c8: crossing and stop line at the junction ahead, kerbs.
- r6 (podium approach, cam x 467 z 255) faces the open yard x 460-515: there is no street rect in front of the camera (the arterials are 40 m left and right), so it shows only the kerb along the
  yard's building foot. Not a lane, so no lane markings by rule. Open: if kr0 wants a crossing into that yard, it needs a map rect (yard apron) or a new rule.

## Hand-off to the Street.cs owner (not edited by me)
`Undercity/UndercityPlan.Street.cs` still scatters `Mark.Dashes` (sodium dashes) and `Mark.Arrow` (random yaw, no lanes) that now double the rule-drawn lines (c8 shows a huge arrow
mid-street and a short sodium dash beside the double line). Smallest change: delete these (line numbers at the time of writing, the file is being edited):
- ~623-624 `if (Free(a1)) AddMark(c, list, Mark.Arrow, ...)` / `if (Free(a2)) AddMark(c, list, Mark.Arrow, ...)`: remove both lines.
- ~635 `else if (k < 90) { ... AddMark(c, list, Mark.Dashes, q, 0.25f, 6f, yawA, sodium); }`: remove the branch.
- ~821 `else if (roll < 42) { ... kind = Mark.Arrow; ... }`: remove the branch (roll falls to the next kind).
- ~824 `else { if (!axisStreet || ...) continue; kind = Mark.Dashes; ... }`: replace by `else continue;`.
- ~910 `else if (k < 90) AddMark(c, list, Mark.Dashes, ...)`: remove.
- ~918 `AddMark(c, list, ((h & 1) == 0) ? Mark.Arrow : Mark.Dashes, ...)`: remove the statement.
Keep Patch, Oil, Manhole as the only random wear.

## Tests
`npm run utest -- --class HardlightUndercityFloorTests`: 11/11 pass. Neighbours (DressingRuleTests, UndercityGroundFixTests, FoundryGroundTests): DressingRuleTests 31/31, UndercityGroundFixTests 6/6, FoundryGroundTests 24/26 (2 not run: ignored in the class).
