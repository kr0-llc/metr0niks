# V3 round 2: grounded props and the Undercity floor (2026-11-22)

kr0's web report `20261118202128-ef6d39ef` (triage `feedback/human/web/2026-11-22-triage.md` row V3): "props and boxes float in the air; buildings should be coherent; the floor is monotone and messy".

All captures: the district worktree Editor, look shader FLAT, audio muted, `seed 4; restart` (First Light, level 1), `god on; freeze on; photo on`, chase camera at the game camera (rest pitch 12) unless noted, 1280 x 720. Each pose: **before** is `look ucfloor off` with the new ground pass off (`HlDressing.GroundPass = false`, today's main); **after** is both on.

| File | Pose |
| --- | --- |
| `wave1-street-{before,after}.png` | `tp 42 272`, yaw 150, pitch 12: the wave-1 street |
| `wave1-floor-{before,after}.png` | same spot, pitch 38: the street floor from above (sidewalk band, kerb, drains, crossing, centre line) |
| `insertion-street-{before,after}.png` | `tp 24 278`, yaw 90, pitch 12: the insertion street |
| `roof-level-{before,after}.png` | on the roof at 42 264 (the nearest flat roof 14 to 30 m up), yaw 150: roof clutter, kit pieces and the roofline |
| `roof-far-{before,after}.png` | same roof, `cam far` |

What changed:

- **Props.** At the game camera nothing floated in these poses before or after: the round-1 seat pass (`HlDressing.Seat.cs`) already holds the AC units and trim bands under their roofs. The scripted check (`HardlightPropsGroundedTests`, Undercity seeds 1 to 50) found what was still wrong: about 170 trim bands and 70 AC units a raid with their bottom inside a ledge or a lower roof in front of their wall (most fully inside the voxels, so not seen), about 15 shutters and 3 signs standing into a stair or a jutting wall, crates and a few kiosks hanging a corner over a step, and tags left 0.38 m off a bare wall. Sunk AC units and trim bands now come up onto the ledge or go; the rest go; bare tags sit on the wall. The roof clutter, the kitbash pieces, the stall goods and the roof frames already stood on their roofs.
- **Floor** (`look ucfloor`): the Undercity band's scattered grime blots, tone patches, crack strokes and lane dashes are replaced by a laid-out street: a paver sidewalk band along the building feet (only what a street has beyond the 16 m lane), slab joints, a light kerb stone, drain grates at the kerb, a dashed centre line, zebra crossings at junctions, squared repair patches and manhole covers. Flat value bands, merged into the ground decal mesh (+0 materials, +0 draws). Wall-foot and sign puddles stay.
