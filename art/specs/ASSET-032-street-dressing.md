---
id: ASSET-032
name: "Street dressing and crew tags (prop sheet)"
category: environment
status: canon
owner: art-director
lore_ids: [place.the-city]
target: reference
size: 2752x1536 (kept at 2400 px jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 20
reference_images: [art/boards-hardlight/ink-level.jpg]
canon: [art/levels/megacity/canon/street-dressing-v1.jpg]
updated: 2026-11-06
---

## Why

kr0, 2026-11-02: "let's create some concepts for points of interest in the map. a garage places where renegades meet up, cloud uplink towers, black market. create concept art for building signs, billboards, etc. we want nice trim for our game so it doesn't look so repetitive."

## Look

- Street-level props and graffiti decals.
- Ink look (`art/style/hardlight-ink.md`): ink line, flat watercolour, cream paper, indigo night, sodium light, government red, crew pink and cyan only; 8 m mech for scale.
- The image model garbles text, so all lettering is drawn as abstract glyph blocks; real sign text is set in engine later (decals with a font). Review: https://claude.ai/artifact/HBwonjukeLYS1J2p7SDujn. Model-drawn labels on sheets are reference only and are cropped or ignored when cut into decals.

## Prompt

Ink-look prompt with `art/boards-hardlight/ink-level.jpg` as the reference; names are placeholders until kr0 answers the lore questions (see `design/proposals.md`).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_LAVbNXkCLScDeBmMJUxd1J9x | 20 | art/drafts/ASSET-032/r1/ASSET-032-street-dressing-r1.jpg. Crew graffiti and fist-in-gear mural, red stencils and barricades, lamps, vending machines, trash, barrel fire, drone post, kiosk, bench, manhole; palette bar cropped. |

Canon: kr0 marked keep on the Review Desk on 2026-11-06 (`feedback/human/2026-11-06-review-desk-marks.md`). `art/levels/megacity/canon/street-dressing-v1.jpg` from `art/drafts/ASSET-032/r1/ASSET-032-street-dressing-r1.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-06 | r1 | keep | keep |
