---
id: ASSET-052
name: "Title diorama: the Krew garage at night as a cutaway stage set"
category: ui
status: review
owner: art-director
lore_ids: [place.chop-shop, faction.crew, char.dao-mandela, char.spooky-j, char.dz33, frame.breaker]
target: key-art
size: 2752x1536
format: jpg
tool: gemini
model: "gemini-3.1-flash-image"
credit_budget: 100
reference_images: [art/levels/megacity/canon/crew-garage-v1.jpg, art/characters/breaker/canon/turnaround-v1.jpg, art/characters/dao-mandela/canon/sheet-v1.jpg, art/characters/spooky-j/canon/sheet-v1.jpg, art/characters/dz33/canon/sheet-v1.jpg, art/levels/megacity/canon/undercity-stacks-v1.jpg, art/levels/megacity/canon/uplink-tower-v1.jpg, art/levels/megacity/canon/black-market-street-v1.jpg]
canon: []
tags: [hardlight, ui, title, splash, diorama, garage, ink, parallax, key-art, animated, loop, rooftop, uplink, undercity]
canon_tags: []
updated: 2026-11-16
---

## Why

Hardlight UI redesign from scratch (kr0, 2026-11-13: "i like the splash screen with art idea it had"). kr0 picked title option A on 2026-11-03: logo bottom-left over the city art, one CONTINUE button, the rest as text links, with "Try to have the concept art be animated like a diorama we watch people move around the scene working etc". This is the art the title screen sits on; the UI design thread makes the mockups. kr0's fix of 2026-11-15 widens it: other Krew diorama scenes may serve the title (not only the garage), and at least one must be animated. The garage Look bullets below still hold for garage scenes; other scenes keep the same ink look, crew colours, calm lower-left and "each person once" rules.

## Look

