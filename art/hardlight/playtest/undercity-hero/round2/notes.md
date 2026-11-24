# Undercity hero frames, round 5 (S3)

Frames: hero-market and hero-market-mech (mech 32 m ahead of the lens), hero-lane (mech behind the lens) and hero-lane-mech (mech 8 m ahead), hero-east, hero-C2-high-se. Same free-camera poses as before.

## What changed
- **Wet street is the ground's own term** (`HlInkLit.shader`, block "wet street"; `HlNightPools` passes the nearest 24 lit sources as `_HlWetPos`, `_HlWetCol`, `_HlWet`, `_HlWetCam`): an additive dashed lobe on the street surface from each source's foot toward the camera, 0.3 to 0.8 m wide, four crisp dashes falling to 0, times a puddle mask. World surfaces only (never an actor), street height only, night only, `LookProfile.Wet` (default on) turns it off. No geometry stands on the street; the streak meshes of rounds 3 and 4 are deleted.
- **Emissives keep their colour in the Undercity LUT** (`HlNeonMath.LutGradeUc`): anything with a channel over 0.8 and some chroma is held at identity, and the sodium/orange protection starts at saturation 0.45 (was 0.62). Pale cream surfaces still fall to concrete.
- Sources are signs, shop mouths and lamp heads (warm hues and white only; cyan, teal, pink and violet cast none). Lit window stacks are not sources yet (no list of them on the dressing).

## What each frame shows
- **hero-market:** about six warm dashed lobes reach the lower third from the shop fronts and lamps and read as light on wet asphalt; the hologram shows over the plaza roofline. They are faint and only on the street edges: the centre of the wide square stays empty.
- **hero-market-mech:** the same lobes with the mech in frame; the lobes are unaffected by the mech (they are in the ground shader, under actors).
- **hero-lane / hero-lane-mech:** the crossing and lane marks catch the warm lobes a little; the lane is short, so only one or two lobes show.
- **hero-east:** 147 street cells have a clear line to the hologram; from (100.5, 4, 412.5) it is 570 m off and unreadable. Finding for S9: size and glow.

## Finding for S5: the see-through stipple (HlClipColour)
- **Pass:** `HlClipColour` in `HlInk.hlsl`, called by the colour passes of Hardlight/NeonHalo (pools, halos) and the other stippling materials; the cone is `HlOcclusion` with `_HlFocus` (the mech) and the lens.
- **When:** whenever the lens-to-mech line runs through a surface that uses it. In round 3 and 4 frames the mech stood 32 m ahead of a free camera: every halo pool and street streak quad inside the lens-to-mech cone vanished (a clean hole, with a halftone ghost at its rim), and the mech's own body shows a dither speckle (see hero-market-mech) because the free camera sits inside the cone's start. The floor guard (`_HlFade.w`, surfaces under street level minus 1) only protects the floor when the chase camera sets it; a free camera does not.
- **How much:** all of the street between the lens and the mech, a cone about 45% of the lens-to-mech width for halo quads. Ground-shader terms (this round's lobes) are not affected: the ground material does not stipple.
- Not hidden: hero-market-mech shows the mech in frame.

## Round 6 (S3)
- **Lobes** are continuous soft smears now (no dashes), wider (half width 0.66 to 1.8 m), about 2.5 times brighter, from signs, shop mouths, lit Undercity pieces and lamp heads (32 sources, picked by face area over distance), up to 64 m long. **The hologram's red** runs down the middle of the market street as one wide smear, and it reddens walls that face the plaza (falloff to 160 m). Lane marks catch 1.4 times more of the light than the asphalt.
- **Whites** (S9's figure, the State banners) stay white: the Undercity LUT holds any pixel with all channels over 0.66, and the exposure cut is gone (UcExposure 0, the squash does the darkening); bloom threshold 1.2, intensity 2.6.
- **Ripples** (`HlWeather`): 0.55 m instead of 1.1 m, born only where the puddle mask is on (`PuddleNoise`, the twin of the ground shader's mask), emission 2.4 times denser; budget stays 700 particles. Not visible in the frames: the camera stood in a dry patch of the mask.
- **Stipple:** `HlNeonHalo.shader` skips `HlClipColour` for ground-lying quads (uv fixed at the middle); hero-market-mech shows the street lobes and the red smear with the mech in frame, none eaten.
- **Histogram of the brightest 5 percent of pixels** (hue and saturation of each, JPG): hero-market 28% saturated amber/orange/red, 23% white, 49% other (pale yellow windows and warm greys); hero-market-mech the same; hero-lane 18% amber/orange/red, 77% white (windows). Mean luma 46.8 and 61.0. The target (all of the top 5% amber, orange, red or white) is not met for the market: the other half is pale yellow window light.
- **Not done:** lamps throw no extra pool on the wall beside them (the four real sodium lights are unchanged); lit window stacks are sources only through the Undercity pieces.

## Round 7 (S3)
- Hologram smear: fades in over 20 m and out to 80 m with Gaussian sides (no straight end). Warm lobes: each source has its own length (0.6 to 1.15 of the base) and strength (0.6 to 1.2), a soft head instead of a hot foot, a ripple along its length, soft Gaussian sides; the puddle mask is stronger (0.25 to 1).
- Asphalt: the Undercity luma curve takes dark and mid-dark tones a third lower; puddles (the mask over 0.5) are 30% darker, with a highlight spot under every source that shows from a steep view.
- Lamps throw a warm pool on the wall beside them (8 nearest heads, 9 m).
- The grey octagon ground plates are off (`HlNightPools.PoolsOn`): the puddle highlights replace them.
- **Play camera** (the judge): `play-03-narrow-lane.jpg` and `play-05-market-square.jpg` are the chase camera, mech in frame, tour stations 03 and 05 at night. In play-05 the lobes read as long warm smears of light running toward the lens on a dark wet road, with the hologram's red smear down the middle; in play-03 the crossing marks catch the light. Before: `../../undercity-tour-2026-11-23/B-03-narrow-lane.jpg`, `B-05-market-square.jpg`.
