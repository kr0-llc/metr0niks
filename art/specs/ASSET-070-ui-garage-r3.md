---
id: ASSET-070
name: "Hardlight garage view, round 3: five layouts over the build's garage"
category: ui
status: retired
owner: art-director
lore_ids: [faction.crew, place.garage, char.dz33]
target: ui
size: 1920x1080
format: jpg
tool: hand
model: ""
credit_budget: 0
reference_images: []
canon: []
tags: [hardlight, ui, mockup, garage, netsight-powers, redesign-r3]
canon_tags: []
updated: 2026-11-16
---

## Why

kr0, 2026-11-15, on ASSET-056 (fix, starred d-netsight-table and a-refined): "call them netsight powers not netsight hand. don't need compare screen. give me options for UI of garage view. what is the jobs & code screen."

## Look

- kr0's garage rules (2026-11-08): keep it simple, one bay, no multiple workbenches, three stats (Armour, Speed, Heat), the cream paper panel, the part shown on the mech before you buy.
- "Netsight powers" everywhere the old screens said "Netsight hand"; no compare screen.
- Backgrounds are the build's garage frames: `2026-11-13-ui/20-garage-after-raid.jpg` at 1:1 (a, d, e; the old top-left links are covered by the new top row), and a crop of `04-garage-part-selected.jpg` (b, c), where the shotgun preview really is on the mech.
- Scrap is labelled; SAVE CODE and NETSIGHT POWERS are real buttons, not 20 pt links; text 20 pt and up.
- The next job (contract, condition, twist) stays one sticky note, shared in co-op.
- Prices and stat changes follow the GDD parts table (Shotgun 44, Rail rifle 192, Minigun Mk II 35, Blackout Mk III 70).

Options (r2, latest: `art/drafts/ASSET-070/r2/ASSET-070-r2-<option>.jpg`; r1 kept for comparison):

- `a-one-panel`: A, one panel, tidied: today's layout with labelled scrap, NETSIGHT POWERS and SAVE CODE buttons, icon tabs with words, the job pinned to the panel, DROP IN inside it
- `b-bottom-tray`: B, bottom tray: the mech takes the whole upper screen; parts become cards with their art in one cream tray; stats and the one button at its end
- `c-tags-on-mech`: C, tags on the mech: the six slots are labels pinned to the real parts; click one and the cream panel opens beside it; no tab row
- `d-powers-tab`: D, Netsight powers on the same panel: a second tab, Dz33 says one line, two slots plus the locked third, three powers (Blackout, Decoy, Supply) with Mk and cost, and Trace (R) on its own line, not a power; no separate screen or workbench
- `e-job-and-code`: E, where 'jobs & code' went: the next job as a sticky note on the panel; SAVE CODE opens one small drop-down with the code and Copy; Replay a seed keeps its own fold

**What was the "jobs & code" screen?** It was not a screen in the game: it was the third tab (with Dao) of round-2 option `b-stations`, holding the next level's contract, condition and twist plus the resume code and seed replay, which today sit behind the garage's "Replay a seed" link and its contract note.

**Wording note for the architect:** the GDD and the build still say "Netsight hand" and "resume code"; kr0's "Netsight powers" and "save code" need a decision row before the build renames them.

## Prompt

Hand-made layout mockups: HTML and CSS in the game's fonts (Bangers, Patrick Hand SC) and the ink palette, drawn over real build captures. No image model, no words for a model to draw. Source: `art/prompts/ASSET-069-068-r1-mockups.html` (one page, every frame), rendered by `art/prompts/ui-r3-render.cjs` (Playwright core with the system Chrome, 1920x1080, deviceScaleFactor 1).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-16 | hand (HTML, Playwright + Chrome) | none | 0 | 5 mockups in `art/drafts/ASSET-070/r1/`. Self-check: one bay, one panel, three stats in all; no compare screen; 'Netsight powers' wording. Dropped nothing. |
| r2 | 2026-11-16 | hand (HTML, Playwright + Chrome) | none | 0 | 5 r2 frames in `art/drafts/ASSET-070/r2/`. Fixed the fail d: POWERS lists Blackout, Decoy and Supply; Trace (R) sits on its own line. a: the one big button says FITTED with upgrade and repair under it, +14 weight chip, plate scaled to drop the watermark; b: mech reframed so the shotgun shows above the tray, Power and Weight chips; c: next-job note and upgrade/repair row added; e: SAVE CODE holds only the `HL1-…` code and Copy, seed replay is its own fold, stat preview fixed. Source `art/prompts/ASSET-069-068-r2-mockups.html`. |

## Critic (2026-11-16)

[critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r3-branch.md): Fail d (Trace listed as a power, GDD-D115 (4)) fixed in r2. a 0.8, b 0.6, c 0.65, e 0.7 pass with fixes, folded into r2. Shared fixes in r2: heat is ink warming to pink (no amber, sodium orange is street light only); save codes shown as real-length `HL1-…` strings (wrapped or ellipsed); no fixed district names (LEVEL n + condition); contract stamp in palette pink, not teal; text at least 22 px; combo beside the heat bar; wave 5 shown as the Uplink beat (DROP THE JUGGERNAUT · THEN HOLD THE ZONE · n LEFT, GDD-D115 proposed) instead of WAVE 5/5; title links per plan S1.

## kr0's marks

None yet. (Round 2 marks this answers: ASSET-056, 2026-11-15.)

Retired 2026-11-16 (merge of main into ui-redesign): renumbered from ASSET-065 because main used that id for the uplink area sheets; superseded by ASSET-056 run r3 (canon garage-bay-v1, garage-shelf-v1, garage-powers-v1), which kr0 already marked on main. Kept for history.
