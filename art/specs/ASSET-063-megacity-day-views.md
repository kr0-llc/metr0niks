---
id: ASSET-063
name: "Megacity day views and the dusk key"
category: environment
status: canon
owner: art-director
lore_ids: [place.the-city]
target: concept
size: 2400x1340
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 100
reference_images: [art/levels/megacity/canon/avenue-canyon-v4.jpg, art/levels/megacity/canon/black-market-street-v1.jpg, art/characters/police-walker/canon/turnaround-v2.jpg, art/characters/riot-drone/canon/turnaround-v3.jpg, art/characters/juggernaut/canon/concept-v1.jpg]
canon: [art/levels/megacity/canon/avenue-dusk-boss-v1.jpg]
tags: [ink, megacity, day, dusk, sky, clouds, sun, lighting, avenue, street, hardlight, blend]
canon_tags:
  - "art/levels/megacity/canon/avenue-dusk-boss-v1.jpg | dusk sky avenue juggernaut boss landing blend neon walker"
updated: 2026-11-15
---

# ASSET-063: Megacity day views and the dusk key

## Why

kr0 2026-11-14: the game starts in daytime and turns to night when the boss comes. No canon image shows a bright day (`feedback/synthetic/tech-artist/2026-11-14-lights-review.md`, open questions). Requested by "Polish Hardlight visuals and ship to itch", relayed by the coordinator, cap 150 CU inside kr0's 3,000 CU polish budget.

## Look

- Day is the same comic on paper: cream key, violet shadow band, neon signs dim and unlit, lamps dark (lights review, section 3a).
- Soft blue sky wash, flat cream cumulus clouds outlined in pen with blue undersides, a pale cream sun at 40 to 45 degrees.
- Dry streets, no rain.
- The State's red units stay readable against the cream city; the crew's pink and cyan show as accents, not glow; 8 m mechs for scale.
- Dusk key (the blend midpoint as the boss lands): salmon horizon to indigo top, clouds turn indigo, neon half lit.

## Prompt

`art/prompts/ASSET-063-megacity-day.txt`

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 avenue day | 2026-11-14 | Gemini 3.1 flash, 2K | asset_rnPp28733rFQdCVqfZWTQrC1 | 21 | `art/drafts/ASSET-063/r1/avenue-day.jpg` |
| r1 street day | 2026-11-14 | Gemini 3.1 flash, 2K | asset_DjFi2VNJF6QJyVyFDUxMrNUL | 21 | `art/drafts/ASSET-063/r1/street-day.jpg` |
| r1 avenue dusk | 2026-11-14 | Gemini 3.1 flash, 2K | asset_tXjjZmmCdS6wEDfXXWTc1obg | 20 | `art/drafts/ASSET-063/r1/avenue-dusk-boss.jpg` |
| r2 avenue dusk | 2026-11-14 | Gemini 3.1 flash, 2K | asset_RDoNJptfRwSciU8TK3ELvaxR | 21 | `art/drafts/ASSET-063/r2/avenue-dusk-boss.jpg` (critic fixes: Juggernaut turnaround ref, four-legged walkers, half-lit neon) |
| r2 street day | 2026-11-14 | Gemini 3.1 flash, 2K | asset_R7oVidQ8ktyCuodAFMJ8c5Mw | 21 | `art/drafts/ASSET-063/r2/street-day.jpg` (blank signs, canon black-market mech, walker at scale) |

Total 104 CU of the 150 CU cap.

## kr0's marks

2026-11-14 (submission sub-20261115002520-885, `feedback/human/2026-11-15-review-desk-marks.md`): keep, no note, starred `r2/avenue-dusk-boss.jpg`. Moved to canon as `art/levels/megacity/canon/avenue-dusk-boss-v1.jpg`. The avenue day and street day drafts stay in `art/drafts/ASSET-063/` as unstarred references. No answer yet on the barricade colour.

## Critic

`feedback/synthetic/critic/2026-11-14-asset-063-day-views.md`. On the desk: avenue day r1, street day r2, avenue dusk r2. The r1 street and dusk views are retired (`art/drafts/ASSET-063/_retired/r1/`; the r1 street has the best cloud shapes). Notes for marking: the avenue day turns the barricades red (canon has grey concrete) and the crew jet plume still glows; the dusk Juggernaut's left arm is smaller but still a fist, and its neon reads nearer 65% than the halfway point; the street mech reads about 20 m, as in its canon scene. Take the sun direction from the lights review, not from these images.
