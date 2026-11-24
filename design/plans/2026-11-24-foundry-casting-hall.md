# Foundry casting hall over the Convoy run: plan for slices e, f, g (architect, 2026-11-24)

kr0 (2026-11-24): "A plus one casting hall. I do think a big part of map should be inside including for convoy." Sources: `design/plans/2026-11-24-foundry-megafactory.md` S7, the critique's merged list ("the one real difference": small hall over the run first, but 40 m clear, not 30), `design/reports/2026-11-24-foundry-interior-feasibility.md`, city-planner I1-I7, ASSET-106 and `art/hardlight/kit/foundry/blender/hall/hall-pieces.json`, `foundry.json`, `FoundryMapLintTests.cs` (L13 real shot), `design/handoffs/2026-11-23-convoy.md` session 6 (13 items). Nothing here is built. Not done (no shell in this thread): `npm run rag:context`, `lore:ask`. Every wall and column coordinate below is read from the prims at `foundry.json` lines 655-700 and must be re-checked by slice e against the Air prims and `M4Lane.Openings`, which I did not read (marked CHECK).

**Player moment.** The truck rolls out of the furnace gate's daylight into a 40 m dark hall: two ladle cranes overhead, a ladle tipped over the north wall, a pour lamp to shoot, and jets that still clear everything. You shoot the lane from an 8 m deck (outside the truck's 12 m ring, so it does not hold the truck) or from a 16 m perch.
**Fun criteria (game-feel).** Inside reads as inside within 2 s of crossing the portal; the jet arc and the chase camera behave exactly as outside; the pour lamp is findable in under 3 s; the 16 m perch is a risk, not a win; a pilot is never trapped by a roof, deck or portal.

## 1. Sizing (file frame: floor Y 0 = grid y 1, as `FoundryMapLevel` adds 1 to every prim y)

| Item | Value |
| --- | --- |
| Hall outer rect (shell, 2 m walls) | x 244-316, z 40-104 (72 x 64). The clear inside is x 246-314, z 42-102 (68 x 60), the brief's start rect |
| Roofed Convoy lane | leg 0 (z 66, x 76 to 416, no fillet there): x 244-316 = **route m 168-240** (72 m of the 1,100+ m run). No stop inside: furnace gate (206, plaza to x 236) and rail crossing (330, plaza from x 326) are outside; the west wall stands 8 m off the console (236,60) and the east wall 10 m off the rail plaza |
| floorY / ceilY / roofY | 0 / 40 / 42. Voxel roof slab y 40-42 (2 m, immune). 40 m clear, so the camera, jet arc (peak 15.5 + 1) and Netsight (probes from grid y 40, 1 m under the slab; CHECK) need no change. The view trusses and monitor stand on top to y 52.2 (s40 truss 5.78 + monitor 6.4); grid H 96, fine |
| Truss span, columns | s40 trusses across z; column centres z 46 and z 86 (columns 3.6 m wide, voxel 2 x 2); stations x 250, 266, 282, 298, 314 (16 m grid; the x 314 pair sits in the east wall, the (250,86) pair merges into the divider wall x 250-252). Ten `m-column-40` |
| Portals | **W** x 244-246, z 54-78, cut y 0-16 (24 wide, the lane's own width). **E** x 314-316, z 54-78, y 0-16. **N** the existing avenue gap x 258-266 at z 102-104, y 0-12 (D3's mouth). No south portal (south wall z 40-42 solid) |
| Portal note | The kit's `m-portal-16x16` clear opening is 12 x 13.2, narrower than the lane (24) and than the 13.5 m passing room. W and E are voxel cuts 24 x 16 with a plain lintel; view = two kit portal frames' jambs + a lintel box. New piece **m-portal-24x16** is an art request (ASSET-106 addendum); the plain view ships first |
| Open roof bays | **OB-L1** x 250-266, z 54-78 and **OB-L2** x 282-298, z 54-78: the slab hole over the lane (16 x 24 each), truss kept, roof deck and monitor omitted. Any lane point is within about 18 m of an open-sky lane cell (pods and drops snap there) |
| Mezzanines | See the table in section 3. Decks 1 m thick (underside y 8 or 16), legs `mezz-leg-8` (stacked to 16), rails and ladders view-only |
| Ladle cranes | Runways along x (girder at the column corbel y 23.4, rail top y 26) on z 49 and z 83 (3 m inboard of the column centres, gauge 34 = `ladle-crane-bridge-s40`), x 246-314, `m-runway-16` x 4, stops at x 247 and 313. **CR1** parked at x 262 (the pour crane), **CR2** shuttles x 250-314 (view only). Crab travels z 56.5-75.5 (|x| 9.5 about z 66): the ladle reaches z 75.5, so the pour is tipped over the lane's north wall, not at z 82-100. Ladle bottom y 19 (a jet peaks at 16.5) |

