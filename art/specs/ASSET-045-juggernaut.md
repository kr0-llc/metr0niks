---
id: ASSET-045
name: "Juggernaut (boss) concept, turnaround, animation sheets and mesh"
category: enemy
status: canon
owner: art-director
lore_ids: [faction.government, enemy.juggernaut, enemy.police-walker]
target: concept
size: 2752x1536
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 100
reference_images: [art/boards-hardlight/ink-enemies.jpg, art/characters/police-walker/canon/turnaround-v2.jpg, art/characters/tim-o/canon/turnaround-ink-v1.jpg]
canon: [art/characters/juggernaut/canon/concept-v1.jpg]
tags: [ink, enemies, boss, juggernaut, concept]
canon_tags: []
updated: 2026-11-12
---

## Why

kr0, 2026-11-12, Review Desk mark on `lore-enemy-juggernaut` and BOARD row H2: a boss far bigger than the Krew mechs (One-Punch-Man energy), chest weak points, a heavy super-arm that blocks bullets and in block mode ricochets them, gorilla gait; no building plowing yet. kr0 (Hardlight lead thread, 2026-11-12): "kick off juggernaut work in seperate thread. starting with concept art." Path: concept rounds (this budget) -> 360 turnaround -> animation sheets -> part plan and Tripo meshes (a separate budget, after kr0 keeps a concept), following the Unit mesh playbook.

## Look

- A government boss walker about 20 m (2.5 x the 8 m crew mech). Working number only: the lore entry fixes none; kr0 picks.
- Gorilla build: hunched upper body, short thick legs, knuckle-walks on one colossal right super-arm; the left arm is small.
- Block mode: the super-arm raised as a shield, plates spread; crew bullets (pink and cyan) glance off and bounce back.
- Weak points: a red core glowing behind armoured vents in the middle of the chest.
- Government colour rule (canon): red armour on dark gunmetal, red lamp eyes, black and yellow hazard bands, symmetric issued panels except the arm; no pink or cyan on the unit.
- Ink look on cream paper (`art/style/hardlight-ink.md`); no text on the sheet.
- Round 1 is four directions of the same brief: A Brute, B Siege fist, C Deadpan (One-Punch-Man as a robot), D Demolition.

## Prompt

Shared brief plus one design-details paragraph per direction: `art/prompts/ASSET-045-r1-a.txt` to `-d.txt`. References in order: ink enemies board (look), police walker canon turnaround v2 (faction), Tim-o ink turnaround (crew mech for scale).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1-a | 2026-11-12 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_B6zJHRh1QZ3y6YdgPRYPMRmD | 21 | Brute. art/drafts/ASSET-045/r1/ASSET-045-r1-a.jpg. Critic fail: two equal huge arms; block view shows a loose slab, no arm; scale 2.2x. |
| r1-b | 2026-11-12 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_qKkztzc7ExVQHSTARzeEbR8o | 21 | Siege fist. art/drafts/ASSET-045/r1/ASSET-045-r1-b.jpg. Critic pass, best: gorilla head, true knuckle-walk, clearest block; scale view only 1.4x; twin back stacks echo Tim-o's pack. |
| r1-c | 2026-11-12 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_LTREmi2AiwvCNAGBKhwAKFny | 21 | Deadpan. art/characters/juggernaut/canon/concept-v1.jpg. Critic fail: drew a scale caption (text), skin-tone bald head, equal arms, scale 1.6x. |
| r1-d | 2026-11-12 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_2upZz8hh8iwCFK6MDsp9qz9T | 21 | Demolition. art/drafts/ASSET-045/r1/ASSET-045-r1-d.jpg. Critic pass: best scale (2.8x); chest is bars not one core; arms near-equal; crane hints at demolition (postponed). |

Critic: `feedback/synthetic/critic/2026-11-12-asset-045-r1.md` (rank B, D, A; drop C).

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-13 | r1-c | keep | i like the idea of the juggernaut showing off the cyborg human underneath. i still think the super arm could be bigger. |

Next: turnaround and concept refresh in `art/specs/ASSET-046-juggernaut-turnaround.md`.
