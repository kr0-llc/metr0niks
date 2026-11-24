# Foundry smog day, `look smog` A/B, 2026-11-24

S1/F1 of the megafactory look (`feedback/synthetic/tech-artist/2026-11-24-foundry-megafactory-look.md`, P1). Each station is shot with `look smog off` (today) and `look smog on`.

Captured on branch foundry-reds-fix (main merged in) with the smog commit on top, in the Editor, op 2 Convoy on `foundry.json` (`convoy 4242`), chase view (pitch 5), photo mode on, `look night off`, audio muted, god and freeze on, 2560 x 1440, default flat look. Clean pool project of this tree, so no Library of this worktree was touched.

| Station | Where | Yaw |
| --- | --- | --- |
| 01-depot | (60, 66) | -40 |
| 03-uplink-west-leg | (130, 200) | -61 |
| 05-furnace-gate | (236, 66) | -54 |
| 07-north-street | (150, 305) | -76 |
| 08-readability-60-100m | mech at (60, 66), yaw 90; walker 60 m and drone 100 m from the lens, 5 m left and right of the axis | 90 |

## Verdict

- **Darker, yes. Smoggy, only half.** The sky goes from pale blue cumulus (median luma high) to a near-black steel-teal with a brown line at the horizon; the cumulus and sun are gone. But the ink sky only shows the horizon colour in the lowest tenth of the frame, so it reads as dusk or night, not as a brown smog layer. Raising the sky top (about #2c3b43) or stretching the gradient would help; left as spec'd.
- **The street barely changed.** The flat look draws the kit's saturated teal, yellow and red unchanged; the key at 0.7 and -0.3 EV only dim them a little. The distant haze (60 m start) is faint at these ranges. The palette remap (P2) is what will make the street read as soot, not this switch.
- **Readability holds.** The walker at 60 m reads as clearly as with smog off (outline, red body, lit visor). The drone at 100 m is small in both pairs, and no harder to find with smog on (haze is 0.09 at 100 m, NearCap kept).
- **Not checked:** night under smog (switch is in, unshot), quality low, GPU cost (the only added cost is a global float and haze maths in the existing fog pass: unmeasured).
