---
id: ASSET-107
name: SailOut lore ads (State propaganda, megacorp ads, Krew takeovers for the Neon Ads screens)
category: texture
status: canon
owner: art-director
lore_ids: [faction.government, faction.megacorps, faction.crew, term.nutrient-plus, place.extraction-point]
target: texture
size: 768x1536, 1536x768, 2048x512, 1024x1024
format: png
tool: hand
model: "none (tools/sailout-ads/make_ads.py, PIL + numpy)"
credit_budget: 0
reference_images: [art/levels/megacity/canon/kit/cuts/a-eye-crowd.png, art/levels/megacity/canon/kit/cuts/a-labor-tower.png, art/levels/megacity/canon/kit/cuts/a-many-hands.png, art/levels/megacity/canon/kit/cuts/a-brick-hands.png, art/levels/megacity/canon/kit/cuts/a-gear-heart.png, art/levels/megacity/canon/kit/cuts/b-holo-doctor.png, art/levels/megacity/canon/kit/cuts/b-umbrella-family.png, art/levels/megacity/canon/kit/cuts/b-grin.png]
canon: [art/sailout/canon/ads/ASSET-107-l-mega-nutrient.png, art/sailout/canon/ads/ASSET-107-l-state-eye.png, art/sailout/canon/ads/ASSET-107-s-krew-free.png, art/sailout/canon/ads/ASSET-107-s-mega-grin.png, art/sailout/canon/ads/ASSET-107-s-state-heart.png, art/sailout/canon/ads/ASSET-107-s-state-tidy.png, art/sailout/canon/ads/ASSET-107-u-mega-camera.png, art/sailout/canon/ads/ASSET-107-u-mega-nutrient.png, art/sailout/canon/ads/ASSET-107-u-state-faces.png, art/sailout/canon/ads/ASSET-107-u-state-safety.png, art/sailout/canon/ads/ASSET-107-v-krew-notok.png, art/sailout/canon/ads/ASSET-107-v-mega-doctor.png, art/sailout/canon/ads/ASSET-107-v-mega-helper.png, art/sailout/canon/ads/ASSET-107-v-mega-nutrient.png, art/sailout/canon/ads/ASSET-107-v-state-labor.png, art/sailout/canon/ads/ASSET-107-v-state-loves.png, art/sailout/canon/ads/ASSET-107-v-state-queue.png, art/sailout/canon/ads/ASSET-107-v-state-unity.png, art/sailout/canon/ads/ASSET-107-w-krew-uplink.png, art/sailout/canon/ads/ASSET-107-w-mega-family.png, art/sailout/canon/ads/ASSET-107-w-mega-pills.png, art/sailout/canon/ads/ASSET-107-w-state-hands.png, art/sailout/canon/ads/ASSET-107-w-state-report.png, art/sailout/canon/ads/ASSET-107-w-state-smile.png, art/sailout/canon/ads/ASSET-107-v-krew-food.png, art/sailout/canon/ads/ASSET-107-w-state-restored.png, art/sailout/canon/ads/ASSET-107-w-krew-chew.png, art/sailout/canon/ads/ASSET-107-v-krew-place.png, art/sailout/canon/ads/ASSET-107-w-krew-slurp.png, art/sailout/canon/ads/ASSET-107-w-krew-carrot.png, art/sailout/canon/ads/ASSET-107-s-krew-water.png, art/sailout/canon/ads/ASSET-107-s-krew-smash.png]
tags: [sailout, neon-undercity, propaganda, posters, ads, screens, hologram, state, megacorp, krew]
canon_tags: []
updated: 2026-12-05
canon_by: "kr0, Review Desk 2026-11-30 (keep, every image); r2 v-krew-food and w-state-restored kept 2026-12-07 (q-asset-107-r2-faces, Keep both: \"add more variety of these about eating real food\")"
---

## Why

kr0, 2026-11-30: "Use a separate agent to clone ads from the kit and edit the look so it shows propaganda from our lore." SailOut's Neon Undercity (`design/prototypes/sailout.md`) is dressed with the paid Daelonik Neon Ads screens; this set replaces their generic ads with our own State, megacorp and Krew images in the pack's four screen shapes plus two logo holograms. The pack's images were only looked at for format and brightness; nothing of the pack is copied.

## Look

- **r2 (on the desk as question q-asset-107-r2-faces, native reader needed):** two Krew-takeover faces for Hardlight's screens, `v-krew-food` (EAT REAL FOOD / 吃真正的食物, aimed at Nutrient+; kr0 asked for the slogan 2026-12-05, LORE-D15) and `w-state-restored` (SIGNAL RESTORED / 訊號已恢復, the State's answer during the Uplink hold). **Both Chinese lines need a native reader.** The r1 set below stays canon.
- Two families never meet (`lore/propaganda.md`): State is red constructivist on cream (rays, the eye, marching labour, many hands, gear heart, smiling diverse citizens; cheerful threat); megacorp is glossy cyan `#38e1ff` and magenta `#d23cff` on night navy (pills with faces, chrome helper, Nutrient+ pack, holo doctor, home camera).
- Krew takeovers are the pirate broadcast on a hacked screen (`faction.crew`, `place.extraction-point`): black static, brand pink `#ff4f9a` and cyan, skull, Uplink mast, broken chain. Megacorp magenta (hue 287) stays 45 degrees off Krew pink (hue 332).
- Chinglish on every face: one English line, one Traditional Chinese line (the script of `SignWords.cs`), set in type by the script. No image-model lettering anywhere.
- Reads at 20 to 60 m as a glowing screen: one big shape, at most about six words, dark or saturated ground, bright type. Scanlines, bloom and a vignette for the screen finish.
- Names: Nutrient+ is the one product. No megacorp names, no real brands, no real places.
- Picture parts of the canon poster cuts (ASSET-042) are reused in a duotone, cropped above their drawn words.
- Sizes match the pack: Vertical 768x1536, Wide 1536x768, UltraWide 2048x512, Square 1024x1024, Logo 1024x1024 with transparency.

