---
id: ASSET-069
name: "Street kit grime meshes (m3, from the kept ASSET-050 r3 refs)"
category: environment
status: review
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
canon: []
tags: [ink, environment, street, props, grime, cyberpunk, light-mast, kiosk, vending-machine, barricade, patrol-car, ambulance, metroliner, mesh, trellis, uplink, hardlight]
canon_tags: []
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
| m3 | 2026-11-18 | Trellis 2, then `decimate.py` and `m3/fix.py` (incl. critic fixes) | see ASSET-050 Runs "m3 meshes" | 0 (360 booked on ASSET-050) | `art/drafts/ASSET-069/m3/street-{mast,kiosk,vending,barricade,patrol-car,ambulance,metroliner-car-b,metroliner-car-c}.glb`, preview `street-kit-m3-preview.jpg`; critic `feedback/synthetic/critic/2026-11-18-asset-050-m3-meshes.md` (vending fail, kiosk and patrol watches all fixed locally) |

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
