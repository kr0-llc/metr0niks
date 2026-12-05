# Juggernaut Robot V5 (in game since 2026-12-05)

The Juggernaut boss as the game draws it by default (GDD-D268, kr0 2026-12-05: no bigger arm, keep the skull, the weak point on it). Not canon art: the canon images stay in `art/characters/juggernaut/canon/`.

| | |
| --- | --- |
| Source | kr0's human modeler, delivery "Robot V5" (character Juggernaut_V3), `~/Downloads/Robot_V5/Robot_V5.zip`, also in the Metr0niks Drive folder |
| Zip sha256 | `85bc5104e23f2e6bd081f85ffbe933fb715c311350a2fadb0cb946cd97a1793b` |
| Received | 2026-12-04 (assessed the same day: https://claude.ai/artifact/TzXHqvzVu5Y7sRvGD1Ns41) |
| Licence | **UNKNOWN**, pending the modeler. Do not ship a release build with it until kr0 has the licence |
| Built | 2026-12-05 by `build-v5.py` (Blender 5.3, headless; no script from the zip was run) |
| Output | `juggernaut-v5.glb`, 9.1 MB, sha256 `94756dead3792623069a0a13f4a8cb82046315e93ce239652c02f309f82143ec` |

## What the build does

```bash
blender -b -P art/hardlight/meshes/juggernaut-v5/build-v5.py -- "<unzipped>/Robot V5" <out dir>
```

- The clip files animate the 37 rigid parts as nodes of their own, not only through the bones (a bone-only copy leaves the arms in the T-pose). So each rigid part gets its own root bone `PART_<part name>` (e.g. `PART_JUG_CoreMoun_9031467`, the chest) and every clip is **baked per frame** from the clip file's evaluated scene: the part bones from each part's world matrix, the original 78 bones from the clip's armature (they drive the two skinned hands).
- The armature and the two skinned hands come from a clip file (`Block`): the master file's bone rests do not match the clips' bind, and its hands tear under every clip. The rigid parts come from the master in its T-pose, so the rest pose stays the T-pose.
- One skinned mesh `JuggernautV5_Body`, each rigid part on its part bone at weight 1. Two materials: `Juggernaut_PBR` (base, normal, metal-rough, emissive) and the graphite hip balls.
- Removed: the stray Icosphere and every Maya control empty (`*_CTRL`, `*_ZERO`, `*_GRP` nodes). The armature `JuggernautV5` has 115 bones: the 78 originals with their names (Maya namespace included) plus the 37 part bones.
- `clips-vs-source.png`: every clip at its middle frame, this GLB (top) against the modeler's clip file (bottom).
- Textures down from 2048 to 1024 (web size).
- Model: 1.423 units tall, soles at 0, faces +Z in Unity. Back skull (the weak point): model point (0, 1.125, -0.276) in Unity's frame, the centre of the white skull painted on the back plate (the small red lamp under it is at 1.00), on the back plate of the chest part (bone `PART_JUG_CoreMoun_9031467`). The skull is painted in the texture, not modelled.

## Clips (24 fps, in place)

Block 47 f, Charge 48, CoreOpen 55, Death 95, Enrage 63, GrabThrow 70, GroundSmash 59, HeavyPunch 47, Jump 51, Land 51, LightPunch 31, PillarSlam 71, Roar 59, RubbleHurl 71, Run 22 (loop), ShoulderBash 71, ShutOff 107, Stagger 55, Walk 38 (loop).

## Gaps (still to ask the modeler)

- **Idle**: none delivered; the game holds a pose (see the move table in `JuggernautV5View.cs`).
- **Shield plates** for the block: none; the game keeps a stand-in.
- **Opening vents** (the phase glow) and the knuckle plant: none.
- The base colour is very dark (baked shading); it needs the FLAT pass for the ink look.
- The head has a purple tint.
- The licence.

Not asked any more (GDD-D268): the bigger super-arm, removing the back skull.
