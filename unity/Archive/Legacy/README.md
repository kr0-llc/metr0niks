# Legacy

**Archived 2026-12-02 to `unity/Archive/Legacy` (outside Assets, so Unity does not import it; kept in git, GUIDs intact).** The define switches and the legacy define script are gone. To bring a folder back: `git mv unity/Archive/<Folder> unity/Assets/<Folder>` and the same for `<Folder>.meta`.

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


- Hardlight assemblies never reference anything in here; `npm test` fails if they do (`tests/legacy/legacy-check.mjs`).

## Labs


If a legacy scene stops compiling after a Core change, it is not worth fixing unless someone needs it: note it in `BOARD.md` and move on.
