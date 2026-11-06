---
id: ASSET-035
name: "Hardlight props v3: AC unit, skybridge, dumpster stack"
category: environment
status: canon
owner: art-director
lore_ids: [faction.crew]
target: mesh
size: GLB props, 4k triangles
format: glb
tool: scenario
model: "Gemini 3.1 Flash (ink refs) then Tripo P2 image-to-3D"
credit_budget: 100
reference_images: [art/hardlight/meshes/v2/rubble-pile-ref.jpg]
canon: [art/hardlight/meshes/v3/ac-unit.glb, art/hardlight/meshes/v3/ac-unit-ref.jpg, art/hardlight/meshes/v3/dumpster-crates.glb, art/hardlight/meshes/v3/dumpster-crates-ref.jpg, art/hardlight/meshes/v3/skybridge.glb, art/hardlight/meshes/v3/skybridge-ref.jpg]
updated: 2026-11-06
---

## Why

kr0: "feel free to use scenario to polish the game" (2026-11-03). Tier 2 of `feedback/synthetic/2026-11-02-hardlight-style-review.md` section 2: street dressing models for the ink city. Budget for this job 1,500 CU, spent 738.

## Look

- Slate concrete, gunmetal, rust and ochre in the ink look of the rubble pile; pastel neon only on signs and the vending panel.
- Each prop drawn alone, white background, three-quarter view.
- Triangles about 4k per prop.

## Prompt

`art/prompts/ASSET-035-<name>-r1.txt` for ac-unit, skybridge, dumpster-crates, vending-machine, sign-post, pipe-run. Tripo P2: standard texture, face limit 4,000.

## Runs

Outputs in `art/hardlight/meshes/v3/` (README has ids and triangles).

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 refs | 2026-11-03 | Scenario, Gemini 3.1 (6 images) | see README | 78 | All six kept; the pipe run drew a brick wall chunk behind the pipes |
| r1 meshes | 2026-11-03 | Scenario, Tripo P2 (3 jobs) | see README | 660 | AC unit, skybridge, dumpster stack. Vending machine, sign post and pipe run were refused: 429, 4 h cooldown |

Self-check: no stray text; shapes read at game zoom. Open points: pipe run, vending machine and sign post are not meshed yet.

Canon: kr0 marked keep on the Review Desk on 2026-11-06 (`feedback/human/2026-11-06-review-desk-marks.md`). The files stay where they were made (not drafts): `art/hardlight/meshes/v3/ac-unit.glb`, `art/hardlight/meshes/v3/ac-unit-ref.jpg`, `art/hardlight/meshes/v3/dumpster-crates.glb`, `art/hardlight/meshes/v3/dumpster-crates-ref.jpg`, `art/hardlight/meshes/v3/skybridge.glb`, `art/hardlight/meshes/v3/skybridge-ref.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-06 | r1 meshes | keep | keep |
