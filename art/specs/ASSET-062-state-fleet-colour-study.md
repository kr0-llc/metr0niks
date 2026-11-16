---
id: ASSET-062
name: "State fleet colour study, three variants"
category: enemy
status: retired
owner: art-director
lore_ids: [faction.government]
target: concept
size: 2400x1340
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 100
reference_images: [art/characters/police-walker/canon/turnaround-v2.jpg, art/characters/riot-drone/canon/turnaround-v3.jpg, art/characters/rooftop-sniper/canon/turnaround-v1.jpg, art/characters/bulwark/canon/turnaround-v1.jpg, art/characters/tick-drone/canon/turnaround-v1.jpg, art/characters/juggernaut/canon/concept-v1.jpg]
canon: []
tags: [ink, state, government, enemy, palette, colour, red, gunmetal, hazard, walker, drone, sniper, bulwark, tick, elite, study]
canon_tags: []
updated: 2026-11-16
---

# ASSET-062: State fleet colour study

## Why

kr0 2026-11-14: the government bots read "mostly red", too monotone. The tech-artist asked for a fleet colour study before shaders change (`feedback/synthetic/tech-artist/2026-11-14-state-skins-art-request.md`), relayed by the coordinator with a 300 CU cap inside kr0's 3,000 CU polish budget (body note: the cap is above the usual 100; budget field is this study's planned spend).

## Look

- Six units side by side on cream paper: walker, riot drone, sniper, Bulwark, tick drone, Elite walker; canon silhouettes.
- Ink look: thick wobbly contour, flat two-tone washes, no gloss.
- Shared fleet parts: gunmetal frame `3a3d4d`, hazard bands `ffc21a` on `15121c`, bone stencils `e8dcc4`, amber idle lamps `ff9a2a`, one red hunting lens `ff2a3c`.
- A, Issued: canon red-dominant, one crimson `b8283c` for all.
- B, Role-coded: canon ratios, role red per unit (walker `a63a34`, drone `d4303a`, sniper `8e1830`, Bulwark and tick `b8283c`, Elite `620a12`).
- C, Slate fleet: line units about 60% gunmetal, Bulwark and Elite red-dominant. A deliberate departure from canon.
- Elite: deeper plates and a thin gold edge `ffb02e`. No pink, magenta, cyan or teal.

## Prompt

`art/prompts/ASSET-062-state-fleet-colour.txt`

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 A | 2026-11-14 | Gemini 3.1 flash, 2K | asset_VKhwd9J1nSAmxxcsuxWkBjvB | 22 | `art/drafts/ASSET-062/r1/A-issued.jpg` |
| r1 B | 2026-11-14 | Gemini 3.1 flash, 2K | asset_zRAa7ciNf41KXpNogE8zRqYT | 22 | `art/drafts/ASSET-062/r1/B-role-coded.jpg` |
| r1 C | 2026-11-14 | Gemini 3.1 flash, 2K | asset_TD8pUbDaV7EYv474XTgW3uzz | 22 | `art/drafts/ASSET-062/r1/C-slate-fleet.jpg` |
| r2 A | 2026-11-14 | Gemini 3.1 flash, 2K | asset_BePpMW6VyRX7Rg4Xy8iBfyTe | 22 | `art/drafts/ASSET-062/r2/A-issued.jpg` (reroll 1 of 2) |
| r2 C | 2026-11-14 | Gemini 3.1 flash, 2K | asset_1xe9VWr1GuwSSbY4Brr2f69e | 22 | `art/drafts/ASSET-062/r2/C-slate-fleet.jpg` (reroll 2 of 2) |

| r3 W1 | 2026-11-15 | Gemini 3.1 flash, 2K | asset_6A7WDvtA6PbXEHEkiiS2w33E | 21 | `art/drafts/ASSET-062/r3/W1-white-trim.jpg` (kr0 fix mark: white for variety, Juggernaut added) |
| r3 W2 | 2026-11-15 | Gemini 3.1 flash, 2K | asset_finoz1Dzkkhk7KKpaMox3xUk | 21 | `art/drafts/ASSET-062/r3/W2-rank-white.jpg` (same, white marks role) |
| r3 W1b | 2026-11-15 | Gemini 3.1 flash, 2K | asset_KpLSXasAcinYKmUv9FVUncXJ | 21 | reroll of W1 for the Juggernaut's fist side; it drew two giant arms and lost most of the white, so it went straight to `_retired/r3/` |

Total 173 CU of the 300 CU cap.

## kr0's marks

2026-11-14 (submission sub-20261114234916-167, `feedback/human/2026-11-15-review-desk-marks.md`): fix, starred `r2/A-issued.jpg`: "Add a little variety too use a white in there too. It's too red all the time. Looks good though. Include the juggernaut in the art for review". Round r3 answers it: two sheets from A r2 with a bone-white livery and the Juggernaut.

2026-11-15 (submission sub-20261115232120-854, `feedback/human/2026-11-16-review-desk-marks.md`): drop, no note. All sheets moved to `art/drafts/ASSET-062/_retired/`; status retired.

## Critic

`feedback/synthetic/critic/2026-11-14-asset-062-fleet-colour.md`: r1 A and C drew a two-legged walker and Elite (moved to `art/drafts/ASSET-062/_retired/r1/`); B r1, A r2 and C r2 go to the desk. Notes for marking: no sheet shows the amber idle lenses; "e8dcc4" on A r2 and C r2 is a stencil placeholder, not text to copy; C r2 makes only the walker slate (the drone, sniper and tick stay red despite their labels); the A r2 sniper rifle is malformed.


r3 critic (same report, "r3 re-check"): W1 answers kr0's note better (white as trim, every unit keeps its canon colours); W2 recolours whole units (white Bulwark, gunmetal sniper, a crest on the Elite). On both, the Juggernaut's giant fist is on its left instead of its right and the shoulders don't match; still no amber idle lenses. B r1 and C r2 retired after kr0 starred A r2.
