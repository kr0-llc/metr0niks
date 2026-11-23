---
id: ASSET-100
name: Undercity phase 0 concept boards (fight street, Kowloon stack and favela terrace, sign kit)
category: level
status: canon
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
canon: [art/levels/megacity/canon/undercity-fight-street-v1.jpg, art/levels/megacity/canon/undercity-stack-terrace-v1.jpg, art/levels/megacity/canon/undercity-sign-kit-v1.jpg]
tags: [undercity, concept, fight-street, kowloon, favela, terrace, neon, signs, glyphs, cel, hardlight]
canon_tags:
  - "art/levels/megacity/canon/undercity-fight-street-v1.jpg | undercity fight street game camera 20 m street tenements stalls neon blade signs cel cartoony cyberpunk night concept"
  - "art/levels/megacity/canon/undercity-stack-terrace-v1.jpg | undercity kowloon fused stack gate street roof street favela terrace mound ramps water tower cel concept"
  - "art/levels/megacity/canon/undercity-sign-kit-v1.jpg | undercity neon sign kit blade box pill round grille arrow cluster rooftop frame pictograms cel concept sheet"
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
| r1 board 1 | 2026-11-22 | Scenario, Gemini 3.1, 1K 16:9, ref `undercity-market-v1.jpg` | job_N9yvmGsxJC8SMeQSFkYDyXM8: asset_UWWn8TCnUbuz3XPfmHTTdGrx (a), asset_kgux84zC8jjHanKU1Wkcds6y (b) | 26 | Both read as a 20 m fight street with the 12 m lane clear; base, middle and top are distinct; signs sit at three heights; mech about 3 floors tall. **a fails one check:** two small plates read "2-km" and "2-4m" (real characters). **b passes:** glyph strokes only, pink tag on one shutter, cyan on the repair stall. Weak in both: cables and laundry cross close above the mech's head, and the street is drier than the prompt asked. |
| r1 board 2 | 2026-11-22 | Scenario, Gemini 3.1, 1K 16:9, ref `undercity-stacks-v1.jpg` | job_TRbP29mC1Zfgc3PsCLEXEV9P: asset_HyZ78ZJDUSz3PiU51izvaFsv (a), asset_JmDAZBeKMJXTTEQvpTCBYVNf (b) | 26 | Fused stack with a gate street through the base, a roof street with plank bridges, and a plaster terrace mound with zig-zag ramps and a water tower. **a:** a roof shack carries a "16" (fails no numbers); the State stump with a red band is a good fixture read; the mech is a little large against the houses. **b passes:** no text, red only on the gate stripes and the tower band, mech reads 8 m against the 2 to 4 storey cubes; the ramps look narrower than a mech lane. |
| r1 board 3 | 2026-11-22 | Scenario, Gemini 3.1, 1K 16:9, no ref | job_mb9QrVxRStWhQVXNeAXPkd9z: asset_Xu28iQo5MtfWuZFPyF17kC3f (a), asset_q5BLvaHS56DrQuZdtzs6g3kE (b) | 24 | All 8 sign shapes and the 5 pictograms in both. **a:** chunky frames, best shapes; the sheet has index numbers and a "2m" label (sheet labels, not sign faces), and a few glyphs drift toward Latin shapes (N, O, P, T). **b:** the script is pure squares, triangles and dots, the safest read, but one repeated glyph looks like a Korean syllable block and the sheet prints "2M HUMAN"; the State notice arrow is drawn lit, the prompt asked for unlit. Neither sheet is clean enough to copy glyphs from as is: pick the frame shapes from a and the script direction from a or b. |
| r2 sign script | 2026-11-22 | Scenario, Gemini 3.1, 1K 16:9, ref the canon sign kit (`undercity-sign-kit-v1.jpg`), prompt `art/prompts/ASSET-100-r2-sign-script.txt` | job_B2dAyDhBLRhju6eBz2jeWaKH: asset_8zQzr6iHSdutdFGHEcUS8SZG | 13 | **Fails the script check.** 30 glyphs in one consistent bar, hook and dot family with no captions on the sheet, but about half still read as Latin letters or digits (H, N, U, P, R, Z, 4, 5, a question mark) and several close into boxes. Kept as a draft in `art/drafts/ASSET-100/r2/`, not for the desk. Finding: the image model keeps pulling an invented script back to Latin; build the glyph set by rule instead (bars, hooks and dots on a grid, drawn as vectors, 0 CU) and keep the canon kit for frames and colours. |

r1 76 CU plus r2 13 CU: 89 CU of the 100 CU budget. Files in `art/drafts/ASSET-100/r1/` with a `-web.jpg` copy of each. No BigMediumSmall image was an input.

## kr0's marks

- 2026-11-22 (Review Desk, art-asset-100, submission sub-20261122035024-837): keep, note "marked." Starred `ASSET-100-r1-board1-b.jpg`, `ASSET-100-r1-board2-b.jpg`, `ASSET-100-r1-board3-a.jpg`; moved to canon as `undercity-fight-street-v1.jpg`, `undercity-stack-terrace-v1.jpg` and `undercity-sign-kit-v1.jpg` in `art/levels/megacity/canon/`. The other three drafts stay in `art/drafts/ASSET-100/r1/`. The sign kit is canon for its frame shapes, colours and pictograms; its glyph strokes drift toward Latin shapes, so the sign script gets its own round (r2) before any glyph goes into the game.
