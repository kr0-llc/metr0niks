# M4 ruling: the walled-over spur north of z 98 (city-planner, 2026-11-23)

Sources: city-planning.md s12 (spur band, "ending in buffer stops", F3, F12), M4 plan s11 item 11 and L10, FoundryMapLintTests F3 (lines 188-209) and F12 (923-947).

## (a) Not acceptable as drawn. End the spur at a buffer stop; drop the paint beyond it.

A rail band that runs into a wall is a dead end with no buffer. That is the "dead end in the air" rule in another form: every rail line ends in another line, a station, a depot, a portal, the edge or a **buffer stop**. A wall is none of these. It also leaves painted rail under walls, which reads as a mistake at game zoom.

Decision:
1. The spur's live end is **z 98**. Buffer stop block: `(342,0,98,358,2,100)` (16 m wide, 2 m deep, 2 m tall, Rust or Slate, no GovRed). The stop sits in the O3 pocket (z 80-102), 2 m short of the avenue wall at z 102-104, so the wall is the pocket's back wall and nobody reads it as rail.
2. **Remove all rail paint north of z 100**: the north leg x 342-358, z 100-160, and the east leg x 350-508 at z 152-168. The spur polyline becomes (0,26) - (350,26) - (350,98).
3. The quay keeps its rail as a **separate yard track** (the loading apron, x 508-536, z 152-168, plus the D9 siding, which now joins this track). It is a closed yard line with buffer stops at both ends (west end at x 508, east end at x 536). A siding in a yard ending in buffer stops is legal under K19. A line with two buffered ends is not a dead end in the air.
   - No lore id is needed. The quay track is a yard track, not a district name.
   - Narrative cost: the quay is no longer fed by the spur. Add to `design/proposals.md` as a proposed line: "the quay yard is fed by barge and crane, not by the spur". It is not canon.
4. Walls then stand on cells with no rail paint. Painted rail is no longer under any wall.

## (b) Lint rules to code

**R1 (replaces F3 "crossed twice").** Per branch (A and B), the route crosses the spur band **exactly once**, at the rail crossing on the run (z 66, x 342-358), with the train there. Change `Assert.AreEqual(2, cross.Count)` to 1. Drop the `cross[1]` avenue assertion and keep the `cross[0]` run assertion, the train-in-plaza assertion and the train-on-spur assertion. Update the s12 text ("crossed twice") to "once" when the plan lands.

**R2 (F12 spur end).** Replace `Zones[5].Area.Contains(b)` with:
- `rail[0]` is on the map edge (unchanged);
- `rail[last] == (350,98)`;
- a buffer-stop rect `(342,98)-(358,100)` exists as solid voxels (height >= 2) within 2 m of `rail[last]`;
- no rail paint cell exists with z > 100 inside x 342-358 (the old north leg) or on x 350-508, z 152-168 (the old east leg).

**R3 (F12 quay yard track).** The quay track has a buffer-stop rect at each end, and the D9 siding joins it. The W5 turnout check (line ~1819) must now reach the quay track's band, not the spur's. The F3 shunt check (`ShuntClear` 64 m south from the lane edge) is unchanged.

**R4 (new, general F12 rail rule).** Every connected rail-paint component ends at each of its ends in one of:
- a buffer-stop rect,
- the map edge,
- a junction with another band.

Walls and other solids never count as ends. Test: for each component end cell, one of those three holds within 2 m.

**R5 (new, walls vs rail).** No wall, post, prop or building voxel stands on a rail-paint cell above y 0. The only exceptions are buffer stops at their own ends and the train and rail cars. A wall may stand over a cell once its paint is removed. Check: the intersection of solid voxels at y >= 1 with rail cells, minus buffer rects and cars, is empty.

**R6 (street ends: avenue east part).** F12's street-end check is not affected by the spur. The plan flags that the avenue's east part "ends at a wall". The street rule is unchanged: a street end must meet a street, a plaza, a key spot or the edge, and a wall is not any of those.
- The avenue's east end already meets the quay berth at x 528. That holds only if the M4 walls leave the lane open there.
- The M3 port must **not** count a wall as an end. Keep the existing F12 street test as written. If M4 closes a street end with a wall, fix the map: open the end, or shorten the street rect so it ends at a plaza.
- The O4 alley (x 258-266) and the avenue wall at z 102-104 are side walls along streets, not street ends, so they do not trigger the rule.

## Map edits (integer coordinates), summary

| Edit | Coordinates |
| --- | --- |
| Spur end | rail polyline end (350,98); the paint stops at z 100 |
| Buffer stop | `(342,0,98,358,2,100)` |
| Erase rail paint | x 342-358, z 100-160; x 350-508, z 152-168 |
| Quay yard track | band x 508-536, z 152-168, buffer stops at x 508-510 and x 534-536 (2 m deep, 16 m wide, 2 m tall) |
| Siding D9 | turnout onto the quay track (x 508-536, z 146-150), no longer onto the spur |

The wall at `(266,0,102,400,8,104)` stays as planned. Items 11 (rail) and the O3 pocket in the M4 plan are resolved by this ruling. The pocket's 16 x 22 size (z 80-102) is unchanged, and the buffer stop sits inside it, so L8 holds.

Open for the implementer: the exact quay track y-centre follows the existing apron paint (z 140-168 in s12), so verify the band z before cutting. If the apron paint is wider than 16 m, keep the existing width and put the buffer stops across it.
