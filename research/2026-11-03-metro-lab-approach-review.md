# Metro Lab: is this the right approach for a sprawling procedural metropolis?

Nov 3, 2026 · for kr0 · an architecture read of `unity/Assets/MetroLab/` (about 5,500 lines plus 2,000 of tests), not a crew review.

## How it works today

1. **Macro plan** (`MetroPlan.Generate`): the whole city on 8 m cells, no voxels. Fixed order: areas (avenue, plaza, interchange), highways, rail, campuses, a grid of arterials and locals, zones per 128 m tile, lots, building types, props, nav. Seeded; each system draws from its own Rng.
2. **Voxels on demand** (`MetroChunks`): any 64 m chunk is cut from the plan into 2 m voxels, greedy-meshed off the main thread and streamed within 320 m of the camera. Far chunks are a box skyline.
3. **Look**: Metro Lab's own ink shaders plus a screen-space outline, haze and paper pass.
4. **Tests**: 530 EditMode tests, golden plan hashes, one test per planning rule.

## What is right (keep)

- A deterministic plan kept separate from the geometry. This is the correct shape for a procedural megacity, and it is why Manhattan plans in 140 ms and runs at 250 to 350 fps with flat memory.
- Streaming with budgets and a far skyline.
- A rule document (`design/city-planning.md`) whose checks become tests.
- Voxels where the game needs destruction.

## What limits it

1. **A global axis-aligned grid.** Arterials are straight lines across the whole city with uniform spacing (`MetroPlan.Lines`); locals cut every strip the same way; lots are extruded rectangles. Every district gets the same street grammar, so the city reads clean and repetitive however the sliders are tuned. The concepts show angled districts, curved viaducts, irregular slums.
2. **Zones painted onto the grid, not districts first.** `MetroZones` scores each 128 m tile on its own, which gives a checkerboard rather than coherent districts with their own shape, grid angle and block size. Networks are also fitted after the grid, which is why reviews keep finding dangling ends and districts that do not read.
3. **Voxels carry the look.** 2 m voxels give stepped facades and no real silhouettes, so trim, signs and pipes (the thing that stops repetition) cannot come from voxels. They need a prop and decal layer (instanced meshes and decals from the canon trim kit) or mesh facades from a per-type shape grammar.
4. **Detail is spent evenly over 6 km** while a raid happens in a few hundred metres. The backdrop can be impostors and layered skyline cards (as in the concepts); full detail and destruction belong on the raid route.
5. **Legacy compatibility is a tax.** 21 `Legacy` or `Mech != 0` branches in Gen keep the old 1536 m city byte-identical. Freeze it as a golden and drop the dual paths.
6. **No points-of-interest pass yet.** Garages, uplink masts and the black market exist as concepts, not as plan rules.

## Recommendation

Keep the plan-then-chunks architecture. Change what the plan is made of, in this order:

1. **Districts first**: grow regions from seeds (Voronoi or flood with a distance field), each with a street grammar (grid angle, block size, alley style, height band, palette).
2. **Networks as a graph before streets**: highways, El and metro with guaranteed ends (portals, checkpoints, depots); arterials follow and bend per district; blocks come last.
3. **Hybrid geometry**: voxel massing for buildings (keeps destruction and the chunky ink look) plus an instanced prop and decal layer from the trim kit; shape-grammar facades per building type where silhouettes matter (hospital, HQ, base, megablock). Voxel detail only near the fight.
4. **A POI pass** that places the Chop Shop, Uplink Crowns and the Night Bazaar by rule.
5. **Retire Legacy** as a golden file.

Before resuming the paused readability slice: an architect options paper on the four points above, then one spike that builds one Default district the new way beside the current one and captures it against the concepts. If it wins, the readability slice becomes that migration rather than more rule patches on the grid. Cost: one architect pass plus one Sonnet implementer spike.
