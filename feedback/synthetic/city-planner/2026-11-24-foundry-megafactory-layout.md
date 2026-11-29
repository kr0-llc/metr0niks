# Foundry Belt: why it reads as a town, and how to put the crew inside (city-planner, 2026-11-24)

kr0 (2026-11-24): "I still feel like the map doesn't read like mega factory industrial dystopian. Shouldn't we be inside? For some of it." References: `art/hardlight/refs/2026-11-24-megafactory-kr0/` (01 a pipe sea under smog, 02 an enclosed melt hall with ladle cranes and catwalk layers, 03 a casting floor). Read: `unity/Assets/Hardlight/Resources/Maps/foundry.json` (M4 hand edit), `design/city-planning.md` s12, s13 (K1-K25 and the furnace exception), `design/plans/2026-11-23-foundry-authored-map.md`, GDD The district, The campaign (Convoy), captures `2026-11-24-foundry-screencast/contact-sheet.jpg`, `2026-11-23-foundry-fixed-map/01, 02, 05`. Scope: layout and space only. Read-only: nothing here is a rule until the architect plans it and kr0 says yes where marked. Every number is a tunable (T). Common nouns only (casting hall, rolling mill, pump hall, company barracks); no new proper nouns.

**Short answer to kr0: yes.** Three stretches should be inside: a **casting hall** the Convoy truck drives through between the furnace gate and the rail crossing, a **rolling-mill aisle** over the canyon street (Convoy act 3), and a **pump hall** at Sabotage site 3. The Uplink yard stays under the sky (the Warden, the perches and the sky beams need it). Roofing the lane costs much less than hollowing out the halls: the halls stay solid and become the walls of the interior.

## 1. Why it reads as a town (newest problem first)

1. **Housing is half the built map.** The file holds 7 tenements and 10 workshop blocks (H1-H6) against 6 halls and 1 shed. Their footprints are about the same: housing about 14,700 m², halls and shed about 14,400 m². The run's whole south side (x 120-336, z 0-16) is a row of workshops, its east end (x 368-488, z 0-36) tenements, and the Uplink's long leg up the west road (x 130) passes a tenement (H1) and three more behind it (H2). At mech height, windowed blocks with shop shutters decide what the district is.
2. **The halls are dressed as apartments.** Capture `05-play-camera-canyon-street` shows the east hall (x 220, h 30) with a regular grid of windows, wall AC units, cable bundles and shop-like base bays. From the chase camera it reads as a tenement. The s13 hall recipe allows `bay-window`/`-pair`, `wall-ac` and `cable-bundle` on halls. In a works these belong to housing only.
3. **The plan is a block grid.** Each hall stands alone on its own lot with a 24-25 m gap on every side (canyon gaps x 262-287 and 325-349; the row gap z 193-218), and each one is only 40-46 x 44-53 m. That is the pattern of city blocks. A works is continuous: long sheds joined side by side, with the process (rail, conveyor, pipe, crane) running from one into the next. Nothing on our map joins two halls except one 4 m conveyor bridge at x 296.
4. **Nobody ever goes inside.** Every hall is a solid voxel box, so the factory is something the player only ever sees from outside. The one roofed piece on the lane is the furnace gate bay (12 m roof). References 02 and 03 are both interiors.
5. **There is too much sky and too much floor.** Roofed share of the whole 600 x 480 map is about 14%. In the play core (x 115-430, z 40-320, about 88,000 m²) it is about 18%. An integrated works core is 40-60% roofed. The overview captures (`01`, `02`) show islands on a flat grey floor, and the chase camera sees about a third of the frame as sky on most lane streets.
6. **There is no overhead layer over the lanes.** Things over a street today: the gallery (14 m, connector mouth), the furnace gate bay roof, conveyor bridge C1 and gantry K1 at the plate store, and the dock deck. The giant pipe run R1 (x 102-334) is on the map's north edge (z 472-480), where no mission goes. Reference 01's pipe sea is nowhere a player stands.
7. **The process is backdrop.** The blast furnace (x < 0), the plant (z > 480) and the assembly bay (x > 600) are view-only and off the map. In play the works is a smelter box and generic halls. The heroes make the horizon read industrial while the street level reads residential.
8. **The streets read as roads.** Lanes are 24-32 m of paving with painted lines, kerbs, sodium street masts and zebra-like stop rings. This is the tech-artist's area, but it is a layout signal too: a works floor has rails in the floor, steel plate, slag crust and pits.

