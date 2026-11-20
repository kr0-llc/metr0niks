---
id: ASSET-079
name: Foundry Belt modular city kit, concept directions (A Jet Set Radio, B Overwatch, C cyberpunk dystopia)
category: level
status: canon
owner: art-director
lore_ids: [place.the-city, faction.government, faction.crew, frame.tim-o]
target: concept
size: 5504x3072
format: jpg
tool: gemini
model: gemini-3-pro-image
credit_budget: 0
reference_images: [art/levels/megacity/canon/cyber-factory-v1.jpg, art/levels/megacity/canon/street-kit-grime-furniture-v1.jpg, art/characters/tim-o/canon/turnaround-ink-v1.jpg]
canon: [art/levels/foundry-belt/canon/kit-concept-a-jsr-street-v1.jpg, art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg, art/levels/foundry-belt/canon/kit-concept-b-overwatch-street-v1.jpg, art/levels/foundry-belt/canon/kit-concept-b-overwatch-district-v1.jpg, art/levels/foundry-belt/canon/kit-concept-c-dystopia-street-v1.jpg, art/levels/foundry-belt/canon/kit-concept-c-dystopia-district-v1.jpg]
tags: [foundry, city, kit, concept, hardlight, modular, street, district]
canon_tags:
  - "art/levels/foundry-belt/canon/kit-concept-a-jsr-street-v1.jpg | foundry belt kit concept jet set radio street chase view hall gantry street wall"
  - "art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg | foundry belt kit concept jet set radio district aerial sawtooth halls cooling towers kr0 starred"
  - "art/levels/foundry-belt/canon/kit-concept-b-overwatch-street-v1.jpg | foundry belt kit concept overwatch street cover lane gantry landmark"
  - "art/levels/foundry-belt/canon/kit-concept-b-overwatch-district-v1.jpg | foundry belt kit concept overwatch district aerial tenements rail"
  - "art/levels/foundry-belt/canon/kit-concept-c-dystopia-street-v1.jpg | foundry belt kit concept dystopia street rain kowloon balconies"
  - "art/levels/foundry-belt/canon/kit-concept-c-dystopia-district-v1.jpg | foundry belt kit concept dystopia district aerial rain sodium tenements"
updated: 2026-11-20
---

## Why

kr0 on the Review Desk, `q-foundry-op2-look` (2026-11-20): "The look and design and the level is very important we need some concept art and a dedicated team building it so it looks like a real city ... some sort of modular kit so the buildings don't look random. We also want things to be performant." Step 1 of 3: three look directions for the Foundry Belt (op 2) for kr0 to pick one; the kit spec is lifted from the pick. Study: `research/2026-11-20-cyberpunk-metropolis-kit.md`; district: `design/city-planning.md` section 12.

## Look

- **Three directions, one kit:** (A) Jet Set Radio: flat bold colour masses, thick black ink outlines, chunky exaggerated shapes, crew graffiti; (B) Overwatch: clean readable kit, bevelled oversized trims, hand-painted low-noise materials, a landmark per block, readable lanes and high ground; (C) cyberpunk dystopia: rain, haze, brutalist mass, sodium light, Kowloon accretion.
- **The Foundry Belt:** sawtooth foundry halls with orange furnace windows (WinWarm), brick smelter stacks, pale concrete cooling towers, ladle gantries (deck about 14 m, vats), the 32 m slag run, a rail spur crossing it, tenement and workshop blocks wedged between the halls.
- **A city from a kit:** one grid (4 m bays; 3 m housing floors, 4 m hall floors); base, middle and top on every building; a continuous street wall with deliberate alleys and gates; clutter snapped to the bays (pipes on bay lines, one AC unit a bay, sign arms at floor lines, cable spans at one height).
- **Colour roles (bible):** State things only in the State palette (red, gunmetal, white, grey, hazard bands): gate barrier, booth, watch post, cameras. Sodium orange as street and yard light. Crew pink `#ff4f9a` and cyan only as tags. No red on the mech.
- **Grimy future, not present day:** materials and vehicles from the canon street kit (ASSET-069, `street-kit-grime-*`, `street-kit-derelict-v1`): armoured haulers, slag carriers, rail wagons. Never present-day sedans, buses or subway cars.
- **Scale:** one Tim-o-family crew mech (~8 m, peach `#e8a07e` / sage `#a9c7a0`, one eye, twin back stacks, gatling and drill arms) in the street; doors 2 m, lamps 6 m; halls and stacks dwarf it.
- **Views per direction:** street level (third-person chase camera ~12 m behind and above the mech, down the slag run) and a high oblique district view (~120 m up) showing kit pieces repeating across blocks.
- **No words** for the model to draw; any signage is blank or pictogram.

## Prompt

