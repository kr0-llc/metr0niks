---
id: ASSET-034
name: "Hardlight Pack A items: seven item cards and four mounted views"
category: item
status: canon
owner: art-director
lore_ids: [faction.crew, frame.breaker]
target: concept
size: 896x1200 cards, 1200x896 mounted views
format: jpg
tool: scenario
model: "Gemini 3.1 Flash (Scenario)"
credit_budget: 100
reference_images: [art/ink-poc/breaker-ref.jpg]
canon: [art/hardlight/items/cryo-flash-vent-card.jpg, art/hardlight/items/mag-winch-card.jpg, art/hardlight/items/nanite-core-card.jpg, art/hardlight/items/plasma-cutter-card.jpg, art/hardlight/items/rail-rifle-card.jpg, art/hardlight/items/reactor-mk2-card.jpg, art/hardlight/items/siege-mortar-card.jpg, art/hardlight/items/cryo-flash-vent-mounted.jpg, art/hardlight/items/mag-winch-mounted.jpg, art/hardlight/items/nanite-core-mounted.jpg, art/hardlight/items/plasma-cutter-mounted.jpg, art/hardlight/items/rail-rifle-mounted.jpg, art/hardlight/items/reactor-mk2-mounted.jpg, art/hardlight/items/siege-mortar-mounted.jpg]
updated: 2026-11-06
---

## Why

kr0: "Give me an art board with items I can review separately." Pack A of `decisions/2026-11-02-hardlight-phase-2-plan.md` section A2 (GDD Parts list): rail rifle, plasma cutter, siege mortar, Cryo flash-vent, Nanite core, Reactor Mk2, mag-winch. Rule text on the page is read from the built rules (commit 69b9aa2: `Core/Campaign/Parts.cs`, `Sim/HlTune.cs`).

Credit note: `credit_budget` here is the spec-check ceiling (100). kr0 set a 300 CU cap for this job; actual spend 143 CU.

## Look

- Ink item card: black ink line, flat wash, cream paper, the part alone, three-quarter view, no words.
- Crew colours: tan and rust plates, gunmetal, pink and cyan accents; no government red.
- Bottom-right of each card: a small grey Breaker silhouette with a pink dot at the mount point.
- Four weapons also get the Breaker with the part mounted (rail and plasma on an arm, mortar on the shoulder, winch on the other arm).
- Draft problems to mark: the arm side differs between mounted views (the model mirrored the minigun); the plasma and winch are oversize for the arm; the Cryo card's silhouette is a flat fill.

## Prompt

Shared style: `art/prompts/ASSET-034-items-style.txt`. Each image sent the Breaker reference `asset_XQNsW5qHa5erV8ZB9HBViExg` (cards: plus the rail card `asset_A5komNZAXNe29wUqvVhktB8L` after the first; mounted: plus that item's card) with the part description from the plan row. Aspect 3:4 (cards) and 4:3 (mounted), 1K.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 cards (7) | 2026-11-02 | Scenario, Gemini 3.1 | A5komNZAXNe29wUqvVhktB8L (rail), bcWyPqEVQEhy1EUGmLCf93tH (plasma), pwGwaESUH3WiyQNbb2hzGN7h (mortar), 2xQnWRyoU9FvviHtz9uZFLrF (vent), Mco3eFNAxqM9i5mi28ddF83U (nanite), qKH9EtVPN6voPismqSHUzv8o (mk2), q4vsvAnivhQ7gGJ5FX9UGH8n (winch), all prefixed `asset_` | 91 | All seven kept for review, no stray text |
| r1 mounted (4) | 2026-11-02 | Scenario, Gemini 3.1 | 4ogapMSHQRH4MuRjYfHpBcZ6 (rail), 3ZjYB9dTvLvg8KiPEV1pzeu2 (plasma), pNNuvbCu2yvQt49nXMUYiBzT (mortar), mx5JnSH8bNv1faYRxuK92FF7 (winch), prefixed `asset_` | 52 | All four kept for review |

| r2 (kr0 marks: all fix) | 2026-11-03 | Scenario, Gemini 3.1 | mounted: ZHTDdrZzcUfWqmdBg9HSrgWs (rail), BQWghKUCK5Mu5mMcehRr6D2j (winch), tXDVeNis6rEJkGMPHbqB6RAb (vent), JAU31Dv9rqz6xL93Mt4bDz4P (nanite), mAvWr8R2LesqNkJtSLit7vBr (mk2), NpK7QJu7sEAt5SQJSiwpp5PY (mortar), Ccpd1XENnU5k3khcpG5Quwha (plasma); card r11oiYTmtCRRJnkhMVe5JJSr (plasma); rejected mortar tries LamsefwsatnSanocQsk5jtcs, p2gxdVFyNL4mafKPMnV2Re7b and the first (turret moved shoulders, or sat on the head), prefixed `asset_` | 143 | Seven slot-correct mounted views, plasma card redone; r1 mounted views and plasma card in `art/hardlight/items/_retired/` |

Total r1 143 CU, r2 143 CU (r2 budget 400). Files in `art/hardlight/items/`; review page `art/hardlight/items/review.html`. Drafts only.

Canon: kr0 marked keep on the Review Desk on 2026-11-06 (`feedback/human/2026-11-06-review-desk-marks.md`). The files stay where they were made (not drafts): `art/hardlight/items/cryo-flash-vent-card.jpg`, `art/hardlight/items/mag-winch-card.jpg`, `art/hardlight/items/nanite-core-card.jpg`, `art/hardlight/items/plasma-cutter-card.jpg`, `art/hardlight/items/rail-rifle-card.jpg`, `art/hardlight/items/reactor-mk2-card.jpg`, `art/hardlight/items/siege-mortar-card.jpg`, `art/hardlight/items/cryo-flash-vent-mounted.jpg`, `art/hardlight/items/mag-winch-mounted.jpg`, `art/hardlight/items/nanite-core-mounted.jpg`, `art/hardlight/items/plasma-cutter-mounted.jpg`, `art/hardlight/items/rail-rifle-mounted.jpg`, `art/hardlight/items/reactor-mk2-mounted.jpg`, `art/hardlight/items/siege-mortar-mounted.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-06 | r1 cards, r2 | keep | keep |
