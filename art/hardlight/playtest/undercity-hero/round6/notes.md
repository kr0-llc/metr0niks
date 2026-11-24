# Round 11 (S3, the last): red, rim, olive, right-hand shops

Frames: play-02, play-03, play-05 (night, chase camera, mech in frame; `before-*` are main's round 9 frames), then the hero poses.

- **Hologram red:** never a fill. In a puddle (the unbiased field) it is a narrow (0.55 m + 2% of the distance) broken streak along the line from the hologram toward the camera, strength 0.3 (was 1.1), so a puddle shows at most a thin broken red stripe. Float `LookProfile.WetHolo` (`_HlWetK.x`, default 1, set 0 to remove).
- **Rim:** a thin (0.35 m) irregular highlight on the camera-facing edge of about one puddle in four (a hash per 7 m cell, varied along the edge); the crescent on every puddle is gone. Float `LookProfile.WetRim` (`_HlWetK.y`, default 1, set 0 to remove).
- **Olive road:** round 10 removed the blue puddle sheen that had hidden the warm spill's tint, so the warm spill over the blue-grey asphalt went olive. The damp road now leans blue (x0.86, 0.97, 1.12 at 45% outside puddles, 80% inside) and the spill outside puddles is 0.3 (was 0.38). Judged on the frames: the road is still greener and darker than main's round 9, only less so than round 10.
- **Right-hand shops (diagnosis):** not a facing or distance bug in the pick. The Diag log of play-02 shows the sources near it picked (score order fine, 48 slots). The cause was `HlNightPools.Rebuild`: the 6 m (3 m for S7's stalls) cell dedupe of the ground plates ran BEFORE the source was added, so any shop front, stall or lamp beside a sign or another in the same cell lost its source. The plates are off, so the dedupe no longer gates sources (`b.Reflect` first, dedupe only the pool geometry). Result: more shop fronts spill (play-03 and play-05 clearly; play-02's right side only a little: those shop mouths sit behind the camera cone in that frame).

## Judgement against main's round 9 frames, per frame
- **play-02:** better puddles (smaller, darker, no crescents, red a thin streak), but the road reads greener and the right shops still spill little: NOT clearly better.
- **play-03:** better (clear spill pools from the shop and the lamp, puddles read as water): better.
- **play-05:** better spill and puddles, road greener: mixed; I judge it better on light, worse on road colour.
If not all three are clearly better: take only the smaller, darker puddle mask (`HlPuddleVal`, threshold 0.66, damp 0.93 and 0.7) and set `WetHolo` 0 and `WetRim` 0.
