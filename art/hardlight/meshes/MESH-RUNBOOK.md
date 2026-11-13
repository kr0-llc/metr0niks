# Runbook: concept art to a jointed 3D mesh with pivots

Written 2026-11-13 from the Juggernaut boss run (ASSET-045 to 048). It is meant for a smaller model running local tools. Follow the steps in order. Do not skip a check: every check exists because skipping it cost credits or a redo.

## Words used here

- **Part**: one rigid mesh that moves as one piece (torso, upper arm, forearm, thigh, shin, ...).
- **Ball**: a solid sphere at the end of a part. **Cup**: an open, empty socket that a ball sits in.
- **Joint rule**: at every joint, the part nearer the body has the **cup**, and the part further out has the **ball**. Never a ball and a ball, never a cup and a cup, never both on one end. Armour that moves with a limb (shoulder pads) belongs to that limb, not the torso.
- **Critic**: a separate model call that only judges. It never generates, and it never grades its own work. Give it the images and the rules, and ask for pass or fail with a reason per item.
- **Canon**: an image the human owner approved. Only the owner makes things canon.

## Tools (what we used, and local stand-ins)

| Job | What we used | Local stand-in (any that works) |
| --- | --- | --- |
| Draw concept, turnaround, part images | Gemini 3.1 Flash image via Scenario, about 13 credits an image, with reference images | An image model with image references or edits: e.g. Flux or SDXL in ComfyUI with IP-Adapter or an image-edit model |
| Image to 3D mesh | Tripo P2 via Scenario, 240 credits a part (texture on, delight off, align to image) | Any image-to-3D model that outputs a textured GLB: e.g. Hunyuan3D-2, TRELLIS, TripoSR (untextured) |
| Critic | A separate Claude subagent | A local vision-language model, e.g. Qwen2.5-VL or Llama 3.2 Vision, or Gemini (a Flash model through the API, `npm run art:gemini` key setup), called with images and the checklist. Keep the critic a different call from the one that drew the image |
| Measure joints, assemble, render | Python + trimesh + numpy; three.js + Playwright (headless Chromium). Worked example: `juggernaut/fit/example_seat.py` (see Examples below) | Same; or Blender's Python API |

Scripts used: `art/hardlight/meshes/juggernaut/fit/` (`joints.py`, `measure.py`, `asm2.html`, `asm2.js`, `turn.js`, `cmp.py`).

## The steps

### 1. Concept

Generate 3 to 4 different directions from the written lore and the style bible. The owner picks one.
Check: one clear silhouette per direction; the brand colours; no text or captions drawn in.

### 2. Turnaround sheet (front, side, back, 3/4 front, 3/4 back)

Generate from words, in a **neutral A-pose**: arms hanging slightly away from the body, legs straight, **no limb crossing the body**, nothing held across the chest.
Lesson: an image EDIT cannot change a pose. If the pose is wrong, regenerate from words, not by editing the sheet.
Critic checks: same design in every view, natural posture, no limb in front of the torso in any view, proportions match the concept. The owner marks it canon.

### 3. Movement sheet

Draw the gait and key actions (for the Juggernaut: a three-point lope and a slam). This decides **where the body must split**: every place that bends in the sheet is a joint, so it is a cut between two parts.

### 4. Part plan

List the parts and joints. For each part, write: which end has a ball, which end has a cup, its length as a share of torso height (read off the canon front view), and whether it is mirrored for the other side (one thigh mesh serves both legs).
Juggernaut example: torso (2 shoulder cups, 2 hip cups) / super upper arm with pad (shoulder ball on a short stem, elbow cup) / super forearm and fist (elbow ball) / small arm with pad (shoulder ball) / thigh (hip ball, knee cup) / shin and foot (knee ball).

### 5. Part images

