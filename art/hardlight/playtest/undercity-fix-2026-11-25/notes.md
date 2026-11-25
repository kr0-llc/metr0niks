# Undercity fix 2026-11-25 (branch uclook-fix1, from origin/main c4d605bf5)

Captures: Unity 6000.6 PlayMode harness (not committed), night full, rain on, the game's own chase camera, 1280x720, raid seed fixed (PendingSeed 424242) so before and after draw the same street.

## 1. Lights vanish when the mech jumps (lights/)

Sheets: `lights/sheet-lights-market.jpg`, `lights/sheet-lights-insertion.jpg` (before left, after right; rows: mech on the ground, a real jet burst to 11 m, mech standing on a roof).

Cause (confirmed): HlInkLit's wet-street block was gated on `abs(ws.y - _HlWet.y) < 0.6` and HlLook fed `_HlWet.y` the mech's own height. A mech more than 0.6 m off the ground (jet, jump, roof) switched the whole term off for the street: lobes, puddle glints, hologram streak, lamp pools. The before jet frames show it (lobes and glints gone, only the real spill lights stay); the roof frames show the street dark.

Frames: `lights/<station>-<1ground|2jetpeak|4roof>-<before|after>.jpg`, camera and shader values in `log-before.txt` / `log-after.txt`.
Not captured: a held 10 m frame (the sim lands the mech under `Paused`), so the airborne frame is the real jet burst at 11 m.
