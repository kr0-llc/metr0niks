# Breaker legs (ASSET-051, 2026-11-13)

New Breaker thigh and shin in the canon pink-slate look (`art/characters/breaker/canon/turnaround-v1.jpg`). They replace the tan-and-rust v2 legs (`../v2/breaker-thigh.glb`, `../v2/breaker-shin.glb`, which stay as they are until kr0 marks these). Requested by "Polish Hardlight visuals and ship to itch", inside kr0's 3,000 CU polish cap. They follow the joint rules in `../MESH-RUNBOOK.md`. Canon since 2026-11-21 (kr0 kept r5).

| File | Part | Joints | Tris | Ref asset (r2) | Mesh asset |
| --- | --- | --- | --- | --- | --- |
| `breaker-thigh.glb` | Thigh: slate plates, pink front panel, pink and mint spray | hip ball on top, knee cup at the bottom (it opens to the outer side) | 5,959 | asset_tmp4Moc7db8WhbZFfEore7tu | asset_8Vmg8hzvv8zju3mr6egxxsgi |
| `breaker-pelvis.glb` | Pelvis (r3, 2026-11-16): slate hip block with a pink front plate, the missing piece between the torso's flat plate and the legs | two hip cups, one each side, for the thigh balls | 6,218 | asset_RJ42FN57oQupEo76UkRgbEc4 (`breaker-pelvis-ref.jpg`) | asset_cP6uc1XfgKG6YCgjD8857Xjj |
| `breaker-shin.glb` | Shin and boot: pink knee cap, pink toe cap | knee ball on top | 5,736 | asset_hiXjuVPeyvqmiRD3MFUFeT3R | asset_yDtubFGUPmwsUHqSGi2MBBkJ |

Each part has a `-ref.jpg` (the image Tripo saw) and a `-thumb.jpg` (front, side and three-quarter, flat light). `breaker-leg-vs-canon.jpg` shows the assembled right leg under the canon sheet.

`breaker-legs.rig.json` (read `_how`) holds:
- the measured ball and cup of each part, in each glb's frame. The front faces -X, so yaw both parts +90° to face +Z.
- the straight-leg assembly in torso units, 0.45 per part. Mirror on X for the left leg.

Knee fit: ball 0.0475 against cup 0.0385 (ratio 1.23).

Critic (`feedback/synthetic/critic/2026-11-13-asset-051-breaker-legs.md`): ship over the old legs; the knee is "watch". Open points:
- The ball sits a little off the cup centre.
- Tripo added a ring recess on the back of the thigh and a crack at the heel.
- The thigh reads about 20% heavier than the shin, the reverse of canon.
- Test the knee bend from 0 to 90 degrees for collisions.

Spend: 52 CU of images (2 rounds) and 480 CU of meshes; r3 pelvis 13 CU ref and 240 CU mesh.

**Assembled preview (r3).** kr0 marked ASSET-051 fix on 2026-11-15: the torso had no hips to connect to, and reviews should show the whole mech. `assemble-preview.py` (trimesh; reads the meshes next to it, writes `$OUT`) puts torso, both arms, pelvis and both legs together; the output is the canon `art/characters/breaker/canon/assembled-r5.glb` (textures cut to 512 px for review) and `assembled-r5-4-views.jpg`. Assembled height is 2.11 torso units. After the critic (`feedback/synthetic/critic/2026-11-16-asset-051-breaker-assembled.md`) the preview widens the pelvis 1.2x, thickens the thigh and shin 1.18x (canon legs are heavier), sinks the pelvis 0.05 into the torso to close the waist gap, and pitches both arms 25 degrees down so the weapons hang as in canon. The arms are on the README u,v,w pivots, so they are approximate.

**Centreline (2026-11-16).** kr0 marked the assembly askew. The torso mesh sat 5 degrees off its own mirror plane, and the feet splayed 41 degrees out. `assemble-preview.py` now yaws the torso +5 degrees and each leg -41 degrees about its hip (`breaker-legs.rig.json` `centreline`), so the torso, pelvis and feet share one centreline. Unity mounts should use the same two yaws.

**Waist seat (2026-11-20, r5).** kr0 marked r4: the torso and pelvis were out of line. The torso mesh's waist is not centred on its own bounds (0.075 to the model's left, 0.1 in front of the pelvis plate), and its back skirt floated over the plate. `assemble-preview.py` now measures the waist and the plate and moves the upper body (torso and both arms) by (-0.074, -0.1, -0.101) torso units so the waist sits square on the pelvis and beds 0.1 in (`breaker-legs.rig.json` `waist_seat`). Rendered in Blender (orthographic, unlit texture): `art/characters/breaker/canon/assembled-r5-4-views.jpg` and `assembled-r5.glb` (canon, kr0 keep 2026-11-21). Unity mounts should use the same torso-to-pelvis offset.

**In the game (2026-11-21, kr0 keep).** `export-unity.py` bakes the pelvis, right thigh and right shin of the r5 assembly into `breaker-r5-pelvis.glb`, `breaker-r5-thigh.glb`, `breaker-r5-shin.glb` (torso units, each about its own pivot: pelvis about the torso's bounds point (0.5, 0, 0.5), thigh about its hip ball, shin about its knee ball; the left leg is the right mirrored) and writes the pivots to `breaker-r5.unity.json`. Unity copies sit in `unity/Assets/Hardlight/Art/Meshes/`; `TripoRig.R5` holds the same numbers (glTF X flipped), yaws the torso -5 degrees about Unity's Y, keeps the legs centred under the rig and moves the torso onto the pelvis, sets the rig's hip, knee and ankle pivots and `Breaker.HipHeight` (1.92 rig units). The whole mech is 2.013 torso units, 4.05 rig units (`ActorViews.BreakerHeight`), so in a raid it keeps `MechHeight`. Re-run `python3 export-unity.py .` and copy the three GLBs if the assembly changes, then Hardlight > Build > Rebuild Mesh Refs.

**Proportions r6 (2026-11-21, for kr0's review).** kr0: ours reads 'a bit chunky' next to the concept. Measured at equal height: the torso and leg split matches (about 45 and 55%), but the shins were half the concept's girth, the feet small, the arms and weapons far too small (the concept's minigun reaches the knee), and the torso a little wide and deep. r6 only rescales parts: `TW=0.9 TD=0.9 AS=1.7 AP=35 TG=1.25 SG=1.7 PW=1.2 OUT=... python3 assemble-preview.py` (new env knobs: torso width and depth, arm scale, thigh and shin girth). `art/drafts/ASSET-051/r6/canon-vs-r5-r6.jpg` shows canon, r5 and r6 at equal height. **kr0 kept r6 (2026-11-21)**: the script defaults are now r6, the `breaker-r5-*.glb` exports carry the r6 girth (names kept), and `TripoRig.R5` slims the torso (`TorsoWidth` 0.9) and scales the arms and weapons (`ArmScale` 1.7). The game's arms keep their aiming pose, so the bigger weapons point forward rather than hang as in the sheet. Canon: `art/characters/breaker/canon/assembled-r6-*`.

**Quality pass (2026-11-21, kr0 notes on the parts sheet).** In the game only (`TripoRig`, no mesh re-export): the torso wears a mirrored pauldron over the minigun (the mesh had a socket ring there), the minigun arm's own shoulder plate is cut off and the arm hangs under the pauldron, and each knee and hip gets a dark axle drum so a stride no longer opens a gap. Before and after: `art/hardlight/playtest/2026-11-21-breaker-quality/`.
