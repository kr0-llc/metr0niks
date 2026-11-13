---
id: ASSET-047
name: "Juggernaut animation key-pose sheets"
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
reference_images: [art/characters/juggernaut/canon/turnaround-v1.jpg, art/boards-hardlight/ink-enemies.jpg]
canon: [art/characters/juggernaut/canon/anim-lope-v1.jpg, art/characters/juggernaut/canon/anim-fight-v1.jpg, art/characters/juggernaut/canon/anim-fight-v0.jpg]
tags: [ink, enemies, boss, juggernaut, animation, enemy, concept-art, government, hardlight]
canon_tags: []
updated: 2026-11-13
---

## Why

kr0, 2026-11-13: "fix and continue to next stage." BOARD H2 asks for animation sheets before the mesh: key poses the C# rig (Unit mesh playbook step 9) and the juicer animate from. Built on the turnaround draft ASSET-046 turn-r5-b, which kr0 has not marked yet.

## Look

- Same unit as ASSET-046 turn-r5-b: deadpan round cyborg head, red on gunmetal, one super-arm.
- Locomotion: a gorilla knuckle-walk cycle in six side-view key poses, plus a hunched idle.
- Action: slam wind-up, slam impact, block mode (forearm raised as a shield), deflect (crew shots glancing off), off balance with the chest core exposed, landing on one knee (it lands at the uplink node).
- Natural posture: no limb passes through the body or another limb (kr0, 2026-11-13).
- Ink on cream paper, no text, no emblems.

## Prompt

`art/prompts/ASSET-047-anim-r1-move.txt`, `art/prompts/ASSET-047-anim-r1-fight.txt`, `-anim-r2-move.txt`, `-anim-r2-fight.txt`, `-anim-r3-lope.txt`. References: ASSET-046 turn-r5-b (design), ink enemies board (look).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1-move | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_e91VRBuQrYUY8mujDqfq4Ueg | 20 | art/drafts/ASSET-047/r1/ASSET-047-anim-r1-move.jpg. Six side-view walk poses with the fist swinging forward and planting; reads more like a heavy walk than a true knuckle-walk (the torso stays upright); the giant arm is on the near side, as it should be. |
| r1-fight (blocked) | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | none | 20 | Blocked by the safety filter (wording about bullets and smashing); reworded. |
| r1-fight | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_b3upnKzEELYgrWkA1Hom72LL | 20 | art/characters/juggernaut/canon/anim-fight-v0.jpg. Wind-up, slam with debris, block, deflect with pink and cyan sparks, off balance with the core glowing, landing in dust. A skull emblem on the shield; the giant arm swaps sides between poses 1 to 4 and 5 to 6. |
| r2-move | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_cgUEzN9ZGyNxQrjc5PwBky6U | 20 | art/drafts/ASSET-047/r2/ASSET-047-anim-r2-move.jpg. From the critic's notes: hunched gorilla torso, a vault pose, an idle; the near-side fist still hangs in front of the shins in poses 1, 5 and 6. |
| r2-fight | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_5uHrqTYjdRid3oiuRq9GEKW2 | 20 | art/characters/juggernaut/canon/anim-fight-v1.jpg. No emblem. Idle, wind-up, slam, block, off balance (arm swung wide), landing on one knee. No deflect sparks; the giant arm swaps to the other side in the off-balance pose. |
| r3-lope | 2026-11-13 | Scenario model_google-gemini-3-1-flash (2K, 21:9; refs turn-r6, ink enemies board) | asset_kPeDQ2RheyUnBiKb56SmaKYq | 20 | art/characters/juggernaut/canon/anim-lope-v1.jpg. kr0's pick, three-point lope: hunched in every pose, a vault over the fist with both feet off the ground, fist swinging and planting, small arm tucked. In the side view the near fist still overlaps the shins when planted beside the feet. |

Gait (kr0, 2026-11-13, decision card): three-point lope on both legs and the giant fist; the small arm stays tucked. Spend 120 CU against a 100 budget (kr0: "fix and continue to next stage").

Critic on r1: `feedback/synthetic/critic/2026-11-13-asset-046-047-r5.md` (both fail: arm across the legs, emblem, side swaps). r2 is not critic-checked yet.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-13 | r3-lope, r2-fight, r1-fight | keep (starred all three; tags #enemy #concept-art #government #hardlight) | (no note) |

Canon: `anim-lope-v1.jpg` (three-point lope cycle), `anim-fight-v1.jpg` (r2 action poses), `anim-fight-v0.jpg` (r1 action poses) in `art/characters/juggernaut/canon/`. The move sheets r1 and r2 stay drafts (superseded by the lope).