## 2. What falls inside

| Thing | Where today | Inside? | Action |
| --- | --- | --- | --- |
| Stops (9) | outside x 244-316 | none | none; the hall is a pass-through (leg 2) |
| **H2b** pour (stop 3) | trigger (262,10,103), rects 252-288 x 82-100 | inside (the pour bay) | rects stay. Trigger **re-seated** to the ladle on CR1: **(262,22,76)**, spout +z over the wall (z 78-80, top grid y 9), stream into the bay. Lamp faces the lane; direct sight from every lane stand (no voxel between), L13 passes by construction (e checks) |
| **H8** sweep (stop 3) | pivot (270,0,91), arm 12, 0-180, trigger (270,12,92) | inside; the half-disc reaches z 103, across the north wall (z 102-104) | pivot **(270,0,89)**, trigger **(270,12,90)** (mast block (269,90) to (269,88)); sector x 258-282, z 89-101, wholly inside. Columns and deck posts stay out of it (nearest column (266,86) is south of z 89) |
| **D3** | pos (287,0,91) facing 1, mouth [281,87,287,95], hatchY 10, routeM 523 | inside | re-seated onto the north gap: pos (262,0,101) facing 3, mouth [258,94,266,100], hatchY 10. Serves the westbound z 116 leg through the gap x 258-266. routeM re-derived from `M4Lane.Openings` (the lint wants gap arc within 2 m). CHECK how the pocket x 252-288 joins the lane through the north lane wall (z 78-80, x 238-342, no gap in the prims I read) |
| D1 (200,101), D2 (350,97) | x 200 / x 350 | outside | none |
| H1 (218,20,88), H7 (221,9,76) | x 194-221 | outside (west of x 244) | none |
| H2a (350,10,102), H3-H6 | x 350 and beyond | outside | none |
| Ambush marks leg 2/3 | (256,86), (276,92), (268,46), (276,92) | inside | (268,46) moves to **(270,46)** (3 m off column (266,46)); (256,86) and (276,92) stay |
| Cover skip (282,57) | lane | inside | stays; leaves 4.4 m past the truck band on the south side |
| South lane-wall alcove x 278-298 z 48-54, south ground z 42-52 | prims 665-668 | inside | stays; the south pocket gets the 8 m deck (sec. 3). CHECK K14: if the sealed south wall (z 40-42, new) cuts its walk link, remove the alcove back wall z 48-50 at x 278-298 |

New voxels in the shell's line: south wall z 40-42 (x 244-316), north wall z 102-104 raised from 8 to y 42 (the existing prims at z 102 stay as the avenue face; trim and frames only on the **inside** of z 102, never on the avenue side, so the 10 m pinch at the barricade (320,0,116) is not narrowed), west and east walls x 244-246 and 314-316 with the W and E cuts.

## 3. The Convoy thread's 13 items (`design/handoffs/2026-11-23-convoy.md` session 6) and the checklist

