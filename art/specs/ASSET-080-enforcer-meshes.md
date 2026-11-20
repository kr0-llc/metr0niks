---
id: ASSET-080
name: "Enforcer (Interceptor): part images and jointed meshes"
category: enemy
status: canon
owner: art-director
lore_ids: [enemy.enforcer, faction.government]
target: mesh
size: "8 parts, 2,000 to 12,000 tris each, 1024 textures"
format: glb
tool: scenario
model: "Gemini 3.1 Flash 1K (part images), Trellis 2 (meshes)"
credit_budget: 100
reference_images: [art/characters/enforcer/canon/turnaround-v2.jpg]
reference_approved_by: kr0
canon: [art/hardlight/meshes/enforcer/enforcer-torso.glb, art/hardlight/meshes/enforcer/enforcer-pelvis.glb, art/hardlight/meshes/enforcer/enforcer-wing.glb, art/hardlight/meshes/enforcer/enforcer-upper-arm.glb, art/hardlight/meshes/enforcer/enforcer-forearm.glb, art/hardlight/meshes/enforcer/enforcer-thigh.glb, art/hardlight/meshes/enforcer/enforcer-shin.glb, art/hardlight/meshes/enforcer/enforcer-lance.glb, art/hardlight/meshes/enforcer/enforcer-assembled.glb, art/hardlight/meshes/enforcer/enforcer.rig.json, art/hardlight/meshes/enforcer/enforcer-assembled-preview.jpg]
tags: [enforcer, interceptor, state, mech, mesh, trellis, rig, hardlight]
canon_tags: []
updated: 2026-11-20
---

## Why

kr0 picked the Interceptor as the Enforcer (ASSET-078, 2026-11-20) and approved up to 600 CU to mesh it, logged against that card in `art/spend.md` (the spec field stays at the 100 CU no-card limit, as ASSET-075 and ASSET-068 do; decision card in the thread "Concept the Enforcer enemy", 2026-11-20 03:05Z: "Yes, up to 600 CU"). Pipeline: `art/hardlight/meshes/MESH-RUNBOOK.md`, as the Riot Captain (ASSET-075).

## Look

- Matches the canon sheet `art/characters/enforcer/canon/turnaround-v2.jpg`: lean 8 m pursuit duelist, wedge head with three red eyes, swept jet wings, off-white tabard, red stun lance, claw feet.
- State palette: red on gunmetal, off-white, hazard bands, sodium orange lights; no pink or cyan.
- Ball and cup at every joint (waist, shoulders, elbows, hips, knees); wings and lance are rigid attachments.
- Natural A-pose, nothing across the body.

## Prompt

`art/prompts/ASSET-080-{torso,pelvis,wing,upper-arm,forearm,thigh,shin,lance}-r1.txt`, redraws `ASSET-080-{torso,pelvis,wing,thigh,shin}-r2.txt`. References: crops of the canon sheet (front asset_xUiBDU53sjrqfhTKhqLx8Sjv, side asset_WtiF5EMEpym4yRL6WyCQuYVr, back asset_2LphXEAtBW34kUzaL6fwAee7), saved in `art/hardlight/meshes/enforcer/crops/`.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 part images | 2026-11-20 | Gemini 3.1 Flash 1K | torso asset_5xyzBqiPPDZVhiBV8WNUuW5n, pelvis asset_9RqXSUof9poxksB44C2eAD2r, wing asset_6xBJJHkBubr7Eswtz1n3PwcE, upper arm asset_pd27iBdAvBGsDZJpoRCpEnEB, forearm asset_bJJZhP4YmLF1ayrembCTw1P5, thigh asset_a4WzZb2cyJthqCG3LUNd4T8K, shin asset_wAGVpYreHyZdiECc5W3AXXd7, lance asset_ixoPRdi3ndR8HdCsshPeqNTG | 107 | `art/drafts/ASSET-080/r1/`. Critic (`feedback/synthetic/critic/2026-11-20-asset-080-part-refs.md`): upper arm, forearm, lance pass; torso, pelvis, wing, thigh, shin fail (extra plates, a belt hole, a hinge and cut-outs, a sideways knee cup, an ankle joint) |
| r2 redraws | 2026-11-20 | Gemini 3.1 Flash 1K | torso asset_4utJa3JdbUiBFyBd5DNJQ6MT, pelvis asset_dr4VWZunrR6foMqaezezabod, wing asset_ij8UgEJEHgGi9GWXYGeFyETU, thigh asset_pYdgEQafJv2jLPvdDPmRzdBC, shin asset_ZjxVBXWjy4EznDoamX88osCy | 66 | `*-r2.png`; critic round 2: all five pass |
| m1 meshes | 2026-11-20 | Trellis 2, resolution 1024, decimationTarget 100000, texture 2048 | torso asset_9Ta5AP6RGLnHHeiAo6D7abyi, pelvis asset_1RZPRwT6yG2PiSTX8qgyqSgX, wing asset_qpN1ohfKoYmtshVdXaLFrjew, upper arm asset_Xwjad6LsBodpyCs8Cjh1G4gr, forearm asset_rZfCU1PsxkSy82dk44jLk2X3, thigh asset_xFJ4agt61TJVKgU5Zxo5ftR5, shin asset_GWDXT22kuwXLtWaJ4tqXxm2Z, lance asset_ypRj1VT8n3GQnJDLj1Gd6YcD | 360 | Decimated locally (`warden/fit/decimate_fs.py`): torso 12,000, pelvis 9,000, arms 7,000, legs 6,000, wing 3,000, lance 2,000 tris; 1024 textures (lance 512). Forearm baked orange-brown and shin blotched near-black: `enforcer/fit/retint.py` pulls warm texels to canon red. Balls resized (`elite/fit/ballscale.py`): torso waist x2.2, shoulder x1.5, elbow x0.55 |
| assembly | 2026-11-20 | Python, local (`enforcer/fit/fit.py`, `assemble.py`, `preview.py`; params `fit/assemble-params.json`) | none | 0 | `art/hardlight/meshes/enforcer/enforcer.rig.json`, `enforcer-assembled.glb`, `enforcer-assembled-preview.jpg` (canon above, mesh below); 7.99 m tall. Joint ratios (ball / cup): shoulder 0.95, elbow 1.24, hip 0.84, knee 0.83, waist 0.58 (the hips' top ring is a wide belt collar) |

Known differences from canon, for kr0's marks: the wings stand in a V above the shoulders where canon crosses them in an X behind the back; the lance blade lost its glow (Trellis made it a thin grey blade: the engine should add an emissive red); shoulders read narrower; the Trellis hips modelled no visible hip cups (the hip seats are placed under the hip block) and the side plates came out as thin rods; the shin texture is darker and blotchier than the sheet.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-20 | m1 meshes and assembly | keep | (no note; Review Desk submission sub-20261120070029-793) |

Canon as built: the 8 part meshes, the rig, the assembled model and its preview in `art/hardlight/meshes/enforcer/`. The known differences above stay open for the Unity view pass (lance glow is the engine's job).
