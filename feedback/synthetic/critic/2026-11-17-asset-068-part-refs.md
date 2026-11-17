# Critic: ASSET-068 Warden part references (pre-Trellis 2)

Date 2026-11-17. Canon: art/characters/warden/canon/turnaround-v1.jpg (ASSET-010). Spec and part plan: art/specs/ASSET-068-warden-meshes.md:48-62. Runbook: art/hardlight/meshes/MESH-RUNBOOK.md:56-65. Style: art/style/hardlight-ink.md.

All six: single object, plain white, no shadow or ground, no lettering, no pink or cyan. Six checks: (1) joints, (2) fit, (3) ball direction, (4) posture and view, (5) canon, (6) fuse or invent.

Fit numbers are estimates: ball and cup radii measured off the 1024 px images, then scaled to the plan lengths (spec :52-59) with W the hull width. They are good to about 20%, which is enough to tell 0.4 from 1.0. Part lengths in the images (ball to far end): hull 910 px wide, upper leg about 830, lower leg about 850 (blade about 780), claw arm about 950, palm about 700, pincer about 900 along the curve.

## Verdicts

| Part | Verdict | Summary |
| --- | --- | --- |
| hull | fail | Straight-on, cups face the camera, thin rails. Re-draw three-quarter. |
| upper-leg | fail | Knee end is a sideways hinge eye, not an open cup. Hip ball too big for hull cup at plan scale. |
| lower-leg | pass (watch) | One ball, one foot tip, matches canon. Its ball is far too big for the upper leg's cup at plan scale (counted against the upper leg). |
| claw-arm | fail | Collar around the ball stem and a red-ringed hub mid-arm both read as cups. |
| claw-palm | fail | Brown-grey, not gunmetal. Cups on a steep tilt, unequal. |
| pincer-r2 | pass | One ball, one hooked tip, nothing else. |

## hull (r1) FAIL

1. Joints: pass. Four open pipe-mouth cups under the corners (two outer, two inner and smaller) match the plan's "4 hip cups, 2 smaller shoulder cups". But all six mouths face the camera or sideways, not down. Cup axes are hard to read.
2. Fit: fail as drawn. Outer cup radius about 0.04 W against the upper leg's hip ball about 0.02 W at plan scale: ratio about 0.5, outside 0.8 to 1.25. Either the cups shrink or the ball grows; see the upper leg.
3. Ball direction: n/a (hull has cups only). Pass.
4. Posture and view: fail. The hull is drawn straight on, the same risk the self-check named (spec :76). Straight-on is a real risk here: a 0.52 W deep hull seen flat gives Trellis no depth, so it will invent the back, the stacks' rear and the platform floors, and the cups will be flattened discs. The spec's own canon crops include a front 3/4. Redraw in three-quarter.
5. Canon: pass. Red on gunmetal belly, hazard band both wings, four perforated stacks (the prompt said five; the image correctly has four), five-lamp eye cluster, toothed mouth, two railed platforms on the wing tips. No pink or cyan.
6. Fuse or invent: the two railed platforms are thin wire rails with a chair back each, floating on the wing tips. Trellis will melt thin rails into the wing or drop them. Chair backs with no riders read as stray brackets. Wing tops carry small scratch marks that may bake as detail; harmless.

Fix for the redraw: three-quarter front view from front-left and a little above, so depth and the underside cups show; cups opening downward and outward; platform rails thick and few, as a solid low wall; no chairs.

## upper-leg (r1) FAIL

1. Joints: fail. Top is one ball on a stem (correct, outer part has the ball). Bottom is a clevis eye with a through hole facing sideways, not an open cup along the axis. The lower leg's ball cannot seat in a sideways bore; it is a hinge, which the joint rule does not allow (every joint is ball and cup). The spec self-check already flags this (:76).
2. Fit: fail. Hip: ball about 0.02 W at 0.20 W length against hull cup about 0.04 W, ratio about 0.5. Knee: eye bore about 0.011 W against the lower leg's ball about 0.03 W, ratio about 2.7. Both far outside. Most of this is the plan's lengths, not the image: the 0.20 upper leg is short for the drawn strut thickness (canon upper strut reads longer than 0.20 W, turnaround front view). The spec table must be re-measured before redraws, or the ball and cup sizes will never converge.
3. Ball direction: pass, ball on the hull end pointing up.
4. Posture: pass. Straight, slightly tilted in frame, nothing crossing.
5. Canon: pass (watch). Dark gunmetal strut, red ring band: matches the canon upper strut. The canon upper strut has a round knee hub, not a flat clevis, close enough.
6. Fuse or invent: the red ring sits right at the base of the ball's stem, touching it. Trellis may fuse stem and ring into one cone. The side panel recess and rivets are fine.

