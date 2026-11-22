# Foundry floor, "after" set (2026-11-22, slice F1)

The same 28 poses as `../2026-11-22-foundry-floor-before/` with the industrial floor on (`look ground on`, the default), plus one A/B shot with it off. Side by side before and after per pose: `<pose>-compare.jpg` (before left, after right).

## Build and settings

- Worktree `Metr0niks-fk-floor`, branch `claude/foundry-industrial-floor`, slice F1 code (GroundPlan, `HlGround.hlsl`, `DistrictView.Ground`), view only.
- As the before set: Unity 6000.6.5f1 Editor, `Assets/Scenes/HardlightRaid.unity`, play mode, game view **1280 x 720**, `capture game_view`, JPG via ffmpeg `-q:v 3`. Audio muted, `Application.runInBackground` set at run time only (no ProjectSettings change). Console: 0 errors. One Editor, closed after (`unity close`; ps shows none for this worktree). `Assets/Temp` deleted.
- `strike 4242`, then `clear; god on; freeze on; look kit on; look heroes on; cam chase; photo off; hud on`, `HlRunner.ScriptedInput = new PilotInput()`, `SetPaused(false)`. Night: `look night 1; look rain on`. Day: `look night 0; look rain off`. Each shot: `tp X Z`, `Chase.Yaw` and `Chase.Pitch` set, set again after 3 s, captured 2 s later.
- Every lens position matched the before README to the centimetre (logged: e.g. pose 1 p12 `(281.42, 12.45, 109.00)`, pose 3 p12 `(152.61, 9.90, 347.49)`, pose 7 p35 `(357.00, 19.40, 50.44)`).
- A/B: `ab-ground-off-5-quay-dock-p35-day.jpg` is pose 5 p35 day after `look ground off` (the floor as before, the deeper water kept: that is the hero water shade, not the switch).

## Per pose

| # | Notes |
| --- | --- |
| 1 Main street | The blue rhombi, crack strokes and fanned dashes are gone. The avenue reads as poured concrete in 8 m slabs with sawn joints foreshortening to the horizon; the Convoy truck lane's two edge lines and the street's kerb lines are the only paint and run as lanes. Night: the rain and lamp pools sit on a warm grey floor instead of the cold blue. |
| 2 Works yard | The canyon street between the red and brown halls is a slab grid with the lane and kerb lines; the hall feet drop the joint at the wall (the kerb ink draws it). The wall trenches and bay numbers of this canyon are in the margins off camera at this pose (a trench and its housing checked from (215, 203)). |
| 3 Smelter apron | Inside the smelter yard the floor is chequer heat plate and scorched slab (40 % / 30 % within 24 m of the smelter); the grid reads as a plated works floor at the mech's feet. Strongest close-range change. |
| 4 Plant edge | Clean pale slabs, joints, a kerb line along the east lane; the decal noise is gone. Still quiet: the plant edge has no trench (pipe trenches under the pipe farm wait for F2 or a strip under the pipe rects). |
| 5 Quay / dock | The beige pad is concrete slabs now (the Pave floor is recoloured inside the dock and depot cells); the quay edge row is chequer plate with a hazard band over the water; the water is deep navy (the in-grid channel and the past-edge strip at the same shade) with static swell dashes and the quay face's dark shadow line. The dock plaza keeps its cream outline. The dock's bollard row is planned but not drawn (no kit chunk draws set F there). |
| 6 Stop plaza | The weigh-gate plaza is part of the works floor with the lane's edge lines running through; no fill. |
| 7 Rail crossing | The spur now reads: a ballast bed with sleepers and two steel heads at a 1.5 m gauge on the sim's centreline, crossing the run with hazard bands on the street either side; the two dark 1 m Rail-ink lines of before are recoloured into the floor. |

**Reads right overall:** a works floor with a mech-sized grid, lanes that read as lanes, a dock and a track. **Still weak:** the atlas's stains and wear are faint under FLAT at 19 m (tone only); bay numbers and trenches are rarely in these seven frames (they live in hall margins); the dock's bollards and the quay buffer stop are not drawn (no set F kit chunk there, so no draw call to join). GPU cost not measured (owed on kr0's PC with `look ground on|off`).
