---
id: ASSET-044
name: "Hardlight garage screen concept: one bay, one panel, three stats, shared contract"
category: ui
status: review
owner: art-director
lore_ids: [faction.crew, frame.breaker]
target: concept
size: 1920x1080
format: jpg
tool: gemini
model: "gemini-3.1-flash-image"
credit_budget: 60
reference_images: [art/characters/breaker/canon/turnaround-v1.jpg, art/hardlight/items/rail-rifle-mounted.jpg, art/ink/canon/garage.png]
canon: []
tags: [hardlight, garage, ui, concept, screen, ink, stats, contract, drop-in]
canon_tags: []
updated: 2026-11-07
---

## Why

kr0, 2026-11-08: "show concept art. first. the contracts are shared for the lobby and progress is done by both players. lets keep the three stats not five. keep this simple. we want to simplify the garage experience for hardlight. don't do too much dont ahve multiple workbenches in garage." Also 2026-11-07 "garage needs rework the UI is weak" and "when fitting a new part in garage it should show on the mech"; garage pick B (Workbench split) and "Just keep it simple with animations and transitions" (2026-11-03). GDD-D87: three stat bars (Armour, Speed, Heat). Concept only, not canon; mock text in the image is never canon.

## Look

- One game screen at 16:9, ink look (`art/style/hardlight-ink.md`): black ink line with a little wobble, flat watercolour washes, cream paper, muted indigo night wash.
- Left two thirds: one simple garage bay with one Breaker (canon turnaround), standing large, the newly fitted part (rail rifle on Arm R) with a small pink or cyan highlight. No rows of workbenches, no wall of stations; a gantry, a lamp, a little clutter at most.
- Right: one clean panel. A row of six slot tabs (Core, Arm R, Arm L, Shoulder, Legs, Reactor), a short list of three or four parts, three stat bars only (Armour, Speed, Heat) with the change previewed, one big action button (FIT / BUY 79).
- Scrap count top-left. A small shared contract card for the next level. A big DROP IN button bottom-right.
- Crew colours only: pink `#ff4f9a` and cyan `#38e1ff` accents, tan, rust and gunmetal; no government red anywhere.
- Sparse and readable: lots of breathing room, few words.

## Prompt

`art/prompts/ASSET-044-r1.txt` (base prompt; one variant line per image is appended, listed in the file). Run with a custom script over `tools/gemini/client.mjs`, because `art:gemini` appends the Grime Micro style and "no text", both wrong for an ink UI mock.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-07 | Gemini gemini-3.1-flash-image (custom call over `tools/gemini/client.mjs`, 16:9, 3 canon refs) | ASSET-044-r1-1.jpeg (A paper card), ASSET-044-r1-2.jpeg (B dark indigo slab), ASSET-044-r1-3.jpeg (C ink on the paper margin); retired: `_retired/ASSET-044-r1-4.jpeg` (D clipboard) | 4 Gemini image calls (no Scenario credits) | Kept 3 for kr0. r1-1: closest to the ask, clean paper panel, rail rifle on Arm R with pink glow. r1-2: same layout, dark panel reads best against the bay, stray bunny icon by Minigun. r1-3: airiest, but the rail rifle sits on the left arm (wrong side for Arm R). Dropped r1-4: tool wall and shelving creep back in (more than one station), mech small, Heat bar washed salmon-red, rifle on the left arm. All: mock text and wall graffiti are model text, never canon. |

## kr0's marks

None yet.
