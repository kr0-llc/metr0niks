# City planner review: the authored Foundry map (2026-11-23)

Review mode, on paper and on captures. Read: `unity/Assets/Hardlight/Resources/Maps/foundry.json` (all of it), `DistrictProfile.Foundry`, `Gen/Tests/FoundryMapLintTests.cs` (F2, F6 roof reach, K8, K9, K5, R5), the plans `design/plans/2026-11-23-foundry-authored-map.md` and `-m4-lane-edits.md`, the furnace read (`art/hardlight/playtest/2026-11-23-foundry-furnace/README.md` with `after/`), the game-feel relay tour (`feedback/synthetic/game-feel/2026-11-23-foundry-relay-tour.md`), and the captures `2026-11-23-foundry-fixed-map/02-overview-top.jpg` and `furnace/after/03-uplink-west-leg-day.jpg`. No game files edited. Coordinates are x east, z north, y up, in metres (1 voxel = 1 m; the mech is 8 m tall and 3.12 m wide).

kr0's rulings held as fixed: a few solid hand-built maps from the kr0 kit and the Foundry kits; a good mix of narrow and wide streets (narrow is cyberpunk); roof jumping matters; the Convoy route is a tight corridor with usable hazards; exactly 3 relays per Uplink, spread across the map (smelter-yard 60,0,400; furnace-catwalk 210,9,42 on the roof; plate-gantry 268,0,345; terminal 512,0,352). I keep the relay spots as ruled and suggest only edits around them.

## Verdict

The Convoy corridor is good: walled 24 m streets, 16 m chokes, three 8 m alleys and a 10 m pinch, with hazards over every pocket. Everything off the corridor is weaker. About 90% of the street length is one width (24 to 25 m). Roofs are islands, not runs. The Uplink's west leg still hides the furnace. One long narrow lane on the north edge goes unused. Four edits fix most of this, and none of them needs a rule change (ranked list at the end).

## 1. Street width mix

