---
id: ASSET-061
name: "Hardlight raid report: mockups"
category: ui
status: review
owner: art-director
lore_ids: [faction.crew]
target: ui
size: 1920x1080
format: jpg
tool: hand
model: ""
credit_budget: 0
reference_images: []
canon: []
tags: [hardlight, ui, mockup, report, redesign-r2]
canon_tags: []
updated: 2026-11-15
---

## Why

kr0, 2026-11-13: "i want a thorough review of existing UI screens, then many suggestions for improvements, mockups etc. i like the splash screen with art idea it had." Full critique: `research/2026-11-13-hardlight-ui-review/README.md`.

## Look

Today: big title and BANK count-up are good; a 7-column wave table dominates; 'Affordable now' is a run-on line; Replay code and Resume code sit side by side; an 'OT' row is left from the removed Overtime. Star the options to build; Fix with a note to mix them. kr0 2026-11-03 picked report A (comic page).

Options (1920x1080 layout mockups; backgrounds are canon art or ASSET-052/053 drafts, not in-game frames):

- `a-comic-page`: Report A: comic page: bank, best moment, contract stamp, salvage, three parts you can buy now
- `b-receipt`: Report B: Dao's scrap receipt, line by line, then spend it
- `c-destroyed`: Report, MECH DESTROYED: what you lost, what you kept, one way back

## Prompt

Hand-made layout mockups: HTML and CSS in the game's own fonts (Bangers, Patrick Hand SC) and palette, rendered to JPG with Playwright. No image model. Source: `research/2026-11-13-hardlight-ui-review/mockups.html`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-13 | hand (HTML, Playwright) | none | 0 | 3 mockups in `art/drafts/ASSET-061/r1/` |

## Critic (2026-11-13)

All pass ([critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md)). Pick: a, with c for a death.

## kr0's marks

2026-11-15 (Review Desk, `feedback/human/2026-11-16-review-desk-marks.md`): **fix**; kept ASSET-061-r1-a-comic-page.jpg. kr0: "give more versions of this. in multiplayer it should work too.  code should be save code. can just hide it and make it a clickable button. keep this screen simple. " Answered by round 3, ASSET-067.

2026-11-14 (Review Desk, sub-20261114234916-167): no mark; starred r1-a-comic-page. Stays in review until a keep.
