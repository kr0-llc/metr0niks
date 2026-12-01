# SailOut: rebuild the Undercity from the Neon demo scenes

Plan, 2026-11-30 · for kr0 · Proposed until kr0 says go. kr0's brief: "the map looks terrible, the buildings read as illogical, ad placements don't make sense. Keep the general areas of the original Undercity but we don't need to preserve the footprints at all. Learn from the Neon City, Neon Buildings and Neon High City demo scenes; maybe copy entire sections and place them in our Undercity map. Start from scratch, section by section. Only assets from the kits. There should be traffic. Stop at milestones. Plan first." Prototype spec: [../prototypes/sailout.md](../prototypes/sailout.md).

## Why the first try failed

- Buildings were single premades stretched to fit Hardlight's lots, standing alone on bare asphalt. The demos never do that: a block is walls, shop fronts, sidewalks, pipes, cables and props composed together by the pack's artist.
- Ads were scattered on bounding-box faces by chance. In the demos every sign hangs on a wall, a pole or a roof frame that was built for it.
- The ground was Hardlight's voxel slab. The demos have road tiles, kerbs, sidewalks, drains and decals.
- Lighting was mine. The demos carry their own: heavy fog (density 0.01 to 0.03), a sky, emissive windows and 40 to 240 placed lights.

## What the demos give us (measured 2026-11-30)

| Demo scene | Section | Size (m) | Use as |
| --- | --- | --- | --- |
| NeonScene01 | Low Town | 121 x 156 | Slum streets: dense alleys, shop fronts, signposts ("Dark Town, Undercity, City Hall") |
| NeonScene01 | High Town | 357 x 506 | Tall backdrop round the slums |
| NeonScene00 | Environment | 131 x 121 | A second slum block |
| NeonScene02 | Neighborhood | 221 x 230 | Market neighbourhood |
| NeonBuildings00 | Buildings Decorative, Showroom | 186 x 176, 163 x 128 | Megablock row and civic plaza (concert hall, big billboards) |
| NeonBuildings00 | Street Environment | wide | Avenue pieces and skyline |
| Neon High City | ENV_Streets, BridgePlatform, StreetHigh | 135 x 188 | The avenue with the elevated street over it |
| Neon High City | ENV_Platforms | 503 x 710 | The podium and sky platforms |

All at the kit's own scale: with the mech at 4 m, a kit street (8 to 10 m) is a real street for it. Nothing is stretched or scaled.

## The new map

Same areas and order as the Undercity, west to east, about 620 x 240 m. No Hardlight footprints.

```
 WEST                                                                         EAST
 +-----------------+-------------+----------------------+-------------------+
 | 1 SLUMS         | 2 AVENUE    | 3 MEGABLOCK ROW      | 4 PODIUM + UPLINK |
 | Low Town +      | High City   | Neon Buildings       | High City         |
 | Neighborhood    | streets,    | decorative blocks,   | platforms, the    |
 | alleys, market  | elevated    | plaza, billboards    | Uplink on the top |
 | [insert]  (R1)  | street (R2) |        (R3)          | deck, sky bridges |
 +-----------------+-------------+----------------------+-------------------+
```

