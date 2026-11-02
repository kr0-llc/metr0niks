# Unity prototype findings

2026-10-31 · for kr0 · an experiment, nothing here changes a GDD rule. Open `unity/Assets/Scenes/Prototype.unity` and press Play.

## What is in it

Prototype one's core loop, rebuilt in Unity 6.6 (URP) on one seeded slice of Overpass Sector 4 (64 × 48 × 10 m: the Underpass plaza, the elevated deck on pillars, lit blocks, container stacks, a water tower).

| Area | In the Unity build | Not ported yet |
| --- | --- | --- |
| Mech | WASD (screen-relative), mouse aim with enemy snap, dash, heat and lockout, minigun, pile-bunker with ATB and the timing ring (Perfect, Good, Miss, stagger, knockback), mortar on Q, combo x1 to x4, multi-kills | Garage, parts and stats, the other arm and shoulder weapons, call-ins |
| Enemies | Patrol bots (patrol, engage, strafe, steal pods), heavy loaders (tell, charge, plow), the bounty sniper (perches, telegraphs, hops, falls when its roof goes) | Scuttlers, Bulwark, Wrecker, Elites, Juggernaut, the Warden |
| Match | Drop-in, five waves with stagger and breathers, repair and overclock pods, scrap with magnet, extract and death | Campaign, contracts, conditions, Overtime, revive, co-op |
| City | Voxels with damage, 4x4x4 support chunks, pillars and spans, whole-box containers, collapses that creak, fall, crush and leave rubble | Slag vats, the crane, sector zones opening |

The rules are a C# port of `tests/reference-sim/sim.js` in their own assembly with no engine types (`unity/Assets/Metr0niks/Sim`), stepped at 60 Hz from one seed. Six EditMode tests pass. F9 turns on a scripted pilot for demos.

## Looks to compare

Keys 1 to 4 switch the look and Tab switches the mech style while playing. All of them are one shader and one set of numbers, so the sim never changes (GDD-D46).

| Look | Capture | Reads well | Weak spot |
| --- | --- | --- | --- |
| Voxel day | [look-voxel-day.png](../art/unity-proto/look-voxel-day.png) | Closest to prototype one's Blockout; clear damage | Plain; the mech is small against the city |
| Ink | [look-ink.png](../art/unity-proto/look-ink.png) | Strong silhouettes, characters pop against a desaturated city | The face lines get busy at this zoom |
| Neon night | [look-neon-night.png](../art/unity-proto/look-neon-night.png) | The most mood; lit windows and bloom; telegraphs read | Dark streets hide bots |
| Miniature | [look-miniature.png](../art/unity-proto/look-miniature.png) | Toy-brick gaps between voxels, saturated, charming | The tilt-shift blur is subtle with the orthographic camera |

Mech styles: Blocky (cubes), Rounded (capsules and spheres, non-voxel: [mechs-rounded.png](../art/unity-proto/mechs-rounded.png)) and Voxel-built (small chipped cubes: [mechs-voxel-built.png](../art/unity-proto/mechs-voxel-built.png)). The cutaway around the mech under the deck is in [cutaway-collapse.png](../art/unity-proto/cutaway-collapse.png).

## What we learned about the workflow

- **Claude can drive the open Editor end to end**: write C#, recompile and read errors, run the tests, enter Play mode, turn on the pilot, switch looks and capture the Game view, all from a thread. Each loop takes a few minutes.
- **The sim ports cleanly.** sim.js maps almost line for line to C#, and keeping it engine-free means it can run in tests, in a sweep runner or on a server later.
- **Look experiments are cheap.** A new look is about ten numbers. Real models (MagicaVoxel or Scenario art) would plug into the same rigs.
- **It runs at the 120 fps cap** in the Editor on this PC with the whole slice; the 216 m map and a big collapse still need the TDD's performance spike.

## Suggested next steps

1. kr0 plays it and picks one or two looks and a mech style to push further.
2. Port the next enemies (Scuttler, Bulwark) and the garage, or start co-op (M3 in the [multiplayer plan](../decisions/2026-10-31-unity-multiplayer-prototype-plan.md)).
3. Bring in real art for Tim-o in the chosen style.

## Grime Micro look (2026-11-02, board B in the game)

Look 5 "Grime Micro" (key 5, the Prototype default) and `ModelStyle.Micro` (Tab). Sim and the 1 m destructible cells are unchanged; the 0.05 m micro voxels (20 per cell) are a shader lattice in object space hashed per micro voxel (`MicroGrid.Hash`, mirrored by `MHash`), so the world mesh keeps its coarse vertex count. Rigs are greedy-meshed 0.05 m parts; breakup is pooled instanced micro cubes from a stateless hash (cap 600). Looks 1 to 4 take the `_Micro 0` path and render as before (`grime-micro-look1-no-regression.png`).

Measured in the Editor at 1920 x 1080, wave 5, seed 5, autopilot, 600 frames, vsync off (two runs each, noisy to a few percent):

| | Look 1 | Look 5 | Budget |
| --- | --- | --- | --- |
| fps | 207 / 218 | 218 / 207 | look 5 within 15 percent of look 1: pass |
| chunk rebuild median / max (ms) | 0.058 / 0.198, 0.052 / 0.168 | 0.074 / 0.275, 0.056 / 0.193 | within 10 percent: about +8 percent steady state (0.056 against 0.052 to 0.058), the first run is JIT noise |
| debris peak | 0 | 108 | at most 600: pass |
| world triangles (view at start) | same mesh as before (uv1 only when Micro) | | unchanged |

Rig triangles (Micro, per rig, cold bake in ms): mech 4484 (30), bot 1236 (3), loader 2102 (7), scuttler 560 (1.5), Bulwark 2846 (8), sniper 496 (2). All under 6k and the bake under 50 ms. The first build was 7.6k to 12.9k because per-voxel colour noise stopped greedy merging; rig noise now comes from the shader (same hash on the mesh lattice) and the baked paint has no jitter, which cut it by 40 to 78 percent. A 4-mech, 30-enemy crowd is about 100k at worst, under the 150k budget.

Fixed from the first pass: the project is linear, so Tim-o's canon palette is converted to linear when baked (it was washed out); windows were turned 90 degrees on two of four sides; Look 5 was too bright and read as day (sun 0.7, darker ground, warm window panes, 0.3 character glow so the mech reads).

Weak or open: no Scuttler pack capture (the autopilot clears the pack before it is in range; the Bulwark and bots are in `grime-micro-bulwark.png` and `grime-micro-default-wave4-bots.png`); the street reads as dark brown with blue puddles where board B has navy asphalt and sodium pools (no lamp pools yet); noise, lines and chips are 2.8 px at the scene's camera size 9.5 and fade; enemies are dark and read mostly by their red lamps; the Hud still says 1.6 m numbers; looks 2 to 4 were not re-captured, only look 1 (same view as before, by eye).
