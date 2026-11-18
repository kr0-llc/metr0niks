---
id: ASSET-050
name: "Street kit meshes (uplink area breakables) and State sign wording"
category: environment
status: canon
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
canon: [art/levels/megacity/canon/street-kit-grime-vehicles-v1.jpg, art/levels/megacity/canon/street-kit-grime-ambulance-v1.jpg, art/levels/megacity/canon/street-kit-grime-metroliner-b-v1.jpg, art/levels/megacity/canon/street-kit-grime-metroliner-c-v1.jpg, art/levels/megacity/canon/street-kit-grime-furniture-v1.jpg, art/levels/megacity/canon/street-kit-derelict-v1.jpg, art/hardlight/meshes/street-kit/derelict/street-patrol-car-derelict.glb, art/hardlight/meshes/street-kit/derelict/street-ambulance-derelict.glb]
tags: [ink, environment, street, props, lamp-post, light-mast, kiosk, bollard, barricade, vending-machine, ambulance, patrol-car, metroliner, signs, propaganda, mesh, trellis, uplink, hardlight, grime, derelict, cyberpunk]
canon_tags:
  - "art/levels/megacity/canon/street-kit-grime-vehicles-v1.jpg | grimy future State patrol vehicle armoured hull red lamps ambulance metroliner street kit"
  - "art/levels/megacity/canon/street-kit-grime-ambulance-v1.jpg | grimy future megacorp ambulance armoured medical hull wheel pods cyan stripe street kit"
  - "art/levels/megacity/canon/street-kit-grime-metroliner-b-v1.jpg | grimy future metroliner car State transit pod bullet nose mag rail street kit"
  - "art/levels/megacity/canon/street-kit-grime-metroliner-c-v1.jpg | grimy future metroliner car State transit pod bullet nose patched plates street kit"
  - "art/levels/megacity/canon/street-kit-grime-furniture-v1.jpg | grimy future light mast kiosk vending machine barricade street kit"
  - "art/levels/megacity/canon/street-kit-derelict-v1.jpg | derelict rusted ancient patrol car ambulance metroliner hulks decoration street kit"
  - "art/hardlight/meshes/street-kit/derelict/street-patrol-car-derelict.glb | derelict rusted ancient patrol car hulk decoration mesh"
  - "art/hardlight/meshes/street-kit/derelict/street-ambulance-derelict.glb | derelict rusted ancient ambulance hulk decoration mesh"
updated: 2026-11-18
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

## 2026-11-18 r3: the grimy future (kr0's fix mark on r2)

kr0 marked r2 fix: the kit reads as a modern metro, but Metr0niks is the grimy dystopian cyberpunk future; the cars and trains look anachronistic; the existing models may stay as rusty or ancient decoration. Round r3 does both, and makes no mesh (no image-to-3D until kr0 keeps r3 refs on the Review Desk, `art/README.md`).

