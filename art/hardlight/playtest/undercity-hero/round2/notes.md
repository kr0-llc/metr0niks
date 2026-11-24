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
