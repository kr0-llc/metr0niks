---
id: ASSET-012
name: "Tim-o ink reference sheet"
category: mech
status: canon
owner: art-director
lore_ids: [faction.crew, frame.tim-o]
target: reference
size: 3168x1344 (kept at 2400x1018 jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 20
reference_images: [art/characters/tim-o/sheet.png, art/boards-hardlight/ink-players-b.jpg]
canon: [art/characters/tim-o/canon/turnaround-ink-v1.jpg]
updated: 2026-11-02
---

## Why

kr0, 2 November 2026: "lets go ahead and start reference art for everything (enemy units, player units, the level concept art, etc that our rag will use in our workflow so that we can make the art more consistent." and "make sure all enemies get 360 view. look at the timo reference art for examples." One 360 turnaround per unit, per `art/style/hardlight-ink.md`.

## Look

- Tim-o in the ink look: round salmon torso with sage panels, single eye, reactor pack with two tall cylinders, minigun left, pile-bunker spike right, pink tag.
- Crew rule: hand-made, asymmetric, rounded; pink and cyan are crew colours; never government red.
- Sheet standard: five views in a row (front, left side, back, 3/4 front, 3/4 rear), cream paper, ink line and watercolour wash, no text.

## Prompt

The unit description, then `art/prompts/_turnaround-template.txt`. References in order: Tim-o's `sheet.png` (layout, sent as a 2400 px jpg), `art/boards-hardlight/ink-players-b.jpg`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| turn-r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_apt6Z6xD37A4RwtEM6EmeiyV | 20 | art/drafts/ASSET-012/turn-r1/ASSET-012-turn-r1.jpg. On model with Tim-o canon. The pink tag literally reads "TAG" (model text). Review: art/reviews/hardlight-reference-r1.html |
| turn-r2 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_wih96PJGvcKoNkkhXLdGhhRK | 21 | Fix: the "TAG" text became a pink fist-in-gear mark, minigun left and spike right in every view. art/drafts/ASSET-012/turn-r2/. Review: art/reviews/hardlight-reference-r2.html |

Canon: kr0 marked keep on 2026-11-02 (`feedback/human/2026-11-02-megapolis-battlefields.md`, round 4). Canon file: `art/characters/tim-o/canon/turnaround-ink-v1.jpg`, from `art/drafts/ASSET-012/turn-r2/ASSET-012-turn-r2.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | turn-r1 | fix | fix |
| 2026-11-02 | turn-r2 | keep | keep |
