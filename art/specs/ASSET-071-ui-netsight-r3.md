---
id: ASSET-071
name: "Hardlight Netsight map, round 3: four improvements on the current map"
category: ui
status: retired
owner: art-director
lore_ids: [faction.crew, char.dz33]
target: ui
size: 1920x1080
format: jpg
tool: hand
model: ""
credit_budget: 0
reference_images: []
canon: []
tags: [hardlight, ui, mockup, netsight, redesign-r3]
canon_tags: []
updated: 2026-11-16
---

## Why

kr0, 2026-11-15, on ASSET-059 (fix): "start with what we already have and improve or give new options. these are all not applicable to the current hardlight game."

## Look

- Built on the map the build draws today: crops of `2026-11-13-ui/10-netsight-open.jpg`, `11-netsight-cast.jpg` and `2026-11-13-ship-check/13-netsight-night.jpg`, cyan hologram kept.
- Only GDD features: Tab toggles, braced (no move or fire, half damage), enemies, mechs, pods, Pings, uplink and route, footprint count at the cursor, Bandwidth, 1 to 3 cast at the cursor, R Trace any time, middle-click Ping.
- Fixes from the critique: the title says 'braced' instead of repeating the wave line; the legend lists only what is on the map, or goes; the hint sentence becomes four keys.
- Bandwidth uses the HUD's ten ticks (ASSET-069), so the meter looks the same on the street and on the map.
- Crew pink and cyan only; enemies keep the build's red marks.

Options (r2, latest: `art/drafts/ASSET-071/r2/ASSET-071-r2-<option>.jpg`; r1 kept for comparison):

- `a-today-tidied`: A, today, tidied: same frame and corners; 'NETSIGHT · BRACED · ½ damage' title; a short 'on the map now' legend; power rows with Mk, cost and footprint count; four keys
- `b-cursor-card`: B, everything at the cursor: one card beside the cursor shows each cast's count (7 inside, 9 would follow) and the Bandwidth ticks; legend and side panels gone
- `c-powers-rail`: C, powers rail: one cream rail on the right; Bandwidth as a tall tick ladder with each power pinned at its cost, so 'need 2' reads at a glance; map left whole
- `d-ink-frame`: D, map as a comic panel: the same cyan map framed on cream paper with halftone; your armour and heat stay in view while braced; Dz33 calls the cast in a caption

## Prompt

Hand-made layout mockups: HTML and CSS in the game's fonts (Bangers, Patrick Hand SC) and the ink palette, drawn over real build captures. No image model, no words for a model to draw. Source: `art/prompts/ASSET-069-068-r1-mockups.html` (one page, every frame), rendered by `art/prompts/ui-r3-render.cjs` (Playwright core with the system Chrome, 1920x1080, deviceScaleFactor 1).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-16 | hand (HTML, Playwright + Chrome) | none | 0 | 4 mockups in `art/drafts/ASSET-071/r1/`. Self-check: every element exists in the GDD's Netsight section; no round-2 invented features (no blueprint view, no inset minimap). Dropped nothing. |
| r2 | 2026-11-16 | hand (HTML, Playwright + Chrome) | none | 0 | 4 r2 frames in `art/drafts/ASSET-071/r2/`. a: key caps split (1 · 2), legend counts match the footprint (drone ×7); b: Ping hint moved into the cursor card; c: 'field repair pods'; d: heat in ink-to-pink, thicker ticks, Dz33 says 'Seven shut off. Ten seconds.' Source `art/prompts/ASSET-069-068-r2-mockups.html`. |

## Critic (2026-11-16)

[critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r3-branch.md): No fails. a 0.75, b 0.7, c 0.7, d 0.6 pass; quick fixes folded into r2. Still open: c's overlapping pod labels come from the build capture. Shared fixes in r2: heat is ink warming to pink (no amber, sodium orange is street light only); save codes shown as real-length `HL1-…` strings (wrapped or ellipsed); no fixed district names (LEVEL n + condition); contract stamp in palette pink, not teal; text at least 22 px; combo beside the heat bar; wave 5 shown as the Uplink beat (DROP THE JUGGERNAUT · THEN HOLD THE ZONE · n LEFT, GDD-D115 proposed) instead of WAVE 5/5; title links per plan S1.

## kr0's marks

None yet. (Round 2 marks this answers: ASSET-059, 2026-11-15.)

Retired 2026-11-16 (merge of main into ui-redesign): renumbered from ASSET-066 because main used that id for the campaign map diagram; superseded by ASSET-059 r2-a (canon art/ui/canon/netsight-v1.jpg), which kr0 already marked on main. Kept for history.
