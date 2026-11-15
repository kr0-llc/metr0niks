---
id: ASSET-058
name: "Hardlight uplink, extract and boss moments: mockups"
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
canon: [art/ui/canon/uplink-boss-banner-v1.jpg, art/ui/canon/uplink-one-name-v1.jpg]
tags: [hardlight, ui, mockup, uplink, redesign-r2]
canon_tags: []
updated: 2026-11-15
---

## Why

kr0, 2026-11-13: "i want a thorough review of existing UI screens, then many suggestions for improvements, mockups etc. i like the splash screen with art idea it had." Full critique: `research/2026-11-13-hardlight-ui-review/README.md`.

## Look

Today: one objective has five names (Uplink, Upl1nk, UPLINK NODE, EXTRACTION, ZONE CHARGED); the 6 s extract card is a block of numbers though Overtime is gone ([GDD-D102](../../decisions/gdd-decisions.md)). Star the options to build; Fix with a note to mix them. kr0 2026-11-03 picked extract A (two stamps; with Overtime gone, one stamp).

Options (1920x1080 layout mockups; backgrounds are canon art or ASSET-052/053 drafts, not in-game frames):

- `a-one-name`: Objective A: one name (UPLINK) through every beat, one pill
- `b-extract-stamp`: Extract B: the 6 s card becomes one stamp with a fuse; ENTER or wait
- `c-boss-banner`: Boss C: entrance banner then a slim bar with phase pips

## Prompt

Hand-made layout mockups: HTML and CSS in the game's own fonts (Bangers, Patrick Hand SC) and palette, rendered to JPG with Playwright. No image model. Source: `research/2026-11-13-hardlight-ui-review/mockups.html`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-13 | hand (HTML, Playwright) | none | 0 | 3 mockups in `art/drafts/ASSET-058/r1/` |

## Critic (2026-11-13)

[critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md): c's three phase bars invent a rule (banner relabelled Warden). Pick: a plus b.

## Since (2026-11-15)

2026-11-15 GDD: the raid boss is the Juggernaut (the Warden is backlog). The canon boss banner reads WARDEN; letter it JUGGERNAUT when built.

## kr0's marks

2026-11-14 (Review Desk, sub-20261114234916-167): **keep**, starred r1-c-boss-banner and r1-a-one-name; both moved to `art/ui/canon/`. The critic's note on c (three phase bars invent a rule) stands for the build: the banner look is canon, the phase bars need a rule before they are built.
