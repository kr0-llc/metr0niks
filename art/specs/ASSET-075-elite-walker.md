---
id: ASSET-075
name: "Elite walker redesign: concept, sheet, meshes"
category: enemy
status: review
owner: art-director
lore_ids: [enemy.police-walker, faction.government]
target: concept
size: 3168x1344
format: jpg
tool: scenario
model: "Gemini 3.1 Flash (model_google-gemini-3-1-flash), 2K, 21:9"
credit_budget: 100
reference_images: [art/characters/police-walker/canon/turnaround-v2.jpg]
canon: []
tags: [ink, enemies, elite, walker, state, ram, concept, hardlight]
canon_tags: []
updated: 2026-11-18
---

## Why

kr0, 2026-11-18: the Elite walker (the police walker recoloured with a crest fin and two shoulder slabs, `Runtime/EnemyViews/EliteSkin.cs`) is very ugly; make a better unit that fits the lore, then mesh it, animate it and wire it in as the Elite. Gameplay is unchanged: double health, x1.4 damage, rams again after half the cooldown ([GDD-D138](../../decisions/gdd-decisions.md)), carries the salvage crate.

## Look

- The officer of the State's walkers: issued, symmetric, hard angles, many small red eyes, hazard bands (GDD Art direction).
- Deeper government red on dark gunmetal, off-white accent plates, grey, sodium orange lamps, thin white-gold trim (the Elite's mark; `StatePalette.EliteWhiteGold`). No pink or cyan.
- About 7.5 m next to the 8 m mech; must read heavier than the plain walker by silhouette alone.
- Its weapon reads as a ram (its only attack is the charge).
- Sheet posture: natural neutral stance, no limb across the body (runbook step 2).

## Prompt

`art/prompts/ASSET-075-concept-{a-marshal,b-rhino,c-centaur,d-hound}-r1.txt`, the police walker sheet as the one reference.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| concept-r1 | 2026-11-18 | Gemini 3.1 Flash 2K | A asset_ypyMCSCGJaDkQuDgzBAxnVpi, B asset_kp8c2fsKTZ5XwU2FkZkbuSk1, C asset_sKCKz33uLR2UraDMueypaVtV, D asset_2WvC72bfjYBAALR1Vt6fYkpC | 80 | `art/drafts/ASSET-075/concept-r1/`; waiting on kr0's pick |

## kr0's marks

None yet. Concept pick asked in the thread and on the Review Desk (q-elite-walker-concept).
