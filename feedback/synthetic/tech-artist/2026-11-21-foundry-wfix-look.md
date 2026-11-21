# Tech-artist look pass: Foundry fix round W (2026-11-21)

Review of `art/hardlight/playtest/2026-11-21-foundry-wfix/` (README, `*-compare.jpg`, after stills, walkthrough MP4 sampled every 6 s) against canon: `art/levels/megacity/canon/cyber-factory-v1.jpg` (ASSET-022, the Foundry's closest canon), `art/style/hardlight-ink.md`, `art/bible.md`. Then fixes on `claude/foundry-wfix-look`, with after captures in `look-pass/` (Unity 6000.6.5f1 Editor, `strike 4242`, `clear; god on; freeze on; hud off; photo on; look kit on`, night 1 + rain and night 0, free camera held about 3.5 s before each grab, 1280x720, audio muted).

## Layer table (canon vs game)

| Layer | Canon (ASSET-022) | Game (fix round W captures) | Verdict |
| --- | --- | --- | --- |
| d Fog from above | Lavender haze in the distance only; near roofs keep full value | `high-compare.jpg`: the lavender wash is gone, roofs and gaps keep contrast from 175 m | pass |
| e Day grade | (no Foundry day canon; ASSET-063 avenue-day: overcast, few lit panes) | Grey-white sky and neutral shadows pass; but the sky skyline (HlInkOutline) and the outskirts slabs (facade day cells) twinkle pink, cyan and amber by day (`high-after-day.jpg` top band, `map-edge-after-day.jpg`) | must-fix (fixed) |
| f Map edge | The city runs to the horizon as inked blocks with window grids and chimneys | Two rings of slabs carry the city out, but the near ring is blank grey card; its only windows are the facade shader's day cells (lit by day, none at night: `HlWindow` stops at 160 m and skips `_SeeThrough 0`) | must-fix (fixed) |
| b Tower outline | Clean inked shells, one weight on the silhouette | `tower-close-*`: clean shells, silhouette line holds, no stepped rim. The cyan bands on the towers are crew cyan on an industrial (not crew) structure | pass; nice: slate or rust bands instead of cyan |
| Beacon shaft (StrikeView queue 3050) | n/a | Alpha blended, ZWrite off, drawn in transparents. The ink pass (BeforeRenderingPostProcessing) then paints every depthless pixel as sky and HlStreetFog (+1) fogs by the opaque depth behind it, so the shaft takes the fog of the far slabs behind it (washes to cream-white by day, `smelter-beacon-after-day.jpg`) and any part against open sky is erased. Rain draws over it correctly | must-fix, not mine: `StrikeView.cs` (change request below) |
| Lip (item a) | A landing reads as part of the deck | `conveyor-lip-after-*` (before): a 4 m Rust box below the deck line with a facade window lit day and night | must-fix (fixed) |
| Pod pad plaza | Ground a value step over the asphalt | The terminal disc (FoundryGen paints it Podium; FLAT `#ddd4c0`) is the brightest ground on the map, a blown-out hole from height | must-fix (fixed) |
| Sawtooth glazing | Warm glazing lines, saturated light only in neon strips | At night every hall roof is one yellow sheet from any raised camera (`look-pass/sawtooth-roofs-before-night.jpg`): all north lights light at night and the vertical pane runs the tooth's full height at the window gain | must-fix (fixed) |
| Smoke | Heavy grey plumes from every stack (the board's strongest motion cue) | There is no stack or cooling-tower smoke in the game (no emitter, nothing to sort or pop). The only steam is HlBursts' combat puffs | gap, not a bug: proposal below |
| Stray mast at (178, 20, 255) | n/a | The camera stands inside the flank shed (single-sided kit walls cull from inside) | capture pose; no view fix (below) |

## Fixes (all view-only; `Sim/` and `Gen/` untouched)

1. **Lip as a plate** (`DistrictView.Landmarks.cs`): the conveyor-bridge landmark also replaces the lip's Rust body (the rows under its deck course), so only the 1 m Ochre deck course shows, a plate flush with the deck top; no facade window. Footprint spans bridge, joint and lip. A/B `FoundryLandmarks.LipPlate`. The sim keeps every voxel (collision unchanged; shots that hit the hidden lip body hit air under the plate, a 2 m by 4 m patch 25 m up). Note: this file was not in my claim list; the fix had to live where the bridge's replaced voxels are listed (KitPlan/KitMeshes do not draw the bridge).
2. **Map edge** (`HlOutskirts.cs`, `HlInkLit.shader`): a third submesh of window ribbons on every slab's city-facing face, on the kit's world grid (4.2 m bays, 3.6 m floors; ring 2 every second floor), drawn with a kit-glow material (`_KitWin` 1, the halls' own schedule): 40% of runs dark offices, the rest 16% lit at 0.3 by day and 60% at 1.2 at night, at half the kit glow; unlit runs are dark glass, which gives the slabs their facade breakup by day. HlInkLit's facade day cells now need `_SeeThrough` 1, so the slabs (0) lose their coloured day windows. Budget 3 draws, 12k triangles max (was 2 and 6k). A/B `HlOutskirts.Windows`.
3. **Sky skyline by day** (`HlInkOutline.shader`): its window dots follow the schedule, a quarter strength by day.
4. **Terminal disc** (`DistrictView.Kit.cs`): on the Foundry only, the Podium material moves 0.55 of the way to the street colour (FLAT: `#ddd4c0` to about `#8c8686`); the PadPaint ring keeps its glow. A/B `DistrictView.DiscTone` (0 = before).
5. **Sawtooth glare** (`KitMeshes.cs`, `HlLook.cs`, `HlInkLit.shader`): a north light's glow vertex is the amber at 0.35 (`KitMeshes.NorthGlowScale`), and an upward or sloped glow face (normal y over 0.1, was 0.3) glows at 0.2 (was 0.5) with a 0.3 lit albedo (was 0.6). Day is unchanged (north lights are dark glass by day).
6. **Photo mode** (`MobAiFx.cs`): the red dashed camp ring hides under `HlPhoto.On` (`look-pass/camp-ring-photo-on.jpg` vs `-off`). The pink ring on the plaza is not HlPodFx (which already hides under a free camera): it is FoundryGen's PadPaint voxel ring round the uplink terminal (district column material `hardlight ink 21`), ground paint like the lane marks, so I left it (`terminal-ring-photo-on/off.jpg`). If kr0 wants it gone in photo mode, the view would have to swap the PadPaint material's emission while photo is on.

## Not fixed (change requests and proposals)

- **Beacon shaft vs fog (must-fix, StrikeView owner):** draw the near shaft after the fog, the ZoneFieldPass pattern (a render pass at `BeforeRenderingPostProcessing + 2` that draws the shaft mesh with depth test against the camera depth), or give it ZWrite on a cutout core so the ink pass and fog see its depth. Cost: one draw, no variant.
- **Smoke (proposal for kr0):** a stack and tower plume: one camera-facing ribbon of 6 to 8 ink-blob quads per stack, drift by the sim tick (no clock), drawn in that same after-fog pass so it is not double-fogged, grey wash with an ink edge (ASSET-022). About 0.05 ms, 5 draws. Needs a plan line.
- **Mast:** a camera inside a kit shell sees through its single-sided walls. A view fix (double-sided kit walls or a cap when the lens is inside a building) costs every kit draw or a per-frame inside test, for a pose the chase camera never reaches (ChaseCamera pushes out of blockers). Move the capture pose to z 263 (`look-pass/stack-pose-z263-after-night.jpg`).
- **Nice:** tower bands in slate or rust instead of crew cyan; the cartoon day clouds are large in low views; the hall roofs still read warm ochre at night (albedo), which reads as lit glazing; take it further with `NorthGlowScale` if kr0 wants them darker.

## Captures (look-pass/)

`map-edge-after-{night,day}`, `conveyor-lip-after-{night,day}`, `conveyor-bridge-after-night`, `high-after-{night,day}` (disc and outskirts from height), `sawtooth-roofs-before-night` and `sawtooth-roofs-after-{night,day}`, `stack-pose-z263-after-night`, `mast-stack-pose-inside-shed-night`, `camp-ring-photo-{on,off}`, `terminal-ring-photo-{on,off}`. `conveyor-bridge-after-night` and `stack-pose-z263-after-night` were taken before the sawtooth change (no hall roof in either frame).

GPU cost: unmeasured (no profiler run). Expected: +1 draw and about 8k triangles for the ribbons (trivial), shader ALU unchanged (a constant and a multiply).
