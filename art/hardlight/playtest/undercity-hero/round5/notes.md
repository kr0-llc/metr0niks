# Round 10 (S3): puddles only

Frames: play-02, play-03, play-05 at night (chase camera, mech in frame; `before-*` are round 9's), then the hero poses.

- **Size and shape:** the puddle field is a fine noise (2 to 8 m patches) under the old coarse one (`HlPuddleVal` in `HlInkLit`, twinned by `HlWeather.PuddleNoise`), crisp edge at 0.66, about 20% of the road.
- **Darker:** a puddle's interior is 30% darker than the road (damp road outside is 7% darker); no pale fill. Brightness comes only from reflections: shop spill, lamp pools, the hologram's red (now 0.5, down from 1.1) and a thin cool sky rim on the camera-facing edge only (the field is sampled 0.7 m toward the camera).
- **Placement:** biased toward the kerb line by distance to the sources (+0.08 near them; shops and lamps stand along the kerbs). It does not read S7's patched-asphalt or manhole spots (the shader has no access to them): the puddles overlap patches by chance only.
- **Damp:** outside puddles the road is a touch darker and glossier and the spill shows on it at 0.55.
- **Sources:** 48 (was 32) by importance. The shops on the right of play-02 still spill only faintly: their lit pieces sit behind the importance cut or face away from the lens (not diagnosed further, no source-id log). Open.
