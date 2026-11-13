# Breaker legs (ASSET-051, 2026-11-13)

New Breaker thigh and shin in the canon pink-slate look (`art/characters/breaker/canon/turnaround-v1.jpg`). They replace the tan-and-rust v2 legs (`../v2/breaker-thigh.glb`, `../v2/breaker-shin.glb`, which stay as they are until kr0 marks these). Requested by "Polish Hardlight visuals and ship to itch", inside kr0's 3,000 CU polish cap. They follow the joint rules in `../MESH-RUNBOOK.md`. Drafts until kr0 marks them on the Review Desk.

| File | Part | Joints | Tris | Ref asset (r2) | Mesh asset |
| --- | --- | --- | --- | --- | --- |
| `breaker-thigh.glb` | Thigh: slate plates, pink front panel, pink and mint spray | hip ball on top, knee cup at the bottom (it opens to the outer side) | 5,959 | asset_tmp4Moc7db8WhbZFfEore7tu | asset_8Vmg8hzvv8zju3mr6egxxsgi |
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

Spend: 52 CU of images (2 rounds) and 480 CU of meshes.
