# S3 closing set (branch uclook-s3-close, built on main with round 9)

Frames: play-02, play-03, play-05 at night (chase camera, mech in frame). `before-*` were re-rendered from current main with the same harness (main's older frames in round4 predate S5/S6/S7 changes to the road), then the hero poses.

## What this set contains
- **Smaller, darker puddle mask** (`HlPuddleVal` in `HlInkLit`, twinned by `HlWeather.PuddleNoise`): a fine noise (2 to 8 m) under the coarse one, threshold 0.66, about a fifth of the road; a puddle's interior is 28% darker than the asphalt (`c *= 0.72`), no pale fill and no sheen.
- **Source fix** (`HlNightPools`): shop fronts, market stalls, lamp heads and signs are added as wet sources BEFORE the ground-plate cell dedupe, which used to drop any source standing in a cell a sign had taken.
- **Hologram red:** main's round 9 smear on the road and on plaza-facing walls is unchanged outside puddles (its wide lobe now carries a fixed 0.3 factor where it had `lerp(0.3, 1.0, puddle)`, which with the smaller puddles would have been a solid red fill). Inside a puddle a narrow broken streak toward the camera is added by `LookProfile.WetHolo` (default 1; 0 leaves only the smear). Play-05 still shows the red from the hologram (the red patches by the mech and up the street).
- **Rim** `LookProfile.WetRim`, default 0 (off): a thin irregular highlight on one puddle in four, off in this set.
- Left OUT: the damp-road darkening and blue lean, the 48-source raise, the spill strength changes, the sources' diagnostics.

## Road colour, measured
Mean RGB of bare road patches in play-02, main vs this set (60 x 60 px, no puddle, no source near): (100,760) main (27,39,40), close (27,39,40); (560,820) main (20,32,35), close (19,32,35); (60,520) main (30,42,42), close (29,41,42). Equal to within 1 on a channel. The olive of the earlier rounds was not in current main's road either: current main already renders the road as (27,39,40), greener than round 9's frames, because of changes from other streams (S5 ground and S7 markings) after round 9; none of it is in this set.

## Left for review (kr0)
- The road colour on main is now green-grey, not round 9's blue-grey (S5's ground base colour: `HlPalette.cs` 3d3f5e, `BoardPalette.cs` 4a4656, `HlLook.FlatShadowTint`).
- Puddles gather by chance, not along kerbs, crossings, patches or manholes (the shader has no map of them).
- The right-hand shops of play-02 spill little (their mouths are behind the camera cone in that frame).
- Lit window stacks are not wet sources (only signs, mouths, stalls, lamps, lit pieces).
- No wall pool is cast by shop windows, only by lamps.
- The day road is still violet-grey (S5, base colour).
