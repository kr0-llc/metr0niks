---
id: ASSET-054
name: "Hardlight title screen and resume code: mockups"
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
canon: [art/ui/canon/title-poster-v1.jpg]
tags: [hardlight, ui, mockup, title, redesign-r2]
canon_tags: []
updated: 2026-11-16
---

## Why

kr0, 2026-11-13: "i want a thorough review of existing UI screens, then many suggestions for improvements, mockups etc. i like the splash screen with art idea it had." Full critique: `research/2026-11-13-hardlight-ui-review/README.md`.

## Look

Today: a centred paper card hides the art; five equal buttons; the resume code (the only save) is a grey IMGUI box; Quit and New campaign drop the campaign without a word; the logo 0 reads as an O. Star the options to build; Fix with a note to mix them. kr0 2026-11-03 picked title A and asked for the art to be 'animated like a diorama we watch people move around the scene working etc'. Art: ASSET-052.

Options (1920x1080 layout mockups; backgrounds are canon art or ASSET-052/053 drafts, not in-game frames):

- `a-poster-diorama`: Title A: diorama art full-bleed, logo bottom-left, one CONTINUE, rest as text links, resume code inline
- `b-clipboard`: Title B: diorama with the menu as Dao's clipboard on the counter
- `c-cover`: Title C: comic cover masthead, issue number = level
- `d-confirm`: Title: NEW CAMPAIGN over a live campaign asks first and hands you the code

## Prompt

Hand-made layout mockups: HTML and CSS in the game's own fonts (Bangers, Patrick Hand SC) and palette, rendered to JPG with Playwright. No image model. Source: `research/2026-11-13-hardlight-ui-review/mockups.html`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-13 | hand (HTML, Playwright) | none | 0 | 4 mockups in `art/drafts/ASSET-054/r1/` |

## Critic (2026-11-13)

All pass ([critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md)). Pick: a, plus d's Start over warning.

## kr0's marks

2026-11-14 (Review Desk, sub-20261114234916-167): no mark; starred r1-a-poster-diorama. Stays in review until a keep.

2026-11-15 (Review Desk, sub-20261115232120-854): **keep**, starred r1-a-poster-diorama; moved to `art/ui/canon/title-poster-v1.jpg`.
