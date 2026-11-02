---
id: ASSET-008
name: "Scuttler pack (tick drones) reference board"
category: enemy
status: canon
owner: art-director
lore_ids: [faction.government, enemy.scuttler]
target: reference
size: 2752x1536 (kept at 1920x1072 jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 40
reference_images: [art/boards-hardlight/ink-enemies.jpg, art/boards-hardlight/ink-gameplay.jpg]
canon: [art/characters/scuttler/canon/turnaround-v1.jpg]
updated: 2026-11-02
---

## Why

kr0, 2026-11-02, on ASSET-002: "let's add as canon the government units and their lasers as red. create an art board for each unit that will serve as reference." One ink-look board per government unit for Hardlight Raid. Names and sizes from the GDD and `art/voxel-boards/b-grime-micro.png` (size guide only).

## Look

- Packs of four 3.4 m crawling bombs: round red shell like a tick, six short legs, one red eye, red core through rear vents.
- Government rule (canon, art bible): red armour on dark gunmetal, red lamp eyes, red lasers, hazard bands, symmetric issued panels; no pink or cyan.
- One sheet: front, side, rear, and a scale view beside a 10 m rust-tan crew mech; ink linework and watercolour on cream paper; no text.

## Prompt

The unit: the Scuttler (tick drones), a pack of four small crawling bomb robots, each about 3.4 metres tall, a round armoured red shell like a tick on six short legs, one red lamp eye, a glowing red core visible through vents, hazard bands around the shell. Show one Scuttler in front, side and rear view, and in the scale view the whole pack of four scurrying beside the crew mech. A character reference sheet in the INK LOOK of the reference images: hand-inked black linework with slightly wobbly pen lines, flat watercolour washes on a cream paper sheet with visible paper grain, chunky readable shapes. The sheet shows ONE government security unit of a cyberpunk city, drawn four times in a row on the cream paper with soft shadow puddles under each: a front view, a side view, a rear view, and on the right a scale view standing next to a chunky rust-tan crew mech exactly 10 metres tall (rounded armour, pink glowing lens) drawn at the same scale. Government colour rule: the unit has red armour panels on a dark gunmetal frame, glowing red lamp eyes, black and yellow hazard bands, hard angles, symmetric matching panels, issued and identical, no pink and no cyan anywhere on the unit. Its weapon fires a bright red laser beam, shown once in the side view. A single clean sheet: no text, no labels, no captions, no title, no numbers, no letters, no logos, no arrows.

`art/prompts/ASSET-008-scuttler-pack-r1.txt`. References: `art/boards-hardlight/ink-enemies.jpg`, `art/boards-hardlight/ink-gameplay.jpg`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_T6Vzb8xciV6GT7vvzCgqeDyw | 20 | art/drafts/ASSET-008/r1/ASSET-008-r1.jpg. The shared board prompt gave it a laser gun; a Scuttler is a bomb (GDD-D40), so the gun should go. Review: art/reviews/ASSET-002-010-round2.html |
| turn-r2 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_s6GbzDv3yuPLVJWGcDctKWQw | 21 | art/drafts/ASSET-008/turn-r2/ASSET-008-turn-r2.jpg. Turnaround with no gun (it is a bomb): red tick shell, one eye, hazard band, rear core. The side view loses the eye and plates. Review: art/reviews/hardlight-reference-r1.html |
| turn-r3 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_quZ8fZVwVpKqnzXPjc8SLz99 | 21 | One eye: a single round red lamp in a hooded socket; the back is a closed vented hatch, no glowing core. art/drafts/ASSET-008/turn-r3/. Review: art/reviews/hardlight-reference-r2.html |

Canon: kr0 marked keep on 2026-11-02 (`feedback/human/2026-11-02-megapolis-battlefields.md`, round 4). Canon file: `art/characters/scuttler/canon/turnaround-v1.jpg`, from `art/drafts/ASSET-008/turn-r3/ASSET-008-turn-r3.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | r1 | fix | fix |
| 2026-11-02 | turn-r2 | fix | fix - it looks two different kinds. given they have different eyes. consolidate and choose an eye. consistency. |
| 2026-11-02 | turn-r3 | keep | keep |
| 2026-11-02 | (canon) | keep | keep (round 5, again) |
