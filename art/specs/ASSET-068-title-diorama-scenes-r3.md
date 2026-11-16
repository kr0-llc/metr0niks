---
id: ASSET-068
name: "Hardlight title diorama, round 3: three other scenes from canon concept art and motion loops"
category: ui
status: retired
owner: art-director
lore_ids: [faction.crew, place.garage, place.the-city, frame.breaker]
target: key-art
size: 1920x1080
format: jpg
tool: hand
model: ""
credit_budget: 0
reference_images: []
canon: []
tags: [hardlight, ui, title, diorama, animation, loop, redesign-r3]
canon_tags: []
updated: 2026-11-16
---

## Why

kr0, 2026-11-15, on ASSET-052 (fix): "this looks ok for now but try to get the scene to be animated. give other diograma scene to use for the title screen. pull from concept art if required."

## Look

- Scenes from canon concept art only (`npm run art:find`): `art/levels/megacity/canon/crew-garage-v1.jpg` (ASSET-026), `black-market-street-v1.jpg` (ASSET-028), `undercity-stacks-v1.jpg` (ASSET-019).
- Laid out as kr0's kept title (ASSET-054 a; c is a variant with the menu top left): logo with the pink zero, CONTINUE · LEVEL 3, one line of links per plan S1 (NEW CLIMB · CO-OP · SETTINGS · QUIT), a 'Have a save code?' card with a paste field, PASTE and LOAD.
- Each frame lists its 8 s loop with numbered callouts on the art: what moves and where.
- Motion test in four 8 s MP4 loops (960x540, 15 fps): camera drift, two rain layers, light breathing and flicker, weld sparks, steam, falling rubbish. The ASSET-052 r1-a diorama gets the same treatment.
- Still art can only move its light, rain and camera this way; people walking need cut-out plates (the r2 plate test showed the model can't cut them cleanly) or the in-engine garage with its animated crew figures.
- Art text is never canon: r2 blanks every lettered sign (market) and the shutter graffiti and wall glyphs (Chop Shop); real lettering comes later from `content/text/`.

Options (r2, latest: `art/drafts/ASSET-068/r2/ASSET-068-r2-<option>.jpg`; r1 kept for comparison):

- `a-chop-shop-outside`: A, the Chop Shop from the street: shutter light breathes, weld sparks inside, the roof watcher, lamps flicker, a train on the overpass
- `b-black-market`: B, black market under the El: crowd sways in two layers, stall steam, neon buzz, the big crew mech turns its head, El train
- `c-undercity-stacks`: C, the undercity stacks: the crew mech walks home, rubbish pours from the chute, barrel fires and windows, washing swings; menu top left
- `loop-diorama.mp4`: Motion test on ASSET-052 r1-a (kr0: 'looks ok for now'): camera drift, rain in the shutter, holo-table and shutter light breathing, weld spark
- `loop-chopshop.mp4 / loop-market.mp4 / loop-stacks.mp4`: The same motion test on A, B and C

## Prompt

Title frames: `art/prompts/ASSET-069-068-r1-mockups.html` (one page, every frame), rendered by `art/prompts/ui-r3-render.cjs` (Playwright core with the system Chrome, 1920x1080, deviceScaleFactor 1). Loops: `art/prompts/ASSET-068-r1-loops.html` (one scene per `#name`), captured by `art/prompts/ui-r3-loops.cjs` (120 frames at 15 fps by setting each CSS animation's time, then ffmpeg H.264). No image model.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-16 | hand (HTML, Playwright + Chrome) | none | 0 | 3 title frames and 4 loops in `art/drafts/ASSET-068/r1/`. 0 Scenario credits, no image generation (HTML/CSS loops cost nothing). Self-check: canon art only, logo zero reads as Ø in pink, no State red added. |
| r2 | 2026-11-16 | hand (HTML, Playwright + Chrome) | none | 0 | 3 r2 frames and 3 r2 loops in `art/drafts/ASSET-068/r2/` (ASSET-068-r2-loop-chopshop/market/stacks.mp4; the ASSET-052 diorama loop stays r1). Fixed the fail b: every lettered sign on the market art is blanked with a plain panel in its own colour, in the frame and the loop. a: shutter graffiti and wall glyphs blanked; c: the crew mech gets pink lamps, and c is labelled a layout variant. Title links per plan S1 (NEW CLIMB · CO-OP · SETTINGS · QUIT) and the save-code card has a paste field, PASTE and LOAD. Source `art/prompts/ASSET-069-068-r2-mockups.html`. |

## Critic (2026-11-16)

[critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r3-branch.md): Fail b (image-model sign lettering) fixed in r2. a 0.75, c 0.65 pass with fixes, folded into r2. Shared fixes in r2: heat is ink warming to pink (no amber, sodium orange is street light only); save codes shown as real-length `HL1-…` strings (wrapped or ellipsed); no fixed district names (LEVEL n + condition); contract stamp in palette pink, not teal; text at least 22 px; combo beside the heat bar; wave 5 shown as the Uplink beat (DROP THE JUGGERNAUT · THEN HOLD THE ZONE · n LEFT, GDD-D115 proposed) instead of WAVE 5/5; title links per plan S1.

## kr0's marks

None yet. (Round 2 marks this answers: ASSET-052, 2026-11-15.)

Retired 2026-11-16 (merge of main into ui-redesign): superseded by ASSET-052 runs r3 to r6 (kept r6 loops, art/ui/canon/title-*-loop-v1.mp4), which kr0 already marked on main. Kept for history.
