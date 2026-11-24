# City planner critique: the Foundry Belt does not read as a mega factory (2026-11-24)

Review mode plus a re-plan proposal, for kr0. kr0 (2026-11-24): "I still feel like the map doesn't read like mega factory industrial dystopian. Shouldn't we be inside? For some of it."

**Proposal only.** Nothing here is accepted. No game file, GDD text or `design/city-planning.md` was edited; proposed rule text is in section 6. Names are common nouns (casting hall, stove, barracks), no new lore.

**Read.** `unity/Assets/Hardlight/Resources/Maps/foundry.json` (all 1,082 lines), `design/city-planning.md` sections 12 and 13 with "Industrial scale", my review of 2026-11-23, kr0's three references (inspiration only, not copied), and the captures `2026-11-23-foundry-furnace/after/03, 05, 07`, `2026-11-24-foundry-screencast/contact-sheet.jpg`, `2026-11-23-foundry-fixed-map/01, 02, 05, 07`.

**How the numbers were made.** By hand from lot ids and prims, no script (I have no Bash). Footprints are w x d from the shape id; small kit pieces (transformers, cradles, fences) are left out. Treat every share as plus or minus 5 percent. Not verified: how the camera, drop pods, the nav and the lint's top-surface heightmap behave under a roof (section 5, WP0). Coordinates are x east, z north, y up, in metres.

## Verdict

kr0 is right, and the answer to "shouldn't we be inside?" is yes, for about a quarter of the Uplink route. The map is a works drawn at town scale: 87 percent of the ground is open asphalt, housing covers as much ground as the halls, 71 percent of everything built is 19 to 31 m tall, and the routes have almost nothing over them. The real giants (furnace, plant, assembly bay) are view-only pieces 40 to 400 m outside the map. The player walks past the factory, never through it.

**Top recommendation: option B (section 3).** Roof the existing canyon block into one casting hall, 190 x 159 m with a 36 m clear height, and send the Uplink route through it. Convert the housing to works buildings on the same footprints, and add the overhead pipe layer on every route. The Convoy lane does not move.

## 1. Measured facts

### 1.1 Ground cover (map 600 x 480 = 288,000 m²)

| Kind | Lots | Footprint (m²) | Share of built | Share of map |
| --- | --- | --- | --- | --- |
| Housing: 7 tenements (H1, H2 x 3, H3 x 3) | 7 | 11,104 | 29% | 3.9% |
| Housing: 10 workshop blocks (H4 x 8, H5, H6) | 10 | 3,632 | 9% | 1.3% |
| **Housing total** | 17 | **14,736** | **38%** | 5.1% |
| Foundry halls (5 canyon, 1 east) | 6 | 12,836 | 33% | 4.5% |
| Flank shed | 1 | 1,530 | 4% | 0.5% |
| **Halls and shed** | 7 | **14,366** | **37%** | 5.0% |
| Works: smelter 1,600, 4 cooling towers 3,217, control spire 1,600, pump house 520, scale house 160, stack 64 | 9 | 7,161 | 19% | 2.5% |
| Scrap-yard container stacks (12 boxes of 16 x 12, AwnTeal, Ochre, Rust) | 12 | 2,304 | 6% | 0.8% |
| **Built** | | **38,567** | 100% | **13.4%** |
| **Open ground** (streets about 44,000, the uplink disc 12,470, yards and unassigned asphalt the rest) | | 249,433 | | **86.6%** |

Housing covers slightly more ground than the halls. The map-wide housing share is small (5 percent), so "housing dominates" is wrong as a ground figure. It is right as a view figure on the Uplink's west leg (1.4).

### 1.2 Height histogram (by footprint)

