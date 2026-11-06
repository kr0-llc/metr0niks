---
id: ASSET-028
name: "Black market under the El (point of interest)"
category: environment
status: canon
owner: art-director
lore_ids: [place.the-city]
target: concept
size: 2752x1536 (kept at 2400 px jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 80
reference_images: [art/boards-hardlight/ink-level.jpg]
canon: [art/levels/megacity/canon/black-market-street-v1.jpg, art/levels/megacity/canon/black-market-stall-v1.jpg]
updated: 2026-11-06
---

## Why

kr0, 2026-11-02: "let's create some concepts for points of interest in the map. a garage places where renegades meet up, cloud uplink towers, black market. create concept art for building signs, billboards, etc. we want nice trim for our game so it doesn't look so repetitive."

## Look

- Night market of containers and tarps under the El.
- Ink look (`art/style/hardlight-ink.md`): ink line, flat watercolour, cream paper, indigo night, sodium light, government red, crew pink and cyan only; 8 m mech for scale.
- The image model garbles text, so all lettering is drawn as abstract glyph blocks; real sign text is set in engine later (decals with a font). Review: https://claude.ai/artifact/HBwonjukeLYS1J2p7SDujn. Model-drawn labels on sheets are reference only and are cropped or ignored when cut into decals.

## Prompt

Ink-look prompt with `art/boards-hardlight/ink-level.jpg` as the reference; names are placeholders until kr0 answers the lore questions (see `design/proposals.md`).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_u8Z12Rypfjav1xq9GRdNbLkd | 20 | art/drafts/ASSET-028/r1/ASSET-028-black-market-r1.jpg. Container stalls under the rail viaduct, mech parts for sale, food steam, crew mech on guard; model-drawn caption cropped off. |
| r2a | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_m5JAErenZykF2QgE227c7oLg | 20 | art/drafts/ASSET-028/r2/ASSET-028a-market-street-r2.jpg. Street view in the crowd with canon Tim-o; Chinglish signs. Review: https://claude.ai/artifact/FQUUu4HqWQ7qq7MTTmS3yD |
| r2b | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_Wsr3o4AJ9XTK5XVahtjgNHXE | 20 | art/drafts/ASSET-028/r2/ASSET-028b-market-aerial-r2.jpg. Aerial view of the container maze under the El with canon Runner. Review: https://claude.ai/artifact/FQUUu4HqWQ7qq7MTTmS3yD |
| r2c | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_N9NjMj2c95hg9UJSMooDm5ic | 20 | art/drafts/ASSET-028/r2/ASSET-028c-parts-stall-r2.jpg. Inside a fixer's parts container, mech waiting outside. Review: https://claude.ai/artifact/FQUUu4HqWQ7qq7MTTmS3yD |

Canon: kr0 marked keep on the Review Desk on 2026-11-06 (`feedback/human/2026-11-06-review-desk-marks.md`). `art/levels/megacity/canon/black-market-street-v1.jpg` from `art/drafts/ASSET-028/r2/ASSET-028a-market-street-r2.jpg`; `art/levels/megacity/canon/black-market-stall-v1.jpg` from `art/drafts/ASSET-028/r2/ASSET-028c-parts-stall-r2.jpg`. The r1 and r2b drafts stay in `art/drafts/ASSET-028/`.

## kr0's marks

From `feedback/human/2026-11-02-poi-trim-concepts-r1.md`.

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | r1 | fix | use reference art for mechs always. give additional views of the black market. |
| 2026-11-06 | r2a, r2c | keep | keep as concept art |
