---
id: ASSET-014
name: "Runner reference sheet"
category: mech
status: canon
owner: art-director
lore_ids: [faction.crew, frame.runner]
target: reference
size: 3168x1344 (kept at 2400x1018 jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 20
reference_images: [art/characters/tim-o/sheet.png, art/boards-hardlight/ink-players-b.jpg]
canon: [art/characters/runner/canon/standing-v1.jpg, art/characters/runner/canon/transforming-v1.jpg, art/characters/runner/canon/sprint-v1.jpg]
updated: 2026-11-02
---

## Why

kr0, 2 November 2026: "lets go ahead and start reference art for everything (enemy units, player units, the level concept art, etc that our rag will use in our workflow so that we can make the art more consistent." and "make sure all enemies get 360 view. look at the timo reference art for examples." One 360 turnaround per unit, per `art/style/hardlight-ink.md`.

## Look

- Fast lean frame: pale grey and cyan armour with pink accents, cyan lens, long legs, big back jets venting pink and cyan, rotary spike launcher and claw.
- Crew rule: hand-made, asymmetric, rounded; pink and cyan are crew colours; never government red.
- Sheet standard: five views in a row (front, left side, back, 3/4 front, 3/4 rear), cream paper, ink line and watercolour wash, no text.

## Prompt

The unit description, then `art/prompts/_turnaround-template.txt`. References in order: Tim-o's `sheet.png` (layout, sent as a 2400 px jpg), `art/boards-hardlight/ink-players-b.jpg`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| turn-r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_8UoMwn54S7PFdCksQ4tH9JeW | 20 | art/drafts/ASSET-014/turn-r1/ASSET-014-turn-r1.jpg. Reads fast and light; jets shown firing in every view. Review: art/reviews/hardlight-reference-r1.html |
| turn-r2 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_DqnxfujYvRnVPYpDwDoGtMoX | 20 | Canine redesign: snout head, ear fins, dog legs, booster tail, shoulder jets. art/drafts/ASSET-014/turn-r2/. Review: art/reviews/hardlight-reference-r2.html |
| transform-r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_58pgP3CMX8iCiLbj193RtKkY | 20 | Transform sheet: upright, dropping to all fours, sprinting on boosters. art/drafts/ASSET-014/transform-r1/. Review: art/reviews/hardlight-reference-r2.html |
| sprint-r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_NBYufM66QGWotgY6maR4ZKwN | 21 | 360 of the four-legged sprint mode, matching the upright sheet. art/drafts/ASSET-014/sprint-r1/. Review: art/reviews/hardlight-reference-r3.html |

Canon (round 5, 2026-11-02): `art/characters/runner/canon/standing-v1.jpg`, `art/characters/runner/canon/transforming-v1.jpg`, `art/characters/runner/canon/sprint-v1.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | turn-r1 | fix | fix - the runner looks a lot like the sniper. maybe the runner has a more canine form, maybe can transform to sprint fast as a canine mech with boosters. |
| 2026-11-02 | turn-r2 | fix | fix - this is a cool concept. |
| 2026-11-02 | turn-r2, transform-r1, sprint-r1 | keep | no mark - we need art for both the person standing Turn-R2 was fine, another in transformed form, another in transforming. all 3 art boards are part of the reference here. |
