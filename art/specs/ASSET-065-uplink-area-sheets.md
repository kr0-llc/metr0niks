---
id: ASSET-065
name: "Uplink area concept sheets: podium station and breakables"
category: environment
status: canon
owner: art-director
lore_ids: [place.the-city]
target: concept
size: 2400x1339
format: jpg
tool: scenario
model: model_google-gemini-3-1-flash
credit_budget: 100
reference_images: [art/levels/megacity/canon/junction-station-v1.jpg, art/levels/megacity/canon/street-dressing-v1.jpg, art/levels/megacity/canon/state-propaganda-v1.jpg, art/characters/police-walker/canon/turnaround-v2.jpg]
canon: [art/levels/megacity/canon/uplink-station-v1.jpg, art/levels/megacity/canon/uplink-breakables-v1.jpg]
tags: [ink, megacity, uplink, plaza, station, metroliner, podium, deck, pillars, monument, light-mast, kiosk, barricade, ambulance, patrol-car, van, planter, breakables, hardlight]
canon_tags:
  - "art/levels/megacity/canon/uplink-station-v1.jpg | uplink podium station metroliner deck pillars light mast"
  - "art/levels/megacity/canon/uplink-breakables-v1.jpg | breakables kiosk vending barricade ambulance patrol car street kit"
updated: 2026-11-16
---

# ASSET-065: Uplink area concept sheets

## Why

The polish thread's uplink area layout (`design/city-planning.md` §11, `feedback/synthetic/city-planner/2026-11-16-uplink-area.md`) has no canon art for its podium station or its breakable props. Requested by the polish thread via the coordinator, 2026-11-16, paid from kr0's 4,000 CU top-up (batch cap 1,900 CU, this item about 300 CU).

**Budget:** kr0 approved 300 CU on 2026-11-16 (decision card in "Create Juggernaut concept art and model"), charged to the 4,000 CU top-up; the field above stays at the test's 100 ceiling and `art/spend.md` holds the real rows.

## Look

- Ink comic on cream paper, the State palette: red, gunmetal, white, grey, sodium orange. Daylight (the uplink fight starts in day).
- 8 m mech for scale on both sheets.
- Station: deck 24 m wide, top at +20 m (18 m clear), 2 x 2 m pillar pairs every 16 m with cap beams, 96 m platform under an 8 m glass and slate canopy, a stopped 3-car metroliner (26 x 5 x 5 m cars), 6 m stairs with a transit kiosk at each foot, 40 x 12 m portal blocks with red banners.
- Breakables: 14 m sodium light mast, State monument (16 x 16 x 6 m plinth, statue to 16 m, red banners), 4 m kiosk, grey concrete barricade, ambulance (cream and teal, no State red), State patrol car (red lamp), grey van, 6 x 6 x 3 m planter with a tree.

## Prompt

`art/prompts/ASSET-065-podium-station.txt`, `art/prompts/ASSET-065-breakables.txt`

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 station | 2026-11-16 | Gemini 3.1 flash, 2K, 2 outputs | asset_HRQHkmmrhzG9WpErM5bKSe2n, asset_zrAwcyUgFLSXrnz7ABCREbiG | 40 | `art/drafts/ASSET-065/r1/station-a.jpg`, `station-b.jpg` |
| r1 breakables | 2026-11-16 | Gemini 3.1 flash, 2K, 2 outputs | asset_XcAWzGBtpVoBLFPPTHvDzYVS, asset_tVySH6TSBQyHoVoXH4cauQ1S | 42 | `art/drafts/ASSET-065/r1/breakables-a.jpg`, `breakables-b.jpg` |
| r2 station | 2026-11-16 | Gemini 3.1 flash, 2K, 1 output (critic fixes from r1) | asset_f7aY19T3e1n21eUceFsk5kVT | 20 | `art/levels/megacity/canon/uplink-station-v1.jpg` (canon) |
| r2 breakables | 2026-11-16 | Gemini 3.1 flash, 2K, 1 output (critic fixes from r1) | asset_hFAS98LoLzd6DNPQ6aUhFTtE | 21 | `art/levels/megacity/canon/uplink-breakables-v1.jpg` (canon); its crops fed the ASSET-050 street-kit meshes |

## Critic

`feedback/synthetic/critic/2026-11-16-asset-065-uplink-sheets.md`. r2 breakables: pass, every crop is a go for meshing. r2 station: pass except the light masts, which read short against the 14 m spec (fix in the level, or a 20 CU reroll if kr0 wants the sheet itself fixed). r1 sheets kept as alternates until kr0 marks.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-16 | r2 | keep | (no words; no images starred, so the two r2 sheets, the latest and critic-passed run, went canon; r1 stays in drafts) |
