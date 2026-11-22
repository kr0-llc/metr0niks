---
id: ASSET-101
name: Undercity sign script (24 rule-built glyphs for neon signs)
category: level
status: review
owner: art-director
lore_ids: [place.the-city, faction.crew]
target: concept
size: "1920x1080 sheet; glyphs as vectors (candidates.svg, candidates.json)"
format: png
tool: hand
model: "Python and Pillow, art/drafts/ASSET-101/r1/glyphs.py and sheet.py, 0 CU"
credit_budget: 0
reference_images: [art/levels/megacity/canon/undercity-sign-kit-v1.jpg]
reference_approved_by: kr0
canon: []
tags: [undercity, signs, glyphs, script, neon, vector, cel, hardlight]
canon_tags: []
updated: 2026-11-22
---

## Why

The Undercity look plan (`design/plans/2026-11-22-undercity-improvement.md`) wants signs in an invented script: no real letters anywhere. The canon sign kit (ASSET-100) is right for frames, colours and pictograms, but its glyphs drift toward Latin, and a second image-model round (ASSET-100 r2) failed the same way. A script built by rule cannot drift, costs nothing, and is already vector art the game can put on sign faces.

## Look

- One family on a 3 by 3 node grid. Every glyph is one hook (two legs of different length meeting at a corner), one detached diagonal slash and one or two dots.
- Rules that keep it away from real scripts: no closed shapes, no crossings, never two parallel uprights, the slash always diagonal and never touching the hook.
- Thick round-capped tube strokes; any neon colour from the kit (amber food, violet bar, cyan repair, pink only for the crew-friendly shop).
- Reads as marks at stall-plate size; the sheet shows three small sizes.

## Prompt

None: no model. `python3 glyphs.py` (seed 22) writes the 24 glyphs to `candidates.svg`, `candidates.json` and `candidates.png`; `python3 sheet.py` draws the sheet. Both are deterministic.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-22 | Python, Pillow | `art/drafts/ASSET-101/r1/ASSET-101-r1-sign-script-sheet.png` | 0 | 24 glyphs, all distinct, one family. Self-check: no glyph reads as a Latin letter, digit, CJK, Hangul, Cyrillic, Greek or Arabic character; no text on the sheet. Closest calls: glyphs 12 and 20 hint at an R shape when read alone (the dots break it). Weak: the family is uniform, so long signs can look repetitive; a second stroke weight or a few wider glyphs would add rhythm. Sign frames on the sheet are plain stand-ins; the real frames are the canon kit. |

## kr0's marks

- 2026-11-22, Review Desk (submission sub-20261122224634-639): **fix**. "This doesn't matter so much I rather have Chinese or English words." r2 replaces the invented glyphs with short real English and Chinese shop words in Noto Sans CJK.
