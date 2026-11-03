---
id: ASSET-026
name: "Renegade crew garage (point of interest)"
category: environment
status: canon
owner: art-director
lore_ids: [place.the-city]
target: concept
size: 2752x1536 (kept at 2400 px jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 60
reference_images: [art/boards-hardlight/ink-level.jpg]
canon: [art/levels/megacity/canon/crew-garage-v1.jpg]
updated: 2026-11-02
---

## Why

kr0, 2026-11-02: "let's create some concepts for points of interest in the map. a garage places where renegades meet up, cloud uplink towers, black market. create concept art for building signs, billboards, etc. we want nice trim for our game so it doesn't look so repetitive."

## Look

- Where the crew meets: converted freight warehouse under a viaduct, exterior and interior.
- Ink look (`art/style/hardlight-ink.md`): ink line, flat watercolour, cream paper, indigo night, sodium light, government red, crew pink and cyan only; 8 m mech for scale.
- The image model garbles text, so all lettering is drawn as abstract glyph blocks; real sign text is set in engine later (decals with a font). Review: https://claude.ai/artifact/HBwonjukeLYS1J2p7SDujn. Model-drawn labels on sheets are reference only and are cropped or ignored when cut into decals.

## Prompt

Ink-look prompt with `art/boards-hardlight/ink-level.jpg` as the reference; names are placeholders until kr0 answers the lore questions (see `design/proposals.md`).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1a | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_uWk5edfh6WBUuiAig5afxSC5 | 20 | art/drafts/ASSET-026/r1/ASSET-026a-garage-exterior-r1.jpg. Exterior: warehouse under a highway viaduct, shutter spilling pink and cyan, mech under repair, rooftop lookout; three model-drawn detail insets. |
| r1b | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_e3qcqodDH2Q47xbKr6eqLHtn | 20 | art/drafts/ASSET-026/r1/ASSET-026b-garage-interior-r1.jpg. Interior: two mechs in gantries, server racks, Netsight holo city table, crew at work. |
| r2b | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_CnJsLqELMEWPkuzCeEZiE7CD | 20 | art/drafts/ASSET-026/r2/ASSET-026b-garage-interior-r2.jpg. Interior with canon Tim-o and Runner (canon sheets as references, found with the RAG). Review: https://claude.ai/artifact/FQUUu4HqWQ7qq7MTTmS3yD |

Canon: kr0 marked keep on 2026-11-02 (`feedback/human/2026-11-02-poi-trim-concepts-r1.md`). Canon file: `art/levels/megacity/canon/crew-garage-v1.jpg`, from `art/drafts/ASSET-026/r1/ASSET-026a-garage-exterior-r1.jpg`.

## kr0's marks

From `feedback/human/2026-11-02-poi-trim-concepts-r1.md`.

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | r1a | keep | keep |
| 2026-11-02 | r1b | fix | match reference images for mechs always. try to use rag. |
