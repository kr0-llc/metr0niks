# Foundry Belt industrial floor: ground rules per zone (proposed, city-planner, 2026-11-22)

**Status: proposed.** kr0 has not accepted any of it, and every number is a tunable (T). This file adds city rules to `design/city-planning.md` s12 and s13 for the ground only. It never moves an s12 rectangle, street, lane, plaza, mark or footprint, and it changes no GDD rule. Common nouns only (trench, sump, plinth, test stand, laydown bay, ladle track). No new proper nouns.

kr0 (2026-11-22): "The floor still doesn't look good and district appropriate. Continue to improve the industrial feel of the district and mega factory for state war machines." Reference: `art/hardlight/kit/foundry/refs-industrial/ref-5-floor-trenches.jpg`. It shows poured slabs with expansion joints, recessed service trenches with pipe bundles, ramps, stencilled bay numbers, hatches and bolt fittings. Use it for the kinds of thing only; never copy it.

## 1. What is wrong today (captures 2026-11-21)

Captures: `art/hardlight/playtest/2026-11-21-foundry-heroes-d/`, `2026-11-21-foundry-op2-playthrough/`.
- **The ground is a city street.** `HlDressing.PlaceGround` covers the Foundry with the same decals as the raid district: blue-grey asphalt patches (`5a6e90`), blob grime, black scratch strokes, and Cream centre dashes like a public road (`play-stop8-east-day.jpg`). Nothing on the ground says "works".
- **Plazas and aprons are flat floods.** The depot is one Cream fill with a bright frame (`step1-start.jpg`), and the apron among the cooling towers is one saturated yellow sheet (`play-260-305-north-day.jpg`). A flood reads as a UI pad, not as concrete.
- **The ground has no grid.** No slab joints, no kerbs, no edges. The ground carries no 8 m unit, so a mech gets no scale cue from the floor and the halls float on a plane.
- **Nothing on the ground links one building to the next.** No rails into the halls, no trenches along the walls, no marks at the doors. The production line exists only in the skyline.

## 2. The ground model (all zones)

- **View only (D).** Every ground piece is dressing: it writes no voxel and adds no collider or nav cell, so the sim hash is unchanged (s13 K3). Relief is 0.3 m or less above the floor, so a mech's foot hides any clipping. Pieces that look recessed (trenches, sumps, rail grooves) are drawn flush: a dark inset with a 0.3 m lip, steel edge angles and visible pipe tops, never a cut in the voxels. Each piece belongs to the chunk it lies on and falls with it, as `HlDressing` already does.
- **Zone map.** Each street-level cell gets one ground zone (s3 below). Where zones overlap, the higher one wins, in this order: truck lane, Convoy plaza, street, rail band, the zone rectangles of s12, and the margins last.
- **Slabs on the 8 m grid.** Concrete is poured in 8 x 8 m slabs, one mech unit.
  - Yards and plazas lie on the world lattice (x and z multiples of 8), clipped at the zone edge. A clipped slab under 2 m merges into its neighbour.
  - Streets are 24 or 32 m wide, so they hold 3 or 4 slabs exactly. Longitudinal joints run at kerb + 8k. Transverse joints run on the world lattice, so they line up across junctions.
- **Joints.**
  - Expansion joints are 0.25 m wide in ink-dark (slab value minus 0.15). That is the narrowest line still 2 px tall at 30 m (s5).
  - Sawn control joints mark 4 m half-slabs at 0.12 m, at half the expansion joints' contrast. They are only drawn within 40 m of a street point or plaza.
  - Every joint is straight and continuous: it ends at another joint, a kerb, a wall or the zone edge, never mid-slab.
- **Slab tone.**
  - Each slab draws one value offset of -3 to +3 steps (1 step = 0.01 HSV value) from its zone base. Neighbours differ by at least 1 step.
  - About 1 slab in 6 is a **repour**: 2 to 4 steps darker, with crisp edges on the joints.
  - Patches are whole slabs or half slabs, never blobs. The blue asphalt `Patch` decal is off on the Foundry.
