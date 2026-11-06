# Hardlight ink style guide

The look of Hardlight Raid, for every agent and art run. Working version, 2 November 2026, built from kr0's picks: the ink boards (`art/boards-hardlight/ink-*.jpg`), Tim-o's art (`art/characters/tim-o/`) and kr0's marks (`feedback/human/2026-11-02-megapolis-battlefields.md`). Rules marked **canon** are kr0's word; the rest is *working* until kr0 marks the reference sheets. The palette and the red-government rule also live in `art/bible.md`; this page is the Hardlight ink detail. Grime Micro is the voxel prototype's look, not this one.

Artboard with every sheet, tabbed by unit: `art/reviews/hardlight-reference-r3.html`. Short lore per unit: `art/style/unit-lore.md` (proposed).

## Pillars

- **A comic drawn on paper.** Every frame looks inked by hand and washed with watercolour on cream paper. Never glossy 3D, never photo detail.
- **Whose street is this?** Crew machines are hand-made, asymmetric and loved; government machines are issued, symmetric and identical. Colour says the same thing at a glance: crew colours vs government red.
- **Huge city, readable fight.** Mechs are 8 m; the city dwarfs them. Battles happen in wide spaces with many units, and each unit still reads by silhouette and one colour block.

## Line, wash and paper

- **Line:** black ink, slightly wobbly, confident; thicker on outer silhouettes, thinner on panel seams. No pure-vector perfection.
- **Wash:** flat watercolour fills with soft blooms and visible edges; at most two tones per surface (base and shadow). Shadows under units are soft wash puddles.
- **Paper:** cream paper (`#f4ecdc` working) shows through, with visible grain. Reference sheets sit on clean cream; scenes are washed edge to edge.
- **Night scenes:** muted indigo and slate washes, rain streaks, layered blue haze for depth. Neon and lasers are the only saturated light.
- **No text:** the image model never draws words, labels, captions or panel borders. Signage and labels are added in engine or on the review page (`art/bible.md`, Text in images).

## Palette

| Role | Colour | Hex |
| --- | --- | --- |
| Paper | cream | `#f4ecdc` *working* |
| Night wash | muted indigo | `#5a5f8a` *working* |
| Detail wash | slate grey | `#8a93a3` *working* |
| Brand, crew neon, crew tags | hot pink | `#ff4f9a` (**canon**) |
| Crew neon, holograms, Netsight | cyan | `#38e1ff` *working* |
| Government units and lasers | red | `#e0283c` (**canon** colour, working hex) |
| Government frames | dark gunmetal | `#3b4048` *working* |
| Warnings on government units | hazard yellow and black bands | *working* |
| Street light only | sodium orange | `#ff9a2e` *working* |

Rules: pink and cyan belong to the crew; red belongs to the government (**canon**, kr0). Crew shots are pink or cyan beams; government shots are red. Never red on a crew mech; never pink or cyan on a government unit.

## Crew shape language

