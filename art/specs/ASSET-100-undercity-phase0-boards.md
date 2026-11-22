---
id: ASSET-100
name: Undercity phase 0 concept boards (fight street, Kowloon stack and favela terrace, sign kit)
category: level
status: spec
owner: art-director
lore_ids: [place.the-city, faction.government, faction.crew]
target: concept
size: "1K, 16:9 (about 1376x768)"
format: jpg
tool: scenario
model: "Gemini 3.1 (Scenario), image-to-image on canon for boards 1 and 2, text only for board 3"
credit_budget: 100
reference_images: [art/levels/megacity/canon/undercity-market-v1.jpg, art/levels/megacity/canon/black-market-street-v1.jpg, art/levels/megacity/canon/undercity-stacks-v1.jpg]
reference_approved_by: kr0   # canon megacity sheets only; no BigMediumSmall image may be an input to any model
canon: []
tags: [undercity, concept, fight-street, kowloon, favela, terrace, neon, signs, glyphs, cel, hardlight]
canon_tags: []
updated: 2026-11-22
---

## Why

Phase 0 of the [Undercity improvement plan](../../design/plans/2026-11-22-undercity-improvement.md): three boards kr0 marks on the Review Desk before phases 2 to 5 are built. kr0 tapped "Start the boards now" on the plan's decision card (relayed by the coordinator, 2026-11-22).

## Look

- Cartoony cyberpunk: flat cel colour with at most two value bands per surface, bold outlines from the shapes, no hatching, no photo texture (the plan's decision 1; kr0 to confirm).
- Structure in the State palette (gunmetal, greys, off-white, red State stripes as marks only); neon is the only saturated light; crew pink `#ff4f9a` and cyan `#38e1ff` only on one tag and one crew-friendly shop.
- Mech scale from the bible: one 8 m crew mech in boards 1 and 2; 20 m street, 12 m clear overhead, doors 2 m, props at human size.
- Signs carry only invented glyph strokes and pictograms (wrench, bowl, chip, eye, cog): no letters, no real scripts, no logos.
- **Never** an input or a copy: kr0's BigMediumSmall reference screenshots (the packs say no AI use). They are not in the repo.

## Prompt

One file per board in `art/prompts/`:

| Board | Prompt | Reference input |
| --- | --- | --- |
| 1 Fight street at the game camera | `art/prompts/ASSET-100-r1-board1-fight-street.txt` | `undercity-market-v1.jpg` (style and density), then `black-market-street-v1.jpg` if a second ref is allowed |
| 2 Kowloon stack and favela terrace | `art/prompts/ASSET-100-r1-board2-stack-terrace.txt` | `undercity-stacks-v1.jpg` |
| 3 Neon sign kit sheet | `art/prompts/ASSET-100-r1-board3-sign-kit.txt` | none (black-market-street carries real Chinese and English, which the model would copy) |

## Settings and layout

- **Model:** Gemini 3.1 through Scenario (about 13 CU an image at 1K, per `art/spend.md` rows 85 to 87). **2 drafts per board** at 1K, 16:9: about 78 CU of the 100 CU cap (coordinator, for kr0 under the standing 100 CU rule, 2026-11-22). No 2K step in r1.
- **Scenario project:** "Metr0nik". Log each run in `art/spend.md`.
- **Drafts:** `art/drafts/ASSET-100/r1/ASSET-100-r1-board1-a.jpg`, `-board1-b.jpg`, `-board2-a.jpg`, `-board2-b.jpg`, `-board3-a.jpg`, `-board3-b.jpg`; a web copy `-web.jpg` beside each if over 1 MB.
- **Self-check before the desk:** no readable text or real script, no BMS-like logo, the mech reads 8 m against 2 m doors, nothing hangs below 12 m over the street, red only on State marks.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |

## kr0's marks

None yet.
