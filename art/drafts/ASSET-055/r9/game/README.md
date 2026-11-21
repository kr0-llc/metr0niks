# ASSET-055 r9: drop splash, game-ready (Undercity underpass only; draft, not canon)

For the implementer of `DropSplash` (`unity/Assets/Hardlight/Runtime/Ui/DropSplash.cs`). r9 replaces the r8 underpass package. The other two scenes (`smelter-row`, `freight-yard`) stay on r8 until kr0 marks this round; they follow the same route after.

**Build it from the canon painting plus a camera transform. There is no empty plate.** r8's `background.jpg` and `ambient.mp4` (patch-copy inpaint, repeated barriers and a ghost column) are not used for the underpass any more: kr0, 2026-11-21, "the background itself is not rendered correctly. Should look more like concept." Every frame shows the canon panel itself, sharp, and the last frame is the canon frame.

The animatics `../ASSET-055-r9-undercity-uplink-raid-breaker-game.mp4` (2.5 s, the build's pace) and `../ASSET-055-r9-undercity-uplink-raid-breaker.mp4` (4.5 s review pace) are rendered by `../capture-seq.mjs` from `../anim.html` and exactly these files.

## Files (`underpass/`)

| File | What |
| --- | --- |
| (the plate) | `art/ui/canon/drop-splash-underpass-v1.jpeg`, 2752x1536, the canon painting. Copy it into `Resources` as is. Texture import: Max Size 4096, Compression None (or High Quality), Filter Bilinear, mip maps on, no Non-Power-of-2 rescale. A 2048 cap or a strong compression makes it blurry (kr0's r8 note) |
| `dust.png` | the canon's own painted impact (dust cloud, water splash, chips, jet glow) cut as RGBA at the painting's resolution (`../make-dust.py`); `dust.json` is its rect in plate px |
| `breaker.png` | the Breaker cut from the same painting (r8 cutout, plate px; rect in `sequence.json`), drawn only while the dust punch plays so the punched dust never covers the legs |
| `sequence.json` | every beat, easing and value: camera, impact, UI timeline, text |
| `poster.jpg` | the end frame (canon frame plus UI): show it if anything has to load |

## Plate and camera

- The 1920x1080 plate is `plate.sourceRect` (60, 29, 2632 x 1480.5 source px) of the canon image, scaled to 1920x1080: the same frame as the canon still `art/ui/canon/drop-splash-underpass-v2.jpg`. In Unity a `RawImage` of the canon texture with `uvRect = sourceRect / sourceSize` (y flipped: `uv.y = 1 - (29 + 1480.5) / 1536`) gives that plate.
- The camera is a zoom `z` about a view centre `(cx, cy)` in plate px: `screen = (plate - c) * z + (960, 540)`. Easiest build: the plate RawImage's RectTransform gets `localScale = z` and `anchoredPosition = ((960 - cx) * z, -(540 - cy) * z)` (pivot at the centre); or change `uvRect` to the view rect. Clamp so the view never leaves the plate (`cx` in `[960/z, 1920 - 960/z]`, `cy` in `[540/z, 1080 - 540/z]`). Only the plate, its overlays and the impact layers sit under the camera; the UI does not.
- Beats (game variant; review in brackets):
  1. 0 to `move.start` 0.40 s (0.72): the view's top-left stays at plate (0, 0) while `z` pushes 2.20 to 2.28. That frames the upper left of the painting (overpass, sodium lamps, rain, the big pillar and the water tower). The Breaker is not in view.
  2. `move` 0.40 to 0.60 s (0.72 to 1.02): the tilt down and out. Progress `u = inCubic`, `z` in log space from 2.28 to 1.045, the view centre linear from the open centre to (960, 540). Speed lines and a faint pink streak run down the Breaker's column in the last 60%.
  3. Impact at 0.60 s (1.02), the same moment as the r8 game cut kr0 liked: shake (7 / 5 px, 0.32 s, decaying, plate only), white screen flash (alpha 0.4, 0.12 s), pink-white lens flash at `lensPoint` (0.4 s), the dust punch (`dust.png` scaled about the foot point from 1.35 x 1.6 to 1 over 0.28 s outCubic, full alpha until 0.30 s, fading to 0 by 0.55 s; the painting under it already has the dust, so it ends exactly as painted), chips and water streaks (0.8 s). `z` settles 1.045 to 1.0 over 0.45 s (outCubic) about the plate centre.
  4. From about 1.05 s the camera is still at `z = 1`: the frame is the canon frame.
- Ambient, all as light overlays over the sharp painting (under the camera, never a video): rain streaks in screen space, rain rings on the street (not under the Breaker), sodium lamp breathing and a rare flicker at `ambient.lamps`, pink and cyan sign flicker at `ambient.signs`, a far headlight crossing the back deck. A particle system plus a few additive sprites is fine.

## UI

Unchanged from r8 (`../../r8/game/README.md`, "How to play it" steps 5 and 6): cream frame, op line `OP 1 · FIRST LIGHT · UPLINK RAID`, `UNDERCITY`, the three cards, the job line and `DROP IN · UPLINK RAID` with its skip bar, on `variants.<v>.timeline` (frame from 0.92 s in the game cut). Skip after 1 s (`SkipAfter`) jumps to the end frame: camera at `z = 1`, no fx, all UI on.

## Decision: the dark reveal is the splash (kr0, 2026-11-21, desk q-splash-underpass-r9)

kr0 chose the dark reveal over the tilt. Build this one: `opt=dark` in `../anim.html`, animatics `../ASSET-055-r9-undercity-uplink-raid-breaker-game.mp4` (2.5 s) and `../ASSET-055-r9-undercity-uplink-raid-breaker.mp4` (4.5 s review). The beats above change in two ways: there is no opening zoom or tilt (`z` is 1.06 to 1.08 about the plate centre, a slow push, until impact), and until impact the whole frame is darkened to night (`rgba(8,10,26,0.74)` over the plate, sodium lamps and signs lit through it with screen glows at `ambient.lamps` and `ambient.signs`). At impact (0.60 s game, 1.02 s review) the darkness cuts away with the flash, shake and dust punch, and `z` settles from the impact overscan to 1.0; the rest, the ambient overlays and the UI are as described. The tilt cut stays as `../ASSET-055-r9-undercity-uplink-raid-breaker-tilt*.mp4`, not used.
