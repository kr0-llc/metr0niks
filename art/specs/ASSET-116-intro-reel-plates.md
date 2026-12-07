---
id: ASSET-116
name: "Intro reel plates: the dystopian city in four scenes"
category: environment
status: canon
owner: art-director
lore_ids: [place.the-city, faction.government, faction.megacorps]
target: concept
size: 2752x1536
format: png
tool: scenario
model: "Nano Banana 2.1 (model_google-gemini-nano-banana-2-1)"
credit_budget: 100
reference_images: []
canon:
  - art/ui/canon/intro-crowd-a-v1.png
  - art/ui/canon/intro-crowd-b-v1.png
  - art/ui/canon/intro-visor-a-v1.png
  - art/ui/canon/intro-visor-b-v1.png
  - art/ui/canon/intro-dose-a-v1.png
  - art/ui/canon/intro-dose-b-v1.png
  - art/ui/canon/intro-watch-a-v1.png
  - art/ui/canon/intro-watch-b-v1.png
tags: [intro, opening, reel, plates, dystopia]
canon_tags:
  - "art/ui/canon/intro-crowd-a-v1.png | intro, reel, dystopia, crowd"
  - "art/ui/canon/intro-crowd-b-v1.png | intro, reel, dystopia, crowd"
  - "art/ui/canon/intro-visor-a-v1.png | intro, reel, dystopia, visor"
  - "art/ui/canon/intro-visor-b-v1.png | intro, reel, dystopia, visor"
  - "art/ui/canon/intro-dose-a-v1.png | intro, reel, dystopia, dose"
  - "art/ui/canon/intro-dose-b-v1.png | intro, reel, dystopia, dose"
  - "art/ui/canon/intro-watch-a-v1.png | intro, reel, dystopia, watch"
  - "art/ui/canon/intro-watch-b-v1.png | intro, reel, dystopia, watch"
updated: 2026-12-07
---

## Why

kr0, 2026-12-02: the NEW CAMPAIGN intro reel keeps its narrative and writing, with a better look. Four painted plates replace the code-drawn scenes: the crowd on their phones in the rain under State boards, the VR bays, the megacorp pill kiosk, the State's eye locking onto heads. The pill kiosk shows product and a soft glow only, no drug use.

## Look

Ink-comic night look from `art/bible.md`: wobbly black line, flat cel washes, gunmetal and cold grey, phone cyan, megacorp cyan and magenta on the kiosk only, sodium orange lamps, State red on the eye and the boards. No text in the images.

## Prompt

One text prompt per scene (scene text, then the shared style block with the palette hexes), 16:9 at 2K, two outputs each; the four scene texts are in the thread's tool calls and `art/drafts/ASSET-116/r1/`. The r1 run cost 104 credits, over this spec cap, covered by kr0's standing up-to-1000 CU Scenario allowance.

## Runs

| Run | Date | Files | Credits | Result |
| --- | --- | --- | --- | --- |
| r1 | 2026-12-02 | `art/drafts/ASSET-116/r1/`: crowd-a/b, visor-a/b, dose-a/b, watch-a/b | 104 | Eight 2752x1536 drafts, text prompts only. Used: crowd-b, visor-a, dose-a, watch-a, cropped and shown in `unity/Assets/Hardlight/Resources/Ui/Intro/`. Canon 2026-12-07 (kr0 keep) |

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-12-02 | r1 (all eight plates) | keep | |

All eight r1 plates moved to `art/ui/canon/intro-<scene>-<a|b>-v1.png` on 2026-12-07 (no stars, so the keep covers the run). The game's cropped copies in `unity/Assets/Hardlight/Resources/Ui/Intro/` are unchanged.