- **Base colours (roles, s4).**
  - Concrete is Stone, warm and dark. Streets are the darkest concrete, with a cold wet sheen at night; there is no asphalt anywhere in the Belt.
  - Steel plates and edge angles are gunmetal.
  - Paint comes from the paint set: worn Cream for numbers and lines, Ochre with ink black for hazard bands.
  - **GovRed paint appears only on State marks** (s4 below). **Pink and cyan never appear on the floor,** except the terminal's `PadPaint` ring and an occasional crew tag (s3, Streets). **Sodium never appears as paint:** it is lamp light pooling on the floor.
- **Paint is worn.**
  - Floor paint value is at most 0.80 and saturation at most 0.55. It is never emissive and never animated.
  - Each stencil loses 10 to 40 percent of its area to wear, worst in wheel tracks.
  - Paint is never a flood fill. A zone's painted area is at most 12 percent of its cells (zones table), and a plaza is marked by its outline and its box, not a fill.
- **The floor never looks like a tell.** `GroundTells` draws rings, lanes and arcs in SlamRed, PillarAmber, WreckOrange and Dust. So:
  - No floor paint is a ring or arc of radius 3 m or more. The terminal's ring and the ladle pit rims are the only rings.
  - Hazard Ochre stays at least 0.20 value below PillarAmber.
  - Cream stencils stay at least 0.10 value below Dust.
  - A tell must still read when it lands on paint (FG15).
- **Stains.**
  - **Oil:** brown-black, value minus 6 to 10 steps.
  - **Rust bleed:** Rust, low saturation, under steel.
  - **Scorch:** near-black with a warm edge.
  - **Slag spatter:** dark glassy specks with a few WinWarm-dim flecks, on the furnace apron only.
  - **Tyre and tread wear:** two darker strips in each truck lane and at each door.
  - **Water:** puddles, at night in the rain.
  - At least 60 percent of stains lie within 4 m of a cause: a door, a stop box, a rail, a plinth, a drain, a kerb or a wheel track. The rest are background. Black scratch strokes are off on the Foundry.
- **Kerbs and edges.**
  - Street to margin: a 0.5 m steel kerb angle (gunmetal) with an ink shadow line, and Ochre hazard bands only on the 2 m round each plaza corner and gate.
  - Yard to street: the slab joint plus the kerb angle.
  - Fence lines (s13 `fence`): a 1 m concrete footing strip.

## 3. Zones and their ground recipes

Stain coverage is the percent of zone cells under a stain decal. Paint is the percent under paint.

