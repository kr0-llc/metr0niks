---
id: ASSET-102
name: Undercity kitbash import (kr0's district kitbash, re-signed and recoloured)
category: level
status: canon
owner: tech-artist
lore_ids: [place.the-city, faction.crew, faction.government]
target: mesh
size: "14 GLBs (47.2 MB), 15 kit meshes (0.6 MB), 14 source blends (19.4 MB)"
format: glb
tool: hand
model: "hand import: Blender 5.3 headless, art/hardlight/kit/kitbash/blender/resign.py; Unity 6.6 glTFast 6.20; 0 CU"
credit_budget: 0
reference_images: [art/levels/megacity/canon/undercity-sign-kit-v1.jpg, art/levels/megacity/canon/undercity-fight-street-v1.jpg]
reference_approved_by: kr0
canon: [unity/Assets/Hardlight/Art/Kitbash/cyberpunk_city_master/cyberpunk_city_master.glb, unity/Assets/Hardlight/Art/Kitbash/cyberpunk_tower/cyberpunk_tower.glb, unity/Assets/Hardlight/Art/Kitbash/pack_01_modular_buildings/pack_01_modular_buildings.glb, unity/Assets/Hardlight/Art/Kitbash/pack_02_mega_skyline/pack_02_mega_skyline.glb, unity/Assets/Hardlight/Art/Kitbash/pack_03_highways/pack_03_highways.glb, unity/Assets/Hardlight/Art/Kitbash/pack_04_roads_skywalks/pack_04_roads_skywalks.glb, unity/Assets/Hardlight/Art/Kitbash/pack_05_neon_signage/pack_05_neon_signage.glb, unity/Assets/Hardlight/Art/Kitbash/pack_06_set_dressing_garbage/pack_06_set_dressing_garbage.glb, unity/Assets/Hardlight/Art/Kitbash/pack_07_tokyo_shanty_buildings/pack_07_tokyo_shanty_buildings.glb, unity/Assets/Hardlight/Art/Kitbash/pack_08_retro_megablocks/pack_08_retro_megablocks.glb, unity/Assets/Hardlight/Art/Kitbash/pack_09_hvac_piping_arrays/pack_09_hvac_piping_arrays.glb, unity/Assets/Hardlight/Art/Kitbash/pack_10_barriers_kegs/pack_10_barriers_kegs.glb, unity/Assets/Hardlight/Art/Kitbash/pack_11_kowloon_favela/pack_11_kowloon_favela.glb, unity/Assets/Hardlight/Art/Kitbash/pack_12_hospital_propaganda/pack_12_hospital_propaganda.glb]
tags: [undercity, kitbash, import, glb, roof-clutter, water-tank, roof-shack, antenna, dish, stall, signs, glyphs, pictograms, flat, cel, hardlight]
canon_tags:
  - "unity/Assets/Hardlight/Art/Kitbash/cyberpunk_city_master/cyberpunk_city_master.glb | undercity kitbash cyberpunk city master flat cel glyph signage"
  - "unity/Assets/Hardlight/Art/Kitbash/cyberpunk_tower/cyberpunk_tower.glb | undercity kitbash cyberpunk tower flat cel glyph signage"
  - "unity/Assets/Hardlight/Art/Kitbash/pack_01_modular_buildings/pack_01_modular_buildings.glb | undercity kitbash pack 01 modular buildings flat cel glyph signage"
  - "unity/Assets/Hardlight/Art/Kitbash/pack_02_mega_skyline/pack_02_mega_skyline.glb | undercity kitbash pack 02 mega skyline flat cel glyph signage"
  - "unity/Assets/Hardlight/Art/Kitbash/pack_03_highways/pack_03_highways.glb | undercity kitbash pack 03 highways flat cel glyph signage"
  - "unity/Assets/Hardlight/Art/Kitbash/pack_04_roads_skywalks/pack_04_roads_skywalks.glb | undercity kitbash pack 04 roads skywalks flat cel glyph signage"
  - "unity/Assets/Hardlight/Art/Kitbash/pack_05_neon_signage/pack_05_neon_signage.glb | undercity kitbash pack 05 neon signage flat cel glyph signage"
  - "unity/Assets/Hardlight/Art/Kitbash/pack_06_set_dressing_garbage/pack_06_set_dressing_garbage.glb | undercity kitbash pack 06 set dressing garbage flat cel glyph signage"
  - "unity/Assets/Hardlight/Art/Kitbash/pack_07_tokyo_shanty_buildings/pack_07_tokyo_shanty_buildings.glb | undercity kitbash pack 07 tokyo shanty buildings flat cel glyph signage"
  - "unity/Assets/Hardlight/Art/Kitbash/pack_08_retro_megablocks/pack_08_retro_megablocks.glb | undercity kitbash pack 08 retro megablocks flat cel glyph signage"
  - "unity/Assets/Hardlight/Art/Kitbash/pack_09_hvac_piping_arrays/pack_09_hvac_piping_arrays.glb | undercity kitbash pack 09 hvac piping arrays flat cel glyph signage"
  - "unity/Assets/Hardlight/Art/Kitbash/pack_10_barriers_kegs/pack_10_barriers_kegs.glb | undercity kitbash pack 10 barriers kegs flat cel glyph signage"
  - "unity/Assets/Hardlight/Art/Kitbash/pack_11_kowloon_favela/pack_11_kowloon_favela.glb | undercity kitbash pack 11 kowloon favela flat cel glyph signage"
  - "unity/Assets/Hardlight/Art/Kitbash/pack_12_hospital_propaganda/pack_12_hospital_propaganda.glb | undercity kitbash pack 12 hospital propaganda flat cel glyph signage"
updated: 2026-11-22
---

## Why

kr0's district kitbash (made by another agent of kr0's, handed off at `~/.gemini/antigravity/worktrees/kr0-home/character_quality_architecture/comfyui/output/cyberpunk_kitbash_handoff/`, read only) into Metr0niks: the Undercity swap table `UndercityDressing.Kit` gets real roof clutter and stall goods, and every pack is on hand, in our look, for the generator's building types later.

