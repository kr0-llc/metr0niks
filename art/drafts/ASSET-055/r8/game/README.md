# ASSET-055 r8: drop splash, game-ready sequence (draft, not canon)

For the implementer of `DropSplash` (`unity/Assets/Hardlight/Runtime/Ui/DropSplash.cs`). One folder per scene: `underpass` (Undercity, op 1, Uplink raid), `smelter-row` (Foundry Belt, Convoy), `freight-yard` (Foundry Belt, Sabotage). The animatics `../ASSET-055-r8-<district>-<mission>-<frame>.mp4` (4.5 s review pace) and `-game.mp4` (2.5 s, the build's pace) are rendered by `../capture-seq.mjs` from exactly these files, so they show what the build must do.

## Files per scene

| File | What |
| --- | --- |
| `background.jpg` | 1920x1080 empty plate, the Breaker and dust removed (patch-copy inpaint, see run notes) |
| `breaker.png` | the Breaker cutout, RGBA, clean alpha (tight mask from the ink outline, edge colours decontaminated, no pale halo); position and foot point in `sequence.json` |
| `ambient.mp4` | the empty plate with rain, steam, smoke, lamp and sign flicker, 1920x1080, 25 fps, 8 s, seamless loop (no audio). It replaces `background.jpg` as soon as it plays; keep it looping the whole time the splash shows |
| `poster.jpg` | frame 0 of the ambient loop: show it while the video prepares |
| `sequence.json` | every beat, easing and value (below) |

## How to play it

The splash shows about 2.5 s (`DropSplash.Hold`); any key skips after 1 s (`SkipAfter`); Esc goes back to the garage. Play `variants.game` of `sequence.json` (2.5 s). `variants.review` (4.5 s) is the slower cut kr0 marked; use it only if kr0 asks. Skipping jumps straight to `HlGame.DropIn`; nothing in the sequence blocks input.

1. Layers, bottom to top (`zOrder`): plate/ambient video, contact shadow, back half of the dust ring, Breaker, front half of the dust ring, debris. All of these sit under one `RectMask2D` of `clip.rect` (0,0 to 1920,y): the plate carries a dark band baked under the picture (from `clip.rect` bottom), and dust, debris and shadow must never draw on it, with or without the cream frame. Then, unmasked: cream frame, op line, district name, three cards, job line, drop button.
2. From 0 to `fall.start` only the plate/ambient video shows (0.45 s in `game`, 0.8 s in `review`): no frame, no text.
3. Breaker fall: `fall.dur` (0.15 s game, 0.22 s review), ease `inQuad`, from `dy = -(footY+60)` to 0 about `footPoint`, stretched sx 0.96 / sy 1.06, three afterimages 26 px apart at alpha 0.14 x (4-k)/3 (`beats.fall`).
4. Impact (t = fall.start + fall.dur), all at once: squash about `footPoint` (`impactSquash`: 0.07 s to sx 1.07 / sy 0.88, then a damped spring `exp(-7k)cos(22k)`, settled by 0.6 s), dust ring (`dustRing`: 18 puffs, radius 70 to 630 px, outCubic, 1.0 s, alpha 0.5(1-q)(1-0.4q), flattened to 0.16), debris chips and water streaks, plate shake (`plateShake`: 2.6 / 2.2 px, 0.3 s, linear decay, plate and Breaker only, not the UI) and the lens flash at `lensPoint` (`lensFlash`, screen blend, 0.4 s). The plate is drawn 1.015x about its centre so the shake never shows an edge.
5. UI layers: `variants.<v>.timeline` lists each layer with `start`, `dur`, and `props` as keyframes `[progress, value]` with an easing per segment (`easings`: linear, outCubic = 1-(1-x)^3, inQuad = x^2). `x`, `y` are px in the 1920x1080 canvas (offset from the layer's rest position), `rot` degrees on top of `restRotDeg`, `scale` about the layer's centre (the district name about its left, 60% down: `pivot`). The name also kicks 0.14 s after landing (`kick`). Cards come at 0.15 s offsets in `review` and 0.10 s in `game`; the job line and the drop button come in together.
6. The skip bar under the button fills 0 to 100% over the variant's `duration`.
7. Ambient keeps running through everything, including the shake; never pause it.

## Text

`sequence.json` `text` holds the strings per scene: op line (`OP 1 · FIRST LIGHT · UPLINK RAID`, `OP 2 · CONVOY`, `OP 2 · SABOTAGE`; no step count, GDD-D151 mission words), district name, the three cards, the one-line job per mission type and the button label `DROP IN · <MISSION TYPE>` (the garage's own `DROP IN` label plus the type from `PlayerWords.MissionKindCaps`). Today the code prints one job line (`TipText.BriefingLine`, the Uplink raid line) for every type; the build needs a per-type line.

## Not in the files

Drawn in code, not baked: all text and cards (Bangers and Patrick Hand SC as in r7), the cream frame, the dust and debris (a particle system is fine; the numbers are in `beats`), the lens flash.

## r8b: painted landing dust (kr0 2026-11-21: the animation looked blurry and lost the cloud)

Each scene folder now has `dust.png` (RGBA, cut from the canon panel by `../make-dust.py`: the painted dust cloud, water splash, chips and the blue jet glow) and `dust.json` (its x, y, w, h on the 1920x1080 plate). Draw it under the Breaker, above the contact shadow, inside the plate clip. At impact it scales out from the foot point (x 0.5 to 1 and y 0.6 to 1 over 0.2 s, outCubic), fades in over 0.06 s, then settles to 65% by about 2.2 s. The code-drawn puff ring stays as a faint extra. Encodes are sharper too (animatics CRF 17, ambient loops CRF 24, screenshots at quality 98).
