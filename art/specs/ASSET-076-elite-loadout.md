---
id: ASSET-076
name: "Riot Captain loadout: riot gun forearm and police shock spear"
category: enemy
status: review
owner: art-director
lore_ids: [enemy.police-walker, faction.government]
target: mesh
size: 3168x1344 sheet; 1024 part images; GLB parts decimated to 7,000 (gun) and 4,000 (spear) tris
format: glb
tool: scenario
model: "Gemini 3.1 Flash (sheet and part images) then Trellis 2 (model_trellis-2)"
credit_budget: 100
reference_images: [art/characters/elite/canon/turnaround-v1.jpg]
reference_approved_by: kr0
canon: []
tags: [ink, enemies, elite, riot-captain, spear, machine-gun, mesh, trellis, hardlight]
canon_tags: []
updated: 2026-11-19
---

## Why

kr0, 2026-11-19 (thread): "Let's equip our centaur with a police spear and a machine gun. Then give it similar powers." The powers are [GDD-D142](../../decisions/gdd-decisions.md) (Orisa-style kit); this spec is the art: the right forearm becomes a riot gun, the left fist holds a police shock spear.

## Look

- Right forearm: a chunky gunmetal gun housing with a red shroud, a red heat vent, a hazard band, three barrels pointing down past where the fist was; the elbow ball on top (same joint as the fist forearm).
- Left hand: an upright police shock spear held at the side, never across the body: gunmetal shaft with red grip bands, a broad off-white blade with a glowing red edge, a sodium orange lamp under the blade.
- State palette only; ink washes; Unity draws the lines.

**Budget:** the 100 field is the test's ceiling; the real spend (136 CU) is on kr0's 4,000 CU Elite top-up, rows in `art/spend.md`.

## Prompt

The loadout sheet: the canon sheet as the only reference, an edit that swaps the right forearm for a three-barrel riot gun and puts an upright shock spear in the left fist. Part images: crops of that sheet, the runbook's part rules (only the part, one elbow ball on the gun, no joint on the spear, white background, no text).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| loadout sheet r1 | 2026-11-19 | Gemini 3.1 Flash 2K, canon sheet as reference | asset_xzByBqbLQMGsJ32qHWiK5GyB | 20 | `art/drafts/ASSET-076/loadout-r1/loadout.jpg`: same body, gun on the right forearm, spear upright in the left fist |
| part images r1 | 2026-11-19 | Gemini 3.1 Flash 1K, crops of the loadout sheet | gun forearm asset_dXWqJtCDKzyFipZV8Lm324gA, spear asset_NaJcuWbcZtniGB591Saxmh9e | 26 | `art/drafts/ASSET-076/loadout-r1/{gun-forearm,spear}.png`; one ball on the gun, none on the spear (it is held, not jointed) |
| meshes m1 | 2026-11-19 | Trellis 2, 1024, decimationTarget 100000, texture 2048 | gun forearm asset_LXoay11io6qsS4FHBRQfpJAF, spear asset_BGRD7aymJhaHtYkRioxoxmRe | 90 | Decimated locally (7,000 and 4,000 tris); the gun came out lying along X and was turned ball-up (`elite/fit/prep2.py`); the spear's shaft thickened 1.8x across to read at game zoom. Elbow ratio 0.94. Assembled into `elite.rig.json` (15 instances, spear on the left fist, `sockets.gun_muzzle`) and `elite-assembled-preview.jpg` |

## kr0's marks

None yet.
