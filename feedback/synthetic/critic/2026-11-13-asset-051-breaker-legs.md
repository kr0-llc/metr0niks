# Critic: ASSET-051 r1 Breaker legs (2026-11-13)

Canon: `art/characters/breaker/canon/turnaround-v1.jpg` (slate armour, hot-pink panels, pink and mint spray, pink knee cap, pink toe caps).

## Thigh: `art/drafts/ASSET-051/r1/ASSET-051-r1-breaker-thigh.jpg`: FAIL

1. Joints: hip ball on a short stem at the top is correct. **The knee end has two rings.** There is an open cup facing front (bottom centre-right) and a second, solid ring/hub with a slotted screw head on the left side (bottom left). That second ring reads as a second socket, which breaks the joint rule.
2. Colour and shape: slate body, pink side panel, pink and mint spray. These fit canon. The dark rear block on the right is acceptable.
3. Tripo risk: the two knee rings fused together will mesh as a double hub. There is no text.
4. Lighting: even.
5. Posture: straight, a slight 3/4 view.

## Shin: `art/drafts/ASSET-051/r1/ASSET-051-r1-breaker-shin.jpg`: FAIL

1. Joints: the knee ball on a stem at the top is correct. **There is an extra open ring on the right side of the knee** (beside the pink knee cap) that reads as a cup. **There is also a ball-and-ring ankle hub** (bottom right, above the boot). The foot must be the end, with no inner joint.
2. Colour and shape: pink knee cap, pink toe cap and grey shin with pink and mint spray match canon well.
3. Tripo risk: the top of the pink knee cap almost touches the ball stem, so it may fuse. The side ring and the ankle hub will mesh as stray sockets. There is no text.
4. Lighting: even.
5. Posture: the foot turns toward the viewer-left. It is mostly straight; a straight front 3/4 view is better.

## Fit

At equal length (about 890 px each), the shin's knee ball is about 165 px across and the outer diameter of the thigh's front knee cup is about 170 px. **The ratio is about 0.97, a pass.**

## Redraw instructions (paste into edit prompt)

- Thigh: "Remove the left-side ring and screw hub at the knee. Keep exactly one open hollow cup at the bottom of the thigh, centred, with an empty centre. Nothing else at the knee end."
- Shin: "Remove the small ring on the right side of the knee and the ball and ring at the ankle. Make the shin armour flow directly into the boot with no visible ankle joint. Leave a clear gap between the pink knee cap and the ball stem. Turn the foot to point straight forward."

## r2 re-check

### Thigh: `art/drafts/ASSET-051/r2/ASSET-051-r2-breaker-thigh.jpg`: PASS

- r1 fail fixed: the left-side ring and screw hub are gone. There is one hip ball on a short stem at the top and one open cup at the knee with a dark, empty centre. Nothing else is at the knee end.
- Colour: slate body, hot-pink side panel, pink and mint spray. This matches canon.
- 3D risk: low. The small tab above the cup and the dark rear block both sit on the body and mesh as part of it. There is no text.
- Background: clean white, usable.

### Shin: `art/drafts/ASSET-051/r2/ASSET-051-r2-breaker-shin.jpg`: PASS (with note)

- r1 fails fixed: the side ring is gone, the ankle ball is gone, and there is now a clear gap between the pink knee cap and the ball stem. There is one knee ball on a stem, rising out of a recessed top collar.
- Note: a flat dark band wraps the ankle. It is a strap, not a ball or cup, and it fuses into the solid leg, so it should not mesh as a socket. If kr0 wants no band at all, ask for a redraw before spending the 240 credits.
- Colour: pink knee cap, toe cap and heel, grey shin, pink and mint spray. This matches canon.
- 3D risk: low. There is no text. The foot still turns slightly toward viewer-left (3/4). That is acceptable, but straight would be better.
- Background: off-white paper with light texture. The ink outlines are strong, so background removal should work. Check the alpha after removal.

## Assembled leg (meshes)

Images: `/tmp/claude-0/r/bk/leg-assembled.png`, `thigh-thumb.png`, `shin-thumb.png`, `leg-vs-canon.jpg`. Canon: `art/characters/breaker/canon/turnaround-v1.jpg`.

### Knee: WATCH

- Seated: in front and 3/4 views the shin's ball goes into the thigh's knee cup. There is no visible float. A thin grey stem shows between the cup and the shin collar. That is acceptable.
- Pass-through: in the side view the cup's hollow is **empty and dark**. The ball is not at the cup's centre; it sits low and toward the rear. With a ball radius of 0.0475 against a cup radius of 0.0385, the ball is wider than the cup opening, so it must cut through the cup wall to sit there. At rest the thigh shell hides this. Under flexion it will show.
- Bend: the cup opens to the outer side and front, so its axis is close to lateral. That works for a hinge. Around 60 to 90 degrees of bend, though, the shin collar and pink knee cap will hit the thigh's rear block.

### Other checks

- Posture: straight and relaxed. The foot points forward, nothing crosses, and it is the same in all three views. PASS.
- Colour vs canon: slate shell, hot-pink thigh panel, pink and mint spray, pink knee cap, pink toe and heel caps. This matches canon. PASS.
- Tripo inventions: (1) The thigh's rear upper face has a hexagonal recess with a ring hub (`thigh-thumb.png`, middle view). It reads as a second socket. (2) The shin's heel has a dark slit or crack between the boot and the shin armour (`shin-thumb.png`, middle and right views). (3) There is a dark ankle band; this is the strap already noted in r2 and acceptable.
- Proportion: the canon has a slimmer thigh and a heavier, longer shin and boot, with the knee about at mid-leg. Here the thigh is visibly longer and about 20% wider than the shin (about 160 px against 125 px in `leg-assembled.png`), so the leg reads top-heavy. FAIL on proportion; this is not a blocker.

### Ship over old tan-and-rust legs: YES

These legs are far closer to canon colour and shape than the old ones. Fix the items below in the rig or mesh, not with a new generation.

### Actions (one per issue)

1. Knee pass-through: change the knee pivot so the ball centre sits at the cup centre, and scale the ball to cup radius ×0.95 (ratio of about 0.95).
2. Flex collision: test a bend of 0 to 90 degrees in Blender. If the shin collar hits the rear block, trim the block or cap flexion at the contact angle.
3. Thigh rear socket: delete or flatten the hexagonal ring recess in Blender.
4. Heel slit: bridge the crack between the boot and the shin shell in Blender (fill or merge vertices).
5. Proportion: scale the thigh's width and depth to about 0.85, and lengthen the shin so it is at least as long as the thigh.
