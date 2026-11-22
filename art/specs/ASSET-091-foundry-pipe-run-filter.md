---
id: ASSET-091
name: Foundry long pipe run on trestles with a filter box (hero structure)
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
canon: [art/levels/foundry-belt/canon/industrial-pipe-run-v1.jpg]
tags: [foundry, industrial, pipe-run, trestle, pipe-rack, filter-box, overhead, landmark, hardlight]
canon_tags:
  - "art/levels/foundry-belt/canon/industrial-pipe-run-v1.jpg | foundry giant pipe run trestles filter box night ink concept"
updated: 2026-11-22
---

## Why

kr0 (2026-11-21): "lets make the industrial part look and feel huge. this is where they manufacture giant war machines for the state, they have a nuclear power plant here!" Slice A plans the pipe run (city-planning section 13 `pipe-run-h`); this spec makes it a hero piece: two pipes as wide as a mech's torso carried 12 m up across streets on trestles, ending in a filter box the size of a hall. It is the scale cue the mech walks under.

## Look

- **Silhouette:** two long parallel horizontal tubes with S-bends where they leave the ground, on repeating A-frame trestles, ending in a raised box. Reads as a line across the street.
- **Pipes:** 4 m across, centres 12 m up and 7 m apart, rust with ochre flange rings every 10 m; a thin 1.2 m service pipe below; the S-bend drops to ground headers at the start.
- **Trestles:** every 24 m, two 1 m legs on 2.4 m concrete feet and a crossbeam at 9.5 m; a second tie at 5 m; rust, a little ochre.
- **Filter box:** 38 x 20 x 20 m slate box on a 12 m gunmetal stilt frame, six roof hoppers, a return pipe looping over the top, a red hazard band and four red beacons.
- **Clearance:** 10 m under the pipes at the street, 2 m over the mech; under the filter box 12 m. A mech walks under both and never through.
- **Palette roles:** rust and ochre steel, slate box, gunmetal frame, State red only as hazard band and beacons; steam leaks lit by sodium lamps.
- No text, letters, logos or numbers anywhere; kr0's industrial zone renders (`art/hardlight/kit/foundry/refs-industrial/`) are reference for kinds of structures and scale only, never their models, textures or decals.

## Scale next to the 8 m mech

| Part | Size | Mechs / note |
| --- | --- | --- |
| Pipe | 4 m across, centre 12 m up | half a mech, 2 m over its head |
| Run length | 200 m (modules of 24 m) |  |
| Trestle | every 24 m, crossbeam at 9.5 m |  |
| Filter box | 38 x 20 x 20 m on a 12 m frame (top 33 m + hoppers) | 4 mechs |
| Service pipe | 1.2 m |  |

## View only

The pipes and filter box are view only overhead dressing (replace mode, no collision above 10 m). The trestle feet are the only part at street level; if they stand in a lane they need the city-planner's clearance check (section 13), not claimed here.

## Prompt

Ink comic concept art, bold black ink outlines, flat cel shading with two tones, watercolour wash, grimy cartoon dystopia at night: indigo blue-black sky, wet cold-grey asphalt, sodium orange street lamps, many small red State beacon lamps, steam lit from below. Concept sheet of a very long double pipe run at night in a grimy industrial megacity, low three-quarter view down its length plus a flat side elevation. Two huge rusted pipes with ochre flange rings carried high on repeating steel A-frame trestles, S-bends where they rise from the ground, a thin service pipe below, ending in a big slate steel filter box raised on a gunmetal stilt frame with roof hoppers, a red hazard band and small red beacon lamps. Steam leaks, sodium lamp light, wet asphalt. An 8 metre tall round-bodied salmon and sage crew mech with one cyan eye walks under the pipes, which pass just above its head. No people, no text, no logos.

## Method

r1 is a 0 CU scripted scale block-out, not a painting: the image generators were not reachable in this session (the Gemini key was refused, the Scenario connection is not authorized here; ASSET-085 hit the same). `art/drafts/ASSET-093/r1/scale_study.py` builds every hero structure at the sizes above as flat-colour shapes in the bible palette, an 8 m crew-mech stand-in beside each, and renders night views with Freestyle ink lines (`blender -b -P art/drafts/ASSET-093/r1/scale_study.py -- <out> [key nuclear cooling chimney pipes assembly]`). Each sheet is a low street-level view and a flat elevation on the same ground line. The Prompt above is for r2, the ink painting, once kr0 picks what to paint and a generator is reachable; r2 sends the canon references in `reference_images` (kr0's industrial renders are not sent). If kr0 keeps a block-out as 2D reference, r2 may also send it as the composition guide.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-21 | Blender 5.3 bpy, Cycles CPU 24 samples, Freestyle | `art/drafts/ASSET-091/r1/ASSET-091-r1-scale-pipes.png` | 0 | Scale block-out at the sizes above. Self-check: palette roles hold (red only on State bands and beacons, pink and cyan only on the crew mech), no text in the render (labels on the sheet strip only), mech reads at 8 m. Weak: flat shapes, no grime, no painterly ink; that is r2's job. |

## kr0's marks

- 2026-11-22 (Review Desk, ASSET-091): keep. No note, no images starred; the r2 ink painting moved to canon as `art/levels/foundry-belt/canon/industrial-pipe-run-v1.jpg`. The r1 Blender block-out stays in `art/drafts/ASSET-091/r1/` as a draft.
