---
id: ASSET-082
name: Garage UI rework, three layout directions (A Overwatch loadout, B JSR graffiti workshop, C State-terminal hack rig)
category: ui
status: spec
owner: art-director
lore_ids: [place.garage, faction.crew, char.dao-mandela, char.dz33, char.spooky-j, frame.breaker, frame.longshot]
target: concept
size: 1920x1080
format: jpg
tool: scenario
model: ""
credit_budget: 100
reference_images: [art/ui/canon/title-poster-v1.jpg, art/ui/canon/title-garage-plate-v1.jpeg, art/ui/canon/garage-bay-v1.jpeg, art/ui/canon/garage-shelf-v1.jpg, art/ui/canon/garage-powers-v1.jpg, art/characters/breaker/canon/turnaround-v1.jpg, art/characters/longshot/canon/turnaround-v1.jpg, art/characters/spooky-j/canon/sheet-v1.jpg, art/characters/dz33/canon/sheet-v1.jpg, art/characters/dao-mandela/canon/sheet-v1.jpg, art/hardlight/garage-pass/after/10-parts-arm-r.png, art/hardlight/garage-pass/after/30-powers-dz33.png, art/hardlight/garage-pass/after/31-next-raid-dao.png, art/hardlight/garage-pass/after/60-bay-no-ui.png]
canon: []
tags: [hardlight, ui, garage, concept, rework, loadout, overwatch, jet set radio, dystopia, terminal, hero gallery]
canon_tags: []
updated: 2026-11-20
---

## Why

kr0 on the Review Desk, `q-garage-finish` (2026-11-20, "Another pass"): "I only see the new item pictures. I think garage looks bad. I can't see the comparison the picture is black. This ui needs major rework." Step 1 of the BOARD plan "Garage UI rework": three full-screen layout directions, kr0 picks one (or mixes) on the desk; the UI rebuild follows the pick. kr0 rejects the ASSET-056 result as built, so these may depart from it (the shelf, the top tab bar, the paper buttons). Diagnosis of today's garage: BOARD "Garage UI rework: plan".

## What every mockup must show

Each direction is one 16:9 paint-over of the **PARTS view**, plus one small inset (or second image) showing how **POWERS** and **NEXT RAID** open. Same content in all three, so kr0 compares layout and look, not features:

- **The mech is the hero.** The Breaker (canon turnaround: pink and cream plates, one pink eye, gatling arm, drill arm) whole, head to feet, at least 55% of the screen height, never cropped by a panel, lit as the brightest thing on screen.
- **FRAME selector:** BREAKER (picked, YOUR FRAME) and LONGSHOT greyed, hatched, stamped **NOT YET AVAILABLE**, clearly not clickable. Room for more frames later.
- **Slot rail:** CORE, ARM R, ARM L, SHOULDER, LEGS, REACTOR, each a big icon plus label, the picked slot obvious; slots sit on or point at the mech's body where possible.
- **Part cards** for the picked slot (at least 3): the ASSET-043 item art large, name, price or FITTED / OWNED, a rarity chip; one card picked; the action (BUY · 79 or FITTED) next to the picked card, with ARMOUR, SPEED, HEAT bars.
- **Scrap count** (e.g. 450 SCRAP), big and in one fixed place.
- **Three crew tabs:** PARTS · SPOOKY J, POWERS · DZ33, NEXT RAID · DAO, each with its crew member's face from the canon sheet.
- **DROP IN**: the one primary action, the strongest pink on the screen.
- **POWERS and NEXT RAID:** show how they open (slide-in, a crew member steps forward, a screen takes over) without covering the mech's head or the owner of the tab: Dz33 in shot on POWERS, Dao in shot on NEXT RAID.
- Secondary only, small: SAVE CODE, COLLECTION, BACK.

## Look (all three)

