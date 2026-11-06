---
id: ASSET-002
name: "Megapolis battlefield: the avenue canyon (Hardlight Raid, ink)"
category: environment
status: canon
owner: art-director
lore_ids: [place.the-city, faction.crew, faction.government, enemy.enforcer]
target: concept
size: 2752x1536 (kept at 1920x1072 jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 80
reference_images: [art/boards-hardlight/ink-level.jpg, art/boards-hardlight/ink-gameplay.jpg]
canon: [art/levels/megacity/canon/avenue-canyon-v1.jpg, art/levels/megacity/canon/avenue-canyon-v2.jpg, art/levels/megacity/canon/avenue-canyon-v3.jpg, art/levels/megacity/canon/avenue-canyon-v4.jpg]
updated: 2026-11-06
---

## Why

kr0, 2026-11-02: "we want the battles to be more epic. we want the feeling of a megapolis with ample space for large battles. create 3 different concept art for this." One of three megapolis battlefield directions (ASSET-002, 003, 004), each a different kind of space at the 10 m mech scale. Today's Raid Lab district is 192 x 192 m with 12 m streets.

## Look

- Ink look (Hardlight Raid, kr0 2026-11-02; `art/boards-hardlight/prompts.json` looks.ink): hand-inked black linework, flat watercolour washes on cream paper, chunky friendly mechs, muted indigo and slate night washes, hot pink #ff4f9a and cyan spot colour for neon, holograms and the crew. Not Grime Micro: that is the voxel prototype's look.
- A colossal avenue about 120 m wide running to the horizon between tower walls 200 to 400 m tall, with sky bridges, elevated trams and neon far above: the longest open sightline in the city.
- Four crew mechs (~10 m, each a different silhouette: every co-op player has their own mech) advance in a loose line: minigun, pile-bunker, jump-jets.
- A government battle line ahead: a dozen white walkers behind barricades, riot drones, one heavy walker in the centre.
- Big sparse cover: overturned trams and barriers. Cars and 6 m lamps for scale.

## Prompt

Concept art for a co-op mech game, wide cinematic landscape composition, high three-quarter view down a colossal avenue. A wide avenue canyon in a vast cyberpunk megapolis at night: the avenue is about 120 metres wide and runs straight to the horizon between sheer walls of towers 200 to 400 metres tall, with sky bridges, elevated tram lines and neon strips far above. The scale is enormous and the avenue floor is wide open, room for a large battle. In the foreground four chunky crew mechs about 10 metres tall, each a different design, advance in a loose line, firing a minigun, swinging a pile-bunker arm, one rising on jump-jets. Ahead across the open asphalt a long government battle line: a dozen identical white walkers behind barricades, riot drones hovering, one heavy walker in the centre. Overturned trams and concrete barriers as big cover, cars and 6 metre street lamps tiny next to the mechs, explosions and tracer lines, smoke, rain. Style: INK LOOK exactly like the two reference images: hand-inked black linework with slightly wobbly pen lines, flat watercolour washes on cream paper with visible paper grain, chunky friendly rounded mech shapes. Cyberpunk night: muted indigo and slate grey washes, with hot pink #ff4f9a and cyan spot colour only for neon, holograms and the crew. Crew mechs look like the chunky rust-tan and slate crew mechs in the second reference (rounded armour, pink glowing lenses and vents, cyan jump-jet flames), each a different silhouette because each co-op player has their own mech. Government robots and walkers are clean white and slate-blue with cyan visors, hard-angled and symmetric. A single full-bleed illustration: no comic panel borders, no insets, no labels, no captions, no HUD, no words, letters, numbers, signs with writing or logos anywhere.

References sent with the prompt: `art/boards-hardlight/ink-level.jpg`, `art/boards-hardlight/ink-gameplay.jpg`. Kept in `art/prompts/ASSET-002-ink-r1.txt`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-02 | Gemini gemini-2.5-flash-image (npm run art:gemini) | none | 0 | Failed: Gemini 400 API key not valid, 0 images. Prompt kept in art/prompts/ASSET-002-r1.txt; next run r2 (art/prompts/ASSET-002-r2.txt) |
| sketch | 2026-11-02 | hand (SVG), art director | art/drafts/ASSET-002/sketch/ASSET-002-scale-section.svg | 0 | Scale section and plan in true metres, made while image models were unavailable. Review: art/reviews/ASSET-002-004-sketch.html |
| r2 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (Scenario, 2K, 16:9) | asset_Z8svVY9ssjyXSKdG371YeMJW, asset_i7RyDbMLnhoDiMBAkTdXQbxz | 40 | Retired: generated in Grime Micro before kr0 said Hardlight Raid uses the ink look. Kept in art/drafts/ASSET-002/_retired/grime-micro/ |
| ink-r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (Scenario, 2K, 16:9) | asset_6QCS3CrUP95zeLX2XzkMb29Q, asset_9rBZLSNShA29GAUDhqBUM7TD | 40 | 2 drafts in art/drafts/ASSET-002/ink-r1/. Review: art/reviews/ASSET-002-004-ink.html |
| ink-r2 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 16:9), edit of ink-r1-1 | asset_q7hixMZwYXSrWLT8wf5FZjvT | 20 | Fix for kr0's mark: government units red with red lasers, ring hologram instead of the world map, no border. art/drafts/ASSET-002/ink-r2/. Review: art/reviews/ASSET-002-010-round2.html |
| ink-r3 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_C883kh3BUeoZdzruT3BZAzQX | 24 | Units from the sheets: Bulwarks, four-rotor drones, Enforcers; 4 crew. The crew drifted off-model (Breaker is rust, not pink). art/drafts/ASSET-002/ink-r3/. Review: art/reviews/hardlight-reference-r2.html |

Canon: kr0 marked keep on the Review Desk on 2026-11-06 (`feedback/human/2026-11-06-review-desk-marks.md`). `art/levels/megacity/canon/avenue-canyon-v1.jpg` from `art/drafts/ASSET-002/ink-r1/ASSET-002-ink-r1-1.jpg`; `art/levels/megacity/canon/avenue-canyon-v2.jpg` from `art/drafts/ASSET-002/ink-r1/ASSET-002-ink-r1-2.jpg`; `art/levels/megacity/canon/avenue-canyon-v3.jpg` from `art/drafts/ASSET-002/ink-r2/ASSET-002-ink-r2.jpg`; `art/levels/megacity/canon/avenue-canyon-v4.jpg` from `art/drafts/ASSET-002/ink-r3/ASSET-002-ink-r3.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | ink-r1 | fix | let's add as canon the government units and their lasers as red. create an art board for each unit that will serve as reference. |
| 2026-11-02 | ink-r2 | keep | keep - keep as concept art. |
| 2026-11-02 | ink-r2 | fix | fix - the enemies and crew should come from reference art. |
| 2026-11-06 | ink-r1, ink-r2, ink-r3 | keep | keep as concept art |
