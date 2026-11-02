---
id: ASSET-017
name: "Hardlight ink meshes: Breaker parts, Police walker, Riot drone"
category: mech
status: spec
owner: art-director
lore_ids: [faction.crew, frame.breaker, faction.government]
target: mesh
size: GLB, under 15k triangles each
format: glb
tool: scenario
model: "Gemini 3.1 Flash (clean ink refs) then Tripo P2 image-to-3D"
credit_budget: 100
reference_images: [art/ink-poc/breaker-ref.jpg, art/boards-hardlight/ink-players-b.jpg, art/characters/police-walker/canon/turnaround-v2.jpg, art/drafts/ASSET-005/turn-r4/ASSET-005-turn-r4.jpg]
canon: []
updated: 2026-11-02
---

## Why

kr0, 2026-11-02: "we want to make this be more ink aesthetic. use scenario tripo mesh like from metr0nik hardlight proof of concept artboard." Meshes for the Hardlight prototype, built part by part so they mount on the procedural rig's pivots (`research/2026-11-01-ink-poc-findings.md`). Drafts, not canon; kr0 asked to use them in the prototype before marking.

Credit note: `credit_budget` here is the spec-check ceiling (100). kr0's actual allowance for this job is 1,600 CU in total across six Tripo P2 runs (240 CU each, 1,440) and six reference images (about 13 CU each, 78), about 1,520 CU. Each run is one mesh.

## Look

- Breaker parts (torso and cockpit, minigun arm, pile-bunker arm, one leg): ink look, pink and slate plates, cyan accents, crew graffiti, matching `art/ink-poc/breaker-ref.jpg`.
- Each part is its own clean reference on white, neutral pose, joint sockets bare, so it can mount on a pivot.
- Police walker: turret-less red quadruped on gunmetal, wedge plow, hazard bands, from `art/characters/police-walker/canon/turnaround-v2.jpg`.
- Riot drone: red pod, one red lamp eye, four hazard-banded rotors.
- Government is red, never pink or cyan; the crew never red (art bible).
- Target under 15,000 triangles per mesh.

## Prompt

`art/prompts/ASSET-017-breaker-torso-r1.txt`, `-breaker-arm-minigun-r1.txt`, `-breaker-arm-bunker-r1.txt`, `-breaker-leg-r1.txt`, `-police-walker-r1.txt`, `-riot-drone-r1.txt`. Tripo P2 settings from `art/ink-poc/README.md`, with a lower face limit.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-02 | none | none | 0 | Not run: the art-director thread had no Scenario MCP tools (and no SCENARIO key in the shell), so no reference image or mesh was generated. Prompts are written and ready. |

## kr0's marks

None yet.
