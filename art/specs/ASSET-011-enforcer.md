---
id: ASSET-011
name: "Enforcer reference sheet"
category: enemy
status: canon
owner: art-director
lore_ids: [faction.government, enemy.enforcer]
target: reference
size: 3168x1344 (kept at 2400x1018 jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 20
reference_images: [art/characters/tim-o/sheet.png, art/boards-hardlight/ink-enemies.jpg]
canon: [art/characters/enforcer/canon/turnaround-v1.jpg]
updated: 2026-11-02
---

## Why

kr0, 2 November 2026: "lets go ahead and start reference art for everything (enemy units, player units, the level concept art, etc that our rag will use in our workflow so that we can make the art more consistent." and "make sure all enemies get 360 view. look at the timo reference art for examples." One 360 turnaround per unit, per `art/style/hardlight-ink.md`.

## Look

- Sleek red humanoid security mech about 10 m: helmet with one red visor slit, angular red plates on gunmetal, hazard bands, long laser rifle, slim thruster pack.
- Government rule (canon): red armour on dark gunmetal, red eyes, red lasers, hazard bands; no pink or cyan.
- Sheet standard: five views in a row (front, left side, back, 3/4 front, 3/4 rear), cream paper, ink line and watercolour wash, no text.

## Prompt

The unit description, then `art/prompts/_turnaround-template.txt`. References in order: Tim-o's `sheet.png` (layout, sent as a 2400 px jpg), `art/boards-hardlight/ink-enemies.jpg`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| turn-r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_pgU1CyYoqKBcQuZW84kjWy3Y | 20 | art/drafts/ASSET-011/turn-r1/ASSET-011-turn-r1.jpg. Clean and consistent; reads close to an armoured soldier rather than a mech. Review: art/reviews/hardlight-reference-r1.html |

Canon: kr0 marked keep on 2026-11-02 (`feedback/human/2026-11-02-megapolis-battlefields.md`, round 4). Canon file: `art/characters/enforcer/canon/turnaround-v1.jpg`, from `art/drafts/ASSET-011/turn-r1/ASSET-011-turn-r1.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | turn-r1 | keep | keep |
| 2026-11-02 | (canon) | keep | keep (round 5, again) |
