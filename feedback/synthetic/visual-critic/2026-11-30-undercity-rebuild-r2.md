# Visual critic r2: SailOut "Undercity rebuild" after the SoRebuild fixes, 2026-11-30

Level `Levels/UndercityRebuild.unity` (M1 + M2), free cam in Play Mode, Lit and Toon, same poses as the first report (`2026-11-30-undercity-rebuild.md`), then 18 new poses and 12 more. Captures in `2026-11-30-undercity-rebuild-r2/`. All fixes of r1 hold in both looks. Three new or unmasked problems remain, two of them major.

## Status of every r1 issue

| r1 | status | evidence |
| --- | --- | --- |
| V1 hole + float (LOD sharing) | **fixed** | `01-v1-walls-lit-toon.jpg`: at pose (-21, 2.5, 12, yaw 0) the brick wall of `CityWalls09` is solid and the posters, pipes and AC units sit on it. Ray from the pose hits `CityTerrain_Window00b` at 8.0 m and a merged `BuildWindows00c 4` triangle at the same wall. Only leftover: in Lit that wall is almost black (see N3), Toon shows the brick. |
| V2 float (props over unlifted platforms) | **fixed** | Collider float scan over the whole level: Crate00, ElectricStreetBox00, RecyclerBin00 (2), SewerCover00 (1), Barrel00, GardenPit_premade 00b/01b/02b, UrbanCar00, the Coolbox/Pipe pile and the AD_Structure00 lights no longer appear. Remaining entries over 1 m are wall-mounted lights, cable bunches and ad-structure beams that hang on purpose. `02-v2-props-lit-toon.jpg`, `03-v2-lamps-v3-facade.jpg` at p1, p2 and the old prop spots show clean pavement. Two `Ad_Holo4` frames (147.4, -0.9, 52.6) and (201.7, 0.5, 53.5) read 2.6 and 3.8 m over a platform border: not captured, not ranked. |
| V3 hole (one-sided avenue facades) | **fixed** | pose (178, 2.45, 93, yaw 200): the north facade is solid from outside; (84, 2, -27) and (65, 2, 110) show closed backs, no black or z-fighting on the new back faces (`03-...jpg`, `04-v3-backs-v4.jpg`). |
| V4 hole (High Town FarFake boxes on the island) | **fixed** | pose (54, 2.45, 29, yaw 110): the boxes are gone and the view opens on the skyline (`04-...jpg`, bottom row). Unmasked N1 behind them. |
| V5 float (skyline over a pink void) | **changed** | The dark floor plane works: towers now stand on a ground, no pink void anywhere (`05-v5-skyline-floor.jpg`). But some tower blocks do not reach it, see N1. |
| V6 hole (BuildingFake03 flanks) | **fixed** | pose (188, 55, 2, yaw 270): flanks closed (`06-v6-v7-black-faces.jpg`, top row). |
| V7 light (black faces) | **still there, cause found** | see N3. The black bottom-left patch at (54, 2.45, 29) is not a wall: it is the pool, N2. |

Toon: every fix above is identical in Toon (the captures are Lit left, Toon right). Toon's saturated green pools under street lamps are look, not breakage.

## New and remaining issues

