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
| `juggernaut-shin-short.glb` | M1 (2026-11-16): the r9 shin, shank squashed to 0.70, 0.41 torso units ball to sole instead of 0.52 | Same mount as the shin; ball centre from `rig.json` `shin-short`. Optional swap |
| `juggernaut-torso-headless.glb` + `juggernaut-head.glb` | M2 (2026-11-16): the torso with the head cut out at the collar, and the head as a 9th part | Head is a child of the torso, pivot `rig.json` `head.joints.neck`. Use these two OR `juggernaut-torso.glb`, never both |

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

## M1 and M2 for the gorilla read (2026-11-16, 0 CU)

Asked by the polish thread from `feedback/synthetic/tech-artist/2026-11-16-gorilla-read-review.md` (MESH). Both are new files beside the old ones, so they can be reverted with a file name, because kr0 has not yet said whether a 50 degree lean past canon is OK. `fit/m1_m2_split.py` makes them from the r9 parts; `fit/preview_m1_m2.py <dir> <out.glb> [lean] [head_counter]` assembles the whole boss with them. Preview: `juggernaut-m1-m2-preview.jpg` (neutral front and side, then lean 50 with the head counter-pitched 30).

- **M1 shorter shin.** `juggernaut-shin-short.glb`: the shank between the ankle (mesh y -0.20) and the underside of the knee ball (0.19) is squashed to 0.70. The foot is unchanged and the knee ball moves down rigidly, so the knee fit (ball 0.0532 in the thigh cup) is unchanged. The shin is now 0.407 torso units from ball to sole, down from 0.517 (the old README's target was 0.36; for that, use 0.55 in `m1_m2_split.py`, or the `_retired/pre-r9` shin). The boss stands at 1.61 torso heights, down from about 1.72. Mount: same `assembly.shin` and `shin_m` scale, ball_at and rotation; use the ball centre from `rig.json` `shin-short`. Re-fit the 2.5-mech height, and re-run the foot-slide budgets (the hip is lower).
- **M2 head split.** `juggernaut-head.glb` (2,205 tris) and `juggernaut-torso-headless.glb` (13,045 tris), both in the torso's own frame (no extra scale or rotation). The cut follows Tripo's own mesh shells, so no triangle is sliced. Both openings have a dark cap, and the collar ring hides the cut. Mount the head as a child of the torso with its pivot at `head.joints.neck.center` [-0.008, 0.31, 0.042]. To keep the gaze level, counter-pitch it about +X by about 0.6 x lean, capped at 30 degrees (past that the head leaves the collar). The small inner-collar shells (under 60 tris) stay with the torso, so the head has no flaps; spot-check the torso's neck band in the Editor. Critic: `feedback/synthetic/critic/2026-11-16-asset-048-m1-m2.md` (M1 ship; M2 ship after these two fixes, both done).
- **M3** (the back-hump torso redraw, about 350 CU) is not requested.

## r11: hunched torso and r10 super arm (2026-11-16)

For kr0's ASSET-048 fix mark ("The super arm looks like it is dangling instead of being held up by the body strong ... like Winston from overwatch") and the polish thread's M3. New files beside the old ones, so either can be undone by changing a file name:

- `juggernaut-torso-hump.glb` (13,585 tris): a headless hunched torso with a shoulder hump above the head line, a short deep chest, the core and an open neck collar on the front, and shoulder cups high on the hump. Frame: front +Z, height 1 torso unit, centred. Sockets are in `rig.json` `torso-hump.joints` (shoulder cups r 0.068 at [±0.356, 0.118, 0.07]; hip cups r 0.06 at [±0.13, -0.415, 0.01]; neck collar seat [0, 0.2, 0.17] facing up and forward).
- Head: the M2 `juggernaut-head.glb`, scaled 1.25, with its neck pivot at the collar seat plus [0, 0.06, 0.05]. It sits low under the hump.
- `juggernaut-r10-super-upper-arm.glb` (7,697 tris): a short massive upper arm fused under the pad, with the ball on a gunmetal stem under the pad rim. Joints are in `super-upper-arm-r10`; the long axis is the pad's dome axis.
- `assembly_r11` is the whole boss in rest pose with these parts and the M1 short shins (thigh 1.15, small arm 0.95). Preview: `art/drafts/ASSET-048/r11/juggernaut-r11-assembled-5-views.jpg` and `juggernaut-r11-assembled.glb`.
- Critic (`feedback/synthetic/critic/2026-11-16-asset-048-r11-hump-assembly.md`): ship as a direction check. The hump is a clear gain. In rest pose the super arm still hangs straight, which the pose has to fix: lean, elbow bent, knuckles forward. Open: the super shoulder pad reads large, the hump back has no panels, and the legs are light under the mass.


## r12 follow-ups and the shield (2026-11-16, polish batch)

Files sit beside r11; nothing is overwritten. Preview: `juggernaut-r12-preview.jpg` (folded front, 35 degrees, back; block check front and 35 degrees; ricochet glow on).

- **r12 parts** (`fit/r12_bulk.py`, 0 CU): `juggernaut-r12-super-upper-arm.glb` (pad dome 28% smaller), `juggernaut-r12-thigh.glb` (+30% mid radius), `juggernaut-r12-shin-short.glb` (+25% calf), `juggernaut-r12-torso-hump.glb` (back seams and a hazard band, texture only). Only vertices away from balls and cups moved, so every joint holds (`rig.json` `r12_parts`).
- **Arm alignment** (kr0: "the arm looks like it is rotated"): `assembly_r12` rolls the super upper arm 0 degrees about its axis instead of 45, so the forearm and band face straight forward. The elbow moves out, so the forearm `ball_at` changes; the forearm rotation does not.
- **Shield** (`rig.json` `shield`; read its `_how`): five plates parented under the super forearm, using `juggernaut-shield-centre.glb` once and `juggernaut-shield-side.glb` four times (outer two at scale 0.85). Each plate's pivot is its hinge knuckle, and its hinge axis is local +Z.
  - Folded: all plates lie along the forearm toward the elbow, with the eye plate on top.
  - Deploy: slide each plate by `deployed_slide_forearm`, then rotate it by `deployed_angle_deg` (-74 to -106) about +Z. The plates form one overlapping wall that covers the chest core when the forearm is raised across the chest with its band forward.
  - Glow: each plate material carries an `emissiveTexture` mask with `emissiveFactor` 0. Raise the factor toward State red on a ricochet, and the ricochet spray comes from the wall's face.
  - The polish thread owns the deploy animation, the clipping fix and the ricochet logic.
- **kr0, 2026-11-16:** keep the State eye stencil. **Open for kr0:** the pad still reads as a separate dome (critic). The striped side plates differ from canon's plain red slabs.
- **kr0, 2026-11-16: "lets keep it r12 for now."** Import `assembly_r12` and the r12 parts (not r9, r10 or r11) and the shield.
