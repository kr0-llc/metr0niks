---
id: ASSET-076
name: "Riot Captain loadout: riot gun forearm and police shock spear"
category: enemy
status: canon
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
canon: [art/characters/elite/canon/loadout-v1.jpg, art/characters/elite/canon/gun-forearm-v1.png, art/characters/elite/canon/spear-v1.png, art/hardlight/meshes/elite/elite-gun-forearm.glb, art/hardlight/meshes/elite/elite-spear.glb, art/hardlight/meshes/elite/elite.rig.json, art/hardlight/meshes/elite/elite-assembled.glb, art/hardlight/meshes/elite/elite-assembled-preview.jpg]
tags: [ink, enemies, elite, riot-captain, spear, machine-gun, mesh, trellis, hardlight]
canon_tags: ["art/characters/elite/canon/loadout-v1.jpg | elite riot-captain loadout sheet riot-gun shock-spear government red gunmetal", "art/characters/elite/canon/gun-forearm-v1.png | elite riot-captain gun-forearm riot-gun three-barrel part", "art/characters/elite/canon/spear-v1.png | elite riot-captain shock-spear spear red-edge blade part", "art/hardlight/meshes/elite/elite-gun-forearm.glb | elite riot-captain gun-forearm riot-gun mesh", "art/hardlight/meshes/elite/elite-spear.glb | elite riot-captain shock-spear spear mesh", "art/hardlight/meshes/elite/elite.rig.json | elite riot-captain rig sockets gun-muzzle", "art/hardlight/meshes/elite/elite-assembled.glb | elite riot-captain assembled mesh loadout", "art/hardlight/meshes/elite/elite-assembled-preview.jpg | elite riot-captain assembled preview loadout"]
updated: 2026-11-20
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

| Date | Run | Mark | kr0's words | 
| --- | --- | --- | --- |
| 2026-11-20 | loadout r1 (sheet, part images, meshes m1) | keep | (none) |

Kept on the Review Desk (art-asset-076; the desk's star list was empty, so the keep covers the images it showed). Canon: the loadout sheet and the two part images moved from `art/drafts/ASSET-076/loadout-r1/` to `art/characters/elite/canon/` (`loadout-v1.jpg`, `gun-forearm-v1.png`, `spear-v1.png`). The meshes and rig stay in `art/hardlight/meshes/elite/` because Unity and the fit tools read them there. The two crop images stay in drafts as working intermediates.
