---
id: ASSET-003
name: "Megapolis battlefield: the stacked interchange (Hardlight Raid, ink)"
category: environment
status: canon
owner: art-director
lore_ids: [place.the-city, faction.crew, faction.government, enemy.tick-drone]
target: concept
size: 2752x1536 (kept at 1920x1072 jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 80
reference_images: [art/boards-hardlight/ink-level.jpg, art/boards-hardlight/ink-gameplay.jpg]
canon: [art/levels/megacity/canon/stacked-interchange-v1.jpg, art/levels/megacity/canon/stacked-interchange-v2.jpg, art/levels/megacity/canon/stacked-interchange-v3.jpg, art/levels/megacity/canon/stacked-interchange-v4.jpg, art/levels/megacity/canon/stacked-interchange-v5.jpg, art/levels/megacity/canon/stacked-interchange-v6.jpg]
updated: 2026-11-06
---

## Why

kr0, 2026-11-02: "we want the battles to be more epic. we want the feeling of a megapolis with ample space for large battles. create 3 different concept art for this." One of three megapolis battlefield directions (ASSET-002, 003, 004), each a different kind of space at the 10 m mech scale. Today's Raid Lab district is 192 x 192 m with 12 m streets.

## Look

- Ink look (Hardlight Raid, kr0 2026-11-02; `art/boards-hardlight/prompts.json` looks.ink): hand-inked black linework, flat watercolour washes on cream paper, chunky friendly mechs, muted indigo and slate night washes, hot pink #ff4f9a and cyan spot colour for neon, holograms and the crew. Not Grime Micro: that is the voxel prototype's look.
- A multi-level highway interchange: four stacked tiers of curving overpasses about 50 m wide and about 25 m apart, on massive pillars, with a skyline to the horizon.
- One span broken and tilted into a ramp between tiers.
- Crew mechs fight on the middle deck, one jump-jetting between decks; government walkers hold the upper deck; a convoy and walkers come along the lowest road; drones between the pillars.
- Trucks and 6 m lamp posts for scale; the fight is vertical.

## Prompt

Concept art for a co-op mech game, wide cinematic landscape composition, elevated three-quarter view. A colossal multi-level highway interchange in a vast cyberpunk megapolis at night: four stacked tiers of broad curving overpasses and ramps on massive concrete pillars, each deck about 50 metres wide and about 25 metres above the next, looping and crossing. Behind it an endless skyline of towers, megablocks and neon recedes to the horizon. One overpass span has broken and tilts down as a ramp to the tier below. A large battle across all tiers: four chunky crew mechs about 10 metres tall, each a different design, fight on the middle deck, one mid-air on cyan jump-jets leaping between decks; government walkers hold the upper deck and fire down; a convoy of government armoured trucks and more walkers advance along the lowest road; drones swarm between the pillars. Trucks and 6 metre lamp posts tiny next to the mechs. Explosions, tracer lines, smoke, rain. Style: INK LOOK exactly like the two reference images: hand-inked black linework with slightly wobbly pen lines, flat watercolour washes on cream paper with visible paper grain, chunky friendly rounded mech shapes. Cyberpunk night: muted indigo and slate grey washes, with hot pink #ff4f9a and cyan spot colour only for neon, holograms and the crew. Crew mechs look like the chunky rust-tan and slate crew mechs in the second reference (rounded armour, pink glowing lenses and vents, cyan jump-jet flames), each a different silhouette because each co-op player has their own mech. Government robots and walkers are clean white and slate-blue with cyan visors, hard-angled and symmetric. A single full-bleed illustration: no comic panel borders, no insets, no labels, no captions, no HUD, no words, letters, numbers, signs with writing or logos anywhere.

References sent with the prompt: `art/boards-hardlight/ink-level.jpg`, `art/boards-hardlight/ink-gameplay.jpg`. Kept in `art/prompts/ASSET-003-ink-r1.txt`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| sketch | 2026-11-02 | hand (SVG), art director | art/drafts/ASSET-003/sketch/ASSET-003-scale-section.svg | 0 | Scale section and plan in true metres, made while image models were unavailable. Review: art/reviews/ASSET-002-004-sketch.html |
| r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (Scenario, 2K, 16:9) | asset_LvDds6k8rhfgVyJP1NffHTh4, asset_rQb4cJSjn6K6D4ZqJ5vj3NQS | 40 | Retired: generated in Grime Micro before kr0 said Hardlight Raid uses the ink look. Kept in art/drafts/ASSET-003/_retired/grime-micro/ |
| ink-r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (Scenario, 2K, 16:9) | asset_66CorP11japFXfZCXzjFP7db, asset_QzpcmmLA3hCuzss7HLVUsmeS | 40 | 2 drafts in art/drafts/ASSET-003/ink-r1/. Review: art/reviews/ASSET-002-004-ink.html |
| ink-r2 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9), ink-r1-1 as reference | asset_LXTUEwtezT6qvSCjxAGpE5u6 | 20 | Near copy of ink-r1-1 with red government; scale not larger, panel border. Superseded by ink-r3 |
| ink-r3 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9), ink-level only | asset_z6Wm9Vkb6ExLUjAqzuYuBAv1 | 20 | Far wider: tiers across the frame, skyline to the horizon, armies and convoys on every deck. Trucks drawn about mech size, so the 10 m scale is off; cleaner line, less watercolour. art/drafts/ASSET-003/ink-r3/. Review: art/reviews/ASSET-002-010-round2.html |
| ink-r4 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9), edit of ink-r3 | asset_K8YLxJ2DEdxXC7MBbKStgnuK | 20 | kr0's final fixes: mechs now about twice a truck on the middle deck, crew shots pink and cyan, more wash. The top-deck trucks still read large. art/drafts/ASSET-003/ink-r4/. Review: art/reviews/hardlight-reference-r1.html |
| ink-r5 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_R8i5gGrxcSUdFPhEYQQ2trs9 | 24 | Exactly 4 crew from the sheets (Tim-o, Runner, Breaker, Support); bull police walkers, Bulwarks, drones, Enforcers. art/drafts/ASSET-003/ink-r5/. Review: art/reviews/hardlight-reference-r2.html |