- **Ink pillars** (`art/style/hardlight-ink.md`): hand-inked, watercolour-washed comic, heavy outlines; the quality bar is the title poster (`title-poster-v1.jpg`), not today's 3D bay captures. Never glossy 3D, never flat corporate UI.
- **Palette roles:** crew pink `#ff4f9a` and cyan `#38e1ff` are the Krew's (UI accents, tags, the mech's glow); State red `#e0283c`, gunmetal `#3b4048`, white and grey only on State things (a stolen State terminal, a seized barrier, a hazard band); sodium orange `#ff9a2e` is street and lamp light only. Never red on the crew mech. Night wash indigo `#5a5f8a`, cream paper `#f4ecdc`.
- **Readable:** UI text 22 px or more at 1080p, one clear eye path: mech, then picked card, then DROP IN. At most two UI panel shapes per screen. Calm behind the UI: the background drops in value or blurs where UI sits.
- **The title's animation language:** each mockup notes (in the run log, not drawn) what moves: the title's slow push, idle crew loops (weld, type, count), neon breathe, rain; the UI enters with an ink wipe or a stamp, never a bounce.
- **The crew:** Spooky J (welding goggles, afro, apron), Dz33 (short, blonde, green hoodie, headphones, Netsight rig), Dao Mandela (cornrows, khaki jacket, counter and lamp) from their canon sheets; drawn as people in the scene or as portrait plates, never flat standees.
- **Cyberpunk dystopia:** the bay is a squat under a viaduct (lore `place.garage`), State surveillance outside (a red camera eye, a sodium street through the shutter), the Krew's graffiti inside.

## Directions

**A "Overwatch loadout" (hero gallery).** The Breaker stands centre-stage on a lit turntable, three-quarter view, against a dimmed, out-of-focus bay. Left: a vertical slot rail of six big icon tiles, each with a thin leader line to its spot on the mech. Bottom: a horizontal carousel of tall part cards (the picked one raised and larger, neighbours fan back). Top-left: FRAME as a row of frame portraits like a hero select (Breaker lit, Longshot dark silhouette with NOT YET AVAILABLE). Top: the three crew tabs as portrait chips; scrap top-right. DROP IN bottom-right, huge. POWERS: the camera swings to Dz33's rig, the cards become four holo tiles in a fan beside her. NEXT RAID: Dao's job sheet slides in from the right as a clipped paper card, Dao in frame behind it.

**B "JSR graffiti workshop" (diegetic).** The UI is painted onto the bay. Slots are spray-stencilled tags on the floor and pillars around the mech; part cards are stickers and paste-ups slapped on a plywood board beside it, the picked one a fresh pink paste-up; scrap is chalk tally on a crate; crew tabs are three spray-painted portrait stencils on the shutter; DROP IN is a huge pink wildstyle-shaped arrow tag (the label in clean block letters) on the floor pointing out the open shutter. FRAME: two frame stencils on the back wall, Longshot's crossed out with hazard tape and a NOT YET AVAILABLE sticker. Flat bold colour masses, thick black outlines, chunky shapes, a tilted low camera. POWERS: Dz33 sprays a holo stencil wall; NEXT RAID: Dao slaps a wanted-poster job sheet on the shutter.

**C "Hacked State terminal" (dystopian rig).** The whole screen is the Krew's hack rig: a stolen State terminal frame (gunmetal bezel, red State mark taped over and sprayed pink) through which you see the bay; scanlines, CRT glow and cyan Netsight lines over the mech, which is outlined like a target being "rebuilt". Slots are six bracketed holo callouts on the mech; part cards are scrolling cyan data cards in a side column; scrap is a ledger readout; crew tabs are three webcam feeds (Spooky J, Dz33, Dao) along the top; FRAME is a frame-file list with the Longshot "file" locked behind a red padlock and NOT YET AVAILABLE. Rain and sodium light through a shutter slit. DROP IN is a big pink key-press panel. POWERS: Dz33's feed goes full-screen as the Netsight; NEXT RAID: Dao's feed opens a map-and-contract window.

The art-director may swap one direction for a stronger idea, if it keeps the must-show list and says why in the run log.

## Prompt

