# Undercity tour 2026-11-23: captures and facts

These are captures only, with no fixes, taken for kr0's look critique ("more cyberpunk; whole-zone tour; structures connect, no hanging; lighting and ambience; textures and shading; collision boxes; building variety; favela or cyberpunk slum; oppressive State architecture with surveillance cameras; distance").

- **Build:** main d0c34891 (worktree `uc-tour`). The Undercity is one authored map, `Resources/Maps/undercity.json`, 768 x 512 x 96: 124 kit lots plus the hospital is 125 whole kit buildings over the baked voxels.
- **How:** a temporary PlayMode harness, not committed. It ran Unity 6000.6.5f1 in batchmode with graphics (Vulkan, DISPLAY :1), with `-noaudio` and `-hlnosave`, and left no Editor open. Run 1 took every shot in sections A to E. A second short run measured draws and triangles per station and took the two F verification shots. Each frame is a camera render into a 1600 x 900 RenderTexture at 4x MSAA, saved as JPG; every file is under 400 KB. Waves were off and enemies cleared before the tour; relay drones still show.
- **Look state:** the defaults (`LookProfile.SetAll(true)`): shader look `flat` (2 light steps, shadow 0.55, grade 0), cel on, line weight 1, fog on, kit warm, `ucbldg on`, `uchousing off`, night `auto`. A raid starts in day, so A, C, D and E are the start-of-raid day look.
- **Chase camera:** the game's `ChaseCamera` on the player mech at the default view. It sits about 21 m behind the mech and 13 to 25 m up, looking down about 40 degrees, FOV 52. The occlusion fade cuts cones through anything between the lens and the mech (visible in 18 and E-05).

## Files

| Set | Files | What |
| --- | --- | --- |
| A | `01-...` to `30-...` | Tour, west to east, chase camera; the table below gives each station's coordinates |
| A | `contact-A-tour.jpg` | Contact sheet of the 30 tour frames |
| B | `B-01`, `B-03`, `B-05`, `B-14`, `B-17`, `B-19`, `B-23`, `B-24` | 8 key stations at night with rain (`look night on`, `look rain on`) |
| C | `C1-high-sw`, `C2-high-se`, `C3-high-ne`, `C4-high-nw` | 120 m up, 40 m outside each corner, looking at the map centre (384, 0, 256), FOV 60 |
| C | `C5-street-spine-east` | Street level, eye 3 m, from (2, 3, 205) east down the spine street (z 195 to 215, 768 m long) |
| D | `D1` to `D8` (+ `D7b`) | Free-camera close-ups; poses below |
| D | `contact-D-closeups.jpg` | Contact sheet of the 9 close-ups |
| E | `E-*.jpg`, `E-*-blend.jpg` | Collision truth: kit meshes hidden (`look ucbldg off`), baked voxels only; the blend is 50/50 with the tour frame |
| F | `F4-roofprops-293-116`, `F5-roofprops-294-446` | Verification of two floating-check hits (see Floating) |
| | `collision.md` | Mesh vs voxel for the 23 kit pieces, and walkable roofs |

### A: stations

