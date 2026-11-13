---
id: ASSET-046
name: "Juggernaut 360 turnaround (from concept C)"
category: enemy
status: review
owner: art-director
lore_ids: [faction.government, enemy.juggernaut]
target: reference
size: 3168x1344
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 100
reference_images: [art/characters/tim-o/canon/turnaround-ink-v1.jpg, art/boards-hardlight/ink-enemies.jpg, art/characters/juggernaut/canon/concept-v1.jpg]
canon: []
tags: [ink, enemies, boss, juggernaut, turnaround]
canon_tags: []
updated: 2026-11-13
---

## Why

kr0, 2026-11-13, Review Desk mark on ASSET-045 (keep, starred r1-c): "i like the idea of the juggernaut showing off the cyborg human underneath. i still think the super arm could be bigger." This spec turns concept C into the 360 sheet the meshes will come from (Unit mesh playbook step 2), plus one refreshed concept board with the bigger arm.

## Look

- Concept C's body: gorilla build, red armour on gunmetal, hazard bands, red chest core behind vents.
- Head: the cyborg human underneath, bald and pale, deadpan face, two red lamp eyes, metal seams; small against the body.
- One super-arm (right): forearm and fist about three times the left arm; it knuckle-walks on it. Left arm normal size.
- About 20 m, 2.5 x the 8 m crew mech (working number).
- Layout: Tim-o's five views in one row, cream paper, no text, 21:9.

## Prompt

`art/prompts/ASSET-046-turn-r1.txt` (turnaround; refs Tim-o ink turnaround, ink enemies board, ASSET-045 r1-c) and `art/prompts/ASSET-046-concept-r2.txt` (concept refresh; refs r1-c, ink enemies board, Tim-o) and `art/prompts/ASSET-046-turn-r2.txt` (edit of turn-r1).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| turn-r1 | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_4iahgyN13BUTs28gN1cY4Sqi | 21 | art/drafts/ASSET-046/r1/ASSET-046-turn-r1.jpg. Five views, giant right arm on the correct side in front and back, deadpan cyborg head as in C. Arm about twice the left, not three times; twin back cylinders. |
| concept-r2 | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_E3mrTxY6i9AsgfZFHidE7NrH | 21 | art/drafts/ASSET-046/r1/ASSET-046-concept-r2.jpg. Much bigger super-arm, fist as tall as the crew mech in block mode; crew mech reaches its hip. The face is grimmer and more human than C's deadpan. |
| turn-r2 | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 21:9, edit of turn-r1 with concept-r2 as arm reference) | asset_YojEwcAWGzzWuxZGU1FwXPDs | 20 | art/drafts/ASSET-046/r1/ASSET-046-turn-r2.jpg. From the critic's notes: back cylinders gone (flat plate with red vents), side view now shows the super-arm in profile, same deadpan head. The arm grew a little but is still about twice the left, not three times. |

Critic on turn-r1 and concept-r2: `feedback/synthetic/critic/2026-11-13-asset-046-r1.md` (both fail: arm too small on the sheet, concept-r2's face too human). turn-r2 answers its turnaround notes except the 3x arm.

## kr0's marks

None yet.
