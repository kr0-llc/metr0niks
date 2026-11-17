# Critic: ASSET-068 Warden part refs, r3 (upper leg, claw arm), runbook step 6

Date 2026-11-17. Spec `art/specs/ASSET-068-warden-meshes.md` (part plan, Mesh notes). Canon `art/characters/warden/canon/turnaround-v1.jpg`. Images are drafts, not canon. Fit window 0.9 to 1.1 against the real mates; a part scale nudge under 15 percent that fixes the fit without breaking the other end counts as pass with note.

## Verdicts

| Part | Verdict | Scale nudge or fix | Mesh now? |
| --- | --- | --- | --- |
| upper leg (`r3/upper-leg.png`) | pass | none needed; optional 0.97 of the plan length (see fit) | yes |
| claw arm (`r3/claw-arm.png`) | pass with note | scale the part to 0.88 to 0.90 of the plan (0.16 W long, not 0.18) so the shoulder ball fits the hull stub; the wrist cup then reads 0.021 W, which is the plan's wrist cup, so the palm redraw keeps its plan ball | yes |

## Method

Python (PIL, numpy, scipy; `fit/axis.py`, the repo's tool) on the PNGs, rotated onto the ball-to-cup axis. Length = ball centre to cup-mouth centre. Ball = widest row of the ball; cup = major axis of the black opening. Mates measured on the actual hull render (`renders/warden-hull-cups-depth-front-below.png`, hull width about 610 px = 1 W) and the lower-leg fit in the spec (r = 0.0305 W). The hull has no fitted cup radii yet; the hull numbers below are from the render and carry about plus or minus 10 percent.

## Upper leg: pass

1. **Joint rule: pass.** One solid ball on a short stem at the top, one open cup at the bottom, nothing else. No second ball, no socket in the middle, no hole through the strut. The red ring is mid-strut and does not touch the ball.
2. **Fit against the mates: pass.**
   - Image: length 744 px; ball 241 px wide = 32.4 percent of length; knee opening 222 px = 29.8 percent (target 28 and 30). Ball over hole 1.09 on the image.
   - Scaled to the plan's 0.20 W: ball r = 0.0324 W, knee hole r = 0.0298 W.
   - Hip, against the hull cup (hole about 38 px of 610 px = 0.062 W across, r about 0.031 W): 0.0324 / 0.031 = **1.05** (range 1.0 to 1.15 with the render's error). Pass.
   - Knee, against the real lower-leg ball (r 0.0305 W): 0.0305 / 0.0298 = **1.02**. Pass.
   - If the hull's true bore turns out under 0.029 W when step 8 fits it, scale the upper leg to 0.95 to 0.97: hip goes to 1.0 and the knee stays at 1.06 to 1.08. Inside 15 percent and neither end breaks.
3. **Direction: pass.** Ball at the top points toward the hull; the cup opens down the axis for the lower leg's ball. The opening is seen as an ellipse (222 by 100 px) so the bore wall is visible; Trellis should read depth there. This was the r2 fail (ball 19 percent) and is fixed.
4. **Posture and view: pass, tilt does not matter.** The 16.9 degree lean is in the image plane (a roll), with the camera slightly below the cup mouth. A roll does not hide any depth cue and Trellis meshes it in the tilted frame. It costs one thing: the mesh comes out leaning, so step 8's axis fit must set the pivot and rotation (the runbook already does this; the lower leg was handled the same way). Nothing crosses anything.
5. **Canon: pass.** Dark gunmetal strut, one red collar band, hand-inked watercolour with rivets, no pink or cyan, white ground, no text. Differences from canon, none worth a fail: the strut is a plain tube with riveted side plates where canon draws a thicker jointed strut with hub discs; the red band is the spec's, not drawn on the canon strut.
6. **Fuse and invent: low to medium.** The stem between ball and strut top is short (about 5 percent of the length, a few px of clear stem), so the ball may meet the strut top and read as a dome; the lower leg's ball survived on a similar stem at 7k tris, so accept. The riveted side plates stand off the strut by about 30 px and may mesh as ragged fins; harmless, the pivot fit ignores them. The knee flange is wider than the strut (263 against 237 px): it will mesh as a cup lip, as intended.

## Claw arm: pass with note

1. **Joint rule: pass.** One ball at the shoulder end, one open cup at the wrist end, nothing doubled. The new elbow is a disc hub, a flat gunmetal disc on the outside of the bend with no hole and no ball; it is not a joint. The red collar is a solid band on the arm just below the ball stem, as the spec wants (armour on the moving part).
2. **Fit against the mates: pass with note (nudge needed).**
   - Image: length 700 px; ball 146 px = 20.9 percent (target 19); wrist opening 184 px = 26.3 percent (target 23). Both are about 10 percent high, as the spec said.
   - At the plan's 0.18 W: ball r = 0.0188 W; wrist hole r = 0.0237 W.
   - Shoulder, against the hull stub (hole about 20 px of 610 = 0.032 W across, r about 0.016 W, range 0.014 to 0.019 because the small stubs open forward and down and are foreshortened): 0.0188 / 0.016 = **1.17**, over the window at scale 1.0.
   - Fix: scale the arm to 0.88 to 0.90 of the plan (length about 0.16 W). Ball r becomes 0.0166 to 0.0169 W: 1.04 to 1.06 against 0.016, and still inside 1.0 to 1.2 for the extremes of the hull range. Under 15 percent, so it counts as a pass.
   - Wrist at that scale: hole r = 0.0209 to 0.0213 W, which is the plan's 0.021 cup. The palm r4 keeps its plan ball (0.020 W, ratio 0.95 to 0.96). At scale 1.0 the cup would be 0.0237 and the plan's palm ball would sit at 0.84, so the nudge also saves the wrist. The palm is not meshed yet, so nothing breaks.
3. **Direction: pass.** Ball at the top toward the hull; cup at the bottom for the palm. Watch: the elbow bends about 25 degrees, so the cup's axis is not the ball-to-cup line; measure the cup axis from the mesh in step 8, not from the line used here.
4. **Posture and view: pass with a risk.** The arm hangs clear, in one plane, nothing crossing; a gentle bend is a natural hang. Risk: the wrist opening is seen almost face on (184 by 169 px, a near circle) and its inside is solid black with no wall showing, so Trellis has less depth evidence than on the upper leg (222 by 100). It may mesh a shallow dimple or fill the bore. The wrist cup is the least critical joint (the palm is not meshed and step 8 can re-seat it) and the same black-bore look survived on the hull cups, so mesh it; if the bore fills, re-roll with the cup turned about 30 degrees toward the viewer rather than redrawing the whole part.
5. **Canon: pass.** Dark gunmetal segments with ribs, a red shoulder collar, hand-inked, no pink or cyan, white ground, no text. The elbow disc hub is on canon (the sheet's claw arms have a round hub at the elbow). Canon also has a small red joint ring at the wrist that this image does not draw; harmless.
6. **Fuse and invent: medium.**
   - The elbow disc is a single flat disc on the left plus a small round on the far side; it can mesh as a thin plate. If Trellis merges the disc with the arm into a swollen elbow, fine. If it makes a sphere of it, it becomes a third ball-like feature at the part's middle; check the render in step 7 for a round bump the fit could mistake for a ball (restrict the ball fit's radius range to 0.016 to 0.020 W and to the top 25 percent of the part).
   - The stem is clear of the ball and the collar (about 45 px of bare stem under the ball), so the ball will not fuse with the red band.
   - The ribs on the segments will mesh as ridges; harmless.

## Summary

Both parts pass the joint rule, direction, posture and canon. The upper leg fits at plan scale against the real mates (hip 1.05, knee 1.02). The claw arm needs a 0.88 to 0.90 scale nudge for the hull shoulder stub (1.17 to 1.05); the same nudge sets the wrist cup at the plan's 0.021 W, so the palm r4 can stay at its plan ball. Mesh both. The tilted upper leg only means step 8 fits the axis from the mesh; the claw arm's near face-on wrist cup is the one thing to look at in the step 7 render.
