---
id: ASSET-017
name: "Hardlight unit in-game models (procedural ink rigs)"
category: enemy
status: review
owner: art-director
lore_ids: [faction.government, faction.crew]
target: mesh
size: 8 m crew mech; enemies at the style-guide ratios
format: JSON part trees + C# builder; PNG previews 2400x1020 (five views in one row, 21:9 like the sheets)
tool: unity
credit_budget: 0
reference_images: [art/characters/police-walker/canon/turnaround-v1.jpg, art/characters/rooftop-sniper/canon/turnaround-v1.jpg, art/characters/bulwark/canon/turnaround-v1.jpg, art/drafts/ASSET-012/turn-r2/ASSET-012-turn-r2.jpg, art/drafts/ASSET-008/turn-r3/ASSET-008-turn-r3.jpg, art/drafts/ASSET-011/turn-r1/ASSET-011-turn-r1.jpg, art/drafts/ASSET-005/turn-r3/ASSET-005-turn-r3.jpg]
updated: 2026-11-02
---

## Why

kr0, 2026-11-02: "separately create the in-game assets so that our hard light prototype can advance." The Hardlight Raid slice needs in-game models for its units, built from the kept 360 sheets. No image model is used: each unit is a hand-authored part tree of primitives, shaded with InkLit (`unity/Assets/InkPoc/InkRender/`), so it gets the ink outline, wash and hatching in engine.

## Look

- Follow `art/style/hardlight-ink.md` and `art/style/unit-lore.md`. Chunky readable primitives (box, ball, cylinder, cone, capsule), one silhouette and one colour block per unit; detail lives in the outline pass, not in geometry.
- Government: red armour (`GovRed`, `GovRedDeep`) on dark gunmetal (`GovDark`), red lamp eyes and glow, hazard bands; no pink or cyan. Elite variant swaps the trim slot to amber (`GovAmber`).
- Crew (Tim-o): salmon and sage, one pink or cyan lens; no red.
- Heights at an 8 m crew mech: riot drone 5.3 m across, police walker 6.5 m, rooftop sniper 5 m, Scuttler 2.7 m, Bulwark 7 m, Enforcer 8 m (Warden 28 m and Runner later).
- Each model is compared to its sheet in five views on cream paper: `art/hardlight-units/<id>-turn.png`, review page `art/reviews/hardlight-units-r1.html`.

## Prompt

None: hand-authored part trees in `unity/Assets/HardlightUnits/Resources/HardlightUnits/<id>.json`, built by `UnitModels.Build` in Unity and rendered for review by `tools/unit-models/` (a software ink renderer in Node, no image model).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-02 | `tools/unit-models` (Node ink renderer, no image model) | Tim-o, rooftop sniper, Scuttler, Bulwark, Enforcer; provisional police walker, riot drone | 0 | `art/hardlight-units/<id>-turn.png`, review page `art/reviews/hardlight-units-r1.html` |

## kr0's marks

None yet.
