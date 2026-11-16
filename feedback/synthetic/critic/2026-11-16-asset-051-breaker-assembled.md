# Critic: ASSET-051 r3, Breaker pelvis and whole Breaker assembled (2026-11-16)

Checked: `art/drafts/ASSET-051/r3/breaker-assembled-4-views.jpg`, `pelvis-ref-a.jpg` (identical to `art/hardlight/meshes/breaker/breaker-pelvis-ref.jpg`), canon `art/characters/breaker/canon/turnaround-v1.jpg`, spec and mesh README. Judged by eye from the images; I did not open the glb.

## Verdict: SHIP TO REVIEW DESK, after one free re-render (re-pose the arms). No reroll of the pelvis.

## Does the pelvis answer "no hips"? Yes

- Front, 3/4 and back all show torso waist plate, then pelvis block, then thighs. No visible gap or floating part. The only thin spot is the back view, where a narrow dark neck between the waist disc and the pelvis top plate reads slightly detached.
- The pink front plate and the two side hip cups match the canon crotch plate and hip joints. The pelvis is grey slate with spray smudges like the legs; the ink is the same weight as the thigh and shin.
- The pelvis ref itself (`pelvis-ref-a.jpg`) is clean: one object on white, no letters, ball-and-socket cups, matches the runbook.

## Issues, ranked

1. **Arms break the posture rule (kr0 2026-11-13, critic.md:28).** Both arms are bent forward about 90 degrees with the minigun and bunker/drill pointing at or past the camera. In the side view both weapons stick out in front of the torso. In the 3/4 view the drill arm crosses in front of the belly. In the front view both weapons point straight at the camera, so the view is foreshortened and hard to read. Canon (turnaround-v1.jpg) has the arms hanging at the sides with the weapons pointing down, clear of the legs and body. The README says the arm pivots are approximate, so this is likely a preview pose error, not a mesh error. Fix: rotate the elbows and shoulders to the canon hang and re-render the 4 views. Cost is zero credits.
2. **Legs and stance are slimmer than canon, so the mech looks top-heavy.** Canon outer leg span is about 77% of torso width; the assembly gives about 55%. Canon thighs and boots are chunky, with large pink boots; here the thighs are narrower and the boots small. Leg length as a share of height is close (about 54% in both), so length is fine. This echoes the earlier critic note that the thigh and shin balance is off. Fix: scale the thighs up on X and Z by 15 to 20%, widen the hip cup spacing a little, and enlarge the boots. Keep this as a note for kr0, no new generation.
3. **Pelvis reads narrow under the torso.** It is about 35% of torso width in the front view; canon has a wider skirt that flares to meet the thighs. The disc-shaped waist plate also overhangs the pelvis, so the torso looks like it sits on a stalk. Fix: scale the pelvis on X by about 1.2 and close the gap at the back.
4. **Texture mismatch between torso and legs.** The torso is pale lilac and washed out with soft lines. The legs and pelvis are saturated hot pink with crisp ink. Part of this is the 512 px review textures. Check before kr0 sees it: same exposure and saturation, and use full-resolution textures for the torso if possible.
5. **Torso back differs from canon.** The canon back has two glowing magenta vents on a pack. The assembled back shows grey round vents with no glow. This is outside the pelvis task but kr0 may flag it.

## Not flagged

- Pelvis colour: government red is not involved; the crew pink and slate are correct.
- Mint and pink smudges are consistent with canon.
- No text on the images.
- Left-right symmetry of the legs is fine.

## For the Review Desk caption

State that the arms are preview-posed and the stance is not final. Show the front and side views at the same scale as the canon sheet so kr0 can compare the leg width.
