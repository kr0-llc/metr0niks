---
id: ASSET-059
name: "Hardlight Netsight map in ink: mockups"
category: ui
status: canon
owner: art-director
lore_ids: [faction.crew]
target: ui
size: 1920x1080
format: jpg
tool: hand
model: ""
credit_budget: 0
reference_images: []
canon: [art/ui/canon/netsight-v1.jpg]
tags: [hardlight, ui, mockup, netsight, redesign-r2]
canon_tags: []
updated: 2026-11-16
---

## Why

kr0, 2026-11-13: "i want a thorough review of existing UI screens, then many suggestions for improvements, mockups etc. i like the splash screen with art idea it had." Full critique: `research/2026-11-13-hardlight-ui-review/README.md`.

## Look

Round 3 (r2), for kr0's note "start with what we already have and improve": each option is today's Netsight map (2026-11-13 capture) with changes on top.

- `a-today-cleaned`: Bandwidth with ticks in the header, the powers as three big cards, legend folded to a key
- `b-cursor`: the power about to be cast shows at the cursor with its circle, cost and how many it catches
- `c-paper-frame`: enemy counts by type up top, powers as tabs on the left edge

Round 1 (r1): Today: the paper frame and legend are a step up; the legend lists 8 things all the time, the hint strip is a sentence, Esc closes the map and pauses in the same press. Star the options to build; Fix with a note to mix them. kr0 2026-11-03: 'I like the cyan hologram look because it looks cyber punky but I wonder if we can convert that to the ink aesthetic'; Tab toggles, Esc only pauses.

Options (1920x1080 layout mockups; backgrounds are canon art or ASSET-052/053 drafts, not in-game frames):

- `a-paper-cyan`: Netsight A: the city map on paper with the hologram drawn in cyan ink; red government pictograms
- `b-blueprint`: Netsight B: cyan ink on indigo wash, like a blueprint; the street HUD fades to the hand only
- `c-inset`: Netsight C: a round inset map over the live street; hold Tab to grow it


## Prompt

Hand-made layout mockups: HTML and CSS in the game's own fonts (Bangers, Patrick Hand SC) and palette, rendered to JPG with Playwright. No image model. Source: `research/2026-11-13-hardlight-ui-review/mockups.html`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-13 | hand (HTML, Playwright) | none | 0 | 3 mockups in `art/drafts/ASSET-059/r1/` |
| r2 | 2026-11-16 | hand (HTML, Playwright) | none | 0 | 3 mockups in `art/drafts/ASSET-059/r2/`, source `research/2026-11-13-hardlight-ui-review/mockups-r2.html` |

## Critic (2026-11-13)

[critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md): c's live inset fights Tab as the overview toggle ([GDD-D72](../../decisions/gdd-decisions.md)); the 'hold Tab to grow' line is removed but the idea needs a rule. Pick: a.

## Critic (2026-11-16)

r2 [critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r3.md): b casts with 1 at the cursor and counts the drones it catches; c gained a Bandwidth meter. Pick: a.

## kr0's marks

2026-11-15 (Review Desk, sub-20261115232120-854): **fix**, note: "start with what we already have and improve or give new options. these are all not applicable to the current hardlight game.". Answered by run r2.

2026-11-16 (Review Desk, sub-20261116014841-427): **keep**, starred r2-a-today-cleaned; moved to `art/ui/canon/netsight-v1.jpg`.