| # | File | Mech at (x, y, z) | Faces |
| --- | --- | --- | --- |
| 1 | `01-insertion-street` | 14, 1, 418 | +x (east) |
| 2 | `02-low-slum-street` | 30, 1, 97 | +x |
| 3 | `03-narrow-lane` | 47, 1, 165 | +z (north) |
| 4 | `04-market-cut` | 112, 1, 236 | north-west, up the diagonal cut |
| 5 | `05-market-square` | 140, 1, 205 | +x |
| 6 | `06-slum-plaza` | 64, 1, 330 | +z |
| 7 | `07-tenement-gateway` | 221, 1, 311 | +z, at the gateway over x 221 |
| 8 | `08-roof-route-1-roof` | 243, 31, 394 | +x, on R1's 30 m step |
| 9 | `09-roof-route-1-street` | 236, 1, 418 | south-south-west, at R1 from the north street |
| 10 | `10-roof-route-2-roof` | 65, 23, 263 | -z, on R2's 22 m step |
| 11 | `11-roof-route-2-street` | 98, 1, 262 | west-south-west, at R2 from the x 88 street |
| 12 | `12-roof-route-3-roof` | 293, 25, 259 | -x, on R3's 24 m step |
| 13 | `13-roof-route-3-street` | 270, 1, 311 | -z, at R3 from the z 301 street |
| 14 | `14-walled-gate-street` | 210, 1, 258 | +x, down the gate street |
| 15 | `15-walled-court` | 244, 1, 250 | +z, the court at the walled relay |
| 16 | `16-west-ramp` | 313, 1, 336 | +z, at the foot of the west ramp |
| 17 | `17-overpass-deck` | 337, 15, 440 | -z, on the deck |
| 18 | `18-under-the-deck` | 350, 1, 250 | +z. The chase lens rises above the deck, so the frame shows the deck top with the fade cut through it; D4 is the shot from under the deck |
| 19 | `19-megablock-row-street` | 450, 1, 180 | +z, the x 440 street |
| 20 | `20-freight-yard` | 420, 1, 100 | -z |
| 21 | `21-car-park` | 450, 1, 155 | -x |
| 22 | `22-state-annex-vault` | 420, 1, 228 | -x, at the band-3 vault (388, 1, 229) |
| 23 | `23-podium-approach` | 478, 1, 300 | +x, at the podium wall (PodX 515, 20 m up) |
| 24 | `24-uplink-terminal` | 620, 21, 262 | +x, at the terminal (672, 20, 262) |
| 25 | `25-hospital` | 600, 21, 150 | +x |
| 26 | `26-metro` | 640, 21, 70 | east-south-east |
| 27 | `27-edge-west` | 10, 1, 311 | -x, outward |
| 28 | `28-edge-north` | 200, 1, 500 | +z, outward |
| 29 | `29-edge-east` | 740, 21, 300 | +x, outward (the mech stands on the rail strip) |
| 30 | `30-edge-south` | 194, 1, 8 | -z, outward |

### D: close-up poses

| File | Camera at | Looking at | Subject |
| --- | --- | --- | --- |
| `D1-kit-base-ground` | 30, 3.2, -1 | its shopfront | Tokyo_08_Narrow_Ramen_Shop at 200 %, lot (16, 8) |
| `D2-kit-roofline` | 100, 53, 48 | roof edge | Tokyo_07_Tall_Olive_Tenement at 200 %, lot (66, 30), 46 m. The map's south-west edge and the pack_02 skyline are behind it |
| `D3-sign` | 120.5, 17, -0.7 | (124.5, 18.5, 8.3) | A vertical neon sign (HlDressing VerticalSign) |
| `D4-pier-foot-deck-edge` | 311, 2.5, 248 | pier at z 264 | Deck pier foot and deck edge (deck x 320 to 354, top 14 m) |
| `D5-gateway-skywalk-joint` | 38, 5, -3 | (32, 13.5, 16) | Gateway skywalk (prim 32, 12, 9; 18 x 8 x 15) where it meets the shops |
| `D6-ramp-joint-top` | 296, 12, 374 | (313, 14, 388) | Top of the west ramp, where it meets the deck |
| `D7-state-annex-cameras` | 413.5, 12, 214.5 | the band-3 vault (388, 229) | The State annex at the vault; its two cameras are at (388, 10, 242) and (388, 11, 251) |
| `D7b-state-podium` | 495, 30, 240 | (560, 21, 300) | The podium edge and plaza |
| `D8-slum-shack-cluster` | 30, 30, 120 | (70, 4, 165) | A slum block around the narrow lane |

## B: night and rain