| Zone (s12 area) | Slab and tone | Lines and numbers | Edges and hazard | Trenches, drains | Rails, ramps, plinths, plates | Stains / paint |
| --- | --- | --- | --- | --- | --- | --- |
| **Streets** (run, avenue, north street, west road, spine, east lane, connector, canyon street, quay apron street, dock road, D7 gate road) | Darkest concrete, 3 or 4 slabs across | Ochre-worn solid edge lines 0.3 m, 1 m inside each kerb. 32 m streets get a Cream centre dash, 4 on 4 m. 24 m streets get none. Stop lines and the Convoy lane: see the next row | Kerb angle along every margin; hazard bands only at junction corners, gates and height-gate posts | Grated drains 1 x 1 m on a transverse joint every 16 m (T) along each kerb, never in the truck lane | Road plates (4 x 2 m, bolted) on 1 in 3 street blocks over a trench crossing or a repour; level crossings as s12 only | Oil 2-3 % in wheel tracks; paint 3-6 % |
| **Convoy lane and stops** (8 m lane, 9 plazas) | As the street or plaza under it | Lane: two worn Cream dashed edge lines 8 m apart (2 on 2 m), chevrons 16 m before each truck spot. Truck spot: a Cream box 12 x 3.5 m with the stop number (s4 stencil, 4 m tall) at its head. Plaza: outline only (0.5 m worn Cream), no fill | Plaza corners hazard-banded 2 m | None in the lane; channel drain 0.3 m along the plaza's low edge | Fixtures as s12; the plate store's crane rails (s4) | Oil 4-6 % at the truck box; paint 8-12 % |
| **Works yards** (hall margins, gaps between halls, scrap yard, east margin, sheds) | Mid concrete; more repours (1 in 4) | Laydown bays 8 x 16 m in worn Cream outline with a 2 m number (scrap yard: 12 x 12 m container bays numbered on the lane side). Forklift aisles: solid Ochre-worn lines 4 m apart along each hall front | Hazard bands on ramp sides, plinth edges and trench ends | **Wall trench** along each hall long face, 2 m wide, 3-5 m off the wall inside the 8 m `HallMargin`; T-branch to each loading door's ramp side; sumps 2 x 2 m at low corners | Ramp box at each `bay-loading-door` (s2 below); empty **machine plinths** 4 x 4 or 4 x 8 on the 4 m lattice, 1-3 per hall gap, with 4 bolt plates (State stories: what was moved out) | Oil 5-8 %, rust 2 %; paint 6-10 % |
| **Furnace apron** (smelter yard, stove-hall feet, the run's 10 m aprons by the ladle gantry, the slag yard round T) | Heat-browned concrete, a Rust tint 2 steps; **heat plates** 4 x 4 gunmetal cover 30-50 % within 24 m of the smelter | Few: ladle-track edge lines, tap-bay numbers | Ochre bands on every pit rim (outside 1 m; the s12 rims stay flush with slag glow) and gantry leg foot | Slag gutters 1 m wide (dark glassy, a dim WinWarm core at night) from the tap side to a slag pit, ending at a pit | **Ladle track** (4 m gauge, flush) from the smelter's tap face to a ladle stand plate 12 x 12 inside the yard wall; never leaves the yard | Slag 8-12 %, scorch 4-6 %, oil 2 %; paint 2-4 %. **The 63 m disc:** joints, tone and stains only (at most 6 %), no paint but `PadPaint` |
| **Plant compound edge** (cooling-tower zone, pipe farm, D7 road end, fence lines) | Pale concrete (Stone, cleaner: the megacorp plant), fewer repours (1 in 10) | Pipe-farm bay numbers on the plinths; a painted walkway 2 m wide (Cream-worn edges) between pipe legs | Hazard bands at the tower skirts (1 m ring segments, not rings: broken every 8 m so they never read as a tell) and the plant gate's stop line (Ochre, megacorp) | **Pipe trench** under the pipe farm, covered by grates, from tower to pump house; ends at a tower skirt, the pump house wall or a riser | Pipe-rack and trestle legs on bolt-plate footings 2 x 2 | Rust bleed 3-5 % under pipes, oil 1 %; paint 3-5 % |
| **Quay and docks** (rail loading apron, pier, dock plaza, Pickup) | Wet concrete; **steel plates** along the quay edge, a 4 m strip | Berth numbers at 4 m on the quay edge every 32 m; mooring zones in Cream outline | Quay edge: Ochre and ink band 1 m along every edge over water, unbroken but at the pier stairs; bollards s12 | Channel drains every 16 m to the edge (spouts in the face) | **Quay crane rails** flush, 1 m in from the edge and 12 m inland, the whole quay length, ending in end-stop plates at both ends | Rust 6-10 %, oil 3 %, puddles; paint 4-6 % |
| **Rail yards** (spur band, level crossings, rail loading apron, D9 siding) | **Track slabs**: a 3 m darker strip per track, joints every 8 m across it | Clearance lines: Cream-worn 2 m from each outer rail; a turnout number at each switch | Hazard bands at buffer stops and the crossing gates only | Cross drains between tracks every 32 m | **Rails set flush**: steel head 0.25 m bright line plus a 0.15 m ink groove each side, gauge 1.5, track centres 4.5. Yard ladder in the apron: turnouts 1:7 (T) off the spur into the siding and one loading track; every end in a buffer stop on a hazard-banded plate | Oil 10-15 % in a 2 m strip between rails, rust 4 %; paint 3-5 % |
| **Assembly and test** (D4 bay aprons, D5 test yard, D6 runway footprint) | Heavy slabs: steel plate 40 % or more in the test yard; plinth slabs at the bays | Range marks every 8 m on the test yard's long side (8, 16, 24, ...); bay numbers at the 24 x 32 door | Firing line: hazard band 1 m across the yard; the blast walls' feet banded | Cable trench from the test stand to a transformer row, covered | **Frame plinth** 24 x 24 at the first bay's war frame and the test stand's 16 x 16 plinth: bolt-plate rings (8 or more plates); D6 runway legs on footing plates | Scorch 10-15 %, tread scars (walker foot pads 3 x 5 m pressed into plates, in a walk line from the stand); paint 5-8 % |

**Hard placement rules.**
- **Trenches.**
  - They run only along hall walls, between machine bays and laydown bays, and under pipe farms.
  - They never cross a street, the truck lane plus 4 m, a plaza, a pad, a Strike compound support, the 63 m disc or a perch's 8 m ring. The one exception is a **bridged crossing**: a gunmetal plate deck flush with the floor, the trench's width plus 1 m each side, hazard-banded on its two open edges, perpendicular to the street within 10 degrees, at most one per 48 m of street, never in the truck lane.
  - Every trench end meets a hall wall (it enters the building), a sump box with a lid, a riser (a `pipe-stack` or a trestle leg), a tower skirt or another trench at a T or L. **No open end.**
  - A trench holds 2-4 pipes, 0.3-0.6 m across, in Rust, Ochre and gunmetal. Grates cover at most 70 percent of its length, and the open lengths are 4-8 m.
- **Loading ramps.**
  - Each `bay-loading-door` (8 m) gets a ramp box 8 wide x 8 deep in the `HallMargin`: a steel nosing plate 0.5 m at the threshold, Cream chevrons pointing in, hazard-banded sides and tyre wear.
  - Each `bay-loading-door-4` gets a 4 x 2 m walkway box.
  - A ramp never enters a street. On a hall whose margin is under 8 m, the box shortens to fit.
- **Plinths and bolt plates.**
  - Plinths are 0.2-0.3 m relief on the 4 m lattice, with a bolt plate 1 x 1 m holding 4 bolt heads at each corner.
  - They are never in a street, lane or plaza. Two exceptions: the plate store's crane-leg footings, and the frame and test-stand plinths.
- **New rails.**
  - Rails are flush D. Every rail is a connected track. Each one leaves the s12 spur band at a turnout of radius 48 m or more, or a 1:7 yard turnout.
  - Each rail ends at a buffer stop on a margin or apron plate, at a hall door (into the building), at a crane end stop, or at the grid edge.
  - No new level crossing: a spur that would cross a street is not drawn. Hall spurs go only where a turnout reaches a hall door through margin cells.
  - **Canyon transfer track:** in the hall-row canyon (no lane, no plaza; s13), one flush track per seed from a south-row loading door to the facing north-row door, entering both walls. It is drawn only where the doors face within 12 m in x; otherwise none.

## 4. The production line on the ground: the State's war machines

The ground tells the order the skyline already tells (s13 Industrial scale): the plant feeds the furnace, the furnace feeds the halls, the halls feed the bays, the bays feed the test yard, and the test yard feeds the train and the barge. Each link has a ground mark, so the whole story reads from the lens:

| # | Link | Where (s12, s13) | Ground |
| --- | --- | --- | --- |
| 1 | Scrap in | Scrap yard | Numbered container bays, magnet-crane rails flush along the lanes (end stops both ends), scorch where plates are cut |
| 2 | Melt | Smelter yard, the run's ladle gantry aprons | Ladle track to the ladle stand, slag gutters, heat plates, pit rims banded |
| 3 | Plate and parts | Plate store, Stop 5 (228-292, 285-325) | **Parts yard:** laydown bays 8 x 16 off the 8 m lane, each with a part pictogram in Cream (plate, limb, joint ring; pictures, no words); flush crane rails under the gantry legs at x 246 and 274, z 285-323, end stops at both ends inside the plaza |
| 4 | Fabricate | Canyon halls | Wall trenches, door ramps, the transfer track (s3), empty plinths in the hall gaps |
| 5 | Assemble | D4 east halls (first bay's frame) | Frame plinth with a bolt-plate ring; a **heavy-load path** 24 m wide from the second bay's door south under the D6 runway to the rail apron, outlined with chevrons every 8 m |
| 6 | Test | D5 test yard (436-504, 136-168) | Test-stand plinth, firing line, range marks, steel plate field, walker foot-pad scars leading out of the stand, scorch |
| 7 | Ship by rail | Rail loading apron, D9 siding | Yard ladder, buffer stops; the siding's **flatcar with the tarped torso** stands on a loading-gauge box (Cream outline) |
| 8 | Ship by water | Quay, O3 | Quay crane rails, berth numbers, the banded edge; O3's crane lowers the finished machine onto the barge beyond the grid |

**State marks (the only GovRed on the floor; pending kr0's answer to s13 Open (1) and (2)):** the frame plinth's bolt ring ticks, the heavy-load path's chevrons, the test yard's firing line centre tick, the scale-house and quay-gate stop lines (s12 State gates), and the loading-gauge box at the siding. They are State-owned marks because they move or hold a State unit. Every other band is Ochre. If kr0 rules the works megacorp, all of them turn Ochre except the two gate lines.

**Truck route.** The Convoy route already walks this line: depot, weigh-gate, furnace gate, plate store, slag spill, quay gate, dock. Its stop boxes and lane marks share the floor's paint set, so the lane reads as the works' own haul road, not a game overlay.

## 5. Readable from the gameplay camera

The camera is the live gameplay lens (`ChaseCamera.Play*`): FOV 60 vertical, rig 7.5 m up and 19 m back, pitch 12 degrees down (5 at the start), 1080p. The ground shows from about 8 m to the horizon, and the mech stands at about 19 m.
- **Transverse lines.** A line of width w at distance d is about w x 7.5 / d² x 1031 px tall:
  - 0.25 m joints are 4.8 px at 20 m and 2.1 px at 30 m, and fade beyond. That is intended: the grid is texture far off.
  - Stencils 4 m long are 19 px tall at 40 m.
- **Longitudinal lines.** These are about w / d x 1020 px wide, so a 0.3 m edge line is 7.6 px at 40 m.
- **Ink.** The outline and hatching pass must not draw ink edges on decals. Decals are flat colour only; their outlines are their joints.
- **Fog.** At night in fog, paint and joints keep a value step of at least 0.08 at 30 m (`HlLookFog`).

## 6. Checks (EditMode, seeds 1 to 60 plus 4242)

The checks are named FG (Foundry ground) so they never clash with the "G2" that s12 mentions under Strike site 1.
- **FG1 Zone map:** every street-level ground cell has exactly one ground zone by the s2 priority. The zone areas equal the s12 and s13 rectangles (frozen). With the ground on, F1-F16 and K1-K25 pass and the sim hash is unchanged.
- **FG2 Slab grid and joints:**
  - Every street has longitudinal joints at kerb + 8k and transverse joints at world coordinates that are multiples of 8, sampled every 4 m.
  - At every junction the transverse joints of the two streets line up (offset 0).
  - Yards and plazas sit on the 8 m world lattice. No slab piece is under 2 m.
  - Every joint ends at a joint, kerb, wall or zone edge.
- **FG3 Slab tone:** each slab is within -3 to +3 steps of its zone base, and neighbours differ by at least 1 step. Repours are 1 in 6 (streets), 1 in 4 (works yards) and 1 in 10 (plant edge), within plus or minus 30 percent per zone. There is no `Patch` blob, no blue patch and no scratch stroke on the Foundry.
- **FG4 Paint roles:**
  - Every floor colour is in the floor paint set. There is no emissive paint.
  - Value is at most 0.80 and saturation at most 0.55.
  - GovRed appears only on the State mark list (s4). Pink and cyan appear only as `PadPaint` on the terminal ring and on crew tags (at most 1 per 48 m of street, streets beside H1-H6 only). There is no Sodium paint.
  - There is no paint ring or arc of radius 3 m or more but the terminal's.
  - Painted area per zone is within its table band, and no zone is over 12 percent.
- **FG5 Lines and numbers:**
  - Every street segment has its two edge lines. Every 32 m street has a centre dash, and no 24 m street has one.
  - The Convoy lane has its two dashed edges over its whole length, and chevrons before each truck spot.
  - Each truck spot has its 12 x 3.5 m box and its stop number.
  - Each `bay-loading-door` has a ramp box with a bay number. Numbers are unique within a zone.
- **FG6 Hazard edges:** banded cells lie only on the listed edges: plaza corners, gates, quay edge, pit rims, ramp sides, plinth edges, trench ends, bridged crossings, buffer stops, the firing line and the tower skirts. Every quay cell over water and every pit rim is banded.
- **FG7 Trenches:**
  - The trench graph has no open end. Each end touches a hall wall, a sump, a riser, a tower skirt or another trench.
  - No trench cell lies in a street, the truck lane plus 4 m, a plaza, a pad, a compound support, the 63 m disc or a perch ring, except bridged crossing cells.
  - Each crossing is perpendicular within 10 degrees, plate-covered, banded, and spaced at least 48 m from the next on its street, never in the truck lane.
  - Wall trenches lie inside the `HallMargin`, 3-5 m off the wall.
- **FG8 Drains and water:** each kerb line has a drain every 16 m (plus or minus 4) on a transverse joint, and none in the truck lane. Every puddle lies within 6 m of a drain or a slab's low corner.
- **FG9 Rails:**
  - Every rail segment belongs to a track connected to the s12 spur band.
  - Every track end is a buffer stop on a plate, a hall door, a crane end stop or the grid edge.
  - Turnouts have radius 48 or more (spurs) or are 1:7 (yard).
  - There is no new level crossing.
  - The parts-yard, quay and scrap-yard crane rails each end in end stops at both ends.
  - The transfer track is present exactly when a facing door pair exists.
- **FG10 Ramps and plinths:** every loading door has its ramp box within the `HallMargin`. Plinths sit on the 4 m lattice with 4 bolt plates (the frame and stand rings 8 or more). No ramp or plinth lies in a street, lane or plaza but the listed ones. Relief is 0.3 m or less for every ground piece.
- **FG11 Stains:**
  - Coverage per zone is within its table band, measured per kind.
  - At least 60 percent of stains lie within 4 m of a cause.
  - The 63 m disc is at most 6 percent.
  - Each truck lane carries its two wear strips.
- **FG12 Plates:** every bridged crossing is plated. The test yard is at least 40 percent plate and the quay edge strip is 100 percent. Heat plates cover 30-50 percent within 24 m of the smelter.
- **FG13 Production line:** all 8 links of s4 are present on every seed, each inside its s12 or s13 rectangle.
- **FG14 Readability (lens math, no capture):** at pitch 12 and 5 on 16:9, from every K25 street point and every truck spot:
  - Joints within 30 m project to 2 px or more.
  - Stop numbers project to 16 px or more from their own truck spot's camera.
  - Each `GroundTells` colour keeps a value difference of 0.15 or more from the floor paint it can land on (Ochre vs PillarAmber, Cream vs Dust).
- **FG15 Captures (verifier):** day and night stills from the K25 points and Stops 1, 5 and 8 are on the tech-artist's review page, and a walker's charge lane and a slam ring are captured over paint.
- **FG16 Determinism and cost:** one seed gives one decal set. All ground decals merge into the existing chunk groups (one material, one atlas strip). Triangle and draw-call budgets go to the architect.

## 7. Hand-offs

- **Architect:** how ground zones and decals attach in `HlDressing.PlaceGround` (a Foundry branch replacing today's city decal set); the decal atlas and triangle budget; whether trenches and ramps ever become S (real recess or dock height), which would be an s12 change for kr0.
- **Art-director (no art made here):**
  - A ground module sheet in the ink look: slab and joint, repour, wall trench with grates and pipes, sump, bridged crossing, ramp box, plinth with bolt plates, rails flush with turnout and buffer stop, quay edge, stencil numerals and part pictograms.
  - A top-down zone board of one hall block, the plate store and the test yard at dusk, wet.
- **kr0:**
  1. Are the works State-owned, so that GovRed is allowed on the State floor marks in s4?
  2. Are crew tags allowed on the floor by the housing streets?
  3. May trenches and dock ramps become real geometry later?
- **RAG queries not run (no Bash):** `art:find "industrial floor"`, `art:find "factory yard"`, `lore:ask "who owns the Foundry Belt works"`.
