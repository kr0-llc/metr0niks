# Critic: ASSET-048 r10 super upper arm references (2026-11-16)

Checked against: kr0's fix mark, `art/prompts/ASSET-048-super-upper-arm-r10.txt`, canon `turnaround-v1.jpg` and `anim-lope-v1.jpg`, the r9 assembled look, and the joint rule (`art/hardlight/meshes/MESH-RUNBOOK.md:8-9`: one ball and one cup, never both on one end).

## Verdict: pick ua-a.jpg to mesh, with one caveat. ua-b fails.

### ua-a.jpg: pass (score 0.7)
- Joints: exactly one solid round gunmetal ball, exactly one open elbow cup at the bottom with a dark empty centre. Ball and cup are on different ends. Meets the joint rule.
- Strength: the arm is a short, thick, square block, nearly as wide as the pad and fused to it with no neck. A red front plate and two back rams make it read as load-bearing, close to the canon super arm and the lope-sheet gorilla shoulder. This answers kr0's "dangling" mark.
- Colours: red pad with yellow and black hazard stripes, red plate, near-black gunmetal. No pink or cyan. Background is near white; the faint speckle is minor.
- Caveat 1 (meshing risk): the ball sits at the top of the pad on a red bracket, so the ball touches armour. The runbook (line 64) warns that Tripo fuses such contacts and the ball fit may land on the pad. The prompt asked for the ball under the pad, on a short stem, clear of the armour.
- Caveat 2: the gunmetal is darker and blacker than canon, and the line is cleaner and more comic-book than the canon watercolour look. This is minor and does not fail the image.
- Caveat 3: the ball is on the viewer's right. Check that this is the body-facing side before assembly.

### ua-b.jpg: fail
- Two open cups at the bottom (twin barrel openings). The joint rule needs exactly one elbow cup, so this breaks the mesh fit (`MESH-RUNBOOK.md:9, 50`).
- The arm is tilted and narrower than the pad. The pad overhangs like a cap and the column looks hung from it, which is the "dangling" look kr0 marked. It is not straight and vertical as the prompt asked.
- Strengths: the ball sits under the pad on a short stem with a collar, which is the right place. The watercolour ink look matches canon better. The background has a visible paper texture, which is worse for Tripo.

## Fix if kr0 wants no caveat
Edit ua-a: keep everything, remove the red bracket under the ball so the ball sits on a short gunmetal stem below the pad edge, clear of armour. Darken nothing else. Keep a single bottom cup and a pure white background.
