# SailOut Uplink map: level cohesion plan and review (city-planner, 2026-12-02)

For kr0's ask (2026-12-02): "continue to build the level out; it should feel cohesive and complete from one end to the other; leverage all the neon bundle assets." Plan only; nothing built. Map: `Levels/UndercityRebuild.unity`, built by `unity/Assets/SailOut/Editor/SoRebuild.cs` (`M5()`). Sources: the rebuild plan (`design/plans/2026-11-30-sailout-undercity-rebuild.md`, M1 to M5 and tasks M-1 to M-5), the end-to-end plan (`design/plans/2026-12-01-sailout-uplink-end-to-end.md`), `design/prototypes/sailout.md`, `design/sailout-neon-levels.md`, the mech map guide, and the M-4 route captures (`/tmp/claude-1000/m4/a2_all_L0.jpg`, `a2_all_L1.jpg`: 12 poses s000 to s660, 4 headings, lit look).

**This file is the whole plan.** The caller asked for it at `design/plans/2026-12-02-sailout-level-cohesion.md` as well. The city-planner may not write under `design/plans/`, so the orchestrator or architect should copy this file there word for word (the content is ready to paste as is).

Scale: SailOut's mech is 4 m (Bell-E), not the 8 m ink-look unit. Every number below is in metres at that scale; "1 mech" = 4 m. Kit pieces are 1:1 (rebuild plan, decision 2).

## 1. Review: where the layout breaks the rules (newest problem first)

1. **The route runs along the map's back edge, not through the city.** The proved route (task M-2) goes round the slums' north side and then east along z 55 to 70. Poses s180 to s420 (x 17 to 211) show the mech on open kit ground with only the far ring ahead: no frontage on either side for about 200 m, and the overpass's north ramp lands in that same void. This is the main reason the run doesn't read as one city: the districts are islands and the player walks the sea between them.
2. **The seams are empty lots.** Seam 1 (slums to avenue, x 64 to 90) is a 5 m kit road on bare tiles. Seam 2 (x 224 to 236) is unmarked. Seam 3 (x 444 to 468) is a 22 m road that ends at the podium terrace's wall, so a road ends at a wall with nothing there to arrive at.
3. **The podium floats over nothing.** PlatformIsland08's pylon and its under-street parts were cut (no underground), so the terrace and deck stand on open ground with no base. The podium vault is a primitive concrete box on the bare east lot (x 506 to 564).
4. **The overpass is a grey box.** The deck top is kit (M-3), but the ramps, piers and kerbs are cubes with the ground material, the underside is black, and there is no railing or light. Its north ramp lands at z 69, in the void from item 1.
5. **Ground traffic lanes end at walls.** `TrimStuckLanes` stops a lane 3 m in front of the wall it hit, so cars stop and vanish in mid-street. City rule: every line ends in another line, a loop, a portal (garage door, tunnel mouth) or the city edge.
6. **No thresholds.** Nothing tells the player "you have left the slums". No gateway, no change of ground, lights or ad family at a seam, no wayfinding sign.
7. **Dark streets off the demo blocks.** The demos' own lights cover their own streets. Our kit ground (seams, link roads, the north band, the podium lot) has no light, so it reads black under a lit skyline (s180 to s420, s660 lit look).
8. **Ground detail stops at the demo edges.** Our kit tiles carry no kerbs, sidewalks, markings, drains, decals or graffiti, so the joins show as flat grey bands.
9. **No skyline anchor for the goal.** Nothing over the podium is visible from the insertion or the relays. The terminal beam comes only from the mission, and the far ring is the same everywhere.
10. **Kept from earlier passes (good):** seams have no gaps (M-3), the edges read as endless (M-4), there is one walkable route with 3 relays and the terminal (M-1, M-2), and render time is 3 to 14 ms at route poses (M-5). Keep all of this; nothing below may push a route pose over 15 ms.

## 2. The run as a sequence (target)

One **spine** carries the run west to east, along streets with frontage the whole way. The north band stops being the route (task C-0). Waypoints (x, z; y is the street at -1 unless noted):

