# Round 9 (S3): the middle setting, play camera first

Frames: play-02-low-slum-street, play-03-narrow-lane, play-05-market-square (night, chase camera, mech in frame; `before-*` are round 8's), then the hero poses.

- **Wet at a glance:** inside the puddle mask (crisp edge, about a third of the road) the asphalt is 12% lighter with a cool sky sheen (0.025, 0.05, 0.075) and a flat-style lighter rim step. Gutter and kerb bias is not done (the mask is a noise field, it does not know the kerbs).
- **Light on the road:** every source throws a soft warm spill (sigma 3 m, 0.38) on the road in front of it plus a puddle glint under it; smears are 1.4 (2.5 times), the sum cap is 0.75 (was 0.6), the 12 m length cap and the hue-keeping cap stay. Each lamp head lays a round pool (0.55) on the road under it (play-02 left).
- **Hologram red:** red channel only (green and blue at 0.4), strength 1.1, full in puddles and 0.3 outside; it is broken but still reads maroon-pink over the blue asphalt where it falls outside a puddle.
- **Asphalt base:** the dark-tone cut in the LUT is 16% (was 30%); the markings and patches read.
- **Pixel measurement, play-02** (luma 0 to 255, sampled every 2 px, the mech skipped): road bottom band max 201, 99.5th percentile 98, median 34; road middle max 189, p99.5 96; shop front (top left) max 252, p99.5 248, median 187; shop front (right) max 252. The road's maxima are S7's lane paint and rain streaks, not the lobes; the road's p99.5 (about 100) is under the shop fronts' (230 to 250).
