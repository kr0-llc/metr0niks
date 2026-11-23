# Undercity tour 2026-11-23: collision truth

Read-only check for kr0's look critique. Collision is the voxel grid (TDD-D52): each whole kit building is a voxel shape baked from its mesh (`Gen/Kit/UcKitShapes.g.cs`, by `art/hardlight/kit/kitbash/blender/shape_bake.py`), and the kit mesh is only the view. This file compares the two for the 23 kit pieces in the bake.

## Method

- **Voxels:** the 23 shapes decoded from `UcKitShapes.g.cs` (1 m cells, rot 0, footprint centred, y up from the street). The same table and keys as `art/hardlight/kit/kitbash/shape-report.json`.
- **Mesh:** `unity/Assets/Hardlight/Art/Meshes/UndercityKit/bldg/uc-kit-bldg-<piece>.glb` (near LOD). Loaded with trimesh, voxelised at 0.5 m and filled. None of the 23 meshes is watertight, so the fill is an estimate. Each mesh was tried as-is and mirrored on x (glTF to Unity handedness). The table uses whichever fit better; the two fits differ by less than 1 point on every piece.
- **Mesh volume outside voxels:** the share of filled 0.5 m mesh cells whose centre lies in no solid voxel. This is mesh you can see but cannot touch: shots pass through it and a mech walks into it.
- **Voxels outside mesh:** the share of solid 1 m voxels where none of 8 sample points falls inside the filled mesh. This is collision you cannot see: a mech bumps into air and shots stop on nothing. The bake rounds up to whole metres, so 5 to 15 % is expected. Above about 20 % is worth checking in the E captures.
- **Roof:** the voxel height map. The table gives the highest top and the largest square of equal height at 100 % scale, then that square at the scales the map places the piece (slum pieces at 200 %). The mech is 2 x 1.56 m wide (`HlTune.MechRadius`, scale 0.65), so a 4 m flat square holds one standing mech and 8 m gives room to turn and fight.
- Scales and counts are from the live build (`UndercityKitView.Instances`, run of 2026-11-23 on main d0c34891).

## The 23 pieces