- **Derelict decoration (0 CU, local).** The r2 patrol car, ambulance, metroliner car, kiosk and vending machine keep their geometry; their baked ink textures are weathered by `art/drafts/ASSET-050/r3/derelict/weather.py` (faded and sun-bleached paint, rust bloom low down and in patches, vertical grime streaks, dead lamps, dark broken glass, a dead vending screen; ink lines kept). Files `art/drafts/ASSET-050/r3/derelict/street-<name>-derelict.glb`, preview `derelict-preview.jpg` (r2 above, derelict below; `render.py`). They are background hulks and dressing, not the live breakables. After the critic (`feedback/synthetic/critic/2026-11-18-asset-050-r3-grimy-refs.md`) the rust is a dark, brown, mottled oxide well away from Sodium, the metroliner hulk is weathered much heavier (faded stripe and ink, dark broken panels), and the kiosk and vending variants are retired (only bleached). Patrol car, ambulance and metroliner remain; mast and barricade have none.
- **Live breakables redesigned (2D refs).** A far-future State and megacorp street that has decayed: armoured, retrofitted, cabled, patched, rusted, rain-streaked, still in service. State pieces keep the State palette (red, gunmetal, white, grey, sodium orange; red lamps only); megacorp pieces are glossy white with cyan and megacorp magenta, never State red, never crew pink. Sign faces are blank panels for engine text. Same footprints as `design/city-planning.md` section 11 (vehicles 10 x 3 x 5 m, metroliner car 26 x 5 x 5 m, kiosk 4 x 4 x 4 m, mast 14 m; sheet scale is loose, the mesh step sets it). Prompts `art/prompts/ASSET-050-r3-vehicles.txt`, `-furniture.txt`, `-ambulance.txt`, `-metroliner.txt`. Critic picks per part: patrol vehicle `vehicles-d` (top-left), ambulance `ambulance-c` (fallback `ambulance-a`), kiosk and mast `furniture-b`, vending and barricade `furniture-d`; the metroliner car was redrawn as a sealed bullet-nosed State pod on a mag-rail shoe (critic re-check: `metroliner-b` is the pick, `-c` the fallback, `-a` retired for bogie pods and a drawn track bar) because every sheet metroliner read as an old subway car.
- **Open for kr0:** keep the r3 refs you want meshed (star them); a keep starts the Trellis step for those parts. Say whether the derelict variants should join the kit folder as decoration.

## 2026-11-18 m3: meshes from the kept r3 refs

kr0 kept six r3 images (now canon, `art/levels/megacity/canon/street-kit-grime-{vehicles,ambulance,metroliner-b,metroliner-c,furniture}-v1.jpg` and `street-kit-derelict-v1.jpg`), which is `reference_approved_by: kr0` for the mesh step. Isolated 1K refs were cut by `art/drafts/ASSET-050/r3/crops/crop.py` (one object each, neighbours and the ruler blanked, the patrol vehicle's thin whip aerial painted out, the mast's sodium glow wash removed from the paper). **Magenta tint:** before meshing, megacorp magenta on the kiosk sign, the vending screen and the ambulance marker lamps was moved from hue 305 to 335 (26 to 0 degrees from crew pink `#ff4f9a`, hue 334) onto 262 to 294 (40 to 72 degrees away), keeping value and saturation; Trellis then baked the vending screen blue-green, so `m3/fix.py` repainted those front texels to hue 280. Trellis 2 at r2 settings (resolution 1024, decimation 100k, texture 2048), fitted with `street-kit/fit/decimate.py` at r2 budgets (props 4,000, vehicles 8,000; vehicles `L10 auto+90`, metroliner `L26 auto+90`, mast `14 90`, kiosk `4 0`, vending `2.5 -90`, barricade `1.5 auto`), then `m3/fix.py` turned the kiosk (-90), vending, patrol and ambulance (180) so the front faces +Z. Drafts in `art/drafts/ASSET-069/m3/` (own spec `ASSET-069-street-kit-grime-meshes.md`, so kr0 can mark the meshes while this spec stays canon), preview `street-kit-m3-preview.jpg`; the r2 kit files are untouched. The patrol car and ambulance derelicts moved into `art/hardlight/meshes/street-kit/derelict/` as decoration (kit README).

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

