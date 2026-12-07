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
| Output | `juggernaut-v5.glb`, 9.3 MB, sha256 `98f3e7b44332939bd7b7b32a5e52e207b86986c5326d363ff518f2c02811de3e` |

## What the build does

```bash
blender -b -P art/hardlight/meshes/juggernaut-v5/build-v5.py -- "<unzipped>/Robot V5" <out dir> <path>/Juggernaut_V3_Idle_Maya.glb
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

Block 47 f, Charge 48, CoreOpen 55, Death 95, Enrage 63, GrabThrow 70, GroundSmash 59, HeavyPunch 47, Idle 96 (loop, 4.0 s), Jump 51, Land 51, LightPunch 31, PillarSlam 71, Roar 59, RubbleHurl 71, Run 22 (loop), ShoulderBash 71, ShutOff 107, Stagger 55, Walk 38 (loop).

Idle check (2026-12-05): against the modeler's Idle file the body's box matches at 0, 25, 50, 75 and 100% of the clip and the claws within 0.0006 units; first and last frames are identical (a clean loop); the largest step of any vertex between frames is 0.0047 units (no pop); both feet stay put and the soles at 0. `captures/idle-vs-source.png` (ours left, the modeler's right), in game `captures/idle-front.jpg` and `idle-side.jpg`.

## Gaps (still to ask the modeler)

- ~~Idle~~: delivered 2026-12-04 (`Robot_V5_clips_GLB.zip`), in game since 2026-12-05.
- **Gallop, Leap**: not produced (the zip's README). **Land**: the zip's Land is the same pre-smoothing export; the smoothed Land (v008) waits on the modeler's sign-off.
- **Shield plates** for the block: none; the game keeps a stand-in.
- **Opening vents** (the phase glow) and the knuckle plant: none.
- The base colour is very dark (baked shading); it needs the FLAT pass for the ink look.
- The head has a purple tint.
- ~~The licence~~: kr0 has it (2026-12-06); Stumoya is credited.

Not asked any more (GDD-D268): the bigger super-arm, removing the back skull.