| # | Piece | Role | Placed (scale %) | Mesh bounds, m (W x H x D) | Voxel bounds, m (W x H x D) | Mesh volume outside voxels | Voxels outside mesh | Roof: highest top; largest flat square at 100 % | Walkable for a mech (scaled) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | pack_07/Tokyo_01_Bicycle_Shop | Shanty | 7 (7x200) | 10.6 x 13.5 x 8.7 | 11 x 14 x 9 | 1.3 % | 12.1 % | 14 m; 5 x 5 m at 10 m (top level: 1 m) | yes, roomy: 10 m square |
| 2 | pack_07/Tokyo_03_Purple_Corner_Shop | Shanty | 10 (10x200) | 8.4 x 13.0 x 8.5 | 9 x 13 x 9 | 0.3 % | 8.5 % | 13 m; 5 x 5 m at 12 m (top level: 2 m) | yes, roomy: 10 m square |
| 3 | pack_07/Tokyo_04_Twin_Tank_Diner | Shanty | 10 (10x200) | 9.2 x 11.9 x 8.4 | 10 x 12 x 9 | 0.7 % | 15.2 % | 12 m; 4 x 4 m at 12 m (top level: 4 m) | yes, roomy: 8 m square |
| 4 | pack_07/Tokyo_06_Curved_Izakaya | Shanty | 11 (1x100, 10x200) | 11.0 x 9.4 x 8.4 | 11 x 10 x 9 | 0.9 % | 7.0 % | 10 m; 4 x 4 m at 8 m (top level: 2 m) | yes: 4 to 8 m square |
| 5 | pack_07/Tokyo_08_Narrow_Ramen_Shop | Shanty | 23 (2x100, 3x150, 18x200) | 7.4 x 10.5 x 7.4 | 8 x 11 x 8 | 0.3 % | 18.1 % | 11 m; 3 x 3 m at 10 m (top level: 1 m) | only at 200 %: 3 to 6 m square |
| 6 | pack_07/Tokyo_02_Yellow_Arch_Tower | Tenement | 7 (1x150, 6x200) | 8.8 x 23.8 x 8.8 | 9 x 24 x 9 | 1.1 % | 14.9 % | 24 m; 5 x 5 m at 23 m (top level: 1 m) | yes: 8 to 10 m square |
| 7 | pack_07/Tokyo_05_Stairway_Alley_Block | Tenement | 14 (14x200) | 9.0 x 14.8 x 8.6 | 9 x 15 x 9 | 0.6 % | 6.7 % | 15 m; 4 x 4 m at 15 m (top level: 4 m) | yes, roomy: 8 m square |
| 8 | pack_07/Tokyo_07_Tall_Olive_Tenement | Tenement | 6 (6x200) | 9.8 x 22.8 x 8.8 | 10 x 23 x 9 | 0.4 % | 6.8 % | 23 m; 4 x 4 m at 17 m (top level: 1 m) | yes, roomy: 8 m square |
| 9 | tower/cyberpunk_tower | Tower | 2 (1x150, 1x200) | 9.7 x 28.7 x 8.1 | 10 x 29 x 9 | 0.3 % | 15.1 % | 29 m; 4 x 4 m at 26 m (top level: 2 m) | yes: 6 to 8 m square |
| 10 | pack_11/Kowloon_Hero_Walled_Block | Walled | 4 (4x100) | 29.2 x 34.1 x 24.1 | 30 x 35 x 25 | 0.1 % | 20.9 % | 35 m; 11 x 11 m at 31 m (top level: 2 m) | yes, roomy: 11 m square |
| 11 | pack_01/Hero_Stack_Megablock | Tenement | 1 (1x150) | 27.0 x 19.8 x 14.4 | 27 x 20 x 15 | 0.3 % | 18.6 % | 20 m; 9 x 9 m at 18 m (top level: 1 m) | yes, roomy: 14 m square |
| 12 | pack_08/Retro_Skyscraper_Olive_A | Megablock | 3 (3x100) | 24.2 x 75.8 x 21.1 | 24 x 76 x 22 | 0.5 % | 0.4 % | 76 m; 9 x 9 m at 75 m (top level: 3 m) | yes, roomy: 9 m square |
| 13 | pack_08/Retro_Skyscraper_Cantilever_B | Megablock | 2 (2x100) | 24.5 x 83.5 x 21.1 | 25 x 84 x 22 | 4.1 % | 9.2 % | 84 m; 13 x 13 m at 81 m (top level: 1 m) | yes, roomy: 13 m square |
| 14 | pack_08/Retro_Curved_Drum_Tower | Megablock | 3 (3x100) | 21.4 x 48.1 x 22.9 | 22 x 49 x 23 | 0.4 % | 5.2 % | 49 m; 14 x 14 m at 48 m (top level: 2 m) | yes, roomy: 14 m square |
| 15 | pack_08/Retro_Night_Neon_Block_B | Megablock | 2 (2x100) | 51.2 x 44.4 x 28.5 | 52 x 45 x 29 | 0.1 % | 13.5 % | 45 m; 11 x 11 m at 43 m (top level: 1 m) | yes, roomy: 11 m square |
| 16 | pack_08/Retro_Bridged_Alley_Block_A | Megablock | 3 (3x100) | 54.6 x 47.0 x 30.0 | 55 x 47 x 30 | 0.7 % | 26.7 % | 47 m; 13 x 13 m at 39 m (top level: 1 m) | yes, roomy: 13 m square |
| 17 | pack_08/Retro_Podium_Command_Spire | Megablock | 1 (1x100) | 58.0 x 60.5 x 40.4 | 58 x 61 x 41 | 0.3 % | 3.4 % | 61 m; 8 x 8 m at 15 m (top level: 1 m) | yes, roomy: 8 m square |
| 18 | pack_08/Retro_Mega_Wedge_Ramp | Megablock | 1 (1x100) | 43.2 x 76.2 x 73.3 | 44 x 77 x 74 | 0.5 % | 14.4 % | 77 m; 20 x 20 m at 73 m (top level: 1 m) | yes, roomy: 20 m square |
| 19 | pack_08/Retro_Cylindrical_Silo_Cluster | Megablock | 5 (5x100) | 18.9 x 23.1 x 17.8 | 19 x 24 x 18 | 1.0 % | 42.4 % | 24 m; 9 x 9 m at 9 m (top level: 1 m) | yes, roomy: 9 m square |
| 20 | pack_01/PodTower_A | Megablock | 3 (3x100) | 9.8 x 28.7 x 9.2 | 10 x 29 x 10 | 3.8 % | 9.3 % | 29 m; 2 x 2 m at 27 m (top level: 1 m) | no: 2 m square |
| 21 | pack_01/PodTower_B | Megablock | 3 (3x100) | 10.9 x 27.1 x 8.1 | 11 x 28 x 9 | 3.2 % | 9.5 % | 28 m; 5 x 5 m at 28 m (top level: 5 m) | yes: 5 m square |
| 22 | pack_01/PodTower_C | Megablock | 3 (3x100) | 10.5 x 28.1 x 9.2 | 11 x 28 x 10 | 2.9 % | 17.6 % | 28 m; 3 x 3 m at 26 m (top level: 1 m) | no: 3 m square |
| 23 | pack_12/Hospital_Cross_Tower_Main | Tower | 1 (1x100, set 20 m up on the podium) | 36.1 x 32.4 x 30.1 | 37 x 33 x 31 | 0.0 % | 7.9 % | 33 m; 10 x 10 m at 33 m (top level: 10 m) | yes, roomy: 10 m square |

