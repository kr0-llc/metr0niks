# Foundry smog day, `look smog` A/B, 2026-11-24 (round 2 in this folder, round 1 in `r1/`)

S1/F1 of the megafactory look (`feedback/synthetic/tech-artist/2026-11-24-foundry-megafactory-look.md`, P1). Each station is shot with `look smog off` (today) and `look smog on`.

Captured on branch foundry-reds-fix (main merged in) with the smog commit on top, in the Editor, op 2 Convoy on `foundry.json` (`convoy 4242`), chase view (pitch 5), photo mode on, `look night off`, audio muted, god and freeze on, 2560 x 1440, default flat look. Clean pool project of this tree, so no Library of this worktree was touched.

| Station | Where | Yaw |
| --- | --- | --- |
| 01-depot | (60, 66) | -40 |
| 03-uplink-west-leg | (130, 200) | -61 |
| 05-furnace-gate | (236, 66) | -54 |
| 07-north-street | (150, 305) | -76 |
| 08-readability-60-100m | mech at (60, 66), yaw 90; walker 60 m and drone 100 m from the lens, 5 m left and right of the axis | 90 |

## Round 3 (this folder's `*-smog-on.png`; round 2's on shots are in `r2/`, the off shots are unchanged)

Round 2 still read as a smoggy dusk: the Volume's violet split toning pushed the sky blue-navy, and the street kept its saturated colours. Round 3, under `look smog` only (Foundry, not the Undercity; off by default and off is today's values):
- The Volume's split toning is neutral (shadows 0.50 grey, highlights a faint warm grey 0.52/0.50/0.47, balance 0) instead of the violet (`HlNeonPost.Apply`, new `smog` argument; set in `HlLook.ApplyNeon`). The LUT is 0 by day, so it does not tint the day; at night it is unchanged.
- The Volume's saturation is -25 (ColorAdjustments; the flat look otherwise forces 0).
- Every shot called `HlGame.Instance.SetPaused(false)` first and I read all five round-3 PNGs: no menu.

Median luma, smog on (whole frame; sky = top 35 %), PIL, 640 x 360. The mock is 0.181 (sky 0.180).

| Station | off | round 2 | round 3 | sky off / r2 / r3 |
| --- | --- | --- | --- | --- |
| 01 depot | 0.313 | 0.191 | 0.218 | 0.597 / 0.167 / 0.189 |
| 03 uplink west leg | 0.307 | 0.192 | 0.220 | 0.576 / 0.165 / 0.188 |
| 05 furnace gate | 0.293 | 0.195 | 0.223 | 0.499 / 0.164 / 0.188 |
| 07 north street | 0.298 | 0.194 | 0.223 | 0.556 / 0.167 / 0.192 |
| 08 readability | 0.291 | 0.187 | 0.214 | 0.590 / 0.161 / 0.185 |

The medians rose about 0.03 (neutral toning lifts the old violet shadows) and stay inside 0.18 to 0.25; the sky is within 0.01 of the mock's.

### Round 3 verdict
- **It now reads as daytime smog.** The upper sky is grey-teal, not navy, with the wide ochre band under it and the stacks, furnace and far blocks sinking into the band. The street's blocks are visibly muted: the teal and yellow no longer shout, the red is brick. It is a murky overcast day, not a dusk.
- **Still short of the mock:** the street is flat colour blocks with no molten glow, shaft cards or sodium pools (P3 to P6); the saturated cyan roof at 01 and the blue wall at 05 are the loudest things left (a palette remap, P2).
- **Readability:** the crew pink and cyan stay the brightest colours on the mech (the pink shoulder and the cyan lights read at once); the State red walker in 05 and 08 keeps its red and its yellow visor; the molten/glow colours that exist (the lit windows, the signs, the ladle lamp diamonds) are intact. The walker at 60 m is as clear as in round 2; the drone at 100 m is small and visible.
- **Not done:** night under smog and quality low are unshot; GPU cost unmeasured (a split-toning override and a saturation value: no new pass).

## Round 2 (round 2's on shots are in `r2/`)