What already works and must stay: the M4 lane walls (24 m wall to wall, 16 m chokes, 8 m side openings), the hazards hanging over the gaps, the bund wall on the north street, the furnace gate bay, the towers and stack as K-ladder heroes, K25 with the furnace exception, the relays (smelter yard, furnace catwalk, plate gantry; moved today, kr0 2026-11-24), and 90 m or more between relays.

## 2. Rules for an interior (proposed, for s12/s13 once the architect plans it)

- **I1 Size.** Clear height (floor to roof underside) at least 28 m (T 28-32). The reason: the lens sits 7.5 m over the mech, and an interior deck may stand at 14 m, so 14 + 7.5 + 6.5 of margin = 28. Width at least 40 m where a Convoy lane runs through (the 24 m lane plus aisles), so the hall is wider than it is tall and does not read as a tube. A covered passage under 40 m wide may be at most 48 m long.
- **I2 Camera.** At rest pitch 12 degrees and FOV 60, the top ray rises 18 degrees over the horizon and meets a 30 m roof about 69 m ahead, so the roof fills the top quarter to third of the frame. That is the "inside" read. No standable interior surface may be higher than the roof underside minus 16 m, so the lens never meets the roof. The Convoy gate pull-back (`ChaseCamera`) is clamped under the roof. The occlusion fade (`look fade`, `FadeKeep` 13 m) handles the walls. The furnace bay's roof fade generalises to every interior roof for the top views and the minimap export.
- **I3 Roof.** S voxels 2 m thick (blocks sight, drones and sniper lines), **immune** like the gallery legs. Its columns are immune too. No roof part may fall into the lane (F13 unchanged). The top is toothed or sawtooth, never standable (the lint keeps the dock deck as the one standable piece over the lane). The roof carries a monitor or skylight strip as D for light shafts. The walls stay S and breakable: GDD Destruction still holds, and a breach is a new door.
- **I4 Spawns and pods.** No drop or landing cell under a roof. Enemies enter an interior only through a spawn door (the M4 `doors` records) or an open end. Pod pads, relays and the Uplink disc stay under open sky.
- **I5 Ends.** Each interior has two end portals at least 24 m wide and 20 m tall on the lane, and each portal frames a hero or a stop (K21's job, done by framing).
- **I6 Overhead layer.** Along every lane street there is an overhead element (roof, crane runway, pipe rack, conveyor, gantry) at least every 64 m of lane. Its underside is at least 14 m over a street (K20), its legs at least 4 m off the street edge and the truck lane, never in a plaza rect, and it crosses no Perch, SniperSpot or Turret line to the lane or the disc (K11 rule 3).
- **I7 Sky share (capture check).** Roofed share of the play core at least 40% (today about 18%). From the chase camera at rest on lane samples, sky at most 25% of the frame on at least half the core samples.

## 3. The changes, ranked (coordinates are x range, z range, in metres; origin south-west)

### C1 Casting hall over the run (Convoy act 2's first beat) - L
- **Where:** x 244-316, z 42-102 (72 x 60 m). The west wall stands 8 m off the furnace gate's console (236, 60). The east portal is 8 m short of the rail-crossing truck (330, 66; truck x 324-336). The south wall keeps 8 m off the spur band (z 18-34). The north wall is the avenue's south wall (z 100-102), raised to the hall, so the avenue gets a hall frontage too.
- **Section:** roof underside 30, top 34 (sawtooth). Two column lines on the M4 lane walls (z 52-54 and z 78-80), 2 x 2 m every 16 m, at least 4 m off the truck lane plus 4 m (z 58-74). That gives three aisles: south 10 m (z 42-52), lane 24 m (z 54-78), north 20 m (z 80-100). A crane runway at 24 m over the lane aisle carries two overhead ladle cranes (bridge 26 m span, ladle 6 m across).
- **What it carries:** H2b (pour, rect 252-288 x 82-100) and H8 (sweep, pivot 270,91) are already inside, re-dressed as the ladle crane's pour and the charging-machine arm. Door D3 (287, 91) is the north aisle's side door. The leg 2/3 ambush pockets (256, 86), (276, 92) and (268, 46) become aisle pockets. The cover skips (282, 57) stay. New ladle stands and casting pits (S, 4-6 m) go in the side aisles only, as the 60-80 m cover rule asks.
- **Optional phase 2, the melt shop (kr0):** extend west to x 168 over Sabotage site 1 (gallery, vats, legs) and the furnace gate bay, making one 148 m melt shop. The furnace-catwalk relay (210, 9, 42) would then sit inside, still one jet up, with its sky beam drawn through a roof lantern. Do it only after C1 plays well.

### C2 Housing becomes works, one barracks kept - M
- Keep **H2** (x 8-56, z 156-308) as the **company barracks**: the one housing block, walled (the existing west wall line plus a 6 m fence on its east side with one gate), State posters, shop neon cut to two signs. Dystopia lives here: workers penned behind the works.
- **H1** (x 64-108, z 196-244): a substation (switch house 12 m, transformer rows, 2 lattice pylons at most 24 m), kept off both branch B gantries' sight lines.
- **H3** (x 368-488, z 0-36): a tank farm (4 tanks 16-20 m across, 18-24 m tall, in a 3 m bund), at least 16 m off the Pickup pad.
- **H4** (x 120-336, z 0-16): an ore and coke bunker row (box bins at most 16 m, a belt on top at 16 m) with pipe banks: a works backdrop behind the spur.
- **H5** (x 348-368, z 420-464): a compressor house (louvred shed, 12-16 m).
- **H6** (384, 176, 12 x 16 x 23): a bag house (box on legs with hoppers).
- Footprints and caps unchanged, so F3/F5/F7/F13/F16 and K8/K9 hold. Cages, shacks and shop neon leave with the tenements.

### C3 Hall facades stop reading as housing - S rules, M kit
- s13 hall recipe: middles draw only `bay-blank`, `bay-plated` and a new `bay-louvre`. Windows only as one clerestory course under the cornice. No `wall-ac` or `cable-bundle` on halls (they stay on tenements and State pieces). Add `duct-riser` (2-3 m round, base to roof, every 3-4 bays, ref 02's walls of ducts), a `pipe-bank-h` (3 pipes at 8-12 m along long faces) and a big `bay-charging-door` (12 x 16) on lane faces. The K4 check changes to match.

### C4 Rolling-mill aisle over the canyon street (Convoy act 3) - L
- **Where:** x 182-220, z 160-272 (38 x 112 m). The south portal stands just north of checkpoint 2's ring (200, 150; r 8), which stays under the sky. The north portal opens 21 m short of the north street (z 293), with the plate store and its crane framed through it.
- **Section:** roof underside 30, top 33, on column lines at x 186 and x 214 (the M4 lane walls). The existing conveyor deck (x 214-218, z 146-282, y 12-14) becomes the interior catwalk: the east aisle's upper layer and its ambush ledge. The west side, over the shed roof (24 m), is an **open clerestory** (S posts every 8 m), so shed-roof shooters still see down into the lane. A 1.5-2 m roller table (S) runs along the west 4 m strip as cover.
- **What it carries:** H5 (the hopper over the cross alley at z 240) is inside, and the leg 4 pocket (180, 229) is in the west aisle. The row gap (z 193-218) is the mill's east side opening, narrowed to 16 m.
- **Rule it touches:** F16's "roof edges on both sides of branch A" becomes "an upper ambush level on both sides" (the shed clerestory west, the conveyor catwalk east). RoofEdge marks (222, 34, 220) and (178, 24, 198) move to (216, 14, 220) and (180, 24, 198).

### C5 The pipe sea and the overhead layer - M
- **North bund pipe sea** (Convoy act 3 and the Uplink's north street): a 3-tier rack on the bund's north side, x 156-164 and 180-246 and 290-372, z 319-329. Tiers at 6, 10 and 14 m, pipes 1.5-3 m, S below 4 m and D above. Breaks at door D6 (x 164-180), the plate gantry gap (x 246-290) and the east lane gate (x 372-396). The cooling towers rise behind it, as in reference 01.
- **Street crossings** (racks or enclosed conveyor galleries 4 x 4 m, underside 14-16 m, perpendicular, legs on margins):
  - west road (Uplink leg) at z 150 and z 220, off the branch B gantry lines
  - avenue at x 280 and x 372
  - spine at z 150
  - the run at x 118-126 (s13 D8's P2 crossing moved here; between the depot and the weigh-gate plazas, because C1 now covers its old x 296-312)
  - north street at x 214 (the canyon junction, a conveyor gallery from the mill's roof to the bund rack)
- With C1, C4, C1 (conveyor bridge) and K1 counted, every lane street meets I6's 64 m.
- **East margin pipe sea** (x 436-500, z 92-136, the open slag ground): pipe banks and 2 tanks, at most 12 m, along the spine and the avenue's east end.

### C6 Pump hall at Sabotage site 3 - M
- **Where:** the compound, x 240-300, z 366-424 (60 x 58), set between the four cooling towers (6 m clear of each). Roof underside 26, top 30.
- **What it carries:** the service tunnel (portal 345, 395; x 300-345, z 387-403) arrives inside. The old pump house box (x 240-266, z 368-388, 12 m) is the support's plinth, and its roof is the interior gallery (perch 254, 12, 378). The roof route over the fallen chimney and the pipe rack (x 196-240, z 368-376) ends in an 8 x 8 upper door in the west wall at y 6-14 onto that gallery (F6 re-checked). The plate-gantry relay (268, 345) stays outside, 21 m south.
- **Checks:** K8 does not bind (it is an s12 piece). The run-to-tower sight lines clear it (a 53 m tower top over a 30 m roof).

### C7 Link bays join the canyon halls into one works block - M
- Roof the canyon gaps at 24 m as covered passages (8 m S posts at the street edges):
  - south row x 262-287, z 140-193
  - north row x 260-285 and x 325-349, z 218-271
- Each portal is 16 m wide, so the halls read as one row of sheds with doors rather than separate blocks. Trenches and docks in the gaps stay. K6's built share rises, and enemies still route through.

### C8 Assembly bay D4 as an interior - M-L
- The first east hall (x 444-490, z 206-250) is hollowed out: roof 40 (s13 D4), a 24 x 32 door on its south face toward the quay gate stop (480, 184), an overhead crane at 30, and the half-built frame inside.
- Spawn door D11 (455, 210; hatch 22) becomes the bay door, so the quay gate garrison pours out of the hall. The perch at (466, 261, 43) stays on the roof's north edge.
- s13 open item 3 (kr0) still stands.

### Not ranked
- Floor: rails set into the floor, plate and slag crust instead of lane paint (tech-artist).
- Interior light (tech-artist): furnace glow and light shafts.

## 4. Plan sketch (coordinate list for the implementer; foundry.json `lots`/`prims`/`kitPieces`)

```
INTERIORS (roof S, immune, toothed top; walls S breakable; columns immune 2x2)
C1 casting hall    x244-316 z42-102  clear 30 top 34  cols z52-54,z78-80 @16m  runway y24 over z54-78
                   portals W x244 z54-78 (24w x 20h), E x316 z54-78; side door D3 (287,91)
C1b melt shop opt  x168-244 z42-102  same section; encloses site 1 gallery and the furnace gate bay
C4 rolling mill    x182-220 z160-272 clear 30 top 33  cols x186,x214 @16m; catwalk = deck x214-218 y12-14
                   portals S z160, N z272 (x188-212); E opening z193-218 narrowed to 16; W clerestory y24-30 open
C6 pump hall       x240-300 z366-424 clear 26 top 30  tunnel in at x300 z387-403; upper door W x240 z368-376 y6-14
C7 link bays       x262-287 z140-193; x260-285 z218-271; x325-349 z218-271   roof y24, portals 16w
C8 assembly bay    x444-490 z206-250 roof 40, door S face 24w x 32h at x455-479; crane y30
OUTDOOR
C2 H1 substation   x64-108  z196-244 cap 24 | H3 tank farm x368-488 z0-36 cap 24 | H4 bunkers x120-336 z0-16 cap 16
   H5 compressor   x348-368 z420-464 cap 16 | H6 bag house (384,176) 12x16x23  | H2 barracks kept, fenced east side
C5 bund pipe sea   z319-329: x156-164, x180-246, x290-372; tiers y6/10/14
   crossings       west road z150, z220 | avenue x280, x372 | spine z150 | run x118-126 | north st x214 (conveyor gallery)
   margin pipes    x436-500 z92-136 cap 12
UNCHANGED          lane, stops, plazas, control spots, hazards' rects, doors (D3 now inside C1), relays, disc, perches, pads
```

```
 z\x  100       200       300       400       500
 420  hh(H2)   [C6 pump hall]           SPIRE
 320  ====pipe sea on bund=====|gate|      U disc
 300  ------ north street ---------------+
 270        [C4 mill]  hall [C7] hall [C7] hall
 220   H1>sub [C4 mill]  ~~~~row gap~~~~      [C8 bay]
 160        [C4 mill]  hall [C7] hall         quay gate
 116  ----- avenue -------x280--------x372-+
  66  ==run==[W]==[F]==[C1 casting hall]==[R]==+
  10  H4 bunkers..........  H3 tanks
```

## 5. What it costs

- **Camera:** covered by I2. The risks are the gate pull-back meeting a 30 m roof and the top views. The furnace bay's roof fade (`HlInk.hlsl`) must become a per-interior roof fade, so the top views and minimap draw interiors as hatched outlines. Nothing changes the lens at rest.
- **Voxels and sim:** roof slabs are about 10k cells (C1), 8k (C4), 7k (C6) and 3k (C7) against a 27.6M-cell grid. Greedy meshing keeps them to a few hundred quads. A protocol bump and re-recorded Foundry pins for every slice that writes S.
- **Nav and AI, which must be verified before C1 (code I could not run):**
  1. that nav and the walk test treat a floor cell under a 30 m roof as floor, not as the roof top. The Undercity station deck (boss walks under) suggests yes.
  2. that drone flight height stays under the roof minus 4 m inside, and that drones path in through the portals.
  3. that no spawn or drop lands under a roof (I4).
  4. that the H3/H4 drone crush (under 20 m) behaves under a roof.
- **Light:** the sun shadow puts the whole interior in shade, and the hatch fill will crush it. The interior needs a lift: an ambient volume or vertex-lit glow pools, not real URP additional lights (WebGL). Tech-artist.
- **Web budget (30 fps floor):** an estimate, to be measured.
  - Per interior: about 25-40k triangles (truss bays instanced per 16 m, 2 cranes at about 6k, wall duct skins), merged into `HlDressing`'s 32 m regions for +0 materials.
  - C5 pipes: about 20k.
  - C2 swaps housing meshes for works meshes of about the same cost.
  - Interiors hide the skyline from inside but Unity does not occlusion-cull by default, so count them as additive.
- **Sight rules:** K21(c) (each street segment sees a hero) cannot hold inside a roof. Exempt covered segments, and satisfy it with I5's framed portals. K8's five run points move out of C1 (use x 100, 160, 200, 340, 400). Both are mine to amend.

## 6. Who builds what

| Item | city-planner (rules) | implementer (`foundry.json`, lint) | tech-artist | art-director / Blender kit |
| --- | --- | --- | --- | --- |
| C1, C1b, C4, C6, C7, C8 | I1-I7 into s12/s13; F16, K8, K21 amendments | lots/prims for walls, roofs, columns, portals; mark moves; map lint for I1-I6; pins | roof fade per interior, interior light, minimap hatch | roof truss bay (16 m), sawtooth and monitor tops, column with crane bracket, crane runway girder, overhead ladle crane (bridge, trolley, ladle; travel anim), wall duct and stair skins for interior faces, catwalk modules (railing 1.1 m), casting pit, ladle stand, roller table, coil stack |
| C2 | Housing table rewrite | lot swaps, keep footprints | | tank 16/20 m, bunker bin row, bag house, substation pylon, compressor shed, barracks fence and State poster |
| C3 | s13 recipe and K4 | | hall skin swap | `bay-louvre`, `duct-riser`, `pipe-bank-h`, `bay-charging-door` |
| C5 | I6 crossing list | `kitPieces` (solid at 14 m or under or off the street; view over a street) | | pipe rack bay (12 m, 3 tiers, legs), elbows into ground and walls, enclosed conveyor gallery (4 x 4 truss tube) |

**Art-director requests (bullets, concept before Blender):**
- C1 from the chase camera (7.5 m up, 19 m back, pitch 12) with the truck in the lane under two ladle cranes, in the ink look, dark with furnace glow.
- The C4 mill aisle with the catwalk and the shed clerestory.
- A top-down works map board with interiors hatched.
- A sheet of the C2 works kinds next to one barracks block.

## 7. kr0 decisions needed

1. **Roofed Convoy lane** (C1, C4): a new map rule. The lane may run under an immune, non-standable roof, with clear height at least 28 m. It amends the M4 plan, and GDD-D194's "tight lane" wording if the architect thinks it does.
2. **Housing** (C2): reverses kr0's 2026-11-20 Review Desk choice of H1-H6 as real housing with shop neon. Keep H2 only, as fenced barracks?
3. **Hall recipe** (C3): narrows kr0's 2026-11-20 marks (window pairs, Quaternius wall AC on halls).
4. **C1b melt shop**: brings Sabotage site 1 and the furnace-catwalk relay indoors. The GDD relay text still holds ("one jet up"), but the sky beam draws through a lantern.
5. **C8**: s13 open item 3 (east hall to 40 m).

City-planner-only amendments (no kr0 rule): F16 wording (C4), K8 run points and K21(c) exemption, I1-I7. Architect: whether C6 changes the GDD's Sabotage text (I expect not).

RAG queries not run (no Bash): `art:find "megacity district"`, `art:find "foundry hall interior"`, `art:find "pipe rack"`, `lore:ask "who works in the Foundry Belt"` (for the barracks' tenants).