**Provenance (kr0, 2026-11-22, project thread):** "the pieces were inspired by bigmediumsmall but are originals. we do need to change the signage. use them and update them as required." kr0 confirmed the pieces as original works inspired by BigMediumSmall; the signage was replaced on kr0's instruction, and then "make edits directly in blender as you need." Every change is made by `resign.py` on copies of the handoff's blends; the handoff stays untouched.

## Look

- Our flat/cel look (kr0 accepted flat/cel for the Undercity): the kit's ~70 PBR materials become our palette as **vertex colour** (linear `COLOR_0`), on **three** materials: `KB_Lit` and `KB_Glass` (HlInkLit, vertex colour) and `KB_Glow` (HlInkLit, emission from the vertex hue). Ink outlines come from the game's ink pass as for any mesh.
- **Palette** (`SWATCH` in `resign.py`): concrete greys `6a6a80` `8d90a8` `7a7f9c` `3b4048`, steel ink `2c2d42`, rust `7a5a48`, olive `4f6a64` `3e5450` `5f8c76`, blue-greys `6f7da0` `5f6688` `4b4e6c`, ochre `c8a878`, terracotta `a8786f` `b07a52`, cream `cfc4ad`, lavender `9a8fb0`. Hazard red becomes terracotta: **red stays the State's** (`e0283c` only on `Mat_State_GovRed` and `Mat_Neon_State_Red`, sodium `ff9a2e` only on `Mat_Sodium_Orange`).
- **Neon on our colour roles:** amber `ffb03a` food, cyan `38e1ff` repair (cyan and blue tubes), lime `b6f23a` salvage, violet `a46bff` bar (purple and the kit's generic pink tubes), white `f2eeff` bar, warm `ffd08a` lit windows; **crew pink `ff4f9a` only on Krew pieces** (`Mat_Krew_BrandPink`). The `kr0` sign keeps its white `kr` and its pink slashed `0`.
- **Megacorp magenta (proposal for kr0, not used):** the kit's `Mat_Corp_Magenta` `#e23dd0` marks the Megacorp (hospital, ad boards). Our palette has no Megacorp colour yet; it is mapped to our bar violet `a46bff` until kr0 decides. Proposed wording for the art director: "Megacorp magenta `#e23dd0`, for Megacorp faces only (the hospital, corporate ads), never on the State or the Krew." The hospital (`pack_12` `Hospital_*`) stays out of the Undercity for now.
- **Signs are ours:** no BigMediumSmall word anywhere. **Re-signed 2026-11-22 (run r2, ASSET-101 r2):** kr0 marked the invented glyph script fix ("I rather have Chinese or English words"), so every sign face now carries a real word from the Undercity sign list (`content/text/_proposed/2026-11-22-undercity-sign-words.json`, by the face's colour role: food or market words on amber, repair or clinic on cyan, repair or pawn on lime, bar or hotel on violet and white, crew on pink), set from the same Noto Sans CJK HK Bold outlines the game draws (`Runtime/Resources/Undercity/sign-words.json`, baked by `blender/sign_font.py`): Chinese top to bottom on a tall face, English or Chinese across a wide one, Chinese over English on a squarish one; unflagged words only; `kr0` (pink slashed 0) only on the crew board; the State boards keep their pictogram and carry no words (the list has no State slogans). The words are flat faces added after the coplanar merge and decimation. r1 had the ASSET-101 glyph script instead. Our pictograms stay (wrench, bowl, chip, eye, cog after the ASSET-100 sign kit; a **bar mug** of ours where the martini glass was: the canon kit has no bar pictogram and a stemmed glass is what we replaced), drawn as 3.5 cm tubes in the shop's colour role on the same plane, on a dark plate where the letters stood on an open grid.
- Our collision truth is the voxel grid (TDD-D52): the kit's `UCX_` hulls are dropped on export and the UCX postprocessor (kept from the handoff, scoped to `Art/Kitbash/`) is unused by the game.

## Prompt

None: no model. The script is the record: `art/hardlight/kit/kitbash/blender/resign.py` (rules `SIGNS`, `REFS` functions, `SWATCH`, `KIT`), run by `art/hardlight/kit/kitbash/blender/run_all.sh`; per-pack reports in `art/hardlight/kit/kitbash/report/<pack>.json`. Deterministic (two runs, same bytes).

## Packs

All 14 bundles imported (the first brief skipped pack_01, pack_02, pack_05, the tower and the master city; kr0's scope change brought them in with the signage replaced). The master city is a preview prefab in the lab scene only, never the level. GLBs carry normals and `COLOR_0`, no UVs; triangles after coplanar merging (limited dissolve, 1 degree, by material) and a collapse budget on small dense props (largest side under 3 m: 700; under 6 m: 1500; hazard drums 1400; the Kowloon walled block 30,000). Packs 01, 02, 05, 07, 12 and the tower grow a little where our sign faces and roof dressing add geometry.

| Pack | Triangles before | Triangles after | Source GLB bytes | Our GLB bytes |
| --- | --- | --- | --- | --- |
| `cyberpunk_city_master` | 302254 | 261048 | 27221844 | 19023184 |
| `cyberpunk_tower` | 13084 | 11651 | 1066472 | 751060 |
| `pack_01_modular_buildings` | 24184 | 25664 | 2167988 | 1742464 |
| `pack_02_mega_skyline` | 23576 | 25397 | 2082876 | 1741740 |
| `pack_03_highways` | 65672 | 65068 | 5958172 | 4448788 |
| `pack_04_roads_skywalks` | 21708 | 21546 | 1999260 | 1503028 |
| `pack_05_neon_signage` | 48896 | 31782 | 4760748 | 2371976 |
| `pack_06_set_dressing_garbage` | 22140 | 20052 | 2104456 | 1508148 |
| `pack_07_tokyo_shanty_buildings` | 26768 | 25255 | 2441316 | 1695904 |
| `pack_08_retro_megablocks` | 26508 | 26499 | 2363156 | 1794864 |
| `pack_09_hvac_piping_arrays` | 45688 | 30278 | 4159572 | 2443532 |
| `pack_10_barriers_kegs` | 39118 | 22771 | 3298108 | 1770124 |
| `pack_11_kowloon_favela` | 70572 | 54000 | 6254876 | 4228584 |
| `pack_12_hospital_propaganda` | 33356 | 29430 | 3135720 | 2223848 |
| **total** | **763524** | **650441** | **69014564** | **47247244** |

Previews: 27 handoff renders as JPG (quality 85) in `art/hardlight/kit/kitbash/previews/` (2.0 MB); they show the source, BMS-style lettering included.

## Signage replaced

Lettering and emblems found by connected islands of the listed materials, small against the sign face, inside a region of it (`SIGNS` in `resign.py`); islands within a gap merge into one sign face. Letters shared their material with frames and tubes on nearly every sign, so no sub-mesh could simply be dropped; signs that needed a **region** (the Blender form of a cut box) as well as materials: the hero megablock (UTGL panel), IMPLANT (its bottom plate, letters cut out of the white neon), MARKET 24, TEK (the flag), the Pawn shield (two regions), both drones (the ad band), Blue Chevron (CYR only), the Vertical Marquee (MAR only), the Tokyo bicycle shop (fascia and blade), the Kowloon tarp stall (its board), the State boards (inside the frame). The Tokyo and Kowloon kanji boards use a three-island minimum per cluster (a script is several strokes, a lamp is one). **How "no readable letters" was checked:** by eye, on front renders of every piece of every pack before and after (lettering marked red in a dry run, then the exported GLBs in vertex colour); the geometry has no automatic reader for letters. What is automatic: `resign.py` runs each piece's sign rules again on the edited piece and writes the lettering they still find as `lettering_left` in `report/<pack>.json` (0 in every pack), which `HardlightKitbashTests` pins at 0; it guards the rules against a regression, not against lettering no rule names. Kept as they were: the kr0 sign, the abstract medallions, labyrinth and arrow signs, the Megacorp ad boards (no letters), the Krew fist murals and the CyberClinic and VR signs (pictures). The State propaganda boards' faces became a cream pictogram with no words since r2 (r1: cream glyph runs; the hacked one now says `kr0` in Krew pink with the slashed 0); the game has its own propaganda kit (`Runtime/Dressing/Billboards*`), so kr0 may drop or keep these.

| Pack | Old name | New name | Lettering faces removed | Our sign faces |
| --- | --- | --- | --- | --- |
| cyberpunk_city_master | `City_Hero_UTGL_Megablock` | `City_Hero_Stack_Megablock` | 456 | repair #38e1ff + chip, 電焊; repair #38e1ff + chip, PARTS; repair #38e1ff + chip, 電焊 |
| cyberpunk_city_master | `City_Kowloon_FrontStall` | `City_Kowloon_FrontStall` | 152 | food #ffb03a, 檔口 |
| cyberpunk_city_master | `City_Kowloon_Hero_Compound` | `City_Kowloon_Hero_Compound` | 3708 | kept colour #a46bff, 床位; kept colour #a46bff, 酒; kept colour #38e1ff, 急救; kept colour #38e1ff, 電器; kept colour #38e1ff, 診所; kept colour #ffb03a, 百貨; kept colour #a46bff, 通宵; ... |
| cyberpunk_city_master | `City_Prop_State_Eye_Unity_Roof` | `City_Prop_State_Eye_Unity_Roof` | 666 | cream #efe6d2 + eye, no words |
| cyberpunk_city_master | `City_Prop_State_Feeds_All` | `City_Prop_State_Feeds_All` | 30 | cream #efe6d2 + bowl, no words |
| cyberpunk_city_master | `City_Prop_State_Gear_Heart_Overpass` | `City_Prop_State_Gear_Heart_Overpass` | 960 | cream #efe6d2 + cog, no words |
| cyberpunk_city_master | `City_Prop_State_Hacked_NotOurs` | `City_Prop_State_Hacked_NotOurs` | 22 | crew #ff4f9a, kr0 |
| cyberpunk_city_master | `City_Prop_State_Labor_Glory` | `City_Prop_State_Labor_Glory` | 544 | cream #efe6d2 + wrench, no words |
| cyberpunk_city_master | `City_Prop_State_Officer_Drones` | `City_Prop_State_Officer_Drones` | 44 | cream #efe6d2 + eye, no words; cream #efe6d2 + eye, no words |
| cyberpunk_city_master | `City_Tokyo_BicycleShop` | `City_Tokyo_BicycleShop` | 290 | repair #38e1ff, 修理; repair #38e1ff, WELDING; repair #38e1ff, 零件 |
| cyberpunk_city_master | `City_Tokyo_RamenShop` | `City_Tokyo_RamenShop` | 468 | food #ffb03a, CONGEE; food #ffb03a, 雜貨; food #ffb03a, 茶 |
| cyberpunk_city_master | `City_Tokyo_TwinTankDiner` | `City_Tokyo_TwinTankDiner` | 158 | food #ffb03a, 小食 |
| cyberpunk_city_master | `City_Tokyo_YellowArchTower` | `City_Tokyo_YellowArchTower` | 158 | repair #38e1ff, 電線 |
| cyberpunk_city_master | `Drone_BSTN_Turnpike.001` | `Drone_Ad_Band_A.001` | 544 | food #ffb03a, RICE |
| cyberpunk_city_master | `Drone_XEKDO_Beacon.001` | `Drone_Ad_Band_B.001` | 576 | repair #38e1ff, X-RAY |
| cyberpunk_city_master | `Mega_01_Cantilever_Arcology.001` | `Mega_01_Cantilever_Arcology.001` | 0 |  |
| cyberpunk_city_master | `Mega_02_Split_Monolith.001` | `Mega_02_Split_Monolith.001` | 0 |  |
| cyberpunk_city_master | `Sign_22_STAR_Vertical.001` | `Sign_Bar_Stack_Vertical.001` | 878 | bar #a46bff + bar, 乾杯 |
| cyberpunk_city_master | `Sign_Blue_Chevron_Stack.001` | `Sign_Blue_Chevron_Stack.001` | 376 | repair #38e1ff, 電焊 |
| cyberpunk_city_master | `Sign_Cyber_Kanji_Vertical_Green.001` | `Sign_Cyber_Kanji_Vertical_Green.001` | 176 | salvage #b6f23a, 電線; salvage #b6f23a, 收購 |
| cyberpunk_city_master | `Sign_IMPLANT_Clinic.001` | `Sign_Repair_Clinic.001` | 408 | repair #38e1ff + chip, 醫生 |
| cyberpunk_city_master | `Sign_MARKET_24_Horizontal.001` | `Sign_Food_Market_Wide.001` | 2484 | food #ffb03a + bowl, 麵 |
| cyberpunk_city_master | `Sign_OMNI_Bar.001` | `Sign_OMNI_Bar.001` | 1092 | bar #a46bff + eye, 通宵; bar #a46bff + eye, 夜總會 |
| cyberpunk_city_master | `Sign_Pawn_Shield.001` | `Sign_Pawn_Shield.001` | 244 | salvage #b6f23a + eye, no words; salvage #b6f23a, 二手 / SECONDHAND |
| cyberpunk_city_master | `Sign_S1B_Square.001` | `Sign_Salvage_Square.001` | 1144 | salvage #b6f23a + wrench, no words |
| cyberpunk_city_master | `Sign_TEK_Circle.001` | `Sign_Repair_Cog.001` | 96 | repair #38e1ff + cog, no words |
| pack_01_modular_buildings | `Hero_UTGL_Megablock` | `Hero_Stack_Megablock` | 456 | repair #38e1ff + chip, 零件; repair #38e1ff + chip, EYES; repair #38e1ff + chip, 醫生 |
| pack_02_mega_skyline | `Drone_BSTN_Turnpike` | `Drone_Ad_Band_A` | 544 | food #ffb03a, 批發 |
| pack_02_mega_skyline | `Drone_XEKDO_Beacon` | `Drone_Ad_Band_B` | 576 | repair #38e1ff, 急救 |
| pack_02_mega_skyline | `Mega_01_Cantilever_Arcology` | `Mega_01_Cantilever_Arcology` | 0 |  |
| pack_02_mega_skyline | `Mega_02_Split_Monolith` | `Mega_02_Split_Monolith` | 0 |  |
| pack_05_neon_signage | `Sign_22_STAR_Vertical` | `Sign_Bar_Stack_Vertical` | 878 | bar #a46bff + bar, 啤酒 |
| pack_05_neon_signage | `Sign_Blue_Chevron_Stack` | `Sign_Blue_Chevron_Stack` | 360 | repair #38e1ff, 醫生 |
| pack_05_neon_signage | `Sign_Cyber_Kanji_Vertical_Green` | `Sign_Cyber_Kanji_Vertical_Green` | 176 | salvage #b6f23a, 電焊; salvage #b6f23a, 二手; salvage #b6f23a, 廢鐵 |
| pack_05_neon_signage | `Sign_IMPLANT_Clinic` | `Sign_Repair_Clinic` | 408 | repair #38e1ff + chip, 中藥 |
| pack_05_neon_signage | `Sign_MARKET_24_Horizontal` | `Sign_Food_Market_Wide` | 2484 | food #ffb03a + bowl, 夜市 |
| pack_05_neon_signage | `Sign_Martini_Lounge` | `Sign_Bar_Lounge` | 880 | bar #a46bff + bar, no words; bar #a46bff + bar, no words |
| pack_05_neon_signage | `Sign_OMNI_Bar` | `Sign_OMNI_Bar` | 1092 | bar #a46bff + eye, 浴室; bar #a46bff + eye, 床位 |
| pack_05_neon_signage | `Sign_Pawn_Shield` | `Sign_Pawn_Shield` | 244 | salvage #b6f23a + eye, no words; salvage #b6f23a, 零件 / PARTS |
| pack_05_neon_signage | `Sign_Pill_Orange_Blue` | `Sign_Pill_Orange_Blue` | 1280 | food #ffb03a, 湯 |
| pack_05_neon_signage | `Sign_S1B_Square` | `Sign_Salvage_Square` | 1144 | salvage #b6f23a + wrench, no words |
| pack_05_neon_signage | `Sign_TEK_Circle` | `Sign_Repair_Cog` | 96 | repair #38e1ff + cog, no words |
| pack_05_neon_signage | `Sign_UTGL_Wide` | `Sign_Bar_Wide` | 1056 | barwhite #f2eeff, 乾杯 |
| pack_05_neon_signage | `Sign_Vertical_Marquee_Blue` | `Sign_Vertical_Marquee_Blue` | 400 | repair #38e1ff, 中藥 |
| pack_05_neon_signage | `Sign_Vertical_Tube_Green` | `Sign_Vertical_Tube_Green` | 184 | salvage #b6f23a, 二手 |
| pack_07_tokyo_shanty_buildings | `Tokyo_01_Bicycle_Shop` | `Tokyo_01_Bicycle_Shop` | 290 | repair #38e1ff, 廢鐵; repair #38e1ff, 電線; repair #38e1ff, X光 |
| pack_07_tokyo_shanty_buildings | `Tokyo_02_Yellow_Arch_Tower` | `Tokyo_02_Yellow_Arch_Tower` | 158 | repair #38e1ff, PHARMACY |
| pack_07_tokyo_shanty_buildings | `Tokyo_03_Purple_Corner_Shop` | `Tokyo_03_Purple_Corner_Shop` | 182 | food #ffb03a, SOUP |
| pack_07_tokyo_shanty_buildings | `Tokyo_04_Twin_Tank_Diner` | `Tokyo_04_Twin_Tank_Diner` | 158 | food #ffb03a, MARKET |
| pack_07_tokyo_shanty_buildings | `Tokyo_05_Stairway_Alley_Block` | `Tokyo_05_Stairway_Alley_Block` | 182 | bar #a46bff, BAR |
| pack_07_tokyo_shanty_buildings | `Tokyo_07_Tall_Olive_Tenement` | `Tokyo_07_Tall_Olive_Tenement` | 316 | salvage #b6f23a, 零件 |
| pack_07_tokyo_shanty_buildings | `Tokyo_08_Narrow_Ramen_Shop` | `Tokyo_08_Narrow_Ramen_Shop` | 468 | food #ffb03a, 口糧; food #ffb03a, 批發; food #ffb03a, 小食 |
| pack_11_kowloon_favela | `Kowloon_Hero_Walled_Block` | `Kowloon_Hero_Walled_Block` | 3708 | kept colour #a46bff, 膠囊旅館; kept colour #a46bff, 酒吧; kept colour #38e1ff, 電焊; kept colour #38e1ff, 修理; kept colour #38e1ff, 廢鐵; kept colour #ffb03a, 雨傘; kept colour #a46bff, 客滿; ... |
| pack_11_kowloon_favela | `Kowloon_Illegal_Sign_Cluster` | `Kowloon_Illegal_Sign_Cluster` | 594 | kept colour #38e1ff, 電焊 / WELDING; kept colour #38e1ff, 零件 / PARTS; kept colour #a46bff, 酒 / LIQUOR; kept colour #a46bff, 夜總會; kept colour #38e1ff, 藥房 / PHARMACY; kept colour #a46bff, 乾杯 / CHEERS; kept colour #38e1ff, 牙科 / DENTIST; ... |
| pack_11_kowloon_favela | `Kowloon_Shack_Tarp_Stall` | `Kowloon_Shack_Tarp_Stall` | 152 | food #ffb03a, 小食 |
| pack_12_hospital_propaganda | `Prop_State_Eye_Unity` | `Prop_State_Eye_Unity` | 666 | cream #efe6d2 + eye, no words |
| pack_12_hospital_propaganda | `Prop_State_Feeds_All` | `Prop_State_Feeds_All` | 24 | cream #efe6d2 + bowl, no words |
| pack_12_hospital_propaganda | `Prop_State_Gear_Heart` | `Prop_State_Gear_Heart` | 960 | cream #efe6d2 + cog, no words |
| pack_12_hospital_propaganda | `Prop_State_Labor_Glory` | `Prop_State_Labor_Glory` | 538 | cream #efe6d2 + wrench, no words |
| pack_12_hospital_propaganda | `Prop_State_Officer_Drones` | `Prop_State_Officer_Drones` | 38 | cream #efe6d2 + eye, no words |
| pack_12_hospital_propaganda | `Prop_State_ReEducation_Hacked` | `Prop_State_ReEducation_Hacked` | 16 | crew #ff4f9a, kr0 |

Renamed (every name with a sign word; the test pins none left): `Hero_UTGL_Megablock` to `Hero_Stack_Megablock`, `Sign_22_STAR_Vertical` to `Sign_Bar_Stack_Vertical`, `Sign_IMPLANT_Clinic` to `Sign_Repair_Clinic`, `Sign_MARKET_24_Horizontal` to `Sign_Food_Market_Wide`, `Sign_Martini_Lounge` to `Sign_Bar_Lounge`, `Sign_S1B_Square` to `Sign_Salvage_Square`, `Sign_TEK_Circle` to `Sign_Repair_Cog`, `Sign_UTGL_Wide` to `Sign_Bar_Wide`, `Drone_BSTN_Turnpike` to `Drone_Ad_Band_A`, `Drone_XEKDO_Beacon` to `Drone_Ad_Band_B`; in the master city also `City_Barrels_UTGL`, `City_Cardboard_UTGL`, `City_Dumpster_UTGLAlley`, `Roof_Crane_UTGL`, `Roof_HVAC_UTGL` to `...Stack...`, and the `.001` copies of the above.

**State slogan boards dropped (kr0's pick, 2026-11-22).** Our own propaganda kit (`Billboards`, `BoardRefs`, ASSET-042) covers the State's boards, so the six `Prop_State_*` pieces above, and the master city's six `City_Prop_State_*` copies, are not in the Unity prefabs or the preview scene. `KitbashNames.Dropped` names them and `KitbashBuilder` removes them from every prefab it builds (and `DropStatePieces`, run once in batchmode, took them out of the built prefabs in place; the preview scene holds prefab instances, so it follows). The GLBs and `resign.py` are unchanged (the boards stay in the source export; dropping them in the builder was the smaller change); `HardlightKitbashTests.NoKitbashPrefabOrPreviewScene_CarriesAStateSloganBoard` holds it.

## Reference-matched buildings

Each now reads as ours: our signage and palette, plus a changed sign layout and roof dressing. The pack_02 "reference e093751d" tower is not named in the files, so both megastructures were changed. The master city's copies get the same changes.

- **`Hero_Stack_Megablock`** (pack_01, was `Hero_UTGL_Megablock`): UTGL letters gone, our repair-cyan chip plate and glyphs on that panel; the round pink emblem and the cocktail glass inside it removed; a new **sign stack** of three 2.2 m plates (bowl food, wrench repair, cog crew pink) down the left corner of the front, where the reference has none; a new 9 x 2.4 m bar-violet **roof frame** over the right half of the roof front; the roof antennas and masts removed and our roof dressing added: water tank and dish cluster (pack 11) on the left roof, a comms mast (pack 06) at the back right.
- **`Mega_01_Cantilever_Arcology`** (pack_02): the red roof beacons removed (red is the State's only), the roof masts removed; a 14 m repair-cyan roof frame on the front of the top roof, a 13 m violet blade with the eye down the front at 30 m, our twin water tank and a comms mast on the back of the roof.
- **`Mega_02_Split_Monolith`** (pack_02): the same removals; a 12 m amber roof frame, a 13 m lime blade with the wrench at 30 m, our roof shack and tank skid on the back of the roof.
- **`cyberpunk_tower`**: the steel scaffold cage, the crane pipe and antennas removed from the roof; the four small shop panels replaced by a 1.2 x 4.4 m food blade high on the right of the front and a 3 x 1 m repair stall box over the left shop; our twin water tank (0.7 scale) and a comms mast where the cage stood, a 3.2 m violet roof frame on the penthouse front.

## Undercity kit (UndercityDressing.Kit)

`resign.py` exports one GLB per entry to `unity/Assets/Hardlight/Art/Meshes/UndercityKit/` (one mesh, our palette in vertex colour, glow faces as unlit dark tubes since it merges into the lit dressing mesh, centred on its box, +z out of the wall); `HlMeshRefs` holds them as `uc-kit-<Shape>-<n>`; `UndercityKitbash.Sync` fills the table before each build when `look uckit` is on (default) and the district is the Undercity. Budget: counters 300 triangles (about 130 stalls a district), roof clutter 600. A roof shack whose long side lies across its footprint turns a quarter instead of stretching. Awnings stay procedural (no awning-only mesh in any pack); signs stay ours (ASSET-101).

| Mesh | Shape, variant | Kit pieces (pack) | Size x, y, z (m) | Triangles before / after | Bytes |
| --- | --- | --- | --- | --- | --- |
| `uc-kit-Antenna-0` | Antenna 0 | `Machinery_Comms_Tower_A` | 1.92 x 6.65 x 1.64 | 480 / 460 | 30816 |
| `uc-kit-Antenna-1` | Antenna 1 | `Machinery_Comms_Tower_B` | 2.1 x 7.25 x 1.9 | 720 / 600 | 46616 |
| `uc-kit-Counter-0` | Counter 0 | `Cardboard_Cluster_Stacked`, `Cardboard_Cluster_MixedPallet`, `Cardboard_Cluster_Crushed` | 3.84 x 1.08 x 1.03 | 688 / 300 | 28064 |
| `uc-kit-Counter-1` | Counter 1 | `Barrel_Pair_RustHazard`, `Cardboard_Cluster_Stacked` | 2.84 x 0.94 x 0.78 | 1296 / 295 | 30312 |
| `uc-kit-Dish-0` | Dish 0 | `Kowloon_Dish_Cluster` | 2.21 x 3.34 x 1.15 | 396 / 396 | 29656 |
| `uc-kit-Dish-1` | Dish 1 | `AC_Condenser_Twin_Stacked_E`, `AC_Condenser_Monolith_Service_G` | 1.54 x 2.25 x 1.84 | 3184 / 547 | 55372 |
| `uc-kit-Dish-2` | Dish 2 | `Machinery_Chiller_Louver_A` | 2.6 x 2.05 x 2.2 | 252 / 252 | 18808 |
| `uc-kit-Dish-3` | Dish 3 | `Kowloon_Solar_Patch_Rack` | 2.7 x 1.99 x 1.9 | 228 / 228 | 16556 |
| `uc-kit-RoofShack-0` | RoofShack 0 | `Kowloon_Shack_Roof_Penthouse` | 5.01 x 4.15 x 3.64 | 856 / 600 | 49904 |
| `uc-kit-RoofShack-1` | RoofShack 1 | `Kowloon_Shack_Corrugated_2x4` | 4.36 x 3.5 x 3.5 | 1144 / 600 | 53040 |
| `uc-kit-RoofShack-2` | RoofShack 2 | `Kowloon_Shack_Corner_Bay` | 4.85 x 4.28 x 5.47 | 1468 / 600 | 58928 |
| `uc-kit-WaterTank-0` | WaterTank 0 | `Machinery_Tank_Skid_A` | 3.48 x 4.83 x 2.68 | 1120 / 600 | 53812 |
| `uc-kit-WaterTank-1` | WaterTank 1 | `Kowloon_WaterTank_Rust_Barrel` | 1.32 x 2.88 x 1.47 | 512 / 512 | 34208 |
| `uc-kit-WaterTank-2` | WaterTank 2 | `Kowloon_WaterTank_Blue_Twin` | 2.95 x 4.3 x 1.72 | 1060 / 592 | 51300 |
| `uc-kit-WaterTank-3` | WaterTank 3 | `Machinery_Tank_Skid_B` | 3.24 x 3.48 x 2.4 | 652 / 600 | 44016 |

## Pieces for the generator's building types (later sub-slice; nothing wired)

- **Tenement:** `Tokyo_07_Tall_Olive_Tenement`, `Tokyo_05_Stairway_Alley_Block`, `Tokyo_02_Yellow_Arch_Tower`, `Kowloon_Shack_Twin_Stack`, `Retro_Skyscraper_Olive_A`, `Retro_Bridged_Alley_Block_A`, the pack_01 pods (`KitA_Pod_*`, `KitB_Pod_*`) and storefront bays (`KitA_Storefront_Bay_A..C`) as base and middle courses, `Kowloon_AC_Wall_Cluster` and pack 09 `Wall_Conduit_*` and `AC_Condenser_*` as wall clutter.
- **Stack (Kowloon fused stack):** `Kowloon_Hero_Walled_Block` (hero piece), `Kowloon_Shack_Concrete_Shaft`, `Kowloon_Shack_Cantilever_Cage`, `Kowloon_Shack_Bridge_Pod`, `Kowloon_Shack_Corner_Bay`, `Kowloon_Catwalk_4m` and `_8m`, `Kowloon_Stair_ZigZag_Flight`, `Kowloon_Pipe_Ladder_Riser`, `Kowloon_Cable_Web_Span`, `Kowloon_Laundry_Cage`, `Kowloon_Alley_Gate_Arch`, the `cyberpunk_tower` parts.
- **Terrace (favela terrace):** `Kowloon_Shack_Corrugated_2x4`, `Kowloon_Shack_Roof_Penthouse`, `Kowloon_Shack_Tarp_Stall`, `Kowloon_Street_Cart_Stall`, `Kowloon_Solar_Patch_Rack`, `Kowloon_WaterTank_*`, the Tokyo shopfronts (`Tokyo_01`, `03`, `04`, `06`, `08`) for its street edge, pack 06 `Kiosk_Street_Noodle_Stall`.
- **Street props (StreetProps, later):** pack 10 barriers, bollards, kegs, gas cylinders and drums; pack 06 trash, cardboard, dumpsters, poles; pack 04 gantries and the subway entrance.
- **Skyline and outskirts:** pack 02 `BG_*`, pack 08 megablocks, pack 03 highways; the hospital and State monuments (pack 12) wait for kr0's Megacorp and State calls.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-22 | Blender 5.3 `resign.py`; Unity glTFast 6.20, `KitbashBuilder` | `unity/Assets/Hardlight/Art/Kitbash/<pack>/<pack>.glb`, `Art/Meshes/UndercityKit/uc-kit-*.glb`, `Art/Kitbash/Prefabs/*.prefab`, `Hardlight/Lab/KitbashPreview.unity` | 0 | 14 packs, 57 pieces re-signed (24 of them the master city's copies; the 4 Mega rows in the table are layout changes only), 4 reference buildings changed (and their master copies), 15 kit meshes; triangles 763,524 to 647,408 (the sum of `report/*.json`, as the Packs table); draws at the play camera unchanged (wave-1 street 777 on / 776 off, wave-1 night 779 / 779), triangles +93k / +87k over all passes. Captures `art/hardlight/playtest/undercity-kitbash/`. Honest read: in the street poses the change is mostly the stall goods; roof clutter is seldom in frame at the chase camera. Weak: Tokyo bicycle shop's glyph row sits on the fascia's top edge; the Kowloon kanji boards break into several small glyph clusters; drone bands get a flat plate on a round band. |
| r2 | 2026-11-22 | Blender 5.3 `resign.py` and `sign_font.py`; Unity `KitbashBuilder` (batchmode) | the 8 pack GLBs with signs (master city, tower, packs 01, 02, 05, 07, 11, 12; packs 03, 04, 06, 08, 09, 10 and the 15 kit meshes re-exported byte-equal) | 0 | Re-sign with real words (kr0's fix on ASSET-101 r1): every glyph run replaced by one word of the sign list by colour role (Signage table); the State boards keep their pictogram, no words; `kr0` only on the crew board. `lettering_left` 0 in every pack. Triangles 647,408 to 650,441 (Latin bowls at 4 curve steps, CJK at 2). Checked by eye on front renders of pack_05, pack_07 and pack_12. Not seen at the play camera (no kit sign is in an r2 capture pose). **Awaits kr0:** this spec is canon and its GLBs changed; kr0 to keep or revert r2. |
| r3 | 2026-11-23 | Blender 5.3 `house_kit.py` (new, beside `resign.py`); Unity glTFast, Hardlight > Build > Rebuild Mesh Refs (batchmode) | `Art/Meshes/UndercityKit/house/uc-kit-house-*.glb` (90), `HlMeshRefs` `uc-kit-house-*` entries | 0 | Undercity pass B housing (BOARD "Undercity pass B: plan"): one GLB a kit piece the housing plan names (`UndercityHousing.Kit`), read from the canon pack GLBs (already re-signed in r2, so every sign keeps our words; `resign.py`'s KIT path copies a piece before its words are added, so it was not used), cropped where a facade shell needs it (the kit's ground floor and roof clutter off), welded, collapse-decimated to a per-piece budget (the Kowloon walled block not decimated: a collapse broke its window quads), flat shaded, centred, +z out of the wall, vertex colour only. 67211 triangles, 5.6 MB of GLB in all (report `art/hardlight/kit/kitbash/house-report.json`): over the plan's +3 MB web download budget (the walled block alone is 1.65 MB); measured web size not taken. The pack GLBs and the r1/r2 kit meshes are unchanged. Captures `art/hardlight/playtest/undercity-pass-b/`. **r3 house meshes retired from the build 2026-11-23 (kr0 rejected the pass B look); files kept under `_retired` (`Art/Meshes/UndercityKit/_retired/house/`, out of `HlMeshRefs`).** |
| r4 | 2026-11-23 | Blender 5.3 `shape_bake.py` and `shape_sheet.py` (new, beside `house_kit.py`); Unity glTFast, Rebuild Mesh Refs (batchmode) | `Art/Meshes/UndercityKit/bldg/uc-kit-bldg-*.glb` (23), `HlMeshRefs` `uc-kit-bldg-*`, `Gen/Kit/UcKitShapes.g.cs` | 0 | Undercity pass C (BOARD "Undercity pass C: plan"): 23 whole kit buildings at 1:1 from the canon pack GLBs (city-planning.md s14: 8 Tokyo shanties and tenements, the cyberpunk tower, the Kowloon walled block, Hero_Stack_Megablock, 8 retro megablocks, 3 pack_01 pod-tower recipes, the pack_12 hospital tower), origin at the footprint centre on the ground, +z the shopfront; each voxelized at 1 m into the generated shape table (gaps under 16 m wide or 12 m high filled, lips under 2 m dropped, inks the nearest slum ink, never AwnRed or Rust). **pack_12 hospital in use, magenta→violet (2026-11-23, coordinator decision on kr0's 'hospital from my kit')**: the canon GLB already carries our violet for the kit's Megacorp magenta (resign.py SWATCH). 72,690 triangles, 5.4 MB of GLB (decimated to the table budgets; the walled block to 10k). Contact sheet `art/hardlight/playtest/undercity-pass-c/01-kit-buildings/`, in game `03-placed/`. |

## kr0's marks

- 2026-11-22 (Review Desk, art-asset-102, submission sub-20261122183850-864): keep, no note, no images starred, so the whole kept set. The 14 imported GLBs under `unity/Assets/Hardlight/Art/Kitbash/` are canon; the source blends and previews with the old lettering stay out of git (kr0's pick).
