---
id: ASSET-051
name: "Breaker thigh and shin, canon pink-slate, ball and socket"
category: mech
status: review
owner: art-director
lore_ids: [frame.breaker]
target: mesh
size: 1024x1024
format: glb
tool: scenario
model: model_tripo-p2-image-to-3d
credit_budget: 100
reference_images: [art/characters/breaker/canon/turnaround-v1.jpg]
reference_approved_by: kr0
canon: []
tags: [ink, breaker, krew, legs, thigh, shin, mesh, tripo, hardlight, pink, slate]
canon_tags: []
updated: 2026-11-13
---

# ASSET-051: Breaker thigh and shin in canon pink-slate

## Why

Requested 2026-11-13 by "Polish Hardlight visuals and ship to itch" (tech-artist Breaker model review), relayed by the coordinator

## Look

- Two Breaker leg parts like the canon sheet: slate grey armour plates, hot pink panels, pink and mint spray-paint smudges, a pink knee cap, a slate boot with a pink toe cap.
- Ball and socket: the thigh has a gunmetal hip ball on top and an open knee cup at the bottom; the shin has a gunmetal knee ball on top.
- Matte, lit flat, ink linework, one object on white, no letters.

## Prompt

See `art/prompts/ASSET-051-breaker-legs.txt` (r1 from words with the canon sheet and a legs crop; r2 edits that cut away the extra rings).

## Notes

- budget: 532 CU, above the spec's 100 because it comes out of kr0's 3,000 CU polish cap (kr0's go in the polish thread, 2026-11-13)
- canon: `art/characters/breaker/canon/turnaround-v1.jpg` (Scenario asset_xGJjzhoDGEzKdz8TtJCrm8Jn), legs crop asset_3QveJSD6iEgsCLwm1m2FTzeS
- rules: `art/hardlight/meshes/MESH-RUNBOOK.md` (ball and socket, critic before meshes)
- output: `art/hardlight/meshes/breaker/`

## Runs

| Run | Date | Tool | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 refs (2) | 2026-11-13 | Gemini 3.1 1K, canon refs | thigh asset_M7Z65GbBrZRep86WVeqXkdEg, shin asset_fxZ5n581L4NUcXx1AEy6oKFF | 26 | Critic fail: extra rings at the knee and the ankle |
| r2 refs (2) | 2026-11-13 | Gemini 3.1 1K, edits of r1 | thigh asset_tmp4Moc7db8WhbZFfEore7tu, shin asset_hiXjuVPeyvqmiRD3MFUFeT3R | 26 | Critic pass |
| meshes (2) | 2026-11-13 | Tripo P2 | thigh asset_8Vmg8hzvv8zju3mr6egxxsgi, shin asset_yDtubFGUPmwsUHqSGi2MBBkJ | 480 | Critic: ship over the old legs, knee watch |

Total 532 CU. Prompts: `art/prompts/ASSET-051-breaker-legs.txt`. Critic: `feedback/synthetic/critic/2026-11-13-asset-051-breaker-legs.md`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
