# ASSET-055 r9b: drop splash, game-ready (Undercity underpass only; draft, not canon)

For the implementer of `DropSplash` (`unity/Assets/Hardlight/Runtime/Ui/DropSplash.cs`). r9b replaces the r9 underpass package. kr0 on r9 (2026-11-21): "I want undercity to be like foundry belt where the character comes down. Otherwise it looks good." So it uses the r8 Foundry Belt convoy beats: a fixed frame, the Breaker falls in, it squashes, the dust bursts, a small shake. These play over r9's sharp full-resolution painting. Smelter row and freight yard stay on r8 until kr0 marks this round.

The animatics are `../ASSET-055-r9b-undercity-uplink-raid-breaker-game.mp4` (2.5 s, the build's pace) and `../ASSET-055-r9b-undercity-uplink-raid-breaker.mp4` (4.5 s review pace). `../capture-seq.mjs` renders them from `../anim.html` and exactly these files.

## Files (`underpass/`)

| File | What |
| --- | --- |
| `plate.png` | 2752x1536, the empty underpass. It is the canon panel with only the Breaker, jets, dust and chips region repainted. Scenario GPT Image 2.5 inpaint, composited into the canon by the coordinator; the top seam is tone-matched and two mid-air chips are removed (`../tone-seam.py`). Everywhere outside that region it is the canon |
| (the canon) | `art/ui/canon/drop-splash-underpass-v1.jpeg`, 2752x1536. It fades in over everything after the landing, so the end frame is the canon still |
| `breaker.png` | the Breaker cut from the canon at full resolution (805x690 source px); `breaker.json` gives its rect in plate px and source px |
| `dust.png` | the canon's own painted dust, splash, chips and jet glow, at the painting's resolution; `dust.json` gives its rect in plate px |
| `sequence.json` | every beat, easing and value |
| `poster.jpg` | the end frame (canon plus UI) |

Import both 2752x1536 textures at full size: Max Size 4096, Compression None (or High Quality), Bilinear, mip maps on.

## How to play it

- **Plate.** Both paintings use the same `plate.sourceRect` (60, 29, 2632 x 1480.5 source px) scaled to 1920x1080. In Unity that is a `RawImage` with `uvRect = sourceRect / sourceSize`, y flipped. The frame is fixed. While the shake plays, the plate scales to `1 + 0.004 k` about its centre (k = 1 - q/0.3) and moves by the shake offset, so no edge shows. After 0.3 s it is exactly 1 again.
- **Beats.** These are `variants.game` (`review` in brackets), the same numbers as the r8 game cut:
  1. **Empty plate (0 to 0.45 s, review 0.8 s):** the empty plate and the ambient overlays only.
  2. **Fall (0.45 to 0.60 s, review 0.8 to 1.02 s):** `breaker.png` falls from `dy = -(footY + 60)` to 0 with inQuad, stretched to 0.96 x 1.06, with 3 afterimages 26 px apart. A contact shadow grows under it.
  3. **Impact at 0.60 s (review 1.02 s):**
     - squash about `footPoint` (0.07 s to 1.07 x 0.88), then the damped spring;
     - the dust punch: `dust.png` scales about the foot point from 0.5 x 0.6 to 1 over 0.2 s (outCubic) and fades in over 0.06 s;
     - the faint code puff ring, chips and water streaks;
     - a 2.6 / 2.2 px shake for 0.3 s;
     - the lens flash at `lensPoint`.
  4. **Canon takeover, impact + 0.55 s for 0.25 s:** draw the canon over the plate, the Breaker and the dust with alpha 0 to 1. Breaker and dust are cut from the canon, so nothing jumps. From impact + 0.8 s only the canon is drawn.
- **Ambient.** Light overlays over the painting, never a video: rain streaks, rain rings on the street, sodium lamp breathing and flicker, pink and cyan sign flicker, a far headlight (`ambient` in `sequence.json`).
- **UI.** Unchanged from r8 and r9 (`variants.<v>.timeline`). A skip after 1 s jumps to the end frame: the canon with all UI on.
