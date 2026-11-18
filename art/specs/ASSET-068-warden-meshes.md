---
id: ASSET-068
name: "Warden (Uplink boss) part meshes"
category: enemy
status: canon
owner: art-director
lore_ids: [enemy.warden, faction.government]
target: mesh
size: 1024x1024 part images; GLB parts about 100k tris before local decimation
format: glb
tool: scenario
model: "Gemini 3.1 Flash (part images) then Trellis 2 image-to-3D (model_trellis-2)"
credit_budget: 100
reference_images: [art/characters/warden/canon/turnaround-v1.jpg, art/hardlight/meshes/warden/crops/hull-front.jpg, art/hardlight/meshes/warden/crops/front34.jpg, art/hardlight/meshes/warden/crops/leg-front.jpg, art/hardlight/meshes/warden/crops/leg-rear34.jpg, art/hardlight/meshes/warden/crops/claws.jpg]
reference_approved_by: kr0
canon: [art/hardlight/meshes/warden/warden-hull.glb, art/hardlight/meshes/warden/warden-upper-leg.glb, art/hardlight/meshes/warden/warden-lower-leg.glb, art/hardlight/meshes/warden/warden-claw-arm.glb, art/hardlight/meshes/warden/warden-claw-palm.glb, art/hardlight/meshes/warden/warden-pincer.glb, art/hardlight/meshes/warden/warden-assembled.glb, art/hardlight/meshes/warden/warden.rig.json, art/hardlight/meshes/warden/warden-vs-canon.jpg, art/hardlight/meshes/warden/warden-assembled-preview.jpg]
tags: [ink, enemies, boss, warden, quadruped, crab, mesh, trellis, uplink, hardlight]
canon_tags: []
updated: 2026-11-18
---

## Why

**Budget:** kr0 approved 700 CU (Trellis 2) on a decision card in thread "Build Warden boss, concept to animated mesh", 2026-11-17 13:16Z; the field above stays at the test's 100 ceiling and `art/spend.md` holds the real rows.

kr0, 2026-11-17: build the Warden boss from concept to in-game mesh with animations; it becomes the Uplink boss. The concept is canon and is not redrawn: `art/characters/warden/canon/turnaround-v1.jpg` (ASSET-010, kept 2026-11-02). This spec covers runbook steps 3 to 11 (`art/hardlight/meshes/MESH-RUNBOOK.md`); step 12 (Unity) is the next slice.

**Budget:** r1 ran under the 100 CU no-card limit (91 CU). kr0 approved the 700 CU card on 2026-11-17 13:16Z; it covers the r2 redraws and the Trellis 2 meshes (6 parts at 45 CU = 270 CU).

## Look

- The canon sheet, carried onto meshes: a wide low red crab hull with swept wings and a black and yellow hazard band, a face block with a cluster of red lamp eyes and a toothed mouth, four grey perforated smoke stacks on top, two railed rider platforms on the wing tips.
- Four splayed legs: a dark gunmetal upper strut from the hull's underside to a low knee, then a short gunmetal shin strut fused to a curved red spiked blade ending in a gunmetal foot tip.
- Two small segmented gunmetal claw arms with red collar rings, hanging clear below the front, each ending in a palm block and two hooked pincers.
- Government rule: red (`#e0283c`) on dark gunmetal (`#3b4048`), red lamp eyes, hazard bands, symmetric issued panels; no pink or cyan.
- Ink shading painted into the texture; Unity draws the lines.
- Posture rule (kr0, 2026-11-13) for a quadruped: legs splayed clear, claw arms hanging clear below the front, nothing across the hull.
- Joint rule: the part nearer the body has the open cup, the outer part has the ball; armour (the red collars, the blade) rides on the moving part.

## Movement note (runbook step 3)

No new movement sheet is drawn: the canon turnaround already shows every bend, and the gait is a standard quadruped one. What the animation needs, and so where the body splits:

- **Walk: diagonal pairs.** Front-left with rear-right, then front-right with rear-left (a trot order at walking speed). Each leg is a two-bone chain (hip, knee) solved by IK to a planted foot tip; the hull stays level and bobs a little on each pair. Cuts: hip (hull to upper leg) and knee (upper leg to lower leg). The canon's short shin strut and blade bend together, so they are one part.
- **Claws snap.** The claw arm swings at the shoulder and the two pincers close on each other at the palm. Cuts: shoulder (hull to claw arm), wrist (arm to palm), two pincer hinges (palm to pincer). The elbow drawn on canon stays rigid inside the arm.
- **Stacks fire a barrage.** The four stacks stay part of the hull; the barrage is muzzle flash, smoke and red projectiles from their tops (VFX sockets at each stack mouth, read off the hull mesh in step 8). If kr0 wants the stacks to recoil, they become one extra mesh used four times.
- **Riders on platforms.** The riders stand on the two railed wing-tip platforms and can be shot off; the platforms and rails stay part of the hull. Rider sockets go at each platform floor.
- **Face.** The eye cluster and the toothed mouth never move on their own: part of the hull. The eyes get an emissive mask in the shader pass.

