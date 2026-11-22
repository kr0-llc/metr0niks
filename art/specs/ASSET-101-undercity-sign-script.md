---
id: ASSET-101
name: Undercity sign words (r2 real English and traditional Chinese shop words; r1 was 24 rule-built glyphs)
category: level
status: review
owner: art-director
lore_ids: [place.the-city, faction.crew]
target: concept
size: "r2: 74 words, 154 glyph outlines as triangles (sign-words.json, 155 KB); r1: 1920x1080 sheet, 24 vector glyphs"
format: json
tool: hand
model: "r2: Blender 5.3 headless, art/hardlight/kit/kitbash/blender/sign_font.py, Noto Sans CJK HK Bold (OFL); r1: Python and Pillow, art/drafts/ASSET-101/r1/glyphs.py and sheet.py; 0 CU"
credit_budget: 0
reference_images: [art/levels/megacity/canon/undercity-sign-kit-v1.jpg]
reference_approved_by: kr0
canon: []
tags: [undercity, signs, words, chinese, english, glyphs, script, neon, vector, cel, hardlight]
canon_tags: []
updated: 2026-11-22
---

## Why

The Undercity look plan (`design/plans/2026-11-22-undercity-improvement.md`) wants signs in an invented script: no real letters anywhere. The canon sign kit (ASSET-100) is right for frames, colours and pictograms, but its glyphs drift toward Latin, and a second image-model round (ASSET-100 r2) failed the same way. A script built by rule cannot drift, costs nothing, and is already vector art the game can put on sign faces.

## r2 (kr0's fix, 2026-11-22)

kr0 marked r1 **fix**: "This doesn't matter so much I rather have Chinese or English words." r2 drops the invented script: the signs say real words.

- **Words:** the lore-writer's list `content/text/_proposed/2026-11-22-undercity-sign-words.json` (brief beside it; 74 words in eight kinds: food, repair, bar, clinic, pawn, hotel, market, crew; English at most 10 characters, traditional Chinese at most 4, Hong Kong usage; 9 flagged where the Chinese is colloquial or a pun). Proposed text: kr0 accepts it with the run.
- **Which word where (UndercityPlan.PickWords):** by the shop: food signs say food (70%) or market words, repair (cyan) repair (65%) or clinic, salvage (lime) repair (50%) or pawn, bars bar (70%) or hotel, crew-friendly shops crew words. The common signs (stall box, pill and round plate, blades) take unflagged words only; arrows, grilles and roof frames may take any. Blades set Chinese top to bottom (a 3-blade stack: three neighbouring words); the round plate a Chinese word of at most 2 characters; box, pill, arrow, grille and small roof frames English or Chinese by hash (English only when it fits: 8, 7, 8, 10, 10 characters); big roof frames Chinese over English. `kr0` (Latin, never vertical) only on a crew grille, its letters in the crew's pink and the 0 brand pink `#ff4f9a` and slashed. State notices carry no words (the list has no State slogans): ruled print lines under their header bar.
- **How it is drawn:** no font file, no OS font, no texture. `sign_font.py` cuts the HK face out of the system's `NotoSansCJK-Bold.ttc` (face 4), fills each character's outline in Blender (CJK at 2 curve steps, Latin at 4) and writes its triangles in 1/1000 em with its advance and box to `unity/Assets/Hardlight/Runtime/Resources/Undercity/sign-words.json` (155 KB, 154 characters, 8,552 triangles in all; a CJK character is about 70). The game draws them as flat faces on the neon material with the solid flag (`SignGlyphs.Text`): +0 materials, +0 textures, crisp at any distance, the shop's colour roles and flicker as before (a dead-segment sign dims one character). The kit signs (ASSET-102 r2) use the same outlines. Licence: `Runtime/Resources/Undercity/OFL-NotoSansCJK.txt` (SIL OFL 1.1), shipped beside the data.
- **Not done:** a subset font file. `fonttools` is not installed on this machine and nothing was installed; the baked outlines replace it. If kr0 wants the font itself in the project (for UI text), `pip install fonttools` then `pyftsubset` on the HK face with the list's characters.

## Look

r2 is set out above. r1, the invented script it replaced:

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
| r2 | 2026-11-22 | Blender 5.3 `sign_font.py`, Noto Sans CJK HK Bold (OFL); Unity `SignGlyphs.Text` | `unity/Assets/Hardlight/Runtime/Resources/Undercity/sign-words.json`; captures `art/hardlight/playtest/undercity-signs-r2/` | 0 | Real words by shop kind on every Undercity sign face (game) and every kit sign (ASSET-102 r2); r1's `sign-glyphs.json` removed. Captures before (r1 glyphs) and after at the game camera, wave-1 street and wave-1 night, plus a shoulder-camera close look. Seen: by day at the chase camera the lime stall plate reads REPAIR; the arrow's word is too small to read there; at the shoulder camera the arrow reads PHARMACY and the lime blade stack 手機 top to bottom. Weak: at night the bloom on the lit fields softens the dark letters (same as r1's glyphs); most stall words are a shape, not text, at the chase camera. kr0 to mark the words (proposed text) and the look. |

## kr0's marks

- 2026-11-22, Review Desk (submission sub-20261122224634-639): **fix**. "This doesn't matter so much I rather have Chinese or English words." r2 replaces the invented glyphs with short real English and Chinese shop words in Noto Sans CJK.