| # | Beat | Where | Reads as | Ends at |
|---|---|---|---|---|
| 1 | **Drop** | insertion (-10, -40), CYBERBR0 shop and pink hologram (-25..-30, -12..-17) | Krew turf: tight, tagged, warm neon | the slum crossing (-26, 0) |
| 2 | **Slum roof (R1)** | jump base (-37, -6), roof relay (-31, 8, -1) | the first climb; the view east down the slum street toward the gate | the ring road east (64, 10) |
| 3 | **Slum gate** (gateway 1) | link road x 64..92, z 5..15 | State checkpoint: red barrier frame, floodlights, State screens. You leave Krew turf | the avenue grid (x 92) |
| 4 | **Avenue** | avenue street east to x 160, z ~10 | loud commercial artery: traffic both ways, big screens, flying cars | the overpass south ramp foot (160, 13) |
| 5 | **Overpass (R2)** | ramp z 13..29, deck z 29..53 at 7 m, relay (160, 7, 41) | the high point of the first half: you see the megablock row's towers and the podium beacon | down the north ramp to (160, 69), then east |
| 6 | **Avenue north street** | z 60..70, x 160 to 224 (today the void: gets frontage, C-2) | back street of the avenue: loading bays, parked cars | the corporate gate (224, 50) |
| 7 | **Corporate gate** (gateway 2) | link road z 50, x 224..236 | clean paving, planters, elegant fence, holo logos: money starts here | the row's through street (x 236) |
| 8 | **Megablock row** | through street z 50, x 236 to 420 | tall, cold, corporate: curved screens and logos on every crown | the plaza |
| 9 | **Plaza (R3)** | (426, 62), 32 m square under the big ad structure | the set piece: open, bright, the podium visible beyond | the State forecourt (444, 55) |
| 10 | **State forecourt** (gateway 3) | link road x 444..468, z 45..65 widened to a forecourt | brutal, red-on-black, searchlights: the road's terminus | the terrace stairs (467, 1.9, 61) |
| 11 | **Uplink deck** | terrace, stairs, deck 5.2 m, terminal (485, 5.2, 62) | the summit; the zone fight over the forecourt | extract |

Run length stays about 780 m (two ramps instead of the north detour).

**Sightline rule:** from each beat's end, the next goal's landmark is in view at mech eye (3.5 m) or rises above the roofs between them. R1 roof sees the gate's floodlights. The gate sees the overpass and the avenue holograms. The overpass deck sees the plaza's ad structure and the State tower (C-11). The plaza sees the podium deck and the tower.

## 3. Districts: start, end, transition

| District | Extent (x; z) | Starts at | Ends at | Height band | Light and colour role |
|---|---|---|---|---|---|
| Slums (Low Town) | -76..64; -60..80 | city edge west | gateway 1 (x 64) | 8 to 25 m blocks, High Town 60 m+ behind | warm shop neon; sodium-orange ring road; pink and cyan only on the Krew shop, tags and holograms |
| Transit hub (seam 1) | 64..92; -60..110 | gateway 1 | the avenue grid (x 92) | low: kiosks 4 to 8 m, blocks 15 to 25 m | cold State floods at the gate, sodium elsewhere |
| Avenue (High City streets) | 92..224; -84..104 | x 92 | gateway 2 (x 224) | 20 to 60 m, the 18.9 m elevated street, our 7 m overpass | the loudest ads; sodium street lamps; white under the overpass |
| Megablock row | 236..454; -81..133 | gateway 2 | the plaza's east side (x 444) | 40 to 120 m towers | cool white and teal; megacorp logos on crowns |
| Forecourt and podium (State) | 444..564; -20..140 | gateway 3 | city edge east | terrace 1.9, deck 5.2, office tower; State tower 150 m+ behind (C-11) | white floods, red beacons; **government red only here and at gateway 1** |

Adjacency: slum to State checkpoint to commerce to corporate to State, so the State bookends the run. The slums never touch the megablock row directly.

**Height gradient along the spine:** low and dense (slums), mid (avenue), tall (row), then the State tower over the low podium. The skyline climbs toward the goal.

## 4. What is missing, and which pack pieces fill it

Paths: `NC` = `Assets/_DLNK/Neon City/[Prefabs]/City Builder/`, `ADS` = `Assets/_DLNK/Neon props - Ads/[Prefabs]/`, `ETP` = `Assets/_DLNK/Essential Terrain Pack/[PREFABS]/`, `SPE` = `Assets/_DLNK/SciFi Prop Elements/[Prefabs]/Luminary/`.

