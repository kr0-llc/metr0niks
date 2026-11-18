---
id: ASSET-072
name: "Hardlight raid report, round 3: five simple versions with a save code button"
category: ui
status: retired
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
tags: [hardlight, ui, mockup, report, coop, redesign-r3]
canon_tags: []
updated: 2026-11-16
---

## Why

kr0, 2026-11-15, on ASSET-061 (fix, starred r1-a-comic-page): "give more versions of this. in multiplayer it should work too. code should be save code. can just hide it and make it a clickable button. keep this screen simple."

## Look

- No fixed district name (NC-4, NC-5 open): headers read LEVEL n and the condition. Stamps in palette pink, not teal.
- The comic page stays the direction; each version has at most three blocks and two buttons: TO THE GARAGE (big) and SAVE CODE (small, the code hidden until pressed).
- One code only, called the save code; the replay code is gone from this screen.
- Works in co-op: one column per pilot in their colour (P1 pink, P2 cyan), one shared contract stamp, a 'P2 ready' mark; a pilot down at extract still banks (GDD co-op rule).
- Splash art is ASSET-053 (kr0 keep, 2026-11-15), shown as backgrounds; not canon files yet.
- Wave table folded behind 'wave details' or gone.

Options (r2, latest: `art/drafts/ASSET-072/r2/ASSET-072-r2-<option>.jpg`; r1 kept for comparison):

- `a-two-panels`: A, comic page in two panels: bank and the job stamp; your best moment on the district splash; TO THE GARAGE and a small SAVE CODE
- `b-coop-split`: B, co-op: a column per pilot with bank, best combo, kills and Perfects; the shared JOB DONE +18 EACH stamp between; P2 ready; each saves their own code
- `c-splash-caption`: C, one splash panel: the district's drop art fills the screen; a cream caption with the bank; the job stamp in the corner; two buttons
- `d-destroyed`: D, destroyed, just as simple: the lost raid scrap struck through, back to level 1, what you keep, the same two buttons
- `e-code-open`: E, SAVE CODE pressed: one small card with the code, Copy and one plain line; Close returns to the page

## Prompt

Hand-made layout mockups: HTML and CSS in the game's fonts (Bangers, Patrick Hand SC) and the ink palette, drawn over real build captures. No image model, no words for a model to draw. Source: `art/prompts/ASSET-069-068-r1-mockups.html` (one page, every frame), rendered by `art/prompts/ui-r3-render.cjs` (Playwright core with the system Chrome, 1920x1080, deviceScaleFactor 1).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-16 | hand (HTML, Playwright + Chrome) | none | 0 | 5 mockups in `art/drafts/ASSET-072/r1/`. Self-check: simple (two buttons), save code hidden behind a button, a co-op layout. Dropped nothing. |
| r2 | 2026-11-16 | hand (HTML, Playwright + Chrome) | none | 0 | 5 r2 frames in `art/drafts/ASSET-072/r2/`. a drops the wave-details fold and adds one line for the crate and the floor; b shows +18 per pilot alive at completion; c adds the best moment; d labels RAID SCRAP and mentions the crate item; e shows a real-length `HL1-…` code that wraps and names upgrades and records. No district names; stamp in pink. Source `art/prompts/ASSET-069-068-r2-mockups.html`. |

## Critic (2026-11-16)

[critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r3-branch.md): No fails. a 0.75, b 0.8, c 0.65, d 0.8, e 0.7 pass; fixes folded into r2. Shared fixes in r2: heat is ink warming to pink (no amber, sodium orange is street light only); save codes shown as real-length `HL1-…` strings (wrapped or ellipsed); no fixed district names (LEVEL n + condition); contract stamp in palette pink, not teal; text at least 22 px; combo beside the heat bar; wave 5 shown as the Uplink beat (DROP THE JUGGERNAUT · THEN HOLD THE ZONE · n LEFT, GDD-D115 proposed) instead of WAVE 5/5; title links per plan S1.

## kr0's marks

None yet. (Round 2 marks this answers: ASSET-061, 2026-11-15.)

Retired 2026-11-16 (merge of main into ui-redesign): renumbered from ASSET-067 because main used that id for the Foundry Belt map; superseded by ASSET-061 (canon report receipt and destroyed in art/ui/canon/), which kr0 already marked on main. Kept for history.
