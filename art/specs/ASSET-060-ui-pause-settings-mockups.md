---
id: ASSET-060
name: "Hardlight pause and settings: mockups"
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
canon: [art/ui/canon/pause-v1.jpg]
tags: [hardlight, ui, mockup, pause, redesign-r2]
canon_tags: []
updated: 2026-11-15
---

## Why

kr0, 2026-11-13: "i want a thorough review of existing UI screens, then many suggestions for improvements, mockups etc. i like the splash screen with art idea it had." Full critique: `research/2026-11-13-hardlight-ui-review/README.md`.

## Look

Today: pause is ink and holds the contract (good); Settings is default-grey IMGUI with raw decimals (0.110), no Esc, no effects volume, reduced effects only on F8; FAILED contract state never shows. Star the options to build; Fix with a note to mix them. kr0 2026-11-03: pause A, settings B ('Let's go with a and b for now').

Options (1920x1080 layout mockups; backgrounds are canon art or ASSET-052/053 drafts, not in-game frames):

- `a-pause`: Pause A: ink card, contract, resume code with Copy, controls for what you fitted
- `b-settings`: Settings B: side drawer with tabs; no grey IMGUI, Esc closes, percentages not decimals
- `c-interface`: Settings, Interface tab: reduced effects as a switch (not only F8), tips, comms, text size (no accessibility suite, per [GDD-D80](../../decisions/gdd-decisions.md))
- `d-camera`: Settings, Camera tab: the four views as picture cards

## Prompt

Hand-made layout mockups: HTML and CSS in the game's own fonts (Bangers, Patrick Hand SC) and palette, rendered to JPG with Playwright. No image model. Source: `research/2026-11-13-hardlight-ui-review/mockups.html`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-13 | hand (HTML, Playwright) | none | 0 | 4 mockups in `art/drafts/ASSET-060/r1/` |

## Critic (2026-11-13)

[critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md): c's text size and reduced effects read as accessibility, which [GDD-D80](../../decisions/gdd-decisions.md) drops, while the F8 reduced-effects toggle still exists; kr0 to settle. Pick: a, plus b and d.

## kr0's marks

2026-11-14 (Review Desk, sub-20261114234916-167): **keep**, starred r1-a-pause; moved to `art/ui/canon/pause-v1.jpg`. Settings options b to d not picked; the text-size question stays open.
