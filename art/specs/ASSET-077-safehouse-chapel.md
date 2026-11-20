---
id: ASSET-077
name: "Safehouse chapel: full-screen animated scenes"
category: ui
status: canon
owner: art-director
lore_ids: [faction.crew]
target: ui
size: 1920x1080 full screen (24 s seamless loop plus poster); the focus in the left 53%, the right side quiet under the Safehouse panel
format: webm (VP8, Unity) + mp4 (review) + jpg poster
tool: gemini
model: "art-director's choice (Gemini first, 0 Scenario CU; Scenario only inside the budget)"
credit_budget: 60
reference_images: [art/ui/canon/title-garage-plate-v1.jpeg]
reference_approved_by: ""
canon: [art/ui/canon/chapel-a-plate-v1.jpg, art/ui/canon/chapel-a-poster-v1.jpg, art/ui/canon/chapel-a-loop-v1.mp4, art/ui/canon/chapel-b-plate-v1.jpg, art/ui/canon/chapel-b-poster-v1.jpg, art/ui/canon/chapel-b-loop-v1.mp4, art/ui/canon/chapel-c-plate-v1.jpg, art/ui/canon/chapel-c-poster-v1.jpg, art/ui/canon/chapel-c-loop-v1.mp4]
tags: [ink, hardlight, safehouse, chapel, plants, event, ui, vow, animated, loop, full-screen, cyberpunk-catholic]
canon_tags:
  - "art/ui/canon/chapel-a-plate-v1.jpg | safehouse chapel foundry furnace saint animated loop"
  - "art/ui/canon/chapel-a-poster-v1.jpg | safehouse chapel foundry furnace saint animated loop"
  - "art/ui/canon/chapel-a-loop-v1.mp4 | safehouse chapel foundry furnace saint animated loop"
  - "art/ui/canon/chapel-b-plate-v1.jpg | safehouse chapel overpass shrine garden animated loop"
  - "art/ui/canon/chapel-b-poster-v1.jpg | safehouse chapel overpass shrine garden animated loop"
  - "art/ui/canon/chapel-b-loop-v1.mp4 | safehouse chapel overpass shrine garden animated loop"
  - "art/ui/canon/chapel-c-plate-v1.jpg | safehouse chapel rooftop glasshouse rain animated loop"
  - "art/ui/canon/chapel-c-poster-v1.jpg | safehouse chapel rooftop glasshouse rain animated loop"
  - "art/ui/canon/chapel-c-loop-v1.mp4 | safehouse chapel rooftop glasshouse rain animated loop"
updated: 2026-11-20
---

## Why

kr0, 2026-11-19 (thread): "i like the idea of the safehouses being like a little chapel in the middle of the city or wherever. little pockets of tranquility with plants. when getting to safehouse it's like in slay the spire, you see some art and the player gets a prompt some choice." The rule is [GDD-D144](../../decisions/gdd-decisions.md) (Safehouse vows, Proposed). This spec is the art panel the Safehouse screen shows beside the prompt. The build ships first with a code-drawn placeholder (an arch, a lamp, plant silhouettes); this art replaces it and never blocks the slice.

## Look

kr0, 2026-11-20 (Review Desk, q-safehouse-vows and [GDD-D144](../../decisions/gdd-decisions.md)): "The art of the safe house is important. It's full screen and animated like the start screen. Cyber punk Catholic. Friendly." That overrides the panel size below and the "no real-world religious symbols" line: votive candles, coloured glass, a gentle saint statue with a neon halo and hand-left offerings are in; a crucifix and real church logos stay out. Animated like the ASSET-052 r6 title loops: fixed frame, 24 s seamless, things move inside the picture. A few scenes so repeat visits vary.

Older notes (2026-11-19 stub):

- A small chapel pocket wedged into the megacity: an arched doorway or apse between industrial walls, room for one 8 m mech to kneel or park outside it.
- Plants everywhere the State does not look: vines on pipework, planters made from ammo crates and drone shells, moss on concrete, one small tree.
- Tranquil: warm sodium orange lamp light inside, cool gunmetal and grey city outside; no enemies, no combat, no State red except a distant, small billboard.
- A place to leave a vow: a wall of small hand-left tokens (scrap charms, ribbons, candles). No real-world religious symbols.
- Jet Set Radio and cyberpunk dystopia: Krew pink and cyan only as small graffiti tags or a ribbon; ink washes, bold shapes; Unity draws no lines on it (it is a UI illustration, so the linework is in the art).
- No lettering in the image (engine text carries every word).

## Variants wanted

1. Foundry Belt chapel (first): inside a cold furnace mouth, slag-glass windows.
2. A generic megacity chapel under an overpass (reused by other districts until they get their own).

## Checks (critic)

- Reads as calm at thumbnail size; plants and lamp are the two things seen first.
- State palette for the city (red, gunmetal, white, grey, sodium orange); no crew pink larger than a tag.
- Left 760x760 crop still holds the doorway and the lamp.
- Nothing contradicts `faction.crew` or the lore bible; the place name and any keeper NPC are the lore-writer's to propose (`lore/_proposed/`), not this spec's.

## Status

Spec stub by the architect, 2026-11-19. The art-director drafts into `art/drafts/ASSET-077/`, the critic checks, kr0 marks on the Review Desk. Run `npm run index:build` after this file lands.

## Prompt