Both exist. `look night on` sets the day-to-night blend to 1 (`LookProfile.NightSwitch`; the default `auto` follows the sim's `Raid.NightBlend`, and a raid starts in day). `look rain on` turns on `HlWeather`'s rain, which is off by default (kr0 2026-11-14) and is also op 2's night rain. Both were set through `LookProfile`, and the first night station settled for 150 frames. Measured at night: the moon is 0.55 (day 1.2) and blue (0.70, 0.78, 1.00); flat ambient is (0.26, 0.27, 0.42) (day 0.34, 0.37, 0.50); fog colour is (0.16, 0.16, 0.30); 22 point lights are on (pool and sign spill, none casting shadows); there are 500 rain particles and 136 ripples. In the captures the night reads as a dusk tint with rain streaks and ripples: the shop windows, the podium's cream paving and the deck read almost as bright as in day.

## Floating check

**Method.** I took every enabled near-LOD mesh under the dressing root (signs, props, boards, roof clutter, decals, the kit buildings' merged meshes, deck and skywalk skins), welded it at 2 cm, split it into connected pieces, and grouped touching pieces of the same object. That gives 55,792 pieces in 8,535 objects. An object counts as floating when none of its pieces is within 0.35 m of a solid voxel (the collision grid, `District.Grid`) and its bottom is above the street (y > 1.35). The check is against collision, so it also flags things that look attached to a kit mesh but have no voxel behind them.

**Result: 667 of 8,535 objects (7.8 %) have no voxel within 0.35 m.** None are kit buildings: every kit building mesh touches its voxels.

| What | Count | Where (x, y, z) | Notes |
| --- | --- | --- | --- |
| Neon glyph strokes and tubes | 543 | All over; 136 in the avenue-side kerb strip (x 283 to 306) | 0.35 to 1.1 m off the voxel face. Sign letters and tubes on brackets hang on the kit mesh, not the voxels. They read as attached in the captures |
| Neon halos (glow cards) | 46 | Mostly the kerb strip, e.g. (295, 3, 88), (302, 3.6, 71), (285, 6.5, 180) | Shop-mouth glow cards 0.7 m off the wall |
| Neon on the kerb strip at roof height | 2 | (294.5, 18, 418), 21 m long; (294.5, 17, 97), 21 m long | Neon runs 16 to 17 m above the voxels under them, on the drawn roof edge |
| Roof crown strips on podium buildings | 3 | (619, 64, 470), 39 m long; (684, 36, 470), 42 m long; (707, 51, 44), 41 m long | Roof AcBank, Garden and Antenna edge pieces 13 to 18 m above any voxel |
| Roof board lamp heads | 14 | (234, 39, 130 to 139); (211, 39, 350 to 359); (248, 63, 326 to 343); (594 to 603, 43, 280) | Lamp heads on rooftop board frames; nothing solid within 3 m. The frames themselves stand on roofs |
| Skybridge feet | 14 | (412, 15, 154 to 162); (56, 15, 166 to 169); (26, 15, 60); (258, 15, 20) | Skybridge mounting plates 14 m up and 1 to 3 m off any wall. Two of these bridge ends hang in air |
| Pole board faces | 7 | e.g. (138, 27, 432) | Pole boards' faces; the poles reach the ground |
| Street stencil plates | 5 | | |
| Ground decals over air | 16 | (35.8, 29, 140) 28 m over the street; (764.7, 41, 483); (440, 37, 119); (271, 32, 238); (510, 54, 48); (479, 17, 85); (154, 49, 493) | Roof decals on a roof that has no voxel at that height |
| Roof props on the kerb-strip drawn roof | | (293, 19 to 21, 116), (294, 21, 446), (293, 22, 36), (293, 22, 502), (295, 19, 162 to 187) | They touch voxels within 0.35 m at one corner, so they are not counted above, but their bottoms are 3 to 6 m over the voxel top (16 m). `F4` and `F5` show them standing on the cyan drawn roof, so they look grounded while collision is lower |

**Seen in the captures but not caught by the check** (outside the grid or not part of the dressing):
- The far skyline towers (pack_02) stand on a bare grey plane past every edge of the map (C1 to C4, D2, 27 to 30): lone towers on an empty floor.
- The sky's painted skyline band floats above the horizon with a pale gap under it (C1 to C4, D2, C5). Its bottom edge hangs mid-sky as a row of flat cards.
- With the kit off (E-C1) the grey plane goes too, and the district is a slab with sky under its edges.
- D8 shows dark flat panels at roof height (top left, around x 30 to 60, z 150 to 200) that read as sheets hanging over the roofs. I did not identify them in the data.

## Lighting setup (day, as a raid starts)

- **Sun:** one directional light named "Moon": cream (0.96, 0.93, 0.86), intensity 1.2, rotation (50, 322, 0), soft shadows. URP shadow distance 50 m (quality 40 m), 4 cascades, 2048 map. Shadows end about 40 to 50 m from the lens, which the 120 m shots show.
- **Ambient:** flat mode (0.34, 0.37, 0.50), intensity 1. The skybox material is Procedural; the visible sky is HlLook's drawn sky with clouds that drift with the sim tick.
- **Fog:** on, linear from 160 to 680 m, colour (0.43, 0.47, 0.63). In the corner shots the far map edge fades to a pale blue band.
- **Post:** one global `InkVolume` (weight 1). Its profile is built at runtime, so its overrides did not read from `sharedProfile`. Per the Metro Lab TDD it carries bloom on the neon, and LookProfile names the LUT and haze under `neon`. The URP renderer (`PC_Renderer`) has one feature, ScreenSpaceAmbientOcclusion (active). The ink outline is `InkOutlinePass`, which `HlLook` enqueues per camera rather than as a renderer feature, with a jump-flood pass for actors. URP: render scale 0.75, MSAA off (the captures used 4x on the RenderTexture), HDR on, depth and opaque textures on, at most 4 additional lights per object, per pixel.
- **Lights:** day has 1 directional and 0 point lights. Night has 1 directional and 22 point lights (neon pools at intensity 2.2, range 20 m; sign spills at 1.8, range 8 m; no shadows). Emissive surfaces are the kit glow faces, which go into the neon mesh, plus `Hardlight/Neon` (2 materials, 247 renderers) and `Hardlight/NeonHalo` (1 material, 66 renderers).
- **Particles at rest:** no ambient particles in day. At night with rain: 500 rain particles and 136 ripples.

## Materials and shaders

- **115 distinct materials on 3,750 active renderers:**
  - `Hardlight/InkLit`: 98 materials. 25 are textured: the Tripo street props, boards and vehicles, 2048 px `_BaseMap` each, on 198 renderers. 73 are flat vertex or ink colour, on 4,248 renderer slots.
  - `Hardlight/Kit/InkLit`: 8, flat.
  - `Hardlight/Kit/InkBlob`: 4.
  - `Hardlight/Neon`: 2.
  - `Hardlight/NeonHalo`: 1.
  - `Hardlight/Shard`: 1.
  - `Sprites/Default`: 1.
- **Kit buildings:** all 125 are drawn by the dressing's one lit material (HlInkLit) with the kit's vertex colour (ASSET-102: `COLOR_0`, no UVs, no textures). They are merged per region into `kit lod` objects, each with a near and a far mesh (LODGroup: near above 0.4 screen height, culled below 0.004), giving 4,172 buckets and 383,627 kit triangles. Flat colour, then the 2-step flat light. Hatching density 1 on the kit materials.
- **Outlines:** screen-space depth and normal ink lines on the world (`InkOutlinePass`, world line weight 1, facade ink fading out by 140 m). The jump-flood outline is 9 px at 1080p on mechs (`celline`) and 4.5 px on enemies (`celenemy`).
- **Voxels:** the district's column meshes (18,602 triangles while the kit hides 4,505 chunks; 106 chunks partly hidden).

## Variety: placed count per kit piece

| Piece | Placed | | Piece | Placed |
| --- | --- | --- | --- | --- |
| Tokyo_08_Narrow_Ramen_Shop | 23 | | Retro_Skyscraper_Olive_A | 3 |
| Tokyo_05_Stairway_Alley_Block | 14 | | Retro_Bridged_Alley_Block_A | 3 |
| Tokyo_06_Curved_Izakaya | 11 | | Retro_Curved_Drum_Tower | 3 |
| Tokyo_03_Purple_Corner_Shop | 10 | | PodTower_A, B, C | 3 each |
| Tokyo_04_Twin_Tank_Diner | 10 | | cyberpunk_tower | 2 |
| Tokyo_01_Bicycle_Shop | 7 | | Retro_Night_Neon_Block_B | 2 |
| Tokyo_02_Yellow_Arch_Tower | 7 | | Retro_Skyscraper_Cantilever_B | 2 |
| Tokyo_07_Tall_Olive_Tenement | 6 | | Hero_Stack_Megablock | 1 |
| Retro_Cylindrical_Silo_Cluster | 5 | | Retro_Mega_Wedge_Ramp | 1 |
| Kowloon_Hero_Walled_Block | 4 | | Retro_Podium_Command_Spire | 1 |
| | | | Hospital_Cross_Tower_Main | 1 |

- **Totals:** 125 buildings from 23 pieces. The 8 Tokyo shop pieces make 88 of the 125 (70 %), and the slum (x < 306) is built almost only from them, mostly at 200 %. One piece, the Ramen Shop, is 23 copies, about one in four slum buildings. Band 4 (x 388 to 515) uses 12 pieces for 32 buildings.
- **Kit skins on map prims:** deck road `Straight16` x 66, deck `Pier` x 32, gateway skywalk `Conduit` x 15.
- **Undercity dressing pieces (413):**
  - 44 shop mouths, each with an awning, a counter and a glow.
  - 105 puddles.
  - 42 State notices on stalls.
  - 95 signs: blade 17, grille 17, round 31, box 9, arrow 11, blade stack 10.
  - Roof clutter: 6 shacks, 10 water tanks, 9 antennas and 2 dishes.
  - 2 laundry lines.
- **HlDressing items:** 4,507 trim (plus 245 State trim), 1,132 AC units, 1,030 shutters, 719 pipes, 636 graffiti, 174 cables, 170 crates, 74 blade signs, 66 vertical signs, 37 fascia signs.
- **Street props:** 38 bollards, 11 stencil plates, 10 news boxes, 8 vending machines, 6 masts, 6 barrels, 5 kiosks, 3 wrecks.
- **Roofs and decals:** 19 roofs with props; 48,420 ground decals.

## State presence and surveillance cameras

- **Surveillance cameras: 8, all vault cameras** (GDD-D166), 2 on each of the 4 vaults. There is no free-standing CCTV or camera prop anywhere else in the dressing code or the map.

  | Vault | Band | Door (x, y, z) | Cameras (x, y, z) |
  | --- | --- | --- | --- |
  | 0 | 5, podium | 639, 21, 353 | (650, 30, 344), (639, 31, 339) |
  | 1 | 2 | 303, 1, 329 | (322, 11, 329), (303, 10, 350) |
  | 2 | 3, annex | 388, 1, 229 | (388, 10, 242), (388, 11, 251) |
  | 3 | 4 | 515, 1, 258 | (512, 10, 271), (515, 13, 244) |

- **State boards:** 69 paste-ups, 28 field boards, 4 pole boards, 3 rooftop boards and 1 plaza screen. Commerce boards: 4 (3 pole, 1 rooftop).
- **Other State dressing:** 245 HlDressing trim items (stripes, stencils, banners, plates), 42 State notices on slum stalls, and 11 stencil plates.
- **State buildings:** the State annex at vault 2 (D7) is a box with a printed office facade. Its windows are pink and cyan, the crew's colours (style guide: pink and cyan belong to the crew). The podium (band 5, x 515 to 768, 20 m up) is a flat cream slab with a few separate buildings (hospital, metro, Uplink, C2 and D7b). No kit piece is a State building. Retro_Podium_Command_Spire (1, at x 388) is the nearest in form.

## Draw calls and triangles per tour station

The Unity profiler counters (`ProfilerRecorder` "Draw Calls Count" and the rest) read 0 in batchmode, so nothing below is a GPU profile. The table gives two measures from run 2, which uses the same stations and chase camera as A:

- **Frustum:** active renderers whose bounds the camera sees (near LOD only), their submesh draws for one pass, and their triangles. This is a pre-batching, single-pass count. Region meshes are large, so their whole triangle count is included even when only part of the region is on screen.
- **UnityStats:** `UnityEditor.UnityStats` after the capture frame: all passes (shadows, depth and normals, SSAO, ink, post). It probably also includes that frame's own 640 x 480 game-camera render, so treat it as an upper bound. The first row's figures are from a frame before the counters warmed up.
- **Not measured:** GPU ms. Run the profiler on kr0's PC for real frame times.

| Station | Mech at (x,y,z), yaw | Renderers in frustum (shadow casters) | Draws, one pass | Triangles in frustum | Kit tris (LOD) | UnityStats draws / SetPass / tris |
| --- | --- | --- | --- | --- | --- | --- |
| 01-insertion-street | 14.0,1.0,418.0, 90 | 84 (76) | 85 | 196,811 | 14,305 (14,305) | 28 / 1 / 1,006 |
| 02-low-slum-street | 30.0,1.0,97.0, 90 | 86 (79) | 86 | 200,731 | 17,163 (17,163) | 342 / 53 / 650,668 |
| 03-narrow-lane | 47.0,1.0,165.0, 0 | 56 (47) | 56 | 208,877 | 13,702 (13,702) | 366 / 49 / 706,914 |
| 04-market-cut | 112.0,1.0,236.0, -26 | 53 (48) | 65 | 180,055 | 6,250 (6,250) | 376 / 53 / 930,606 |
| 05-market-square | 140.0,1.0,205.0, 90 | 55 (49) | 55 | 178,941 | 4,414 (4,414) | 401 / 50 / 738,465 |
| 06-slum-plaza | 64.0,1.0,330.0, 0 | 84 (77) | 84 | 187,466 | 5,466 (5,466) | 292 / 48 / 620,761 |
| 07-tenement-gateway | 221.0,1.0,311.0, 0 | 63 (54) | 63 | 202,237 | 25,030 (25,030) | 351 / 45 / 690,421 |
| 08-roof-route-1-roof | 243.0,31.0,394.0, 90 | 232 (181) | 315 | 245,007 | 30,553 (26,627) | 435 / 60 / 819,232 |
| 09-roof-route-1-street | 236.0,1.0,418.0, 200 | 94 (78) | 115 | 224,849 | 30,680 (30,680) | 1005 / 60 / 805,344 |
| 10-roof-route-2-roof | 65.0,25.0,263.0, 180 | 220 (186) | 240 | 276,514 | 37,195 (37,195) | 523 / 59 / 779,656 |
| 11-roof-route-2-street | 98.0,1.0,262.0, 250 | 88 (81) | 108 | 198,971 | 20,572 (20,572) | 730 / 59 / 832,698 |
| 12-roof-route-3-roof | 293.0,25.0,259.0, 270 | 267 (195) | 292 | 274,935 | 61,847 (58,143) | 470 / 47 / 712,443 |
| 13-roof-route-3-street | 270.0,1.0,311.0, 180 | 61 (51) | 84 | 199,725 | 21,388 (21,388) | 910 / 66 / 931,811 |
| 14-walled-gate-street | 210.0,1.0,258.0, 90 | 55 (47) | 60 | 183,588 | 9,969 (9,969) | 466 / 54 / 734,412 |
| 15-walled-court | 244.0,1.0,250.0, 0 | 85 (54) | 100 | 227,159 | 22,856 (22,856) | 335 / 48 / 725,801 |
| 16-west-ramp | 313.0,1.0,336.0, 0 | 128 (90) | 186 | 210,912 | 15,915 (15,915) | 521 / 53 / 952,364 |
| 17-overpass-deck | 337.0,15.0,440.0, 180 | 125 (98) | 170 | 211,548 | 18,248 (18,248) | 683 / 57 / 768,952 |
| 18-under-the-deck | 350.0,7.0,250.0, 0 | 74 (62) | 81 | 182,256 | 6,528 (6,528) | 582 / 59 / 692,603 |
| 19-megablock-row-street | 450.0,1.0,180.0, 0 | 60 (49) | 74 | 183,542 | 9,384 (9,384) | 467 / 54 / 773,790 |
| 20-freight-yard | 420.0,1.0,100.0, 180 | 59 (54) | 69 | 184,077 | 6,780 (6,780) | 453 / 56 / 762,618 |
| 21-car-park | 450.0,1.0,155.0, 270 | 79 (70) | 90 | 179,263 | 4,383 (4,383) | 369 / 47 / 655,389 |
| 22-state-annex-vault | 420.0,1.0,228.0, 270 | 66 (52) | 91 | 177,888 | 3,108 (3,108) | 451 / 53 / 714,750 |
| 23-podium-approach | 478.0,7.0,300.0, 90 | 60 (52) | 72 | 178,431 | 5,221 (5,221) | 534 / 55 / 768,187 |
| 24-uplink-terminal | 620.0,21.0,262.0, 90 | 43 (42) | 46 | 91,422 | 0 (0) | 417 / 47 / 640,563 |
| 25-hospital | 600.0,21.0,150.0, 90 | 107 (81) | 204 | 122,984 | 1,362 (1,362) | 276 / 41 / 413,365 |
| 26-metro | 640.0,21.0,70.0, 120 | 75 (72) | 139 | 97,663 | 0 (0) | 668 / 44 / 490,777 |
| 27-edge-west | 10.0,1.0,311.0, 270 | 44 (38) | 44 | 177,826 | 4,204 (4,204) | 510 / 48 / 394,623 |
| 28-edge-north | 200.0,1.0,500.0, 0 | 35 (33) | 35 | 162,578 | 1,642 (1,642) | 278 / 50 / 684,754 |
| 29-edge-east | 740.0,42.0,300.0, 90 | 51 (42) | 121 | 110,074 | 0 (0) | 281 / 47 / 714,731 |
| 30-edge-south | 194.0,1.0,8.0, 180 | 45 (37) | 45 | 178,159 | 4,217 (4,217) | 721 / 49 / 493,613 |
High shots (C, free camera): kit triangles in frustum about 311,000 to 339,000 near, or about 132,000 with the far LOD, and 124 to 127 region groups in view.

## The far skyline

- **Ring of towers:** one merged mesh, `kit skyline`, of 29 pack_02 pieces (`uc-kit-bg-BG_01` to `BG_08` and `Mega_01`/`02`, ASSET-102). It has 22,616 triangles over 1,218 x 77 x 1,172 m, is sunk 12 m (`HlDressing.SkylineSink`), and has no shadow and no collider. It is drawn with the kit only when `ucbldg` is on.
- **Ground past the map:** a flat grey plane outside the 768 x 512 grid. It shows in C1 to C4 and D2 and goes when the kit is off (E-C1).
- **Sky:** `HlLook`'s drawn sky: a band of flat skyline cut-outs above a pale horizon strip, plus ink-outlined clouds. The pack_02 towers stand alone on the plane in front of it. There is no near-field city (other districts, highways, megastructures) between the map edge and the cut-out band.

## What the captures show (tech-artist notes, for the critique)

These are facts from the frames, not proposals:

- **Light and colour:** start-of-raid day. The street is flat mauve asphalt under a cream key light with soft shadows. Cyan and pink glow sits on shop windows. Fog only shows past 160 m. Night (B) adds rain and a darker tint but stays bright: nothing in the frames is dark enough for the neon to carry the scene.
- **Slum (bands 1 and 2):** separate 200 % shop boxes on kerb plinths, set on a grid of 20 m streets and wide crossings (02, 06, 07, C1, D8). There are no stacked or bridged shacks and no overhead cable mesh over the streets. The Market Cut (04) and the slum plaza (06) frame mostly empty asphalt from the chase camera.
- **Connections:** the gateway skywalks (D5) and the deck piers (D4) meet their supports. The two hanging skybridge ends, the roof neon and the decals listed under Floating do not.
- **Band 4 and the podium:** the megablock row (19 to 22) reads as tall blocks and container yards. The podium (23 to 26, C2, D7b) is a wide cream slab with small free-standing buildings. The State's architecture is the annex box and the podium, with 8 vault cameras in all.
- **Distance:** past each map edge the grey plane holds a few lone towers, under the floating cut-out band (27 to 30, C1 to C4).

## What I could not capture or measure

- **GPU frame times:** the profiler counters read 0 in batchmode. Run the Profiler on kr0's PC.
- **Draw calls:** the measures above are approximate (frustum count, and UnityStats as an upper bound).
- **Three floating-check hits not confirmed by eye:** the skybridge ends at (445, 16, 132), (83, 16, 180) and (113, 16, 97), and the pole board at (138, 27, 432). Close-ups of all four did not frame them clearly, so those frames were dropped. They stay listed from the data only.
- **D8's dark panels:** not identified (see Floating).
- **Volume overrides:** `InkVolume`'s overrides (bloom, LUT, haze values) are built at runtime and were not read.
- **Vault cameras in D7:** the annex vault's two cameras are on the annex wall, at z 242 and 251. D7 frames the annex from the south-east and does not show them clearly.
