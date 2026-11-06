---
id: ASSET-027
name: "Cloud uplink towers (point of interest)"
category: environment
status: canon
owner: art-director
lore_ids: [place.the-city]
target: concept
size: 2752x1536 (kept at 2400 px jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 40
reference_images: [art/boards-hardlight/ink-level.jpg]
canon: [art/levels/megacity/canon/uplink-tower-v1.jpg]
updated: 2026-11-06
---

## Why

kr0, 2026-11-02: "let's create some concepts for points of interest in the map. a garage places where renegades meet up, cloud uplink towers, black market. create concept art for building signs, billboards, etc. we want nice trim for our game so it doesn't look so repetitive."

## Look

- A hackable objective: masts and dishes beaming data into the clouds.
- Ink look (`art/style/hardlight-ink.md`): ink line, flat watercolour, cream paper, indigo night, sodium light, government red, crew pink and cyan only; 8 m mech for scale.
- The image model garbles text, so all lettering is drawn as abstract glyph blocks; real sign text is set in engine later (decals with a font). Review: https://claude.ai/artifact/HBwonjukeLYS1J2p7SDujn. Model-drawn labels on sheets are reference only and are cropped or ignored when cut into decals.

## Prompt

Ink-look prompt with `art/boards-hardlight/ink-level.jpg` as the reference; names are placeholders until kr0 answers the lore questions (see `design/proposals.md`).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_xe4AGqYBH5XmSzbCsj15pa85 | 20 | art/drafts/ASSET-027/r1/ASSET-027-uplink-towers-r1.jpg. Lattice masts and dishes on a data block, cyan beams into the clouds, red beacons, cable trunks, mech for scale. |
| r2 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_4KcxJFUYjXCraKpJbhjNp33R | 20 | art/drafts/ASSET-027/r2/ASSET-027-uplink-tower-r2.jpg. Portrait: one giant mast far above the skyline, stacked dishes, top dish beaming to satellites, pink pirate glitch, mech at the base. Review: https://claude.ai/artifact/FQUUu4HqWQ7qq7MTTmS3yD |

2026-11-06: `art/drafts/ASSET-027/r2/` also held eight misfiled item images (`plasma-card.jpg`, `plasma-mounted.jpg`, `vent-mounted.jpg`, `rail-mounted.jpg`, `winch-mounted.jpg`, `nanite-mounted.jpg`, `mk2-mounted.jpg`, `mortar-mounted-c.jpg`). They are byte-identical duplicates of ASSET-034 files in `art/hardlight/items/`, which is canon, so they moved to `art/drafts/ASSET-027/r2/_retired/`. kr0's stars on them under ASSET-027 count for ASSET-034, not for the uplink towers.

Canon: kr0 marked keep on the Review Desk on 2026-11-06 (`feedback/human/2026-11-06-review-desk-marks.md`). `art/levels/megacity/canon/uplink-tower-v1.jpg` from `art/drafts/ASSET-027/r2/ASSET-027-uplink-tower-r2.jpg`. The r1 draft stays in `art/drafts/ASSET-027/r1/`.

## kr0's marks

From `feedback/human/2026-11-02-poi-trim-concepts-r1.md`.

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | r1 | fix | i imagined these as much taller as they are giant antennae / communications dish that communicates with satelites and transmits communications. |
| 2026-11-06 | r2 | keep | keep as concept art |
