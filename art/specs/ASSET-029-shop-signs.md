---
id: ASSET-029
name: "Shop signs and awnings (trim sheet)"
category: environment
status: canon
owner: art-director
lore_ids: [place.the-city]
target: reference
size: 2752x1536 (kept at 2400 px jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 40
reference_images: [art/boards-hardlight/ink-level.jpg]
canon: [art/levels/megacity/canon/shop-signs-v1.jpg, art/levels/megacity/canon/underbelly-signs-v1.jpg]
updated: 2026-11-06
---

## Why

kr0, 2026-11-02: "let's create some concepts for points of interest in the map. a garage places where renegades meet up, cloud uplink towers, black market. create concept art for building signs, billboards, etc. we want nice trim for our game so it doesn't look so repetitive."

## Look

- Decal sheet for slum and Undercity storefronts.
- Ink look (`art/style/hardlight-ink.md`): ink line, flat watercolour, cream paper, indigo night, sodium light, government red, crew pink and cyan only; 8 m mech for scale.
- The image model garbles text, so all lettering is drawn as abstract glyph blocks; real sign text is set in engine later (decals with a font). Review: https://claude.ai/artifact/HBwonjukeLYS1J2p7SDujn. Model-drawn labels on sheets are reference only and are cropped or ignored when cut into decals.

## Prompt

Ink-look prompt with `art/boards-hardlight/ink-level.jpg` as the reference; names are placeholders until kr0 answers the lore questions (see `design/proposals.md`).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_ta4DrrJxnEaxcddvckRydW3P | 20 | art/drafts/ASSET-029/r1/ASSET-029-shop-signs-r1.jpg. Ten neon shop signs with pictograms, blade signs, cloth and corrugated awnings; model labels on the sheet, palette bar cropped. |
| r2 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_RHirXizHKdN7wsG5MWnfxoe7 | 20 | art/drafts/ASSET-029/r2/ASSET-029-underbelly-signs-r2.jpg. Twelve Chinglish underbelly signs (cyber cafe, VR escape room, adult VR parlour, hugging lounge, hostess club, karaoke, capsule hotel, mahjong, noodle, cyber clinic, pawn) and a kr0 sign. Review: https://claude.ai/artifact/FQUUu4HqWQ7qq7MTTmS3yD |

Canon: kr0 marked keep on the Review Desk on 2026-11-06 (`feedback/human/2026-11-06-review-desk-marks.md`). `art/levels/megacity/canon/shop-signs-v1.jpg` from `art/drafts/ASSET-029/r1/ASSET-029-shop-signs-r1.jpg`; `art/levels/megacity/canon/underbelly-signs-v1.jpg` from `art/drafts/ASSET-029/r2/ASSET-029-underbelly-signs-r2.jpg`.

## kr0's marks

From `feedback/human/2026-11-02-poi-trim-concepts-r1.md`.

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | r1 | fix | these are good. add a kr0 sign as an easter egg. lets add even more to this. include shady underbelly shops like vr sex shops, cybercafes, vr escape rooms, hugging lounge, hostess clubs, etc. |
| 2026-11-06 | r1, r2 | keep | keep |
