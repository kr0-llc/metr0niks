---
id: ASSET-077
name: "Safehouse chapel: full-screen animated scenes"
category: ui
status: review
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
canon: []
tags: [ink, hardlight, safehouse, chapel, plants, event, ui, vow, animated, loop, full-screen, cyberpunk-catholic]
canon_tags: []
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
| r1 | 2026-11-20 | Gemini gemini-3.1-flash-image (3 calls, 16:9 2K) + hand compositing (canvas, puppet warp, Playwright, ffmpeg) | `r1/ASSET-077-r1-{a,b,c}.jpg` plates, `-{a,b,c}-poster.jpg`, `-{a,b,c}-loop.mp4` (review), `-{a,b,c}-loop-preview.webp` (desk), `chapel-loop.html`, `lights.json` | 60 (Gemini, 20 a 2K image; 0 Scenario CU) | Three full-screen chapels, each a 24 s seamless 1920x1080 loop. **a Foundry furnace chapel**: a cold furnace vault, slag-glass rose window, a robed scrap-iron saint with a mechanical hand holding a sprout under a cyan neon halo, candles on a workbench altar, a token wall, pallet pews, a sleeping tabby; door to the rainy foundry. **b Overpass shrine**: a corrugated shed shrine under a highway deck, fairy lights, a cloaked mannequin saint blessing, candle shelf with fruit and a water bowl, bucket garden with tomatoes and a lemon tree, a sofa, a tabby washing on a stool. **c Rooftop glasshouse**: rain on coloured glass, a brick apse with a cast-iron saint holding a lantern, rows of tea lights, a fig tree, monstera, hanging charms and paper birds, a cat on a cushion. **Motion (all):** each candle flickers on its own and the room's warm light breathes with them; the neon halo hums, stutters off at 9.3 s and again softly at 20.1 s; dust motes drift in the warm light; plants sway in a draught (warped plate patches); the cat breathes; rain outside. a: the censer swings and smokes, the rose window and its light shaft breathe, chimney steam outside, the door's pink sign buzzes; b: fairy lights twinkle and run a chase at 14 s, drips off the deck, the cat washes its face twice, far neon blocks flicker; c: rain streaks and rivulets slide down the glass, the lantern breathes, the charms turn on their string, far lightning at 15.2 s. In game: `unity/Assets/Hardlight/Art/Safehouse/chapel-{a,b,c}-loop.webm`, posters `Resources/Ui/Safehouse/chapel-{a,b,c}-poster.jpg` (sprites), `ChapelLoops` asset and `ChapelLoops.Pick`. |

## kr0's marks

| Date | Run | Mark | kr0's words | 
| --- | --- | --- | --- |
| 2026-11-20 | spec (no drafts yet) | keep | (none) |

The keep is on the spec stub: no image exists to make canon. Status stays `spec` until drafts are made. kr0 also asked on the same day (GDD-D144, q-safehouse-vows): full-screen, animated like the start screen, Cyberpunk Catholic, friendly.