| Gap | Where | Fill with |
|---|---|---|
| Empty lots (no frontage) | north band x 54..224, z 70..110; seam 1 lots either side of the link road; podium east lot x 506..564; the forecourt flanks | Blocks: `NC 1_Premade/Essential/Decorative/Building` and `Modules/Simple` (`BuildingDeco*` at scale 1 to 1.5), `NC 1_Premade/High City/Decorative/Buildings Deco/BuildingFake00..07`, `Building Wall Fake/WallFake_Concrete00..04b` as back walls; `NC 1_Premade/Neon Buildings/Realistic/Buildings/Neon Building 00..10` (closed shells) on the lots that face the spine. Lot edges: `NC 1_Premade/Neon Buildings/Streets/Street Walls/ConcreteRust/StreetWallsPremade00..09` (slum and north band), `CityWalls/CityWallsPremade00..02` (row and forecourt) |
| Dead-end roads | podium link road (x 466); lane ends at walls | Forecourt terminus: `NC 2_Deco/Street Deco/Sidewalk/GardenPit/GardenPit_premade*`, `Building Deco/Fence/Elegant`, bollards from `Street Furniture/Streetdeco00*`. Lane portals: `NC 3_Active/Doors/GateLarge00/GateLarge00 Variant` (garage mouths, scripts stripped as in `AddVaults`) |
| Floating podium | under PlatformIsland08 | `NC 1_Premade/High City/Platform Street/UnderWall/UnderWall00..08` round the underside, `UpperWall/UperWall00..09b` on the terrace face; `HighPlatform_Stairs00..02` as a second stair from the forecourt |
| Grey-box overpass | x 160, z 13..69 | Sides: `UnderWall00*` along both ramp and deck edges; railings: `Building Deco/Fence/Crystal Border` or `Fence/Street`; piers: `Street Deco/Beams/BeamPillar00`, `BeamColumn00..02`; ramp tops: keep the `PlatformBridge00_5x5` slabs (as `KitDeck`), or try `Platform Street/PlatformWay Premade/PlatformWay00..05` (check their rise first) |
| Thresholds | the three gateways | Gate frames: `Street Deco/Beams/BeamStructure00..02`, `MetalBeam00..003`; `ADS Support Beam Basic` and `Support Beam Structure` carrying screens; `Street Deco/Road Signs/RoadSign00..04` (district names), `TrafficLight00..002`; checkpoint floods `Lighting/Deco/StreetFocusLarge00 Variant` (b, c) |
| Transit hub dressing | seam 1 | `NC 1_Premade/Underground/Entrance/MetroEntrance00..02` as a **closed** street kiosk (shutter or gate across the stairs; no underground, kr0 2026-11-30), `Street Elements/BusStop00`, `Fastfood_street00`, `Fastfood_street01 Variant`, `ElevatorCap00*`, `3_Active/Tech/TicketPickMachine00` |
| Ground detail | link roads, seams, north street, forecourt | `Street Deco/Sidewalk/Sidewalk Base/CityTerrain_Sidewalk_5`, `_2.5`, `_Corner*`; `Sidewalk/Curb/Curb00..02`, `CurbLow00..03`, `CurbCorner00..02`; `Road Marks/RoadMark000..013` (crossings at gateways, arrows on link roads); `Street Furniture/SewerCover00..002b`; `Neon Buildings/Streets/Special/GroundHole00_RustMetal` (slums and north band only); `Street Deco/Graffiti/GraffitiPlane00..34` (Krew tags: slums and north band walls only) |
| Street clutter (crew scale, never on the spine's centre 8 m) | all streets | `Street Furniture/StreetFurniture00..004`, `Cable/ElectricStreetBox00`, `Building Deco/CoolingBox/Coolbox*` on walls, `Pipes`, `Furniture/Crate00..01c`, `Barrel00`, `RecyclerBin00`; parked `Cars/UrbanCar00..00e` along kerbs (cover, off the lane) |
| Overhead life | slum alleys, avenue | `Cable/CablePoleGroup00..03`, `CableBunch00..04`, `CableWiresPacked*` (colliders off, as `NoCableColliders`), `Lighting/Deco/ChineseLamp00` strings; all at 7 m or more over the spine |
| Traffic | link roads, north street, air over the seams, the edge | ground: `UrbanCar00..00e` lanes (`SoTraffic`); air: `Cars/MovingCars/FlyingCar00..01f Variant` lanes from far ring to far ring across the seams; one `MovingCars/FlyingTrain00` line over the avenue's long axis, ending at the city edge both ways; one ground freight line at the map's north edge (`Railway/CityTerrain_Rail_10x10`, `UrbanTrain00`, `00b`), city edge to city edge |
| Skyline anchor | behind the podium (x ~560, z ~60) | the State tower: `Neon Buildings/Decorative/Buildings/NeonBuilding_Decorative17` or `18`, scale 2 to 3 (150 m+), red aircraft beacons (government red), crowned by `High City/Decorative/Platform Deco/HighPlatformBuilding00..06`; a second, lower spire at the row (`NeonBuilding_Decorative00..16`) so the row has its own crown |
| Haze | far ring | `ETP 05 FX/Clouds` as a low band at 60 to 150 m round the far ring (Flat Kit has no scene fog: M-4) |
| Greenery (rich only) | row planters, forecourt | `ETP 03 Detail Big/Trees`, `04 Detail Small/Plants` in `GardenPit*`; none in the slums but `Grass` weeds in cracks. No open green: the city covers the world (`place.the-city`) |
| Lamps (corporate and State) | row, forecourt, deck | `SPE Lighting/Element_Luminary000, 003, 004, 005 Variant` (with lights), `SPE Props/*` (no light) for rhythm between them |

**Neon Ads, all 35 folders, by district** (each district gets one ad family, so the district reads at a glance). Ads go only on a mount built for them: a wall face found by a ray, a `Support Beam` piece or a roof frame, never free in the air. Today's rule is "no ad is placed by code" (rebuild plan), so this needs kr0's OK.

| District | ADS folders |
|---|---|
| Slums | Neon Basic, Neon Pieces, Neon Pannels, Neon Signs, Screen Square, Screen Corner Square, Holo Flat Logo (small shop logos); plus NC `Street Ads/SignLetters`, `WallLights`, `Misc/Advert00..002`, `AdvertBlock00..02b` |
| Gateway 1 (State) | Support Beam Basic, Screen Wide, Screen Holo Wide: State propaganda (ASSET-107 State set) |
| Avenue | Screen Wide Ultra, Screen Curved Wide, Screen Curved Wide Ultra, Moving Screens, Holo Round Wide Ultra, Holo Round Wide Extra, Holo Flat Wide Extra, Support Beam Structure (gantries across the street at 7 m+) |
| Megablock row | Screen Vertical, Screen Curved Vertical, Screen Curved Vertical Invert, Screen Curved Special, Screen Corner Vertical, Screen Corner Wide, Screen Sctructures, Holo Relief (3D logos on crowns), Holo Round Semi, Holo Round Semi Text, Holo Flat Vertical, Holo Flat Square: megacorp set |
| Forecourt and podium (State) | Screen Holo Vertical, Screen Holo Square on Support Beam Pieces pylons (these are the hack-takeover screens). No ads on the State buildings themselves: a dark facade says State |
| Far ring | Holo Flat Wide, Holo Flat Wide Ultra on far tower crowns (cheap skyline sparkle, no colliders) |

## 5. Lighting pass map

Renderer: `SailOut-Renderer.asset` is Forward+ (`m_RenderingMode: 2`), so the per-object limit of 4 does not cap the merged cells. The cap that matters is Forward+'s visible-light budget per camera (check the Unity 6 URP limit), so keep about 150 placed lights in view at any route pose. All new lights: no shadows, range 12 to 18 m, culled by range. Lore: State street lamps are sodium orange (`place.the-city`).

| Zone | Rhythm | Source | Colour | Notes |
|---|---|---|---|---|
| Spine street lamps (all kit streets we built: link roads, north street, forecourt approach) | every 20 m each side, staggered by 10 m, pole light at 6 to 8 m | pole from `NC 2_Deco/Lighting` (`Lighting_Deco00e_lgt*`, `Lighting_Deco001_lgt`, `002*_lgt`, whichever is the pole: check in the Gallery) or `SPE Lighting/Element_Luminary*` | sodium (1.0, 0.6, 0.25), intensity about 5, range 16 | no 25 m stretch of spine without a pool |
| Slum alleys off the route | one per 15 m | `ChineseLamp00 Variant`, `00b`; shop `WallLights` | warm, mixed | lights only where the demo has none (probe first) |
| Gateway 1 | 2 floods on the frame, 1 red beacon on top | `StreetFocusLarge00 Variant` | cold white (0.85, 0.9, 1), beacon red | the barrier reads from R1's roof |
| Under the overpass | a strip under each deck edge, 4 m apart | `StreetFocus00` (spot down) or emissive strip | white | kills the black underside |
| Overpass deck and ramps | kerb strips, 2 lamps on the deck | `Element_Luminary003/004 Variant` | white, relay pad stays the mission's cyan | the relay's own beam is the hero |
| Avenue north street | as the spine | | sodium | plus loading-bay spots over garage gates |
| Gateway 2 and row through street | every 15 m, both sides, plus uplights on tower bases | `Element_Luminary*`, `StreetFocus00b Variant` aimed up | cool white (0.85, 0.92, 1), teal accents | the cold light tells you it is corporate |
| Plaza | 4 floods round the square | `StreetFocusLarge00b/c Variant` | cool white | R3 fight floor fully lit |
| Forecourt and podium | 4 searchlights aimed up past the deck, floods on the stairs, red beacons on the deck corners | `StreetFocusLarge00 Variant` | white, red | the summit glows from the plaza |
| State tower | red aircraft beacons every 30 m of height | emissive cubes or `Lighting_Deco` | red | the skyline anchor at night |

## 6. Tasks (small, independently buildable)

Code rule: `SoRebuild` is one static class that every map task touches. Each task adds **its own editor file** `unity/Assets/SailOut/Editor/Dress/SoDress<Name>.cs` with `public static void Add<Name>(Transform root)` (idempotent: it deletes its own holder first, as `AddVaults` does) and a menu item that runs it on the saved scene. The only shared edit is one call line in `SoRebuild.M5()`, **before** `Slim(root)` so the dressing merges. Any new street prop goes through the same overhead rule as `ClearOverhead` (nothing between 3.0 and 4.7 m over a walkable street). Shared Editor rules from the end-to-end plan apply (lock, no Play while kr0 plays, audio off, no agent commits).

| # | Task | Files | Done when |
|---|---|---|---|
| C-0 | **Spine** | `SoRebuild.cs` (`SpinePoints()`: the 11 beats in section 2), `Editor/SoRoute.cs` (walk the spine leg by leg rather than a free search) | `SoRoute` walks insertion to terminal through every spine point with Bell-E's controller; report the length and time; no leg uses z > 70 between x 52 and 224 except the north ramp foot |
| C-1 | **Lot survey and cohesion check** | new `Editor/SoCohesionCheck.cs` (menu, like `SoUplinkCheck`) | Prints and asserts: (a) frontage: at spine poses every 10 m, perpendicular rays at 3.5 m hit a collider taller than 6 m within 35 m on at least one side at every pose and on both sides at 70%+, open set pieces excepted (plaza, deck, forecourt); (b) light: every spine pose is inside some placed light's range, no 25 m gap; (c) lane ends: every ground `SoTraffic` lane end is within 6 m of another lane, a loop, a portal marker or the map edge; air lanes end beyond the far ring; (d) overhead: nothing in 3.0 to 4.7 m over the spine, hanging dressing over the spine at 7 m or more; (e) empty lots: 10 m cells of the map rect where a ray from 200 m hits only ground and the cell is more than 12 m from a road, listed as lots with their rects. Baseline run before C-2 |
| C-2 | **North street frontage** | `Dress/SoDressNorth.cs` | Lots from C-1 (e) along z 60..110, x 54..224, filled with blocks and back walls (section 4); the north ramp lands on a street with frontage on both sides; C-1 (a) passes on beat 6 |
| C-3 | **Gateway 1: slum gate and transit hub** | `Dress/SoDressGate1.cs` | Gate frame over the link road (top 8 m+), 2 floods, beacon, 2 State screens, a RoadSign naming both sides; the closed metro kiosk, bus stop and food stalls fill the seam lots; the mech walks the link road unblocked |
| C-4 | **Gateway 2: corporate gate** | `Dress/SoDressGate2.cs` | Paving change (sidewalk tiles, kerbs), planters, elegant fence, 2 holo logos, cool lamps on x 224..236; the link road is unblocked |
| C-5 | **Gateway 3: State forecourt and road terminus** | `Dress/SoDressForecourt.cs` | The podium link road ends in a 20 m forecourt (bollards, planters, CityWalls flanks, searchlights, red beacons); no traffic lane ends at the terrace wall (lane loops round the forecourt) |
| C-6 | **Overpass dress** | `Dress/SoDressOverpass.cs` (reads the overpass constants from `SoRebuild`) | Ramp and deck sides in UnderWall pieces, railings, beam piers, under-deck strip lights; colliders unchanged (the box colliders stay); the route proof still climbs both ramps |
| C-7 | **Podium base and vault annex** | `Dress/SoDressPodium.cs` | UnderWall round the island's underside (no floating read from the forecourt or the plaza); the podium vault's box becomes a kit compound (StreetWalls, GateLarge00 kept at `VaultSpots()` "Vault podium"); vault cameras still have a clear line (rerun `AddVaults` check) |
| C-8 | **Ground detail** | `Dress/SoDressGround.cs` | All three link roads and the north street get sidewalks, kerbs, crossings at gateways, drains; the slums and north band get graffiti and ground holes; no new collider over 0.3 m on a walkable lane |
| C-9 | **Light pass** | `Dress/SoDressLights.cs` | Section 5 placed; C-1 (b) passes; in view at each route pose stays under about 150 placed lights; render time at the 5 M-5 poses stays at 15 ms or less |
| C-10 | **Network ends and traffic** | `Dress/SoDressTraffic.cs`, `TrimStuckLanes` (lane end gets a portal or a loop instead of a cut) | C-1 (c) passes; air lanes across the seams; FlyingTrain line over the avenue; freight line at the north edge, city edge to city edge |
| C-11 | **Skyline anchors** | `Dress/SoDressSkyline.cs` | State tower behind the podium with red beacons and the row's crown tower; from the R1 roof, the overpass deck and the plaza, a ray from 3.5 m eye height to the State tower's top is clear (C-1 extended) |
| C-12 | **Ad families and wayfinding** (needs kr0's OK on placing ads by code) | `Dress/SoDressAds.cs` | Every ADS folder used at least once on a real mount in its district (section 4 table); screens take the ASSET-107 set of their district (State, megacorp, Krew); 1 RoadSign per gateway; `LightAds`/`PinGlow` cover the new materials (no ratchet) |
| C-13 | **Haze band** | `Dress/SoDressHaze.cs` | ETP Clouds ring at 60 to 150 m round the far ring; the M-4 edge sheets show the horizon softened; render cost ≤ 1 ms |

**Order:** C-0, then C-1 (the baseline). Then C-2 to C-8 and C-11 in any order (separate files, one line each in M5). C-9 after C-2 to C-7, since lights follow the dressing. C-10 after C-5. C-12 waits for kr0. C-13 any time. Close with one M5 rebuild and `SoUplinkCheck` plus `SoCohesionCheck` PASS, then route captures in both looks for kr0.

## 7. Calls for kr0

1. **Ads by code:** may new ads be placed on mounts (walls by ray, beams, roof frames) to use all 35 Neon Ads folders? The rebuild plan says "no ad is placed by code". Recommended: yes, mounts only.
2. **Closed metro kiosk:** a MetroEntrance at street level with its stairs shut (no underground behind it). OK as dressing?
3. **Names:** "Slum gate", "State forecourt", "State tower" and the district labels are layout terms, not lore. Proposed names are in `design/proposals.md`. The lore dropped "podium" for the Uplink place (`place.extraction-point`), so the layout term stays out of any player-facing text.

## 8. RAG queries still needed (no Bash in this run)

- `npm run art:find -- "megacity district"` and `"neon undercity street"`: check the gateways and the State tower against approved concept art.
- `npm run lore:ask -- "State checkpoint between districts"` and `"Ministry tower skyline"`: is there a canon name for the State tower or the checkpoints?