| # | Item | Answer |
| --- | --- | --- |
| 1 | Drop-ins fall from the sky (45 m) | Slab y 40-42, the drop starts at floor + 45 = y 46, above it. Gated rule: `RaidInteriors.CapDropY(x, z, y)` clamps the start to ceilY - 2 (38) for any x, z inside an interior rect and not under an open bay. Called from `dropIn` (`Raid.cs` about 963-980), the wave start height `RaidEnemies.cs:70`, `RaidSniper.cs:272`. **Convoy owns node choice** (`pickAroundTruck`, `spawnAhead`, `openNodeNear`, `layTruckPod`, `RaidConvoy.cs`, `RaidConvoyStops.cs`) and its open-sky snap; slice f does not edit them, and the two compose (a snapped node under OB-L1/L2 passes the cap unchanged) |
| 2 | Drones | Hover floor + 8; ceiling 40, no trap. Response drones fly in the portals and bays |
| 3 | Sniper perches | The 40 m roof is **not** a perch (immune, non-standable, no perch mark). The 16 m deck DN16 is one (a `Perch` mark). A sniper inside the hall sees the lane from DN16 and DS8 |
| 4 | Door hatches (hatchY 10) | D3' hatch 10 m up over x 258-266, z 94-100; no deck in x 252-288, z 80-104 |
| 5 | H8 sweep | Band inside (above); sweep ignores voxels, view arm is 6 m up, no post in the sector |
| 6 | Pours | H2b's source is the CR1 ladle; lamp faces the lane (above) |
| 7 | Roof play and the roll ring | The slab is immune and 42 m up. **No deck holds the truck:** the stay-near ring (`NearR`) is 12 m from the truck centre (about z 66), and DS8 (z 42-52, 14 m or more off) and DN8 (z 82-90, 16 m or more) and DN16 (z 92-100) are all outside it, so a pilot on any deck is out of the ring (the exploit-hunter's finding; the earlier claim that DS8 holds the truck was wrong). A deck is a shooting perch, not a way to hold the truck. Runner peel unaffected |
| 8 | Truck and spots | Floors at Truck.Y; no change |
| 9 | Pods | Field repair pod laid beside the truck: Convoy's snap puts it on a lane cell under OB-L1/OB-L2 (at most about 18 m from any point of the run; a solo pilot stays inside the 12 m ring while walking to it from a truck inside the bay's range). Convoy's snap does the choosing |
| 10 | Camera pull-back, roof fade | Convoy fixes the deck clipping and the roof fade constants; **g** supplies the generic query and shader (sec. 5) |
| 11 | `RunnerTells` chevrons cap | Convoy; reads `InteriorView.CeilAt(x, z)` from g |
| 12 | Hatch blinks on the wall | Convoy; hatch is 10 m, under the ceiling by 30 m |
| 13 | Sky beams hidden indoors | Convoy hides truck and stop beams; g clamps relay beams only (no relay inside) |

Mezzanine and checklist table (decks at 8 and 16, none over the lane or the pour bay; drones hover 8 over any floor so the two heights are side by side, never stacked):

| Deck | Rect (x, z) | Underside y | Reach | Use |
| --- | --- | --- | --- | --- |
| **DS8** | x 290-314, z 42-50 (3 `mezz-deck-8` + a fourth strip), legs at the corners | 8 | **walk ramp RS**: x 274-290, z 42-48, 0 to 8 over 16 m (1:2, voxel steps of 1 m per 2 m; nav allows 2 up per node), plus a jet from the lane over the 6 m wall (z 52-54) | the 8 m deck over the south pocket: shoots the lane; outside the 12 m ring, so it does not hold the truck. 14 m off the truck centre |
| **DN8** | x 292-314, z 82-90 | 8 | jet from the lane over the lane north wall (top 9) | north 8 m deck, 4 m off the wall |
| **DN16** | x 300-314, z 92-100 | 16 | jet hop from DN8 (8 m), ladder (view) | the sniper perch; outside CR1/CR2's z span (49-83) so the crane never hits it |

- Stairs (`mezz-stair-8`) and ladders are 1.4 m pilot-scale view pieces; a mech climbs only the voxel ramp RS. Legs 3 m or more off the truck band (z 62.4-69.6) and 4 m off the lane band.
- **Passing room:** truck 7.2 m, mech 3.1 m. Lane wall to wall z 54-78 = 24; past the truck 8.4 m each side; the cover skip leaves 4.4 m, still more than 3.1. The 13.5 m total is held (16.8 free). No leg inside z 54-78.
- **Lane 8 m clear, tight corridor:** the M4 lane walls (south z 52-54 h6, north z 78-80 h8) stay; columns stand 6 m or more outside them. Nothing hangs under 8 m inside the band. The crane at y 26-32 and the ladle at 19+ are view only.
- **Jet hops:** 40 clear; the cranes are above the 16.5 m peak.
- **L13:** the lint's real muzzle shot (muzzle 4.55 over feet, 3 m box) is re-run for H2b (262,22,76) and H8 (270,12,90); both lamps are in direct line, nothing between (the old H2b lamp at (262,10,103) behind a lane wall is gone). e adds a test per lamp from stands at 0 and +-6 m.

## 4. The voxel truth (shell immune; interior breakable)

| Solid voxel, **immune** (`District.Immune`, GDD-D164 grounding) | Solid voxel, **breakable** (collapse by connectivity) | View only |
| --- | --- | --- |
| shell walls W, E, S, N (2 m, y 0-42), roof slab y 40-42 with the bay holes, portal lintels and jambs, the 10 columns `m-column-40`, the 8 runway girders `m-runway-16` (they hang on immune columns) | decks `mezz-deck-8`, legs `mezz-leg-8`, ramp RS, props (ladle stand, casting pit in the pour bay, cover skips) | trusses `m-truss-s40`, roof deck, `m-monitor-16`, stairs, ladders, rails, runway stops, the cranes (bridge, crab, ropes, beam, ladle) |

