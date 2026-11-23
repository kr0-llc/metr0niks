# Authored maps: shared format and loader (architect, 2026-11-23)

kr0, 2026-11-23: "for maps. we don't need to support multiple different maps or generating them we need a few solid well designed maps that use the kr0 kit and the new foundry kits." Undercity pass C is the first map built this way, as one hand-authored map. The Foundry thread authors its map in the same format. Voxels stay the only truth for collision, sight, nav, breaking and hashes; the kit is the view (TDD-D52). A map is data, so the seed never moves the layout.

**The file.** There is one file per map: `unity/Assets/Hardlight/Resources/Maps/<map>.json`.
- **Header:** `"format": 1` and `"map": "undercity"`.
- **Units:** integers only, in metres. x runs along the map, z across, and y up from the street top (grid row 1 + y). A value that needs a fraction is an integer in millimetres, and its field name ends in `Mm`.
- **Comments:** keys that start with `_` are comments.
- **Example:** `Resources/Maps/example.json`.

| Key | Contents |
| --- | --- |
| `bounds` | `L, D, H`: the grid is L x (H + 1) x D at 1 voxel a metre |
| `bands` | 4 rising x values where bands 2, 3, 4 and 5 start (band 1 is `x < bands[0]`) |
| `insert` | `x, y, z`: pilot 1's drop; pilot 2 lands beside |
| `lots` | Whole kit buildings: `shape` (`"kit/pack/piece"`), `x, z` (the min corner of the placed footprint), `rot` 0 to 3 (Unity yaw 90·rot about the footprint centre), optional `y` (ground), optional `scalePct` (100, 150 or 200; default 100; added 2026-11-23, not a format bump): the piece stamped at that scale, footprint and run heights rounded to whole metres, each scaled column reading the source column under its centre (`KitStamp`, integers only); the view scales the mesh the same |
| `streets` | Rects `kind` (street, lane, plaza, yard, alley), `x, z, w, d`: ground the validator keeps clear |
| `decks` | The overpass, station and canopies as today's `Deck`: `kind, alongX, a0, w, l0, l1, top, floor, pairs[]`, optional `skin` (a kit key the view lays over each span, e.g. pack_03) |
| `ramps` | `x, z, w, l, y0, y1, dir` (0 +x, 1 −x, 2 +z, 3 −z), optional `ink` |
| `landmarks` | `kind` (hospital, metro, terminal, extract, podium, monument ...) with a box `x, y, z, w, d, h` or a point; `r` for the extraction zone. Undercity kinds: `spine`, `stair`, `terminal` (z read by Build), and `roofstep` (a roof route's step: its roof's footprint `x, z, w, d`, its standing height `y`, the route number in `r`, in climbing order; the map test checks each rise within one jet and each gap 6 m or less) |
| `vaults` | Door `x, y, z`, `dir` (the face), `band`, `cams[]` (2 points) |
| `relays` | `x, y, z`, optional `id` (a unique label): GDD-D197, the map's N relays, every one needed to open the Uplink at every alert. Build places exactly these (`RelaySites.PlaceAuthored`: kind from the cell, a Roof when one jet from a walkable cell reaches it; no tiers or fallback chains) and `RelaySites.AuthoredViolations` checks reach, the clear disc, the edges and unique spots in the map test. An older `alert` key is read and ignored. Without a list the generated D167/D180 placement stays (the fallback) |
| `pockets` | `x, y, z, r, band`, optional `waves[]` (empty means every wave of its band) |
| `prims` | Voxel-only pieces that are not kit pieces: `kind` box or ramp, `ink` (a name from `Gen/Ink.cs`), `x, y, z, w, h, d, dir` |

**Kit shapes, whatever the kit.** `IKitShapes.TryGet("kit/pack/piece", out KitShape)`.
- **The record:** a `KitShape` holds `W, D, H, Front`, `Runs[lz * W + lx]` as (y0, y1, ink) byte triples, and `Hash`.
- **Providers:** the Undercity's bake output `Gen/Kit/UcKitShapes.g.cs` is one provider (`uc/...`), and the Foundry's bake is another (`foundry/...`). `KitShapeSet` joins them.
- **One bake for both kits:** `shape_bake.py` from pass C. Pass C's `UcKitShape` record becomes this `KitShape`.

**The loader (`Gen/Maps/AuthoredMap.cs`, engine-free; the Gen asmdef has `noEngineReferences`).**
- `MapSpec AuthoredMap.Parse(string json)`: built. A strict reader that refuses unknown formats, unknown keys, fractions and duplicate keys, and names the path of each error.
- `RaidLevel AuthoredMap.Build(MapSpec spec, IKitShapes shapes, int seed)`: a stub for the pass C implementer. It builds:
  - the voxel grid: the floor, then lots stamped from `Runs` under `rot`, then decks, ramps and prims;
  - `RaidLevel.Decks` and `Spans`, which `Sim/District` carves into chunks unchanged;
  - the marks: Insert, Extract, Uplink, Vault, Camera, Relay and Pocket;
  - the band edges, plus `RaidLevel.Placements` (shape, x, z, rot, y) for the view.

  The seed picks only among authored options: which relays an alert tier uses, which pocket a wave takes.
