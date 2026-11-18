# Critic: ASSET-068 Warden part refs, r2 redraws (runbook step 6)

Date 2026-11-17. Spec `art/specs/ASSET-068-warden-meshes.md` (re-measured plan, fit window 0.9 to 1.1). Canon `art/characters/warden/canon/turnaround-v1.jpg`. All images are drafts, not canon.

## Verdicts

| Part | Verdict | One fix (if fail) | Mesh now? |
| --- | --- | --- | --- |
| hull (r2) | pass (cup direction fixable by seating) | none required | yes |
| upper leg (r2) | fail | ball is two thirds of plan size: redraw the hip ball at 28 percent of the strut length across (now 19 percent) and open the knee cup to 30 percent (now about 24) | no |
| lower leg (r1 keeper) | pass | none | yes |
| claw arm (r2) | fail | shoulder ball down to 19 percent of length across (now 24), wrist opening up to 23 percent (now 16) | no |
| claw palm (r2) | fail | wrist ball to 57 percent of palm height (now about 24 to 30); pincer cups to 33 percent (now about 25) | no |
| pincer (r1 keeper, re-checked) | fail against the new plan (marginal) | hinge ball to 22 percent of the finger length (now 14 to 17) | no |

## Method

Python (PIL, numpy) on the PNGs: outline bounding boxes for lengths, and flood-filled black cavity regions for cup openings (major axis of the ellipse; the visible hole, not the rim collar). Ball width taken at its widest row. Each part is scaled so its length equals the plan's share of W, then ball and cup radii are read as shares of W. Accuracy is about plus or minus 8 percent (tilt, ellipse foreshortening, lip bevels), so only gaps larger than that are called fails.

| Joint | Plan (r / W) | Measured ball (r / W) | Measured cup hole (r / W) | Ball / cup |
| --- | --- | --- | --- | --- |
| hip: upper-leg ball into hull cup | 0.028 / 0.029 | 0.0188 (ball 145 px on a 770 px strut = 0.2 W) | 0.031 (hull front-left cup, 59 px of 947 px W) | 0.61 |
| knee: lower-leg ball into upper-leg cup | 0.029 / 0.030 | 0.0278 (103 px on 850 px = 0.46 W) | 0.024 (hole 178 px wide on 770 px = 0.2 W) | 1.13 to 1.16 |
| shoulder: arm ball into hull small cup | 0.017 / 0.018 | 0.0219 (179 px on about 735 px = 0.18 W) | 0.015 to 0.021 (hull holes 28 to 40 px) | about 1.0 to 1.5, but the ball is 1.29 times plan |
| wrist: palm ball into arm cup | 0.020 / 0.021 | 0.0084 to 0.0102 (199 px on a palm 0.07 W high or 0.065 W wide) | 0.0142 (hole 116 px) | 0.59 to 0.72 |
| pincer hinge: pincer ball into palm cup | 0.011 / 0.0115 | 0.0070 (173 px on a finger of about 1200 px = 0.10 W) | 0.0062 to 0.0076 (holes 147 to 148 px) | 0.92 to 1.13 on the pair as drawn, but ball is 0.64 of plan |

## Per part

### Hull (`r2/hull.png`): pass

- Joint: no ball anywhere on the hull; hull is the root, so open cups only. Five cup mouths are visible (big front-left, mid front, small front-right, big right, partial left rear); the sixth is hidden. Correct per joint rule.
- Fit: cup holes are at plan scale. The largest hole is 59 px of 947 px W = 0.062 W across, plan hip 0.058 (ratio 1.07). The small ones are 28 to 40 px = 0.030 to 0.042 W, plan shoulder 0.036. The collars are thick (rim about 95 px, 1.6 times the hole), which will mesh as short pipe stubs; harmless.
- Direction: the mouths face forward and outward, roughly 30 to 45 degrees below horizontal, not straight down (spec self-check already flagged this). They are clear open sockets on stubs, so this is **fixable by seating**: each leg's ball goes along that cup's own axis, and the legs splay outward and down anyway. It is not fatal. Do not trust the mesh's cup axes to be equal; check the hip axes after meshing.
- Posture and view: three-quarter from front-left and above, nothing crossing the body, depth readable. Strong perspective (right wing recedes) is acceptable for Trellis.
- Canon: red on gunmetal belly, hazard band on both wings, five-eye cluster (cyclops, two small, two large) and teeth match, four perforated stacks, two railed recessed platforms, ink style, no pink or cyan. Rails are thinner than canon and platforms have no pilots (intended, riders are reused).
- Fuse and invent risk: stacks sit tight together and may fuse at the base (they are one hull, fine). A vent grille at the left wing tip is not on canon (minor invention, harmless). Thin rails may come out as slabs; they are rebuilt or ignored at step 8.

### Upper leg (`r2/upper-leg.png`): fail