- Rounded, chunky, friendly; mismatched salvaged panels, bolted repairs, hand-painted crew graffiti.
- One glowing lens (pink, cyan or the frame's accent), one big readable weapon or tool per arm.
- Each co-op player has their own frame with its own colour family: Tim-o salmon and sage, Breaker pink and slate, Runner pale grey and cyan, the support frame lime and olive, Longshot burnt orange and tan.
- Tim-o is the design anchor: round torso, single eye, reactor pack with two tall cylinders (`art/characters/tim-o/turnaround/four-view.png`, `sheet.png`).

## Government shape language

- Hard angles, symmetric, matching panels, many small red lamp eyes, black and yellow hazard bands.
- Red armour on dark gunmetal frames; lasers are thin bright red beams.
- Menace scales with rank: drones and Tick drones are blunt and simple, walkers are heavy and animal-like, the Enforcer is a cold mirror of a crew mech, the Warden is a predatory giant.

## Scale

- Crew mech: **8 m**, the scale unit (kr0, 2 November 2026: "lets make the mechs 8m for now"; it was 10 m). Up to 4 crew mechs in a fight (kr0).
- Enemy heights keep their ratio to the mech (from the GDD and `art/voxel-boards/b-grime-micro.png`): riot drone about 5.3 m across, police walker about 6.5 m, rooftop sniper about 5 m, Tick drone about 2.7 m, Bulwark about 7 m, Enforcer about 8 m, Warden about 28 m.
- Cues: a door 2 m, a street lamp 6 m, a mech about two and a half trucks tall, a tenement floor 3 m, towers 200 to 800 m.

## Reference sheet standard (360 turnaround)

- One unit per sheet, five full-body views in one row at one scale: front, left side, back, three-quarter front, three-quarter rear. This is the layout of the top row of Tim-o's `sheet.png`.
- Cream paper, soft shadow puddle under each view, no text, 21:9 at 2K.
- References sent with every run, in this order: Tim-o's sheet (layout), the ink board for the faction (`ink-enemies.jpg` or `ink-players-b.jpg`), then the unit's last kept sheet.
- Prompt template: `art/prompts/_turnaround-template.txt`, with the unit description first.

## Reference sheets (round 2; canon where marked)

| Unit | Side | Spec | Sheet |
| --- | --- | --- | --- |
| Tim-o | crew | ASSET-012 | **canon** `art/characters/tim-o/canon/turnaround-ink-v1.jpg` |
| Breaker | crew | ASSET-013 | **canon** `art/characters/breaker/canon/turnaround-v1.jpg` |
| Runner (canine, transforms; **canon**: three sheets in `art/characters/runner/canon/`) | crew | ASSET-014 | `art/drafts/ASSET-014/turn-r2/ASSET-014-turn-r2.jpg`, transform `art/drafts/ASSET-014/transform-r1/ASSET-014-transform-r1.jpg`, sprint mode `art/drafts/ASSET-014/sprint-r1/ASSET-014-sprint-r1.jpg` |
| Tender | crew | ASSET-015 | **canon** `art/characters/tender/canon/turnaround-v1.jpg` |
| Longshot | crew | ASSET-016 | **canon** `art/characters/longshot/canon/turnaround-v1.jpg` |
| Riot drone | government | ASSET-005 | **canon** `art/characters/riot-drone/canon/turnaround-v3.jpg` (all four takes in `art/characters/riot-drone/canon/`) |
| Police walker | government | ASSET-006 | **canon** `art/characters/police-walker/canon/turnaround-v2.jpg` (no turret) |
| Rooftop sniper | government | ASSET-007 | **canon** `art/characters/rooftop-sniper/canon/turnaround-v1.jpg` |
| Tick drone | government | ASSET-008 | **canon** `art/characters/tick-drone/canon/turnaround-v1.jpg` |
| Bulwark | government | ASSET-009 | **canon** `art/characters/bulwark/canon/turnaround-v1.jpg` |
| Warden (boss, quadruped) | government | ASSET-010 | **canon** `art/characters/warden/canon/turnaround-v1.jpg` |
| Enforcer | government | ASSET-011 | **canon** `art/characters/enforcer/canon/turnaround-v1.jpg` |

When kr0 keeps a sheet it moves to `art/characters/<name>/canon/` and that character's `reference.html`, and this table points there.

## Level concept art

- **One sprawling metropolis (kr0, 2 November 2026):** the three battle areas are not separate maps. They sit inside one generated megacity among ordinary blocks, with the skyline running to the edge: the avenue canyon (a 120 m avenue between 200 to 400 m towers), the plaza siege (a plaza about 300 m across with towers, domes, a skybridge and room for the 28 m Warden) and the stacked interchange (four curving decks at 24 to 96 m on huge pillars, with a broken span as a ramp). Metro Lab (`unity/Assets/MetroLab/`, scene `MetroLab.unity`) generates it.
- **Level references (latest):** avenue canyon `art/levels/megacity/canon/avenue-canyon-v4.jpg`, plaza siege `art/drafts/ASSET-004/ink-r6/ASSET-004-ink-r6.jpg`, stacked interchange `art/levels/megacity/canon/stacked-interchange-v6.jpg`. Earlier kept take of the avenue: `art/levels/megacity/canon/avenue-canyon-v3.jpg`. Canon concept art (kr0 keep, 2026-11-06): avenue canyon v1 to v4, stacked interchange v1 to v6, plaza siege v1 to v3, all in `art/levels/megacity/canon/`; the plaza siege ink-r6 stays a draft.
- **Level rule (kr0):** units come from the reference sheets, and at most 4 crew mechs fight. Send the unit sheets as reference images with the scene.
- Battle spaces are wide and layered; haze separates depth layers.
- **Megacity planning and building types (proposed, 2026-11-02):** rules in `design/city-planning.md`. Concepts: city map `art/drafts/ASSET-018/r1/`, street under highway and El `ASSET-019`, hospital `ASSET-020`, tech conglomerate HQ `ASSET-021`, cybernetic factory `ASSET-022`, power plant and data centre `ASSET-023`, police precinct and surveillance spire `ASSET-024`, junction station over the avenue `ASSET-025` (all under `art/drafts/`).

## Signs and lettering

Proposed until kr0 accepts it (kr0's answers, 2026-11-02, `feedback/human/2026-11-02-poi-trim-concepts-r1.md`).

- Signs are Chinglish: English mixed with Chinese characters. Multilingual puns are welcome.
- State propaganda (`faction.government`) is red constructivist, with smiles and slogans like "Unity is mandatory". The smile hides the dystopia; keep it cheerful and diverse-looking.
- Megacorp ads (`faction.megacorps`) are glossy cyan and magenta, drawn as their own section, never mixed with State posters.
- Crew tags (`faction.crew`) are pink and cyan.
- Final sign text is set in engine. Image-model lettering is reference only and never canon.
- A kr0 easter-egg sign is allowed. Write it kr0, with the 0 pink (#ff4f9a).
- Avoid anything that reads as a real film poster or brand.

## Prompting notes

- Gemini 3.1 Flash Image on Scenario holds the ink look well with two or three reference images.
- An old draft as a reference image pins the composition: drop it when asking for a different scale or design (the police walker stayed a van until the van board was removed).
- Words like "riot" next to weapons can trip the safety filter; "patrol" and "security" pass.
- The model still writes view labels on some sheets and tags like "TAG" on graffiti; check every sheet for text.
- For a scene, send the scene's last draft first, then each unit's sheet, and name each unit by its reference number in the prompt; nine references at 21:9 can hit the token limit, so drop to six or set thinking to MEDIUM.
- Redesign from words, without the old sheet, when a fix changes the body plan (the van walker, the two-legged Warden).
