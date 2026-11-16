---
id: ASSET-065
name: "Campaign map and ops diagram: fixed ops, rest stops, unlock order (mockup)"
category: ui
status: review
owner: art-director
lore_ids: [place.garage, char.dao-mandela, place.extraction-point]
target: ui
size: 1400x1960
format: jpg
tool: hand
model: ""
credit_budget: 0
reference_images: []
canon: []
tags: [hardlight, ui, mockup, campaign, city-map, ops, rest-stops, progression, world-and-depth]
canon_tags: []
updated: 2026-11-16
---

## Why

kr0, 2026-11-16, thread: "districts should have predetermined ops. district 1 is the uplink raid as is. etc. count first light as op 1. after op 1 is complete, the city map is unlocked and players can select the next unlocked district. completing the op for that district unlocks the next ones. show me a mockups. give me like a diagram showing the progression of levels and rest stops." Spec: `design/plans/2026-11-16-campaign-spec.md`, sections 4 and 5.

## Look

A clickable diagram in the game's ink comic language (paper panels, thick ink lines, Bangers and Patrick Hand SC, pink and cyan on night indigo). **Explore it live:** https://claude.ai/artifact/4WVN2D9acfFzmqcw496ucZ (click a district; "Complete this op" unlocks the next ones).

- The unlock order as a graph: op 1 → ops 2 and 3 → op 4 (needs both) → op 5 → op 6, in three states (completed, unlocked, locked).
- The selected op's fixed route, step by step: raids (Strike, Convoy, Demolition), rest stops (Safehouse, Bazaar stall, Salvage yard, each a checkpoint) and the uplink raid, with alert, length, signature rule and boss.
- Every op's strip side by side.
- What each uplink node gives (the garage and map, Longshot, tree tiers, alternate moves) and the loop in six lines.

Captures: `a-start` (a new save: only op 1 open), `b-after-op3` (ops 1 to 3 done, op 4 unlocked and selected).

## Prompt

Hand-made HTML, CSS and SVG, rendered with headless Chrome. No image model. Source: `research/2026-11-16-campaign-map/map.html` (the same file is the live page).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-16 | hand (HTML, headless Chrome) | none | 0 | live page and 2 captures in `art/drafts/ASSET-065/r1/` |

## kr0's marks
