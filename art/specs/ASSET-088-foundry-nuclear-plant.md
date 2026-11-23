---
id: ASSET-088
name: Foundry nuclear plant: containment dome, turbine hall and switchyard (hero structure)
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
canon: [art/levels/foundry-belt/canon/industrial-nuclear-plant-v1.jpg]
tags: [foundry, industrial, nuclear, reactor, dome, turbine-hall, switchyard, pylon, transformer, landmark, hardlight]
canon_tags:
  - "art/levels/foundry-belt/canon/industrial-nuclear-plant-v1.jpg | foundry nuclear plant reactor dome turbine hall cooling towers switchyard night ink concept"
updated: 2026-11-22
---

## Why

kr0 (2026-11-21): "lets make the industrial part look and feel huge. this is where they manufacture giant war machines for the state, they have a nuclear power plant here!" The plant that powers the foundry: the State's cleanest, most guarded building in the district, a skyline landmark the player sees from every street.

## Look

- **Silhouette:** a fat cylinder with a hemispherical cap (the dome) beside a long low box (the turbine hall); reads as a lightbulb next to a brick at game zoom. No stacks on the plant itself: the steam belongs to the cooling towers.
- **Dome:** clinical pale concrete (State white and grey), one red band at 40 m with red beacons, a red beacon on the crown, a slate airlock block at the foot with a 2 m personnel door for scale.
- **Turbine hall:** 96 x 34 x 32 m, stone walls, a gunmetal roof with six round roof vents, a ribbon of lit sodium windows high up, a rail door 8 m wide and 14 m high on the long side.
- **Switchyard:** 12 gunmetal transformers (6 x 5 x 6 m) with white insulators, three 32 m lattice pylons with red tip beacons, a fence; the wires run off to the city.
- **Shape language (bible, government):** hard angles, symmetric, matching panels, many small red eyes, hazard bands; no grime on the dome (the State keeps it clean), grime on the turbine hall feet.
- **Palette roles:** concrete `#b9b4ad`, stone, slate, gunmetal `#3b4048`, red `#e0283c` only as band, beacons and hazard trim, sodium light only from lamps and windows.
- No text, letters, logos or numbers anywhere; kr0's industrial zone renders (`art/hardlight/kit/foundry/refs-industrial/`) are reference for kinds of structures and scale only, never their models, textures or decals.

## Scale next to the 8 m mech

| Part | Size | Mechs / note |
| --- | --- | --- |
| Containment dome | 48 m across, wall 46 m, crown 70.6 m | about 9 mechs tall |
| Red band | at 40 m |  |
| Turbine hall | 96 x 34 x 32 m (roof vents to 38 m) | 4 mechs tall |
| Rail door | 8 x 14 m | a mech fits under it |
| Transformer | 7 x 5 x 6 m | shoulder height |
| Lattice pylon | 32 m | 4 mechs |

## View only

The dome and turbine hall are view only, outside the run bands (a backdrop at the district edge, replace mode as in ASSET-085: any collision stays voxel). The switchyard could be playable cover later (transformers as breakable props) but this spec does not claim it.

## Prompt

Ink comic concept art, bold black ink outlines, flat cel shading with two tones, watercolour wash, grimy cartoon dystopia at night: indigo blue-black sky, wet cold-grey asphalt, sodium orange street lamps, many small red State beacon lamps, steam lit from below. Concept sheet of a State nuclear power plant in a grimy industrial megacity at night, three-quarter view from street level plus a flat side elevation. A huge squat pale concrete containment dome, cylinder with a hemispherical cap, one red band with small red beacon lamps and a red beacon on top, a slate airlock block with a tiny door at its foot. Beside it a long low turbine hall with a gunmetal roof, round roof vents, a ribbon of lit orange windows and a tall rail door. A switchyard of gunmetal transformers with white insulators and three lattice pylons with red tip lights. An 8 metre tall round-bodied salmon and sage crew mech with one cyan eye stands at the dome's foot for scale, tiny. Clean clinical State architecture, hard angles, symmetric. No people, no text, no logos.

## Method

r1 is a 0 CU scripted scale block-out, not a painting: the image generators were not reachable in this session (the Gemini key was refused, the Scenario connection is not authorized here; ASSET-085 hit the same). `art/drafts/ASSET-093/r1/scale_study.py` builds every hero structure at the sizes above as flat-colour shapes in the bible palette, an 8 m crew-mech stand-in beside each, and renders night views with Freestyle ink lines (`blender -b -P art/drafts/ASSET-093/r1/scale_study.py -- <out> [key nuclear cooling chimney pipes assembly]`). Each sheet is a low street-level view and a flat elevation on the same ground line. The Prompt above is for r2, the ink painting, once kr0 picks what to paint and a generator is reachable; r2 sends the canon references in `reference_images` (kr0's industrial renders are not sent). If kr0 keeps a block-out as 2D reference, r2 may also send it as the composition guide.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-21 | Blender 5.3 bpy, Cycles CPU 24 samples, Freestyle | `art/drafts/ASSET-088/r1/ASSET-088-r1-scale-nuclear.png` | 0 | Scale block-out at the sizes above. Self-check: palette roles hold (red only on State bands and beacons, pink and cyan only on the crew mech), no text in the render (labels on the sheet strip only), mech reads at 8 m. Weak: flat shapes, no grime, no painterly ink; that is r2's job. |

## kr0's marks

- 2026-11-22 (Review Desk, ASSET-088): keep. No note, no images starred; the r2 ink painting moved to canon as `art/levels/foundry-belt/canon/industrial-nuclear-plant-v1.jpg`. The r1 Blender block-out stays in `art/drafts/ASSET-088/r1/` as a draft.
