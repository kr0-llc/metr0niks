# Breaker model review (tech-artist, review mode, 2026-11-13)

kr0: "improve the breaker's model if possible given what we've learned. this machine also has blender." Read-only on code. Sim untouched: `git diff -- unity/Assets/Hardlight/Sim unity/Assets/Metr0niks/Sim | sha1sum` = `da39a3ee…` (empty diff) before and after.

**Canon (binding):** `art/characters/breaker/canon/turnaround-v1.jpg` (ASSET-013); the meshes ASSET-017 (v1) and ASSET-033 (v2) are canon *as meshes*. Style: `art/style/hardlight-ink.md` (crew machines hand-made, asymmetric; Night Krew skin: graphite plates, neon in the pilot's pink or cyan).
**Evidence:** `art/hardlight/playtest/2026-11-13-breaker/breaker-vs-canon.jpg` (canon on top; below it the in-game assembly rebuilt in Blender 5.3 headless from the same GLBs, scales, yaws and uvw pivots as `TripoRig.Build`, rest pose, same five views, raw baked texture). `torso-bunker-7k-lod.jpg` shows full and decimated meshes side by side. **No Unity capture:** the Blender row shows the raw bake, not the Night Krew grade (`MechSkins.Paint`), and it is not at the game camera. That capture still needs an Editor.

## How the Breaker is built today

- **Rig:** `unity/Assets/Hardlight/Ink/Kit/Breaker.cs:36-122` is the InkPoc primitive mech, 3.7 units tall: Hips at y 1.55, thighs at ±0.48, shin and foot pivots, TorsoYaw and TorsoPitch, ArmL (minigun) and ArmR (pile bunker). The procedural walk is `LegPose` at :126 and `LateUpdate` at :133-191, with the phase integrated from velocity and the hips smoothed with SmoothDamp.
- **Spawn:** `ActorViews.cs:69-80` calls `Breaker.Build`, scales it to `MechHeight/3.7` (6.5 m at MechScale 0.65), runs `Decorate` (:85-125, primitive pauldrons, pistons and lamps), then `TripoRig.Attach`, then `ItemViews.Mount`. Render drives the rig from sim state at :193-212.
- **Meshes:** `TripoRig.cs:116-185` hides every primitive and mounts the Tripo parts:
  - v1 `breaker-torso` (14,009 tris, scale 2.24) on TorsoPitch
  - v2 `breaker-minigun-housing` (5,586) and `breaker-barrels` (2,781, spins) on the left socket
  - v1 `breaker-arm-bunker` (13,266) on the right socket
  - v2 `breaker-thigh` (5,853) and `breaker-shin` (6,081) on each leg, widened 1.3, one side mirrored

  The total is **59,510 tris** a mech, plus 7 materials per rig (`Skin()`). The pivots are the README's hand-read uvw fractions (±0.07); none of them is measured. The parts mount on `ActorLayer` (6 px line) through `TripoKit.Mount` (`TripoKit.cs:261-275`). Skin: `MechSkins` (`TripoRig.cs:283-330`), with vents from `BuildVents` (:94-113).

## Layer and proportion table (front view; canon is measured by eye on the 2400 px sheet, ±3%. H = sole to stack top)

| Layer / measure | Canon | Game (rig units, measured in Blender) | Verdict |
| --- | --- | --- | --- |
| Torso share of H | ~45%, with a grey waist band and a pink crotch plate | 53%, a ball with no waist and no pelvis (1.55-3.56 of 3.79) | gap |
| Hip joint | ~51% H, crotch plate between the thighs | Thigh tops 1.53 sit under the torso underside at 1.59 (L) and 1.74 (R): an open slot of 0.06 and 0.21 units (0.1 and 0.37 m) | **gap** |
| Leg width / gap between legs | 0.18 H / ~0.03 H | 0.14 H / 0.11 H: thin, set wide, reads as stilts | gap |
| Arm reach (lowest point) | Gun tip 0.16 H, lance tip 0.11 H (arms hang to the knee) | Bunker 0.48 H, barrels 0.64 H (arms end at the hip, gun at chest) | **gap** |
| Shoulder width | 0.65 H | 0.59 H (0.68 with the arms) | ok |
| Weapon side | Minigun on the mech's right in 4 of 5 views | Minigun on the left. Sim fires from the left arm (`RaidCombat.cs:117`) | rule, not view |
| Feet | On the ground | Soles at y -0.225 (about 0.40 m below the root; the primitive soles are at -0.27 too) | check in Editor |
| Colour | Pink and slate plates, cyan tags, pink lens | Torso and bunker are v1 pink-slate; legs, housing and barrels are v2 tan-rust. The grade remaps both to graphite, but the bakes differ in value | gap (unverified graded) |
| Back (the chase camera's view) | Pink plates, graffiti, two pink glowing vents, two stacks | Plain dark-grey dome with black ports; only the skin vent lamps | **gap** |
| Line | Ink line from the engine | ActorLayer 6 px | ok |
| Motion | (no canon movement sheet) | Phase from smoothed velocity, so plants can skate on a speed change | minor |

## Findings, ranked by look gained per cost

1. **VIEW: the open hip slot and the missing pelvis.** Canon has a waist band and a pink crotch plate. In game you can see through the hips: there is a 0.21-unit gap on the right, and `ApplyTripo` hides the primitive hip box too. Fix: in `TripoRig.Build`, mount a pelvis (reuse the primitive Hips box plus a pink-deep plate, or the BLENDER part in finding 6) and seat the thighs at the torso's measured hip points instead of the rig's `±0.48, -0.1`. Cost: 2 draws, about 0 ms. Risk: the plate clips on a full 30° swing, so check it with `rom.py`.
2. **VIEW: arm reach and pose.** The arms end at the hip; in canon they hang to the knee. Lower `SocketL/R` v from 0.58 to about 0.48, raise `HousingScale` from 1.55 to about 1.75, and give the idle a 15-20° arm droop that blends to the aim pitch when firing. The droop goes in `Breaker.LateUpdate`, whose `armPitch` is 0 at idle today. Cost: 0 ms. Risk: the bunker spike pokes into the thigh on the wind-back.
3. **BLENDER: measured joints (runbook steps 8 and 9).** Run `juggernaut/fit/example_seat.py` and `measure.py` on the torso shoulder sockets and hip plate, the thigh knee socket, the shin knee ball and the housing shoulder cap. Write `art/hardlight/meshes/breaker/breaker.rig.json` and have TripoRig read it in place of the uvw guesses (Juggernaut pattern). Then check the knee at 52° and the swing at 30° with `rom.py`. Free. Risk: the v1 parts have no clean ball and cup, so keep the fit radius tight.
4. **VIEW: proportions.** Bring the torso to about 47% of H: `TorsoScale` from 2.24 to 2.05, `ShinScale` from 0.92 to 1.02, and Hips y up to match. Width: `LegWiden` from 1.3 to 1.5, thigh x from ±0.48 to ±0.40. `ScaleFor` keeps the 6.5 m total. Free, but redo the canon comparison after (runbook step 11).
5. **VIEW: feet 0.40 m below the root.** Confirm it with a side capture at the game camera on flat ground. If it holds, add +0.225 to the Hips y (Breaker.cs:150) or offset the TripoRig root. Free.
6. **BLENDER: free mesh fixes.**
   - (a) Decimate the torso and bunker from 14k and 13k to 7k each: no visible change at 700 px (`torso-bunker-7k-lod.jpg`). That is 59.5k to 46.2k tris a mech, -22%, about 53k fewer with 4 pilots. Same method as the tick LOD script (`git show 15feb606:art/hardlight/meshes/tick-drone/fit/decimate_leg.py`; that commit is on `bosslook`, not main).
   - (b) Split the housing at its elbow (uvw 0.5, 0.25, 0.25) into an upper arm and a gun block, so finding 2's droop bends at the elbow and the gun stays level.
   - (c) Recentre each part on its measured pivot, so the uvw maths goes away.
   - (d) A simple pelvis plate cut from the torso's lower band.

   GPU ms: unmeasured.
7. **MESH: legs in the wrong material and build.** The v2 thigh and shin were drawn tan and rust (the ASSET-033 brief); canon legs are chunky pink-slate armour with pink knee pads and pink feet. Redraw both from a canon leg crop following runbook steps 5 to 11: hip ball, knee cup on the thigh, knee ball on the shin, one mirrored. Cost: about 2 × 253 = **506 CU**, plus one redraw round each (+26). Do this after findings 3 and 4, so the plan's lengths are measured.
8. **MESH or BLENDER: the back of the torso.** The chase camera sees the back most, and it is the weakest view (the r9 "dark backs" lesson again). Cheap first try, BLENDER: project the canon back view onto the torso's back UVs (camera-projection bake). It is free, but it may smear on the curves. If it smears, MESH: redraw the torso with a canon back crop as the second reference, **253 CU**. That redraw also restores the waist and crotch plate natively.
9. **VIEW, minor: plants.** Drive the gait phase from distance walked (sim positions), not smoothed velocity, as the Juggernaut's pure poses do, so feet never skate when the speed changes. `Breaker.cs:142`.
10. **Not a view fix: minigun side.** Canon puts it on the right; the sim muzzle is on the left (`RaidCombat.cs:117`), so mirroring the view would split the tracers from the gun. This is kr0's call. Proposed wording for the art director's canon note: "The in-game minigun is on the left arm; the turnaround sheet is mirrored on weapon side."

**Budget:** findings 1-6 and 9 are free. MESH 7 and 8 together are about 790 CU of the 2,240 left (cap 3,000), which leaves about 1,450.

## Plan for the architect (10 lines)

1. Slice "Breaker model pass", Hardlight. Specialists: tech-artist (build), art-director (MESH 7 and 8), critic.
2. Tech-artist, BLENDER: `art/hardlight/meshes/breaker/fit/` measures the joints into `breaker.rig.json` (finding 3).
3. Tech-artist, BLENDER: decimated torso and bunker LOD0s at 7k, the housing split at the elbow, and a pelvis plate (findings 6a, 6b, 6d).
4. Tech-artist: the canon comparison loop on those (runbook step 11). It gives the numbers for findings 2 and 4.
5. Hardlight lead (change request): TripoRig reads `breaker.rig.json`; adds the pelvis and seats the thighs; uses the new sockets, scales and leg width; adds the elbow pivot.
6. Tech-artist: `Breaker.cs` gets the idle arm droop, the foot ground offset and the distance-driven phase (findings 2, 5, 9), behind a look toggle for kr0's A/B.
7. Verifier: an Editor capture at the game camera and in the garage, before and after, with the Night Krew grade; tris and ms measured.
8. kr0 marks it. If the legs still read wrong, the art director runs MESH 7 (about 532 CU).
9. The back-projection try (finding 8). If it smears, MESH 8 (about 266 CU).
10. Minigun side (finding 10) goes to kr0 as a question on the Review Desk.

**Files to claim:**
- tech-artist: `art/hardlight/meshes/breaker/**` (new), `unity/Assets/Hardlight/Ink/Kit/Breaker.cs`, `unity/Assets/Hardlight/Resources/Meshes/breaker-*` (the new LOD and split GLBs).
- Change requests to the Hardlight lead: `TripoRig.cs` (findings 1, 2, 4, 6), `TripoKit.cs` (new part names in `files` and `Yaw`), `ActorViews.cs` (none needed unless `Decorate` is retired).
- EditMode tests: rig.json parse and seat maths, and the feet-on-ground bound.