Fix for the redraw: bottom end an open round cup facing straight down the axis (empty, round, about the lower leg ball's width); ball stem clear of the red ring by a visible gap; re-set the plan length first.

## lower-leg (r1) PASS (watch)

1. Joints: pass. Exactly one ball on a stem at the top, gunmetal; the bottom is a pointed gunmetal foot tip, no cup, as planned (spec :56). No second joint.
2. Fit: ball about 0.03 W at plan length against the upper leg's knee cup, ratio about 2.7 as drawn. This is a mismatch with the upper-leg image, not a fault of this image; fix it by redrawing the upper leg's cup larger (see above), or both after re-measuring the plan.
3. Ball direction: pass, ball up, toward the body.
4. Posture: pass. Blade leans a little; ball sits off to the left of the blade axis. That offset is how the canon leg looks (strut beside the blade), so it is acceptable, but the pivot will not be on the blade axis; flag for step 8.
5. Canon: pass. Red spiked blade on gunmetal strut and foot tip. Three spikes on the outer face, matches canon (spikes face out). No hazard band (canon legs have none). No pink or cyan.
6. Fuse or invent: the gunmetal strut tucks behind the red blade, so Trellis will fuse strut and blade into one piece; that is the intent (spec :56). The ball stem touches the strut top; fine.

## claw-arm (r1) FAIL

1. Joints: fail. The top is a ball on a stem rising out of a red collar whose centre is a dark hole, so it reads as a ball sitting in a cup: cup and ball on the same end. The mid-arm hub (red-ringed round hole, dark centre) is a second socket-like feature on a part that is meant to be rigid (spec :43). The bottom open cup is correct.
2. Fit: shoulder: ball about 0.009 W at 0.13 W length against the hull's small shoulder cup about 0.02 W, ratio about 0.4. Wrist: cup about 0.006 W against the palm's ball about 0.008 W, ratio about 1.3, marginal. The 0.13 W arm is probably too small for the cup the hull draws; check the plan.
3. Ball direction: pass, ball up toward the hull.
4. Posture: the arm is bent at the elbow, a slight dog-leg. The canon claws hang with a soft bend, so it is natural, and nothing crosses. Acceptable, but a straight axis would seat better.
5. Canon: pass. Gunmetal segmented arm, red collar ring: matches the canon arm.
6. Fuse or invent: the red collar encloses the ball stem; Trellis will fuse collar, stem and ball into a blob. The elbow hub with a dark red-ringed hole may be built as a real hole.

Fix for the redraw: collar a plain solid red ring below the ball, stem clear of it with a visible gap, no dark hollow inside the collar; the elbow a plain smooth gunmetal bend, no red-ringed hub or hole; open cup only at the wrist end.

## claw-palm (r1) FAIL

1. Joints: pass. One ball on a stem on top, two open cups side by side at the bottom, as planned (spec :58).
2. Fit: pincer ball about 0.006 W at 0.08 W length against palm cup about 0.005 W: about 1.15, passes. Wrist: palm ball about 0.008 W against arm cup about 0.006 W: about 1.3, marginal; fine after the arm redraw.
3. Ball direction: pass, ball up toward the wrist, offset to the corner of the block.
4. Posture: the whole block is tilted about 30 degrees in the frame, and the cups sit on a slanted lower face, one near and larger, one far and smaller. Trellis may read them as unequal sockets, and the cup axes will not line up with the part axis.
5. Canon: fail. The block is warm brown-grey with stains, not dark gunmetal `#3b4048` (spec :33; art/style/hardlight-ink.md palette row "Government frames"). The spec self-check admits it (:76). Trellis bakes colour, so this ships. The lamp is red, correct.
6. Fuse or invent: the red lamp glow bleeds a halo into the plate; keep it, but crisp. Cup rims are thick and may fuse with the block.

Fix for the redraw: dark cool gunmetal `#3b4048`, no brown; part upright, not tilted, seen slightly from below so the two cups are the same size and open straight down.

## pincer-r2 (r2) PASS

1. Joints: pass. One ball on a short stem at the base, one hooked tip, no other socket, ring or second ball. This fixes the r1 fault (spec :76-77).
2. Fit: ball about 0.006 W against the palm cup about 0.005 W at plan scale, about 1.15: passes.
3. Ball direction: pass, ball at the base, toward the palm.
4. Posture: pass. A single curved hook, nothing crossing. The hook is a full C; mirrored pairs will face each other as planned.
5. Canon: pass (watch). Dark gunmetal, segmented, riveted; the canon pincers are slimmer, but the shape reads as the same hooked finger.
6. Fuse or invent: stem enters a short collar cylinder with no gap; fine, one piece. Rivet circles are small; Trellis may bake them as texture only.

## Spec notes (not image faults)

- The part plan's lengths make the fit unreachable for hip, knee and shoulder: with the drawn ball and cup sizes the ratios run 0.4 to 2.7. Re-measure the lengths from the canon front view (spec :50) before the redraws, or the redraws will fail this check again.
- Do not mesh any part until the four fails pass a second round.

## Regenerate

Hull: three-quarter view, cups opening down, thick platform rails, no chairs. Upper leg: open cup along the axis at the knee, gap between ring and ball stem, re-measure the length. Claw arm: no collar hollow, no elbow hub. Claw palm: gunmetal, upright, equal cups. Keep lower leg and pincer-r2.