Round 1 read as night, not smog, and four of its PNGs (05 and 07, off and on) showed the PAUSED menu: the game had paused on focus loss. They are kept in `r1/` as they were (r1 luma for 05 and 07 below is the menu, not the game). Round 2 calls `HlGame.Instance.SetPaused(false)` before every shot and I read all ten PNGs: none shows a menu.

Changes (all behind `look smog`, off by default; other districts untouched):
- Sky top #1f2a30 to #3a4a4e (lighter grey teal), horizon #7d6046 to #8a6a45 (ochre).
- A sky curve: the ink sky's gradient `h` is raised to 3.0 under smog (new global `_HlSmogSky`, `HlInkOutline.shader`; 0 elsewhere = today), so the ochre horizon fills the lower third of the sky and the teal comes in high.
- Fog colour = horizon x 0.85 (was x 0.6) and the distance haze 50 m start, 0.65 max, 0.006 per m (was 60, 0.6, 0.005), so far buildings fade into the horizon colour. About 0.17 at 100 m, 0.39 at 200 m; `NearCap` kept.
- Built-in fog colour and background lifted to match.

Median luma, whole frame (PIL, Rec.709 on 640 x 360, game as shot; the mock `05-furnace-gate-after-2d-mock.jpg` is 0.181, sky 0.180):

| Station | off | on, round 1 | on, round 2 | sky (top 35 %) off / r1 / r2 |
| --- | --- | --- | --- | --- |
| 01 depot | 0.313 | 0.159 | 0.191 | 0.597 / 0.090 / 0.167 |
| 03 uplink west leg | 0.307 | 0.179 | 0.192 | 0.576 / 0.085 / 0.165 |
| 05 furnace gate | 0.293 | (menu) | 0.195 | 0.499 / (menu) / 0.164 |
| 07 north street | 0.298 | (menu) | 0.194 | 0.556 / (menu) / 0.167 |
| 08 readability | 0.291 | 0.166 | 0.187 | 0.590 / 0.086 / 0.161 |

Fraction of pixels under 0.2: 0.09 to 0.20 off, 0.57 to 0.62 on (the mock 0.59).

### Round 2 verdict
- **Value: on target.** The medians are 0.19, inside 0.18 to 0.25 and next to the mock's 0.181; the sky is no longer black (0.16 to 0.17, the mock 0.18).
- **Does it read as smog?** Better, and now a smoggy dusk, not yet a daytime smog layer. The ochre band is clear in 01, 03 and 07, wide, and the stacks, furnace and far blocks sink into it. But the upper sky still reads blue-navy, not grey-teal (the Volume's violet split toning and the LUT push it), and the street keeps its saturated teal, yellow and red, so the frame looks like early evening. The real fix for that is the palette remap (P2) and a neutral split toning under smog, which are out of this switch.
- **Readability:** unchanged. The walker at 60 m is as clear as with smog off (08); the drone at 100 m is small in both and no harder to find.
- **Not done:** night under smog, quality low, GPU cost (one global float, one `pow` in the sky branch, haze maths in the existing fog pass; unmeasured).

## Round 1 verdict

- **Darker, yes. Smoggy, only half.** The sky goes from pale blue cumulus (median luma high) to a near-black steel-teal with a brown line at the horizon; the cumulus and sun are gone. But the ink sky only shows the horizon colour in the lowest tenth of the frame, so it reads as dusk or night, not as a brown smog layer. Raising the sky top (about #2c3b43) or stretching the gradient would help; left as spec'd.
- **The street barely changed.** The flat look draws the kit's saturated teal, yellow and red unchanged; the key at 0.7 and -0.3 EV only dim them a little. The distant haze (60 m start) is faint at these ranges. The palette remap (P2) is what will make the street read as soot, not this switch.
- **Readability holds.** The walker at 60 m reads as clearly as with smog off (outline, red body, lit visor). The drone at 100 m is small in both pairs, and no harder to find with smog on (haze is 0.09 at 100 m, NearCap kept).
- **Not checked:** night under smog (switch is in, unshot), quality low, GPU cost (the only added cost is a global float and haze maths in the existing fog pass: unmeasured).