`art/prompts/ASSET-077-r1.txt` (a style block plus one block per scene, people-free plates), sent with the canon title garage plate as a style reference by `art/prompts/ASSET-077-gen.mjs` (Gemini gemini-3.1-flash-image, 16:9, 2K, direct over `tools/gemini/client.mjs`, no Grime Micro suffix). Animation: `art/drafts/ASSET-077/r1/chapel-loop.html` (canvas, the ASSET-052 r6 `puppet.js` warp for plate patches, a pure function of t), captured by `art/prompts/ASSET-077-capture.cjs` (Playwright, 600 frames at 25 fps, ffmpeg to MP4 and VP8 WebM).

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 (retired, superseded by r2; in `_retired/r1/`) | 2026-11-20 | Gemini gemini-3.1-flash-image (3 calls, 16:9 2K) + hand compositing (canvas, puppet warp, Playwright, ffmpeg) | `r1/ASSET-077-r1-{a,b,c}.jpg` plates, `-{a,b,c}-poster.jpg`, `-{a,b,c}-loop.mp4` (review), `-{a,b,c}-loop-preview.webp` (desk), `chapel-loop.html`, `lights.json` | 60 (Gemini, 20 a 2K image; 0 Scenario CU) | Three full-screen chapels, each a 24 s seamless 1920x1080 loop. **a Foundry furnace chapel**: a cold furnace vault, slag-glass rose window, a robed scrap-iron saint with a mechanical hand holding a sprout under a cyan neon halo, candles on a workbench altar, a token wall, pallet pews, a sleeping tabby; door to the rainy foundry. **b Overpass shrine**: a corrugated shed shrine under a highway deck, fairy lights, a cloaked mannequin saint blessing, candle shelf with fruit and a water bowl, bucket garden with tomatoes and a lemon tree, a sofa, a tabby washing on a stool. **c Rooftop glasshouse**: rain on coloured glass, a brick apse with a cast-iron saint holding a lantern, rows of tea lights, a fig tree, monstera, hanging charms and paper birds, a cat on a cushion. **Motion (all):** each candle flickers on its own and the room's warm light breathes with them; the neon halo hums, stutters off at 9.3 s and again softly at 20.1 s; dust motes drift in the warm light; plants sway in a draught (warped plate patches); the cat breathes; rain outside. a: the censer swings and smokes, the rose window and its light shaft breathe, chimney steam outside, the door's pink sign buzzes; b: fairy lights twinkle and run a chase at 14 s, drips off the deck, the cat washes its face twice, far neon blocks flicker; c: rain streaks and rivulets slide down the glass, the lantern breathes, the charms turn on their string, far lightning at 15.2 s. In game: `unity/Assets/Hardlight/Art/Safehouse/chapel-{a,b,c}-loop.webm`, posters `Resources/Ui/Safehouse/chapel-{a,b,c}-poster.jpg` (sprites), `ChapelLoops` asset and `ChapelLoops.Pick`. |
| r2 | 2026-11-20 | Gemini gemini-3.1-flash-image, 2 edits (b and c, sent with their r1 plate only; `art/prompts/ASSET-077-r2.txt` via `art/prompts/ASSET-077-edit.mjs`) + hand compositing | `r2/ASSET-077-r2-{a,b,c}.jpg` plates (a is the r1 plate), `-{a,b,c}-poster.jpg`, `-{a,b,c}-loop.mp4`, `-{a,b,c}-loop-preview.webp`, `chapel-loop.html`, `lights.json`; game clips and posters replaced in `unity/Assets/Hardlight/{Art,Resources/Ui}/Safehouse/` (same GUIDs) | 40 (Gemini; 0 Scenario CU) | Every critic item on r1 answered. **c:** plate edit blanks the plaque, the far red sign, the book, keystone and tags; the pink and cyan panes are now amber and green; the blank right wall gets ivy and a herb shelf with a jar candle. Rain, rivulets and the 15.2 s lightning are masked to the glass (the plate's cool grey pixels), so plants, brick and the chimney no longer light or get rain; charm and basket patches made smaller so frames bend less and ropes no longer double. **b:** plate edit blanks the can labels, the floor and crate cards and the red pot; drips no longer fall through the shrine roof; halo off-state no longer smudges. **a:** the doorway billboard is recoloured from crew pink to a dim State red and softened; candle glows no longer sit on the photo wall; the censer and tree patches are tight, so the brick and charm wall stop wobbling. **All:** flame points off the statues and photos; one keyframe per 24 s (no 10 s and 20 s pops); seam difference 0.9 to 1.1 (was 1.9 to 2.1). Left as is: the rose window (a) sits under the panel; the far city neon in b. |

## Critic (r1, 2026-11-20)

[critic](../../feedback/synthetic/critic/2026-11-20-asset-077-r1-chapel.md): b 0.78 pass with fixes (rank 1, default), a 0.74 pass with fixes, c 0.52 fail (lightning slicing plants, rain on plants, glyph marks, crew-colour panes). All fixed in r2.

## kr0's marks

| Date | Run | Mark | kr0's words | 
| --- | --- | --- | --- |
| 2026-11-20 | spec (no drafts yet) | keep | (none) |
| 2026-11-20 | r2 (a, b, c) | keep | "I like all of them" (Review Desk art-asset-077; q-safehouse-chapel-rotation: "All three rotate") |

The first row was the keep on the spec stub. The r2 keep makes all three scenes canon (no stars; the whole run kept): plates, posters and 24 s loops moved from `art/drafts/ASSET-077/r2/` to `art/ui/canon/chapel-{a,b,c}-{plate,poster,loop}-v1.*` (a Foundry furnace chapel, b overpass shrine, c rooftop glasshouse). The game reads its own copies under `unity/Assets/Hardlight/{Art,Resources/Ui}/Safehouse/`, untouched. The loop's source `chapel-loop.html` and `lights.json` stay in `art/drafts/ASSET-077/r2/` (the html still names the plates by their old r2 file names, so a re-capture needs the plates copied back or its `plate:` paths pointed at `art/ui/canon/`). kr0 also asked on the same day (GDD-D144, q-safehouse-vows): full-screen, animated like the start screen, Cyberpunk Catholic, friendly.
