---
id: ASSET-046
name: "Juggernaut 360 turnaround (from concept C)"
category: enemy
status: canon
owner: art-director
lore_ids: [faction.government, enemy.juggernaut]
target: reference
size: 3168x1344
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 100
reference_images: [art/characters/tim-o/canon/turnaround-ink-v1.jpg, art/boards-hardlight/ink-enemies.jpg, art/characters/juggernaut/canon/concept-v1.jpg]
canon: [art/characters/juggernaut/canon/turnaround-v1.jpg]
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

`art/prompts/ASSET-046-turn-r1.txt` (turnaround; refs Tim-o ink turnaround, ink enemies board, ASSET-045 r1-c) and `art/prompts/ASSET-046-concept-r2.txt` (concept refresh; refs r1-c, ink enemies board, Tim-o) and `art/prompts/ASSET-046-turn-r2.txt` (edit of turn-r1), `-turn-r3.txt`, `-turn-r4.txt`, `-turn-r5.txt` (posture fix).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| turn-r1 | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_4iahgyN13BUTs28gN1cY4Sqi | 21 | art/drafts/ASSET-046/r1/ASSET-046-turn-r1.jpg. Five views, giant right arm on the correct side in front and back, deadpan cyborg head as in C. Arm about twice the left, not three times; twin back cylinders. |
| concept-r2 | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_E3mrTxY6i9AsgfZFHidE7NrH | 21 | art/drafts/ASSET-046/r1/ASSET-046-concept-r2.jpg. Much bigger super-arm, fist as tall as the crew mech in block mode; crew mech reaches its hip. The face is grimmer and more human than C's deadpan. |
| turn-r2 | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 21:9, edit of turn-r1 with concept-r2 as arm reference) | asset_YojEwcAWGzzWuxZGU1FwXPDs | 20 | art/drafts/ASSET-046/r1/ASSET-046-turn-r2.jpg. From the critic's notes: back cylinders gone (flat plate with red vents), side view now shows the super-arm in profile, same deadpan head. The arm grew a little but is still about twice the left, not three times. |
| turn-r3 | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 21:9, 2 images, edit of turn-r2) | asset_DwFccTqjKDXrAQoKZ9N6vn1F, asset_a2AAPeKExhVpG7kmr2Si267C | 40 | art/drafts/ASSET-046/r3/. Posture fix for kr0's mark failed: the edit keeps turn-r2's crossing arm (a), or shrinks the arm in the three-quarter view (b). Not for kr0. |
| turn-r4 | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 21:9, 2 images; refs Tim-o, turn-r2) | asset_1EFihD47hVna9epz3TfMKRAf, asset_iGKKutgAudycQtuFyc39LFH5 | 40 | art/drafts/ASSET-046/r4/. A-pose asked: (a) copies turn-r2's pose, (b) clean pose but both arms the same size. Not for kr0. |
| turn-r5 | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 21:9, 2 images; refs Tim-o, ink enemies board, no Juggernaut image) | asset_Afv881jncPcjsefvz9n7x2Nn, asset_s191PhXnaiyYeW4RSq9pGrV7 | 40 | art/drafts/ASSET-046/r5/. Fresh A-pose from words: arms hang clear of the body in every view, nothing crosses the torso or legs. (b) best: round deadpan face, arm about twice the left; a small skull emblem on the back plate (remove later). (a) face is more skull-like. |
| turn-r6 | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 21:9, edit of turn-r5-b) | asset_EzaAHcsedDT4xG5yRc3PHKyQ | 20 | art/drafts/ASSET-046/r6/ASSET-046-turn-r6.jpg. The critic's one fix: the back emblem is gone, back plate plain; pose, head and arm unchanged. The candidate for canon. |

Spend: 242 CU against a 100 CU budget. kr0 asked for the fix and the next stage (thread, 2026-11-13: "fix and continue to next stage."); the edits of turn-r2 could not move its pose, so r5 restarted from words.

Critic on turn-r5: `feedback/synthetic/critic/2026-11-13-asset-046-047-r5.md` (r5-b the pick; remove the back emblem). Critic on turn-r1 and concept-r2: `feedback/synthetic/critic/2026-11-13-asset-046-r1.md` (both fail: arm too small on the sheet, concept-r2's face too human). turn-r2 answers its turnaround notes except the 3x arm.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-13 | turn-r2 | fix | good job. i like the cartoonish deadpan face of r1/ASSET-046-turn-r2.jpg. The other image r1/ASSET-046-concept-r2's face is too serious and not round/cartoony enough. the biggest issue is the three quarter view is weird. the large arm is crossing in front the character awkwardly. this will cause problems with rendering down stream. make sure the QA/art critic agents know to check for natural posture and issues like this. |
| 2026-11-13 | turn-r5-b | keep | (no note; Review Desk submission sub-20261113021647-751) |

Canon: `art/characters/juggernaut/canon/turnaround-v1.jpg` (turn-r5-b). turn-r6 is the same sheet with the back emblem removed; mesh part references take the back from turn-r6.
