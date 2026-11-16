# Legacy

The voxel game and the old labs, kept in case we want them again (kr0, 2026-11-03: "keep the legacy with readme just in case"). Hardlight Raid is the current prototype; nothing in here ships in a Hardlight build and nothing in here is compiled by default.

| Folder | What it was | Scene |
| --- | --- | --- |
| `Metr0niks/` | The voxel Grime Micro prototype (sim, four looks, Scuttler packs, the Bulwark) | `Scenes/Prototype.unity` |
| `ArtBoards/` | Voxel art boards at a 10 m mech | `Scenes/ArtBoards.unity` |
| `NetPoc/` | Two-player Relay and LAN proof of concept (Hardlight's `Net/` grew from it) | `Scenes/NetPoc.unity` |
| `CityLab/`, `RaidLab/` | City and raid district generators; Hardlight carries its own copy in `Assets/Hardlight/Gen` | `Scenes/RaidLab.unity` |
| `InkPoc/` | The ink proof of concept; Hardlight carries its own copy in `Assets/Hardlight/Ink` | `Scenes/InkPoc.unity` |
| `Proof/`, `_Archive/` | Older experiments and trimmed files | none |

## Running it

Everything here is gated by the `METR0NIKS_LEGACY` scripting define (set on each assembly's `defineConstraints`), so the Editor skips it unless the define is on.

- Tests: `npm run test:legacy` at the repo root runs the reference-sim checks and, through `tools/legacy.mjs test`, the legacy EditMode suites in the open Editor with the define set.
- Playing a scene: `node tools/legacy.mjs on` adds the define (the Editor recompiles), open the scene from the table, then `node tools/legacy.mjs off` when done so Hardlight builds stay small.
- Hardlight assemblies never reference anything in here; `npm test` fails if they do (`tests/legacy/legacy-check.mjs`).

## Labs

The five old labs outside this folder (`MetroLab`, `Voxel2`, `FrameMech`, `ProtofactorMech`, `CircuitForms`) are gated the same way by `METR0NIKS_LABS` (TDD-D34, kr0, 2026-11-16). `node tools/legacy.mjs labs on` (or `npm run labs -- on`) adds the define and recompiles; `labs off` removes it; `labs status` shows it. With it off, their scenes lose their scripts (expected). `tests/legacy/labs-check.mjs` keeps every lab asmdef gated and every lab script under one.

If a legacy scene stops compiling after a Core change, it is not worth fixing unless someone needs it: note it in `BOARD.md` and move on.
