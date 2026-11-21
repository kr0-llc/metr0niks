# Foundry fix round W: before and after (2026-11-21)

Captures of the Foundry Belt after fix round W, at the same poses as the [2026-11-21 walkthrough](../2026-11-21-foundry-walkthrough/README.md) (that folder is on `claude/foundry-walkthrough`; its four stills are copied here as `*-before.jpg`).

## Build

- **After:** branch `claude/foundry-walkthrough-fixes`, code at `4010080a` (branch head `f13c83f7` at capture time adds only the reviewer's report). Unity 6000.6.5f1 Editor, `Assets/Scenes/HardlightRaid.unity`, play mode, game view 1920x1080, stills scaled to 1280 wide (JPEG q85).
- **Before:** `3dc91f67` (the walkthrough build). `high-before.jpg` is frame 0 of the old MP4 (720p, same pose as `high`).

## Settings

`strike 4242`, then `clear; god on; freeze on; hud off; photo on; look kit on; look night 1; look rain on`. Day: `look night 0; look rain off`. Save in a temp folder, audio muted. Free camera (`HlRunner.CameraFree`) driven by a temporary recorder MonoBehaviour (not committed, deleted): Hermite spline, `Time.captureFramerate = 30`, each shot holds its first pose 40 frames before capturing so kit LOD0 merges, frames grabbed at end of frame. The walkthrough poses are the old spline evaluated at the old still frames (800, 1120, 1230, 1920), so they match the befores exactly.

Tooling note: `look night` and `photo` run through `HlDev.Run` from inside a MonoBehaviour `Update` gave stale or swapped day/night looks; run them between frames (`unity command script eval`) and they apply at once.

## Shots (night and day each)

| Shot | Camera | Look at |
| --- | --- | --- |
| housing | (194.0, 6.4, 28.6) | (239.7, 7.7, 6.1) |
| street (old `street-night.jpg`) | (273.7, 7.8, 123.5) | (278.7, 7.6, 205.5) |
| bridge-canyon | (278.5, 8.0, 179.5) | (261.6, 8.9, 226.8) |
| stack-and-towers | (90, 45, 300) | (136, 45, 372) |
| high (fog from above) | (300, 175, 560) | (300, 10, 235) |
| map-edge | (300, 70, 60) | (300, 0, -250) |
| tower-close | (190, 30, 318) | (218, 28, 350) |
| smelter-beacon (`photo off`, beacon shown) | (78, 44, 340) | (110, 34, 372) |
| conveyor-bridge / conveyor-lip | (282, 12, 210) / (290, 36, 216) | (306, 27, 207) / (306, 27, 198) |

`*-compare.jpg`: before and after (night) side by side for housing, street, bridge-canyon, stack-and-towers and high. `photo-compare.jpg` and `photo-{on,off}-*-night.jpg`: markers with and without photo mode. `mast-*.jpg`: the striped mast check.

## What changed, per brief item

- **(a) Bridge: fixed in function, look partly.** Seed 4242 at the Strike alert builds the conveyor bridge (x 304-308, z 200-221, deck 25-29) with a landing lip at z 196-198 and a 2 m joint (`conveyor-bridge-*`, `conveyor-lip-*`). The glazed skybridge is gone from the canyon street with the kit on (`street-compare.jpg`, `bridge-canyon-compare.jpg`). Still wrong: the lip draws as a separate Rust box that hangs lower than the deck and carries a lit window pane on its face, so it reads as a floating crate with a window rather than a landing (`conveyor-bridge-after-night.jpg`, right).
- **(b) Tower clutter and outline: fixed.** The shells are clean curves with no floating boxes or brackets and no stepped rim (`tower-close-*`, `stack-and-towers-compare.jpg`, `high-compare.jpg`).
- **(c) Photo mode: mostly fixed.** Strike beacon columns, site and plant outlines, the pink line and diamond and the build stamp are hidden (`photo-compare.jpg`). The beacon base now stands on the smelter roof instead of running through it (`photo-off-smelter-beacon-night.jpg`). Still visible with `photo on`: the red dashed ring around the player mech (walkthrough 15-18 s) and the pink ring marker on the pod pad plaza (`high-after-*`).
- **(d) Fog from above: fixed.** The lavender wash over the high orbit is gone; roofs, halls and gaps keep contrast from 175 m (`high-compare.jpg`). Street level looks the same as before (`street-compare.jpg`, `housing-compare.jpg`).
- **(e) Day: fixed.** Day reads as an overcast working day: grey-white sky, neutral shadows, most panes dark with about one in six lit, and the furnace band no longer glows like night (`housing-after-day.jpg`, `street-after-day.jpg`, `conveyor-lip-after-day.jpg`). Minor: the cartoon cloud blobs are large and busy in low views.
- **(f) Map edge: partly.** From height the slab edge and the flat purple plane are gone; two rings of skyline blocks and edge fog carry the city out (`high-after-night.jpg`, `stack-and-towers-compare.jpg`). Still wrong at mid height near the edge (`map-edge-*`): the nearest blocks are big blank slabs with no windows at night, and by day the two nearest show coloured lit windows, the reverse of what the time of day should do.

## The striped mast at the stack pose (178, 20, 255), euler (-8, 4, 0)

It is the flank shed's kit wall seen from inside, not a stray object. The renderer is `Hardlight/district/foundry kit/kit chunk 2,4 lod0` (MeshFilter + MeshRenderer, built by `DistrictView.MergeKit` in `Runtime/DistrictView.Kit.cs`, material `foundry kit f`). The pieces in front of the camera are the shed's (`KitBuilding.Shed`, building 6) `corner-pier` instances 2477 (face 0, x 177, z 260) and 2510 (face 1, x 180, z 260), 25 m tall, and the `pipe-run` 2569/2570 at x 180, z 253. The camera sits inside the shed's footprint (x up to 180, z up to 260, walls 25 m, roof 26 m), so the single-sided walls cull and only the piers' trim and the ink line remain. Hiding that chunk removes both the mast and the black line (`mast-hide-test.jpg`); moving the camera to z 263, outside the shed, does too (`mast-stack-pose-z263-night.jpg`). Use a stack pose outside the shed (z 263 or more) for future captures.

## Walkthrough

`foundry-wfix-walkthrough.mp4`: 90.0 s, 1280x720, 30 fps, H.264 crf 23, 34.3 MB. The same route as the old walkthrough (night 0-79 s, day 79-90 s), with `photo on`.

## Still wrong (beyond a-f)

- The pod pad plaza is a blown-out pale disc from height (`high-after-*`).
- The outskirts blocks are flat-shaded slabs with no detail, so the near ring reads as cardboard in mid-height shots (`stack-and-towers-after-night.jpg`, left).

## Final photo-mode walkthrough

`foundry-wfix-photo-walkthrough.mp4`: 83.6 s, 1280x720, 30 fps, H.264 (crf 23, preset slow), 25.8 MB, one video stream and no audio stream (ffprobe).

- **Build:** branch `claude/foundry-walkthrough-fixes` at `562d46a4` (pass 3: the conveyor bridge lip drawn as a deck plate with knee brackets; the rest as in `882a5a1d`). Unity 6000.6.5f1 Editor, `HardlightRaid.unity`, play mode, game view 1920x1080 scaled to 720p; stills scaled to 1280 wide (JPEG q~85).
- **Settings:** `strike 4242`, then `clear; god on; freeze on; hud off; photo on; look kit on; look night 1; look rain on`; day pass `look night 0; look rain off`. Looks were switched between batches with `unity command script eval` (`HlDev.Run`), never inside the recorder. Audio muted (`EditorUtility.audioMasterMute`), Editor sandbox save. Free camera (`HlRunner.CameraFree`) posed from render-pipeline callbacks run by `script eval_file` (no asset written), Hermite spline, `Time.captureFramerate = 30`, 40-frame hold per shot before capture, one batch per shot, ffmpeg stitch.
- **Pause guard:** an empty `HlRunner.ScriptedInput` was set for the session, because losing Editor focus pauses a solo raid (`HlGame.OnApplicationFocus`).

| Time | Shot | Camera route |
| --- | --- | --- |
| 0-10.6 s | High orbit, north to west to south | radius 320 m round (300, 260), 175 m up |
| 10.6-18.6 s | Descent onto the pod pad and Uplink terminal | (420, 120, 250) to (488, 34, 318), looking at (512, 0, 352) |
| 18.6-26.6 s | H4 housing row, street level | (194, 6.4, 28.6) to (214, 6.5, 23.5) |
| 26.6-35.6 s | Main avenue north | x 273.7, z 55 to 150, 7.8 m up |
| 35.6-44.6 s | Canyon street, rise past the conveyor bridge to its lip | (278.5, 8, 179.5) via (281, 13, 200) to (290, 36, 216) |
| 44.6-48.6 s | Conveyor lip pass (new) | (294, 33, 211) to (318, 33, 211), looking at the lip (306, 26.5, 197) |
| 48.6-56.6 s | Smelter, stack and cooling towers | (178, 20, 263) to (172, 34, 270): z >= 263 throughout |
| 56.6-61.6 s | Cooling tower close | (190, 30, 318) rising to 40 m |
| 61.6-67.6 s | Climb out toward the Uplink spire | (300, 60, 300) to (380, 110, 330) |
| 67.6-83.6 s | Day: avenue, then canyon street to the lip | as the night shots |

**Route changes:** a 4 s lip pass was added after the canyon rise: the camera crosses over the bridge's north end beside the deck, outside the hall (a first take from z 188 sat inside the hall, whose single-sided walls culled). Everything else as before (stack at z >= 263, 20 m housing dolly, orbit starts after the hold).

**Stills:** (only the lip still is re-shot at `562d46a4`; the others are from `181eb439`)

- `final-beacon-night.jpg` (`photo off`, camera (82, 34, 338) looking up at (110, 60, 372)): the smelter beacon shaft is clean white against the night sky and over the skyline, not fog-tinted and not painted over by the ink or the outskirts. The shaft reads as stacked capsules (gaps between segments), and the cyan diamond marker sits on it.
- `final-lip-night.jpg` (290, 36, 216) to (306, 27, 198), re-shot at `562d46a4`: better, not fixed. The lip now has a deck plate and knee brackets, so it reads as fixed to the hall wall rather than a floating crate, but the plate still sits about a metre above the deck top and off to the right of the deck end; the deck stops short of it, so it is not one flush landing (also 44.6-48.6 s in the video).
- `final-pad-photo.jpg` (`photo on`, (478, 58, 300) to (512, 2, 360)): no pink ring and no red dashed ring (the mech's red dashed ring is also gone with `photo on` at the spawn, checked, not kept). A thin dark square frame stays round the terminal base. The pad disc is still a flat pale grey with a stair-stepped edge.
- `final-stack-night.jpg` (178, 20, 263): no mast, no black line; stack, smelter and towers read cleanly.

**Still wrong in the video:** the conveyor lip plate proud of and offset from the deck end (above; 41-48 s, 81-83 s); the flat pale pad disc with a stair-stepped edge, which fills the frame at the end of the descent (15-18 s) and in the climb-out; the power cables cross the lens at close range in the canyon rise (35-39 s and 75-79 s); the cartoon cloud blobs by day; the outskirts slabs look flat and dark in the climb-out (62-67 s). No PAUSED card, HUD, rings or beacons seen.
