# Metr0niks prototypes

Each prototype is a build that explores or implements part of [the GDD](../gdd.md). The GDD holds the game's rules in design units and [the TDD](../tdd.md) the engineering rules every build follows; neither is tied to a build. A prototype has two docs: a **spec** (`<name>.md`) with what is specific to it: engine and stack, scale, key bindings, camera, generated sizes, dev tools and status; and a **TDD** (`<name>-tdd.md`) with its technical design: assemblies, rules core usage, netcode, saves, rendering, tests and performance. When a prototype and the GDD disagree about a rule, the GDD wins and the prototype gets a fix; when a prototype needs a different rule, that is a GDD decision for kr0.

| Prototype | Spec and TDD | Where it lives | State |
| --- | --- | --- | --- |
| Hardlight | [hardlight.md](hardlight.md), [hardlight-tdd.md](hardlight-tdd.md) | `unity/Assets/Hardlight/`, shared rules in `unity/Assets/Core/` | **The game** (since 2026-11-15). The GDD describes it as it plays |
| Voxel2 | [voxel2.md](voxel2.md), [voxel2-tdd.md](voxel2-tdd.md) | `unity/Assets/Voxel2/` | Exploration: voxel packs, animated robots, part kit. No game rules |
| Metro Lab | [metrolab.md](metrolab.md), [metrolab-tdd.md](metrolab-tdd.md) | `unity/Assets/MetroLab/` | Lab: level design at Hardlight scale, procedural maps, showcase of buildings and objects. No game rules |
| SailOut | [sailout.md](sailout.md), [sailout-tdd.md](sailout-tdd.md) | `unity/Assets/SailOut/` | Prototype (2026-11-29): Neon City look with Flat Kit toon shading and a drivable FRAME mech; packs out of git |
| CircuitForms, FrameMech | none yet | `unity/Assets/CircuitForms/`, `unity/Assets/FrameMech/` | Pack showcase scenes by other threads; see `BOARD.md` |
| Voxel Excursion (legacy) | [../legacy/voxel-gdd.md](../legacy/voxel-gdd.md), [../legacy/voxel-tdd.md](../legacy/voxel-tdd.md) | `unity/Assets/Legacy/` | Frozen |

The five old labs (Voxel2, Metro Lab, CircuitForms, FrameMech, ProtofactorMech) compile only with the `METR0NIKS_LABS` define (TDD-D34, kr0, 2026-11-16): `node tools/legacy.mjs labs on` (or `npm run labs -- on`) to work in one, `labs off` after. Hardlight and Core never reference them.

New prototype: add a spec and a TDD here, a row above and rows in `INDEX.md`.