## Reading it

- **Bounds agree everywhere.** Mesh and voxel boxes match to within 0.5 m on every axis. The voxels are the mesh box rounded up to whole metres. No piece has a mesh poking a metre or more out of its collision box.
- **Very little of what you see is not solid.** Every piece has 0 to 4 % of its mesh outside voxels. The worst are Retro_Skyscraper_Cantilever_B (4.1 %, the cantilevered floors) and the three PodTowers (2.9 to 3.8 %, the pods). Shots and mechs pass through only thin skins of these.
- **Hidden collision is the bigger mismatch.** Retro_Cylindrical_Silo_Cluster (42 %) has its gaps between silos filled solid. Retro_Bridged_Alley_Block_A (27 %) has solid voxels where the mesh shows an alley under its bridge. Kowloon_Hero_Walled_Block (21 %) and Hero_Stack_Megablock (19 %) fill their courts and setbacks. Tokyo_08_Narrow_Ramen_Shop (18 %, 23 copies) fills its awning and shopfront recess. In play, a mech stops short of a facade it seems to have room to reach, and shots stop on what looks like open air at the silos and the bridged alley. These figures are fill estimates on open meshes, so they may overstate by a few points. The E captures show the blocks as they collide.
- **Roofs:** 21 of 23 pieces have a flat roof that one mech can stand on at their placed scale. PodTower_A (2 m) and PodTower_C (3 m) do not. The Tokyo shops at 200 % give 6 to 10 m squares. The highest point of every roof is a spike: a tank, mast or crown with 1 to 5 m of flat top. Roof routes R1 to R3 do not rely on these, because the map lays flat plates on the route roofs and keeps their cells drawn (`DistrictView.KeepPrims`, 3,717 kept cells in this build).
- **Not in this table:** the kit skins over map prims. The deck road (`uc-kit-hw-Straight16`, 66 placed) and piers (`uc-kit-hw-Pier`, 32) are scaled onto the deck's own voxel spans and pillars. The gateway skywalks (`uc-kit-sky-Conduit`, 15) are scaled into the 12 m gateway boxes. All three take their collision from those boxes, so they match by construction.
- **Roof plates on the avenue-side strip, measured in game:** this is the strip of kerb lots at x 286 to 306 along the avenue, not a kit piece. Its drawn roof (the cyan plate with the cream parapet in `F4-roofprops-293-116.jpg` and `F5-roofprops-294-446.jpg`) stands 3 to 6 m above the voxel top under it. The roof props on it (AC units, antenna, container) sit on the drawn roof, which is 16 m on the voxels. A mech landing there would sink 3 to 6 m into the drawn roof. See tour-facts.md, Floating.

## E captures

All are from the same chase camera as the tour, with `look ucbldg off`, which draws the baked voxels in the kit's place. Each `-blend` file is a 50/50 mix with the matching tour frame. The chase lens settles closer when the kit is off, because occlusion changes, so the blends do not line up exactly.

| File | Station |
| --- | --- |
| `E-02-low-slum-street.jpg` (+ `-blend`) | Low slum street, (30, 1, 97), looking +x |
| `E-03-narrow-lane.jpg` (+ `-blend`) | Narrow lane, (47, 1, 165), looking +z |
| `E-05-market-square.jpg` (+ `-blend`) | Market square, (140, 1, 205), looking +x |
| `E-08-roof-route-1-roof.jpg` (+ `-blend`) | Roof route 1, on the 30 m step, (243, 31, 394), looking +x |
| `E-14-walled-gate-street.jpg` (+ `-blend`) | Walled block gate street, (210, 1, 258), looking +x |
| `E-19-megablock-row-street.jpg` (+ `-blend`) | Megablock row street, (450, 1, 180), looking +z |
| `E-C1-high-sw.jpg` (+ `-blend`) | 120 m up off the south-west corner. With the kit off, the grey plane past the map edge goes too: the district is a slab in the sky (tour-facts.md, Far skyline) |