`art/prompts/ASSET-079-r1-A.txt`, `art/prompts/ASSET-079-r1-B.txt`, `art/prompts/ASSET-079-r1-C.txt` (each holds the street and district prompt for its direction; a shared block for district, kit grid, colour roles, scale and vehicles, plus a style block per direction). Reference images in order: `cyber-factory-v1.jpg`, `street-kit-grime-furniture-v1.jpg`, Tim-o `turnaround-ink-v1.jpg`.

## Runs

Run r1 is 12 images (3 directions x 2 views x 2 candidates) on the orchestrator's brief, logged as one row per direction (4 images each). Gemini direct through the proxy: 0 Scenario CU, no `art/spend.md` row. All at 4K (5504 x 3072). A separate critic agent picks the better of each pair.

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1-A | 2026-11-20 | Gemini / gemini-3-pro-image, 16:9, 4K | `art/drafts/ASSET-079/r1/ASSET-079-r1-A-{street,district}-{1,2}.jpg` | 0 Scenario CU | 4 kept for the critic. Reads as cel comic with medium (not JSR-thick) outlines; strong bay rhythm and sawtooth halls. Wildstyle tags come out letter-like. |
| r1-B | 2026-11-20 | Gemini / gemini-3-pro-image, 16:9, 4K | `art/drafts/ASSET-079/r1/ASSET-079-r1-B-{street,district}-{1,2}.jpg` | 0 Scenario CU | 4 kept for the critic. Cleanest lanes and cover; trims less oversized than asked; halls drift to plain gables in the district views. |
| r1-C | 2026-11-20 | Gemini / gemini-3-pro-image, 16:9, 4K | `art/drafts/ASSET-079/r1/ASSET-079-r1-C-{street,district}-{1,2}.jpg` | 0 Scenario CU | 4 kept for the critic. Best Kowloon accretion and mood. The first C-street-1 was dropped (mech off-model: angular khaki frame facing the camera, not Tim-o, not a chase view), moved to `r1/_retired/ASSET-079-r1-C-street-1-offmodel.jpg`, and regenerated once with the same prompt. |

**Self-check, per image** (bible palette roles, kit grid, scale, stray text, vehicles):

| Image | Note |
| --- | --- |
| A-street-1 | Best kit read of A: continuous street wall, 4 m bays with AC per bay, sawtooth hall with furnace window band, ladle gantry over the run, rail wagons, red-white State booth, sodium lamps; mech on-model, ~2.5 storeys. Small tag scribbles; flatbed truck looks near-present-day. |
| A-street-2 | Big pink-cyan wildstyle piece reads as pseudo-letters (stray text risk); repeated hall gables good; SUV-like vehicle right of centre is present-day; mech on-model. |
| A-district-1 | Good base-middle-top tenements, sawtooth row, four towers, gantry with vats; mech a little large (~10 m); letter-like tags and one glyph sign; trucks near-present-day. |
| A-district-2 | Strongest kit repetition of the set (identical sawtooth bays across three blocks, repeated rooftop tanks and AC); mech oversized (~12 m, as tall as a 4-storey block). |
| B-street-1 | Clearest combat lane: jersey barriers as cover, gate, booth, gantry landmark; good street wall with pipes and AC on bays; trims not as oversized as Overwatch; small pseudo-text on two warning plates. |
| B-street-2 | Red-and-hazard State watch tower as the block landmark (right palette), twin ladles; mech large in frame but on-model; right-side kit rhythm weaker. |
| B-district-1 | Clean hand-painted read, gantries and towers; halls are plain gabled barns, not sawtooth; mech oversized (~12 m); one letter-like tag. |
| B-district-2 | Mech correct scale and tiny; clean kit repetition on tenements and halls; halls gabled not sawtooth; only three towers; very readable. |
| C-street-1 (regen) | On-model mech in chase view; Kowloon balconies, cages and cable bundles on the bays; red-lit State booth and barrier; wet street, haze; pink tags and one cyan star only. Mood purple more than sodium. |
| C-street-2 | Best mood: sodium, rain, sawtooth halls with furnace bands, rail beside the run, three gantries receding; mech on-model but sodium-tinted brown; booth grey, barrier red-white. |
| C-district-1 | Accreted tenements with roof shacks and tanks, sawtooth halls, gantry vats, four towers; magenta vending screens (corporate magenta, allowed) and a pink kiosk sign (shop neon allowance); mech slightly large. |
| C-district-2 | Strongest Kowloon mass and rooftop layer; mech on-model and to scale; the whole street is washed red by furnace glow, which may blur the State-red role. |

## kr0's marks

- 2026-11-20 r1 (Review Desk, sub-20261120070029-793): keep, starred `ASSET-079-r1-A-district-2.jpg` (now `kit-concept-a-jsr-district-v1.jpg`) - "I like them all. Mix as you see fit". The six kept drafts moved to `art/levels/foundry-belt/canon/kit-concept-*-v1.jpg`; the kit spec mixes the three directions.
