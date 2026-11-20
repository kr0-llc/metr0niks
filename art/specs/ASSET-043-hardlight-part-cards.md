---
id: ASSET-043
name: "Hardlight part cards, the rest of the rack: fifteen item cards"
category: item
status: canon
owner: art-director
lore_ids: [faction.crew, frame.breaker]
target: concept
size: 896x1200
format: jpg
tool: scenario
model: "Gemini 3.1 Flash (Scenario)"
credit_budget: 100
reference_images: [art/hardlight/items/rail-rifle-card.jpg, art/characters/breaker/canon/turnaround-v1.jpg, art/hardlight/items/reactor-mk2-card.jpg]
canon: [art/hardlight/items/minigun-card.jpg, art/hardlight/items/shotgun-card.jpg, art/hardlight/items/pile-bunker-card.jpg, art/hardlight/items/bunker-buster-card.jpg, art/hardlight/items/cryo-vent-heatsink-card.jpg, art/hardlight/items/salvage-magnet-card.jpg, art/hardlight/items/uplink-antenna-card.jpg, art/hardlight/items/jump-jets-card.jpg, art/hardlight/items/strider-servo-legs-card.jpg, art/hardlight/items/siege-treads-card.jpg, art/hardlight/items/composite-frame-card.jpg, art/hardlight/items/ablative-slag-plating-card.jpg, art/hardlight/items/reactor-mk1-card.jpg, art/hardlight/items/reactor-mk3-card.jpg, art/hardlight/items/cold-fusion-cell-card.jpg]
tags: [hardlight, garage, items, cards, ink, rack]
canon_tags:
  - "art/hardlight/items/minigun-card.jpg | minigun part card garage rack item ink"
  - "art/hardlight/items/shotgun-card.jpg | shotgun part card garage rack item ink"
  - "art/hardlight/items/pile-bunker-card.jpg | pile bunker part card garage rack item ink"
  - "art/hardlight/items/bunker-buster-card.jpg | bunker buster part card garage rack item ink"
  - "art/hardlight/items/cryo-vent-heatsink-card.jpg | cryo vent heatsink part card garage rack item ink"
  - "art/hardlight/items/salvage-magnet-card.jpg | salvage magnet part card garage rack item ink"
  - "art/hardlight/items/uplink-antenna-card.jpg | uplink antenna part card garage rack item ink"
  - "art/hardlight/items/jump-jets-card.jpg | jump jets part card garage rack item ink"
  - "art/hardlight/items/strider-servo-legs-card.jpg | strider servo legs part card garage rack item ink"
  - "art/hardlight/items/siege-treads-card.jpg | siege treads part card garage rack item ink"
  - "art/hardlight/items/composite-frame-card.jpg | composite frame part card garage rack item ink"
  - "art/hardlight/items/ablative-slag-plating-card.jpg | ablative slag plating part card garage rack item ink"
  - "art/hardlight/items/reactor-mk1-card.jpg | reactor mk1 part card garage rack item ink"
  - "art/hardlight/items/reactor-mk3-card.jpg | reactor mk3 part card garage rack item ink"
  - "art/hardlight/items/cold-fusion-cell-card.jpg | cold fusion cell part card garage rack item ink"
updated: 2026-11-20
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

Reuse `art/prompts/ASSET-034-items-style.txt`; one line per part from its `Desc` in `Parts.cs`. Sent prompts: `art/prompts/ASSET-043-r1.txt` (all fifteen) and `art/prompts/ASSET-043-r2.txt` (three rerolls). References: the rail rifle card first (style, framing, corner silhouette), the Breaker canon turnaround second (silhouette shape), and the Reactor Mk2 card third for the reactors.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 (15 cards) | 2026-11-20 | Scenario, Gemini 3.1, 3:4 1K | puQPhiueB4yEL7E4A1hLKZB9 (minigun), SQD1jtJTMYM4GmJNaYUFuHw6 (shotgun, retired), T32oY4eF24w1eh6RrDcXPUeK (pile, retired), sSiG3xC934mrntSXRGjjNuGr (buster), g5QBwqsSLfLNiQr6Cji4Nehi (cryo), si35WgKrx8NPKKB594AYy38o (magnet), g3584a4uYriB4jraQ1WfbKER (uplink), EKt8wqUy8J8PSADbJMFcLQ4p (jets), gEQnrmKsSWjsQGGKDApG2Wj7 (strider), M6Kha635ehDHYYgqksSx213i (treads), aLEqySM12h13XjnAneDg4PJL (composite), 4DrQwnnkGCF2cxbMsFgaVC8u (slag), Vdd5Q5ei2pMmhRAoxGLo9kxd (mk1), 2UqDpMeR2cHPHw7234eazeue (mk3, retired), 7HDxMjzJa7H3riwcQgvZ4G4V (fusion); refs 77nNEH1txNvLyv94c7KRQsYU (rail card), xGJjzhoDGEzKdz8TtJCrm8Jn (Breaker turnaround), CoZehq56PD3Lh22FRCmgBupQ (Mk2 card); all prefixed `asset_` | 198 | Twelve kept; no stray text or red. Dropped: shotgun and pile (copied the rail rifle's long-gun body, wrong part), mk3 (drawn as a deckled sheet on a white margin). Moved to `r1/_retired/` |
| r2 (3 rerolls) | 2026-11-20 | Scenario, Gemini 3.1, 3:4 1K | Ezvv19rZNb2mLDuCZAgE7pxQ (shotgun), 3RNMsqfb8zsqeGi1E8Ei1ZJT (pile), wCPRxEJKc8D19Zkf1eo4dj8J (mk3), prefixed `asset_` | 39 | All three kept. Total 237 of the 250 CU kr0 approved (decision card, thread "Finish the garage experience", 2026-11-20) |

Credit note: `credit_budget` is the spec-check ceiling (100); kr0 approved 250 CU for this job; spent 237. The run sizes (15 and 3 images) follow that card, not the 4-image default.

Files: drafts in `art/drafts/ASSET-043/r1/` and `r2/`, contact sheet `art/drafts/ASSET-043/contact-sheet.jpg`. The garage loads `unity/Assets/Hardlight/Resources/HlItemCards/<id>.jpg` (336x450, as the ASSET-034 seven); full-size copies at `art/hardlight/items/<name>-card.jpg` (minigun, shotgun, pile-bunker, bunker-buster, cryo-vent-heatsink, salvage-magnet, uplink-antenna, jump-jets, strider-servo-legs, siege-treads, composite-frame, ablative-slag-plating, reactor-mk1, reactor-mk3, cold-fusion-cell). Canon since kr0's keep, 2026-11-20 (the full-size jpgs in `art/hardlight/items/` were already in place and are the canon files; the drafts stay as the generation record).

Self-check notes for kr0: the corner silhouette varies (some flat fills, some line drawings, as in ASSET-034); the jump-jets card puts the pink dot on the forearm, not the legs; the cold-fusion card has no pink dot; minigun and magnet silhouettes are flat grey fills.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-20 | r1 + r2 (all fifteen) | keep | (none; Review Desk art-asset-043, no stars, so the whole card set is kept) |

No file moved: the canon cards are the `art/hardlight/items/<name>-card.jpg` copies this spec already named, as for ASSET-034. The game's 336x450 copies in `unity/Assets/Hardlight/Resources/HlItemCards/` are untouched.
