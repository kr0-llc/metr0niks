---
id: ASSET-092
name: Foundry war-machine assembly bay: open hall, gantry crane, half-built giant State mech frame (hero structure)
category: level
status: canon
owner: art-director
lore_ids: [place.the-city, faction.government]
target: concept
size: "1920x1080 sheet"
format: png
tool: hand
model: "r1: Blender 5.3 bpy block-out (art/drafts/ASSET-093/r1/scale_study.py), Cycles CPU and Freestyle ink lines, 0 CU. r2: Scenario Nano Banana 2.1, 13 CU, art/drafts/<id>/r2-ink/ (2026-11-21)"
credit_budget: 15
reference_images: [art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg, art/levels/megacity/canon/power-data-v1.jpg, art/characters/tim-o/canon/turnaround-ink-v1.jpg]
canon: [art/levels/foundry-belt/canon/industrial-assembly-bay-v1.jpg]
tags: [foundry, industrial, assembly-bay, war-machine, gantry-crane, crane, giant-mech, scaffold, landmark, hardlight]
canon_tags:
  - "art/levels/foundry-belt/canon/industrial-assembly-bay-v1.jpg | foundry state war machine assembly bay gantry crane half-built war mech night ink concept"
updated: 2026-11-22
---

## Why

kr0 (2026-11-21): "lets make the industrial part look and feel huge. this is where they manufacture giant war machines for the state, they have a nuclear power plant here!" The reason the district exists: the State builds its giant war machines here. One open bay, lit inside, with a half-built frame 4.5 times the crew mech's height, so the player sees what the plating they raid is for.

## Look

- **Silhouette:** a tall open-fronted shed (130 x 64 x 54 m) framed by seven gunmetal columns, a lit interior, and inside it the legs, pelvis and bare torso cage of a giant war machine in scaffolds under a gantry crane.
- **The half-built machine (dressing, not a unit):** about 36 m tall: two finished gunmetal legs with red hazard bands, ball hips, a pelvis slab, the torso still an open lattice cage with one chest plate fitted, one shoulder and upper arm, no head yet; a row of small red lamps already live on the chest.
- **Gantry crane:** an ochre lattice bridge on rails at 42 m spanning the bay, a gunmetal trolley, cables and an ochre hook block holding the next plate.
- **Interior light:** warm sodium floods from the roof, welding sparks at three points; the hall walls stone, the roof gunmetal with a red band along the front fascia.
- **Outside:** a rail spur along the front with three flatcars carrying armour plates; the doorway is the scale frame: the crew mech is a fifth of the opening.
- **Shape language:** the war machine is State (hard angles, symmetric, many small red eyes, gunmetal); it must not look like any existing enemy, nor like the crew's rounded mechs.
- No text, letters, logos or numbers anywhere; kr0's industrial zone renders (`art/hardlight/kit/foundry/refs-industrial/`) are reference for kinds of structures and scale only, never their models, textures or decals.

## Scale next to the 8 m mech

| Part | Size | Mechs / note |
| --- | --- | --- |
| Hall | 130 x 64 x 54 m, open front | 6.5 mechs tall |
| Crane rails / bridge | 42 m / 44 to 47 m |  |
| Half-built machine | about 36 m (legs 24 m, torso cage 23 to 35 m) | 4.5 mechs |
| Scaffold towers | 5 x 12 x 36 m |  |
| Flatcar | 20 x 4 m, plate 12 x 4 x 5 m |  |
| Columns | 2.5 m square |  |

## View only

View only: the half-built machine and crane are dressing, not an enemy and not a GDD unit (its size is not a rule). The hall front could be a playable apron later (the flatcars as cover), not claimed here; the interior is a backdrop seen through the opening.

## Prompt

Ink comic concept art, bold black ink outlines, flat cel shading with two tones, watercolour wash, grimy cartoon dystopia at night: indigo blue-black sky, wet cold-grey asphalt, sodium orange street lamps, many small red State beacon lamps, steam lit from below. Concept sheet of an enormous open-fronted State war-machine assembly hall at night in a grimy industrial megacity, three-quarter view from the yard plus a flat front elevation. Seven tall gunmetal columns frame a lit interior with warm sodium floodlights; an ochre lattice gantry crane on rails spans the bay with a hook holding an armour plate. Inside, a half-built giant angular gunmetal war machine about 36 metres tall: two finished legs with red hazard bands, a pelvis, the torso still a bare lattice cage with one chest plate fitted and a row of small red lamps, one arm, no head, scaffold towers on both sides, welding sparks. A rail spur outside with flatcars carrying armour plates. An 8 metre tall round-bodied salmon and sage crew mech with one cyan eye stands in the doorway for scale, tiny. No people, no text, no logos.

## Method

r1 is a 0 CU scripted scale block-out, not a painting: the image generators were not reachable in this session (the Gemini key was refused, the Scenario connection is not authorized here; ASSET-085 hit the same). `art/drafts/ASSET-093/r1/scale_study.py` builds every hero structure at the sizes above as flat-colour shapes in the bible palette, an 8 m crew-mech stand-in beside each, and renders night views with Freestyle ink lines (`blender -b -P art/drafts/ASSET-093/r1/scale_study.py -- <out> [key nuclear cooling chimney pipes assembly]`). Each sheet is a low street-level view and a flat elevation on the same ground line. The Prompt above is for r2, the ink painting, once kr0 picks what to paint and a generator is reachable; r2 sends the canon references in `reference_images` (kr0's industrial renders are not sent). If kr0 keeps a block-out as 2D reference, r2 may also send it as the composition guide.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-21 | Blender 5.3 bpy, Cycles CPU 24 samples, Freestyle | `art/drafts/ASSET-092/r1/ASSET-092-r1-scale-assembly.png` | 0 | Scale block-out at the sizes above. Self-check: palette roles hold (red only on State bands and beacons, pink and cyan only on the crew mech), no text in the render (labels on the sheet strip only), mech reads at 8 m. Weak: flat shapes, no grime, no painterly ink; that is r2's job. |

## kr0's marks

- 2026-11-22 (Review Desk, ASSET-092): keep. No note, no images starred; the r2 ink painting moved to canon as `art/levels/foundry-belt/canon/industrial-assembly-bay-v1.jpg`. The r1 Blender block-out stays in `art/drafts/ASSET-092/r1/` as a draft.
