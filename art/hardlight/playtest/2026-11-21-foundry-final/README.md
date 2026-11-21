# Foundry kit: final captures and frame stats (2026-11-21)

Build: main at `6f6e2866`, Editor 6000.6.5f1 on kr0-linux, scene `Assets/Scenes/HardlightRaid.unity`, game view 1280 x 720.
Setup: audio muted, `strike 4242` (Foundry Belt Sabotage, level 1), `god on; freeze on; hud off`, HlRunner `CameraFree` and `Paused`.
Each pose is captured with `look kit off` and `look kit on` (kit walls warm, the default), day (`look night 0`) and night (`look night 1`).
Files: `<pose>-<day|night>-kit<off|on>.png`; `sheet-<pose>.png` is a 2 x 2 sheet (top: day off, day on; bottom: night off, night on).

## Poses (camera position, euler)

| Pose | Position | Euler | What it frames |
| --- | --- | --- | --- |
| street | (275.5, 6, 150) | (4, 0, 0) | Canyon street at mech height, looking north |
| mid | (340, 22, 118) | (8, -30, 0) | A canyon hall corner from 22 m |
| high | (250, 90, 95) | (42, 35, 0) | Roofs of the canyon halls from 90 m |
| h2 | (60, 6, 150) | (4, 0, 0) | Mech height in the gap between H2 (left, x 8-56) and H1, looking north along H2 |
| stack | (178, 20, 255) | (-8, 4, 0) | The smelter stack (136, 372) left, the cooling tower (218, 350) right |

## Render stats (UnityEditor.UnityStats, one frame)

| Pose | Light | Draws off / on (delta) | SetPass off / on | Triangles off / on (delta) | Shadow casters off / on |
| --- | --- | --- | --- | --- | --- |
| street | day | 2993 / 2973 (-20) | 90 / 86 | 1,143,736 / 1,173,008 (+29.3k) | 246 / 246 |
| street | night | 2995 / 2975 (-20) | 93 / 89 | 1,145,642 / 1,174,914 (+29.3k) | 246 / 246 |
| mid | day | 3412 / 3400 (-12) | 95 / 95 | 1,224,235 / 1,249,995 (+25.8k) | 115 / 115 |
| mid | night | 3414 / 3402 (-12) | 98 / 98 | 1,226,141 / 1,251,901 (+25.8k) | 115 / 115 |
| high | day | 2663 / 2667 (+4) | 76 / 76 | 825,404 / 849,672 (+24.3k) | 7 / 7 |
| high | night | 2665 / 2669 (+4) | 78 / 78 | 827,310 / 851,578 (+24.3k) | 7 / 7 |
| h2 | day | 2202 / 2193 (-9) | 79 / 79 | 859,698 / 921,319 (+61.6k) | 162 / 163 |
| h2 | night | 2204 / 2195 (-9) | 82 / 82 | 861,604 / 923,225 (+61.6k) | 162 / 163 |
| stack | day | 1645 / 1629 (-16) | 67 / 72 | 819,136 / 808,960 (-10.2k) | 58 / 58 |
| stack | night | 1647 / 1631 (-16) | 71 / 75 | 821,042 / 810,866 (-10.2k) | 58 / 58 |

## Frame time (120-frame average of Time.unscaledDeltaTime, sim paused)

Three runs per cell; median, with the range. `PlayerLoop` is the CPU PlayerLoop marker average over the same window.
`Application.runInBackground` was set true for the measurement only (an unfocused Editor otherwise throttles to about 54 ms a frame,
which the first, discarded pass hit); it was set back before play mode stopped. Editor numbers: compare off vs on, not against a build.

| Pose | Light | Kit off ms (range) | Kit on ms (range) | Delta (median) | PlayerLoop off / on ms (mean) |
| --- | --- | --- | --- | --- | --- |
| street | day | 5.51 (4.97-6.19) | 5.52 (5.49-5.87) | +0.01 | 3.94 / 4.02 |
| street | night | 5.46 (5.23-5.69) | 5.60 (5.51-7.39) | +0.14 | 4.25 / 4.01 |
| high | day | 4.98 (4.82-5.18) | 5.83 (4.98-7.43) | +0.85 | 3.68 / 4.41 |
| high | night | 5.25 (5.21-5.48) | 4.99 (4.95-5.21) | -0.26 | 3.82 / 3.97 |

Reading: the kit costs about 24-62k triangles on screen (most at H2), saves 9-20 draws at street level, and adds 5 SetPass calls only
at the stack pose. Frame-time deltas sit inside the run-to-run noise (single outliers to 7.4 ms on both sides); no measurable cost.

## Things that looked off

- stack, kit on: a red-and-white striped mast and a thin black vertical line stand right in front of the camera (right third); they are
  not there with the kit off. Likely a kit piece (antenna or crane mast) placed on the camera line here, or a kit object without a footprint.
- All poses, kit off and on: the smoke from the stacks reads as columns of white dithered squares (street left edge and centre, h2 centre,
  stack upper left). At street height they look like a glitch rather than smoke.
- high, night, kit on: the sawtooth roofs' glazing strips glow solid yellow-orange; they become the brightest thing in the frame from above.
- Night frames show rain streaks although `look` reports `rain off`.
- The ground is covered in short white dashes (lane-paint decals) everywhere, including off-street lots; from 90 m they read as noise.
- A small pink diamond marker sits mid-frame with `hud off` (street, h2, mid): a world marker the HUD switch does not hide.