| Roof height | What | m² | Share of built |
| --- | --- | --- | --- |
| 12 m or less | containers, pump house, scale house | 2,984 | 8% |
| 13 to 16 | workshop blocks H4, H5 | 3,440 | 9% |
| 19 to 25 | all 7 tenements, H6, the shed (24), one hall (24) | 14,946 | 39% |
| 27 to 31 | 5 halls, the smelter (28) | 12,316 | 32% |
| 40 to 55 | 4 cooling towers (44 to 53), the spire body (48) | 4,817 | 12% |
| 60 and up | the Strike stack (8 x 8, 60), the spire mast (8 x 8, 94) | 128 | 0.3% |

- 71 percent of the built ground is between 19 and 31 m. Tenements (19 to 25) and halls (24 to 31) share one height band, so the works never stand over the housing.
- Nothing stands between 32 and 43 m.
- The largest single roof in play is 42 x 53 m (2,226 m²): 7 mech widths by under 4 mech heights.
- Lane walls are 6 to 8 m, one mech tall.

### 1.3 Structure over the routes

| Route | Length (polyline) | Structure overhead | Share | Under a roof |
| --- | --- | --- | --- | --- |
| Uplink, `ext.level.route`: (32,66) to (130,92) to (130,305) to (384,305) to (384,350) to (512,352) | 741 m | 8 m: the C1 bridge span (6 m) and two height-gate bars (1 m each) on the north street | **1.1%** | 0 m |
| Convoy lane, branch A, `ext.convoy.route` | 1,248 m | 40 m: the furnace-gate bay roof (24), the same three north-street pieces (8), the dock deck (8) | **3.2%** | 24 m, the bay at 12 m |

Enclosure, measured as faces 16 m or taller within 20 m of the centreline on both sides:

- Convoy: about 26 m of 1,248 (2 percent), where the shed and the first hall overlap on the canyon street.
- Uplink: 0 m.
- A 24 m street between 8 m walls has a height to width ratio of 0.33. The hall canyons (24 to 25 m between 27 to 31 m halls, ratio about 1.2) are the only enclosed spaces, about 330 m in all, and the Uplink route uses none of them.

All covered ground on the map: plate gantry deck 1,368 m², tunnel roof 900, convoy bay 528, the assembly alcove 480, dock deck 352. That is 3,628 m², or 1.3 percent of the map, all open-sided at 12 to 20 m. The alcove (24 x 20 m, in `fixed-map/07`) is the only place a mech is inside a building.

### 1.4 What the Uplink sightlines end on

| Leg | Length | Forward view ends on | Flanks within 80 m |
| --- | --- | --- | --- |
| 1, pad to west road | 101 m | An 8 m Slate wall (z 102); hall roofs 200 m behind it, 8 degrees high | Container stacks in teal and ochre; H4 workshops to the south |
| 2, west road north (x 130) | 213 m | The smelter-yard wall (12 m) with the smelter (28) and stack (60) behind: **industry** | West: 160 m of tenement front (H2 144 m, H1 16 m) across open ground. East: the shed for 51 m, 8 m walls, an open bay |
| 3, north street east (z 305) | 254 m | An 8 m Rust wall at x 428, then empty sky over the disc | South: 8 m walls, halls set back 22 m. North: a 6 m wall, the four towers, the plate gantry |
| 4, east lane | 45 m | The plant dome, view-only, 270 m outside the map | Low walls, one workshop |
| 5, to the terminal | 128 m | The terminal and open disc (by rule) | Perch gantries; the spire 27 degrees off axis |

- By length, 35 percent of the route ends on industry (legs 2 and 4), 65 percent on a low wall or open sky, and none on housing.
- The housing problem is the flank of leg 2. The camera there is turned north-west to the furnace works, so the left half of the frame is 160 m of tenement with the furnace small behind it. That is capture `after/03`.
- The horizon ring on the east and south is grey slab cards that read as city towers (contact sheet frames 1 to 3).

### 1.5 "Industrial scale" rows not on the map

Section 13's huge read rests on three things. The map has the first.

