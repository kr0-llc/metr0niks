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
| NeonUnderground00 | Metro stations, tunnels, entrances, train | 160 x 160 | The metro under the avenue and the podium station |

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
          metro (Neon Underground): entrance in the slums, line under the avenue, station under the podium
```

- **Sections are lifted whole** from the demo scenes (the subtree as the artist built it), cleaned (demo cameras, input scripts, the 9-level LOD clutter far from play), and joined with the kit's own road, wall and bridge pieces. Where two sections meet, I build the seam by hand from kit pieces.
- **Traffic** on real roads: the avenue is the main artery (ground lanes in both directions), each section's through-street gets a lane, air lanes run over the avenue and between the megablocks. Cars are the kit's (UrbanCar, FloatingCar, the metro train on its line). Cars stop being ghosts: they follow the road pieces' lanes.
- **Ads** stay where the demos' artist hung them. Our lore propaganda (ASSET-107) replaces the picture on those same screens: megacorp in the megablock row, State on the podium, mixed in the slums. No ad is placed by code.
- **Look**: each section keeps the demo's own lighting recipe (fog, sky, emissive, placed lights), tuned to one night look for the whole map. Recommended: the packs' own URP look, not toon (L still toggles for comparison).
- **Vertical play**: the elevated street over the avenue, roofs in the slums, and the High City platforms and sky bridges up to the Uplink, all at kit scale so stairs and ramps work for a 4 m mech.
- **Uplink run**: the relays and the terminal move to the new map (a slum roof, the elevated street, the megablock plaza; the terminal on the podium's top deck). The hack takeover keeps working on the demos' own screens.

## Milestones (I stop at each and wait for kr0)

| # | Milestone | What kr0 sees | Done when |
| --- | --- | --- | --- |
| M1 | **Slums** | One slum district (Low Town + a neighbourhood block, about 220 x 200 m) with its alleys, shops and signs, a through-street with traffic, night lighting, the insertion | Walkable end to end with the 4 m mech, no holes, 30+ fps in the Editor, screenshots |
| M2 | **Avenue and elevated street** | The avenue with heavy ground and air traffic, the elevated street crossing it, ramps up, the metro entrance | Slums connect to it; the mech can cross under and over |
| M3 | **Megablock row** | Neon Buildings blocks, the plaza and the big billboards with megacorp lore ads | Connected to the avenue; reads as corporate, not slum |
| M4 | **Podium and Uplink** | High City platforms as the State's podium, sky bridges, the Uplink deck, the metro station below | Climbable from the megablock row |
| M5 | **Whole map** | Seams closed, relays and the Uplink run moved over, lore ads on the demos' screens, performance pass | The Uplink run plays start to finish on the new map |

The current generated Neon Undercity stays as it is until M1 is accepted, then it is retired (the builder code stays in git history).

## Decisions for kr0

1. **Look:** the packs' own URP look (recommended; it is what makes the demos read) or Flat Kit toon as the default.
2. **Scale:** kit 1:1 with the 4 m mech (recommended), map about 620 x 240 m instead of 768 x 512.
3. **Start:** go on M1 (slums).
