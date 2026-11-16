---
id: ASSET-057
name: "Hardlight in-raid HUD: mockups"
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
tags: [hardlight, ui, mockup, hud, redesign-r2]
canon_tags: []
updated: 2026-11-16
---

## Why

kr0, 2026-11-13: "i want a thorough review of existing UI screens, then many suggestions for improvements, mockups etc. i like the splash screen with art idea it had." Full critique: `research/2026-11-13-hardlight-ui-review/README.md`.

## Look

Today: the top-left column stacks pilot panel, effects, comms, condition and partner card down to a third of the screen; armour and heat are both pink; the Bandwidth number and hand cards are built but hidden, so a cast can't be planned without the map; five things share the top centre. Star the options to build; Fix with a note to mix them. kr0 2026-11-03 kept the rules 'show it when it changes' and 'one look everywhere'; the HUD layout was not picked yet.

Options (1920x1080 layout mockups; backgrounds are canon art or ASSET-052/053 drafts, not in-game frames):

- `a-two-zones`: HUD A: two zones: objective top-centre, everything about your mech at the bottom; comms bottom-left above the vitals
- `b-reticle`: HUD B: armour and heat as arcs around the crosshair; edges almost clean
- `c-gutter`: HUD C: comic gutter: the whole HUD in a cream panel border at the bottom
- `d-busy`: HUD A under load: boss, uplink, Overclock, combo, a tip and comms at once, with a fixed priority
- `e-callouts`: HUD redlines: what moves where, from today's HUD

## Prompt

Hand-made layout mockups: HTML and CSS in the game's own fonts (Bangers, Patrick Hand SC) and palette, rendered to JPG with Playwright. No image model. Source: `research/2026-11-13-hardlight-ui-review/mockups.html`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-13 | hand (HTML, Playwright) | none | 0 | 5 mockups in `art/drafts/ASSET-057/r1/` |

## Critic (2026-11-13)

[critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md): a to c said WAVE 2/4 (fixed to 2/5); d showed uplink charge while the boss lives, an 8 s Overclock and a mislabelled boss (fixed: charge waits for the boss, 15 s x1.5, Warden). Still open: e moves the sector condition off the HUD, which [GDD-D86](../../decisions/gdd-decisions.md) keeps. Pick: a or b.

## kr0's marks

2026-11-15 (Review Desk, `feedback/human/2026-11-16-review-desk-marks.md`): **fix #hardlight #concept-art**. kr0: "i like being able to see the armor and heat as bars. i like the boss health. i think the bandwidth meter can be with health and armor. i like the ticks for it. i don't like the flat card in the bottom. give more variation. use the real in game view not concept art as a backgroun." Answered by round 3, ASSET-064.