- Joint: exactly one ball (top, on a stem, clear of the red ring) and one open cup at the bottom. Correct, and no clevis.
- Fit: fails. Hip ball is 0.0188 W against a hull hip cup of 0.029 to 0.031 (ratio 0.61), and 0.67 of plan. The knee cup hole is 0.024 W against the lower leg's ball of 0.0278 (ratio 1.13 to 1.16, over the 1.1 limit). The ball is only about 64 percent of the strut width; the plan has them near equal. Rim collar width alone would pass (0.029), the opening does not.
- Direction: ball up, cup down along the axis. Right.
- Posture and view: the strut is tilted about 17 degrees from vertical, which makes both end-on axes oblique. Readable, but upright would be easier for the cup to mesh as a clear bore.
- Canon: gunmetal with riveted panels and a red ring, no pink or cyan. The canon strut has hub rings at the joints; here it is a plain tube. Acceptable.
- Fuse risk: the red ring is a separate band and should survive as one piece. The dark cup bore may fill in as a dimple if Trellis closes it; keep the bore black and deep.

### Lower leg (`r1/lower-leg.png`, re-check): pass

- Joint: one ball at the top on a stem, no cup, pointed foot tip. Correct.
- Fit: ball 103 px on an 850 px part (0.46 W) gives 0.0278 W, plan 0.029 (0.96). Inside the window against the plan cup. It does not fit the current upper-leg cup (see above); that is the upper leg's fault, not this part's.
- Posture and view: side-on, blade slightly tilted, ball offset outboard of the blade on a leaning stem. It reads as a slab with spikes on one side, which matches the spec (mirror it, spikes face out). Depth of the blade is thin; Trellis may make it too flat.
- Canon: red spiked blade with three gunmetal spikes, gunmetal foot tip and strut stub; match. No pink or cyan.
- Fuse risk: the gunmetal strut stub half hidden behind the blade will fuse into the blade, as the spec says it should (shin fused to blade).

### Claw arm (`r2/claw-arm.png`): fail

- Joint: one ball on top, one open cup at the bottom, solid red collar riding on the stem. Correct.
- Fit: fails on both ends. Shoulder ball 0.0219 W against plan 0.017 (1.29 times plan, will be too big for the hull's small cup). Wrist hole 0.0142 W against plan 0.021 (0.68 times plan), so the palm ball (plan 0.020) cannot enter it.
- Direction: ball up, cup down. Right.
- Posture: a single gentle bend, hanging clear. Good, natural.
- Canon: gunmetal with a red collar, no pink or cyan. The canon arm is segmented with hubs; this is a smooth tube (accepted in the spec).
- Fuse risk: the collar around the stem may fuse with the ball into one lump if Trellis is low on detail; the stem is short and thin.

### Claw palm (`r2/claw-palm.png`): fail

- Joint: one ball on a stem at the top, two open cups at the bottom. Correct.
- Fit: fails. Wrist ball is about 30 percent of the palm's width (plan 62 percent), so r 0.008 to 0.010 W against plan 0.020 and against the arm's 0.0142 hole (0.59 to 0.72). Pincer cup holes are 147 px of a 632 px palm = 23 percent each, plan 35 percent.
- Direction: cups face down, seen from below; ball up. Right. A mixed view (cups seen from below, ball from above) is a mild depth conflict, but readable.
- Posture and view: near upright, symmetric. Good.
- Canon: cool gunmetal, one crisp red lamp; no pink or cyan. The two side pads are an addition; harmless.
- Fuse risk: the two cups are close and the rim between them may fuse into one oval bore; keep a visible web between them.

### Pincer (`r1/pincer-r2.png`, re-check): fail on the new plan (marginal)

- Joint: one ball, no other joint, solid hook. Correct, outermost part carries the ball.
- Fit: the ball is 173 px on an arc of about 1200 px (14 percent, 17 percent if the arc is 1000 px); the plan wants 22 percent (r 0.011 W). Against a plan-size cup it is 0.64 to 0.8, below 0.9. It happens to land at 0.92 to 1.13 against the palm as drawn, but that palm is itself 0.6 to 0.7 of plan, so the two errors would cancel only by accident.
- Posture and view: a single C-hook from the side. Natural and readable.
- Canon: gunmetal with rivets; claw fingers on canon are thin hooks. Fine.
- Fuse risk: the stem is long and thin and may break or fuse to the sleeve.

## Notes for the orchestrator

- Redraw the palm and the pincer together: the pincer hinge ball and the palm's pincer cups must be set against each other.
- A single reroll of the hull is not needed; its cups match plan scale, so the leg and arm balls are what is wrong.
- Cost: four rerolls at 13 CU each (upper leg, claw arm, palm, pincer) is 52 CU, against 45 CU for one wasted mesh run each.
- The numbers are from 1024 px images and carry plus or minus 8 percent; the large gaps (0.61, 0.59 to 0.72, 1.29) are not measurement noise.
