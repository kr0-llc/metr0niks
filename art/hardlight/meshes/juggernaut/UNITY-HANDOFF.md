# Juggernaut meshes: Unity import hand-off

For the thread that owns `EnemyView*`, `TripoKit`, `TripoRig` and `RaidBoss.cs`. kr0, 2026-11-13: "let's put it into the game already we will iterate on quality later".

## Parts (this folder)

| File | Part | Notes |
| --- | --- | --- |
| `juggernaut-torso.glb` | Torso and head | 2 shoulder cups, 2 hip cups. The root |
| `juggernaut-super-upper-arm.glb` | Right (super) upper arm with the dome pad | Child of the torso, right shoulder |
| `juggernaut-super-forearm.glb` | Super forearm and fist | Child of the super upper arm, elbow |
| `juggernaut-small-arm.glb` | Left arm, one piece | Child of the torso, left shoulder |
| `juggernaut-thigh.glb` | Thigh | Child of the torso; mirror on X for the left leg |
| `juggernaut-shin.glb` | Shin and foot | Child of the thigh; mirror on X for the left leg |

Each Tripo part comes out about 1 unit long. Load through glTF so the scene node transform is applied.

## Rig

`juggernaut.rig.json` (read `_how` first):

- `<part>.joints`: the measured ball centre and radius, and the cup `seat` (where the child's ball centre goes), `mouth` and outward `axis`, in that glb's scene frame (+Y up, +Z front).
- `assembly.<part>`: the A-pose in torso units (torso height = 1): `scale`, `ball_at` (ball centre in the torso frame), `rotation` (quaternion xyzw about the ball centre), `mirror_x`.
- Put each limb's pivot at its ball centre.

Height: the boss stands about 2.5 mech heights (RaidBoss.cs uses 2.5 x the 8 m mech); scale the torso to fit.

## Limits and known faults

- Bend ranges (critic): keep the elbow, the knees and the super shoulder to a few degrees, or plates collide. The super shoulder ball sits 4.5 ball radii deep on purpose.
- Textures for the later quality pass: the dome pad is dark, and the forearm hazard band shows no yellow. Ink outlines come from the shader.

## Animation

Three-point lope and the slam: canon `art/characters/juggernaut/canon/anim-lope-v1.jpg`, `anim-fight-v1.jpg`. Previews here: `juggernaut-assembled-preview.jpg`, `juggernaut-vs-canon.jpg`.

Tick drone meshes (canon) are in `art/hardlight/meshes/tick-drone/` with their own README.

Joint problems in Unity go back to the "Create Juggernaut concept art and model" thread, which can re-measure or re-seat a part.