| Width | Where | Length (approx.) |
| --- | --- | --- |
| 24 m (F2's `St`, walled by M4) | run, avenue, north street, west road, spine N and S, east lane, canyon street, quay apron, dock road (all 10 profile streets) | about 1,850 m |
| 24 to 25 m | the five hall canyons (x 262 to 287, x 260 to 285, x 325 to 349, the z 193 to 218 cross canyon) | about 330 m |
| 16 m | the eight chokes and gates (O1, O3, O5, O7, O8, O9, O11, O2); the H3 back lane x 380 to 428, z 36 to 52; the spur pocket | chokes are 2 to 4 m deep; back lane about 50 m |
| 14 m | margin pocket x 430 to 444, z 210 to 250 | 40 m |
| 10 m | the pinch, x 300 to 340, z 111 to 121 (rust teeth on top) | 40 m |
| 9 to 17 m | **north service lane** z 455/463 to 472, x 18 to 372 (between the smelter yard wall or pipe fence and the gas main R1) | about 350 m, **used by no mission** |
| 8 m | alleys O4 (x 258 to 266), O6 (z 236 to 244), O10 (x 264 to 272); the H1 and H2 gap x 56 to 64, z 200 to 216; the notches between H4 workshops (7 of them, 16 m deep) and H3 tenements (2, 36 m deep) | the alleys are openings 2 m deep; the gaps are dead-end notches |
| Wide (over 40 m) | scrap yard x 0 to 115, z 0 to 150; west road's open west side (x 56 to 146 at z 200); smelter yard; cooling tower yard; the podium disc (110 m) and quay | the map's other open ground |

**Reading:** the narrow spaces are either 2 m deep openings or dead-end notches. A mech never *walks a narrow street*. The only real narrow street, the north service lane, leads nowhere a mission goes. The wide spaces are fine. What is missing is the middle: 10 to 16 m streets you travel along. The Convoy lane cannot narrow (L-rules and F2), so the narrow streets belong on the Uplink and Strike side, as edits 2 and 4 below propose.

## 2. Roof-jump routes

Measured with the lint's roof model (`RoofReach`: a hop clears at most `RoofGap` 6 m, climbs at most `RoofClimb` 4 m, drops any height). The jet (9 m rise, 15.4 m peak) does more, but roofs that link only by jet don't read as a route.

| Run | Extent | Linked? |
| --- | --- | --- |
| H2 west tenements (party walls) | x 8 to 56, z 156 to 300; 19, 19, then **25 m** | **Breaks at z 252:** the 19 to 25 m step is 6 m, more than the 4 m climb. Two pieces, 96 m and 48 m long |
| H1 tenement | x 64 to 108, z 200 to 216, 19 m | Isolated: an 8 m gap to H2 (x 56 to 64), and 16 m or more to the branch perches (98,176) and (98,256) |
| Furnace-gate bay roof + site-1 gallery + container stair (230 to 248, steps 4/8/12) | x 170 to 248, z 56 to 94, 12 to 17 m | **Connected**, the map's one good street-to-roof run. Its south end stops 12 m short of the catwalk relay (bay z 56, catwalk z 40 to 44) |
| Catwalk relay deck | x 190 to 230, z 40 to 44, top y 9 | Isolated, 4 m deep (GF-6: hard to land on) |
| Halls row 1 / row 2 | row 1: (220..262, h30), (287..328, h27); row 2: (220..260, h31), (285..325, h24), (349..390, h31); east hall (444..490, h31) | Only (287, row 1) and (285, row 2) link, by the K7 conveyor bridge. The other canyons are 24 to 25 m, so no hop crosses them |
| Canyon deck | x 214 to 218, z 146 to 282, top 14 | A ground-level perch, 16 m below the hall roofs |
| Plate gantry deck | x 250 to 286, z 321 to 359, top 14 | **1 m short** of the site-3 compound wall top (stone, z 366, top 12): the gap is 7 m against `RoofGap` 6 |
| H4 workshops | x 120 to 336, z 0 to 16, 10 to 16 m | Eight roofs split by 8 m gaps; south of the rail paint, so R5 forbids bridging them to the catwalk |

**Reading:** there is no roof route a pilot can take *instead of* a street. The best candidates are the west tenements (one step too high), the hall grid (one bridge in five gaps), and gantry, then compound wall, then pump house (1 m short).

## 3. The x 130 sight line to the furnace (keeping K8)

The works stand at about (-250, 405). From the leg's camera point (130, 200), the bearing is yaw -61, and the line runs z = 200 + 0.54 (130 - x). It crosses:

1. **H1 tenement** `tenement-w44-d16-h19-f4-m7-s1` at (64, 200), x 64 to 108, z 200 to 216. The line enters its east face at (108, 212) and leaves its north face at about (100, 216). This is the 20 m block in `after/03`, the one that hides the furnace body. It is already at K8's 19 m floor.
2. H2 lot `tenement-w48-d48-h19-f4-m10-s2` (8, 204): line at x 56 to 34. From a chase eye about 10 m up it stands about 6 degrees high.
3. H2 lot `tenement-w48-d48-h25-f6-m7-s2` (8, 252): line at x 34 to 8. It stands about 8 degrees high and still cuts the hearth and the lower shaft (the furnace body sits under about 10 degrees; only the head frame reaches 14).

**Fix that keeps K8 (no height change on H1):** narrow H1 from 44 to **28 m**: `foundry/housing/tenement-w28-d16-h19-f4-m7-s1` at (64, 200), x 64 to 92. The line then passes x 92 at z 220.5, 4.5 m clear of the roof's north edge. Move its roof tank `foundry/roof/tank-w4-d4-h5` from (96, 208, 19) to (84, 208, 19). This stays on the 4 m lattice and inside H1's rect (64, 196 to 108, 244). It is 10 m or more off every mark (the nearest, ambush leg 9 at (100, 229), stays out). K5 doesn't change: same floors and mass. Then **lower H2's third lot from 25 to 22 m** (`tenement-w48-d48-h22-f5-m7-s2`; K8 allows 22, and 4 + 5 x 3 + 3 = 22). It then differs from its neighbour (19, f4, m10) in floors, and from H1 (f4, m7) in floors, so K5 holds. This takes 3 m off the far block in front of the hearth, **and it joins the H2 roof into one run** (a 19 to 22 m step is a 3 m climb; section 2).

Alternative, if kr0 wants H1 left whole: slide it east-west within its rect, with the same result as long as its north-east corner lies south-west of the line (x 64 to 92 at z 200 to 216 is the largest such footprint). Or split H1 into two lots that frame the furnace: (64..88, z 196..212) and (92..108, z 228..244). That frame is the better picture, but the second lot covers ambush mark 9 (100, 229), which would have to move, so it costs more.

## 4. Dead ends and areas no mission uses

| Area | State | Note |
| --- | --- | --- |
| **North service lane**, z 455 to 472, x 18 to 372 (under the gas main R1 and the pipe fence) | Open, reached from the east lane's north end and the 16 m fence gaps (x 227 to 243, 275 to 291, 323 to 339); west end is a dead end at x 18 | The map's only long narrow street. No relay, stop, site or route uses it |
| Bay off the west road, x 142 to 186, z 256 to 293 | Open on its west side to the west road (the Uplink's x 130 leg), walled on the other three | A 44 x 37 m cul-de-sac beside the Uplink route |
| x 290 to 340, z 80 to 102 (between run and avenue) | Sealed nav island (M4 item 10) | Fill solid, or leave as an island |
| x 214 to 258, z 271 to 291 (south of the north street, west of S5) | Sealed nav island | Fill to the hall's 31 m so the row-2 hall roof grows north (no new low roof by the lane) |
| x 390 to 402 behind the spine's west wall; x 360 to 400, z 80 to 98 | Sealed | As M4 item 10 |
| South-east quadrant x 430 to 600, z 0 to 170 (H3 back lane, siding W5, quay berth, test yard W4, cranes K3/K4) | Open; only the Pickup (504..528, z 36..60) and the Convoy's dock end touch it | The whole east half has **no relay**. Relay spread is x 60 to 268, the west 45% of the map |
| H4 and H3 notches (8 m x 16 to 36 m, open to the map edge) | Dead-end slots | K14 already accepts them; they don't count as narrow streets |

On "spread across the whole map": all three relays sit in the west half, so the tour runs west, south, then all the way back east (GF: 1,155 m against 132 m direct). Moving a relay is kr0's call. If kr0 reopens it, the south-east quadrant is the empty third (for example the test yard W4 at about 586, 0, 114, or the H3 back lane at about 440, 0, 44). As placed, the map can only shorten the walk *to* the relays. The order and pointer fixes are GF-1 and GF-4 (HUD and trail, not map).

## 5. Convoy corridor (spot check)

It holds: one route, walled 24 m streets, chokes at each beat, nine hazards (H1 to H8) each over a pocket or alley, and doors at the pocket backs. One map-side note: all nine hazards are `"missions": "convoy"`. GF-3's H4 at the gantry is the cheapest one to share with the Uplink, since the plate-gantry relay stands in that pocket. That is a data flag on the hazard record, not a layout change.

## 6. Map edits, ranked by effect

1. **H1 narrowed to w28, H2 lot 3 lowered to 22 m** (section 3): opens the furnace body from the x 130 leg and makes the west tenements one 144 m roof run (19, 19, 22). Lots: (64, 200) `tenement-w28-d16-h19-f4-m7-s1`; roof tank to (84, 208, 19); (8, 252) `tenement-w48-d48-h22-f5-m7-s2`; also move its roof shack at (44, 256, **25**) to y 22. Rerun K5, K8, K9, K12, K14 and the furnace captures 03 and 04.
2. **Roof plank between H2 and H1**, closing the 8 m gap at roof height while the alley stays open below (18 m headroom): prim `{"kind":"box","ink":"Deck","x":56,"y":18,"z":204,"w":8,"h":1,"d":8}`. With edit 1 this gives a tenement roof run from z 156 to 300, plus a spur east onto H1, over the Uplink's west leg. It is a flank perch over the west road (the Uplink route, not the Convoy lane). Ask the exploit-hunter (a 19 m roof over the route) and rerun K12.
3. **Catwalk relay landing pad (GF-6)**: prim `{"kind":"box","ink":"Deck","x":206,"y":8,"z":36,"w":8,"h":1,"d":8}` (x 206 to 214, z 36 to 44, top 9), so the roof relay has an 8 x 8 landing. Plus a 4 m wide plank from the bay roof south edge to the catwalk: `{"kind":"box","ink":"Deck","x":206,"y":11,"z":44,"w":4,"h":1,"d":12}` (z 44 to 56, top 12, sloping down by drops). The relay then becomes the end of the map's one good roof run (container stair, gallery, bay roof, catwalk) instead of a lone jet hop. Check F4 (the crane-gate plaza fixtures already list `M4Lane.Catwalk`; the plank lies over the plaza's south strip, not the truck lane) and L3.
4. **Use the north service lane as the narrow street**: give the Strike or Uplink a reason to take it. Cheapest is a 12 m gate in the smelter yard's north wall (prim `Rust (18,0,453) w136 h12 d2` split into x 18 to 54 and x 66 to 154, gap x 54 to 66). The smelter-yard relay (60, 400) then has a back way out north and east along a 9 to 17 m lane, under the gas main, to the east lane and the terminal side. Check F6 site 2 (roof reach with the gate shut: a new street way in is fine for the roof test, but M7's "plantable from the south" needs a look) and K14. Then dress the lane (lamps, vents, signs) so it reads as a back alley.
5. **Gantry to compound wall, 1 m short**: lengthen the gantry deck's north end by 2 m, or add a 2 x 2 step on the wall. Prim `{"kind":"box","ink":"Ochre","x":262,"y":12,"z":359,"w":12,"h":2,"d":2}` (top 14 at z 359 to 361, on the pocket's north wall). This links the plate-gantry relay's perch to the site-3 wall top and the pump-house roof at 12 m. Check L8 (the pocket stays 40 x 40 on the ground) and the plate pocket's door rule.
6. **Second conveyor bridge** between halls row 1 (220, h30) and row 2 (220, h31), at x 236 to 240, z 193 to 218 (span 25, underside 14). With the existing one this makes a four-hall roof grid. **Needs K7 to allow more than one bridge** (architect, lint change).
7. **Fill the sealed island** x 214 to 258, z 271 to 291 to 31 m (the row-2 hall extended north): removes a nav island without making a low roof by the north street.
8. Lowest: planks over the H4 workshop gaps make a 216 m south-edge run, but R5 forbids carrying it over the rail paint to the catwalk. Without that it leads nowhere. Skip unless R5 gets an overpass exception (kr0).

## Hand-off

- Implementer (quick fix track, map data only): edits 1 to 3. Then run the lint (`npm run simtest`, FoundryMapLint) and recapture `furnace/after/03` and `04` with the same cameras.
- Architect: edit 4 (mission use of the north lane, M7 plantability), edit 6 (K7 plural). Relay spread in the east half is a question for kr0.
- Exploit-hunter: edits 2, 3 and 5 add standable roof by routes.
- RAG queries I could not run (no Bash): `npm run lore:ask -- "Foundry Belt north service lane gas main"` and `npm run art:find -- "foundry back alley under pipes"` to dress the lane in edit 4.
