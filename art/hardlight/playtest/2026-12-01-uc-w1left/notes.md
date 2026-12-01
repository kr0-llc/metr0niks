# Wave 1 leftovers (2026-12-01)

Stations a6, r6, e3, a3, r2 (noday), seed 4242. Before: ../2026-12-01-undercity-w1-final/.

1. Podium commerce ads. `Billboards.Place.cs` `CommerceBld`: under `UcLook` (Undercity profile and look) a Megacorp-kind tower in the podium band is State, so the AdTower is dropped (it only takes Commerce towers) and wall/roof/drop-in boards there take State cuts. The old (646,483) tower and (599,280) roof board are gone or State. Foundry and `undercity off` unchanged. Test: `PodiumBand_HasNoCommerceBoard_OfAnyKind_OnSeed4242AndTwoMore`. Board hash pins for seeds 1, 4, 42 re-recorded (all Undercity; see the comment on `Pins`).
2. Hologram. `UndercityLandmark.cs`: `HoloAt` (572, 17, 262): plinth underside on the slab top (y 21), 100 m west of the Uplink ring centre, outside its 55 m disc; fixed facing `HoloFace` (east, the plaza), no longer turns to the camera; `HoloSiteOk` (solid under the plinth, 4 m slab of cells across the full 124 m width clear to the sky) gates the mount. The old spot hung at y 52 over the terminal. Chosen from a column probe: x 560..580 is slab only for z 190..334; x 584+ hits structures. Tests: `Hologram_StandsOnTheSlab_PlinthTouchesSolid_AndTheSiteIsWhole` (seeds 4, 9, 23), LightPos test now > 60.
3. NIGHT MKT poster: it is commerce atlas art (ASSET-042), so left as is; kr0 call (plan question 4).

Draw calls (run.log, before -> after): e3 782 -> 945, r2 3286 -> 4517, r6 2158 -> 2806, a3 2148 -> 2628, a6 1439 -> 1923. The rise is not from this change (no new geometry; the hologram is one mesh): this run was a cold first capture in a fresh Editor, the before run was warm. Treat as unverified.

Frames: the a3/r6 hologram now shows as a plinth band far off; r6 sees the back of the figure (the approach is west, the front looks east at the plaza). a6 no longer shows the red band at the top.
Tests: AdLogic 7/7, Landmark 10/10, pinned hash 1/1 (EditMode, own Editor). Not run: the rest of HardlightBoardsTests (Nightly).
