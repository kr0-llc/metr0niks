# Foundry megahall: interiors feasibility (architect, read-only study, 2026-11-24)

**Verdict:** a roofed hall is buildable with what the map format has today. One megahall with open roof bays is feasible at 40 m clear height with about three small sim changes; a 24 m hall costs more camera work; making most of the map interior is not advisable. Nothing was run or measured. Paths are under `unity/Assets/Hardlight/`.

## World
- Dense voxel grid, 1 voxel a metre, meshed in 16 x 16 columns (`Gen/VoxelGrid.cs:6-12`); the Foundry grid is 600 x 480 x 96 (`Gen/Maps/FoundryMapLevel.cs:16`).
- Roofs over walkable space already work: `Nav` keeps several nodes per column (`Sim/Nav.cs:11-12`, `:90-99`); `FloorAt` finds the floor under a height (`Sim/RaidWorld.cs:20-33`).
- The Foundry accepts `box` prims only (`FoundryMapLevel.cs:58-62`); an `Air` ink clears cells (`:121`). A hollow hall is authorable today: wall, roof and column boxes, or a solid box plus `Air` boxes.
- No `decks` in the file; mezzanines are plain boxes. Relay "Under" means a cover 8 to 24 m over the feet (`Gen/RelaySites.cs:28`, `:55-58`).

## Camera
- `Runtime/ChaseCamera.cs`: distance 19, pivot 7.5, pitch -35 to 55; lens up to 23 m over the feet, 32 m in FarChase and TopDown.
- Under-deck mode triggers when anything solid sits 10.5 to 22.5 m over the feet (`:284`) and clamps pitch. A jet arc peaks about 15.5 m (`Sim/HlTune.cs:192`), so a 24 to 37 m hall flips the mode on every jump. **40 m clear needs no camera change.**
- See-through cone: `_HlFade` (`Shaders/HlInk.hlsl:7`, `Runtime/Feel/HlLook.cs:601-631`). Roof cutaway exists for one rect: `_HlRoofCut` (`HlInk.hlsl:11-12`, `:36-41`), driven by `Runtime/Dressing/Kit/ConvoyLevelDressing.cs:55-87`. Generalise it.

## Things that assume open sky
| Thing | Indoors | Cheapest fix |
| --- | --- | --- |
| Wave spawns, redeploys, Elite, bosses | Break: they start 27 to 45 m up (`Sim/Raid.cs:963-980`, `Sim/RaidEnemies.cs:70`, `Sim/RaidWarden.cs:95`) and land on the roof | Cap the start height under the ceiling, or open roof bays over spawn nodes |
| Boss landing by the terminal | Fine: the terminal stays outside | none |
| Supply and vault pods | Sim fine (`Sim/RaidPods.cs:76`); the view's descent is unverified | Roof bay over pads |
| Netsight cursor | Breaks under 40 m (probes from 40 m, `ChaseCamera.cs:59-60`) | 40 m clear, roof cut in the overview |
| Drones | Fine: fly 8 m up, duck under ceilings (`RaidEnemies.cs:249-250`) | none |
| Sniper perches | None can see in (`Sim/RaidSniper.cs:26-47`) | Mezzanine decks as perches |
| Relay sky beam | 90 m cylinder passes through the roof (`Runtime/Feel/RelayFx.cs:81-82`) | Relay under an open bay |
| Rain | No cover test (`Runtime/Feel/HlWeather.cs:21-27`) | Mute from the interior record |
| Sun shadows | Hall goes dark (`Runtime/DistrictView.cs:193`) | Skylight strips, interior fill |

## Nav, destruction, net
- Flow field over 2 m nodes; a node needs 11 m headroom over 5 x 5 (`HlTune.cs:116`); links allow 2 m up, 6 m down, so mezzanines need ramps. Column bays at least 5 m wide.
- Hall voxels become breakable chunks (`Sim/District.cs:185-198`); collapse is by connectivity (`:274-310`). An indestructible shell: `District.Immune` (`:279-281`), as `Sim/RaidHazards.cs:101` does.
- Any `foundry.json` edit bumps `HlBuild.Protocol` and moves the Foundry pins and lint. `ext.interiors` needs no format bump (`Gen/Maps/MapSpec.cs:25-27`).

## Slices for one hall
| # | Slice | Files | Tier | Size |
| --- | --- | --- | --- | --- |
| 1 | Interior record `ext.interiors` | `MapSpec.cs`, `AuthoredMap.cs`, `FoundryMapLevel.cs`, `RaidGen.cs` | 1 | S |
| 2 | Hall geometry, protocol bump | `foundry.json`, `HlBuild.cs` | 1 | M |
| 3 | Spawn cap under ceilings, gated | `Raid.cs`, `RaidEnemies.cs` | 1 | S |
| 4 | Immune shell | `RaidHazards.cs` or new `RaidInteriors.cs` | 1 | S |
| 5 | Roof cut generalised, overview included | `ConvoyLevelDressing.cs`, new view, `HlInk.hlsl` | 2 | M |
| 6 | Camera mode from the record | `ChaseCamera.cs` | 2 | S |
| 7 | Rain mute, interior lights, beam clamp | `HlWeather.cs`, `RelayFx.cs` | 2 | S |
| 8 | Playtest and autopilot raid through the hall | none | 3 | S |

Slice 1 first; 2, 3, 4 in parallel; 5, 6, 7 in parallel; 8 last.

**Risks:** darkness and readability; the Netsight overview of a roofed area; walkers jamming at doors (an Elite is 7 x 7 cells); WebGL frame cost, unmeasured; lint and golden churn.

**Decision rows needed:** whether there is a hall; clear height; shell breakable or not; enemies through roof bays or doors; relay or pod pad inside; TDD row for `ext.interiors` and the gated spawn rule.
