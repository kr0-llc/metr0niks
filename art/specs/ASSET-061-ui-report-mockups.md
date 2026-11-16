---
id: ASSET-061
name: "Hardlight raid report: mockups"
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
canon: [art/ui/canon/report-receipt-v1.jpg, art/ui/canon/report-destroyed-v1.jpg]
tags: [hardlight, ui, mockup, report, redesign-r2]
canon_tags: []
updated: 2026-11-16
---

## Why

kr0, 2026-11-13: "i want a thorough review of existing UI screens, then many suggestions for improvements, mockups etc. i like the splash screen with art idea it had." Full critique: `research/2026-11-13-hardlight-ui-review/README.md`.

## Look

Round 4 (r3), for kr0's note "I like concept of the receipt and these simple ones": receipts kept as simple as the cards.

- `a-receipt`: what you carried out, five lines, one total, one button
- `b-receipt-coop`: one receipt per pilot, the shared contract on both, ready up
- `c-receipt-void`: death as a VOID receipt: lost and kept
- `d-simple-card`: the starred simple card, tighter
- `e-stub`: a receipt stub over the last frame

Round 3 (r2), for kr0's note: more versions, works in co-op, "save code" not resume code, hidden behind a button, simple.

- `a-simple`: stamp, banked scrap, contract, three highlights, one button
- `b-coop`: one result, the shared contract, each pilot side by side, ready up
- `c-destroyed`: lost and kept, said plainly
- `d-coop-one-down`: co-op where one pilot was destroyed
- `e-strip`: one strip over the frozen last frame

Round 1 (r1): Today: big title and BANK count-up are good; a 7-column wave table dominates; 'Affordable now' is a run-on line; Replay code and Resume code sit side by side; an 'OT' row is left from the removed Overtime. Star the options to build; Fix with a note to mix them. kr0 2026-11-03 picked report A (comic page).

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
| r2 | 2026-11-16 | hand (HTML, Playwright) | none | 0 | 5 mockups in `art/drafts/ASSET-061/r2/`, source `research/2026-11-13-hardlight-ui-review/mockups-r2.html` |
| r3 | 2026-11-16 | hand (HTML, Playwright) | none | 0 | 5 mockups in `art/drafts/ASSET-061/r3/`, source `research/2026-11-13-hardlight-ui-review/mockups-r3.html` |

## Critic (2026-11-13)

All pass ([critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md)). Pick: a, with c for a death.

## Critic (2026-11-16)

r2 [critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r3.md): co-op says P2; a pilot who went down still banks what they carried (GDD Extract); the strip shows no live boss. Pick: a solo, b co-op, c death.

## Critic (2026-11-16, r3)

r3 [critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r4.md): all five pass; buttons moved off the captions. Pick: a solo, b co-op, c death.

## kr0's marks

2026-11-14 (Review Desk, sub-20261114234916-167): no mark; starred r1-a-comic-page. Stays in review until a keep.

2026-11-15 (Review Desk, sub-20261115232120-854): **fix**, note: "give more versions of this. in multiplayer it should work too.  code should be save code. can just hide it and make it a clickable button. keep this screen simple. ". Answered by run r2.

2026-11-16 (Review Desk, sub-20261116014841-427): **fix**, note: "I like concept of the receipt and these simple ones. ". Starred: ASSET-061-r2-c-destroyed.jpg, ASSET-061-r2-a-simple.jpg. Answered by run r3.

2026-11-16 (Review Desk, sub-20261116031348-610): **keep**; starred r3 a-receipt and r2 c-destroyed, moved to `art/ui/canon/report-receipt-v1.jpg` and `report-destroyed-v1.jpg`.
