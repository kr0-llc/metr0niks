---
id: ASSET-004
name: "Megapolis battlefield: the plaza siege (Hardlight Raid, ink)"
category: environment
status: canon
owner: art-director
lore_ids: [place.the-city, faction.crew, faction.government, enemy.warden, enemy.tick-drone]
target: concept
size: 2752x1536 (kept at 1920x1072 jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 80
reference_images: [art/boards-hardlight/ink-level.jpg, art/boards-hardlight/ink-gameplay.jpg]
canon: [art/levels/megacity/canon/plaza-siege-v1.jpg, art/levels/megacity/canon/plaza-siege-v2.jpg, art/levels/megacity/canon/plaza-siege-v3.jpg]
updated: 2026-11-06
---

## Why

kr0, 2026-11-02: "we want the battles to be more epic. we want the feeling of a megapolis with ample space for large battles. create 3 different concept art for this." One of three megapolis battlefield directions (ASSET-002, 003, 004), each a different kind of space at the 10 m mech scale. Today's Raid Lab district is 192 x 192 m with 12 m streets.

## Look

- Ink look (Hardlight Raid, kr0 2026-11-02; `art/boards-hardlight/prompts.json` looks.ink): hand-inked black linework, flat watercolour washes on cream paper, chunky friendly mechs, muted indigo and slate night washes, hot pink #ff4f9a and cyan spot colour for neon, holograms and the crew. Not Grime Micro: that is the voxel prototype's look.
- A government plaza about 300 m across, ringed by monumental towers and glass domes, a giant cyan hologram projector at its centre.
- A boss-size four-legged walker (about three times mech height) stomps across it; snipers on the rooftops; a glass skybridge cracking and collapsing onto the square.
- Five crew mechs spread out: cover behind a fallen statue plinth, jump-jets, a pile-bunker charge at the boss, miniguns; bomb drones scuttle across the paving.
- Lamps, benches and vans for scale.

## Prompt

Concept art for a co-op mech game, wide cinematic landscape composition, elevated wide view. A huge government plaza under siege in a vast cyberpunk megapolis at night: an open square about 300 metres across ringed by monumental government towers and glass domes, with a giant cyan hologram projector at its centre. A boss-size four-legged government walker, about three times the height of the mechs, stomps across the plaza with cannons blazing. Government snipers crouch on the surrounding rooftops with long rifles and glinting scopes. A long glass skybridge between two towers is cracking and collapsing in the middle, glass and debris raining down onto the plaza. Five chunky crew mechs about 10 metres tall, each a different design, spread out across the open square: one dashing for cover behind a fallen statue plinth, one leaping on cyan jump-jets, one charging the boss with a pile-bunker arm, two firing miniguns. Swarms of small round bomb drones scuttle across the paving. Lamps, benches and parked vans tiny beside the mechs to show scale. Explosions, smoke, sparks, rain. Style: INK LOOK exactly like the two reference images: hand-inked black linework with slightly wobbly pen lines, flat watercolour washes on cream paper with visible paper grain, chunky friendly rounded mech shapes. Cyberpunk night: muted indigo and slate grey washes, with hot pink #ff4f9a and cyan spot colour only for neon, holograms and the crew. Crew mechs look like the chunky rust-tan and slate crew mechs in the second reference (rounded armour, pink glowing lenses and vents, cyan jump-jet flames), each a different silhouette because each co-op player has their own mech. Government robots and walkers are clean white and slate-blue with cyan visors, hard-angled and symmetric. A single full-bleed illustration: no comic panel borders, no insets, no labels, no captions, no HUD, no words, letters, numbers, signs with writing or logos anywhere.

References sent with the prompt: `art/boards-hardlight/ink-level.jpg`, `art/boards-hardlight/ink-gameplay.jpg`. Kept in `art/prompts/ASSET-004-ink-r1.txt`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| sketch | 2026-11-02 | hand (SVG), art director | art/drafts/ASSET-004/sketch/ASSET-004-scale-section.svg | 0 | Scale section and plan in true metres, made while image models were unavailable. Review: art/reviews/ASSET-002-004-sketch.html |
| r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (Scenario, 2K, 16:9) | asset_qMmmSZG4K8xtBYqiZXDRu8a1, asset_sKzK1231pFhenBjqgt221Sfx | 40 | Retired: generated in Grime Micro before kr0 said Hardlight Raid uses the ink look. Kept in art/drafts/ASSET-004/_retired/grime-micro/ |
| ink-r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (Scenario, 2K, 16:9) | asset_AHxh1GdTJqwkKY57q4LhrQQm, asset_avTSRqgNmo6niNhfP6T5uNLS | 40 | 2 drafts in art/drafts/ASSET-004/ink-r1/. Review: art/reviews/ASSET-002-004-ink.html |
| ink-r2 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9), ink-r1-1 as reference | asset_k9vD1CqoyXE3dgNUsA6Lf5db | 20 | Larger plaza and armies, but copied the white boss from ink-r1 and the square is not much bigger. Superseded by ink-r3 |
| ink-r3 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9), ink-level only | asset_JCPTgy3UK9CPUhUFUtVNHDBc | 20 | Red boss over three times mech height, about 20 crew against a red army, snipers on the towers, skybridge breaking. Crew shots are drawn red too. art/drafts/ASSET-004/ink-r3/. Review: art/reviews/ASSET-002-010-round2.html |
| ink-r4 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9), edit of ink-r3 | asset_wnSeNdnFXGf4mUr5Mm9CiyNy | 20 | kr0's fix: crew shots now pink and cyan, government red only; wider square, haze and rain, taller towers. art/drafts/ASSET-004/ink-r4/. Review: art/reviews/hardlight-reference-r1.html |
| ink-r5 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_HcNKxAqTiP9C71WBi4556JG9 | 44 | Units from the sheets: Tim-o, Breaker, canine Runner, crab Warden, Tick drones. First attempt failed (token limit, 24 CU). The model still added small background crew figures, so more than 4 crew read. art/drafts/ASSET-004/ink-r5/. Review: art/reviews/hardlight-reference-r2.html |
| ink-r6 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_Mfkq4LT1AQGMF9tKhLyF49E8 | 22 | Exactly 4 crew from the sheets (Runner, Tim-o, Breaker, Support), no background crew; crab Warden, red spider turrets. art/drafts/ASSET-004/ink-r6/. Review: art/reviews/hardlight-reference-r3.html |

