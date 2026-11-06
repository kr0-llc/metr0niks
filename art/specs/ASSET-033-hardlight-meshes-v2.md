---
id: ASSET-033
name: "Hardlight meshes v2, tranche A: split Breaker parts, walker parts, rubble"
category: mech
status: canon
owner: art-director
lore_ids: [faction.crew, frame.breaker, faction.government]
target: mesh
size: GLB, mech parts under 10k triangles, props under 4k
format: glb
tool: scenario
model: "Gemini 3.1 Flash (clean ink refs) then Tripo P2 image-to-3D"
credit_budget: 100
reference_images: [art/ink-poc/breaker-ref.jpg, art/hardlight/meshes/breaker-leg-ref.jpg, art/hardlight/meshes/breaker-arm-minigun-ref.jpg, art/hardlight/meshes/police-walker-ref.jpg]
canon: [art/hardlight/meshes/v2/breaker-barrels.glb, art/hardlight/meshes/v2/breaker-barrels-ref.jpg, art/hardlight/meshes/v2/breaker-minigun-housing.glb, art/hardlight/meshes/v2/breaker-minigun-housing-ref.jpg, art/hardlight/meshes/v2/breaker-shin.glb, art/hardlight/meshes/v2/breaker-shin-ref.jpg, art/hardlight/meshes/v2/breaker-thigh.glb, art/hardlight/meshes/v2/breaker-thigh-ref.jpg, art/hardlight/meshes/v2/rubble-pile.glb, art/hardlight/meshes/v2/rubble-pile-ref.jpg, art/hardlight/meshes/v2/walker-body.glb, art/hardlight/meshes/v2/walker-body-ref.jpg, art/hardlight/meshes/v2/walker-leg.glb, art/hardlight/meshes/v2/walker-leg-ref.jpg]
updated: 2026-11-06
---

## Why

kr0 approved generating the style review's model list ("yes iterate"): `feedback/synthetic/2026-11-02-hardlight-style-review.md` section 2, tranche A (Tier 1). The v1 leg and minigun arm are single rigid meshes, so knees never fold and barrels never spin; the walker is a sled. v2 splits them at the joints. 

Credit note: `credit_budget` here is the spec-check ceiling (100). kr0 approved the style review list ("yes iterate"); the cap for this job was 2,000 CU and the actual spend 1,784 CU.

## Look

- Breaker parts: tan and rust plates, dark gunmetal joints, glowing pink lights, ink linework matching `art/ink-poc/breaker-ref.jpg`. Per the art-director brief this is tan/rust with pink lights (v1 was pink and slate); mixing the two sets on one mech needs kr0's call.
- Each part drawn alone, straight pose, joint sockets bare, so it mounts on a rig pivot.
- Police walker body and leg: red on gunmetal, hazard bands, no pink or cyan, no turret (as the canon turnaround).
- Rubble: slate grey concrete, rust rebar, no pastel neon.
- Triangles: mech parts under 10k, props under 4k.

## Prompt

`art/prompts/ASSET-033-<name>-r1.txt` for breaker-thigh, breaker-shin, breaker-minigun-housing, breaker-barrels, walker-body, walker-leg, rubble-pile. The walker-body redraw was sent with an extended prompt (hull only, delete every leg, seen from below); its text is not saved as a file. Tripo P2: pbr off, detailed texture, original-image alignment, delight off, align image, auto size, face limits 6,000 (thigh, shin, housing), 3,000 (barrels, rubble), 5,000 (walker leg), 8,000 (walker body).

## Runs

Outputs in `art/hardlight/meshes/v2/` (README with ids, triangles, pivots; `review.html` section v2 for kr0's marks). Drafts only.

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 refs | 2026-11-02 | Scenario, Gemini 3.1 (7 images, 1K, 1:1) | 7b1YZbo9ioo7PdRQYdXXtkGY, Vxo55EBszgabx9Ht2gsKruhV, wajd3toGoi9x72utbsN5Bore, 2QgqoLnzDJYQVKJY4Bxv9jus, su1puj6qAicJ461DNCgLKBTx, 7sjGe4xnJgUy4DDQKtYNdcUi, FezX9c7NrBuWa3DXwNtZFy4h | 91 | Six kept. Walker body dropped: it still drew four legs (moved to `_retired/`). |
| r2 ref | 2026-11-02 | Scenario, Gemini 3.1 (1 image) | DGphrV3iSi479LoGnFoUhy4D | 13 | Walker body redraw, hull only with four bare sockets. Kept. |
| r1 meshes | 2026-11-02 | Scenario, Tripo P2 image-to-3d (7 jobs) | tXq4KPQNwADPqQZR1GxkJwhx, HRmPjb4WA21finx7YpCnA5Ka, XxtUA4AR9ptppJLh6JBP5An1, TgpiXyXuFZ5ht4eW3efVriR2, gdGdAtum91QhwpC125LgCUA3, 9oFj3F2T4dpVnEhgedBUZFCn, UHRQYX5xbJbhh5E6BYoMF9EC | 1,680 | Seven GLBs, 2,781 to 8,567 triangles. Total 1,784 CU of 2,000. |

Self-check: no fused or wrong part left after the walker-body retry. Open points: thigh and shin are tan/rust, not v1's pink/slate; the walker body's sockets read as wheels in the render; the walker leg is posed bent at the knee, not straight; scales are normalised per part (README).

Canon: kr0 marked keep on the Review Desk on 2026-11-06 (`feedback/human/2026-11-06-review-desk-marks.md`). The files stay where they were made (not drafts): `art/hardlight/meshes/v2/breaker-barrels.glb`, `art/hardlight/meshes/v2/breaker-barrels-ref.jpg`, `art/hardlight/meshes/v2/breaker-minigun-housing.glb`, `art/hardlight/meshes/v2/breaker-minigun-housing-ref.jpg`, `art/hardlight/meshes/v2/breaker-shin.glb`, `art/hardlight/meshes/v2/breaker-shin-ref.jpg`, `art/hardlight/meshes/v2/breaker-thigh.glb`, `art/hardlight/meshes/v2/breaker-thigh-ref.jpg`, `art/hardlight/meshes/v2/rubble-pile.glb`, `art/hardlight/meshes/v2/rubble-pile-ref.jpg`, `art/hardlight/meshes/v2/walker-body.glb`, `art/hardlight/meshes/v2/walker-body-ref.jpg`, `art/hardlight/meshes/v2/walker-leg.glb`, `art/hardlight/meshes/v2/walker-leg-ref.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-06 | r1 meshes | keep | keep |
