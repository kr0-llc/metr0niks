---
id: ASSET-074
name: "Hardlight in-raid HUD, round 3: five layouts over real raid captures"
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
tags: [hardlight, ui, mockup, hud, redesign-r3]
canon_tags: []
updated: 2026-11-16
---

## Why

kr0, 2026-11-15, on ASSET-057 (fix): "i like being able to see the armor and heat as bars. i like the boss health. i think the bandwidth meter can be with health and armor. i like the ticks for it. i don't like the flat card in the bottom. give more variation. use the real in game view not concept art as a backgroun."

## Look

- Every option keeps armour and heat as bars, the Bandwidth meter in ten ticks right beside them, and the boss bar (Juggernaut, red: State colour).
- No flat card along the bottom in any option; the bottom half is left to the fight.
- Backgrounds are real build frames with the HUD off (`art/hardlight/playtest/2026-11-13-boss-look-after`, `2026-11-13-neon`, `2026-11-14-state-skins`, `2026-11-14-throw-juice`). The `2026-11-13-ui` captures 07, 08, 16, 17 carry the old HUD burned in, so they are not used as plates.
- Armour pink (pilot 1's colour), heat ink that warms toward pink near lock (plan S2.1; amber dropped in r2), Bandwidth cyan; the dev 'PODS' label is cropped off.
- Ticks carry cost notches: a cast key shows on the tick where it becomes affordable (Decoy 25, Blackout 40, Trace 20 in B).
- Same numbers in every frame: level 3, wave 5 shown as the Uplink beat (DROP THE JUGGERNAUT · THEN HOLD THE ZONE · 6 LEFT; GDD-D115 proposed, no WAVE 5/5), armour 68, heat 44, Bandwidth 62, scrap 142, Heat wave; the combo sits beside the heat bar.

Options (r2, latest: `art/drafts/ASSET-074/r2/ASSET-074-r2-<option>.jpg`; r1 kept for comparison):

- `a-corner-stack`: A, corner stack: armour, heat, Bandwidth ticks and the three cast keys top left with no panel; boss under the wave line; scrap, condition and combo top right
- `b-caption-slant`: B, comic caption: the three meters lean like a caption box bottom left, no card behind them; cast keys sit on their cost ticks; boss bar top
- `c-at-the-mech`: C, at the mech: armour, heat and Bandwidth on a small plate beside your mech, where your eyes are; casts top left; edges almost empty
- `d-left-rail`: D, left rail: armour and heat as two tall gauges, the Bandwidth tick ladder beside them, each cast hanging at its cost; an off-screen boss gets an arrow under the wave
- `e-coop-load`: E, co-op under load: your stack, the partner's line (P2, cyan), Overclock, Dz33's comms, boss, contract strip and combo all at once; the bottom half still clear

## Prompt

Hand-made layout mockups: HTML and CSS in the game's fonts (Bangers, Patrick Hand SC) and the ink palette, drawn over real build captures. No image model, no words for a model to draw. Source: `art/prompts/ASSET-069-068-r1-mockups.html` (one page, every frame), rendered by `art/prompts/ui-r3-render.cjs` (Playwright core with the system Chrome, 1920x1080, deviceScaleFactor 1).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-16 | hand (HTML, Playwright + Chrome) | none | 0 | 5 mockups in `art/drafts/ASSET-074/r1/`. Self-check: all keep bars, ticks beside them and the boss bar; no bottom card; all on real captures; no State red on crew pieces. Dropped nothing. |
| r2 | 2026-11-16 | hand (HTML, Playwright + Chrome) | none | 0 | 5 r2 frames in `art/drafts/ASSET-074/r2/`. Fixed the fail d: the off-screen Juggernaut arrow is State red and the line carries 6 LEFT. b lifted out of the lower half and R notch moved clear of 2; c spells ARMOUR and BANDWIDTH and has the combo; e docks Dz33's comms under the stack. Source `art/prompts/ASSET-069-068-r2-mockups.html`. |

## Critic (2026-11-16)

[critic](../../feedback/synthetic/critic/2026-11-16-hardlight-ui-r3-branch.md): Fail d (pink boss arrow, no enemies-left) fixed in r2. a 0.75, b 0.6, c 0.55, e 0.8 pass with fixes, folded into r2. Shared fixes in r2: heat is ink warming to pink (no amber, sodium orange is street light only); save codes shown as real-length `HL1-…` strings (wrapped or ellipsed); no fixed district names (LEVEL n + condition); contract stamp in palette pink, not teal; text at least 22 px; combo beside the heat bar; wave 5 shown as the Uplink beat (DROP THE JUGGERNAUT · THEN HOLD THE ZONE · n LEFT, GDD-D115 proposed) instead of WAVE 5/5; title links per plan S1.

## kr0's marks

None yet. (Round 2 marks this answers: ASSET-057, 2026-11-15.)

Retired 2026-11-16 (merge of main into ui-redesign): renumbered from ASSET-064 because main used that id for the loadout tree explorer; superseded by ASSET-057 run r3 (canon art/ui/canon/hud-v1.jpg), which kr0 already marked on main. Kept for history.
