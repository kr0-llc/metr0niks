---
id: ASSET-051
name: "Breaker thigh and shin, canon pink-slate, ball and socket"
category: mech
status: canon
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
canon: [art/characters/breaker/canon/assembled-r6-4-views.jpg, art/characters/breaker/canon/assembled-r6.glb, art/characters/breaker/canon/compare-canon-r5-r6.jpg, art/characters/breaker/canon/assembled-r5-4-views.jpg, art/characters/breaker/canon/assembled-r5.glb, art/characters/breaker/canon/pelvis-ref-v1.jpg, art/characters/breaker/canon/thigh-ref-v1.jpg, art/characters/breaker/canon/shin-ref-v1.jpg, art/characters/breaker/canon/thigh-ref-r1.jpg, art/characters/breaker/canon/shin-ref-r1.jpg]
tags: [ink, breaker, krew, legs, thigh, shin, mesh, tripo, hardlight, pink, slate]
canon_tags: []
updated: 2026-11-21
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
| r3 pelvis ref | 2026-11-16 | Gemini 3.1 1K, canon pelvis crop asset_haPMf1mNMWfWQS3T2z4Ej2jo + thigh ref | asset_RJ42FN57oQupEo76UkRgbEc4 (now `art/characters/breaker/canon/pelvis-ref-v1.jpg`) | 13 | For kr0's fix mark: the missing hips |
| r3 pelvis mesh | 2026-11-16 | Tripo P2 | asset_cP6uc1XfgKG6YCgjD8857Xjj (`art/hardlight/meshes/breaker/breaker-pelvis.glb`, 6,218 tris) | 240 | Fitted with two hip cups; whole Breaker assembled: `art/drafts/ASSET-051/r4/breaker-assembled-4-views.jpg` and `breaker-assembled.glb`. Critic: ship after a free re-render (arms hang down, pelvis 1.2x wider, legs 1.18x thicker), done |
| r4 centreline | 2026-11-16 | assemble-preview.py re-render (no credits) | `art/drafts/ASSET-051/r4/breaker-assembled-4-views.jpg`, `breaker-assembled.glb` | 0 | For kr0's centreline fix: torso yaw +5, legs yaw -41. Moved from r3 to r4 on 2026-11-20 so the Review Desk reopens it (same paths kept the old mark current) |
| r5 waist seat | 2026-11-20 | assemble-preview.py re-render (no credits) | now canon: `art/characters/breaker/canon/assembled-r5-4-views.jpg`, `assembled-r5.glb` | 0 | For kr0's torso-pelvis fix: upper body moved (-0.074, -0.1, -0.101) so the off-centre torso waist sits square on the pelvis plate with no gap at the back |
| r6 proportions | 2026-11-21 | assemble-preview.py re-render, scale only (no credits) | now canon: `art/characters/breaker/canon/assembled-r6-4-views.jpg`, `compare-canon-r5-r6.jpg`, `assembled-r6.glb` | 0 | For kr0's 'a bit chunky' against the concept: arms and weapons 1.7x (they now reach the knee), shins 1.7x and thighs 1.25x thicker, torso 0.9x wide and deep, arms hang 35 degrees. Env `TW=0.9 TD=0.9 AS=1.7 AP=35 TG=1.25 SG=1.7 PW=1.2`. In the game since 2026-11-21 |

Total 785 CU (532 for r1 and r2, 253 for r3). Prompts: `art/prompts/ASSET-051-breaker-legs.txt`. Critic: `feedback/synthetic/critic/2026-11-13-asset-051-breaker-legs.md`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-15 | r2 legs | fix | the bottom of the model's torso is like missing. there are no hips to connect to. for these sorts of reviews it is helpful to see the whole thing assemebled. (answered by r3: new pelvis and the whole mech assembled) |
| 2026-11-16 | r3 assembled | fix | This is better . Now we need to fix the alignment with the centerline. The parts are askew like the torso and hips and legs. (answered: torso yaw 5, legs yaw -41, critic ship) |
| 2026-11-20 | r4 assembled | fix | Notice alignment of torso and pelvis aren't correct. Fix the alignment. (answered by r5: waist seated square on the pelvis) |
| 2026-11-21 | r5 assembled | keep | (no note; starred the r5 4-view sheet, the r3 pelvis ref and the r1 and r2 thigh and shin refs: all moved to `art/characters/breaker/canon/`, status canon, and the legs and pelvis wired into the game) |
| 2026-11-21 | r6 proportions | keep | Keep r6, put it in the game (q-breaker-r6-proportions; moved to canon and in the game) |
