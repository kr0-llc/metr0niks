---
id: ASSET-050
name: "Street kit meshes (uplink area breakables) and State sign wording"
category: environment
status: review
owner: art-director
lore_ids: [faction.government, faction.megacorps, place.the-city]
target: mesh
size: GLB props, 4k triangles (8k vehicles)
format: glb
tool: scenario
model: "Gemini 3.1 Flash (ink refs) then Trellis 2 image-to-3D (model_trellis-2)"
credit_budget: 100
reference_images: [art/levels/megacity/canon/uplink-breakables-v1.jpg, art/levels/megacity/canon/uplink-station-v1.jpg, art/levels/megacity/canon/street-dressing-v1.jpg, art/levels/megacity/canon/security-base-v1.jpg, art/hardlight/meshes/v3/ac-unit-ref.jpg, art/hardlight/meshes/v3/dumpster-crates-ref.jpg]
reference_approved_by: kr0
canon: []
tags: [ink, environment, street, props, lamp-post, light-mast, kiosk, bollard, barricade, vending-machine, ambulance, patrol-car, metroliner, signs, propaganda, mesh, trellis, uplink, hardlight]
canon_tags: []
updated: 2026-11-16
---

## Why

Plan item 6, "District ambience and State skins: plan" on `BOARD.md` (kr0, 2026-11-13: signs in odd places, buildings without identity). The generated district needs four real street props in the ink look instead of primitives, and kr0 needs wording to mark for the State signs. The vending machine was refused by Tripo in ASSET-035 (429 cooldown) and is redone here.

## 2026-11-16 update: the uplink area street kit

