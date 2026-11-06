---
id: ASSET-030
name: "Billboards and propaganda (trim sheet)"
category: environment
status: canon
owner: art-director
lore_ids: [place.the-city]
target: reference
size: 2752x1536 (kept at 2400 px jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 60
reference_images: [art/boards-hardlight/ink-level.jpg]
canon: [art/levels/megacity/canon/billboards-v1.jpg, art/levels/megacity/canon/state-propaganda-v1.jpg, art/levels/megacity/canon/megacorp-ads-v1.jpg]
updated: 2026-11-06
---

## Why

kr0, 2026-11-02: "let's create some concepts for points of interest in the map. a garage places where renegades meet up, cloud uplink towers, black market. create concept art for building signs, billboards, etc. we want nice trim for our game so it doesn't look so repetitive."

## Look

- Decal sheet: government propaganda in red and fictional megacorp ads.
- Ink look (`art/style/hardlight-ink.md`): ink line, flat watercolour, cream paper, indigo night, sodium light, government red, crew pink and cyan only; 8 m mech for scale.
- The image model garbles text, so all lettering is drawn as abstract glyph blocks; real sign text is set in engine later (decals with a font). Review: https://claude.ai/artifact/HBwonjukeLYS1J2p7SDujn. Model-drawn labels on sheets are reference only and are cropped or ignored when cut into decals.

## Prompt

Ink-look prompt with `art/boards-hardlight/ink-level.jpg` as the reference; names are placeholders until kr0 answers the lore questions (see `design/proposals.md`).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_GUqbMe6mk9UJ61yhoA9FWtD3 | 20 | art/drafts/ASSET-030/r1/ASSET-030-billboards-r1.jpg. Government red propaganda (eye, walker, fist) and megacorp ads (implant arm, drink can, corporate face), rooftop frames, a torn tagged board; some model-drawn words, palette bar cropped. |
| r2a | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_RkLYNuVprqMGjqYboxRcNCBY | 20 | art/drafts/ASSET-030/r2/ASSET-030a-state-propaganda-r2.jpg. State propaganda, red constructivist: Unity is mandatory, The State feeds all, Cooperation is security, Labor is glory; walker poster dropped. Review: https://claude.ai/artifact/FQUUu4HqWQ7qq7MTTmS3yD |
| r2b | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_C5qk35kXPHjHNqUFqNsPHnm7 | 20 | art/drafts/ASSET-030/r2/ASSET-030b-megacorp-ads-r2.jpg. Megacorp ads: Nutrient+, insurance, health plan, pills, helper bot, arm upgrade, home camera, pirate-broadcast glitch. Review: https://claude.ai/artifact/FQUUu4HqWQ7qq7MTTmS3yD |

Canon: kr0 marked keep on the Review Desk on 2026-11-06 (`feedback/human/2026-11-06-review-desk-marks.md`). `art/levels/megacity/canon/billboards-v1.jpg` from `art/drafts/ASSET-030/r1/ASSET-030-billboards-r1.jpg`; `art/levels/megacity/canon/state-propaganda-v1.jpg` from `art/drafts/ASSET-030/r2/ASSET-030a-state-propaganda-r2.jpg`; `art/levels/megacity/canon/megacorp-ads-v1.jpg` from `art/drafts/ASSET-030/r2/ASSET-030b-megacorp-ads-r2.jpg`.

## kr0's marks

From `feedback/human/2026-11-02-poi-trim-concepts-r1.md`.

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | r1 | fix | one of the posters looks too much like starwars. the propoganda is pseudo communist. cooperation is mandatory. dystopian hiding behind a smile and illusion of diversity and inclusion. add a seperate section for megacorp advertisements. |
| 2026-11-06 | r1, r2a, r2b | keep | keep |