Scale note: kr0 floated making the mech smaller as the alternative to a larger city. That is kr0's call; the next run keeps the 10 m mech as the scale unit and makes the space bigger.

Canon: kr0 marked keep on the Review Desk on 2026-11-06 (`feedback/human/2026-11-06-review-desk-marks.md`). `art/levels/megacity/canon/plaza-siege-v1.jpg` from `art/drafts/ASSET-004/ink-r1/ASSET-004-ink-r1-1.jpg`; `art/levels/megacity/canon/plaza-siege-v2.jpg` from `art/drafts/ASSET-004/ink-r2/ASSET-004-ink-r2.jpg`; `art/levels/megacity/canon/plaza-siege-v3.jpg` from `art/drafts/ASSET-004/ink-r5/ASSET-004-ink-r5.jpg`. Unstarred drafts (ink-r3, ink-r4, ink-r6) stay in `art/drafts/ASSET-004/`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | ink-r1 | none | we want even larger scale. or we'll just have to make the mech smaller. |
| 2026-11-02 | ink-r3 | fix | fix |
| 2026-11-02 | ink-r4 | fix | fix - the crew is at most 4. the scale is good now. make sure the units come from the reference |
| 2026-11-02 | ink-r5 | fix | fix |
| 2026-11-06 | ink-r1, ink-r2, ink-r5 | keep | keep |
