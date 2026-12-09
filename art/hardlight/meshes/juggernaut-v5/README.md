# Juggernaut Robot V5 (in game since 2026-12-05)

The Juggernaut boss as the game draws it by default (GDD-D268, kr0 2026-12-05: no bigger arm, keep the skull, the weak point on it). Not canon art: the canon images stay in `art/characters/juggernaut/canon/`.

| | |
| --- | --- |
| Source | kr0's human modeler, delivery "Robot V5" (character Juggernaut_V3), `~/Downloads/Robot_V5/Robot_V5.zip`, also in the Metr0niks Drive folder |
| Zip sha256 | `85bc5104e23f2e6bd081f85ffbe933fb715c311350a2fadb0cb946cd97a1793b` |
| Received | 2026-12-04 (assessed the same day: https://claude.ai/artifact/TzXHqvzVu5Y7sRvGD1Ns41) |
| Idle | `Robot_V5_clips_GLB.zip` (20 clips, packed 2026-12-04): only `Juggernaut_V3_Idle_Maya.glb` is new, sha256 `4c8e8cf4546c79858e391be6d5ba2e1c87007a456a0f7e560f0d66dc92077328`; the other 19 are byte-identical to `Robot_V5.zip`'s (checked 2026-12-05) |
| Licence | kr0 holds it (2026-12-06). Condition: the modeler, Stumoya, is on the credits (in-game roll and the landing credits page) |
| Built | 2026-12-05 by `build-v5.py` (Blender 5.3, headless; no script from the zip was run), rebuilt the same day with the Idle |
| Output | `juggernaut-v5.glb`, 9.4 MB, sha256 `a2898ea6c074d897d1eb209d0b1d142d435fd1c38fe0b444b44412b520c4a011` (21 clips, 2026-12-07; the 20-clip build was `98f3e7b4…`) |

## What the build does

```bash
blender -b -P art/hardlight/meshes/juggernaut-v5/build-v5.py -- "<unzipped>/Robot V5" <out dir> <path>/Juggernaut_V3_Idle_Maya.glb \
  "Run16=<zip>/New_Run_16f/juggernaut_goofy_gallop_16f.fbx" "SumoBlock=<zip>/SumoBlock_PlasmaShield/Juggernaut_SumoBlock_PlasmaShield_60f.fbx"
```

Clip files after the out dir come from another Maya export (the Idle): clean names, no namespace, a different joint order, and their own bind on 20 joints (the IK helpers, the legs, neck and head). The build maps each name onto ours exactly (our names are the namespaced ones cut to Blender's 63 characters: the first 55, `_`, then the first 7 hex of the sha1 of the full name), keeps the skin transform (pose x bind inverse) on our bind, and moves the parts by world matrix as before (the Idle's part meshes are the master's geometry). The Idle has no hip balls: they ride the thighs.

- The clip files animate the 37 rigid parts as nodes of their own, not only through the bones (a bone-only copy leaves the arms in the T-pose). So each rigid part gets its own root bone `PART_<part name>` (e.g. `PART_JUG_CoreMoun_9031467`, the chest) and every clip is **baked per frame** from the clip file's evaluated scene: the part bones from each part's world matrix, the original 78 bones from the clip's armature (they drive the two skinned hands).
- The armature and the two skinned hands come from a clip file (`Block`): the master file's bone rests do not match the clips' bind, and its hands tear under every clip. The rigid parts come from the master in its T-pose, so the rest pose stays the T-pose.
- One skinned mesh `JuggernautV5_Body`, each rigid part on its part bone at weight 1. Two materials: `Juggernaut_PBR` (base, normal, metal-rough, emissive) and the graphite hip balls.
- Removed: the stray Icosphere and every Maya control empty (`*_CTRL`, `*_ZERO`, `*_GRP` nodes). The armature `JuggernautV5` has 115 bones: the 78 originals with their names (Maya namespace included) plus the 37 part bones.
- `clips-vs-source.png`: every clip at its middle frame, this GLB (top) against the modeler's clip file (bottom).
- Textures down from 2048 to 1024 (web size).
- Model: 1.423 units tall, soles at 0, faces +Z in Unity. Back skull (the weak point): model point (0, 1.125, -0.276) in Unity's frame, the centre of the white skull painted on the back plate (the small red lamp under it is at 1.00), on the back plate of the chest part (bone `PART_JUG_CoreMoun_9031467`). The skull is painted in the texture, not modelled.

## Clips (24 fps, in place)

Block 47 f, Charge 48, CoreOpen 55, Death 95, Enrage 63, Gallop 18 (loop, ours), GrabThrow 70, GroundSmash 59, HeavyPunch 47, Idle 96 (loop, 4.0 s), Jump 51, Land 51, LightPunch 31, PillarSlam 71, Roar 59, RubbleHurl 71, Run 22 (loop), ShoulderBash 71, ShutOff 107, Stagger 55, Walk 38 (loop).

Idle check (2026-12-05): against the modeler's Idle file the body's box matches at 0, 25, 50, 75 and 100% of the clip and the claws within 0.0006 units; first and last frames are identical (a clean loop); the largest step of any vertex between frames is 0.0047 units (no pop); both feet stay put and the soles at 0. `captures/idle-vs-source.png` (ours left, the modeler's right), in game `captures/idle-front.jpg` and `idle-side.jpg`.

## Gallop (ours, 2026-12-07, kr0 report e726febb)

The modeler delivered no Gallop, so `gallop-v5.py` generates one and `build-v5.py` adds it to the GLB (21 clips; the other 20 are byte-identical in the GLB's sampled data to the 20-clip build, checked channel by channel; two builds give the same file). It is **ours, not the modeler's**. A two-arm knuckle gallop (canon `anim-lope-v1` read for the V5's two equal arms): torso pitched about 45 degrees (pelvis 22 +- 8, chest 23 +- 4 on top), both hands reach and plant the knuckles (claws curled into a fist, palm back), the body vaults over them while the legs gather and push, a short flight, the head counter-pitched to look forward. 18 frames at 24 fps (0.75 s), keys 0..18 with the last equal to the first, in place, its ground speed 8.4 m/s at the boss's 16.25 m (RunRef).

How: each of the 37 parts rides one joint at an offset constant across the modeler's 19 clips (measured at build, the Idle left out for its own bind; the two waist skirts hinge, so they take a third of the thigh's swing). The script poses the parts with two-bone IK on the arm and leg pivots about the hinge axes the modeler's clips use, derives every joint from its part, then a contact pass reads the evaluated mesh: planted knuckles and soles at y = 0 (0.00 drift along the ground track; the feet roll onto the toe cap over the heel peel), swinging ones at least 2 units clear. `captures/gallop-contact.png`: 8 frames, profile and three-quarter; in game `captures/gallop-side.jpg`, `gallop-3q.jpg`, `charge.jpg`, `gallop-strip.jpg`.

## Arm shield (ours, 2026-12-07, kr0 report a418c332)

The block's shield is **ours, built in code** (`unity/Assets/Hardlight/Runtime/EnemyViews/JuggernautV5Shield.cs`, InkKit boxes, no art spend), a stand-in until the modeler delivers shield plates. It rides the guard (left) forearm's part bone: folded, a graphite rail on the forearm's outer side with five red staves stacked on it, telescoped; on the 0.5 s tell the stack swings forward over the claw on two struts and stands up, the centre stave telescopes, the inner pair then the outer pair slide out with an overshoot and the wall snaps (a scale kick and a flash of the State red trim); the hold is a curved tower wall about 9.7 m wide and 8.4 m tall in front of the claw, turned 28 degrees across the body and kept level with the boss's facing; a ricochet block lights the face panels State red and pulses them on each reflected bolt (steady under reduced effects); the drop folds it back into the rail in 0.2 s, so the weak point reads at once. The modeler's Block clip holds the guard forearm pointing forward with the claw 5 m ahead of the chest, so the wall stands just ahead of the claw (0.4 m clear; `JuggernautV5ViewTests` checks no body vertex is inside a stave through the hold). The old chest stand-in still shows on a build with no Block clip, and the r12 body keeps its own five plates.

Captures: `captures/shield-block.mp4` (13.4 s, 1280x720, 30 fps, H.264, no audio: idle, the tell at a third speed, the hold orbiting to the side, the drop with the weak point and WEAK POINT!, a ricochet block with three reflected sprays, its drop) and `captures/shield-block-contact.jpg`; stills `captures/shield-*.jpg`, `captures/weak-point-open-front.jpg`, `weak-point-open-back.jpg`. Made by the PlayMode harness `Tests/PlayMode/JuggernautShieldCapture.cs` (env `SHIELD_OUT`; `npm run utest -- --class JuggernautShieldCapture --playmode`), stitched with ffmpeg.

## Run16, SumoBlock and the dome (delivery 2026-12-07, in game 2026-12-09)

`Juggernaut_New_Run_And_SumoBlock_Shield_Delivery.zip` (kr0 2026-12-07): two Maya FBX clips on this rig (all 78 bones by name; the block adds `CoreShield_JNT`, `L/R_HandPlasma_JNT` and a plasma dome, rim, flash and palm balls as translucent cyan meshes). Review: https://claude.ai/artifact/PBUxWr7scXbwzkgaghqdbQ. `build-v5.py` bakes an FBX clip given as `Name=path.fbx` after the out dir (world skin transform onto our bind, parts by world location and rotation, hip balls ride the thighs, a `Run*` name closes the loop on its first frame). The GLB has 23 clips since 2026-12-09; after a rebuild run Hardlight > Build > Rebuild Juggernaut V5 Refs (`HlMeshRefsBuilder.RebuildJuggernautV5`) so the player build lists the new clips.

kr0 2026-12-09 ("add the funny run", "make a gallop animation", "for the dome a government slogan or ad surface", "a forcefield colour, not straight up red"):

- **Run16** (the funny run) plays on the **charge**, at the charge speed over its own 18 m/s ground speed. Dev `jug charge gallop` puts the gallop back on the charge.
- **Gallop** (ours, `gallop-v5.py`) plays on the hunt over 7 m/s. Reworked 2026-12-09: closed fists (each finger curled 80 to 86, 95 and 55 degrees at its three knuckles), the thumb aimed along the curled index finger's side so it stays off the ground, the fist turning 70 % of the way to the shoulder-to-knuckle line (the wrist kept near straight like a gorilla's) and a soft arm swing. Second pass the same day (kr0: "the arms look weird and sort of flip out"): the elbow's flex side was picked from the rest pose, which is too straight to tell (2 degrees), and came out backwards, so the elbows bent forward and inward and snapped from locked straight to 90 degrees at lift-off. `ARM_FLEX` now sets the side (elbows bend back and 20 degrees out); the posture is lower so the planted arm keeps about 20 degrees of bend and the swing peaks near 63; the fist follows the forearm's own line; the ground correction eases through the swing and settles over seven rounds (knuckles on the floor to 0.01 units). Captures `captures/gallop-2026-12-09.gif` (side and three-quarter) and `gallop-2026-12-09-ingame.mp4`.
- **SumoBlock** plays on the block: the tell 0 to 0.27 (arms up), the hold 0.27 to 0.73 (braced). The modeler's cyan dome is not baked: ours is `JuggernautV5Dome` with the shader `Hardlight/JugDome`, a 120 degree band in front of the boss (the block's real cover), State violet (off the crew's cyan, Krew pink and the boss's red), a ricochet block runs hot in sodium amber, and a State slogan from `SignWords` (SMILE, YOU ARE SAFE · UNITY IS MANDATORY, both proposed lines) scrolls round its outside in block letters. It grows from the floor over the tell and folds in 0.2 s. Dev `jug block plates` brings back the Block clip and our arm shield.
- Captures: `captures/dome-gallop-run.mp4` (17 s, 960x540: the arm-shield sequence now with the dome, then 2 s of the gallop and 2 s of the funny charge) and `captures/dome-*.jpg`.

## Gaps (still to ask the modeler)

- ~~Idle~~: delivered 2026-12-04 (`Robot_V5_clips_GLB.zip`), in game since 2026-12-05.
- ~~Gallop~~: ours since 2026-12-07 (above). **Leap**: not produced (the zip's README). **Land**: the zip's Land is the same pre-smoothing export; the smoothed Land (v008) waits on the modeler's sign-off.
- **Shield plates** for the block: none; the dome (above) is the default, our arm shield is `jug block plates`.
- **Opening vents** (the phase glow) and the knuckle plant: none.
- The base colour is very dark (baked shading); it needs the FLAT pass for the ink look.
- The head has a purple tint.
- ~~The licence~~: kr0 has it (2026-12-06); Stumoya is credited.

Not asked any more (GDD-D268): the bigger super-arm, removing the back skull.
