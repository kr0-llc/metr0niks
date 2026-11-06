---
id: ASSET-013
name: "Breaker reference sheet"
category: mech
status: canon
owner: art-director
lore_ids: [faction.crew, frame.breaker]
target: reference
size: 3168x1344 (kept at 2400x1018 jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 20
reference_images: [art/characters/tim-o/sheet.png, art/boards-hardlight/ink-players-b.jpg]
canon: [art/characters/breaker/canon/turnaround-v1.jpg]
updated: 2026-11-06
---

## Why

kr0, 2 November 2026: "lets go ahead and start reference art for everything (enemy units, player units, the level concept art, etc that our rag will use in our workflow so that we can make the art more consistent." and "make sure all enemies get 360 view. look at the timo reference art for examples." One 360 turnaround per unit, per `art/style/hardlight-ink.md`.

## Look

- Heavy brawler: hunched pink and slate salvaged plates covered in crew graffiti, one pink lens, rotary minigun and pile-bunker lance.
- Crew rule: hand-made, asymmetric, rounded; pink and cyan are crew colours; never government red.
- Sheet standard: five views in a row (front, left side, back, 3/4 front, 3/4 rear), cream paper, ink line and watercolour wash, no text.

## Prompt

The unit description, then `art/prompts/_turnaround-template.txt`. References in order: Tim-o's `sheet.png` (layout, sent as a 2400 px jpg), `art/boards-hardlight/ink-players-b.jpg`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| turn-r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_YruKhNuDZQUDFEqPrcFBUDQQ | 20 | art/drafts/ASSET-013/turn-r1/ASSET-013-turn-r1.jpg. Strong silhouette; graffiti carries made-up letters. Review: art/reviews/hardlight-reference-r1.html |

Canon: kr0 marked keep on the Review Desk on 2026-11-06 (`feedback/human/2026-11-06-review-desk-marks.md`). `art/characters/breaker/canon/turnaround-v1.jpg` copied from `art/drafts/ASSET-013/turn-r1/ASSET-013-turn-r1.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-06 | turn-r1 | keep | keep as concept art |