One image per part, from the canon turnaround as reference (crop that part if you can). Prompt rules that worked:
- "Draw ONLY the <part>, alone, floating on white. IMPORTANT: this is NOT the whole character: NO body, NO <neighbour parts>."
- State each end exactly: "Its top end is one solid round gunmetal ball, about half as wide as the arm, on a short stem, clear of the armour. Its bottom end is an OPEN round cup, empty."
- Add the joint rule sentence to every prompt.
- "Straight and vertical", "clean three-quarter view", "ONE object only", "No text, no labels".
- Pure white background, the style words, the colour hex values.
Lesson: an image edit keeps features from its reference image. "Remove the roller" or "remove the pads" often fails. Then rephrase strongly ("CUT AWAY the two pads completely; the silhouette has NO bulges over the shoulders"), or change the reference image.

### 6. Critic before spending on meshes

An image is cheap (13 credits) and a mesh is expensive (240), so check every part image first. Critic checklist per part:
1. Joint correctness: exactly one ball or one cup at each end, of the right type, nothing doubled or missing.
2. Fit: will each ball fit its mating cup after the parts are scaled to their body lengths? (Ratio of ball radius to cup radius should end up between 0.8 and 1.25.)
3. Ball direction: a shoulder ball points toward the body.
4. Natural posture; nothing crossing.
5. Match to canon: colours, armour, bands, style.
6. Things the 3D model will fuse or invent: a ball touching armour, stray tubes, rails, text or marks.
Redraw every fail and check again. Two redraw rounds were typical.

### 7. Mesh each part

Image to 3D, one part per job. Settings that worked with Tripo: texture on, high texture quality, delight OFF (keep the painted ink shading), align the model to the image, PBR off, a face limit per part (torso 15,000, limbs 6,000 to 8,000), auto size on. Expect every part to come out about 1 unit long; you rescale it in step 9.
Render each mesh from the front, side and 3/4 and look: did the ball and cup survive?

### 8. Measure the joints from the mesh (not by eye)

