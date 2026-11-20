---
id: ASSET-077
name: "Safehouse chapel pocket: event panel art"
category: ui
status: spec
owner: art-director
lore_ids: [faction.crew]
target: ui
size: 1600x900 panel, safe area for a 760x760 crop on the left of the Safehouse screen
format: jpg
tool: gemini
model: "art-director's choice (Gemini first, 0 Scenario CU; Scenario only inside the budget)"
credit_budget: 60
reference_images: []
reference_approved_by: ""
canon: []
tags: [ink, hardlight, safehouse, chapel, plants, event, ui, vow]
canon_tags: []
updated: 2026-11-19
---

## Why

kr0, 2026-11-19 (thread): "i like the idea of the safehouses being like a little chapel in the middle of the city or wherever. little pockets of tranquility with plants. when getting to safehouse it's like in slay the spire, you see some art and the player gets a prompt some choice." The rule is [GDD-D144](../../decisions/gdd-decisions.md) (Safehouse vows, Proposed). This spec is the art panel the Safehouse screen shows beside the prompt. The build ships first with a code-drawn placeholder (an arch, a lamp, plant silhouettes); this art replaces it and never blocks the slice.

## Look

- A small chapel pocket wedged into the megacity: an arched doorway or apse between industrial walls, room for one 8 m mech to kneel or park outside it.
- Plants everywhere the State does not look: vines on pipework, planters made from ammo crates and drone shells, moss on concrete, one small tree.
- Tranquil: warm sodium orange lamp light inside, cool gunmetal and grey city outside; no enemies, no combat, no State red except a distant, small billboard.
- A place to leave a vow: a wall of small hand-left tokens (scrap charms, ribbons, candles). No real-world religious symbols.
- Jet Set Radio and cyberpunk dystopia: Krew pink and cyan only as small graffiti tags or a ribbon; ink washes, bold shapes; Unity draws no lines on it (it is a UI illustration, so the linework is in the art).
- No lettering in the image (engine text carries every word).

## Variants wanted

1. Foundry Belt chapel (first): inside a cold furnace mouth, slag-glass windows.
2. A generic megacity chapel under an overpass (reused by other districts until they get their own).

## Checks (critic)

- Reads as calm at thumbnail size; plants and lamp are the two things seen first.
- State palette for the city (red, gunmetal, white, grey, sodium orange); no crew pink larger than a tag.
- Left 760x760 crop still holds the doorway and the lamp.
- Nothing contradicts `faction.crew` or the lore bible; the place name and any keeper NPC are the lore-writer's to propose (`lore/_proposed/`), not this spec's.

## Status

Spec stub by the architect, 2026-11-19. The art-director drafts into `art/drafts/ASSET-077/`, the critic checks, kr0 marks on the Review Desk. Run `npm run index:build` after this file lands.

## Prompt

To be written by the art-director from the Look section (Gemini first).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |

## kr0's marks

| Date | Run | Mark | kr0's words | 
| --- | --- | --- | --- |
| 2026-11-20 | spec (no drafts yet) | keep | (none) |

The keep is on the spec stub: no image exists to make canon. Status stays `spec` until drafts are made. kr0 also asked on the same day (GDD-D144, q-safehouse-vows): full-screen, animated like the start screen, Cyberpunk Catholic, friendly.
