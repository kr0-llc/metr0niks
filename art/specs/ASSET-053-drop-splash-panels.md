---
id: ASSET-053
name: "Drop splash panels: one comic splash per district, the Breaker landing"
category: ui
status: canon
owner: art-director
lore_ids: [place.overpass-sector-4, frame.breaker, faction.crew, faction.government]
target: key-art
size: 2752x1536
format: jpg
tool: gemini
model: "gemini-3.1-flash-image"
credit_budget: 100
reference_images: [art/characters/breaker/canon/turnaround-v1.jpg, art/levels/megacity/canon/undercity-valley-v1.jpg, art/levels/megacity/canon/avenue-canyon-v4.jpg, art/levels/megacity/canon/cyber-factory-v1.jpg, art/levels/megacity/canon/tech-hq-v1.jpg, art/levels/megacity/canon/junction-station-v1.jpg]
canon: [art/ui/canon/drop-splash-glass-quarter-v1.jpeg, art/ui/canon/drop-splash-smelter-row-v1.jpeg, art/ui/canon/drop-splash-underpass-v1.jpeg, art/ui/canon/drop-splash-freight-yard-v1.jpeg, art/ui/canon/drop-splash-terminus-yard-v1.jpeg]
tags: [hardlight, ui, splash, drop, loading, comic, districts, underpass, freight-yard, smelter-row, glass-quarter, terminus-yard, ink, key-art]
canon_tags: []
updated: 2026-11-16
---

## Why

kr0 picked briefing option A, "Drop splash", on 2026-11-03: no briefing screen; a 2 to 3 s comic panel while the raid loads, the district name huge, contract and condition as two stickers. Hardlight UI redesign, 2026-11-13. One panel per district of Overpass Sector 4, in level order ([GDD-D56](../../archive/gdd-decisions-2026-11-03.md)).

## Look

- Ink comic splash (`art/style/hardlight-ink.md`): bold wobbly line, flat watercolour washes, cream paper grain, night rain and blue haze.
- The Breaker (canon turnaround) dropping in and landing hard in the middle band, a dust and water ring; pink and slate, pink lens, never red.
- Each district reads at a glance (`design/level-design.md` colour row): Underpass concrete deck, shacks and sodium light; Freight Yard gantry crane and containers; Smelter Row furnace orange; Glass Quarter glass towers and cyan reflections; Terminus Yard rail terminal, pylons and government red.
- Top third calm (dark sky and haze) for the huge district name; a calm band across the bottom fifth for the two stickers.
- Government red only on State things (lamps, barriers, signal lights); sodium orange only as street light.
- No people, no text, no sound-effect words, no panel borders.
- Scale: door 2 m, lamp 6 m, mech 8 m, the district far above it.

## Prompt

`art/prompts/ASSET-053-r1.txt` (base prompt plus one district line per image; r1 the first four districts), `art/prompts/ASSET-053-r2.txt` (Terminus Yard). Refs per image: the Breaker turnaround first, then one canon megacity concept for the district's ink look (listed in the prompt file). Run over `tools/gemini/client.mjs` (16:9, 2K).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-13 | Gemini gemini-3.1-flash-image direct (proxy key; 16:9, 2K, 2752x1536; refs: Breaker turnaround + one canon megacity concept each) | ASSET-053-r1-underpass.jpeg, -freight-yard.jpeg, -smelter-row.jpeg, -glass-quarter.jpeg (+ `-web.jpg`) | 0 Scenario CU (4 Gemini image calls) | All kept. Breaker on model in each (pink and slate, pink lens, cannon), hard landing with a dust and water ring, no people, no words. All four come inside a cream paper margin with a panel border (the prompt said no borders; crop it off or keep it as the comic frame). underpass: elevated deck on pillars, stacked shacks, water tower, pink and cyan windows, red State barriers; the top third is busy with the deck, and the bottom band is a flat dark strip. freight-yard: gantry crane with a hanging container, bright containers, sodium-lit warehouse, a red-eyed State drone; the calmest top third. smelter-row: chimneys, slag vats pouring, furnace-orange halls, embers in the rain; strongest district read. glass-quarter: glass towers with pink windows, blank billboard frame, cyan wet ground, red barriers and a red-eyed drone (State); cyan reflections are softer than asked, and towers fill the top corners. |
| r2 | 2026-11-13 | Gemini gemini-3.1-flash-image direct (16:9, 2K; refs Breaker turnaround + junction-station-v1) | ASSET-053-r2-terminus-yard.jpeg (+ `-web.jpg`) | 0 Scenario CU (1 Gemini image call) | Kept. Rail yard with signal gantry, terminal shed, four pylons with red lamps, bunkers, container stacks and a painted ring on the ground; government red only on State things (lamps, signals, hazard-striped barriers); the mech pink. Calm dark top third; the bottom band is rail sleepers, dark but busier than the other four. Same cream paper border. |

## Critic (2026-11-13)

All five panels pass ([critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md)).

## kr0's marks

2026-11-14 (Review Desk, sub-20261114234916-167): no mark; starred all five panels (r1 glass-quarter, smelter-row, underpass, freight-yard; r2 terminus-yard). Stays in review until a keep.

2026-11-15 (Review Desk, sub-20261115232120-854): **keep**, note "vary the pose of the breaker and keep." All five starred panels moved to `art/ui/canon/`; a pose-variation run (r3) follows.
