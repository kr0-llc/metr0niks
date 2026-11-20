---
id: ASSET-043
name: "Hardlight part cards, the rest of the rack: fifteen item cards"
category: item
status: spec
owner: art-director
lore_ids: [faction.crew, frame.breaker]
target: concept
size: 896x1200
format: jpg
tool: scenario
model: ""
credit_budget: 100
reference_images: [art/ink-poc/breaker-ref.jpg, art/hardlight/items/rail-rifle-card.jpg]
canon: []
tags: [hardlight, garage, items, cards, ink, rack]
canon_tags: []
updated: 2026-11-07
---

## Why

Hardlight garage rework (`BOARD.md`, "Hardlight garage rework and contracts in pause: plan", garage pick B "Workbench split", kr0 2026-11-03): the rack shows every part as a card with its art. ASSET-034 covers seven parts. These are the other fifteen in `Core/Campaign/Parts.cs`: minigun, shotgun, pile-bunker, bunker-buster, Cryo-vent heatsink, salvage magnet, Uplink antenna (added 2026-11-20, architect garage audit: the part came after this spec), jump-jets, Strider servo-legs, siege treads, composite frame, ablative slag-plating, Reactor Mk1, Reactor Mk3, cold-fusion cell. The garage ships first with a plain ink silhouette card for these; this art never blocks the slice.

**File names (2026-11-20, plan "Garage finish" on `BOARD.md`):** the garage loads each card by part id from `unity/Assets/Hardlight/Resources/HlItemCards/<id>.jpg`, so save each card as exactly one of: `minigun`, `shotgun`, `pile`, `buster`, `cryo`, `magnet`, `uplink`, `jets`, `strider`, `treads`, `composite`, `slag`, `mk1`, `mk3`, `fusion` (same 3:4 format as the seven already there). A part with no file keeps the hatched card. Canon copies go in `art/hardlight/items/` as for ASSET-034.

## Look

- Same card as ASSET-034: black ink line, flat wash, cream paper, the part alone, three-quarter view, no words.
- Crew colours: tan and rust plates, gunmetal, pink and cyan accents; no government red.
- Bottom-right: the small grey Breaker silhouette with a pink dot at the part's mount point (arm, shoulder, chest, legs, back).
- Starter parts (minigun, pile-bunker, jump-jets, Reactor Mk1) look worn and patched; bought parts look cleaner.
- Legs parts (Strider, treads) are drawn as a pair, side view three-quarter.

## Prompt

Reuse `art/prompts/ASSET-034-items-style.txt`; one line per part from its `Desc` in `Parts.cs`. Not run yet.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |

## kr0's marks

None yet.
