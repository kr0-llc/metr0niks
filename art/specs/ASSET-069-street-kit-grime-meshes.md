---
id: ASSET-069
name: "Street kit grime meshes (m3, from the kept ASSET-050 r3 refs)"
category: environment
status: canon
owner: art-director
lore_ids: [faction.government, faction.megacorps, place.the-city]
target: mesh
size: GLB props, 4k triangles (8k vehicles)
format: glb
tool: scenario
model: "Trellis 2 image-to-3D (model_trellis-2)"
credit_budget: 0
reference_images: [art/levels/megacity/canon/street-kit-grime-vehicles-v1.jpg, art/levels/megacity/canon/street-kit-grime-ambulance-v1.jpg, art/levels/megacity/canon/street-kit-grime-metroliner-b-v1.jpg, art/levels/megacity/canon/street-kit-grime-metroliner-c-v1.jpg, art/levels/megacity/canon/street-kit-grime-furniture-v1.jpg]
reference_approved_by: kr0
canon: [art/hardlight/meshes/street-kit/street-mast.glb, art/hardlight/meshes/street-kit/street-kiosk.glb, art/hardlight/meshes/street-kit/street-vending.glb, art/hardlight/meshes/street-kit/street-barricade.glb, art/hardlight/meshes/street-kit/street-patrol-car.glb, art/hardlight/meshes/street-kit/street-ambulance.glb, art/hardlight/meshes/street-kit/street-metroliner-car.glb, art/hardlight/meshes/street-kit/street-metroliner-car-c.glb, art/hardlight/meshes/street-kit/street-kit-preview.jpg]
tags: [ink, environment, street, props, grime, cyberpunk, light-mast, kiosk, vending-machine, barricade, patrol-car, ambulance, metroliner, mesh, trellis, uplink, hardlight]
canon_tags: ["art/hardlight/meshes/street-kit/street-mast.glb | grime street-kit light mast sodium state", "art/hardlight/meshes/street-kit/street-kiosk.glb | grime street-kit kiosk megacorp violet sign", "art/hardlight/meshes/street-kit/street-vending.glb | grime street-kit vending machine megacorp", "art/hardlight/meshes/street-kit/street-barricade.glb | grime street-kit barricade state red chevron", "art/hardlight/meshes/street-kit/street-patrol-car.glb | grime street-kit patrol car state armoured", "art/hardlight/meshes/street-kit/street-ambulance.glb | grime street-kit ambulance megacorp armoured", "art/hardlight/meshes/street-kit/street-metroliner-car.glb | grime street-kit metroliner car pod mag-rail", "art/hardlight/meshes/street-kit/street-metroliner-car-c.glb | grime street-kit metroliner car pod variant"]
updated: 2026-11-18
---

## Why

kr0's fix mark on ASSET-050 r2 (2026-11-18: "this reads as metro ... this is the grimey future"), then kr0's keep of six r3 refs. ASSET-050 holds the refs (canon) and the full history; this spec holds only the meshes made from them, so kr0 can mark them on the Review Desk. The credits were spent under ASSET-050's 1,100 CU card (see its Runs and `art/spend.md`); this spec spends nothing itself.

## Look

- The kept r3 refs carried onto meshes: one baked ink texture per part, unlit-friendly (metallic 0, roughness 1).
- State pieces (patrol car, mast, barricade, metroliner) in red, gunmetal, white, grey, sodium orange; sodium only on the mast head.
- Megacorp pieces (ambulance, kiosk sign, vending screen): white, cyan, megacorp violet tinted 40+ degrees off crew pink `#ff4f9a`.
- Footprints from `design/city-planning.md` section 11; pivots base centre, front +Z.

## Prompt

No prompt: image-to-3D from `art/drafts/ASSET-050/r3/crops/*-1k.png`. Method, settings and fixes in ASSET-050's "m3" section.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| m3 | 2026-11-18 | Trellis 2, then `decimate.py` and `m3/fix.py` (incl. critic fixes) | see ASSET-050 Runs "m3 meshes" | 0 (360 booked on ASSET-050) | drafted in `art/drafts/ASSET-069/m3/`, now canon in `art/hardlight/meshes/street-kit/` (see Canon); critic `feedback/synthetic/critic/2026-11-18-asset-050-m3-meshes.md` (vending fail, kiosk and patrol watches all fixed locally) |

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-18 | m3 | keep | (no words, no images starred: all eight meshes kept; submission sub-20261118083005-674) |

## Canon (2026-11-18)

kr0 kept m3. The eight meshes replaced the r2 kit at the same names in `art/hardlight/meshes/street-kit/` (metroliner b is `street-metroliner-car.glb`, c is the variant `street-metroliner-car-c.glb`); the r2 metro-look meshes moved to `street-kit/r2-metro/` (kept, kr0: old models may stay as ancient decoration). Unity still uses its own copies in `unity/Assets/Hardlight/Art/Meshes/` (`PlazaKitTable.cs`); swapping them is a Unity step (implementer, verified on kr0's PC), not done here.