## Part plan (runbook step 4)

Lengths and joint sizes are shares of the hull width W (483 px at the sheet's native 2400 px). Part length is measured joint to joint along the drawn part.

**How measured (r2, 2026-11-17).** Python on `art/characters/warden/canon/turnaround-v1.jpg`: the front view (x 100 to 720, y 100 to 560) and the side view (x 720 to 1160) were cut at 3x to 6x with a 10 px grid. Hull width came from the red wing extent (465 px between outlines; 483 px with the wing tips, used as W). Each joint was measured as the outer diameter of its hub or the width of the strut at that joint, then divided by W: hip = strut width at the hull (28 px = 0.058), knee = hub (32 px = 0.066), shoulder = red ring (17 px = 0.035), wrist = ring (22 px = 0.046), pincer hinge = finger width (14 px = 0.029 across, ball a little under). Segment lengths: upper strut hip to knee 86 px front, 94 px side (0.18 to 0.19); lower strut knee to blade hub 83 px (0.17); blade 0.43 to 0.47; claw arm shoulder to elbow to wrist 86 px (0.18); pincer 50 px (0.10). r1's joint sizes were the generator's, not the sheet's, and they sat at 0.4 to 2.7 against the cups; the plan now fixes the radii first and the prompts state them as a share of each part's own length. The ball and cup of every joint are set 3 to 6 percent apart (cup larger) so the ratio is 0.94 to 0.97, inside 0.9 to 1.1.

| # | Part (mesh) | Top / inner end | Bottom / outer end | Length (x W) | Used | Mirroring |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Hull (with face, eye cluster, mouth, 4 stacks, 2 railed platforms, belly) | none (root) | 4 open hip cups under the corners, cup radius 0.029 W; 2 open shoulder cups under the front belly, cup radius 0.018 W | 1.00 wide, 0.52 deep, 0.37 tall (stacks add 0.17) | 1 | symmetric, one mesh |
| 2 | Upper leg (gunmetal strut, red ring band) | hip ball, radius 0.028 W, on a short stem | open knee cup, radius 0.030 W | 0.20 (strut width 0.058, so length is about 3.4 widths) | 4 | one mesh serves all four; mirror for the left side |
| 3 | Lower leg (shin strut fused to the red spiked blade and foot tip) | knee ball, radius 0.029 W, on a short stem, on the inner face of the strut | pointed gunmetal foot tip | 0.46 (blade top to tip); knee ball about 0.2 of the way down | 4 | one mesh serves all four; mirror for the left side, spikes face out |
| 4 | Claw arm (segmented gunmetal, red shoulder collar, rigid elbow) | shoulder ball, radius 0.017 W | open wrist cup, radius 0.021 W | 0.18 (was 0.13) | 2 | one mesh, mirrored |
| 5 | Claw palm (gunmetal block, red lamp) | wrist ball, radius 0.020 W | 2 open pincer cups side by side, radius 0.0115 W each | 0.07 high with the ball stem, 0.065 wide (was 0.05) | 2 | one mesh, mirrored |
| 6 | Pincer (one hooked finger) | hinge ball, radius 0.011 W | hooked tip | 0.10 (was 0.08) | 4 | one mesh; two per palm, mirrored to face each other |
| - | Riders | reuse, no mesh | | about 0.10 tall at the Warden's scale | 2 (lore: 3) | see below |

Joint fit (ball radius / cup radius, in W): hip 0.028 / 0.029 = 0.97; knee 0.029 / 0.030 = 0.97; shoulder 0.017 / 0.018 = 0.94; wrist 0.020 / 0.021 = 0.95; pincer hinge 0.011 / 0.0115 = 0.96. As a share of the part's own length (what the r2 prompts say): upper leg ball 28 percent and knee cup 30 percent of the strut length across (diameters); lower leg ball about 13 percent of its length; claw arm shoulder ball 19 percent and wrist cup 23 percent; palm wrist ball 57 percent of its height and each pincer cup about 33 percent; pincer ball about 22 percent. Hull cups in W: hip cup opening about 1/17 of the hull width, shoulder cup about 1/28.

Six unique meshes; 16 part instances plus riders. Fit check for the critic (runbook step 6, item 2): after scaling each part to its length, every ball should be 0.9 to 1.1 of its mating cup (tightened from 0.8 to 1.25).

**Riders: reuse, no new mesh.** The Rooftop sniper is already built in the game as a primitive rig baked to one skinned mesh, from its canon sheet (`unity/Assets/Hardlight/Runtime/EnemyViews/SniperView.cs`, ASSET-007). The Warden's riders are Rooftop snipers in the lore (`enemy.warden`: "three platforms each carry a Rooftop sniper"), so the Unity view parents a scaled `SniperView` to each platform socket. There is no rooftop-sniper or enforcer GLB in `art/hardlight/meshes/`, and making one would cost a mesh run for a figure already in the game.

## Prompt

One file per part, built from the runbook's prompt rules (only the part, both ends stated, the joint rule sentence, white background, no text): `art/prompts/ASSET-068-{hull,upper-leg,lower-leg,claw-arm,claw-palm,pincer}-r1.txt`, redraw `ASSET-068-pincer-r2.txt`; r2 redraws of the four critic fails: `ASSET-068-{hull,upper-leg,claw-arm,claw-palm}-r2.txt`. References are crops of the canon turnaround, not the whole sheet (`art/hardlight/meshes/warden/crops/`; Scenario hull-front asset_4Cst3qMGPiN8YhTy1VsEAibC, front 3/4 asset_op4grAf2nMx6aXugK7NuTw5L, leg-front asset_XzUyX3ZS7h8Z4BCRniBzDjvT, leg-rear 3/4 asset_tRpWMe7RuRNghHpHR1XnTvhe, claws asset_DzidiDLvRmGgwC4bud8AYqE2). Gemini 3.1 Flash, 1K, 1:1, one image each.

Planned for meshing (not run): Trellis 2 (`model_trellis-2`, 45 CU), resolution 1024, decimationTarget 100000, texture 2048, then cut to budget locally with `art/hardlight/meshes/street-kit/fit/decimate.py` (about hull 15,000, legs and claw parts 4,000 to 6,000 tris). Meshes go to `art/hardlight/meshes/warden/`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 part images | 2026-11-17 | Gemini 3.1 Flash 1K (6) | hull asset_GskzWjkokXg4vr61X7atW2zV, upper leg asset_8M1ntkoabkHXKwWEYTvs89fB, lower leg asset_q2wJmc2XVMA4sfRxTTaGmi4X, claw arm asset_V2TBsmi3ZrLzKefXvEUAb1NQ, claw palm asset_zCmsUsMZMMaaGMFEMNTUUHoZ, pincer asset_Hdy6fNK7rpmhMJFSCEQbaKWZ (retired) | 78 | `art/drafts/ASSET-068/r1/`. Self-check: pincer dropped (a socket ring in the middle of the finger and a second ball at the hook, which breaks the joint rule), moved to `r1/_retired/pincer-r1.png`. For the critic: the hull is drawn nearly straight on, not 3/4; the prompt said five stacks, canon and the drawing have four (the prompt was wrong, the image follows canon); the upper leg's knee cup faces sideways (a clevis ring), not down the axis; the palm is brown-grey, not canon gunmetal |
| r1 pincer redraw | 2026-11-17 | Gemini 3.1 Flash 1K | asset_j5THp87XiRnRjfmByu6Dc3Kx | 13 | `art/drafts/ASSET-068/r1/pincer-r2.png`: one solid hook, one ball, no other joint |
| r2 four redraws | 2026-11-17 | Gemini 3.1 Flash 1K (4: hull, upper leg, claw arm, claw palm) | hull asset_Scfa9ng5CR9dAL6SV5xEnN6P, upper leg asset_9P4ZdfYMv3moc5LoA5BJw9dc, claw arm asset_GddqJwLUohKSgv6EVEnakgTM, claw palm asset_4WP7ms4osx5YfQoHrXeBtrGH | 52 | `art/drafts/ASSET-068/r2/` from the r2 prompts; refs: hull front 3/4 + hull-front crops, upper leg leg-front + leg-rear 3/4, claw arm claws + front 3/4, palm claws. Charged to kr0's 700 CU card. Self-check, no joint-rule break, so no rerolls: hull now three-quarter from front-left and above, four stacks, no chairs, platforms are recessed floors with three thicker posts and a rail (still thinner than asked), but its five or six pipe-mouth cups face forward and outward, not down (watch for the critic); upper leg has one ball on a stem clear of the red ring and an open cup along the axis at the knee, no clevis, length about 3 widths; claw arm has one ball, a solid red collar with no hollow (the stem rises straight out of the collar, no bare gap), a plain smooth elbow bend, open cup only at the wrist; claw palm is cool gunmetal, near upright (a few degrees tilt), two equal cups seen from below, one ball on top, crisp red lamp. Ball and cup sizes are for the critic to measure. |

| m1 meshes | 2026-11-17 | Trellis 2 (`model_trellis-2`), resolution 1024, decimationTarget 100000, texture 2048; then local decimation | hull asset_gCWcZZJwkKAZA7fpCYPzDWWK (from r2/hull.png), lower leg asset_A2kwhurCzpSMYybCS74AXaAt (from r1/lower-leg.png), pincer asset_Mp7694pqRLnSrzbLKC74s6pT (from r1/pincer-r2.png) | 135 | `art/hardlight/meshes/warden/warden-{hull,lower-leg,pincer}.glb`, renders in `warden/renders/`. Hull 14,999 tris, lower leg 6,999, pincer 6,000; 1024 textures. All joints survived (see Mesh notes). Critic's r2 report: hull and lower leg pass; the pincer was meshed as the fixed size the palm is redrawn to fit |
| r3 three redraws | 2026-11-17 | Gemini 3.1 Flash 1K (upper leg 1, claw arm 2 plus 1 safety-blocked send not billed, claw palm 2) | upper leg asset_fGVhdaHca26s7fNx1FGxQV7g, claw arm asset_MQ7ciuzkQveh3VYNFzEPnfdD (try 1 asset_eUHVZBBtSnZbaj4eWRRyzGE2 retired), claw palm asset_UnsB3Kaae271T1BXMEKpdRh1 (try 1 asset_XL5CLcu3Jh5F9eACR5BrrRHp retired) | 65 | `art/drafts/ASSET-068/r3/`, prompts `art/prompts/ASSET-068-{upper-leg,claw-arm,claw-palm}-r3.txt`. Measured (Python on the PNG, rotated to the ball-to-cup axis; length = ball centre to cup-mouth centre; hole = the dark opening): **upper leg pass** ball 32% (target 28, +14%), knee hole 29% (target 30); still tilted 16 degrees. **Claw arm pass** (reroll) ball 21% (target 19, +9%), wrist hole 26% (target 23, +13%); it added a disc hub at the elbow (on canon, no hole). Try 1 kept the r2 sizes (ball 25%, hole 16%): the r2 image as reference pinned them, so the reroll dropped it. **Claw palm fail** (out of rerolls): try 1 was a near copy of r2 (ball 35% of block width, target 62; holes 25%); the reroll (r2 dropped as reference) overshot: ball 59% of the whole height (target 57) but 99% of a narrow block's width (target 62), holes 30% of width (target 33 to 35), hole / ball 0.30 against the plan's 0.58. Against the pincer mesh (ball r 0.0106 W) its cups are 0.58 to 0.91 of the ball depending on which palm size sets the scale. Needs one more round: state the block wider than the ball |
| r4 claw palm | 2026-11-17 | Gemini 3.1 Flash 1K (3, claws crop only as reference) | try 1 asset_B44zuwyhpenxp9SNTqEZPebX (retired), try 2 asset_TFTJfSEw3bk59KQ7VP225NPU (retired), try 3 asset_HMGnxjsxHqig5NjHRUUjzoNo | 39 | `art/drafts/ASSET-068/r4/claw-palm.png` (try 3), prompt `art/prompts/ASSET-068-claw-palm-r4.txt`. **Fail on ball/block, cap reached.** Measured (Python on the PNG): try 1 ball 184 px / block 640 = 0.29, cups 0.33 to 0.38; try 2 ball 211 / 540 = 0.39 (0.47 of the front face); try 3 ball 230 / 592 = 0.39, cup mouth ring 0.38 of block, dark hole 0.21. Block now wide, one lamp, upright, cups open and equal, but the ball stays at about 0.4 of the block width whatever the stated fraction (target 0.62); the model undershoots ball size and overshoots block width. Idea for a next round (needs kr0): draw the ball and block as two images and join them, or scale the ball in a local edit, or accept ball 0.39 and size the palm mesh to the pincer's ball instead |
| m2 meshes | 2026-11-17 | Trellis 2 (`model_trellis-2`), resolution 1024, decimationTarget 100000, texture 2048 (as m1); then local decimation | upper leg asset_y7CB8Qdpj9snr7ReKLcUgB5y (from r3/upper-leg.png), claw arm asset_thadXPkFPXv9A6uGErdFYL9P (from r3/claw-arm.png), claw palm asset_sK9aCZByn9tnG54ZvQ765V7A (from r4/claw-palm.png) | 135 | `art/hardlight/meshes/warden/warden-{upper-leg,claw-arm,claw-palm}.glb`, renders `renders/warden-{upper-leg,claw-arm,claw-palm}-views.png` (blue = fitted ball, pink = fitted cup mouth). Upper leg 6,998 tris, claw arm 9,123 (6,999 before the wrist carve), palm 6,000; 1024 textures. Critic's three risks: **upper-leg ball fused to the strut top: no** (ball clear on a bare stem, 272 inliers); **elbow disc read as a ball: no** (a flat disc; the ball fit stays at the shoulder, three RANSAC seeds agree within 4 percent); **claw-arm wrist cup filled in: yes** (the end came out as a shallow dome, its centre 0.04 raw proud of the rim), fixed locally at 0 CU (row below). Knee bore and both palm pincer bores open and deep (`renders/warden-cup-fits-depth.png`) |
| m2 local edits | 2026-11-17 | Python, local (`fit/carve.py`, `fit/palmball.py`) | none | 0 | **Claw arm wrist carve:** the filled end was subdivided twice and the vertices inside r 0.11 (raw units) pushed 0.13 down the end axis into an open bore with a steep wall, floor texels darkened; bore r 0.0193 W at the rig scale, depth about 1.2 ball radii. A few ragged rim triangles remain (texture pass). **Claw palm ball scale** (kr0: no redraw): in the palm mesh the vertices above a cut plane on the stem (y 0.16 raw, just above the block's top collar) were scaled about the fitted ball centre by 1.317, with a smoothstep blend from 1.0 at the cut to 1.317 at the ball's underside and a lift of 0.317 ball radii so the stem keeps its length; same faces and UVs, nothing tears. Ball r 0.0142 to 0.0187 W (refit r 0.17707 raw against 0.17702 asked), now 0.54 of the block width (was 0.41; plan 0.62); wrist ratio 0.97 against the carved arm cup after the arm's 0.89 nudge. Original kept as `warden-claw-palm.raw.glb` (same pivot and scale), `renders/warden-claw-palm-raw-views.png` |
| assembly | 2026-11-17 | Python, local (`fit/cupview.py`, `fit/prep_parts.py`, `fit/assemble.py`, `fit/previews.py`, `fit/cmp.py`) | none | 0 | Runbook steps 8 to 11. `warden.rig.json` (16 instances, hull cups, joints, 2 empty rider platform sockets), `warden-assembled.glb` (125,233 tris, feet on y = 0), `warden-assembled-preview.jpg`, `warden-joints-preview.jpg`, `warden-vs-canon.jpg`. Every joint 0.94 to 1.05 (Mesh notes, m2). Visible differences from canon listed in Mesh notes for kr0 and the critic |
| fix round a1 | 2026-11-17 | Python, local (`fit/thicken.py`, `fit/retex.py`, `fit/faceid.py`, `fit/assemble.py`, `fit/clipcheck.py`, `fit/previews.py`, `fit/cmp.py`) | none | 0 | Critic `feedback/synthetic/critic/2026-11-17-asset-068-assembly.md` (fix first), ranked actions 1 to 6, all local. Hips seated 1.6 ball radii and wrists 1.9 (were 0.9); hull back vent and its glyphs painted out to the plain panel red; legs, palms, pincers, arms remapped to warm gunmetal (pincers pale), belly and stubs darkened and softened; leg pose (0.62, -0.10, +/-0.78); upper-leg skin x1.4 with a thicker stem and a knee collar; blades x1.5 across; claw arms x1.3 across. Balls and cups untouched: every joint ratio unchanged, 0.94 to 1.05. Rebuilt `warden-assembled.glb` (126,513 tris), `warden-assembled-preview.jpg`, `warden-joints-preview.jpg`, `warden-vs-canon.jpg`, `warden.rig.json`. Prior GLBs are in git history (commit 7da0b5d). Details in Mesh notes (fix round a1) |

Total 517 CU of kr0's 700 CU card (91 r1 + 52 r2 + 135 m1 + 65 r3 + 39 r4 + 135 m2; Scenario usage for the project on 2026-11-17 reads 517). Critic (steps 10 and 11): fix first; fix round a1 done at 0 CU, so still 517. Next: the critic re-checks a1, then kr0's marks; then step 12 (Unity import from `warden.rig.json`).

## Mesh notes (m1, runbook step 7)

Local tools (this container had no pymeshlab OpenGL libs and no three.js): `art/hardlight/meshes/warden/fit/decimate_fs.py` is `street-kit/fit/decimate.py` with `fast_simplification` for the quadric decimation and no normalising (the ground-sheet drop is off for parts); `fit/pivot.py` sets the pivot and scale and fits the ball (the runbook's two-normals RANSAC); `fit/render.py` is a numpy software rasteriser (textured, Lambert, optional depth map); `fit/axis.py` measures a part image along its ball-to-cup axis.

Units and pivots: every GLB is in hull widths (W = 1.0), orientation as Trellis gave it (Y up; the hull's face toward +Z; the lower leg's drawn side faces +X; the pincer's drawn side faces -Z).

| Part | Tris | Scale and pivot | Joint check |
| --- | --- | --- | --- |
| Hull | 14,999 | width 1.0, 0.51 tall, 0.57 deep; pivot at base centre | Six cups survive as open bores: four hip stubs at the belly corners and two small shoulder stubs at the front middle (depth renders `renders/warden-hull-cups-depth-*.png`: each stub mouth reads about 0.35 of the hull's depth range below its rim). The front hip and shoulder cups open forward and down, the rear hips down, as the critic said: seat each ball along its own cup axis in step 8. The cup interiors are painted grey, not black (texture only) |
| Lower leg | 6,999 | longest side 0.46; pivot at the knee ball centre | Ball survives, round on its stem (fit r = 0.0305 W, plan 0.029, 1.05; 102 inliers); a little faceted at 7k. Blade is thin (0.065 W across), as the critic warned |
| Pincer | 6,000 | longest side 0.10; pivot at the hinge ball centre | Ball survives (fit r = 0.0106 W, plan 0.011, 0.96; 309 inliers); stem intact. Rivets are lost in the texture |

Renders (front 0, side 90, three-quarter -35 degrees; blue circle = the fitted ball): `art/hardlight/meshes/warden/renders/warden-{hull,lower-leg,pincer}-views.png`.

## Mesh notes (m2 and assembly, runbook steps 7 to 11)

New local tools in `art/hardlight/meshes/warden/fit/`: `wj.py` (RANSAC sphere fit, ball and cup), `zbuf.py` and `cupview.py` (bore fit: for a cup, search view directions within 40 degrees of a start axis and keep the one where the bore's opening is largest; that direction is the cup axis, sqrt(area/pi) its radius, the pit centre at rim depth its mouth), `hullcups.py` (first pass that found the six hull bores' start points), `carve.py` and `palmball.py` (the two local edits), `prep_parts.py` (pivot and plan scale, writes `fit/parts.json`), `assemble.py` (seats and rig), `scene_render.py`, `previews.py` and `cmp.py` (previews and canon comparison). Python 3 in a venv with trimesh, xatlas, scipy, fast-simplification, Pillow; no GL.

Units and pivots as for m1: hull widths (W = 1.0), pivot at the ball centre, orientation as Trellis gave it: the upper leg lies along local X (ball at the origin, knee cup toward -X); the claw arm's ball is up (+Y), its elbow bends toward -X and the wrist cup opens down and toward +X; the palm's ball is up, its two pincer cups open down (-Y) side by side along X, the lamp faces +Z.

| Part | Tris | Plan length (W) | Ball r (W, plan scale) | Cup r (W, plan scale) |
| --- | --- | --- | --- | --- |
| Upper leg | 6,998 | 0.20 | 0.0287 | knee 0.0233 (bore 0.7 of the raw length deep) |
| Claw arm | 9,123 | 0.18 | 0.0165 | wrist 0.0216 (carved) |
| Claw palm | 6,000 | 0.07 wide | 0.0187 (edited; raw 0.0142) | pincer a 0.0110, b 0.0110 |

Hull cups (fitted on `warden-hull.glb`, then left and right averaged into one symmetric pair; raw values in the rig): front hips r 0.0346 / 0.0341, axis forward-down-out (0.30, -0.65, 0.70); rear hips r 0.0297 / 0.0318, axis back-down-out (0.31, -0.69, -0.65); shoulders r 0.0143 / 0.0139 at the very front of the belly (x 0.114, y 0.028, z 0.221), axis forward and down (0.11, -0.57, 0.81). The shoulder stubs are lower and more forward than the m1 note guessed (the first fits landed on the stub bodies; the depth crops in `renders/warden-cup-fits-depth.png` show the final circles on the bores).

**Joints after the scale nudges** (upper leg x1.12 = 0.224 W long, lower leg x0.90 = 0.414 W, claw arm x0.89 = 0.16 W, palm and pincer x1.0; every ball 0.9 ball radii inside its cup mouth, along that cup's own axis):

| Joint | Ball r (W) | Cup r (W) | Ratio |
| --- | --- | --- | --- |
| Hip, front (x2) | 0.0321 | 0.0343 | 0.94 |
| Hip, rear (x2) | 0.0321 | 0.0307 | 1.05 |
| Knee (x4) | 0.0275 | 0.0261 | 1.05 |
| Shoulder (x2) | 0.0146 | 0.0141 | 1.04 |
| Wrist (x2) | 0.0187 | 0.0193 | 0.97 |
| Pincer hinge a (x2) | 0.0106 | 0.0110 | 0.96 |
| Pincer hinge b (x2) | 0.0106 | 0.0111 | 0.96 |

At plan scale (no nudge) the hip would be 0.84 front and the knee 1.31: the upper leg's knee bore came out smaller than drawn, so the upper leg is up 12 percent and the lower leg down 10 percent, both inside 15 percent. On the raw (unsymmetrised) cups the hips read 0.93 to 1.08.

**Neutral stance** (`warden.rig.json`, `params`): legs splayed on the diagonals, upper legs 25 to 40 degrees off their cup axes, out and a little down (0.74, -0.25, +/-0.60); blades hang from the knee with a 12 degree outward lean, spikes out; claw arms forward and down from the shoulder stubs (0.10, -0.80, 0.45), elbows out, palms near upright (34 degrees off the wrist axis, lamp forward), the two pincers of each palm opened 8 degrees and bulging outward with the hooks curling toward each other. Ground at y = -0.372 in the hull frame (the assembled GLB is shifted so the feet stand on y = 0); 0.88 W from ground to stack tops (canon about 0.87). Claws end 0.11 W above the ground. Nothing crosses the hull: the closest approach of each upper leg to the hull away from its own ball is 0.004 to 0.012 W (the strut passes just under the belly stub rim), the claw arms 0.03 W.

**Rider sockets:** two empty platform sockets in the rig (`hull.sockets.rider_platform_{l,r}`, floor at (+/-0.40, 0.235, -0.01) in the hull frame, up +Y, facing +Z) for the reused Rooftop sniper view. The previews show a red box figure on each, preview only; nothing is in the GLB.

**Visible differences from canon** (`warden-vs-canon.jpg`, for the critic and kr0):

1. Legs: canon draws thick jointed struts, an upper strut down to a low round knee hub, then a strut rising to the blade hub; the mesh has one slim straight strut nearly level out to the blade top, so the legs read thinner and spindlier and the knee hub is missing.
2. Blades: canon's blades are broad and curved and rise above the knee; the mesh blades are flat, thin edge-on in the front view, and start at knee height.
3. Side view: canon splays the front and rear legs well past the hull's nose and tail; the mesh legs splay less fore and aft.
4. Claw arms: canon's are thicker, with red rings at shoulder and wrist and pale gunmetal pincers close under the face; the mesh arms are thin, the palm is a plain box block, the pincers are dark, large C hooks.
5. Colour: the mesh legs and palms are a cool blue-grey; canon's gunmetal is warm brown-grey. Belly stubs and cup interiors are grey, not dark.
6. Hull back: Trellis invented a dark mouth-like vent with red lights in the rear panel; canon has a plain red recessed panel there.
7. Hull: the face block is taller and boxier than canon's rounded one; wings and hazard bands, the eye cluster, the teeth and the four perforated stacks match.
8. Riders and seated pilots are not modelled (sockets only), as planned.
9. No ink lines (Unity draws them).

## Mesh notes (fix round a1, critic actions 1 to 6)

All edits are local and cost 0 CU. They rebuild from the committed m2 parts in this order: `fit/thicken.py` (geometry), then `fit/retex.py` (texture), then `fit/assemble.py` with `params` as in `warden.rig.json`. Faces and UVs stay the same except for the knee collar. Each part keeps its pivot, its ball and its cups. `fit/parts.json` records the new face counts and the new lower-leg tip.

1. **Seating.** The rig now has a seat depth for each joint: `seat_hip` 1.6 and `seat_wrist` 1.9 ball radii, against 0.9 before. The knee, shoulder and pincers stay at 0.9. At 1.3 the upper leg's thin pin neck still showed between the stub and the tube, so the neck is now a stem (x2.2, radius 0.018 W, still inside both bores) and the hips sit at 1.6. In the 3/4 below view, the hip stub rim now wraps the leg stem. At wrist 1.3 the palm's stem still showed, because the palm hangs 34 degrees off the wrist cup's axis, so the wrist sits at 1.9. At 2.3 the block butts against the arm. The critic saw an "empty hex stub beside the leg" in the joints preview front view. That stub is the **shoulder** stub, 0.14 W inboard. The joints row draws only the hull and the leg, so the stub looks empty there. In the full assembly the claw arm sits in it.
2. **Back vent.** `fit/faceid.py` renders the hull from the back and maps each pixel to the face drawn there. The faces inside the convex outline of the dark hole, and behind z -0.12, are painted plain panel red (160, 49, 49), sampled from the back panel, at 0.86 for the recess, with a light mottle. That covers the walls, the teeth and the red glyphs: 826 faces. The faces further forward are the front mouth, seen through the hole, and stay. The hazard bands are untouched. The hull, rendered from the back, both sides, the front, the top and below, shows no glyph or text-like marks. What remains are the side grilles (bars) and the front eye dots, which canon has.
3. **Metal colour.** The non-red texels of the upper leg, lower leg, claw arm, palm and pincers are remapped to a warm gunmetal tint (1.07, 1.00, 0.90). Red paint and hazard yellow are kept by a soft mask. Target mean luminance: upper leg 92, lower leg 98, arm 82, palm 88, pincers 148 (pale). Canon samples: struts (125,116,102) lit and (69,64,59) in shade, pincers (165,152,130). The hull belly and stubs below the hazard band go to dark warm gunmetal (mean 62; canon belly (61,50,44)) with a 1.6 px blur that softens the stair-stepped texels. The front teeth stay white.
4. **Legs.** The rig's `leg_front` and `leg_rear` change from (0.744, -0.248, +/-0.595) to (0.62, -0.10, +/-0.78): the upper leg rises 9 degrees and splays 13 degrees further fore and aft. With the leg level (y 0.0) the stance was 0.82 W, against 0.87 in canon, so -0.10 is the compromise. Height from the ground to the stack tops is now 0.837 W (was 0.881; canon about 0.87). The claws end 0.08 W above the ground (was 0.11). In the upper leg, the outer skin is scaled x1.4 across the axis. A ray test keeps the knee-bore wall and floor in place, so engraved panels on the skin scale with it. The scale ramps in from the stem and tapers to x1.16 at the knee mouth, so the bent lower-leg stem clears the lip. A gunmetal collar ring (r 0.039 to 0.043, 0.026 long, set 0.016 back from the mouth; part units, x1.12 in the rig) gives the knee its hub. At rig scale the tube is now about 0.088 W across, against 0.063 before.
5. **Blades.** The blade body is x1.5 across (local Z, the spike edge outward). It is anchored on the inner edge for each 0.03 W slab. The spikes shift outward without stretching, and the ball and neck stay in place. The blade now reads broad in the front view.
6. **Claw arms.** The arm is x1.3 across its bent centre line (ball to elbow to wrist), using a soft blend of the two segments. The ball and the carved wrist bore are kept.

**Joints after a1.** No ball or cup radius changed, so the ratios are as in m2:

| Joint | Ball r (W) | Cup r (W) | Ratio | Seat (ball radii) |
| --- | --- | --- | --- | --- |
| Hip, front (x2) | 0.0321 | 0.0343 | 0.94 | 1.6 |
| Hip, rear (x2) | 0.0321 | 0.0307 | 1.05 | 1.6 |
| Knee (x4) | 0.0275 | 0.0261 | 1.05 | 0.9 |
| Shoulder (x2) | 0.0146 | 0.0141 | 1.04 | 0.9 |
| Wrist (x2) | 0.0187 | 0.0193 | 0.97 | 1.9 |
| Pincer hinge a (x2) | 0.0106 | 0.0110 | 0.96 | 0.9 |
| Pincer hinge b (x2) | 0.0106 | 0.0111 | 0.96 | 0.9 |

**Crossing check** (`fit/clipcheck.py`). The parts are not watertight, so the check counts the edges of a part that pass through a triangle of another part, measured from the part's own ball:

- **Hull top: nothing reaches it.** Every crossing is at belly height, y 0.11 or lower in the hull frame. The stack tops are at 0.51.
- **Legs and claws: no contact.** Legs against claw arms, front legs against rear legs, and the two pincers of each palm do not cross.
- **Knees: within the cup.** The crossings stay within 1.7 ball radii, the ball inside its cup.
- **Hips: the tube root sits in the stub.** The upper-leg tube's first 0.02 W sits inside its hip stub (crossings out to 0.088 W from the ball, which is 2.7 ball radii). This is the seat the critic asked for, and it is why the closest belly clearance away from the ball is now 0.0004 to 0.0014 W.
- **Wrists: the block top sits in the bell.** The palm block's top collar sits inside the arm's wrist bell (out to 0.05 W, 2.65 ball radii).
- **Shoulders: the collar sits in the stub.** The claw arm's shoulder collar sits inside its stub (out to 0.045 W). In m2 the arm crossed 2.17 ball radii from its ball, so this is unchanged in kind.
- **Left against right.** The left and right counts differ because the raw hull is not quite symmetric.

**Still different from canon** (critic items 7 to 11, left for the Unity ink and material pass):

- The face block is boxier than canon's.
- The riders are sockets only.
- The side grilles are invented.
- There are no ink lines, and the red is glossy.
- The blades still hang from the knee: canon's rise above it, which needs a redraw.
- The palms are still plain blocks.

## Open for kr0

- Riders: the canon sheet draws seated red pilots at railed consoles; the lore says Rooftop snipers. The plan reuses the in-game Rooftop sniper rig. Which do you want on the platforms?
- Rider count: the canon sheet shows two platforms (wing tips); the lore says three. The hull image follows canon (two).
- Size: the lore gives a 6 x 6 m body 5 m up; the style notes say about 28 to 35 m tall. The meshes are made scale-free; the view sets the size.

## kr0's marks

kr0 marked keep on the Review Desk (submission sub-20261118015943-313, 2026-11-18, no note): the fix-round a1 parts, rig and assembly are canon. Canon files stay in `art/hardlight/meshes/warden/` (as the tick drone's ASSET-049).

None yet.
