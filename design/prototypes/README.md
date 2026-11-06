# Metr0niks prototypes

Each prototype is a build that explores or implements part of [the GDD](../gdd.md). The GDD holds the game's rules in design units and is not tied to any build. A prototype's own spec holds what is specific to it: engine and stack, scale, key bindings, camera, generated sizes, dev tools and status. When a prototype and the GDD disagree about a rule, the GDD wins and the prototype gets a fix; when a prototype needs a different rule, that is a GDD decision for kr0.

| Prototype | Spec | Where it lives | State |
| --- | --- | --- | --- |
| Hardlight | [hardlight.md](hardlight.md) | `unity/Assets/Hardlight/`, shared rules in `unity/Assets/Core/` | The main playable build of the GDD's rules |
| Voxel2 | [voxel2.md](voxel2.md) | `unity/Assets/Voxel2/` | Exploration: voxel packs, animated robots, part kit. No game rules |
| CircuitForms, FrameMech | none yet | `unity/Assets/CircuitForms/`, `unity/Assets/FrameMech/` | Pack showcase scenes by other threads; see `BOARD.md` |
| Voxel Excursion (legacy) | [../legacy/voxel-gdd.md](../legacy/voxel-gdd.md) | `unity/Assets/Legacy/` | Frozen |

New prototype: add a spec here, a row above and a row in `INDEX.md`.
