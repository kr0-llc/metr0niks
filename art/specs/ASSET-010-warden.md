---
id: ASSET-010
name: "Warden (district boss) reference board"
category: enemy
status: canon
owner: art-director
lore_ids: [faction.government, enemy.warden, enemy.rooftop-sniper]
target: reference
size: 2752x1536 (kept at 1920x1072 jpg)
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 40
reference_images: [art/boards-hardlight/ink-enemies.jpg, art/boards-hardlight/ink-gameplay.jpg]
canon: [art/characters/warden/canon/turnaround-v1.jpg]
updated: 2026-11-02
---

## Why

kr0, 2026-11-02, on ASSET-002: "let's add as canon the government units and their lasers as red. create an art board for each unit that will serve as reference." One ink-look board per government unit for Hardlight Raid. Names and sizes from the GDD and `art/voxel-boards/b-grime-micro.png` (size guide only).

## Look

- Four-legged command walker about 35 m: broad red body, many red eyes, two laser cannons, three sniper platforms on its back.
- Government rule (canon, art bible): red armour on dark gunmetal, red lamp eyes, red lasers, hazard bands, symmetric issued panels; no pink or cyan.
- One sheet: front, side, rear, and a scale view beside a 10 m rust-tan crew mech; ink linework and watercolour on cream paper; no text.

## Prompt

The unit: the Warden, the district boss, a colossal four-legged command walker about 35 metres tall, over three times the height of the crew mech, a broad armoured red body on four massive legs, many red lamp eyes, two big laser cannons, and three small sniper platforms on its back each holding a lanky spider-legged sniper robot. In the scale view the 10 metre crew mech stands tiny next to one of its legs. A character reference sheet in the INK LOOK of the reference images: hand-inked black linework with slightly wobbly pen lines, flat watercolour washes on a cream paper sheet with visible paper grain, chunky readable shapes. The sheet shows ONE government security unit of a cyberpunk city, drawn four times in a row on the cream paper with soft shadow puddles under each: a front view, a side view, a rear view, and on the right a scale view standing next to a chunky rust-tan crew mech exactly 10 metres tall (rounded armour, pink glowing lens) drawn at the same scale. Government colour rule: the unit has red armour panels on a dark gunmetal frame, glowing red lamp eyes, black and yellow hazard bands, hard angles, symmetric matching panels, issued and identical, no pink and no cyan anywhere on the unit. Its weapon fires a bright red laser beam, shown once in the side view. A single clean sheet: no text, no labels, no captions, no title, no numbers, no letters, no logos, no arrows.

`art/prompts/ASSET-010-warden-r1.txt`. References: `art/boards-hardlight/ink-enemies.jpg`, `art/boards-hardlight/ink-gameplay.jpg`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 16:9) | asset_Z2C1E4Gee3WuxN2iTteRpx8r | 20 | art/drafts/ASSET-010/r1/ASSET-010-r1.jpg. Fix: the model drew view labels (text), the riders are crew-tan instead of red, the rear has pink lights, and the scale view shows the crew mech alone, not beside the Warden. Review: art/reviews/ASSET-002-010-round2.html |
| turn-r2 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_x52uETepjHAm1R45TmBXp3ET | 21 | art/drafts/ASSET-010/turn-r2/ASSET-010-turn-r2.jpg. Turnaround, more menacing: hunched spiked walker, eye cluster, smoke stacks, two rotary cannons, red riders. Still draws view labels (text), and pink lights on the rear 3/4. Review: art/reviews/hardlight-reference-r1.html |
| turn-r3 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_5pz66u8axHK42mkRcoxhG8Mr | 21 | Text gone, but still reads two-legged in the side and back views; superseded by turn-r4. Review: art/reviews/hardlight-reference-r2.html |
| turn-r4 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K) | asset_cEgqkPbJJGCKCTqZtbnBakqt | 20 | Redesigned from words: a wide low crab hull on four spiked legs, plus two claw arms, eye cluster, smoke stacks, riders. Four views, not five; riders are Enforcer-like. art/drafts/ASSET-010/turn-r4/. Review: art/reviews/hardlight-reference-r2.html |
| turn-r5 | 2026-11-02 | Scenario model_google-gemini-3-1-flash (2K, 21:9) | asset_ofuhKSdgi4d8E1kXPKU3FWvz | 20 | Claw arms kept; side views now show four legs. The model drew two rows (eight views), a new big-eye face, and seated red pilots instead of snipers. art/drafts/ASSET-010/turn-r5/. Review: art/reviews/hardlight-reference-r3.html |

Canon (round 5, 2026-11-02): `art/characters/warden/canon/turnaround-v1.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-02 | r1 | fix | fix - make more menacing |
| 2026-11-02 | turn-r2 | fix | fix - also the legs are inconsistent across poses this is a quadruped |
| 2026-11-02 | turn-r4 | fix | fix - i like the claw arms, the legs are still no lining up the side view only shows 2 legs. |
| 2026-11-02 | turn-r5 | keep | keep |