- **Outskirts heroes:** built, all view-only (O1 to O3).
- **In-play heroes:** mostly missing. D1 to D3 (furnace reskin, blast chimney, stove halls) and D4 (40 m assembly bays with the war frame) are not in the file. D4 exists as a 14 m placeholder frame in the alcove. D5 is a 24 x 46 m corner at x 576.
- **Overhead pipes and crane rails:** missing. D8's gas main R1 lies on the ground at y 2 to 6 along the north map edge, and P2 over the run is absent. D6 (crane runway over the quay apron street) is absent.

### 1.6 The caller's reading, checked

| Claim | Result |
| --- | --- |
| Colourful housing town, small works on the horizon | True on the west leg and in the first frames. On the Convoy side the pieces are industrial but toy-sized and candy-coloured (`after/05`: teal, bright blue, yellow, orange) |
| Wide flat asphalt under open sky | True: 86.6 percent open, 1 to 3 percent overhead |
| Housing dominates the frame | True on leg 2 by flank; false by ground share |
| Industrial pieces small and far | True: halls 30 m behind 8 m walls; giants outside the map |
| Nothing overhead; never inside | True but for 8 m and 40 m of route, and one 480 m² alcove |

One thing the list missed: **the halls are dressed like tenements.** In `fixed-map/05` the 30 m hall on the canyon street carries a window grid, wall AC units, cable bundles and shuttered kiosks with neon at its foot. Section 13's hall recipe allows `bay-window`, `wall-ac` and cables. With that dressing and a brick tone, a hall reads as an apartment block.

## 2. Why it does not read, as a planner

1. **Zoning: a town plan, not a works.** Section 12 lays out ten streets, lots along them and housing in the gaps. A works is one fenced estate laid out along a process line, with yards and roads inside it. Housing sits at the first-impression spots: the west leg beside the pad, and facing the Pickup.
2. **Coverage is far too low.** 13 percent built is a retail park. An integrated works covers 40 to 60 percent of its ground with roofs, and the rest is stockpile, rail and pipe. Every open tile here is clean asphalt.
3. **One height band, no dominance.** Halls and tenements match. The scale ladder (8, 14, 24 to 31, then a jump to 44 to 60) has no 40 m rung and nothing wide. Size reads from width times repetition, and the widest unit is 53 m.
4. **No enclosure.** The streets are 24 m between 8 m walls, with the big masses set back 8 to 22 m. The reference exterior is a canyon whose walls are plant.
5. **No overhead layer.** The reference dwarfs its figure with pipes passing over him. Here a mech sees sky on 97 to 99 percent of both routes.
6. **No repetition of giant units.** There are 5 halls in two short rows and 4 towers in a square, and no row of 6 or more identical big things at an even pitch. The reference's row of stoves is what says "plant".
7. **Sightlines end on low walls and sky.** Only leg 2 ends on a works building.
8. **Never inside.** Two of kr0's three references are interiors: a hall seen from the crane level, and a pour floor. The map has no such space, though the canyon block is the right size and place for one.
9. **Palette and dressing, for the tech-artist.** Four saturated hues at once (teal, blue, yellow, orange-red). The lane walls are over 1.2 km of Slate, drawn as bright blue. Section 4's Foundry palette is Rust and Ochre with WinWarm furnaces.

## 3. Proposed zone plan (same 600 x 480 m)

**The logic.** One State works with a process line running west to east: scrap and ore in at the west yard, stoves and smelter in the north-west, the casting hall in the middle, plate out through the north yard, assembly in the east, test and ship at the quay. The slag yard and its uplink stay open.

### 3.1 Inside or outside

