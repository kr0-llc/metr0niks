# Undercity fix 2026-11-25 (branch uclook-fix1, from origin/main c4d605bf5)

Captures: Unity 6000.6 PlayMode harness (not committed), night full, rain on, the game's own chase camera, 1280x720, raid seed fixed (PendingSeed 424242) so before and after draw the same street.

## 1. Lights vanish when the mech jumps (lights/)

Sheets: `lights/sheet-lights-market.jpg`, `lights/sheet-lights-insertion.jpg` (before left, after right; rows: mech on the ground, a real jet burst to 11 m, mech standing on a roof).

Cause (confirmed): HlInkLit's wet-street block was gated on `abs(ws.y - _HlWet.y) < 0.6` and HlLook fed `_HlWet.y` the mech's own height. A mech more than 0.6 m off the ground (jet, jump, roof) switched the whole term off for the street: lobes, puddle glints, hologram streak, lamp pools. The before jet frames show it (lobes and glints gone, only the real spill lights stay); the roof frames show the street dark.

Frames: `lights/<station>-<1ground|2jetpeak|4roof>-<before|after>.jpg`, camera and shader values in `log-before.txt` / `log-after.txt`.
Not captured: a held 10 m frame (the sim lands the mech under `Paused`), so the airborne frame is the real jet burst at 11 m.

## 2. Ground texture wrong in places (ground/)

Sheets: `ground/sheet-ground-<spot>-<day|night>.jpg` (before left, after right; rows chase camera, close, straight down) for g01 insertion, g04 market cut, g05 market square, g17 overpass, g19 megablock, g20 freight, g23 podium, g24 uplink. Frames `ground/<spot>-<time>-<view>-<before|after>.jpg`.

Found and fixed:
- Blue camouflage on the avenues, megablock, freight yard and podium approach (g19, g20, g23, g17): HlDressing.PlaceGround's grime blots carried the raw navy 3d4866 into the shader. Now drawn a few steps darker than the surface they lie on (as the repair patches already were), with a half night-street cast.
- Dark squares and lilac rectangles on the insertion street and market (g01, g04, g05): UndercityPlan ground marks (Patch, Oil, Manhole, Gutter) had authored navy and lilac colours, tested for street only at their centre, and shared a plane (y 1.03) with the sidewalk and patch decals. Now they take the street's own grey (value steps off it), the whole mark must lie on open street (MarkFits), and they lie 1.5 cm above the floor decals.
- Podium and roofs at night (g23, g24): the puddle mask (28% darker, crisp edge) on a big flat slab read as leopard spots. Above 2 m it is now 30% strength (smooth to 6 m); the street keeps today's value.
Not changed: the faint contour banding of the day wash on the podium (g24 day), crack strokes, the street puddle pattern at night. Marks and grime now differ by seed-fixed layout only: before and after share raid seed 424242.

## 3. Puddles (puddles/, branch uclook-fix2)
Sheet `puddles/sheet-puddles.jpg` (before left, after right; stations 01 and 05, night and day, chase and straight down). Puddles are fewer (about 6% of mid-street, 20% at an edge, was a fifth everywhere), larger (33 m and 14 m noises) and lighter (0.84 instead of 0.72 darkening), gathered at kerbs and wall feet by a kerb map (HlNightPools.BuildKerb: R8 texture, 1 m a texel, 6 m reach, read in HlInkLit's HlPuddleMask). Rain ripples follow the same mask (HlWeather.PuddleValue). Day is identical to before: the wet term is night-only. Crossings and low spots are not singled out (no data for them in the shader). The hologram's broken streak lives in puddles only, so it is fainter; its wide lobe is unchanged.