- Ink look (`art/style/hardlight-ink.md`): wobbly black line, flat watercolour washes, cream paper grain, muted indigo night; neon the only saturated light.
- Inside the Chop Shop (canon exterior `crew-garage-v1.jpg`) at night, as a diorama: slightly high three-quarter or straight-on cutaway, the whole bay readable like a stage set.
- Breaker (canon turnaround) on its gantry centre-right, the biggest shape; Spooky J welding on the gantry; Dao Mandela at the parts counter; Dz33 at the cyan holo-table; each as on their canon sheet.
- A roll-up shutter half open to the wet neon street (pink and cyan, rain).
- Lower-left third calm and dark: no people, no bright light (logo and menu go there).
- Exactly four people, clean separate silhouettes with space around them (animated in engine later).
- Crew colours only (pink `#ff4f9a`, cyan `#38e1ff`, slate); no government red, no sodium orange inside. Scale: people a quarter of the 8 m mech.
- No text, logos or brand marks (Dz33's laptop on her canon sheet carries a real-brand logo; the prompt asks for none).

## Prompt

`art/prompts/ASSET-052-r1.txt` (base prompt plus one variant line per image, A to C), `art/prompts/ASSET-052-r2.txt` (layered plates, one Gemini conversation of four turns), `art/prompts/ASSET-052-r3.txt` (kr0's fix: three new scenes A to C from canon concept art, plus a people-free plate D of the scene picked for animation), `art/prompts/ASSET-052-r4.txt` (one fix edit of r3-a: the canon Breaker in place of the wrong mech). Run over `tools/gemini/client.mjs` with a small script (16:9, 2K), because `art:gemini` appends the Grime Micro style, which is wrong for the ink look.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-13 | Gemini gemini-3.1-flash-image direct (proxy key; 16:9, 2K, 2752x1536; 5 canon refs) | ASSET-052-r1-a.jpeg, ASSET-052-r1-b.jpeg (+ `-web.jpg`); retired `r1/_retired/ASSET-052-r1-c.jpeg` | 0 Scenario CU (3 Gemini image calls) | Kept 2. a: high three-quarter dollhouse cutaway on cream paper, Breaker centre-right under the gantry, Spooky J welding on the catwalk, Dz33 at the cyan holo-table, half-open shutter to the pink neon street; lower-left is calm (cream paper margin and empty floor, not dark). Faults: a fifth person (a second Dao in an olive jacket at the counter), mech not inside the gantry frame. b: straight-on cutaway, darker lower-left with a few crates; same extra Dao, the Breaker has a cannon on both arms (canon: spike right), letter-like wall tags top right. Dropped c: not a cutaway, Dao missing, Spooky J not welding, Dz33 away from the table, a rooftop watcher and a small drone copied from the exterior ref. No government red in any. |
| r2 | 2026-11-13 | Gemini gemini-3.1-flash-image direct, one 4-turn conversation (turn 1 with 5 canon refs; turns 2 to 4 split the turn-1 image) | ASSET-052-r2-full.jpeg, -plate-back.jpeg, -plate-mid.jpeg, -plate-front.jpeg (+ `-web.jpg`) | 0 Scenario CU (4 Gemini image calls) | Layering experiment; the model can only half do it. full: exactly four people, Breaker right (spike right, cannon left), Spooky J welding, Dz33 at the holo-table, Dao alone at the counter; but the two street neon signs print the hex codes from the prompt as text, and the lower-left is a crate on cream paper. back plate: good clean empty bay and shutter, but it invents big graffiti lettering on the back wall. mid plate: mech, Spooky J, Dz33 and holo-table on flat green, yet it keeps the shutter wall, roof and part of the floor (needs hand masking). front plate: fails, it is the room again with only Dao, not a cut-out of the counter. Finding: plates do not line up pixel-perfect and isolation is unreliable; for parallax, paint one keeper and mask plates by hand, or cut the people from a kept frame. Lesson: no hex codes in prompts. |
| r3 | 2026-11-16 | Gemini gemini-3.1-flash-image direct (16:9, 2K; canon refs per scene in the prompt file) + hand compositing (PIL difference matte, canvas, Playwright, ffmpeg) | kept: ASSET-052-r3-c-uplink-rooftop.jpeg, ASSET-052-r3-d-uplink-rooftop-plate.jpeg (+ `-web.jpg`), `r3/layers/ASSET-052-r3-c-layer-spooky-j.png`, `-dz33.png`, `r3/animated-preview.html`, ASSET-052-r3-c-uplink-rooftop-loop.mp4; retired `r3/_retired/ASSET-052-r3-a-undercity-cutaway.jpeg`, `-b-bay-from-behind.jpeg`, `r3/layers/_retired/...-dz33-holo.png` | 0 Scenario CU (4 Gemini image calls) | kr0's fix: new scenes and animation. c (uplink rooftop, new): the Krew on an undercity roof in the rain watching the uplink node mid-hack, pink and cyan broadcast rings from its dish; the Breaker (spike and cannon, from behind) at the roof edge, Spooky J crouched at its cannon arm with a toolbox, Dz33 cross-legged with a laptop on the next roof; exactly two people; red only on the tower's lamps; lower-left dark roof with a cable reel. Faults: letter-like tags on the mech's back plate (as on the canon sheet), glyph blocks on the tower's pink screen (as on the canon tower) and Dz33's hologram. d: the same image with the people removed, aligned to about a pixel; it also drops Spooky J's toolbox and adds a roof vent where Dz33 sat. **Animated:** the people cut from c with a difference matte against d, limited by a hand polygon, lie on d; `animated-preview.html` draws it on a canvas as a 4 s seamless loop (pure function of time): pulsing broadcast rings, blinking State lamps, the mech's back ports breathing, a cyan sign flicker, Spooky J leaning into the joint with two spark bursts, Dz33 breathing and typing under a drawn text-free hologram, puddle ripples, rain in two depths, a slow camera drift; rendered with Playwright to the 4 s 1280x714 MP4. Dropped a (undercity cutaway): best diorama layout but the garage mech was the grey crab robot from the garage concept, not the Breaker (fixed in r4). Dropped b (bay from behind the mech): two rotary cannons (canon: spike and cannon) and letter graffiti on the wall and shoulder. |
| r4 | 2026-11-16 | Gemini gemini-3.1-flash-image direct, one edit (inputs r3-a and the Breaker turnaround) | ASSET-052-r4-a-undercity-cutaway.jpeg (+ `-web.jpg`) | 0 Scenario CU (1 Gemini image call) | Kept. Cross-section of one undercity stack under the viaduct in the rain: the garage on the ground floor with the canon Breaker (cannon and spike, pink lens) in its gantry and Spooky J welding its shoulder (cyan sparks); Dao Mandela at a workbench under a lamp on the first floor; Dz33 on the roof with a laptop by a small dish; exactly three people. Lower-left is a dark empty roof (the logo spot). Neon on the walls is a blank star, gear and plain glowing shapes. Faults: Spooky J reads small and young at this scale; Dz33's hologram has tiny glyphs; a cream paper margin all round (crop for the title). Layer-ready: each room is its own box, so it can take the same plate plus cut-people treatment as r3-c. |

## Critic (2026-11-13)

Nothing passes clean ([critic](../../feedback/synthetic/critic/2026-11-13-hardlight-ui-r2.md)): r1 a and b show five people (an extra Dao), b has cannon on both Breaker arms; r2-full prints colour codes as sign text (best bet after retouching the signs); the r2 plates are not clean cut-outs.

## kr0's marks

2026-11-15 (Review Desk, sub-20261115232120-854): **fix**, "this looks ok for now but try to get the scene to be animated. give other diograma scene to use for the title screen. pull from concept art if required." Run r3 (and the r4 fix) answers it.
