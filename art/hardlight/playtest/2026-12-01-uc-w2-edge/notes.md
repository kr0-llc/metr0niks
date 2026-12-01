# Wave 2 edge (E1, E2, E4, E5), task `edge`, GLB pass

Files: `unity/Assets/Hardlight/Runtime/Dressing/Undercity/UndercityEdge.cs` (new), one call line in `Runtime/Feel/HlFeel.cs`, 20 GLBs in `unity/Assets/Hardlight/Art/Meshes/UndercityEdge/` (ASSET-114 lod0 and lod1) registered by Rebuild Mesh Refs (`HlMeshRefs.asset` diff: 60 added lines, nothing removed), test `HardlightUndercityEdgeTests` 4/4.

Composition (all from the map's street rects, `UndercityEdge.Plan`):
- West: back slab and front blocks (plain masses) with an alcove at each of the 4 mouths; per mouth 2 `shutter_jamb` + 4 `shutter_bay` (flush with the wall face at x -1.6). Insertion mouth (z 418): the 2 right-hand bays lifted 3.2 m and rolled 5 / -3 degrees, over a `rubble` plug behind them.
- North and south: 6 `gantry_24` (20 m street + 4; `gantry_32` is picked above 20 m), booth and boom barrier built into the module, front ends on the edge line; 5 alleys closed by 4 `fence` modules each (20).
- East: 63 `parapet` modules (stretched 0.26 percent to meet the posts) + 2 `parapet_corner` (NE as is, SE z-mirrored), the rim face a plain mass down to y -30 with a red strip.
- Podium wall: 3 `podium_door` (20 m, front 0.2 m proud of x 515) at the z 195, 301, 408 streets.
- Roles by the State recipe: mass concrete grey, trim State red, glass gunmetal, glow sodium (`KitMeshes.GlowVertex`); the Foundry kit's lit and glow material settings and the F trim atlas.
- Draws per station (w1-final -> now): e1 330 -> 342, e1b 318 -> 329, e2 402 -> 397, e3 782 -> 786, e4 352 -> 360, e5 347 -> 354, e6 360 -> 364 (noise from camera culling; edge adds 13 draws, up to about 30k tris all told; tris e1 572k -> 583k, e3 334k -> 364k, e4 832k -> 852k).
- e3: parapet now reads as a rail with corner posts; it is 2.85 m against 8 m mechs, so it is a quiet line, not a wall.
- r6: the z 301 door is not in r6's view (camera 480,1,262 looking +x sees the wall at z 262; door z 301 is 39 m to the side, z 195 is 67 m). No existing station shows a door. A station at (480,1,301) yaw 90 would (harness file, not mine).
- Deck viaduct is still the ring highways in UndercitySkyline.cs. Kerbside dressing on the west 16 m strip skipped (inside the rect).
