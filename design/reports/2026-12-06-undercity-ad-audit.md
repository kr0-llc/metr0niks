# Undercity ad audit (ads takeover slice 2, sub-slice 7a, 2026-12-06)

kr0 2026-12-05: "make sure to improve the look of the map and placements of ads". The standard is `design/plans/2026-12-01-undercity-visual-plan.md` section 3 (street logic: an ad belongs
to a wall or a footing and faces the street it serves; never the camera). Every screen, board, mast and sign the game draws on the Undercity was read from the real grid (seed 4 and
seed 4242 for the dressing) with the same checks the new sites keep (`UndercityAdSites.WallBoard`, `HardlightUndercityAdSitesTests`), then given a verdict:

- **keep**: stays, at its spot (a copy of it is a site in `ext.ads` when it is a landmark screen).
- **move**: replaced by a site on the same street.
- **cut**: goes (sub-slice 7b removes the landmark's own placement code; 7a changes nothing the player sees of the screens).

## Counts

| Source | Audited | keep | move | cut |
| --- | --- | --- | --- | --- |
| `UndercityLandmark` (x 440 and junction wall screens 3, market 3, route masts 9) | 15 | 5 | 7 | 3 |
| `Billboards.Place` State and megacorp boards that are not paper (wall 5, rooftop 4, pole 7, plaza screen 1) | 17 | 17 | 0 | 0 |
| `UndercityPlan.Signs` (roof frames 3, State notices 28, shop signs 102) | 133 | 133 | 0 | 0 |
| `UndercityState` kit screens 6 and banners 2 (not drawn since kr0 2026-11-29, `KitShown` false) | 8 | 0 | 0 | 8 (dormant) |
| **Total** | **173** | **155** | **7** | **11** |

Left out of the count: the 95 paste-up posters and banner fields of `Billboards.Place` (paper boards; their rules are out of scope, kr0's plan) and `firstlight.json` (First Light's ads are out of scope).

## The landmark's screens and masts (`UndercityLandmark`, drawn today)

Columns: kind, x z, size W x H (m), bottom over its floor (m), the street it serves, verdict, what happens.

| Kind | x, z | Size | Bottom | Serves | Verdict | What happens |
| --- | --- | --- | --- | --- | --- | --- |
| x440 wall | 426, 87 | 5.5 x 16.5 | 11.8 | z87 | keep | `z87-1w` wall_v at the same spot (5.5 x 16.5 becomes the 4 x 8 board) |
| x440 wall | 503, 321 | 5.5 x 16.5 | 11.8 | z301 | keep | `z301-1w` wall_v at the same spot |
| x440 wall | 465, 407 | 5.5 x 13.5 | 11.8 | z408 | keep | `z408-1w` wall_s at the same spot, shrunk: today's 13.5 m board leaves under 1.5 m of wall over it |
| market wall | 162, 179 | 3.2 x 10.5 | 11.8 | z195 | keep | `z195-1w` wall_v, same spot (serves the spine and the market) |
| market wall | 167, 231 | 3.2 x 10.5 | 12.8 | z195 | keep | `mkt-1w` wall_v, same spot |
| market mast | 182, 228 | 3.2 x 9 | 11.0 | z195 | cut | the plaza has two wall boards now; a third on a mast 31 m from the ring centre adds clutter, not service |
| route mast | 122, 192 | 3.6 x 5 | 11.0 | z195 | move | the street's sites (a wall board or a kerb mast on the same street, in the file) replace it |
| route mast | 246, 192 | 3.6 x 5 | 11.0 | z195 | move | the street's sites (a wall board or a kerb mast on the same street, in the file) replace it |
| route mast | 368, 218 | 3.6 x 5 | 11.0 | z195 | cut | the footing stands in the avenue (x 306 to 388); the avenue has its own sites |
| route mast | 84, 430 | 3.6 x 5 | 11.0 | z408 | move | the street's sites (a wall board or a kerb mast on the same street, in the file) replace it |
| route mast | 222, 406 | 3.6 x 5 | 11.0 | z408 | move | the street's sites (a wall board or a kerb mast on the same street, in the file) replace it |
| route mast | 360, 430 | 3.6 x 5 | 11.0 | z408 | cut | the footing stands in the avenue (x 306 to 388); the avenue has its own sites |
| route mast | 464, 366 | 3.6 x 5 | 11.0 | x440 | move | the street's sites (a wall board or a kerb mast on the same street, in the file) replace it |
| route mast | 438, 280 | 3.6 x 5 | 11.0 | x440 | move | the street's sites (a wall board or a kerb mast on the same street, in the file) replace it |
| route mast | 464, 188 | 3.6 x 5 | 11.0 | x440 | move | the street's sites (a wall board or a kerb mast on the same street, in the file) replace it |

What the audit found, in street terms:

- **Almost no street is served.** Today z 87 has one screen (x 426), z 301 one (x 503), z 408 one wall screen and masts, the avenue none, the Market Cut none, the podium none, and the
  slum between x 0 and 300 has nothing but four route masts on the spine and the insertion street. A run down z 87 or z 301 from the west shows nothing for 400 m.
- One wall board (z 408, x 465) leaves under 1.5 m of wall over it (top row 25): it sits at the wall's roof line. The new `z408-1w` is the 5 x 5 board that fits.
- Two route masts stand in the avenue's lanes (x 368 and x 360, inside 306 to 388): a mast in a lane needs its bottom at 11 m, and these pass that, but the avenue is a lane the whole width
  and has wall boards of its own now (visual plan section 3: none in a lane).
- A State rooftop board (x 254, z 226, faces east) and the spine mast at x 246, z 192 (faces west) face each other 35 m apart (the rule: 40). The mast moves.
- The three x 440 wall screens are 5.5 x 16.5 and 5.5 x 13.5 m: bigger than any ASSET-117 frame. They keep their walls as 4 x 8 (`wall_v`) and 5 x 5 (`wall_s`) boards.
- Two large market boards 52 m apart (the square's north and south walls) face each other across the plaza: allowed (40 m rule, plaza, not a street's 60 m).

## The State and megacorp boards (`Billboards.Place`, drawn today)

All 17 stand on a wall or a footing and none is in a lane or a ring. Their bottoms are 12 to 14 m over the floor they face (the stepped terraces and the podium are floors), State on State
ground, one megacorp pole on the slum's south edge. Columns as above.

| Kind | x, z | Size | Bottom over its floor | Serves | Verdict | Note |
| --- | --- | --- | --- | --- | --- | --- |
| PlazaScreen/State | 619, 372 | 16 x 9 | 11.5 | side/none | keep |  |
| Pole/Commerce | 150, 432 | 7 x 3.5 | 0.0 | z408 | keep |  |
| Wall/State | 578, 30 | 9 x 6.8 | 14.7 | side/none | keep |  |
| Wall/State | 646, 498 | 8 x 6 | 13.7 | side/none | keep |  |
| Wall/State | 629, 18 | 10 x 7.5 | 13.7 | side/none | keep |  |
| Wall/State | 670, 427 | 10 x 7.5 | 14.7 | z408 | keep |  |
| Wall/State | 274, 25 | 8 x 6 | 22.7 | side/none | keep |  |
| Rooftop/State | 602, 280 | 14 x 7 | 0.0 | side/none | keep |  |
| Rooftop/State | 254, 282 | 12 x 6 | 0.0 | side/none | keep |  |
| Rooftop/State | 254, 226 | 13 x 6.5 | 0.0 | z195 | keep |  |
| Rooftop/State | 228, 482 | 12 x 6 | 0.0 | side/none | keep |  |
| Pole/State | 220, 150 | 7 x 3.5 | 0.0 | side/none | keep |  |
| Pole/State | 303, 42 | 7 x 3.5 | 0.0 | avenue | keep |  |
| Pole/State | 58, 252 | 7 x 3.5 | 0.0 | side/none | keep |  |
| Pole/State | 646, 430 | 7 x 3.5 | 0.0 | z408 | keep |  |
| Pole/State | 303, 486 | 7 x 3.5 | 0.0 | avenue | keep |  |
| Pole/State | 235, 50 | 7 x 3.5 | 0.0 | side/none | keep |  |

**One fix (7a):** a State pole at x 303, z 42 (seed 4; seed 4242: x 174, z 230) stood one metre in front of where a new wall board hangs and would have hidden it. `Billboards.Place` now
rejects any board whose box meets a site's room (`NearKeepOut` against `UndercityAdSites.Boxes`), so the placer takes another spot (seed 1: 105 boards become 104, seed 4: 112 stay 112 with the pole moved, seed 42: unchanged). No faction rule moved: State and megacorp boards still keep 40 m
apart where they differ (not extended to the sites: the faction mix on the avenue is a question for kr0, see below).

`HardlightBoardsTests.Place_BoardListHashIsPinnedForSeeds1_4And42` was already red before this change (seed 1 without the sites hashes to 14478012415925376898, the pin says 11332627602701556749; seed 42 is the same
with and without the sites and also differs from its pin), so its three pins are not re-recorded here; the thread that owns the pins re-records them on the next deliberate placement change (the values with the sites:
seed 1 4400459819363163055, seed 4 16144282896161036711, seed 42 7386273935252956723, Mono, `LookProfile.SetAll(true)`). Its four other red tests (a glow level, the vertex-colour material, a 3.6 MB music file
under the 2 MB cap, one slogan cut at 0.895 of 0.9) read materials, files and art cuts, not placement; this change touches none of them (not re-run on the base commit).

## Shop signs and State notices (`UndercityPlan.Signs`)

Stall and blade signs (102 on seed 4: box 14, pill 10, round 8, blade 36, blade stack 11, grille 11, arrow 12), 28 State notices (unlit, white on red, State fabric only) and 3 roof frames are street
dressing on the shopfronts, not screens: the lane rule is built in (blades never inside the 16 m lane, at most 1.2 m proud), a State notice stands only on State fabric (`StateFabric`), no
commerce frame on a State or Infra roof. They are kept as they are. Wayfinding does not use shop kinds: it has its own word list (kind `way`).

## The State kit (`UndercityState`)

`KitShown` is false (kr0 dropped the ASSET-104 State kit on 2026-11-29): the 6 screens and 2 banners are planned (`Plan` still returns them) and never built, so no player sees them. Kept as code for
a later pass; counted dormant, not as a cut. Palette: State gunmetal, white, red and sodium only (`UndercityState.Gunmetal`, `Lens`, `State`); the new wayfinding plates use exactly these.

## The new sites (`ext.ads` in `undercity.json`)

53 ad sites and 11 wayfinding signs, hand-placed in the `ADS` block of `tools/maps/undercity_compose.py` from the wall, corner and kerb scan of the real grid.

| Mount | Sites | | Faction | Sites |
| --- | --- | --- | --- | --- |
| wall_s 5 x 5 | 13 | | corp (megacorp commerce) | 44 |
| wall_w 8 x 4 | 12 | | state | 9 |
| wall_v 4 x 8 | 8 | | | |
| wall_u 12 x 3 | 4 | | | |
| mast_v 3 x 6 | 5 | | | |
| mast_s 4 x 4 | 3 | | | |
| corner_w 6 x 3 (two wings) | 5 | | | |
| corner_v 3 x 6 (two wings) | 3 | | | |
| sign (State plate) | 11 | | | |

Roof boards (`roof_w`, `roof_u`) are in the format and none is placed: the ASSET-117 anchor rule asks for a flat roof run 2.5 m deep and 1.4 x the box wide along the edge, a roof scan this pass did not do
(`Geometry` refuses a roof mount until it does). The walls, corners and masts fill every gap the plan names without them.

### The fun criteria (the numbers the tests count)

| Street | Sites | Longest stretch with none (m) | Sites per 120 m | Large boards | Closest two large (m) |
| --- | --- | --- | --- | --- | --- |
| z 87 | 8 | 99.5 | 1.9 | 5 | 61 |
| z 195 (spine) | 7 | 100 | 1.6 | 6 | 60 |
| z 301 | 8 | 103 | 1.9 | 5 | 103 |
| z 408 | 5 | 115 | 1.2 | 5 | 70 |
| x 440 | 9 | 76 | 2.1 | 4 | 104 |
| avenue | 11 | 74 | 2.6 | 7 | 63 |

- Large boards per 60 m: at most 1 on every street (the test: no two large sites of one street under 60 m apart).
- Wall and corner boards bottom 8 to 12 m up: 45 of 45 inside 8 to 14.
- Lane, Liberation ring, relay rings, vault spots, terminal disc: 0 sites inside. Opposite normals within 40 m: 0 pairs.
- X junctions with a corner wrap: 8 of 8 (the avenue and x 440 crossing z 87, 195, 301 and 408).
- Plazas: market 1 on its own plus the spine board on its north wall, podium 2, Market Cut 2.
- Wayfinding plates under the deck: 11, one every 48 m on the pillars (z 25 to 505), no gap over 48 m.
- Draw calls: the plates and words are one merged mesh in two draws (`UndercityWayfinding.Draws`); the ad sites draw nothing in 7a (7b swaps the landmark onto them).

### Open for kr0 and the next sub-slice

1. **7b** moves `UndercityLandmark.PlanScreens` onto `UndercityAdScreens.Plan` (the grid searches `PlanStreetWalls`, `FaceFrom` and `RouteMasts` go), so slice 1's takeover and spill cover every site.
2. **Faction.** The avenue's west wall boards are State (the voxel State kerb lots), its east ones megacorp (the band 4 megablock faces). Billboards keeps State and commerce 40 m apart where its own
   boards differ; the sites do not join that rule yet (a State pole near a megacorp wall board is possible). A question for the faction pass, not changed here.
3. **Words.** EXIT 出口, METRO 地鐵, PODIUM 平台, STATION 車站, HOSPITAL 醫院, AVENUE 大道 are drafted (`content/text/_proposed/2026-12-06-undercity-wayfinding-words.json`, each `zh_check: native-reader-needed`);
   MARKET 市場 and CLINIC 診所 reuse the shop list. The plates carry a word, not an arrow: they say what the pillar bay is near, not which way to walk.

## 7b and the captures (2026-12-06)

- `UndercityLandmark.PlanScreens` is now the map's sites (61 screens, one merged mesh, under the takeover's 64): the grid searches and the route masts are gone. First Light's crop carries the 13 sites inside it.
- Before and after, night, seed 4242: `art/hardlight/playtest/2026-12-06-ad-placement/{before,after}/` (`contact-before-after.jpg` is a sheet of four stations). Before is the 7a state with the landmark's old grid placement. Draw calls: 0 more at every station but c2 (+2, the plates); triangles +25 792 a frame (the screens' words, 15 screens become 61); screen mesh vertices 6 384 to 20 820.
- The critique harness opened on First Light's crop (a new campaign starts there since GDD-D255), so its stations past x 306 shot the void; it now restarts as an Uplink raid first. Every earlier set of frames from it, and `UndercityHoloAdCapture` which does the same, should be read with that in mind.
- The plates stand 1 m off the voxel pillar: the drawn kit pier is 4 m deep, the voxel pillar 2, and a plate on the voxel face sat inside the pier.
- `HardlightBoardsTests` has the same five red tests on a clean checkout of main (090d1dba2): the keep-out caused none of them.