| id | class | sev | world position | camera pose (x y z yaw pitch) | capture | object path | likely cause | smallest fix |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| N1 | float | major | all round the island: e.g. (-103, 29, -6), (10, 23, -95), (-60..-100, 12..45, -70..0); an overhead slab with blocks hanging under it from the south edge | -72 2.5 0 270 0; -10 2.5 -64 180 8; -10 2.5 -64 150 0 | `07-N1-floating-skyline-west-south.jpg`, `08-N1-floating-skyline-slab.jpg` | `1 Slums/M1_HighTown/Merged/BuildWindows00f` (min y 11.5, no collider), `PlasticBare01` (min y 13.7), `BuildWindows00c 3` (min y 13.2) | High Town far buildings whose lower storeys or podium were not lifted: only the upper blocks exist, 12 to 14 m over the floor at y -1.2, with sky visible under them. Ray down from (-103, 11, -6) hits the floor 12 m below, no renderer in between | in the High Town `prep` callback in `M1()`, for every child with all renderers `bounds.min.y > 4` and nothing of it under y 2, either destroy it or `transform.position -= Vector3.up * (min.y + 1.2f)` so it stands on the floor. Cheaper: raise the floor-to-skyline contrast with fog, but that hides it only at distance |
| N2 | other | major | pool at (48..51, -0.9, 35..38), slums | 54 2.45 29 20 4 | `06-v6-v7-black-faces.jpg` middle row | `M1_LowTown/Environment Deco/LowerStreets/Pool/Water` merged as `Merged/Water 1`, material `Water 1`, shader `DLNK Shaders/ASE/Nature/WaterSimple`, queue 3000 | the ASE water shader renders pure black in both looks (it expects the demo's reflection and depth setup). The pool reads as a hole in the street | swap the `Water*` materials in the merge for a runtime URP Lit transparent dark blue-green (smoothness 0.9), or an opaque `SoCityFloor`-like dark with a little emission |
| N3 | light | major | High Town box backs at about (118..122, 2.5, 26), the `CityWalls09` wall at (-21, 3, 20), every `MetalBare*` face | 118 2.5 9 20 4; -21 2.5 12 0 3 | `06-...jpg` bottom row; `01-...jpg` top-left | `1 Slums/M1_HighTown/Merged/MetalBare02` (URP Lit, `_Metallic` 0.87, `_Smoothness` 0.81, base color 0.375); `BuildWindows00c 4` (smoothness 1, emissive) | no baked light and no reflection probe: ambient is skybox 0.2 grey, so a metallic 0.87 surface has almost no diffuse and nothing to reflect, and renders pure black. Smoothness 1 brick also reads black in Lit | in `Merge` or `Apply`, clamp `_Metallic` to 0.25 and `_Smoothness` to 0.5 for every merged material that is not glass or `_EMISSION`; or add one reflection probe over each district |

Not found: z-fighting (new back faces, the floor plane 0.15 m under the kit ground at distance and at the edges), pink or missing textures, sunk traffic (689 traffic renderers, none more than 0.3 m under the ground; cars hover 0.7 m over it), see-through walls, gaps at the slums-avenue seam (poses at x 70 and 92 along z -60 to 30: ring road and avenue ground join cleanly), holes at the avenue's far edges (all four edges end on the kit ground, then the dark floor, which reads as a drop but is solid and has a collider).

Pose artefacts, not issues: a camera 0.5 m from the red kiosk (`Light00`, a phone box) at (0, 2.5, 0); (30, 2.5, 40), (-10, 3.5, -48), (30, 3.5, -10) and (50, 2.5, -40) are inside structures.

Dropped props that should have stayed: none seen. The avenue streets in `13`/`a6`/`a7` poses keep their lamps, bins, planters, ad boards and cable poles; no street prop with a collider-bearing floor is missing in the captures. I could not diff the drop count against r1 (the build log is not available), so this is a visual check only.

## Patterns

1. **Unlit metal and shiny non-metal read black** (N3, and part of V7 and w1): one clamp in the merge clears every dark face in the slums.
2. **Demo shaders that need the demo's scene setup** (N2): any `DLNK ... ASE` shader will fail the same way; list them (`grep DLNK` over merged materials) and swap them in one pass.
3. **Skyline pieces lifted without their base** (N1): one filter in the High Town prep.

## After captures for kr0 (street level)

`2026-11-30-undercity-rebuild-r2/after-1-lit-slums-statue.jpg`, `after-2-lit-avenue.jpg`, `after-3-toon-slums-statue.jpg`, `after-4-toon-avenue.jpg`.

## Caveats

Probe scripts are in `/tmp/claude-1000/visual-critic/` (probe3-8.cs, float3.cs, poses_*.txt). Nothing in the project was changed; Play was stopped and the lock released after each run.
