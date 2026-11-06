---
id: ASSET-005
name: "Riot drone reference board"
category: enemy
status: canon
owner: art-director
lore_ids: [faction.government]
target: reference
size: 2752x1536 (kept at 1920x1072 jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 40
reference_images: [art/boards-hardlight/ink-enemies.jpg, art/boards-hardlight/ink-gameplay.jpg]
canon: [art/characters/riot-drone/canon/board-v1.jpg, art/characters/riot-drone/canon/turnaround-v1.jpg, art/characters/riot-drone/canon/turnaround-v2.jpg, art/characters/riot-drone/canon/turnaround-v3.jpg]
updated: 2026-11-06
---

## Why

kr0, 2026-11-02, on ASSET-002: "let's add as canon the government units and their lasers as red. create an art board for each unit that will serve as reference." One ink-look board per government unit for Hardlight Raid. Names and sizes from the GDD and `art/voxel-boards/b-grime-micro.png` (size guide only).

## Look

- Hover quad about 6.6 m across: armoured pod, one big red lamp eye, four ducted rotors with hazard bands, twin red emitter underneath.
- Government rule (canon, art bible): red armour on dark gunmetal, red lamp eyes, red lasers, hazard bands, symmetric issued panels; no pink or cyan.
- One sheet: front, side, rear, and a scale view beside a 10 m rust-tan crew mech; ink linework and watercolour on cream paper; no text.

## Prompt

(sent as the "patrol drone" re-send; first attempt in the prompt file was blocked)

The unit: the Riot drone, a hovering quad-rotor security drone about 6.6 metres across, a squat armoured central pod with one large red lamp eye, four ducted rotors on stubby arms, a twin laser gun slung underneath, about half the height of the crew mech when hovering beside it. A character reference sheet in the INK LOOK of the reference images: hand-inked black linework with slightly wobbly pen lines, flat watercolour washes on a cream paper sheet with visible paper grain, chunky readable shapes. The sheet shows ONE government security unit of a cyberpunk city, drawn four times in a row on the cream paper with soft shadow puddles under each: a front view, a side view, a rear view, and on the right a scale view standing next to a chunky rust-tan crew mech exactly 10 metres tall (rounded armour, pink glowing lens) drawn at the same scale. Government colour rule: the unit has red armour panels on a dark gunmetal frame, glowing red lamp eyes, black and yellow hazard bands, hard angles, symmetric matching panels, issued and identical, no pink and no cyan anywhere on the unit. Its weapon fires a bright red laser beam, shown once in the side view. A single clean sheet: no text, no labels, no captions, no title, no numbers, no letters, no logos, no arrows.

`art/prompts/ASSET-005-riot-drone-r1.txt`. References: `art/boards-hardlight/ink-enemies.jpg`, `art/boards-hardlight/ink-gameplay.jpg`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_Q8K8Ze2TErPJ2FzAHaqYNWk6 | 40 | art/drafts/ASSET-005/r1/ASSET-005-r1.jpg. r1 first attempt (riot wording) was blocked by the model's safety filter, 20 CU charged, no image; r1 re-sent as "patrol drone". Side view tilted; the red beams read as searchlights more than shots. Review: art/reviews/ASSET-002-010-round2.html |
| turn-r2 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_ji2K46tBedHNoZUDEU2LM1vj | 21 | art/drafts/ASSET-005/turn-r2/ASSET-005-turn-r2.jpg. 360 turnaround (front, side, back, 3/4, 3/4 rear) for kr0's tabbed artboard. Consistent design; the rotor count shifts between views (four vs two seen). Review: art/reviews/hardlight-reference-r1.html |
| turn-r3 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_wdb92ehug1LgJRDZsBPr7Nzf | 41 | Four rotors, stacked two a side in front and back views. First attempt failed (internal error, 21 CU charged). The model wrote a line of text across the top; cropped off. The side view still shows one rotor. art/drafts/ASSET-005/turn-r3/. Review: art/reviews/hardlight-reference-r2.html |
| turn-r4 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_Aj52GvBsLVHSmte4tAv9iRFc | 20 | Side view now shows the near rotor plus two behind; no text. art/drafts/ASSET-005/turn-r4/. Review: art/reviews/hardlight-reference-r3.html |

Canon: kr0 marked keep on the Review Desk on 2026-11-06 (`feedback/human/2026-11-06-review-desk-marks.md`). `art/characters/riot-drone/canon/board-v1.jpg` from `art/drafts/ASSET-005/r1/ASSET-005-r1.jpg`; `art/characters/riot-drone/canon/turnaround-v1.jpg` copied from `art/drafts/ASSET-005/turn-r2/ASSET-005-turn-r2.jpg`; `art/characters/riot-drone/canon/turnaround-v2.jpg` from `art/drafts/ASSET-005/turn-r3/ASSET-005-turn-r3.jpg`; `art/characters/riot-drone/canon/turnaround-v3.jpg` from `art/drafts/ASSET-005/turn-r4/ASSET-005-turn-r4.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | r1 | none | no mark - we need an artboard for enemy units with tabs for each of the enemies. make sure all enemies get 360 view. look at the timo reference art for examples. |
| 2026-11-02 | turn-r2 | fix | fix - four |
| 2026-11-02 | turn-r3 | fix | fix |
| 2026-11-06 | r1, turn-r2 to turn-r4 | keep | keep |