## Review fix pass (2026-12-06, after `feedback/synthetic/reviewer/2026-12-06-ad-placement-review.md`)

- **Takeover after the rebase:** `HardlightKrewTakeoverTests` 24/24, Feel 6/6, HoloAds 16/16, AdLogic 8/8, Landmark 10/10, AdScreens 10/10. A 12 x 3 UltraWide screen takes the nearest packed shape's faces (Wide) and the Wide SIGNAL RESTORED card (`UndercityLandmark.RestoredFor`, the shader's twin; test).
- **Faction:** `AdSite.Fac` rides on `Screen.State`; `PlanFaces` takes the family from it (State sites State faces, corp sites megacorp), tested on every screen and on the built mesh's face sets.
- **Heights** are counted over the floor in front of the board (`UndercityAdSites.FloorOf`, a corner wrap over both wings' floors), in `Geometry`, the sim test and the AdLogic test. Sites that fell under 8 m were raised to 10 over their floor or re-sited on the same wall; the corner at x 440 x z 87 moved across the crossing (its far wing stood over a 10 m terrace), the one at x440 x z408 to its south side.
- **Masts** face along their street and stand on the 13 m line (`MastOutHi` 5.5; test), clear of every other street's lane.
- **End walls:** z 195, 301 and 408 run into the podium's west wall at x 515: a large `wall_u` centred on each, facing west down the street (3; z 87 ends on a wall that is not flat). The two across-street boards they displaced (the old z 301 and z 408 copies of today's x 440 screens at x 503 and x 465) are cut.
- **Counts:** 54 ad sites (7 wall_v, 7 wall_s, 14 wall_w, 9 wall_u, 9 masts, 8 corner wraps) and 11 signs; 62 screens, under the takeover's 64. The relay ring is the 7 m splice reach and a metre (8 m), not 12.
- `firstlight_crop.py` is checked byte for byte beside the compose script.