- **No underground and no building interiors** (kr0 2026-11-30): street level, roofs and the High City levels only. Interior rooms in lifted sections are left out or closed off.
- **Sections are lifted whole** from the demo scenes (the subtree as the artist built it), cleaned (demo cameras, input scripts, the 9-level LOD clutter far from play), and joined with the kit's own road, wall and bridge pieces. Where two sections meet, I build the seam by hand from kit pieces.
- **Traffic** on real roads: the avenue is the main artery (ground lanes in both directions), each section's through-street gets a lane, air lanes run over the avenue and between the megablocks. Cars are the kit's (UrbanCar, FloatingCar). Cars stop being ghosts: they follow the road pieces' lanes.
- **Ads** stay where the demos' artist hung them. Our lore propaganda (ASSET-107) replaces the picture on those same screens: megacorp in the megablock row, State on the podium, mixed in the slums. No ad is placed by code.
- **Look**: each section keeps the demo's own lighting recipe (fog, sky, emissive, placed lights), tuned to one night look for the whole map. Recommended: the packs' own URP look, not toon (L still toggles for comparison).
- **Vertical play**: the elevated street over the avenue, roofs in the slums, and the High City platforms and sky bridges up to the Uplink, all at kit scale so stairs and ramps work for a 4 m mech.
- **Uplink run**: the relays and the terminal move to the new map (a slum roof, the elevated street, the megablock plaza; the terminal on the podium's top deck). The hack takeover keeps working on the demos' own screens.

## Milestones (I stop at each and wait for kr0)

| # | Milestone | What kr0 sees | Done when |
| --- | --- | --- | --- |
| M1 | **Slums** | One slum district (Low Town + a neighbourhood block, about 220 x 200 m) with its alleys, shops and signs, a through-street with traffic, night lighting, the insertion | Walkable end to end with the 4 m mech, no holes, 30+ fps in the Editor, screenshots |
| M2 | **Avenue and elevated street** | The avenue with heavy ground and air traffic, the elevated street crossing it, ramps up | Slums connect to it; the mech can cross under and over |
| M3 | **Megablock row** | Neon Buildings blocks, the plaza and the big billboards with megacorp lore ads | Connected to the avenue; reads as corporate, not slum |
| M4 | **Podium and Uplink** | High City platforms as the State's podium, sky bridges, the Uplink deck | Climbable from the megablock row |
| M5 | **Whole map** | Seams closed, relays and the Uplink run moved over, lore ads on the demos' screens, performance pass | The Uplink run plays start to finish on the new map |

The current generated Neon Undercity stays as it is until M1 is accepted, then it is retired (the builder code stays in git history).

## Decisions for kr0

1. **Look:** the packs' own URP look (recommended; it is what makes the demos read) or Flat Kit toon as the default.
2. **Scale:** kit 1:1 with the 4 m mech (recommended), map about 620 x 240 m instead of 768 x 512.
3. **Start:** go on M1 (slums).

## Progress

- **M4 podium and Uplink, built 2026-12-01, waiting on kr0.** `Metr0niks/SailOut/Rebuild M4 Podium` (`SoRebuild.M4()`: M2, `AddM3()`, `AddM4()`, then the Uplink scene). The podium is Neon High City's `PlatformIsland08` (a stepped sky-platform terrace with its own stairs between tiers; pylon and anything under the street cut), turned 270 degrees and set east of the plaza at x 468 to 506, z 18 to 82: a street-level terrace (y 1.9) on the west side, the top deck at 5.2 m, 9 m of open deck round the terminal. A two-lane kit road runs from the plaza (x 444) to the terrace, kit ground under all of it, two ground lanes on the road. Uplink terminal at (485, 5.2, 62); 3 more droid spots (terrace, deck north, deck south) and 2 drone spots (deck, 14 m up). Walk route, checked with Bell-E's real controller by a breadth-first walk over a 2 m grid (110,000 moves, `tmp` script): plaza (432, 55), east along the link road, round the plaza's east corner, terrace (467, 1.8, 61), the island's stairs (474, 5.9, 52), deck (486, 5.2, 48) and on to the terminal: reached, dead end distance 0.7 m. Fixes in the same pass: (a) `TrimStuckLanes` walks every ground traffic lane with the controller and ends a lane 3 m before a wall (drops it under 30 m): the three stuck lanes were a building at the avenue's south edge, the bridge's underside wall and an ad pillar on the seam; a re-walk of all lanes is clean. (b) The east and south edges: `FarDeco` towers from NeonBuildings00 (eight of them, chosen by name and position so none stands on the map) placed like the row, plus a second set turned round and set 640 m east; the city floor widened to x -350..1350. The horizon between far towers is still a flat dark line. (c) Black ads: they were the ADS folder's `Advert*` posters, plain Standard materials with no emission, black at night in real time (the demos lit them with a bake); `LightAds()` gives each its own texture as emission (0.8) and forgets its entry in the toon profile's glow list (the profile ratcheted the first try to 54). The black panels seen from behind an ad structure are its metal back, not a bug. Also: every TopDown Wizard script on a lifted section is disabled (kr0's NullReferenceException from `ActiveColGo.OnTriggerEnter`, 42 a minute). Frame times at 2694 x 1294 in the Editor, other agents running: megablock plaza 10.8 ms (1,201 draws), podium deck 1,292 draws (timer glitched), avenue (150, -40) 21.7 ms (7,482 draws), slums (0, -12) 52.9 ms (17,253 draws, 20 M triangles; `UnityStats.renderTime` read 0 in this Editor). The slums pose is the open issue: it was cut in M3 and is back above 50 ms; the podium costs almost nothing.
- **M3 megablock row, built 2026-12-01, waiting on kr0.** `Metr0niks/SailOut/Rebuild M3 Megablock Row` (`SoRebuild.M3()`: M2, then `AddM3()`, then the Uplink scene) lifts NeonBuildings00's Buildings Decorative and Buildings Showroom with the demo's own Streets, Yards, Street Deco and street and building lights, as one section `M3_Megablock` (about 220 x 210 m, x 236 to 452, z -80 to 131, roads at -1 like the others) east of the avenue. Same recipe as M1 and M2: whole subtrees, the merge per 80 m cell (2,125 merged parts, 4,156 renderers left), floating Street Deco props dropped, no shadows on placed lights, the reflection probe and city floor widened to cover it. New for M3: basement and underground floors and any piece wholly under the street are cut (no underground), interiors stay (closed boxes from outside). Kit ground under the whole row and a two-lane kit link road at z 50 from the avenue's east edge (x 224) into the row's through street (a walk test with the mech controller runs it end to end), traffic lanes on the row's streets. The plaza is the 32 m open square at (426, 62) under the demo's tall ad structure: the fifth relay (was "avenue north") moved there. `DroidSpots()` (9, two repair to one overdrive, five broken and four idle, three per district) and `DroneSpots()` (8, 14 m up over streets) are in `SoRebuild.cs` for the droid and drone work.
  - **Billboard in the slums (kr0 F2 2026-11-30, mech at (1.24, 0, -15.7)).** Cause: Bell-E's CharacterController is 3.84 m tall but PhysX's controller also probes one step offset (0.52 m) and a 0.1 m skin above its head on every move, so anything lower than about 4.5 m over the street stops it. `RoadSign04`'s board (`Sign005`, bottom 4.2 m) and its frame bar (`Box041`, about 4.3 m) did, one metre in front of the mech. Raycasts and capsule casts passed under it (the board is a thin one-sided mesh), which is why it took a controller walk test to find. Fix in `Section()` (`ClearOverhead`, all sections): a street prop that is pole-like at its base is lifted until its lowest overhead part clears 4.7 m (its buried base stays buried), a prop with no base on the street loses the colliders that hang in 3.0 to 4.7 m; solid bodies are left alone. Checked: the controller now walks the street to its end at z -28.3 (was stuck at -15.7); walking it along every ground traffic lane found two other stuck lanes, both at the end of a lane (a building at the row's west edge, the avenue's bridge underside), not signs. Do not shrink the mech: any new street prop under 4.7 m is lifted by the same pass.
- **M2 avenue, built 2026-11-30, waiting on kr0.** `Metr0niks/SailOut/Rebuild M2 Avenue` rebuilds M1 and adds Neon High City's street grid (streets, street-high fronts, the street bridge, lights, plants, and the ads hung over them; one long High Platform bridge as the elevated crossing) east of the slums, roads at the slums' level, with kit ground under it, a kit link road from the slums' ring road and traffic on its streets. M1 fixes from kr0's look: walls seen from outside were missing because 1,126 mirrored demo pieces went into the merged meshes inside out (now reversed when baked); placed lights no longer cast shadows (14,000 draws to about 5,000). Toon look (L): Flat Kit's own outline and gradient fog passes plus a two-band cel ramp with a cyan rim and a small pink specular; a LOOK badge at the top of the screen shows which look is on. Editor at 2950 x 1316: about 40 to 50 ms a frame with both districts.
- **M1 slums, built 2026-11-30.** `Metr0niks/SailOut/Rebuild M1 Slums` (`unity/Assets/SailOut/Editor/SoRebuild.cs`) lifts NeonScene01's Low Town and its High Town skyline whole into `Levels/UndercityRebuild.unity` (level 1, "Undercity rebuild"), with the demo's sky and fog. Found on the way: the demos' 2021 light bakes do not load in Unity 6, so sections are lit in real time (the demo's own placed lights and emissive windows) at ambient 1; `SoBakedLight` would carry a bake over if one existed. Low Town is 10,000 small renderers (95 ms a frame): each section's still parts are merged into one mesh per material per 40 m cell (15 ms, 5,000 draws). Low Town is an island (120 x 120 m, streets at -1 m): a two-lane ring road of kit road tiles goes round it with kit ground 30 m beyond. Traffic: two loops round the ring (one each way), lanes on the four longest inner streets found by ray tests, air lanes over the streets and across the district. The default look is now the packs' own (L shows toon).
