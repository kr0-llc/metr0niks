---
id: ASSET-078
name: "Enforcer: three new concepts"
category: enemy
status: canon
owner: art-director
lore_ids: [enemy.enforcer, faction.government]
target: concept
size: 3168x1344
format: jpg
tool: scenario
model: "Gemini 3.1 Flash (model_google-gemini-3-1-flash), 2K, 21:9"
credit_budget: 100
reference_images: [art/characters/elite/canon/turnaround-v1.jpg]
canon: [art/characters/enforcer/canon/turnaround-v2.jpg]
tags: [ink, enemies, enforcer, state, mech, rival, concept, hardlight]
canon_tags: ["art/characters/enforcer/canon/turnaround-v2.jpg | enforcer interceptor state mech turnaround canon"]
updated: 2026-11-20
---

## Why

kr0, 2026-11-20, Review Desk mark on [GDD-D141](../../decisions/gdd-decisions.md) (the Bestiary, where the Enforcer "has lore but no unit in the game yet"): "Create separate thread to make the enforcer. Start with concept art 3 different concepts." The 2026-11-02 sheet (ASSET-011, `art/characters/enforcer/canon/turnaround-v1.jpg`) reads as an armoured soldier more than a mech; these three are new directions. kr0 picks one before any mesh.

## Look

- The State's answer to the Krew: a pilot-driven government mech about 8 m, the crew mech's own height (lore `enemy.enforcer`: mirrors the crew's mechs; a rival Enforcer is a set-piece duel in solo story).
- State language: issued, symmetric, hard angles, matching panels, many small red eyes, hazard bands (GDD Art direction).
- State palette: red on dark gunmetal, off-white plates, grey, sodium orange lamps; red lasers; no pink or cyan.
- Cyberpunk dystopia with a Jet Set Radio attitude and a bold Overwatch-style hero silhouette that reads at game zoom.
- Sheet posture: natural A-pose, no limb or weapon across the body (kr0, 2026-11-13).

## Prompt

`art/prompts/ASSET-078-concept-{a-lawman,b-interceptor,c-magistrate}-r1.txt`; the Elite (Riot Captain) concept sheet as the one style reference (Scenario asset_sKCKz33uLR2UraDMueypaVtV).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| concept-r1 | 2026-11-20 | Gemini 3.1 Flash 2K, 21:9 | A asset_ESJQsBdwJvnRBRdpx5bYapEK, B asset_7bW5BvJzr6Wj63fcKeFPysjS, C asset_ayMG58DWSUGTAR6sTmoXSF41 | 60 | `art/drafts/ASSET-078/concept-r1/`. **A Lawman**: heroic riot-cop mech, tower riot shield on the left forearm, carbine in the right hand, visor of red eyes. **B Interceptor**: lean pursuit duelist, swept jet wings, red stun lance, off-white tabard; legs came out straight-kneed with claw feet rather than digitigrade. **C Magistrate**: heavy judge mech, robe of plates, loudspeaker horns, shoulder laser, shock gavel hammer. Self-check: no text, palette held, posture clean in all three; C's shoulder cannon sits on its left in the front view and its right in the side view, and its side view hides the hammer |

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-20 | concept-r1 | keep, starred b-interceptor.jpg | (no note; submission sub-20261120025857-220) |
| 2026-11-20 | q-enforcer-concept | B Interceptor | Review Desk and thread decision card |

Canon: `art/characters/enforcer/canon/turnaround-v2.jpg` (B Interceptor). Kept as drawn: straight knees with claw feet, not the digitigrade legs the prompt asked for. A and C stay in drafts.
