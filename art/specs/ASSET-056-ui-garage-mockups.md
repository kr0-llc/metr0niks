---
id: ASSET-056
name: "Hardlight garage, crew stations and Netsight hand: mockups"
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
tags: [hardlight, ui, mockup, garage, redesign-r2]
canon_tags: []
updated: 2026-11-16
---

## Why

kr0, 2026-11-13: "i want a thorough review of existing UI screens, then many suggestions for improvements, mockups etc. i like the splash screen with art idea it had." Full critique: `research/2026-11-13-hardlight-ui-review/README.md`.

## Look

Round 3 (r2), for kr0's note: "Netsight powers" (never "hand"), no compare screen, more garage view options, and what "jobs & code" was. Backgrounds are the real garage bay from the 2026-11-13 captures.

- `a-right-panel`: today's right panel cleaned (labelled scrap, NETSIGHT POWERS and SAVE CODE buttons, next-raid card)
- `b-bottom-shelf`: the mech gets the screen; slots and big part cards on a bottom shelf
- `c-mech-callouts`: six callouts on the mech; click one for a small slot popover
- `d-powers`: the Netsight powers screen (two slots, four powers, Mk and cost, Trace always on R)
- `e-save-code`: "jobs" was the next-raid card (contract, condition, twist); "code" is the save code, behind a button that reveals and copies it

Round 1 (r1): Today: good bones (one panel, three bars, one button), but scrap has no label, the Netsight hand and the resume code hide behind two 20 pt links, tabs are 15 pt, three rows of parts show, and Dao, Spooky J and Dz33 are canon but never speak. Star the options to build; Fix with a note to mix them. kr0 2026-11-03: garage B, crew shown as portraits for talk plus figures in the bay (C), 'keep it simple with animations and transitions'.

Options (1920x1080 layout mockups; backgrounds are canon art or ASSET-052/053 drafts, not in-game frames):

- `a-refined`: Garage A: today's layout tidied: labelled scrap, resume code with Copy up top, 22pt+ text, 4 rows, hand cards always visible, crew portraits
- `b-stations`: Garage B: three crew stations as tabs (PARTS with Spooky J, NETSIGHT with Dz33, JOBS with Dao), portrait + one bark
- `c-compare`: Garage C: compare NOW vs NEW as two cards with only the stats that change
- `d-netsight-table`: Garage D: the Netsight hand at Dz33's holo-table: 3 slots, 4 abilities, Mk and cost visible


## Prompt

Hand-made layout mockups: HTML and CSS in the game's own fonts (Bangers, Patrick Hand SC) and palette, rendered to JPG with Playwright. No image model. Source: `research/2026-11-13-hardlight-ui-review/mockups.html`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-13 | hand (HTML, Playwright) | none | 0 | 4 mockups in `art/drafts/ASSET-056/r1/` |
| r2 | 2026-11-16 | hand (HTML, Playwright) | none | 0 | 5 mockups in `art/drafts/ASSET-056/r2/`, source `research/2026-11-13-hardlight-ui-review/mockups-r2.html` |

## Critic (2026-11-13)

[critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md): d listed Ping as a hand ability; fixed to Trace (R), Ping is the middle-click marker ([GDD-D100](../../decisions/gdd-decisions.md)). Pick: b with a's always-visible hand. Part ranges on cards are display placeholders, not GDD numbers.

## Since (2026-11-15)

kr0 2026-11-08 (older garage thread): keep it simple, one bay, no multiple workbenches, crew NPCs walk and work in the background. b-stations only as tabs on one panel; a-refined fits best.

## Critic (2026-11-16)

r2 [critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r3.md): the Plasma cutter is an Arm-L part, so the layouts now show the ARM L tab; overlaps fixed. d-powers and e-save-code pass. Pick: a (safest) or c (most different).

## kr0's marks

None yet.

2026-11-15 (Review Desk, sub-20261115232120-854): **fix**, note: "call them netsight powers not netsight hand. don't need compare screen. give me options for UI of garage view. what is the jobs & code screen.". Answered by run r2.