Mapping to `foundry.json`: new `kitPieces` shapes `m/Column40`, `m/Runway16`, `m/Portal` (tag solid, group `H1`, immune list) and `m/MezzDeck`, `m/MezzLeg`, `m/Ramp` (tag solid, group `H1d`, breakable); `m/Truss40`, `m/Monitor16`, `m/RoofDeck`, `m/Stair`, `m/Ladder`, `m/Rail` (tag view, the box and holders form the existing records use). Shell walls and the slab are `prims` boxes with a new ink `Hall` or existing `Slate`, plus `Air` for the W and E cuts, the bays and the gap. Cranes are Runtime objects, not records (animation).

## 5. `ext.interiors` record (schema being built by the other agent)

```
"ext": { "interiors": [ { "id": "casting-hall", "rect": [244,40,316,104], "floorY": 0, "ceilY": 40, "roofY": 42,
  "bays":    [ [250,54,266,78], [282,54,298,78] ],
  "portals": [ {"id":"W","rect":[244,54,246,78],"h":16}, {"id":"E","rect":[314,54,316,78],"h":16}, {"id":"N","rect":[258,102,266,104],"h":12} ] } ] }
```
No format bump (`MapSpec.cs:25-27`); `HlBuild.Protocol` bumps for the `foundry.json` edit.

## 6. Proposed decision rows (to add after kr0's yes; ids GDD-D201 to D205, TDD-Dn for the record)

