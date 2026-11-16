# City planner: Hardlight uplink area (2026-11-16)

city-planner, for kr0. Asked by kr0 after playing the Juggernaut extraction event (2026-11-16): "make the hospital area by the uplink larger and with a metroliner station and other things the boys can break. Not crowded the boss needs space to run around. The minor mobs accumulate too much" and "Make the charge zone a bit bigger". Rule set: `design/city-planning.md` section 11 (proposed). Read from `unity/Assets/Hardlight/Gen/RaidGen.cs`, `Sim/HlTune.cs`, `Sim/HlRoster.cs`, the GDD (Extraction, the Juggernaut, The district) and canon `hospital-v1`, `junction-station-v1`, `plaza-siege-v1`, `plaza-siege-v3`, `uplink-tower-v1`. The research note `research/2026-11-16-boss-event-findings.md` did not exist yet; check these findings against it.

## Headline numbers

| What | Today | Proposed |
| --- | --- | --- |
| District | 400 x 336 x 96 m | 480 x 336 x 96 m (+20 percent area) |
| Terminal T | corner pad, x 349, z 53 or 283 | x 384 (L - 96), z 160 to 176 (centred) |
| Zone radius | 45 (fallbacks 40, 30) | 55 (fallbacks 50, 45; never below 45) |
| Clear floor | 94 m square (2R + 4) | 63 m disc (R + 8), nothing above the floor |
| Edge band (breakables) | none | 63 to 90 m, props at most 15 percent, 6 gaps of 16 m |
| Buildings | vault tower can stand 49 m from T | none but the station within 90 m |
| Slam pillars near the zone | 0 (nearest ~220 m away) | 10 or more at 58 to 90 m, every zone cell within 75 m of one |
| Hospital | none (generic towers) | 56 x 56 x 12 m block, 40 x 40 ward tower to 80-86 m, 56 x 24 m forecourt |
| Metroliner station | none | deck 24 m wide at +20 m (18 m clear), 96 m platform, 3-car stopped train, 2 stairs, portals at both ends |
| Breakables | 0 to 8 planters and barriers | 31 props: 6 masts, 1 monument, 2 boards, 4 kiosks, 6 barricades, 8 vehicles, 4 planters |
| Wave 5 rest lands | 60 to 105 m round T | 75 to 110 m, only in 4 or more spawn pockets in 3 sectors |
| Charge trickle | 70 to 110 m | 80 to 120 m, round-robin over the pockets |

A charge (12.7 m/s x 1.8 s) runs 23 m; the 126 m clear chord is 5.5 charges, and a charge started at the rim and aimed outward ends in the edge band, in something to wreck.

## Where today's area breaks the rules (newest first)

1. **The phase-2 pillar slam has nothing to slam near the zone.** The only Pillar marks are the transit deck's (x about 96 to 130); T is at x 349, so with `BossSlamReach` 30 m the boss must leave the zone by about 200 m to slam. Section 11 puts 10 or more Pillar marks (station, hospital canopy, vault colonnade) 58 to 90 m from T. Implementer: check how the slam picks a pillar today (does it walk to one, skip, or fail?) before relying on this.
2. **The zone sits in a corner.** `padZ` is 6 or D - pS - 6 and `padX` is L - pS - 4, so the zone's rim is 4 to 8 m from two district edges. Half the boss's run room and every outward charge hit the map edge, and there is nothing there to break.
3. **Wave 5 and the charge trickle crowd one side.** With T in a corner, much of the 60 to 105 m (and 70 to 110 m) landing ring is off the map, so every landing falls in the one inward sector: the adds arrive from the same side and pile up between the crew and the rest of the podium. This is a likely layout share of "the minor mobs accumulate"; caps and rates are the architect's (GDD Extraction).
4. **The fallback can break the GDD.** `ExtractRFallbacks` {45, 40, 30} lets a seed take a 30 m zone, while the GDD promises clear floor for the whole 45 m zone. The pad is placed after the plaza cover, so cover can push the zone down. Section 11 places the uplink area first and never falls below 45.
5. **A tower can stand on the rim.** The vault slides in z to the pad's edge plus 2 m, so a 36 m wide, 60 to 85 m tall tower stands about 49 m from T: inside the run disc kr0 asked for.
6. **No landmark at the far point.** The podium's towers are generic (Stone, Cream, Indigo, Glass); there is no hospital or station, so the far point does not read as a place (section 4: building types readable at a glance; GDD: clinics and transit buildings).
7. **Old: the transit deck's line ends are bare** at z 0 and z D (section 2: every line end is built). Section 11's station gets portal blocks; the transit deck should get the same.

## What must stay true