| r3 derelict | 2026-11-18 | local python (`r3/derelict/weather.py`), no model | none | 0 | `art/drafts/ASSET-050/r3/derelict/street-{patrol-car,ambulance,metroliner-car,kiosk,vending}-derelict.glb`, `derelict-preview.jpg`; r2 geometry, weathered texture |
| r3 vehicles | 2026-11-18 | Gemini 3.1 flash, 2K, 4 outputs; refs canon uplink-breakables, undercity-market, security-base | asset_Ki9dBHhLmMJj1sBSqxd2F2Dx, asset_UjiQB1opnLtE42C16bmCvkzf, asset_nY2jVHCsC8bkodopPkaN5VxN, asset_pNvrf3zYb1MHEZAgmoz4gpQP | 84 | self-check kept `-b`, `-c`, `-d`; the critic kept only `r3/vehicles-d.jpg` (patrol vehicle; its ambulance and metroliner do not pass) and `-b`, `-c` moved to `_retired/` (`-b`: sedan, Humvee, van and subway car read as the present; `-c`: cyan hover glow on a State hull, van ambulance, subway car); retired at self-check `vehicles-a` (cyan and blue lamps and lavender glows on both State patrol cars: State with crew colours; an extra fourth vehicle). Watch: `-b` also redraws the r2 1990s sedan beside the new hull; ambulances in `-b`, `-c` still read as today's vans |
| r3 furniture | 2026-11-18 | Gemini 3.1 flash, 2K, 4 outputs; same refs | asset_2BPLfVUX6Tue3fxi9eLZpEpV, asset_CLVUuWex4161WdnKUnbWEAR6, asset_ZHqwjG6kcdz3msUoYBuqbuAv, asset_cBt4K98nogBTYzPpq7d5RU6V | 84 | self-check kept `-a`, `-b`, `-d`; the critic kept `r3/furniture-b.jpg` and `-d`, `-a` moved to `_retired/` (present-day shapes, nothing says future) (cabled riveted mast with red surveillance lamp and camera, patched-plate kiosk with magenta neon blank sign, barred vending machine, chevron blast barricade); retired `furniture-c` (an unasked fifth prop, a second barricade block). Watch: magenta measures hue 305 to 309, 26 to 29 degrees off crew pink (334), nearer than the 40 the hospital rule asks: tint in engine; masts are drawn short (about 2.5 kiosks, should be 3.5) |
| r3 ambulance | 2026-11-18 | Gemini 3.1 flash, 1K, 4 outputs; refs canon uplink-breakables, undercity-market, hospital | asset_BXthqLRikSujkAgfHccZkJYu, asset_F1yQc86jfFFrMPBSs95bfMxq, asset_KrXDCEA76aGLS5u4n1LEFmtU, asset_f489Qf4i3JKhbs8jauZkBf48 | 56 | redo because the sheets drew today's vans: self-check kept `-a`, `-b`, `-c`; the critic kept `r3/ambulance-c.jpg` (six wheels in sealed pods, the only non-van silhouette), `-a` stays as the fallback (watch: ordinary tyres), `-b` moved to `_retired/` (a 2020s wedge conversion with plain wheels) (wedge-nosed armoured medical hulls, wheel pods, white with cyan stripe and cross, magenta markers, no red); retired `ambulance-d` (reads as a present-day truck) |

