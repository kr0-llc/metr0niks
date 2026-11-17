---
id: ASSET-068
name: "Warden (Uplink boss) part meshes"
category: enemy
status: drafting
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
canon: []
tags: [ink, enemies, boss, warden, quadruped, crab, mesh, trellis, uplink, hardlight]
canon_tags: []
updated: 2026-11-17
---

## Why

kr0, 2026-11-17: build the Warden boss from concept to in-game mesh with animations; it becomes the Uplink boss. The concept is canon and is not redrawn: `art/characters/warden/canon/turnaround-v1.jpg` (ASSET-010, kept 2026-11-02). This spec covers runbook steps 3 to 6 (`art/hardlight/meshes/MESH-RUNBOOK.md`); meshing (step 7 on) waits for the critic and kr0's 700 CU card.

**Budget:** this run is capped at 100 CU, under the no-card limit. kr0 has a card open for 700 CU (pending) that would cover the Trellis 2 meshes (6 parts at 45 CU = 270 CU, plus redraws).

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

Lengths are shares of the hull width W, read off the canon front view (W = 483 px at the sheet's native 2400 px; side and rear 3/4 views agree within about 15%). Legs are foreshortened in the front view, so lengths are measured joint to joint along the drawn part.

| # | Part (mesh) | Top / inner end | Bottom / outer end | Length (x W) | Used | Mirroring |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Hull (with face, eye cluster, mouth, 4 stacks, 2 railed platforms, belly) | none (root) | 4 open hip cups under the corners; 2 smaller open shoulder cups under the front belly | 1.00 wide, 0.52 deep, 0.37 tall (stacks add 0.17) | 1 | symmetric, one mesh |
| 2 | Upper leg (gunmetal strut, red ring band) | hip ball on a short stem | open knee cup | 0.20 | 4 | one mesh serves all four; mirror for the left side |
| 3 | Lower leg (shin strut fused to the red spiked blade and foot tip) | knee ball on a short stem, on the inner face of the strut | pointed gunmetal foot tip | 0.46 (blade top to tip); knee ball about 0.2 of the way down | 4 | one mesh serves all four; mirror for the left side, spikes face out |
| 4 | Claw arm (segmented gunmetal, red shoulder collar, rigid elbow) | shoulder ball; the red collar rides on the arm | open wrist cup | 0.13 | 2 | one mesh, mirrored |
| 5 | Claw palm (gunmetal block, red lamp) | wrist ball | 2 open pincer cups side by side | 0.05 | 2 | one mesh, mirrored |
| 6 | Pincer (one hooked finger) | hinge ball | hooked tip | 0.08 | 4 | one mesh; two per palm, mirrored to face each other |
| - | Riders | reuse, no mesh | | about 0.10 tall at the Warden's scale | 2 (lore: 3) | see below |

Six unique meshes; 16 part instances plus riders. Fit check for the critic (runbook step 6, item 2): after scaling each part to its length, every ball should be 0.8 to 1.25 of its mating cup.

**Riders: reuse, no new mesh.** The Rooftop sniper is already built in the game as a primitive rig baked to one skinned mesh, from its canon sheet (`unity/Assets/Hardlight/Runtime/EnemyViews/SniperView.cs`, ASSET-007). The Warden's riders are Rooftop snipers in the lore (`enemy.warden`: "three platforms each carry a Rooftop sniper"), so the Unity view parents a scaled `SniperView` to each platform socket. There is no rooftop-sniper or enforcer GLB in `art/hardlight/meshes/`, and making one would cost a mesh run for a figure already in the game.

## Prompt

One file per part, built from the runbook's prompt rules (only the part, both ends stated, the joint rule sentence, white background, no text): `art/prompts/ASSET-068-{hull,upper-leg,lower-leg,claw-arm,claw-palm,pincer}-r1.txt`, redraw `ASSET-068-pincer-r2.txt`. References are crops of the canon turnaround, not the whole sheet (`art/hardlight/meshes/warden/crops/`; Scenario hull-front asset_4Cst3qMGPiN8YhTy1VsEAibC, front 3/4 asset_op4grAf2nMx6aXugK7NuTw5L, leg-front asset_XzUyX3ZS7h8Z4BCRniBzDjvT, leg-rear 3/4 asset_tRpWMe7RuRNghHpHR1XnTvhe, claws asset_DzidiDLvRmGgwC4bud8AYqE2). Gemini 3.1 Flash, 1K, 1:1, one image each.

Planned for meshing (not run): Trellis 2 (`model_trellis-2`, 45 CU), resolution 1024, decimationTarget 100000, texture 2048, then cut to budget locally with `art/hardlight/meshes/street-kit/fit/decimate.py` (about hull 15,000, legs and claw parts 4,000 to 6,000 tris). Meshes go to `art/hardlight/meshes/warden/`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 part images | 2026-11-17 | Gemini 3.1 Flash 1K (6) | hull asset_GskzWjkokXg4vr61X7atW2zV, upper leg asset_8M1ntkoabkHXKwWEYTvs89fB, lower leg asset_q2wJmc2XVMA4sfRxTTaGmi4X, claw arm asset_V2TBsmi3ZrLzKefXvEUAb1NQ, claw palm asset_zCmsUsMZMMaaGMFEMNTUUHoZ, pincer asset_Hdy6fNK7rpmhMJFSCEQbaKWZ (retired) | 78 | `art/drafts/ASSET-068/r1/`. Self-check: pincer dropped (a socket ring in the middle of the finger and a second ball at the hook, which breaks the joint rule), moved to `r1/_retired/pincer-r1.png`. For the critic: the hull is drawn nearly straight on, not 3/4; the prompt said five stacks, canon and the drawing have four (the prompt was wrong, the image follows canon); the upper leg's knee cup faces sideways (a clevis ring), not down the axis; the palm is brown-grey, not canon gunmetal |
| r1 pincer redraw | 2026-11-17 | Gemini 3.1 Flash 1K | asset_j5THp87XiRnRjfmByu6Dc3Kx | 13 | `art/drafts/ASSET-068/r1/pincer-r2.png`: one solid hook, one ball, no other joint |

Total 91 CU of the 100 CU cap. Next: the critic (runbook step 6) on the six images in `r1/`, then redraws within the 700 CU card, then Trellis 2.

## Open for kr0

- Riders: the canon sheet draws seated red pilots at railed consoles; the lore says Rooftop snipers. The plan reuses the in-game Rooftop sniper rig. Which do you want on the platforms?
- Rider count: the canon sheet shows two platforms (wing tips); the lore says three. The hull image follows canon (two).
- Size: the lore gives a 6 x 6 m body 5 m up; the style notes say about 28 to 35 m tall. The meshes are made scale-free; the view sets the size.

## kr0's marks

None yet.