| Part | Rect (x; z) | In or out | Why |
| --- | --- | --- | --- |
| Scrap yard, insertion pad | 0-115; 0-150 | Outside | Pods and the drop-in need sky. Add a yard crane over the stacks, off the pad |
| Slag run and furnace gate | 115-504; 40-92 | Outside, under pipes | The Convoy's first three stops; the roof relay |
| **Pipe canyon** (the west road) | 118-142; 132-293 | Outside, enclosed | A stove row on the west and the shed and hall wall on the east; mains across overhead |
| **Casting hall** | 212-402; 132-291 | **Inside** | The existing canyon block under one roof (3.2) |
| Smelter yard | 16-156; 320-455 | Outside | Strike site 2; the stack must fall in the open |
| Tower farm and pump house | 195-345; 325-465 | Outside | Vapour, sky, Strike site 3 |
| Plate yard (plate gantry) | 228-292; 317-359 | Under a deck, as today | Convoy stop 5 |
| Assembly bay (first east hall) | 444-490; 206-250 | Inside, option C only; B keeps the alcove | D4 |
| Slag yard, uplink disc | 449-575; 289-415 | Outside, nothing above | The Warden and pods drop here; F8 |
| Quay, test yard, dock | 508-600; 15-256 | Outside, under crane rails | D6's runway over the apron street |

### 3.2 The casting hall (options B and C)

**Shell.** The M4 wall lines of the canyon block, x 212-402, z 132-291 (190 x 159 m, 30,210 m², 10.5 percent of the map). The south line steps to z 140 between x 212 and 254 so Checkpoint 2's plaza keeps its rect (F4). Walls rise to 36 m.

**Heights.**

