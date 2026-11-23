---
id: ASSET-090
name: Foundry blast furnace with 100 m chimney, three stove halls and curved flues (hero structure)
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
canon: [art/levels/foundry-belt/canon/industrial-blast-furnace-v1.jpg]
tags: [foundry, industrial, blast-furnace, chimney, stack, stove-hall, flue, pipe, landmark, hardlight]
canon_tags:
  - "art/levels/foundry-belt/canon/industrial-blast-furnace-v1.jpg | foundry blast furnace chimney three stove halls curved flues night ink concept"
updated: 2026-11-22
---

## Why

kr0 (2026-11-21): "lets make the industrial part look and feel huge. this is where they manufacture giant war machines for the state, they have a nuclear power plant here!" The furnace that casts the war machines' armour. Slice A plans the smelter chimney (60 m, falls east in Strike site 2, ASSET-085); this hero furnace is the bigger sibling on the skyline, with kr0's reference layout (chimney, furnace, a long pipe and three stove halls with curved flues) in our own shapes.

## Look

- **Silhouette:** a tapered banded brick chimney (100 m) beside a fat rust furnace cone with a lattice head frame; three long rounded stove halls in a row whose flues curve down to the ground like elephant trunks. Reads as a tall needle, a bell and three slugs.
- **Chimney:** brick, 10 m across at the foot to 6.4 m at the top, ochre bands every 15 m, a gunmetal cap with three red beacons.
- **Furnace:** a rust steel cone 24 m across at the foot rising to 28 m, a gunmetal belt, a narrower throat to 47 m and a lattice head frame to 65 m; slag glow at the tap hole; a downcomer pipe arcs from the head into the chimney.
- **Stove halls:** three 40 x 11 x 12 m slate halls on 6 m concrete plinths, roof hatches, each with a 3.8 m curved rust flue dropping to a ground header.
- **Palette roles:** brick and ochre bands, rust and gunmetal steel, slag orange glow only at the tap hole and hatches; State red only as beacons.
- **Grime:** soot darkening up the chimney's last third and around the head frame, wet asphalt around the plinths.
- No text, letters, logos or numbers anywhere; kr0's industrial zone renders (`art/hardlight/kit/foundry/refs-industrial/`) are reference for kinds of structures and scale only, never their models, textures or decals.

## Scale next to the 8 m mech

| Part | Size | Mechs / note |
| --- | --- | --- |
| Chimney | 101 m, 10 to 6.4 m across | 12.5 mechs |
| Furnace cone | 24 m across, 28 m high |  |
| Furnace head frame | to 65 m |  |
| Stove hall | 40 x 11 x 12 m on a 6 m plinth (top 18 m) | 2 mechs |
| Flue | 3.8 m across | half a mech |
| Ground header | 4 m across |  |

## View only

View only: the hero furnace stands behind the smelter yard, replace mode. The playable 60 m chimney (FoundryGen `Stack`, ASSET-085) keeps its collision and its fall. The stove halls' plinths could be cover later; not claimed here.

## Prompt

Ink comic concept art, bold black ink outlines, flat cel shading with two tones, watercolour wash, grimy cartoon dystopia at night: indigo blue-black sky, wet cold-grey asphalt, sodium orange street lamps, many small red State beacon lamps, steam lit from below. Concept sheet of a gigantic blast furnace complex at night in a grimy industrial megacity, three-quarter view from street level plus a flat side elevation. A 100 metre tall tapered brick chimney with ochre bands and a dark cap with red beacon lamps; beside it a fat rusted steel furnace cone with a belt, a narrow throat and a steel lattice head frame, orange slag glow at its tap hole, a downcomer pipe arcing into the chimney. Three long rounded slate stove halls in a row on concrete plinths, each with a thick curved rusted flue pipe dropping to the ground like a trunk. Soot, steam, wet ground. An 8 metre tall round-bodied salmon and sage crew mech with one cyan eye stands at the furnace foot for scale, tiny. No people, no text, no logos.

## Method

r1 is a 0 CU scripted scale block-out, not a painting: the image generators were not reachable in this session (the Gemini key was refused, the Scenario connection is not authorized here; ASSET-085 hit the same). `art/drafts/ASSET-093/r1/scale_study.py` builds every hero structure at the sizes above as flat-colour shapes in the bible palette, an 8 m crew-mech stand-in beside each, and renders night views with Freestyle ink lines (`blender -b -P art/drafts/ASSET-093/r1/scale_study.py -- <out> [key nuclear cooling chimney pipes assembly]`). Each sheet is a low street-level view and a flat elevation on the same ground line. The Prompt above is for r2, the ink painting, once kr0 picks what to paint and a generator is reachable; r2 sends the canon references in `reference_images` (kr0's industrial renders are not sent). If kr0 keeps a block-out as 2D reference, r2 may also send it as the composition guide.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-21 | Blender 5.3 bpy, Cycles CPU 24 samples, Freestyle | `art/drafts/ASSET-090/r1/ASSET-090-r1-scale-chimney.png` | 0 | Scale block-out at the sizes above. Self-check: palette roles hold (red only on State bands and beacons, pink and cyan only on the crew mech), no text in the render (labels on the sheet strip only), mech reads at 8 m. Weak: flat shapes, no grime, no painterly ink; that is r2's job. |

## kr0's marks

- 2026-11-22 (Review Desk, ASSET-090): keep. No note, no images starred; the r2 ink painting moved to canon as `art/levels/foundry-belt/canon/industrial-blast-furnace-v1.jpg`. The r1 Blender block-out stays in `art/drafts/ASSET-090/r1/` as a draft.