| r3 metroliner | 2026-11-18 | Gemini 3.1 flash, 1K, 4 outputs; refs canon uplink-breakables, security-base, undercity-market; the critic's avoid list | asset_DmG5dppS8hc29fFKmnY8pGqr, asset_GcfrKBAs2eKkPnCMnJUVEtqw, asset_M4EkuKs9AYnU4AiQDrX9YQVc, asset_y4DLm8CK9RiXnbtbe4LBK3Ap | 56 | kept `r3/metroliner-a.jpg`, `-b`, `-c` (sealed bullet-nosed armoured pods, slit cyan windows, red as square panels, sodium slit markers, no wheels, mag-rail shoe, patched plates and roof cables); retired `metroliner-d` (two long thin rails drawn past both ends: not isolated, would fuse in the mesh). Watch: `-a` sits on a short rail slab at the nose (crop it); `-c` is banded white and grey, busier |
| r3 derelict 2 | 2026-11-18 | local python, no model | none | 0 | critic fixes: brown mottled rust (umber to dull brown, no orange), metroliner hulk heavier (fade 0.88, ink kept 0.62, 15% dark broken panels, 49% rust); kiosk and vending variants moved to `r3/derelict/_retired/`; preview re-rendered. Critic re-check: patrol car and ambulance hulks pass; the metroliner hulk fails (blotches read as camouflage, ink and windows lost) and moved to `r3/derelict/_retired/` (round limit reached; still shown in the preview) |
| m3 meshes | 2026-11-18 | Trellis 2, 1024, refs `art/drafts/ASSET-050/r3/crops/*-1k.png` (crops of the canon r3 refs, magenta tinted) | patrol asset_vGPb93LHszt997vpkNbiSiSW, ambulance asset_ZK5Syth5Sv7TGEVF7KPbU1MG, metroliner-b asset_7C3KmP5vujpSAiTWrJ3fYoER, metroliner-c asset_swePFop3CeUvxWumzjYKbboN, mast asset_uv1JjXupWmfGBswXGRbPUJBA, kiosk asset_79uz5LcCdCKDtFJ9tXdDTaJj, vending asset_kDEbWarwNzhAzJMKY5xk5bht, barricade asset_gdyLBbc8NQLPjWdkZutgYwxk | 360 | `art/drafts/ASSET-069/m3/street-{mast,kiosk,vending,barricade,patrol-car,ambulance,metroliner-car-b,metroliner-car-c}.glb`, preview `street-kit-m3-preview.jpg`. Self-check: no ground sheets, base-centre pivots, fronts on +Z. Mast 14.0 m tall (2.8 x 5.9 with the arm), lamp head, red lamp, camera and cable wrap survive. Kiosk 3.4 x 4.0 x 3.7, violet sign, awning kept; watch a pale unbaked patch in the shutter opening. Vending 1.7 x 2.5 x 1.4; watch the body baked lavender from the screen glow (should be gunmetal). Barricade 4.3 x 1.5 x 1.2, red band, chevrons and lifting loops kept. Patrol 6.5 x 3.9 x 10: the gimbal wheel pods make it 6.5 m wide, over the 5 m box, scale x about 0.77 in the prefab; red lamp bar and spot lamps kept. Ambulance 4.3 x 4.2 x 10, six pods, cyan stripe and cross, roof bars. Metroliner b 6.4 x 6.0 x 26 and c 6.0 x 5.8 x 26, bullet noses, red panels, slit windows; scale x and y to 5 m in the prefab |
| m3 critic fixes | 2026-11-18 | local python (`m3/fix.py critic`), no model | none | 0 | after `feedback/synthetic/critic/2026-11-18-asset-050-m3-meshes.md`: vending body repainted gunmetal (hue 212, low saturation, value x0.62; ink kept dark, violet screen untouched); kiosk shutter opening was a hole through the shell (sky showed through), closed with a 2-tri interior shadow card inside the box plus dark shadow on 6,400 opening texels (kiosk now 4,002 tris, 2 over the 4,000 budget); patrol car: 82,384 pink and magenta texels (hue 285 to 345) desaturated to gunmetal, State red untouched; preview `m3/street-kit-m3-preview.jpg` re-rendered |

Total 1,023 CU of the 1,100 CU item budget (r3: 280 CU of its 300 cap; m3: 360 CU).

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-18 | r2 | fix | this reads as metro. but metr0niks is a dystopian cyberpunk. this is the grimey future. the cars and trains look almost anachronistic. if the models already exist you can keep them and use them as like rusty decoration or ancient. |
| 2026-11-18 | r3 | keep | (no words; starred: metroliner-c.jpg, metroliner-b.jpg, derelict-preview.jpg, ambulance-c.jpg, vehicles-d.jpg, furniture-d.jpg; submission sub-20261118031838-270) |
| 2026-11-18 | r3 | keep | (no words; mark keep with the same six images: metroliner-c.jpg, metroliner-b.jpg, derelict-preview.jpg, ambulance-c.jpg, vehicles-d.jpg, furniture-d.jpg; submission sub-20261118032816-784, 2026-11-18T03:25:37Z) |
