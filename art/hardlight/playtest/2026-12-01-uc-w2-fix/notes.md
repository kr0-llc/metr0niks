# Undercity wave 2 fix pass (map edge), 2026-12-01

Frames: this folder (night, seed 4242, stations e1 e1b e2 e3 e4 r8 h1 h2 h3). Compare: `../2026-12-01-uc-w2-final/`.

## Changes
1. Podium door (`UndercityEdge.cs`, `PodiumDoorSet = 0.3`, door placement): pivot `At.x - 0.3`; leaf (local z -0.2) now at x podX-0.1, 0.1 m proud of the wall on the street side; piers 1.4 m proud. r8 reads as a door (shutter leaf, red header, lamp on it), no windows through the frame.
2. West wall: `WallTop` 30 -> 18; lintel `WallTop - 14.5` (was 0.5 m proud, finding 6); `WallBands` in `Compose`: floor line every 4 m and sparse lit window blocks (hash < 0.28, colour ffb85a, glow mesh) on the city face of the front blocks. West moat row 0 dropped (`MoatPlan`, inside the wall); rows 1-2 now show above the wall.
3. N/S gantries and fences: `UndercityRing.NsMouths(south)` reads the edge's own `UndercityEdge.Mouths` list; `MoatPlan` keeps rows 0 and 1 (out to 36 m) clear for each mouth's width + 3 m each side. e2: the road runs on under the arch.
4. East moat: base -1 (was -30), H 6..14 so tops 5-13, under the rim (y 20) and above the y 0.97 floor.

## Draw calls and tris (w2-final -> fix)
e1 342->344, e1b 330->332, e2 397->398, e3 786->786, e4 360->360, r8 2027->2029, h1 4648->4652, h2 5108->5115, h3 5178->5183. Tris within 0.2% (e2 713798->713364).

## Tests
HardlightUndercityEdgeTests (door leaf on street side, at most 0.3 m proud, piers within 1.6 m), HardlightUndercityMoatTests (no west row 0; east base -1, top 3..20; `RoadRunsOnBehindEveryGantryAndFenceMouth` south and north): see hand-off for results.

## Open
East still reads as a dark drop at h2/h3 beyond the rim (blocks are dark ink, little light): kr0's call on a real canyon (floor to y -30) stands. West windows are bright yellow; tone down if kr0 wants them quieter.

Test results (run in the shared Editor, since the utest pool stayed full): EdgeTests 4/4, MoatTests 5/5 passed.
