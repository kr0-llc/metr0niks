# Critic: ASSET-055 r4 (background-only splash loops and stills)

Date 2026-11-20. Round 1. Brief: kr0's note "i liked the old ones better all with the same pose bring those back. they just need some animation for the background." Spec: `art/specs/ASSET-055-ui-drop-splash-mockups.md:35` (Round 5, r4 row at :58). Drafts only, not canon.

Method: ffmpeg frame extraction (all 200 frames per loop decoded to gray), frame 0 vs last, consecutive-step and temporal-std maps, comparison to `art/drafts/ASSET-055/r4/plates/*.jpg` (the canon panels at 1920x1080), native-resolution crops, and a read of each still against `design/gdd.md:121-137` and `:62`.

## Loops

All five: 1920x1080, 25 fps, 200 frames, exactly 8.00 s.

| Loop | Verdict | Severity | Notes |
| --- | --- | --- | --- |
| underpass | pass, motion marginal | low | Rain is thin and sparse; only 3.3% of pixels move (temporal std 0.63). Reads as animated only through rain, a drifting streak light and flicker at ~100% view; at thumbnail size it can read as a still. Weakest of the five. |
| glass-quarter | pass | none | Rain, flickering window panes, a far light and the State drone with red lamps all read. 4.6% active. |
| smelter-row | pass (best) | none | Rain, furnace sparks and ember plume (strong, localised), flickering furnace windows. 6.8% active. |
| freight-yard | pass | none | Rain, flicker, drone light. 5.5% active. |
| terminus-yard | pass | none | Rain is clearly visible against the dark sky (checked in crop), red State beacons pulse. Rain here is a pass, not subtle. 6.7% active. |

Checks that apply to every loop:

- **Seamless:** mean step between frames is 0.12 to 0.45 (of 255). The wrap step (last to first) is 0.8 to 1.2, about 4 to 5 times a normal step, and equal to frame 0 vs frame 198. Mean luma jumps by about 0.2 (for example 90.14 to 90.30) at the seam. Pixel counts above a 10-level change are the same at the seam as mid-loop. That is far below visibility, but the loop is not perfectly phase-closed (rain or haze phase). Severity: low, not visible at play size.
- **No zoom or camera move:** the structure is pixel-fixed across all frames; the Breaker silhouette in the temporal-std map is a clean black cut-out in every scene.
- **Breaker identical to canon, not warped:** inside the static core of the mask, mean difference to the canon plate is 1.6 to 1.75 (codec noise); the maximum of 73 to 83 sits on high-contrast ink edges (compression), with no geometry shift. No warp.
- **No dead patch around the mask:** the mask edge is invisible in the motion maps and in crops. The dust and splash blobs at the Breaker's feet are held still with the Breaker; they read as part of the impact frame, not as a dead hole. Low-risk note only.
- **Lower-left and text zone calm:** lower-left temporal std equals the global average (0.63 vs 0.63, 0.79 vs 0.76, and so on), so it is not extra busy. It is also not calmer than the rest: rain crosses it at the same density as elsewhere. Low. If the logo needs a quieter zone, rain would have to be damped there.
- **No letters on signs:** native crops of smelter windows, glass-quarter billboard and underpass signs show only plain neon bars and window panes. Pass.
- **Government red only on State things:** red lamps and the drone (glass-quarter, freight-yard), rooftop beacons and lamps (smelter-row, terminus-yard), red police barriers (underpass, canon plate). No red on the Breaker. Pass.

## Stills

| Still | Verdict | Severity | Notes |
| --- | --- | --- | --- |
| a-underpass (raid 1) | pass | low | Header "RAID 1 OF 5 · UNDERCITY DROP". Full combo: reach a x4 combo, +15 (correct at level 1). Scrap storm text matches `gdd.md:131`. Twist "Wave 4 elsewhere: wave 4 lands on the overpass deck" drops "in another band" (`gdd.md:136`), a harmless shortening. Condition card covers the Breaker's knees and feet. |
| b-glass-quarter (raid 3) | pass with one fix | medium | Bring it down: drop 2 overpass spans, +18 (15 x 1.2 = 18, correct). Reinforced: buildings take 50% more to break (omits the pillars and collapse scrap parts of `gdd.md:129`; fine as a short form). Header "DEEPER INSERTION" repeats the twist name as the band title and no band is named by the GDD in that slot; low. **The twist card covers the Breaker's forward knee, forearm and most of the fist** (only the fingertips and the right foot peek out under it). That is the focal limb of this pose. |
| c-freight-yard (raid 5) | pass | low | Wrecking crew: destroy 400 blocks, +21 (15 x 1.4 = 21, correct). Heat wave 30% slower, 15% faster matches `gdd.md:130`. Header "THE PODIUM" is allowed. The condition card cuts the Breaker's front leg. Twist "Elite on wave 4" is short but correct. |

Still-wide checks:

- GDD text correct: conditions Heat wave, Reinforced, Scrap storm; contracts Bring it down, Full combo, Wrecking crew; pay 15, 18, 21 follows 15 x (1 + 0.10 x (level - 1)).
- One district of five bands: only "Undercity" and "podium" are named. No other district names (Foundry Belt, Glass Quarter and so on) appear on the cards. Pass.
- No footer caption. Pass.
- Title "THE DISTRICT" is generic placeholder text by design; not a contradiction.

Twist-card overlap, severity: medium for b-glass-quarter (the card hides the Breaker's fist, the readable part of the cannon-side pose and the only one the splash is about). In a-underpass and c-freight-yard the cards cover legs, which the canon panels already crop at the bottom; low. Fix suggestion lives with the art-director (move or shrink the card in the Breaker's zone); not rewriting any text here.

## Recommended keep-list

Keep all five loops as the answer to kr0's note; they honour "same pose, only the background animated".

1. smelter-row loop (strongest motion, sparks and furnace flicker)
2. terminus-yard loop (rain and beacons clearly read)
3. glass-quarter loop (drone, rain, windows)
4. freight-yard loop (good, a notch quieter)
5. underpass loop: keep, but flag as the weakest; ask for a stronger rain and an extra moving layer (low severity, a tuning pass, not a re-render of the idea)

Stills: keep a-underpass and c-freight-yard as they are. Keep b-glass-quarter only after the twist card is moved off the Breaker's fist.

Non-blocking polish: close the loop phase (seam about 4x a normal step), and consider quieting rain over the lower-left logo zone.

No regenerate needed. `regenerate: false`.
