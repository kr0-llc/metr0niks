# Breaker model quality pass (2026-11-21)

kr0's notes on the r6 Breaker (`feedback/human/2026-11-21-breaker-parts-sheet-notes.md`): the shoulder did not match the concept (`art/characters/breaker/canon/turnaround-v1.jpg`), and the knee and hip joints were misaligned and overlapped oddly. r6 proportions are unchanged. Views only (`TripoRig`), no `Sim/` change.

| File | What |
| --- | --- |
| `before-after.jpg` | Concept, before and after at equal height: front, three-quarter, shoulders, a mid stride from the side, the knees in stride |
| `before-probe.jpg`, `after-probe.jpg` | Rest pose: front, three-quarter, side (minigun), back; shoulder close-ups; hip and knee close-ups without the arms |
| `web-garage-front.jpg`, `web-garage-back.jpg`, `web-raid-chase.jpg` | The release WebGL build of d7b36c5b (built with `tools/web/build.sh`, served locally): the garage turntable front and back, and the raid's chase camera at the drop |
| `before-stride.jpg`, `after-stride.jpg` | The same with the left leg forward and its knee bent 52 degrees (the walk cycle's deepest bend) |

Captured with `BreakerProbe` (Hardlight > Capture > Breaker probe, or `Hardlight.Runtime.BreakerProbe.Capture(path, 600, stride)` by eval). The garage and raid mechs are built by the same `TripoRig`, so they wear the same fix.

What changed:
- **Shoulder.** The torso mesh had a big rounded pauldron only over the bunker arm; over the minigun it had an open socket ring, and the minigun arm brought its own square plate and disc, which stuck out sideways. The concept has a pauldron on both shoulders. `TripoRig.MirrorPauldron` drops the ring and mirrors the pauldron across the torso's own mirror plane (mesh z -0.082, found from its paired vents and lamps); `GunShoulderCutY` cuts the arm's plate and disc off; `R5.SocketL` and `R5.MinigunPivot` hang the arm from under the new pauldron, like the bunker arm on the other side.
- **Knee and hip.** The kept thigh and shin only overlap about 0.1 torso units at the knee, so a stride opened a gap and the parts looked unconnected. Each knee now has a ribbed dark axle drum with a capped outer end, and each hip a drum tucked toward the pelvis, on the rig's own pivots, as in the concept's mechanical knee (`KneeDrum`, `HipDrum`).

Left for later: a few ragged triangles of the cut arm show at the top of the minigun arm from a high three-quarter view; the item meshes and item art are untouched.