Scale note: kr0 floated making the mech smaller as the alternative to a larger city. That is kr0's call; the next run keeps the 10 m mech as the scale unit and makes the space bigger.

Canon: kr0 marked keep on the Review Desk on 2026-11-06 (`feedback/human/2026-11-06-review-desk-marks.md`). `art/levels/megacity/canon/stacked-interchange-v1.jpg` from `art/drafts/ASSET-003/ink-r1/ASSET-003-ink-r1-1.jpg`; `art/levels/megacity/canon/stacked-interchange-v2.jpg` from `art/drafts/ASSET-003/ink-r1/ASSET-003-ink-r1-2.jpg`; `art/levels/megacity/canon/stacked-interchange-v3.jpg` from `art/drafts/ASSET-003/ink-r2/ASSET-003-ink-r2.jpg`; `art/levels/megacity/canon/stacked-interchange-v4.jpg` from `art/drafts/ASSET-003/ink-r3/ASSET-003-ink-r3.jpg`; `art/levels/megacity/canon/stacked-interchange-v5.jpg` from `art/drafts/ASSET-003/ink-r4/ASSET-003-ink-r4.jpg`; `art/levels/megacity/canon/stacked-interchange-v6.jpg` from `art/drafts/ASSET-003/ink-r5/ASSET-003-ink-r5.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | ink-r1 | none | this is cool. we want even larger scale. |
| 2026-11-02 | ink-r3 | fix | fix - the scale is better. make the final fixes |
| 2026-11-02 | ink-r4 | fix | fix - the scale is good. crew is at most 4. use units from the references. |
| 2026-11-06 | ink-r1 to ink-r5 | keep | keep these as concept art. |