- Roof deck 36 to 40 m (a 4 m truss zone), with a ridge monitor to 44.
- Clear height 36 m: 4.5 mechs, more than two jet apexes (about 15 m), room for the chase camera, and 5 m over the tallest battery.
- Layers inside: a 9 m deck (one jet, like the catwalk relay), 14 m galleries (the map's deck standard), and crane bridges with tops at 22 to 24 m on rails along the column lines.
- Columns 4 x 4 m on a 24 m grid. They hold the roof and give cover.

**What stands inside.** Four of the five halls stay as solid **furnace batteries**, with the same footprints, heights and roofs: (220,140) 30 m, (287,140) 27 m, (220,218) 31 m, (349,218) 31 m. Their roofs become an indoor roof level under the trusses. The fifth hall, (285,218), the lowest at 24 m, is **removed** to open the pour floor.

| Interior space | Rect (x; z) | Size | Character |
| --- | --- | --- | --- |
| Pour floor | 260-349; 193-271 | 89 x 78 m, 6,940 m² | Wide. Two 44 m crane bays (column line x 304), a ladle crane, moulds as 2 to 4 m cover, glow from the batteries |
| South aisle | 262-287; 132-193 | 25 x 61 | Narrow. Between two batteries, a pipe bridge at 14 m |
| Cross aisle, west | 212-260; 193-218 | 48 x 25 | Narrow. To the canyon-street gate |
| Mill bay | 328-402; 132-193 | 74 x 61, 4,510 m² | Wide. Roller tables as long low cover |
| East aisle | 390-402; 193-291 | 12 x 98 | Very narrow. A flank route |

Fightable floor under the roof is about 15,150 m², ten times the covered ground today.

**Roof openings** (pods, relay beams, smoke, daylight shafts):

- OA, the oculus over the pour floor: x 288-320, z 216-248 (32 x 32 m).
- OB, a monitor slot over the south aisle: x 270-278, z 140-190 (8 x 50 m).
- OC, over the mill bay: x 352-376, z 150-174 (24 x 24 m).
- Rule: every interior floor cell lies within 32 m of an opening of at least 12 x 12 m, or of a gate.

**Gates.**

| Gate | Where | Size | Convoy state |
| --- | --- | --- | --- |
| G-S | Avenue wall, x 262-286 | 24 wide, 16 tall | Shut |
| G-N | North wall, x 260-276 (alley O10 widened) | 16 x 16 | Shut; hatch D8 moves into the shutter |
| G-W | x 212, z 197-213, onto the canyon street | 16 x 16 | Shut |
| G-E | x 402, z 258-266, onto the spine | 8 x 12, mech only | Shut |

Shutters need a per-mission flag on a lot, like `hazards[].missions`; that is implementer work (WP6). The 16 m lintels keep the Warden out on purpose.

**Roof jumping.** The roof at 40 m is a new top level, with two ways up:

- A **conveyor incline**: 8 m wide, walkable, rising 1 in 2 from the site-1 gallery deck (14 m, about (226,94)) north over the avenue to the hall roof at about (226,148). Its underside is 14 m or more over the lane, and its legs stand outside the lane and plaza.
- A **stepped annex** on the north face in the sealed island x 214-258, z 271-291: eight roofs from 12 to 40 m, 4 m apart.

From the roof a mech **drops through the oculus** onto the pour floor. That gives one roof run from the container stair to the gallery, the incline, the hall roof and the oculus, ending on a relay.

### 3.3 Missions on the plan (option B)

- **Uplink route:** (32,66) to (130,92) to (130,116) to (274,116), in by G-S to (274,205), across the pour floor to (304,232), out by G-N at (268,291) to (268,305), then as today to (384,305), (384,350), (512,352). About 770 m, with **182 m under the roof (24 percent)**. The width mix along it is 24 m street, 25 m aisle, 89 m floor, 16 m gate, then street.
- **Relays (3; kr0's call, since the spots were ruled on 2026-11-23):**
  - Keep `smelter-yard` (144,0,335).
  - Keep `furnace-catwalk` (210,9,42) as the roof relay.
  - Move `plate-gantry` to the pour floor at about (304,0,232): the "under" relay, under the ladle crane, with its sky beam rising through the oculus.
  - If kr0 keeps all three where they are, the hall is still on the route but holds no objective, which weakens it.
- **Convoy lane:** the centreline, stops, plazas, hazards H1 to H8 and doors do not move. The four hall gates are shut, so the corridor is as tight as today. It gains overhead crossings (3.4) and the hall's 36 m south and west walls in place of sky over 8 m walls. Lift pocket 3 at (306,24,269) is on the removed hall and must move to a battery roof; recheck the 60 degree rule.
- **Strike and Sabotage sites:** all three compounds, supports and charge posts stay (ladle gantry, smelter yard, pump house), so F6, F7 and F11 are untouched. The roof route to site 1 improves through the incline.
- **Uplink disc, the Warden, pods:** unchanged. Indoor pods fall through OA to OC only; whether pod and wave landing code can be limited to open-sky cells is WP0.

### 3.4 Outside: enclosure, overhead, repetition (all options)

- **Stove row** (the reference's "rows of stoves"): 6 stoves, 16 m across, 36 m tall, domed, at a 24 m pitch on x 74-90, centres z 166, 190, 214, 238, 262, 286.
  - It replaces H1 and the three container stacks on that strip.
  - A hot-blast main (3 m, at 20 m up on trestles) runs along x 92-96 and crosses the west road at z 150 and z 296.
  - The two branch-B perches at (98,176) and (98,256) read as stove service decks.
  - The 8 m gaps between stoves are mech-wide slots.
  - Check ambush mark 9 (100,229) for its 10 m ring.
  - **Trade-off for kr0:** the row stands in front of the far furnace view from the west leg (captures 03 and 04, edit 1 of 2026-11-23). An in-play 36 m unit at 50 m fills about 37 degrees of the frame against the far furnace's 12. To keep the far view, drop stoves 3 and 4 for a 56 m window.
- **Overhead crossings:** one pipe bridge or crane rail at least every 48 m on both routes, underside 14 m or more, legs off the lane, view-only spans on solid towers as the C1 group does today. That is about 26 on the Convoy lane and 10 on the Uplink's outside legs, against 3 today. Build D8's P2 and D6 as section 13 already specifies.
- **Leg ends:** a 24 m valve portal over the spine and north street junction (x 404-428, z 293-317, legs outside the lane fillet) so leg 3 ends on a works piece. The hall's south face and the incline end leg 1.
- **Tower farm:** optionally raise the north pair to 64 to 72 m (section 12 says 40 to 55) for a stepped farm. Recheck K21 and K25 for the uplink read.
- **Ground:** every open tile off a street becomes a named yard (slab stacks, coil racks, slag heaps, rail) with a stain and paint decal set. No bare asphalt wider than 40 m beside a route.
- **Horizon:** cap or swap the grey slab cards east and south for O4's rail yard and plant silhouettes.

### 3.5 Scope options

| | A: re-skin and densify | B: one great hall plus A (recommended) | C: mostly interior |
| --- | --- | --- | --- |
| What | 3.4 and section 4 only. No interior | A plus the casting hall, the route through it, one relay inside | B plus a roof over the avenue, canyon street and north street (x 146-430, z 100-320, about 62,500 m², slotted over each street axis), an enterable 40 m assembly bay, and Strike site 1 moved indoors |
| Under roof | Uplink 0%, Convoy 2% | Uplink 24%, Convoy 2% | Uplink about 45%, Convoy about 55% |
| Built ground | about 20% | about 27% | about 40% |
| Map work | About 21 lot id swaps, 1 lot removed, 6 stoves, about 35 crossing groups (about 100 kit pieces), yard dressing. No mark moves | A plus: 1 hall removed, a roof (about 8 slabs), about 20 columns, 4 gates, 2 roof ways; about 15 marks and lots reseated (bridge K7, lift pocket 3, door D8, ambush (272,281), dock and trenches of bay 3, RoofEdge 0); route and one relay | A full re-author of the lane's surroundings; all nine hazards, eleven doors and twenty ambush marks rechecked under a roof; the lint rewritten for covered streets |
| Non-map work | New kit shapes; halls re-dressed | WP0 answers; mission-flagged gates; indoor light and roof fade for the camera | All of B at four times the area; performance; Convoy retuned |
| Size | M, one slice | L, two slices (shell and route, then dressing and light) | XL, four or more slices. It reopens M4, which works |
| Risk | Low. Fixes the "town" read, not "inside" | Medium. One contained interior with open sky 32 m away everywhere | High. Covered streets fight pods, beams, roof jumping and the tight-corridor work |

**Why B.**

- It answers kr0's question with one room big enough to feel like the references.
- It uses the block that is already walled.
- It leaves the Convoy lane, all three sites and the disc alone.
- It keeps sky within 32 m of any indoor cell, so pods, beams and the camera have an exit.
- A alone will still feel like walking past the factory. C puts the working corridor at risk for a gain B mostly delivers.

## 4. Housing

kr0's standing rules: hand-built maps from the kr0 kit and the Foundry kits; H1 to H6 accepted as real buildings (2026-11-20). I propose keeping the masses and changing what they are, so marks, the lint rects and yesterday's roof run survive.

| Rect | Today | Proposal | Footprint |
| --- | --- | --- | --- |
| H1 west front (64-92; 200-216) | Tenement, 19 m | **Remove.** The stove row takes the strip. The roof plank at (56,18,204) goes | minus 448 |
| H2 west back (8-56; 156-300) | 3 tenements, 19, 19, 22 | **Stock house:** three ore bunkers at the same footprints and heights, a conveyor gallery on the roofs. The 144 m roof run stays. One soot colour, no shop fronts, a works number stencil | 6,912 converted |
| H3 run south-east (368-488; 0-36) | 3 tenements, 22 to 25 | **Worker barracks**, the only housing left: at the map edge, behind its back lane, facing the Pickup. One company colour, numbered blocks, barred base bays, a State poster board. Shop neon only at the base | 3,744 kept |
| H4 rail side (120-336; 0-16) | 8 workshops, 10 to 16 | **Rail maintenance sheds:** same lots, Rust shutters, no signs | 2,560 converted |
| H5 east lane (348-368; 420-464) | Workshop, 10 | **Valve house** for the tower farm | 880 converted |
| H6 (384-396; 176-192) | Workshop, 23 | **Switch room**; inside the mill bay in B | 192 converted |

Result: housing falls from 14,736 m² (38 percent of built) to 3,744 m² (about 5 percent of B's built ground), all in one row at the edge, and none within 80 m of the Uplink route. 448 m² is removed and 10,544 m² changes kind.

The 12 scrap-yard container stacks stay as cover but lose teal: Rust, Stone and one Ochre in four.

## 5. Work packages

Sizes: S under a day, M one slice, L two slices.

| # | Package | Owner | Files | Size | Depends on |
| --- | --- | --- | --- | --- | --- |
| WP0 | **Feasibility of a roof**, answered before B starts: can pods and waves be limited to open-sky cells; does the nav path under a 36 m roof (`NavClear` 11); which lint rules read the top-surface heightmap (F6 roof reach, L3, K12) and what they do with a covered floor; chase-camera behaviour indoors; voxel and light cost of a 30,000 m² roof | architect, with implementer and tech-artist | A plan on `BOARD.md`; `design/prototypes/hardlight-tdd.md`; reads `Gen/Tests/FoundryMapLintTests.cs`, `Gen/Maps/AuthoredMap.cs` | S | kr0 picks A, B or C |
| WP1 | **Rule text:** section 6 below into `design/city-planning.md` once kr0 accepts; the as-built sizes that push it past 200 lines move to `design/prototypes/hardlight.md` | city-planner, architect | `design/city-planning.md`, `design/prototypes/hardlight.md` | S | kr0's yes |
| WP2 | **Concept sheets:** a casting-hall interior at game camera (pour floor, crane level, oculus shaft); the stove row and pipe canyon; the barracks row; a zone map board of 3.1 | art-director | `art/specs/`, `art/drafts/` | M | kr0 picks an option |
| WP3 | **Kit, exterior pieces (Blender):** stove 16 x 36 with dome and hot ring; trestle and pipe bridge at 14 and 20 m (2.5 and 4 m pipes, elbows, expansion loops); valve portal 24 m; ore bunker skin; barracks skin; yard crane; conveyor incline 8 m at 1 in 2; one LOD each | tech-artist | `art/hardlight/kit/foundry/`, `Gen/Maps/FoundryKitShapes.cs` (shape ids, implementer), the kit views | M | WP2 |
| WP4 | **Kit, interior pieces (Blender):** roof truss bay 24 m with monitor; column 4 x 4 x 36; crane rail and bridge with a ladle; battery face (tap holes, WinWarm glow); roller table; mould rows; gate shutter 24 x 16 and 16 x 16; oculus rim | tech-artist | as WP3 | M | WP2, WP0 |
| WP5 | **Map pass A:** housing swaps and H1 removal (section 4), stove row, crossings on both routes, valve portal, D6 and P2, yard dressing, container recolour | implementer (map data), city-planner review | `Resources/Maps/foundry.json`, `Gen/Tests/FoundryMapLintTests.cs` (K5, K8, K9 kinds; new MF checks) | M | WP3; the stove trade-off answered |
| WP6 | **Map pass B, shell and route:** remove hall (285,218); roof, columns, 4 gates with a mission flag; the incline and annex; reseat about 15 marks; new `ext.level.route`; relay move if kr0 agrees | implementer | `foundry.json`, `Gen/Maps/AuthoredMap.cs` and `FoundryMapMissions.cs` (gate flag), lint tests (K7, F6, F16, L-rules) | L | WP0, WP4, WP5 |
| WP7 | **Hall re-dress and palette:** the hall recipe loses `bay-window` grids, `wall-ac`, cables and kiosks, and gains buttresses, pipe runs and one clerestory strip; Slate lane walls to Rust plate or Stone; saturation down outside crew colours; indoor light (WinWarm pools, shafts through openings); haze so far units fade | tech-artist | claimed `unity/Assets/Hardlight/{Shaders,Ink,Runtime}`; the recipe row in `design/city-planning.md` section 13 (city-planner) | M | WP1; can start with A |
| WP8 | **Camera and roof fade indoors;** relay beam through the oculus; pod trails through openings | juicer, tech-artist | `unity/Assets/Hardlight/Runtime` (views only) | M | WP0, WP6 |
| WP9 | **Outskirts:** swap the slab cards east and south for a rail yard and plant silhouettes (O4) | tech-artist | the outskirts view files | S | none |
| WP10 | **Audits:** exploit-hunter (the incline over the lane, hall roof and oculus drop, stove gaps, shut gates in Convoy); game-feel (Uplink pacing with a 182 m interior); playtester captures on the same cameras as `furnace/after` plus three indoor ones | exploit-hunter, game-feel, playtester | `feedback/synthetic/...`, `art/hardlight/playtest/` | S each | WP5, then WP6 |

Order: WP0 and WP2 first, in parallel. A (WP3, WP5, WP7, WP9) can ship while B's kit (WP4) is made.

## 6. Proposed rule text ("Megafactory read", for section 12; every number a tunable)

> **Megafactory read (proposed, 2026-11-24).** The Foundry Belt is one works, not a town. Measured on the authored map, sampled every 4 m:
> - **MF1 Kinds.** Housing kinds cover at most 10 percent of built ground, stand in one barracks row at the map edge, and none within 80 m of the Uplink route. No hall, shed or works building carries window grids, wall AC, cable bundles or shop fronts.
> - **MF2 Coverage.** Built ground is at least 25 percent of the map. No unnamed open ground wider than 40 m lies beside a route; every yard has a use and its dressing.
> - **MF3 Enclosure.** On each mission route, at least 40 percent of samples have a face 16 m or taller within 20 m on both sides.
> - **MF4 Overhead.** At least 20 percent of each route's samples have structure 12 to 48 m above them, with a crossing at least every 48 m outdoors. Nothing hangs under 12 m (K10); overhead spans keep their legs out of lanes and plazas.
> - **MF5 Interior.** One roofed hall on the Uplink route: 6,000 m² or more of joined fightable floor, 32 m or more clear, a wide floor (40 m or more) and an aisle (25 m or less), at least 20 percent of the route under its roof. Every indoor floor cell is within 32 m of a roof opening of 12 x 12 m or more, or of a gate. A relay indoors stands under an opening of 16 x 16 m or more. The uplink disc stays open to the sky (F8).
> - **MF6 Repetition.** At least three families of giant unit (16 m or taller), each with 4 or more identical units at an even pitch in one row or grid: stoves, towers, column bays, tanks.
> - **MF7 Sightlines.** Every route leg of 60 m or more ends on a works piece 24 m or taller within 250 m, or on a gate into one; never on a wall under 12 m with sky above, never on housing.
> - **MF8 Ladder.** In-play roofs give a rung at each of 8, 14, 24 to 31, 36 to 44, 60 and 96 m; the 36 to 44 rung holds at least 20 percent of built ground.
> - **MF9 Palette.** Works masses are Rust, Stone and gunmetal. Ochre is safety marking only. AwnTeal appears only on barracks base bays. WinWarm is furnace glow. All of section 4's colour roles hold.

Section 12's hall row would gain "casting hall: shell to 36, roof 36 to 44, batteries 24 to 31 inside". Section 13's hall recipe would change as in WP7.

Values today: MF1 38 percent; MF2 13.4; MF3 0 and 2; MF4 1.1 and 3.2; MF5 none; MF6 none (4 towers in a square is the nearest); MF7 2 of 5 legs; MF8 0 percent in that rung.

## 7. Questions for kr0

1. A, B or C? (I recommend B.)
2. May the `plate-gantry` relay move onto the pour floor under the oculus?
3. Stove row in front of the far furnace view, or a 56 m window kept for it?
4. Housing: is one barracks row at the edge enough, with H2 and H4 becoming works buildings on the same footprints?

## Hand-off

- Orchestrator: put the four questions to kr0 (`review/questions.json` when a sync is asked for). Nothing is on the Review Desk.
- Architect: WP0 first; its answers decide whether B is L or larger.
- RAG queries I could not run (no Bash): `npm run lore:ask -- "who lives and works in the Foundry Belt"`, `npm run lore:ask -- "State war machine foundry workers barracks"`, `npm run art:find -- "foundry interior casting hall"`, `npm run art:find -- "megacity district cyber-factory"`.