The polish thread (via the coordinator, 2026-11-16, kr0's 4,000 CU top-up, about 1,100 CU for this item) replaced the four-prop list with the uplink area breakables from `design/city-planning.md` §11. Refs are cut from the ASSET-065 r2 sheets (critic-gated in `feedback/synthetic/critic/2026-11-16-asset-065-uplink-sheets.md`), meshes go to `art/hardlight/meshes/street-kit/` (README there). Parts: kiosk, megacorp vending machine (magenta panel, never crew pink `#ff4f9a`), 14 m sodium light mast, grey concrete barricade, ambulance, State patrol car, metroliner car (one car, used 3 times). Simple pivots at the base centre, no joints. Trellis 2 (45 CU) replaced Tripo (220 to 240 CU) after a side-by-side test on the ambulance; Hunyuan 3D 2.1 failed it (a flat slab). Meshes are cut to budget locally (`street-kit/fit/decimate.py`). The original look notes below still hold; the bollard and red police barricade are not in this round.


- Ink look of the v3 props (`art/hardlight/meshes/v3/`): slate concrete, gunmetal, rust and ochre; pastel neon only on the vending panel. Each prop drawn alone on white, three-quarter view. No lettering in the image: sign faces are blank panels, text is set in engine.
- Lamp post: sodium head (warm amber lamp), gunmetal post with a bracket arm. Scale: a 8 m mech stands beside it, so the post is about 9 m tall; thin silhouette, readable at game zoom.
- Bollard: short squat concrete and steel post with a scuffed ochre band; about 1 m, chunky so it reads from above.
- Police barricade: State red (government red as in `security-base-v1.jpg`) panel on a gunmetal frame, one black and yellow hazard stripe, blank plate; low and wide, about 3 m.
- Vending machine: gunmetal body, one glossy cyan and magenta megacorp panel as the single ad face (blank art, no words), a dark dispensing slot; megacorp colours stay on this panel only and never touch State red.
- Triangles about 4k each, one mesh per prop.

**Budget:** kr0 approved 1,100 CU on 2026-11-16 (decision card in "Create Juggernaut concept art and model"), charged to the 4,000 CU top-up; the field above stays at the test's 100 ceiling and `art/spend.md` holds the real rows.

The mesh reference (the ASSET-065 r2 sheet crops) was approved by kr0 on the same card.

## Look

The ink look of `art/bible.md` carried onto meshes: one baked ink texture per part (hand-drawn line and flat fills from the ASSET-065 r2 sheet), unlit-friendly material (metallic 0, roughness 1). State units in red, gunmetal, white, grey and sodium orange; the vending machine is Megacorp magenta, never crew pink `#ff4f9a`.

## Prompt

`art/prompts/ASSET-050-<name>-r1.txt` for lamp-post, bollard, police-barricade, vending-machine, built from the Look bullets and `art/bible.md`. Gemini 3.1 Flash ref first with the named reference images (the v3 refs pin the ink look), then Tripo P2: standard texture, face limit 4,000. Budget: the lead asked for at most 120 CU for the four refs plus meshes in one run of variations; the spec check caps a spec at 100 without kr0, so `credit_budget` is 100 and the last 20 CU need kr0's yes. `target` is `concept` (the four refs) until kr0 approves the refs on the Review Desk; then set `target: mesh` and `reference_approved_by: kr0` for the Tripo step. If that does not cover four Tripo jobs, run refs first and mesh the critic's keeps, then stop and ask kr0 (Tripo meshes cost about 240 CU each in ASSET-049).

## State sign wording (proposed, for kr0's marks on the Review Desk)

All wording is proposed. Rules: Chinglish per `art/style/hardlight-ink.md` ("Signs and lettering", itself proposed): English plus one Chinese-character line; State plates are cheerful-dystopian, red constructivist, the smile hides the dystopia. No real brands, no real cities, no leader named (who leads the State is an open question). Text is set in engine; image lettering is never canon. Chinese lines are for kr0 or a native reader to check.

State slogan plates, each at most 8 words in English:

| # | English | Chinese line |
| --- | --- | --- |
| 1 | Unity is mandatory | 团结是义务 |
| 2 | Smile, you are safe | 微笑，你很安全 |
| 3 | A tidy street is a happy street | 整洁街道，快乐街道 |
| 4 | Report a neighbour, earn a hug | 举报邻居，获得拥抱 |
| 5 | Safety is everyone's duty | 安全人人有责 |
| 6 | The State loves you | 国家爱你 |
| 7 | Queue calmly, live longer | 排队冷静，活得更久 |
| 8 | Many faces, one State | 万人一心 |

Shop and building sign names, by the five building kinds:

| # | Kind | English | Chinese line |
| --- | --- | --- | --- |
| 1 | Noodle shack | Lucky Noodle | 好运面馆 |
| 2 | Clinic or market | Happy Clinic, Fresh Fresh Market | 快乐诊所 / 新鲜市场 |
| 3 | Transit office | Transit Office, Please Wait | 交通办公室，请等待 |
| 4 | State annex plate | State Annex 7, Authorised Smiles Only | 国家附楼七号 |
| 5 | Megacorp tower ad (cyan and magenta section, not State red) | Sky Glow, Live Brighter | 天光，更亮生活 |
| 6 | Easter egg (noodle shack variant) | kr0 Noodle (0 pink, #ff4f9a) | 零号面 |

Open points for kr0: pick or cut slogans and names, fix the Chinese, and confirm that the pun "Authorised Smiles Only" is the right tone.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r2 test | 2026-11-16 | Trellis 2 vs Hunyuan 3D 2.1 (ambulance from ASSET-065 r1 crop) | asset_Cmzaa3U1du9mnRYwiUZmcncE, asset_aEY9hxDL7B82Vp62Rox4mfcr | 55 | Trellis kept as the method; Hunyuan a flat slab; test mesh not kept |
| r2 ref | 2026-11-16 | Gemini 3.1 flash, 1K | asset_m8qtdjEH2JTNV2pYKKWU4L46 | 13 | `art/drafts/ASSET-050/r2/metroliner-car-ref.jpg` |
| r2 meshes | 2026-11-16 | Trellis 2, 1024, refs `art/drafts/ASSET-050/r2/crops/*-1k.png` | mast asset_vBbwjiToX96tMBh4kEi62GAo, kiosk asset_A8Jc1XYjbnXYw1WUxfHSV3LL, vending asset_5fdBNmhhN6o62CqQH6ktzmkz, barricade asset_z3SZZiJD3YXdejcoHHGjNFKV, patrol car asset_xugZ8dFEL5ZkiYfaPR6h3gsj, metroliner car asset_3xBV9AUgSq72r7E2vd2Jt53y, ambulance asset_BjV9mvuEeNQ5Qv6y6THa4KQE | 315 | `art/hardlight/meshes/street-kit/street-*.glb`, preview `street-kit-preview.jpg` |

Total 383 CU of the 1,100 CU item budget.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
