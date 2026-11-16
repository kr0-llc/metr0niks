---
id: ASSET-066
name: "Campaign map and ops diagram: fixed ops, rest stops, unlock order (mockup)"
category: ui
status: canon
owner: art-director
lore_ids: [place.garage, char.dao-mandela, place.extraction-point]
target: ui
size: 1400x1960
format: jpg
tool: hand
model: ""
credit_budget: 0
reference_images: []
canon: [art/ui/canon/campaign-map-tilted-v1-start.jpg, art/ui/canon/campaign-map-tilted-v1-mid.jpg, art/ui/canon/campaign-map-tilted-v1-late.jpg, art/ui/canon/campaign-map-topdown-v1-start.jpg, art/ui/canon/campaign-map-topdown-v1-mid.jpg, art/ui/canon/campaign-map-topdown-v1-late.jpg]
tags: [hardlight, ui, mockup, campaign, city-map, ops, rest-stops, progression, world-and-depth]
canon_tags:
  - "art/ui/canon/campaign-map-tilted-v1-start.jpg | campaign city map holo overview whole city tilted isometric uplink nodes start"
  - "art/ui/canon/campaign-map-tilted-v1-mid.jpg | campaign city map holo overview whole city tilted isometric uplink nodes mid"
  - "art/ui/canon/campaign-map-tilted-v1-late.jpg | campaign city map holo overview whole city tilted isometric uplink nodes late"
  - "art/ui/canon/campaign-map-topdown-v1-start.jpg | campaign city map holo overview whole city top down uplink nodes start"
  - "art/ui/canon/campaign-map-topdown-v1-mid.jpg | campaign city map holo overview whole city top down uplink nodes mid"
  - "art/ui/canon/campaign-map-topdown-v1-late.jpg | campaign city map holo overview whole city top down uplink nodes late"
updated: 2026-11-16
---

## Why

kr0, 2026-11-16, thread: "districts should have predetermined ops. district 1 is the uplink raid as is. etc. count first light as op 1. after op 1 is complete, the city map is unlocked and players can select the next unlocked district. completing the op for that district unlocks the next ones. show me a mockups. give me like a diagram showing the progression of levels and rest stops." Spec: `design/plans/2026-11-16-campaign-spec.md`, sections 4 and 5.

## Look

A clickable diagram in the game's ink comic language (paper panels, thick ink lines, Bangers and Patrick Hand SC, pink and cyan on night indigo). **Explore it live:** https://claude.ai/artifact/4WVN2D9acfFzmqcw496ucZ (click a district; "Complete this op" unlocks the next ones).

- The unlock order as a graph: op 1 → ops 2 and 3 → op 4 (needs both) → op 5 → op 6, in three states (completed, unlocked, locked).
- The selected op's fixed route, step by step: raids (Strike, Convoy, Demolition), rest stops (Safehouse, Bazaar stall, Salvage yard, each a checkpoint) and the uplink raid, with alert, length, signature rule and boss.
- A **district schematic** with tabs (Uplink raid, Strike, Convoy, All together): the uplink raid's band path, four guarded Strike compounds with the charges to plant, and the Convoy route with its depot, four checkpoints and dock, showing why districts grow to about 600 × 480 m (GDD-D129).
- Every op's strip side by side (Strike and Convoy replace Demolition).
- What each uplink node gives (the garage and map, Longshot, tree tiers, alternate moves) and the loop in six lines.

Captures: r1 `a-start` (a new save: only op 1 open), `b-after-op3` (ops 1 to 3 done, op 4 unlocked and selected); r2 `a-op-routes`, `b-strike`, `c-convoy` and `d-all-three` (the schematic tabs).

## Prompt

Hand-made HTML, CSS and SVG, rendered with headless Chrome. No image model. Source: `research/2026-11-16-campaign-map/map.html` (the same file is the live page).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-16 | hand (HTML, headless Chrome) | none | 0 | live page and 2 captures in `art/drafts/ASSET-066/r1/` |
| r5 | 2026-11-16 | hand (HTML, SVG, headless Chrome) | none | 0 | kr0: "do top down view of the map": the whole-city holo map now opens top-down (a Tilt button gives the angled view of r4): https://claude.ai/artifact/Jh6hYSrzT4uGKgAq8roErS ; 3 captures in `art/drafts/ASSET-066/r5/` |
| r4 | 2026-11-16 | hand (HTML, SVG, headless Chrome) | none | 0 | kr0 chose design A and asked for a holo overview of the entire city: https://claude.ai/artifact/Jh6hYSrzT4uGKgAq8roErS ; 3 captures (`start`, `mid`, `late`) in `art/drafts/ASSET-066/r4/` |
| r3 | 2026-11-16 | hand (HTML, SVG, headless Chrome) | none | 0 | kr0's fix mark ("we need a better UI for this ... rely on the map overview concept art ... give 4 different designs for this view"): four designs of the campaign map view, A holo overview (Netsight art), B Dao's wall, C transit lines, D comic page, on one clickable state: https://claude.ai/artifact/Nw5koaxCyPE2WZn4ovXThp; 4 captures in `art/drafts/ASSET-066/r3/` |
| r2 | 2026-11-16 | hand (HTML, SVG, headless Chrome) | none | 0 | kr0's Strike and Convoy note: new routes without Demolition and the district schematic; 4 captures in `art/drafts/ASSET-066/r2/` |

## kr0's marks

2026-11-16 (thread, after r4): "do top down view of the map". Applied in r5.

2026-11-16 (thread, after r3): "i like the holo overview. i think it should be a map of the entire city with holo overview." Applied in r4: one holographic map of the whole city (the Netsight look): the six districts stand in their places on the wire city, the unplayed parts of the city are dark, State uplink towers blink red and become Krew-pink beams with a spreading signal when taken, unlock lines join the districts, and the selected op's route and what each node gives sit under the map.

2026-11-16 (Review Desk, fix): "we need a better UI for this. we can rely on the map overview concept art as a place to start. give 4 different designs for this view". Applied in r3. I took the Netsight map art (`art/ui/canon/netsight-v1.jpg`) as the map overview concept art; tell Claude if another sheet was meant.

2026-11-16 (thread): "Let's make strike different than uplink with the waves ... place explosive ... in guarded areas. Convoy is for protection of a convoy ... Think overwatch ... The districts need to be big enough to accommodate all the different raids." Applied in r2.

2026-11-16 (Review Desk): **keep**, with no note; starred the whole-city holo map in both views (r4 tilted and r5 top-down: start, mid and late states). Moved to `art/ui/canon/campaign-map-<tilted|topdown>-v1-<state>.jpg`. The earlier drafts (r1 to r3: the diagram, the schematics, the four designs) stay as history. Live page: https://claude.ai/artifact/Jh6hYSrzT4uGKgAq8roErS.
