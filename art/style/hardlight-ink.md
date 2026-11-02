# Hardlight ink style guide

The look of Hardlight Raid, for every agent and art run. Working version, 2 November 2026, built from kr0's picks: the ink boards (`art/boards-hardlight/ink-*.jpg`), Tim-o's art (`art/characters/tim-o/`) and kr0's marks (`feedback/human/2026-11-02-megapolis-battlefields.md`). Rules marked **canon** are kr0's word; the rest is *working* until kr0 marks the reference sheets. The palette and the red-government rule also live in `art/bible.md`; this page is the Hardlight ink detail. Grime Micro is the voxel prototype's look, not this one.

Artboard with every sheet, tabbed by unit: `art/reviews/hardlight-reference-r1.html`.

## Pillars

- **A comic drawn on paper.** Every frame looks inked by hand and washed with watercolour on cream paper. Never glossy 3D, never photo detail.
- **Whose street is this?** Crew machines are hand-made, asymmetric and loved; government machines are issued, symmetric and identical. Colour says the same thing at a glance: crew colours vs government red.
- **Huge city, readable fight.** Mechs are 10 m; the city dwarfs them. Battles happen in wide spaces with many units, and each unit still reads by silhouette and one colour block.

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
- Menace scales with rank: drones and Scuttlers are blunt and simple, walkers are heavy and animal-like, the Enforcer is a cold mirror of a crew mech, the Warden is a predatory giant.

## Scale

- Crew mech: 10 m, the scale unit. kr0 floated a smaller mech as the alternative to a bigger city; that is kr0's call.
- Enemy heights (from the GDD and `art/voxel-boards/b-grime-micro.png`): riot drone 6.6 m across, police walker 8.1 m, rooftop sniper 6.3 m, Scuttler 3.4 m, Bulwark 8.8 m, Enforcer about 10 m, Warden about 35 m.
- Cues: a door 2 m, a street lamp 6 m, a truck about a third of a mech's height, a tenement floor 3 m, towers 200 to 800 m.

## Reference sheet standard (360 turnaround)

- One unit per sheet, five full-body views in one row at one scale: front, left side, back, three-quarter front, three-quarter rear. This is the layout of the top row of Tim-o's `sheet.png`.
- Cream paper, soft shadow puddle under each view, no text, 21:9 at 2K.
- References sent with every run, in this order: Tim-o's sheet (layout), the ink board for the faction (`ink-enemies.jpg` or `ink-players-b.jpg`), then the unit's last kept sheet.
- Prompt template: `art/prompts/_turnaround-template.txt`, with the unit description first.

## Reference sheets (round 1, not canon yet)

| Unit | Side | Spec | Sheet |
| --- | --- | --- | --- |
| Tim-o | crew | ASSET-012 | `art/drafts/ASSET-012/turn-r1/ASSET-012-turn-r1.jpg` |
| Breaker | crew | ASSET-013 | `art/drafts/ASSET-013/turn-r1/ASSET-013-turn-r1.jpg` |
| Runner | crew | ASSET-014 | `art/drafts/ASSET-014/turn-r1/ASSET-014-turn-r1.jpg` |
| Support frame (unnamed) | crew | ASSET-015 | `art/drafts/ASSET-015/turn-r1/ASSET-015-turn-r1.jpg` |
| Longshot | crew | ASSET-016 | `art/drafts/ASSET-016/turn-r1/ASSET-016-turn-r1.jpg` |
| Riot drone (patrol bot) | government | ASSET-005 | `art/drafts/ASSET-005/turn-r2/ASSET-005-turn-r2.jpg` |
| Police walker (heavy loader) | government | ASSET-006 | `art/drafts/ASSET-006/turn-r3/ASSET-006-turn-r3.jpg` |
| Rooftop sniper (bounty sniper) | government | ASSET-007 | `art/drafts/ASSET-007/turn-r2/ASSET-007-turn-r2.jpg` |
| Scuttler | government | ASSET-008 | `art/drafts/ASSET-008/turn-r2/ASSET-008-turn-r2.jpg` |
| Bulwark | government | ASSET-009 | `art/drafts/ASSET-009/turn-r2/ASSET-009-turn-r2.jpg` |
| Warden (boss) | government | ASSET-010 | `art/drafts/ASSET-010/turn-r2/ASSET-010-turn-r2.jpg` |
| Enforcer | government | ASSET-011 | `art/drafts/ASSET-011/turn-r1/ASSET-011-turn-r1.jpg` |

When kr0 keeps a sheet it moves to `art/characters/<name>/canon/` and that character's `reference.html`, and this table points there.

## Level concept art

- **Kept (kr0):** avenue canyon, `art/drafts/ASSET-002/ink-r2/ASSET-002-ink-r2.jpg`: the reference for a street battle, red government line, crew in the foreground.
- **Under review:** plaza siege `art/drafts/ASSET-004/ink-r4/ASSET-004-ink-r4.jpg`, stacked interchange `art/drafts/ASSET-003/ink-r4/ASSET-003-ink-r4.jpg`.
- Battle spaces are wide and layered: long avenues, plazas hundreds of metres across, stacked decks. Haze separates depth layers; the skyline runs to the horizon.

## Prompting notes

- Gemini 3.1 Flash Image on Scenario holds the ink look well with two or three reference images.
- An old draft as a reference image pins the composition: drop it when asking for a different scale or design (the police walker stayed a van until the van board was removed).
- Words like "riot" next to weapons can trip the safety filter; "patrol" and "security" pass.
- The model still writes view labels on some sheets and tags like "TAG" on graffiti; check every sheet for text.