Prompt files: `art/prompts/ASSET-082-r1-{A,B,C}.txt`, each a shared block plus its direction block. Reference images in order: the title poster (quality and ink bar), the canon Breaker and Longshot turnarounds, the three crew sheets, `garage-bay-v1.jpeg` (the room), and the ASSET-043 card art in `Resources/HlItemCards/` for the cards.

**Shared block (all three):** "Full-screen 16:9 video game garage menu, 1920x1080, a paint-over UI mockup on an illustrated scene. Hand-inked comic art, heavy black brush outlines, hatching, watercolour washes, night cyberpunk. A pink and cream bipedal mech about 8 m tall stands whole in the centre, head to feet, one pink eye, a gatling arm and a drill arm. A squatted mech garage under a concrete viaduct, rain outside an open shutter, sodium orange street light, a red State surveillance camera outside. Crew pink #ff4f9a and cyan #38e1ff accents; no red on the mech. Large, bold, readable UI. UI labels only, in English, short, in a bold comic display font: [the label list for that direction]. No other words, no letters on walls, signs, screens, posters, clothes or the mech; any sign is blank or a pictogram."

**A block:** "Hero-select loadout screen in the style of a modern team shooter's hero gallery: the mech centre-stage on a lit turntable, background dimmed and softly blurred; left, a vertical rail of six large icon tiles with thin leader lines to the mech's body; bottom, a horizontal carousel of tall trading-card style part cards, the selected card raised and larger; top-left, two frame portraits, the second dark and greyed with a stamp; top, three round crew portrait chips; huge pink button bottom-right."

**B block:** "Diegetic graffiti workshop in the spirit of a late-90s cel-shaded skate game: flat bold colour masses, thick black outlines, chunky exaggerated shapes, low tilted camera; the menu is painted into the room: spray stencils on the floor around the mech, stickers and paste-ups on a plywood board as item cards, chalk tallies on a crate, three spray-painted portrait stencils on the shutter, a huge pink arrow tag on the floor pointing out the shutter."

**C block:** "The screen is a hacker's stolen government terminal: thick gunmetal bezel round the edge with a red emblem taped over and sprayed pink, CRT scanlines and glow, cyan wireframe target lines over the mech, six bracketed holo callouts on its body, a side column of cyan data cards, three small webcam feed windows along the top showing three crew members, a locked file icon with a red padlock, a big pink key panel bottom-right; rain through a shutter slit, oppressive brutalist mood."

**Label lists (the only words allowed):** 450 SCRAP; PARTS · SPOOKY J; POWERS · DZ33; NEXT RAID · DAO; FRAME; BREAKER; YOUR FRAME; LONGSHOT; NOT YET AVAILABLE; CORE; ARM R; ARM L; SHOULDER; LEGS; REACTOR; MINIGUN; SHOTGUN; RAIL RIFLE; FITTED; BUY · 44; RARE; EPIC; ARMOUR; SPEED; HEAT; DROP IN; SAVE CODE; BACK.

**Text rule (art bible, "Text in images"):** image models ignore "no text", so the only words in a mockup are those UI labels, in English. Every other surface is blank or a pictogram. After generation, the art-director redraws every label in the game's own fonts (Bangers, Patrick Hand SC) in post (the ASSET-056 HTML-over-plate path is fine: generate the scene and frame without labels, then lay the labels on), and paints out any stray or garbled letters. Text an image model wrote is never lore (`lore/style.md`). The Metr0niks name, if shown, has a pink slashed 0.

## Runs

Budget 100 Scenario CU (Gemini direct through the proxy costs 0 CU and may be used first; log either in `art/spend.md` if it spends CU). Plan: r1 is 3 directions x 2 candidates of PARTS, plus 1 POWERS/NEXT RAID inset per direction = 9 images; a separate `critic` agent keeps the better PARTS candidate per direction and checks each against the must-show list, the palette roles and the text rule. Drafts in `art/drafts/ASSET-082/r1/`; the three picks go on the Review Desk as one item with a question card (A, B, C, or mix), synced before kr0 is told.

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |

## kr0's marks

(none yet)