Pivots placed by eye did not line up (that was the owner's fix mark on v1). Measure them:
- **Ball**: RANSAC sphere fit on vertices and normals. Pick two vertices, solve for the centre where both normal lines meet, count inliers that sit at radius r with outward normals, keep the best. Limit the radius range so it does not fit a big round shoulder pad instead.
- **Cup**: the same fit with inward normals, restricted to the end region far from the ball. Then take the cup's axis from the inliers' normals (the axis is the direction the normals do not vary in), the radius from the inliers' distance to that axis, the **seat** (where the ball centre goes) and the **mouth** (the opening).
- Check every fit visually: draw a marker sphere at each found point on a see-through render. One cup fit landed on a rim edge the first time.
- Write all of it to `<unit>.rig.json` in each mesh's own frame.

### 9. Assemble by seating balls in cups

For each child part: scale it so its length matches the plan, rotate it so its axis (ball to far end) points along the limb direction of the A-pose, roll it so its front faces front (or its pad faces out), and put its ball centre on the parent's cup seat. Then compare ball radius to cup radius at every joint. If a ratio is outside 0.8 to 1.25, nudge that part's scale (by at most about 25%) or move the seat along the cup axis. Record the final scale, position and rotation per part in the rig file.

### 10. Critic on the assembled joints

Render each joint with ONLY its two parts visible (front, outer side, back, 3/4 from below), plus the whole body. Critic checks per joint: the ball sits in the cup with no gap and no float; nothing passes through anything; it could rotate; nothing clips (pads into the torso); posture is natural. Fix and render again.

### 11. Compare against canon (the feedback loop)

This is the check that catches "it fits, but it does not look like the character".
1. Render the assembled mesh from the **same five views as the canon turnaround**: front 0 degrees, side -90 (the side the canon sheet shows), back 180, 3/4 front about -35, 3/4 back about 145. Use an orthographic camera with a slight downward tilt, a transparent background and the same A-pose as the sheet.
2. Crop each render to the figure, scale it to the canon figure's height, and paste it under the matching canon figure on a copy of the sheet's paper. One image, two rows: canon on top, mesh below (`fit/turn.js`, then `fit/cmp.py`).
3. Critic (or the owner) lists differences per part: proportions (limb lengths, head size, leg length), silhouette (pad size, arm thickness), materials and colours, missing details (vents, bands), texture faults (smears).
4. Turn each difference into one action: a redraw of that part's image (back to step 5), a scale change (step 9), or a note for the shader or texture pass. Re-run steps 6 to 11 for only the parts that changed.
5. Stop when the owner marks it keep, or when the remaining differences are the shader's job (ink outlines come from the engine, not the mesh).

### 12. Engine

Import the parts, set each pivot at its ball centre from the rig file, parent them in the joint chain, and add the animation. Limit bend ranges where the critic found plates that collide (Juggernaut: elbow and knees).

## Examples

Tested on the Juggernaut v2 meshes. Copy and change the masks, lengths and limb directions for a new unit.

**Steps 8 and 9 in one script** (`juggernaut/fit/example_seat.py`): fits the torso's right shoulder cup and the upper arm's ball, scales the arm to the plan, points it down the A-pose, seats the ball and saves both parts as one GLB.

```
pip install trimesh numpy scipy
cd art/hardlight/meshes/juggernaut/fit
python3 example_seat.py ../juggernaut-torso.glb ../juggernaut-super-upper-arm.glb out.glb
```

It prints, for the Juggernaut:

```
{"cup_seat": [-0.3356, 0.1293, -0.0034], "cup_r": 0.0444, "ball_r_scaled": 0.045, "ratio": 1.01, "scale": 1.1161}
```

The core of the ball fit: two surface points and their normals meet at the centre.

```python
d = N[j] - N[i]                      # normals (times sign: +1 ball, -1 cup)
r = (P[j] - P[i]) @ d / (d @ d)      # from  c = a - r*na = b - r*nb
c = P[i] - r * N[i]
inliers = (abs(|P - c| - r) < 0.1 r) and (normals point away from c)
keep the c with the most inliers spread around the sphere
```

The cup axis is the eigenvector with the smallest eigenvalue of the inliers' normal covariance (`np.linalg.eigh(np.cov(normals.T))[1][:, 0]`).

The seat transform in step 9 is one 4x4 matrix: `R` turns the part's axis (ball to far end) onto the limb direction, `k` = plan length / axis length, and the translation puts the ball on the seat: `t = seat - k * R @ ball`.

**The full body and the canon comparison** (scripts in `juggernaut/fit/`, three.js loaded from the repo's `node_modules`):

```
python3 measure.py                          # every part's ball, cup and tip -> joints.json
python3 -m http.server 8765 &               # serves asm2.html (put asm2.html, joints.json and the glbs in one folder)
node asm2.js '{"ua":{"seat":0.5},"th":{"kmul":1.0}}'   # assemble with per-part tweaks, writes the rig numbers, renders previews
node turn.js '<same params>' '[0,-90,180,-35,145]'     # the five canon views, transparent PNGs
python3 cmp.py                              # canon sheet on top, mesh row below -> juggernaut-vs-canon.jpg
```

The per-part tweaks are `kmul` (scale multiplier, step 9's nudge), `seat` (move the ball along the cup axis, in ball radii) and `roll` (degrees about the limb axis). The paths inside these scripts point at our scratch folder; change them to yours.

In Blender instead: `bpy.ops.import_scene.gltf`, the same numpy fits on `obj.data.vertices` and their normals, then set `obj.matrix_world` from the 4x4 above and add an Empty at each ball centre as the pivot.

## Budget lessons (Juggernaut)

- v1: 6 part meshes and 8 images cost 1,545 credits. v2 (the joint fix): 5 meshes and 12 images cost 1,356.
- Spend on images and critic passes, not meshes: a failed mesh costs as much as about 18 images.
- One mesh per part per round. Do not mesh a part until its image passes the critic.

## Files

- Rig data example: `art/hardlight/meshes/juggernaut/juggernaut.rig.json`.
- Previews: `juggernaut-assembled-preview.jpg`, `juggernaut-joints-preview.jpg`, `juggernaut-vs-canon.jpg`.
- Critic reports: `feedback/synthetic/critic/2026-11-13-asset-048-part-refs.md`, `feedback/synthetic/critic/2026-11-13-asset-048-joints.md`.
- Spec with every run and credit: `art/specs/ASSET-048-juggernaut-meshes.md`.
