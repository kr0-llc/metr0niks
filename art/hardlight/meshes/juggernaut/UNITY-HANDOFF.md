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

## Super arm bend range (measured 2026-11-13, `fit/rom.py`)

In game, the block bends the super shoulder about 55° and the elbow about 40°, and the slam bends the shoulder about 150°, so the pad clips. `rom.py` measures how much of the arm enters the torso per pose. It works in torso units (torso height = 1) and counts only arm vertices that are outside the torso at rest.

| Pose | As built (ball 4.5 radii, about 0.22, deep) | Pivot at the cup mouth (0.20 outward) |
| --- | --- | --- |
| Lope ±10° | 4% of the pad, deepest 0.11 | 0.1%, deepest 0.01 |
| Block: flex 55, yaw ±30, elbow 40 | 13 to 17%, deepest 0.13 | 1 to 2%, deepest 0.04 |
| Slam: flex 150, elbow 20 | 11%, deepest 0.09 | 2%, deepest 0.03 |

The forearm never enters the torso in any of these poses.

**Suggested fix, no credits.** Keep the deep seat at rest so it still looks like canon. As the arm lifts, slide the super shoulder pivot outward along the shoulder cup axis, for example `offset = 0.20 * max(spread, raise)` in torso units. The shoulder pops out the way a mech's would. The axis is `torso.shoulder_r_cup.axis`, which is [-0.918, 0.089, 0.387] in glTF; flip x for Unity. At the cup mouth the pad stands a little off the torso, but only during the block and the slam.

**If that is not enough, fix the art:**
- Redraw the torso with a lower or recessed shoulder top under the pad (about 13 + 240 CU).
- Or shorten the upper arm's stem. This helps less: the pad overlaps the torso at rest, so it still sweeps through it on 5 to 16% of its surface.

The elbow at 40° (forearm lid against the upper arm) is not measured yet.

## r9 polish pass (2026-11-13)

`juggernaut-super-upper-arm.glb`, `juggernaut-super-forearm.glb` and `juggernaut-shin.glb` are new meshes. Re-read their `joints` and `assembly` entries in `juggernaut.rig.json`. Their pivots and scales changed:
- Shin: about 0.52 torso heights long, up from 0.36, so the legs and the whole boss are taller. Re-fit the 2.5-mech height.
- Super forearm: rolled 180 degrees so the band and fist face front; the roll is already in its `rotation`.
- Radius ratios: shoulder 1.00, elbow 0.84, knee 0.83.
- Still dark on the back: the pad's back and side, and the forearm's back. Shader or texture notes are in the critic report.

## Gorilla gait reach (2026-11-14, `fit/reach.py`)

Shares of total height (top of torso to the lowest sole, 1.72 torso units). The super fist hangs 16.9% up at rest.

| Pose | Fist gap to ground |
| --- | --- |
| Lean 25°, shoulder at cup mouth | 13.5% |
| Lean 30°, shoulder at cup mouth | 12.2% |
| Lean 35°, shoulder at cup mouth | 10.6% |
| Lean 35°, mouth, hip/knee bend 30° | 4.3% |
| Lean 35°, mouth, bend 30°, forearm scale ×1.10 (kmul 0.95 → 1.045) | 0.1% (touches) |
| Lean 35°, mouth, bend 40°, forearm as built | touches (-0.5%) |

Leaning about the hips barely lowers the shoulder, so the lean alone never reaches the ground. A three-point knuckle lope needs a crouch of 30 to 40 degrees at hip and knee, plus either a 10% longer super forearm in the rig or the deeper crouch. Both are rig changes, not redraws. The small arm already ends in an open hand: use it to grab drones out of the air. Its tip sits 33 to 39% up, so it is a grabbing arm, not a walking arm.
