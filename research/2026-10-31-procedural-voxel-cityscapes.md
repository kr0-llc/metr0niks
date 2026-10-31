# Procedural voxel cityscapes for Metr0niks: performant approaches and five concepts

2026-10-31 · research for kr0 · target engine Unity (see memory: Unity with multiplayer services planned) · nothing here changes a GDD rule.

## What the city has to do

The GDD says the city is destructible: voxels group into 4×4×4 chunks, a chunk breaks past 20% loss, and pillars hold what sits above (GDD Destruction and environment). The map is 216 × 48 × 8 m under a fixed 2:1 dimetric camera. So generation must produce chunked voxel data (not just meshes), fast enough to remesh a chunk after every hit.

## Recommended pipeline

1. **Generate rules, not noise first.** A seeded layout pass places districts, streets, lots and landmarks (the five zones in `design/level-design.md`). Noise only drives detail (heights, wear, rubble). This keeps `map-check`-style guarantees (75% clear 4×4 m floor per zone).
2. **Lots to building grammar.** Each lot gets a footprint and a height from its district's table, then a short shape grammar (podium, shaft, crown, awning). Same seed gives the same city on every client, which matters for multiplayer: send the seed plus destruction deltas, never the voxels.
3. **Store as chunks.** 16×16×16 storage chunks (palette-compressed, run-length for empty and solid), with the GDD's 4×4×4 support chunks as a sub-grid. Only a 216 × 48 × 8 m map: about 1.3 M voxels at 1 m, 10 M at 0.5 m. Small enough to hold fully in memory.
4. **Mesh with greedy meshing in Burst jobs.** Greedy meshing or binary greedy meshing merges coplanar faces and cuts triangles 5 to 20x versus per-face. Run it in the C# Job System with Burst, one job per dirty chunk, on worker threads, and upload to `Mesh` via `MeshData` (no managed copies). Budget: remesh one 16³ chunk well under 1 ms.
5. **Draw the static city instanced.** Static chunk meshes go through the SRP Batcher with one atlas or palette texture. Far tiers (the sealed zones, GDD zones) use a lower-resolution or merged proxy until opened.
6. **Destruction stays cheap.** A hit sets voxels to empty, marks the chunk dirty and remeshes next frame. Support checks run on the coarse 4×4×4 graph (flood fill from ground-anchored chunks), as the TDD already plans. Falling pieces become one rigid-body mesh plus debris particles, not per-voxel physics.
7. **Do not use GPU voxel raymarching for the city.** It looks great but fights the destruction and physics model and the isometric look gains little.

Unity notes: Burst and Jobs for generation and meshing, `Mesh.AllocateWritableMeshData`, NativeArrays per chunk, a deterministic `Unity.Mathematics.Random` stream per lot (seed from lot coordinates, so a lot can regenerate alone).

## Risks

- The sim's rules live in `sim.js` today; the Unity build will need a port of the support graph. Generate into the same data layout the sim uses to keep tests comparable.
- Overdraw from tall towers hiding the mech. The GDD's 16% cutaway ellipse handles it, but concept C needs it most.
- Memory at 0.5 m voxels is fine for one map; revisit before any bigger map.

## Five concepts

Sketches are isometric 2:1 SVGs drawn by `art/city-concepts/generate.py` (seeded, rerunnable); PNG previews sit beside them. Each shows about a fifth of the map's footprint.

| # | Concept | Generator idea | Strength | Weak spot |
| --- | --- | --- | --- | --- |
| A | [Overpass Canyon](../art/city-concepts/01-overpass-canyon.svg) | Lot grid, one deck spline, pillars every 12 m | It is the current map; collapse hook built in | Least new |
| B | [Hillside Terraces](../art/city-concepts/02-hillside-terraces.svg) | Noise heightfield in 1 m terraces, houses by slope | Cheapest to mesh, natural verticality | Nothing to fall onto you |
| C | [Glass Grid](../art/city-concepts/03-glass-grid.svg) | Block grid, height falls off from centre, neon crowns | Strongest silhouette | Towers hide the mech |
| D | [Ring Ruins](../art/city-concepts/04-ring-ruins.svg) | Radial rings: clear, rubble, mid-rise, towers | Best finale and camera read | One-arena shape |
| E | [Canal Districts](../art/city-concepts/05-canal-districts.svg) | Voronoi islands, canal graph, bridges | Chokepoints with no walls | New water and wading rules |

**Suggestion (kr0 decides):** keep A as the base for zones 1 to 3, use C's grid for the Glass Quarter, and use D for the Terminus Yard. B and E stay as ideas for later maps; if kr0 wants any of them in the game they go in `design/proposals.md`.

These are concept sketches only. They are not a decision, and the five-district map in the GDD is unchanged.