Insertion to T walk; T at 70 percent or more of L; streets 20 m; the grand stair and skybridge; podium height 20 and H 96 (the ward tower stops at 86); colour roles (no GovRed on the hospital, `PadPaint` only on the terminal ring, Sodium only as street light); every pillar holds two spans (the existing RaidGenTests check). The existing `HlTune.ZoneRadius == RaidGen.ExtractR` test carries the new 55.

## What the generator must change

1. L 400 to 480 (GDD "about 400 by 336" changes: architect row, kr0 decides). Fallback plan if kr0 keeps 400 is in section 11 (tighter, not recommended).
2. Order: podium and stair, then the uplink area (T, clear disc, area square T plus or minus 90, station, hospital, vault and colonnade, canopies), then the hologram plaza's cover (kept out of the disc), then edge-band props, then towers round the reserved squares, then marks and the Route.
3. Pad reserve: the 2R + 4 square becomes the 63 m clear disc plus the 180 m area square; `ExtractRFallbacks` becomes {55, 50, 45}; `ExtractR` and `HlTune.ZoneRadius` 55 (GDD-D109 successor row: zone 45 to 55); `AroundLo` 75, `AroundHi` 110; `TrickleLo/Hi` 80 / 120; pocket list on `RaidLevel`.
4. A reusable station template (deck, pillar pairs as Pillar marks with spans, platforms, canopy, train cars as chunks, stairs, kiosks, portal blocks) and a hospital template (block, cross tower, forecourt canopy on pillar pairs, ramp).
5. Route: the vault leaves the Route unless it stays within 20 m of the line to T (architect: is the vault an objective the Route must pass?).
6. Determinism goldens re-cut once, on purpose.

## EditMode checks (seeds 1 to 60)

1. ExtractR is 55 on every seed; T is 70 percent or more of L from the insertion.
2. No voxel above the podium floor within 63 m of T.
3. Edge band (63 to 90 m): props at most 15 percent of its area; 6 or more radial gaps 16 m wide, one on the skybridge-to-T line; counts (6 masts, 1 monument, 2 boards, 4 kiosks, 6 barricades, 8 vehicles incl. 2 ambulances, 4 planters); nothing over 6 m but masts, boards and the monument (16 m cap); 12 m between props.
4. No building footprint within 90 m of T except the station deck, pillars and stairs.
5. Exactly one hospital: 56 x 56 block, 40 x 40 tower, the tallest roof within 120 m of T, forecourt facing T, on the opposite z side from the vault.
6. Station: line from z 0 to D; a portal block at each end; platform 96 m, centred within 8 m of T's z; 3 train cars on the west track; 2 stairs; 18 m clear under the deck.
7. Slam pillars: 10 or more Pillar marks 58 to 90 m from T, each holding 2 spans; every zone cell within 75 m of one.
8. Walk: insertion reaches a standable cell within 4 m of T; the zone's cells form one standable connected set.
9. Pockets: 4 or more, in 3 sectors 60 degrees apart, 75 to 120 m from T, 12 or more standable 9 m-clear cells each, a clear line at 4 m from each landing cell to the zone rim.
10. Colour roles on the area (section 9, check 6).
11. Budget: generation time and voxel count stay inside today's limits plus 20 percent.

## Art requests (for the art-director; no art made here)

- A podium metroliner station sheet at the 6.5 m mech scale: elevated deck on pillar pairs, two platforms with canopy, a stopped 3-car train, people stairs, a transit kiosk, a portal block at a district edge; State palette, cyan transit sign. Base it on `junction-station-v1` and the train in `plaza-siege-v1`.
- An uplink area map board (top-down): T, the 55 m zone, the 63 m clear disc, the 63 to 90 m edge band with its props and gaps, hospital and forecourt, vault and colonnade, station, spawn pockets.
- A breakables prop sheet: Sodium light mast, State monument (toppled state too, as in `plaza-siege-v1`), State poster board, kiosk, red barricade, ambulance, van, State patrol car, planter.
- `hospital-v1` draws its helipad ring pink; section 4 makes it cyan. Ask kr0 which wins, or redraw.

## Open for kr0 (via the architect)

- Zone 45 to 55 m and district 400 to 480 m are GDD rules: a decision row before code.
- Is the hospital a State clinic (State palette, State posters) or a megacorp one (catalogue row 19: b health board)? Section 11 keeps row 19 and no GovRed.
- The mob pile-up is part layout (item 3) and part caps and rates; the research note and architect should size the caps.
- Lore queries still to run (no Bash here): `npm run lore:ask -- "metroliner"`, `-- "hospital"`, `-- "uplink crown"`, and `npm run art:find -- "megacity district"`. A Grep of `lore/` found no metroliner, hospital or clinic entry, so both stay common nouns.