## Prompt

`art/prompts/ASSET-107-r1.txt` (a recipe, no model run). Generator: `tools/sailout-ads/make_ads.py`; `--unity` also copies the set to `unity/Assets/SailOut/Ads/<Shape>/` and writes `ads.json` (file, shape, family, slogan_en, slogan_zh, glow_color).

Slogans: State lines from `SignWords.cs` (UNITY IS MANDATORY, THE STATE LOVES YOU, QUEUE CALMLY LIVE LONGER, SMILE YOU ARE SAFE, REPORT A NEIGHBOUR EARN A HUG, MANY FACES ONE STATE, SAFETY IS EVERYONE'S DUTY, A TIDY STREET IS A HAPPY STREET) and the poster-sheet lines listed in `lore/propaganda.md` (LABOR IS GLORY, MANY HANDS ONE BUILD, ONE HEART ONE MECHANISM). Megacorp lines from the sheet list in `lore/propaganda.md` (PURE NUTRITION. TOTAL VITALITY., CERTIFIED CARE., EFFICIENT. SILENT. LOYAL., YOUR FAMILY'S FUTURE SECURED., EMOTION CONTROL., TOTAL VIGILANCE. ALWAYS HOME.). **New, proposed here, need kr0:** NUTRIENT+ ALL YOU NEED, CERTIFIED HAPPY. (megacorp); THINGS ARE NOT OK, UPLINK HACKED, BE FREE (Krew, from the censorship and pirate broadcast facts). Every Chinese line is unchecked by a native reader.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-30 | hand, `tools/sailout-ads/make_ads.py` (PIL, numpy) | none | 0 | 24 images (8 Vertical, 6 Wide, 4 UltraWide, 4 Square, 2 Logo): State 11, megacorp 8, Krew 3, plus 2 Logo holograms (one State eye, one Nutrient+). Drafts `art/drafts/ASSET-107/r1/`, contact sheet `ASSET-107-r1-contact.jpg`, review page `art/reviews/ASSET-107-r1.html`, game copy `unity/Assets/SailOut/Ads/`. Self-check fixes before review: Krew letters were lost under glitch and drips (now clean heavy letters, light glitch); the queue first stacked into a tower (now a snaking line, far to near); the first labour poster's stepped tower read like a real landmark (now the canon a-labor-tower crop). |
| r2 | 2026-12-05 | hand, `tools/sailout-ads/make_ads.py --r2` | none | 0 | 2 images, for Hardlight's Krew screens takeover (GDD-D269, BOARD plan "Undercity ads takeover, slice 1"): `v-krew-food` (Krew, EAT REAL FOOD 吃真正的食物, a defaced Nutrient+ pack; LORE-D15) and `w-state-restored` (State card, SIGNAL RESTORED 訊號已恢復). Drafts `art/drafts/ASSET-107/r2/`. Both Chinese lines need a native reader. Awaiting kr0's answer on the desk (q-asset-107-r2-faces); spec stays canon for r1 because the spec check forbids canon files with status review. |
| r3 | 2026-12-07 | hand, `tools/sailout-ads/make_ads.py --r3` | none | 0 | 6 Krew faces about eating real food (kr0 kept r2 EAT REAL FOOD and asked for more variety; critic picks `feedback/synthetic/critic/2026-12-07-krew-real-food.verdicts.json`, text `content/text/_proposed/2026-12-07-krew-real-food.yaml`): `w-krew-chew` (CHEW SOMETHING THAT GREW 嚼點長出來的東西, one apple), `v-krew-place` (SET ONE MORE PLACE 多擺一副碗筷), `w-krew-slurp` (SLURP LOUD. STAY FREE. 大聲吸麵，保持自由), `w-krew-carrot` (CARROTS ARE NOT A RUMOUR 紅蘿蔔不是謠言), `s-krew-water` (WATER IT. HIDE IT. EAT IT. 澆水，藏好，吃掉), `s-krew-smash` (SMASH THE RATION PACK 砸爛口糧包). Drafts `art/drafts/ASSET-107/r3/`, contact sheet `ASSET-107-r3-contact.jpg`, on the desk as q-asset-107-r3-real-food. They join the Hardlight Krew takeover pool (each screen's Krew face picks from all Krew faces of its nearest shape). **All Chinese lines are `native-reader-needed`.** |

## kr0's marks

- 2026-11-30, Review Desk (submission sub-20261130183352-641): **keep**, no note, no starred images, so the whole r1 set is canon (feedback/human/2026-11-30-review-desk-marks.md).
- 2026-12-07, Review Desk (q-asset-107-r2-faces): **Keep both** (EAT REAL FOOD, SIGNAL RESTORED), moved to canon. Note: "add more variety of these about eating real food. that's a thing the krew wants to do." The r2 v/s SIGNAL RESTORED and v UPLINK HACKED stay drafts. Chinese lines still wait on a native reader.
- 2026-12-07, Review Desk (q-asset-107-r3-real-food): **Keep all six** r3 real-food Krew faces (CHEW SOMETHING THAT GREW, SET ONE MORE PLACE, SLURP LOUD. STAY FREE., CARROTS ARE NOT A RUMOUR, WATER IT. HIDE IT. EAT IT., SMASH THE RATION PACK), moved to canon. Chinese lines still wait on a native reader.