- **Text source:** `AuthoredMap.Source`, a name-to-JSON function. The Runtime sets it at boot to `Resources.Load<TextAsset>("Maps/" + name).text`; EditMode tests set it to a file reader.
- **Where a raid picks its map:** in `Sim/District`'s constructor, where the profile chooses the generator today. The Undercity profile calls `AuthoredMap.Build(AuthoredMap.Load("undercity"), kits, seed)` when `AuthoredMap.Has("undercity")`, else `RaidGen.Generate` (kept until the map lands, then retired). The Foundry does the same with `"foundry"` once its map exists. Later, `OpSpec` or the mission config names the map instead of the profile.
- **Co-op:** both peers load the same file because the build id already gates the connection. `MapSpec.SourceHash` is there for a later Hello check.

**The view contract.**
- **Placement:** for each lot, the view places mesh `<kit>-bldg-<piece>` (`KitShape.MeshName`, an `HlMeshRefs` entry) at the footprint centre with yaw 90·rot and scale 1. The bake pivots each mesh at its footprint centre on the ground.
- **Destruction:** as in pass C. The mesh triangles ride their sim chunk, and on a chunk's first damage that piece swaps to voxels.
- **Deck skins:** decks with a `skin` get kit spans that ride their span chunks.
- **Name change:** this replaces pass C's `uc-kit-bldg-<Key>`. The Undercity becomes `uc-bldg-<piece>`.

**Validation (`Tests/HardlightAuthoredMapTests.cs`, one case per map file).**
- **Parsing and shapes:**
  - it parses, and `map` matches the file name;
  - every `shape` resolves, and each shape's runs match its `Hash`.
- **Fit and clearance:**
  - every lot, deck, ramp and prim lies inside the bounds, with nothing over H;
  - lots do not overlap;
  - every `streets` rect is at least 20 m wide for street and lane kinds, and has 12 m clear headroom (the gate and deck underside rules as today).
- **Walkability:**
  - there is no gap of 1 to 11 m between buildings;
  - the walk from insertion to the terminal passes, and two abreast holds on 75% or more of it.
- **Landmarks, vaults, relays and pockets:**
  - there is exactly one terminal and one extract. The extract's clear disc is r + 8, and the uplink checks are green;
  - there are 4 vaults (bands 2, 3, 4 and the Uplink), each camera 12 to 24 m from its door, 8 to 12 m up, with a clear line;
  - relays obey GDD-D180 for every tier;
  - every band 1 to 5 has a pocket with landing cells.
- **Limits:**
  - `bands` rise, and wave 1's pocket is in sight of the insertion;
  - chunk count is under 60,000 (`ushort`), and the build is within 3000 ms.
- **Determinism:** `Build` with the same file and seed gives the same grid hash, and two seeds give the same grid.

**Versioning.** Bump `format` on any breaking change: a renamed or removed key, or a changed meaning or unit. Adding an optional key is not a bump, but the reader must learn it in the same commit, because unknown keys are errors. The reader takes only `MapSpec.Format` and refuses every other version by name. A map change moves the world, so it needs a protocol bump and a golden re-record, as any Gen change does today.

**Owners.**
- **Already written (architect):** `MapSpec.cs`, `AuthoredMap.cs` and `example.json`, as new files.
- **Pass C implementer:** `Build`, the District hook and the validation test.
- **Tech-artist:** the `<kit>-bldg-<piece>` export and the provider generation.
- **Foundry thread:** its own provider and its own `foundry.json`.

## Shared with the Foundry (2026-11-23, its plan design/plans/2026-11-23-foundry-authored-map.md)

1. **`ext` block (optional, generic).** `"ext": { "<name>": [ {...}, ... ] }`. Each item holds integers, strings or integer arrays only (keys starting with `_` are comments). Parse keeps them in `MapSpec.Ext` (names in ordinal order, items in file order, as `MapExt` with `Ints`, `Strs`, `Arrays`). The map's own loader gives them meaning and validates them: Foundry `rail`, `trenches`, `docks`, `zones`, `convoy` (route and stops), `hazards`; the Undercity may add its own.
2. **Integer-only, fixed order, for lockstep.** Every transform and value is an integer (metres, or `*Mm` millimetres); rot is 0 to 3. Lists are read in file order and every dictionary is ordinal-sorted, so the same file builds the same level on every peer. Build must never iterate a hash set or an unordered dictionary.
3. **One map hash in the co-op handshake.** `AuthoredMap.HashAll(names)` hashes every map file a build ships (name, then the file's FNV-1a, in ordinal name order). The co-op Hello carries it next to the protocol and refuses a peer whose hash differs. The first push that wires it into `Net/` (Hello field plus a protocol bump) also adds the map-name list (`Resources/Maps/*.json`, kept in one place).
