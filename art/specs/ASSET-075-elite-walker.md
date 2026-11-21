---
id: ASSET-075
name: "Elite walker redesign: concept, sheet, meshes"
category: enemy
status: retired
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
| concept-r1 | 2026-11-18 | Gemini 3.1 Flash 2K | A asset_ypyMCSCGJaDkQuDgzBAxnVpi, B asset_kp8c2fsKTZ5XwU2FkZkbuSk1, C asset_sKCKz33uLR2UraDMueypaVtV, D asset_2WvC72bfjYBAALR1Vt6fYkpC | 80 | `art/drafts/ASSET-075/_retired/concept-r1/`. **kr0 picked C, the Riot Captain** (thread, 2026-11-18 18:13Z: "go with centaur. it's great."); sheet copied to `art/characters/elite/canon/turnaround-v1.jpg` |
| r1 part images | 2026-11-18 | Gemini 3.1 Flash 1K (6 + 1 redraw) | base asset_DRXXYeFmU1haDqEVddyPsFxU, torso asset_7GmqWNVeCxJscATv2nw4EUCD, upper arm asset_FKUeRtmqd5c71WhvVAbEyMig, forearm asset_r8zVgAg8fd53iyQJxQb8Jjpm (retired) then r2 asset_81gm6mRocrUHgVzmoBHLF9DP, thigh asset_v7Y6TjferANfqEivqckRrTu4, shin asset_ccHpKRh6unpKAtRCpYCJvXwS | 91 | `art/drafts/ASSET-075/_retired/r1/`, prompts `art/prompts/ASSET-075-{base,torso,upper-arm,forearm,thigh,shin}-r1.txt`, `forearm-r2.txt`. Critic `feedback/synthetic/critic/2026-11-18-asset-075-part-refs.md`: five pass, forearm redrawn (a second ball at the wrist) |
| m1 meshes | 2026-11-18 | Trellis 2, resolution 1024, decimationTarget 100000, texture 2048 | base asset_fFkcvR8ALyBB4eyNb73oZtp5, torso asset_buu1Np5W9sC38SDbRs3543bC, upper arm asset_zvh9FKYKCimNahUhanbb2qZa, forearm asset_7fTYTKhhKd7Krgb7YoKB6goJ, thigh asset_rLiS8oAzSZEAMMGQa7HZMFg5, shin asset_6AumegeZFZYPEiJ7MCQFufcQ | 270 | Decimated locally (`warden/fit/decimate_fs.py`): base 15,000, torso 12,000, arms 7,000, legs 6,000 tris, 1024 textures. Trellis gave the thigh a ball on both sides: the outer one cut away (`elite/fit/fix.py`). Balls grown to their cups (`elite/fit/ballscale.py`): shoulder x2.3, hip x1.8, waist x1.6, knee and elbow x1.15 |
| assembly | 2026-11-18 | Python, local (`elite/fit/assemble.py`, `preview.py`, `gen_cs.py`) | none | 0 | `art/hardlight/meshes/elite/elite.rig.json`, `elite-assembled.glb`, `elite-assembled-preview.jpg`; joints 0.81 to 1.02 (waist 0.92, shoulder 0.83, elbow 1.02, hip 0.87, knee 0.81); 14 instances; 1.77 base lengths tall. Unity data generated into `Runtime/EnemyViews/EliteRigData.g.cs` |

## kr0's marks

Concept C (Riot Captain) picked in the thread 2026-11-18. Concept pick was asked in the thread and on the Review Desk (q-elite-walker-concept).

**kr0, 2026-11-20 (Review Desk, drop):** "we already have an approved model and concepts don't change them. these can be archived." The drafts moved to `art/drafts/ASSET-075/_retired/`; nothing deleted. The canon sheet (`art/characters/elite/canon/turnaround-v1.jpg`) and the meshes in `art/hardlight/meshes/elite/` stay as they are.
