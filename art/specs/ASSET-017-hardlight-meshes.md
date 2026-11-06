---
id: ASSET-017
name: "Hardlight ink meshes: Breaker parts, Police walker, Riot drone"
category: mech
status: canon
owner: art-director
lore_ids: [faction.crew, frame.breaker, faction.government]
target: mesh
size: GLB, under 15k triangles each
format: glb
tool: scenario
model: "Gemini 3.1 Flash (clean ink refs) then Tripo P2 image-to-3D"
credit_budget: 100
reference_images: [art/ink-poc/breaker-ref.jpg, art/boards-hardlight/ink-players-b.jpg, art/characters/police-walker/canon/turnaround-v2.jpg, art/characters/riot-drone/canon/turnaround-v3.jpg]
canon: [art/hardlight/meshes/breaker-arm-bunker.glb, art/hardlight/meshes/breaker-arm-bunker-ref.jpg, art/hardlight/meshes/breaker-arm-minigun.glb, art/hardlight/meshes/breaker-arm-minigun-ref.jpg, art/hardlight/meshes/breaker-leg.glb, art/hardlight/meshes/breaker-leg-ref.jpg, art/hardlight/meshes/breaker-torso.glb, art/hardlight/meshes/breaker-torso-ref.jpg, art/hardlight/meshes/police-walker.glb, art/hardlight/meshes/police-walker-ref.jpg, art/hardlight/meshes/riot-drone.glb, art/hardlight/meshes/riot-drone-ref.jpg]
updated: 2026-11-06
---

## Why

kr0, 2026-11-02: "we want to make this be more ink aesthetic. use scenario tripo mesh like from metr0nik hardlight proof of concept artboard." Meshes for the Hardlight prototype, built part by part so they mount on the procedural rig's pivots (`research/2026-11-01-ink-poc-findings.md`). Drafts, not canon; kr0 asked to use them in the prototype before marking.

Credit note: `credit_budget` here is the spec-check ceiling (100). kr0's actual allowance for this job was 1,600 CU in total. Actual spend: 1,570 CU, six Tripo P2 runs (240 CU each, 1,440) and ten Gemini 3.1 reference images (13 CU each, 130: six first tries and four redraws). Each Tripo run is one mesh.

## Look

- Breaker parts (torso and cockpit, minigun arm, pile-bunker arm, one leg): ink look, pink and slate plates, cyan accents, crew graffiti, matching `art/ink-poc/breaker-ref.jpg`.
- Each part is its own clean reference on white, neutral pose, joint sockets bare, so it can mount on a pivot.
- Police walker: turret-less red quadruped on gunmetal, wedge plow, hazard bands, from `art/characters/police-walker/canon/turnaround-v2.jpg`.
- Riot drone: red pod, one red lamp eye, four hazard-banded rotors.
- Government is red, never pink or cyan; the crew never red (art bible).
- Target under 15,000 triangles per mesh.

## Prompt

`art/prompts/ASSET-017-breaker-torso-r1.txt`, `-breaker-arm-minigun-r1.txt`, `-breaker-arm-bunker-r1.txt`, `-breaker-leg-r1.txt`, `-police-walker-r1.txt`, `-riot-drone-r1.txt`. Redraws after r1 failed (whole mech, whole mech, biped): `-breaker-torso-r2.txt`, `-breaker-arm-minigun-r2.txt`, `-police-walker-r2.txt`. Tripo P2 settings from `art/ink-poc/README.md`, with face limit 14,000.

## Runs

Outputs are in `art/hardlight/meshes/` (README with asset ids, triangles and rigger pivots; `review.html` for kr0's marks). Drafts only.

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 refs | 2026-11-02 | Scenario, Gemini 3.1 (6 images, 1K, 1:1) | hSmJX2LwDQFDaTdjJgUoc915, TxcZp1xBvnStJhyfAfuXaBFq, tzSsP3NtzvnjBU9yEDfsmXMn, Z2Wm55Uy43KBPBsY5aHpFh52, djszHZmiav8r43QiM3vrunux, E5WNoBufVSCDb8uLMtWfsKze | 78 | Kept bunker arm, leg and drone. Dropped torso and minigun arm (drew the whole mech) and the walker (a humanoid biped, not a quadruped). Moved to `_retired/`. |
| r2 refs | 2026-11-02 | Scenario, Gemini 3.1 (4 images) | rSrT7KSLETHUY5Qyn4LnCrv2 (torso), CGbBmrLfJQ1aFKs2DpFjVNvh (minigun arm), sg25ANAQgAvEzmzddbpooSzJ and yj9fGH7SPckrCfnPtpWjzwGW (walker, two steps) | 52 | Cropped single-part references fixed torso and minigun arm. The walker needed two steps: a crop of the canon turnaround gave the right quadruped but a grey render look; a redraw with the Breaker as style reference gave ink on white. |
| r1 meshes | 2026-11-02 | Scenario, Tripo P2 image-to-3d, pbr off, detailed texture, face limit 14,000 | s1B4eQXERU4Z76oPPTA6ZXZ5 (torso), eFShfhR3kzGcaB17j2W7rT2L (minigun arm), HLzXCvDQgUiBgNBJAiNhgHU5 (bunker arm), fWpMqdrd2ZYbQRGShKA5zEe8 (leg), 4ixPQEuw964Xv4GnVTNojXfV (walker), wpMiMdrkoHQH597RdAQ2hzW7 (drone) | 1,440 | Six GLBs, 13,092 to 14,675 triangles each, 4096 px texture, about 4 MB each. All six read as the reference in the Scenario render. Total job 1,570 CU, inside the 1,600 allowance. |

Self-check: no failures left before kr0 sees it. Open points are listed on the review page: the bunker arm is an L shape, the minigun arm has a bent elbow, parts are each normalised to 1.0 and need relative scaling, pivots are estimates (README).

Canon: kr0 marked keep on the Review Desk on 2026-11-06 (`feedback/human/2026-11-06-review-desk-marks.md`). The files stay where they were made (not drafts): `art/hardlight/meshes/breaker-arm-bunker.glb`, `art/hardlight/meshes/breaker-arm-bunker-ref.jpg`, `art/hardlight/meshes/breaker-arm-minigun.glb`, `art/hardlight/meshes/breaker-arm-minigun-ref.jpg`, `art/hardlight/meshes/breaker-leg.glb`, `art/hardlight/meshes/breaker-leg-ref.jpg`, `art/hardlight/meshes/breaker-torso.glb`, `art/hardlight/meshes/breaker-torso-ref.jpg`, `art/hardlight/meshes/police-walker.glb`, `art/hardlight/meshes/police-walker-ref.jpg`, `art/hardlight/meshes/riot-drone.glb`, `art/hardlight/meshes/riot-drone-ref.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-06 | r1 meshes | keep | keep |
