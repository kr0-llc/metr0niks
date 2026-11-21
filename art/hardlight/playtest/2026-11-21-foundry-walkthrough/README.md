# Foundry Belt walkthrough (2026-11-21)

`foundry-walkthrough.mp4`: 90 s, 1280x720, 30 fps, H.264 (crf 23), 37.7 MB. Recorded for kr0's ask: "Show a video walkthrough of the current foundry district".

## Build

Branch `claude/foundry-walkthrough` at `3dc91f67` (the current kit: `look kit` on, warm hall walls, slice 4a housing and roof cover, the ASSET-082 landmarks merged in). Unity 6000.6.5f1 Editor, `HardlightRaid.unity`, play mode, game view 1920x1080 scaled to 720p.

## Settings

`strike 4242`, then `clear; god on; freeze on; hud off; look kit on; look night 1; look rain on`. The day pass switches to `look night 0; look rain off`. Free camera (`HlRunner.CameraFree`) driven by a temporary script (not committed). It moved along a Hermite spline one frame at a time with `Time.captureFramerate = 30` and saved each frame with `ScreenCapture`. Each shot held its first pose for 40 frames first so the kit's LOD0 could merge. Frames were stitched with ffmpeg.

## Route (night, 0-79 s; day, 79-90 s)

| Time | Shot |
| --- | --- |
| 0-13 s | High orbit over the district, north to west to south (radius 320 m, 175 m up) |
| 13-23 s | Descent over the pod pad and the scale house (x 168-184, z 40-50) |
| 23-32 s | Street level along the H4 housing row (z 0-16) |
| 32-43 s | Main avenue north between the first two halls (x 275, z 40-200) |
| 43-53 s | West into the canyon street under the glazed skybridge, past the flank shed |
| 53-64 s | Rise over H1 and the H2 tenements (x 8-56) toward the smelter |
| 64-74 s | The smelter and its stack, then down over a cooling tower |
| 74-79 s | Climb out toward the Uplink spire |
| 79-90 s | Day pass: the avenue and the canyon street again |

## Stills

`street-night.jpg` (the canyon street under the skybridges), `bridge-canyon.jpg` (the skybridge between facing halls), `stack-and-towers.jpg` (the smelter, its stack and two cooling towers), `housing.jpg` (the H4 row at street level).
