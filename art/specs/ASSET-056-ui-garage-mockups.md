---
id: ASSET-056
name: "Hardlight garage, crew stations and Netsight hand: mockups"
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
reference_images: [art/characters/breaker/canon/turnaround-v1.jpg, art/characters/dao-mandela/canon/sheet-v1.jpg, art/characters/spooky-j/canon/sheet-v1.jpg, art/characters/dz33/canon/sheet-v1.jpg]
canon: [art/ui/canon/garage-bay-v1.jpeg, art/ui/canon/garage-shelf-v1.jpg, art/ui/canon/garage-powers-v1.jpg]
tags: [hardlight, ui, mockup, garage, redesign-r2]
canon_tags: []
updated: 2026-11-16
---

## Why

kr0, 2026-11-13: "i want a thorough review of existing UI screens, then many suggestions for improvements, mockups etc. i like the splash screen with art idea it had." Full critique: `research/2026-11-13-hardlight-ui-review/README.md`.

## Look

Round 4 (r4), for kr0's note "match the diorama from the title screen, or a view from the front of it, like we transition to it from the title; separately make alternative UI concepts". Backdrop: plate b (r3), the title cutaway's garage seen from the front.

- `a-shelf`: kr0's starred bottom shelf on that garage
- `b-stations`: the crew are the stations (Spooky J = parts, Dz33's table = powers, Dao's counter = next raid), tags over each
- `c-holo-powers`: Netsight powers projected over Dz33's holo table
- `d-dao-counter`: the next raid as Dao's job sheet, the save code on it
- `e-blueprint`: alternative: a blueprint schematic of the six slots
- `f-transition`: how the title pushes in to this view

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

Hand-made layout mockups: HTML and CSS in the game's own fonts (Bangers, Patrick Hand SC) and palette, rendered to JPG with Playwright. No image model. Source: `research/2026-11-13-hardlight-ui-review/mockups.html`. Run r3 adds background plates only, from Gemini: `art/prompts/ASSET-056-r3.txt`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-13 | hand (HTML, Playwright) | none | 0 | 4 mockups in `art/drafts/ASSET-056/r1/` |
| r2 | 2026-11-16 | hand (HTML, Playwright) | none | 0 | 5 mockups in `art/drafts/ASSET-056/r2/`, source `research/2026-11-13-hardlight-ui-review/mockups-r2.html` |
| r3 | 2026-11-16 | Gemini gemini-3.1-flash-image direct (16:9, 2K; refs: ASSET-052 r2-full draft as layout, then canon Breaker, Dao Mandela, Spooky J, Dz33 sheets) | `r3/plates/ASSET-056-r3-plate-b.jpeg`, `-plate-e.jpeg` (+ `-1920.jpg` 16:9 crops without the paper margin), `r3/ASSET-056-r3-push-in-strip.jpg`; retired `r3/plates/_retired/ASSET-056-r3-plate-a.jpeg`, `-plate-c.jpeg` | 0 Scenario CU (4 Gemini image calls) | Background plates for the garage UI, for kr0's note (the same garage as the title cutaway, seen from the front, as if pushed in from the title). Prompt `art/prompts/ASSET-056-r3.txt`. b: inside the same bay as r2-full, straight on and closer; Breaker large left of centre in its gantry (one cannon, spike, pink lens; same arm sides as r2-full, so the push-in reads), Spooky J welding its shoulder on the catwalk, Dz33 at the holo-table front left, Dao Mandela at the lamp-lit counter; right third is the dim side wall with shelving and crates, a dark floor band along the bottom. Faults: one bright pink wall sign at the edge of the right third, a world-map hologram, letter-like tags on the mech's chest (as on the canon sheet). e (from a crop of r2-full around the bay): closer, eye level, inside the room; arms on the canon sides (cannon viewer-left, half hidden behind Dz33; spike viewer-right), Spooky J welding high, Dao behind a counter in a back room, right third is shelving and cables in shadow, a bottom band of dark floor. Faults: arms mirrored against r2-full and plate b, letter-like tags on the counter front and the mech, a gantry and back room that differ from r2-full. push-in strip (bonus, no model call): r2-full (signs blanked from the ASSET-052 r5 plate), a halfway crop, plate b. Dropped a and c: both came back as copies of the title cutaway (signs now blank) with no push-in. |
| r4 | 2026-11-16 | hand (HTML, Playwright) over r3 plate b | none | 0 | 6 mockups in `art/drafts/ASSET-056/r3/` (ASSET-056-r3-*.jpg), source `research/2026-11-13-hardlight-ui-review/mockups-r4-garage.html` |

## Critic (2026-11-13)

[critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md): d listed Ping as a hand ability; fixed to Trace (R), Ping is the middle-click marker ([GDD-D100](../../decisions/gdd-decisions.md)). Pick: b with a's always-visible hand. Part ranges on cards are display placeholders, not GDD numbers.

## Since (2026-11-15)

kr0 2026-11-08 (older garage thread): keep it simple, one bay, no multiple workbenches, crew NPCs walk and work in the background. b-stations only as tabs on one panel; a-refined fits best.

## Critic (2026-11-16)

r2 [critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r3.md): the Plasma cutter is an Arm-L part, so the layouts now show the ARM L tab; overlaps fixed. d-powers and e-save-code pass. Pick: a (safest) or c (most different).

## kr0's marks

2026-11-15 (Review Desk, sub-20261115232120-854): **fix**, note: "call them netsight powers not netsight hand. don't need compare screen. give me options for UI of garage view. what is the jobs & code screen.". Answered by run r2.

2026-11-16 (Review Desk): **fix**, note: "Make sure match with diorama from title screen or at least a view from the front of the diorama. Like we transition to it from title screen." Run r3 makes the background plates; the orchestrator draws the UI on them.

2026-11-16 (Review Desk, sub-20261116031348-610): **keep**; starred r3 plate b (the bay), a-shelf and c-holo-powers, moved to `art/ui/canon/garage-bay-v1.jpeg`, `garage-shelf-v1.jpg`, `garage-powers-v1.jpg`.
