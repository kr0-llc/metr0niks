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