1. **GDD-D201 Roofed Convoy lane.** The Convoy lane may run through a hall: one casting hall, x 244-316, 40 m clear, immune non-standable roof; lane band and walls unchanged. (Amends GDD-D194's open-lane wording.)
2. **GDD-D202 Nothing spawns or lands on a roof.** Under a roof a drop starts 2 m under the ceiling; a pod or a drop snaps to open sky or a bay.
3. **GDD-D203 Entries.** Enemies enter an interior by its doors, its portals and its open roof bays; walkers do not fall through a closed roof.
4. **GDD-D204 Immune shell, breakable interior.** Walls, roof, main columns and runways cannot be destroyed; decks, legs, ramps and props can (and a deck falls when its legs go).
5. **GDD-D205 Indoors.** Rain does not fall inside an interior rect (bays excluded); 40 m clear is the minimum so the camera, jets and Netsight are unchanged.
6. **TDD-Dn `ext.interiors`:** the record, the gated sim rules (`RaidInteriors`) read it, absent for every other map so Undercity stays byte-identical.

## 7. Risks

- **Web triangles:** about 25-40k for the hall (5 trusses x 320, 2 bridges x 1k, runways, 10 columns, merged into `HlDressing` regions); the tech-artist measures against the 30 fps floor before g ships. No real additional lights; fill by volume.
- **Camera and Netsight:** 40 clear removes the under-deck flip; Netsight's overview must cut the roof (g). Decks at 16 m: lens 23 m over a mech on DN16 is 39, 1 m under the slab; DN16 stays at 16 and no standable thing is higher.
- **Nav at portals:** W and E are 24 wide (Elite 7 x 7 cells fine); the north gap is 8 m (3 to 4 nodes of 2 m): widen to x 256-268 (12 m) if the Elite or a pair of walkers jams; test in f.
- **Co-op:** the shell, bays and `CapDropY` are deterministic from the map record; a protocol bump and a two-player replay (host and client) across the hall are required.
- **Undercity goldens:** `ext.interiors` is absent there; `RaidInteriors` is a no-op (gated on the record). Re-pin only the Foundry pins; confirm the Undercity goldens do not hash `HlBuild.Protocol`, or bump only the Foundry key.
- **Lint churn:** F-rules for the lane roof (F13 "no roof part falls into the lane" holds, immune); K8 run points and K21(c) exempt covered segments (city-planner's amendments).
- **Unknowns:** how the north pocket connects to the lane (CHECK), the Netsight probe height, the alcove walk link.

## 8. Build list

Skills: `metr0niks-unity` plus the official `unity:*` skills for EditMode tests and URP shaders. No new package. Art: spec **m-portal-24x16** (and a `ramp-8x16` view skin) in `art/specs/` for the art-director; never blocks (primitives ship first).

| Slice | Who | Files (claim) | Tests |
| --- | --- | --- | --- |
| **e** map + protocol | implementer | `Resources/Maps/foundry.json` (prims, kitPieces, hazards H2b/H8, door D3, ambush mark, `ext.interiors`), `Gen/Maps/MapSpec.cs`, `AuthoredMap.cs`, `FoundryMapLevel.cs` (record read, only if the other agent has not), `Net/HlBuild.cs` (Protocol bump), `Gen/Tests/FoundryMapLintTests.cs` (re-pin, lamp tests, 24 m lane, passing room, K14), Foundry pins | tier 1 `npm run simtest` for the lint, L13 incl. both lamps, door/openings arc, nav through W/E/N (Elite) |
| **f** sim rules | implementer (after e) | new `Sim/RaidInteriors.cs` (record lookup, `CapDropY`, immune marking as `RaidHazards.cs:101` does, rain flag, spawn gate), one-line calls in `Sim/Raid.cs` (`dropIn`), `Sim/RaidEnemies.cs:70`, `Sim/RaidSniper.cs:272`; not `RaidConvoy*.cs` | tier 1: cap under the roof and none under a bay, immune shell survives a boss hit while a deck falls with its legs, perch mark, pour trigger and D3 hatch inside, determinism (two runs byte-equal), Undercity run unchanged |
| **g** view | juicer (and the tech-artist for look) | `Runtime/Dressing/Kit/CastingHallView.cs` (new: trusses, monitor, roof deck, cranes), `Runtime/Feel/InteriorView.cs` (new: `At`, `CeilAt`, roof cut array, interior blend, rain mute), `Shaders/HlInk.hlsl` (generalise `_HlRoofCut` to several rects), `ConvoyLevelDressing.cs:55-87` read only, `HlWeather.cs`, `RelayFx.cs` beam clamp | tier 2 `utest --changed`, a PlayMode jet-through, a capture at the chase camera and the Netsight overview |

**Where g meets the Convoy thread** (the Convoy thread owns): `ChaseCamera.cs` deck clipping and gate pull-back, `ConvoyHazardTells`, `RunnerTells`, sky-beam hiding, spawn and pod node choice. g exposes `InteriorView.At(x,z)`, `CeilAt`, `RoofCut` and owns `HlInk.hlsl`; the Convoy thread consumes them and does not edit the shader. If the Convoy thread lands its roof fade first, g folds it into the array instead of adding a second path.

**Specialists:** `exploit-hunter` after f (audit mode: roof and deck perches, pod snap cheese, drones trapped over decks, DN16 holding the truck); `game-feel` after g (gate mode: the Player moment, camera, pacing in the hall); city-planner reviews the I1-I7 amendments in `design/city-planning.md` (K8, K21(c), F16); narrative-consistency none. Out of scope: other interiors (S10), the interior light (S8), the Uplink canyon hall, pour animation art, `design/gdd.md` (the gdd-keeper folds accepted rows).

## 9. Slice e as built (implementer, 2026-11-24)

`foundry.json` carries the hall as voxels (prims appended at the end of `prims`, Air cuts after the solids) and `ext.interiors`; no kit pieces, no kit meshes (the view slice g draws the hall after the kit import lands). Protocol 106. Tests: `FoundryMapLintTests` (`Hall_*`, `L13d`, `L13e`), `InteriorTests`, `HardlightFoundryHallTests`.

**The open-bay rule (GDD-D202/D203, written into the record as `dropRule: "bays-and-doors"`).** Inside the hall a drop, a pod or a pilot's call-in lands only through an open roof bay, a portal or a door's mouth, never through the closed roof. Under the bays the sky is open, so the **truck under a bay (x 250-266 or x 282-298 at z 66) is the dangerous spot**: it is where drops can fall on it, and it is 18 m from any other lane point at most. Slice f reads `Interior.DropRule` and `Interior.InOpenBay`.

| Part | Value (map metres, y from the street top) |
| --- | --- |
| Hall rect | x 244-316, z 40-104; floor 0, ceil 40, roof 42 (slab y 40-42, z 42-102 between the walls) |
| Walls | S z 40-42; W x 244-246 and E x 314-316 (z 42-102); N z 102-104 (y 0-42; the avenue face z 102-104 stays y 0-8 under it, nothing at z 104 or beyond over 12 m) |
| Portals | W x 244-246, z 54-78, y 0-16; E x 314-316, z 54-78, y 0-16; N x 258-266 (8 m, as every door gap), z 102-104, y 0-12 (a solid lintel above) |
| Bays | OB-L1 x 250-266, z 54-78; OB-L2 x 282-298, z 54-78 (slab y 40-42 cut) |
| Columns | 2 x 2 m, y 0-40, centres x 250/266/282/298/314 on z 46 and z 86 (10) |
| Runway girders | y 22-24 (rail view-only at 26): x c to c+16 between columns, z 48-50 (south) and z 82-84 (north) (8), a 2 x 1 corbel at each column (10) |
| DS8 | x 298-314, z 42-52, underside y 8, slab y 8-9; legs (302,42), (310,42), (302,50), (310,50) |
| RS ramp | x 282-298, z 47-52, 8 steps 1 m up per 2 m along; its foot is the alcove's mouth |
| DN8 | x 292-314, z 82-90 (y 8-9), legs at the corners; jet only |
| DN16 | x 300-314, z 92-100 (y 16-17), legs (300,92), (312,92), (300,98), (312,98); jet only; `perches` record (307,17,96) |
| D3 | pos (262,0,101), facing 3, mouth [258,94,266,100], hatchY 10, routeM 523 (the gap O4's arc, unchanged: the gap did not move; L12 holds it within 2 m) |
| H2b | trigger (262,22,76), rects unchanged |
| H8 | pivot (270,0,89), trigger **(270,14,90)**, arm 12; mast lot (269,88) |
| Ambush mark | leg 2 side -1 at (270,46) |

**Deviations from the sketch above, each forced by a collision or a lint.**
1. **DS8 is x 298-314, z 42-52 and RS x 282-298, z 47-52** (the sketch had DS8 x 290-314, z 42-50 and RS x 274-290, z 42-48). The column at (282,46) stands in the old ramp, and the column at (298,46) would leave 3 m either side of it on an 8 m deck (a 3.1 m mech does not fit), so the deck is 10 m wide: 5 m clear north of the column. The ramp sits on z 47-52 (5 m, the nav's body) and starts at the alcove, so a pilot reaches it from the lane past the cover skip.
2. **The alcove opens.** The alcove's back wall (x 278-298, z 48-50) and its west side wall (x 278-280, z 48-54) are cleared: the lane's south reach runs through to the south ground, which the sealed S wall otherwise cuts off (plan K14, CHECK answered). Walkers get no nav link there (the cover skip at z 57 sits inside the 5 x 5 nav footprint of every node in the mouth), so the south ground (ambush mark (270,46)) is a **pilot's and jet pocket, not a walker route**; Convoy and slice f must not count on a walker walking out of it.
3. **H8's lamp is (270,14,90), 2 m up from (270,12,90).** From the lane's centre (z 66) a muzzle round at the old lamp clips the lane's north wall (top 9 m); the lamp now stands on the 12 m mast and clears it. `L13e` passes from the lane centre and across it.
4. **The N gap stays 8 m** (an Elite, 7 x 7 cells with the nav's margin, does not fit any 8 m door gap; no Elite spawns at a door and the W and E portals are 24 m). Widening it to 12 m would break the lint's 8 or 16 m gap rule.

**City-planner amendments to the K-rules (each keeps its test honest).**
- **K-C1 (lane band standable, `NothingIsStandableOverTheLaneBand_...`).** A hall's roof slab is immune and non-standable (GDD-D204): the test skips cells at or above an interior's `CeilY` inside its rect. Anything below the slab stays checked.
- **K-C2 (side openings, `EveryLegHasAtMost3SideOpenings_Each8Or16m`).** The alcove niche (x 278-296, z 48-54, `M4Lane.HallAlcove`) may run through to the hall's south ground; it is not an opening and takes no door.
- K8 run points and K21(c) need no change in e (the covered legs hold no point); the F16 roof rule stays slice g's.

**L13 stands.** H2b lamp (262,22,76): shot from every lane stand tested at z 66 and across (z 60/72, 54/78 for the lamp row) x 250-290. H8 lamp (270,14,90): shot from the lane's centre, x 252-290 at z 66, past the column line (columns x 265-267 and x 281-283 at z 85-87) and over the north wall. Both tests assert at least 12 stands at the centre and 12 across.

**Merge with slice f (protocol 107).** D3's hatchY 10 is under `ceilY - h - 1` (40 - 12 - 1 = 27); no deck stands over a hatch (`Hall_NoDeckStandsOverAnyDoorHatch`); decks and legs stay out of the 2 m wall ring (DS8, DN8, DN16 end at x 314, the ring's inner face).
