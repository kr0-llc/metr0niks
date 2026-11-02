---
id: ASSET-006
name: "Police walker (heavy loader) reference board"
category: enemy
status: canon
owner: art-director
lore_ids: [faction.government]
target: reference
size: 2752x1536 (kept at 1920x1072 jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 40
reference_images: [art/boards-hardlight/ink-enemies.jpg, art/boards-hardlight/ink-gameplay.jpg]
canon: [art/characters/police-walker/canon/turnaround-v2.jpg, art/characters/police-walker/canon/turnaround-v1.jpg]
updated: 2026-11-02
---

## Why

kr0, 2026-11-02, on ASSET-002: "let's add as canon the government units and their lasers as red. create an art board for each unit that will serve as reference." One ink-look board per government unit for Hardlight Raid. Names and sizes from the GDD and `art/voxel-boards/b-grime-micro.png` (size guide only).

## Look

- Armoured riot van on four hydraulic legs, about 8.1 m: wedge ram plow, red slit visor, red light bar, roof laser turret.
- Government rule (canon, art bible): red armour on dark gunmetal, red lamp eyes, red lasers, hazard bands, symmetric issued panels; no pink or cyan.
- One sheet: front, side, rear, and a scale view beside a 10 m rust-tan crew mech; ink linework and watercolour on cream paper; no text.

## Prompt

The unit: the Police walker (heavy loader), an armoured riot van body on four heavy hydraulic legs, about 8.1 metres tall, a wedge ram plow on the front, a row of small red lamp eyes in a slit visor, red light bar on the roof, a roof-mounted laser turret, almost as tall as the crew mech. A character reference sheet in the INK LOOK of the reference images: hand-inked black linework with slightly wobbly pen lines, flat watercolour washes on a cream paper sheet with visible paper grain, chunky readable shapes. The sheet shows ONE government security unit of a cyberpunk city, drawn four times in a row on the cream paper with soft shadow puddles under each: a front view, a side view, a rear view, and on the right a scale view standing next to a chunky rust-tan crew mech exactly 10 metres tall (rounded armour, pink glowing lens) drawn at the same scale. Government colour rule: the unit has red armour panels on a dark gunmetal frame, glowing red lamp eyes, black and yellow hazard bands, hard angles, symmetric matching panels, issued and identical, no pink and no cyan anywhere on the unit. Its weapon fires a bright red laser beam, shown once in the side view. A single clean sheet: no text, no labels, no captions, no title, no numbers, no letters, no logos, no arrows.

`art/prompts/ASSET-006-police-walker-r1.txt`. References: `art/boards-hardlight/ink-enemies.jpg`, `art/boards-hardlight/ink-gameplay.jpg`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_xuLQhGyM13dRw3pz2nXf8LNF | 20 | art/drafts/ASSET-006/r1/ASSET-006-r1.jpg. Reads well at every view; reads more like a van than a walker in the front view; light bar has white headlights. Review: art/reviews/ASSET-002-010-round2.html |
| turn-r2 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_Kavzt2wWm4XRjLV78bumEgJQ | 21 | art/drafts/ASSET-006/turn-r2/ASSET-006-turn-r2.jpg. Turnaround with the round-1 board as reference: still a van on legs, so the fix (less van) failed. Superseded by turn-r3. Review: art/reviews/hardlight-reference-r1.html |
| turn-r3 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_A2Go1wKkBiGzSizQ6BDnLy6k | 20 | art/drafts/ASSET-006/turn-r3/ASSET-006-turn-r3.jpg. Turnaround without the van board: a hunched armoured bull with a ram plow, red eye slit, spine light and back turret. kr0's fix (less van) done; the two 3/4 views are stacked small on the right. Review: art/reviews/hardlight-reference-r1.html |
| turn-r4 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_A6B8Wsmgga8B8DcZ6YdpbXky | 20 | Back turret removed to match the GDD loader, which does not shoot; layout unchanged (3/4 views stacked). Canon stays turnaround-v1 until kr0 marks this. art/drafts/ASSET-006/turn-r4/. Review: art/reviews/hardlight-reference-r3.html |

Canon: kr0 marked keep on 2026-11-02 (`feedback/human/2026-11-02-megapolis-battlefields.md`, round 3). Canon file: `art/characters/police-walker/canon/turnaround-v1.jpg`, from `art/drafts/ASSET-006/turn-r3/ASSET-006-turn-r3.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | r1 | fix | fix - less van |
| 2026-11-02 | turn-r3 | keep | keep |
| 2026-11-02 | turn-r3 | fix | fix |
| 2026-11-02 | turn-r4 | keep | keep (turnaround-v2, no turret, is the current canon) |
