---
id: ASSET-093
name: Foundry industrial zone at night, street-level scale key art (mech under the pipe run, dome and towers looming)
category: level
status: canon
owner: art-director
lore_ids: [place.the-city, faction.government, faction.crew, frame.tim-o]
target: key-art
size: "1920x1080"
format: png
tool: hand
model: "r1: Blender 5.3 bpy block-out (art/drafts/ASSET-093/r1/scale_study.py), Cycles CPU and Freestyle ink lines, 0 CU. r2: Scenario Nano Banana 2.1, 13 CU, art/drafts/<id>/r2-ink/ (2026-11-21)"
credit_budget: 20
reference_images: [art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg, art/levels/megacity/canon/power-data-v1.jpg, art/characters/tim-o/canon/turnaround-ink-v1.jpg]
canon: [art/levels/foundry-belt/canon/industrial-key-street-v1.jpg]
tags: [foundry, industrial, key-art, scale, night, nuclear, cooling-tower, chimney, pipe-run, assembly, hardlight]
canon_tags:
  - "art/levels/foundry-belt/canon/industrial-key-street-v1.jpg | foundry industrial zone key art street level scale cooling tower stack furnace dome night ink"
updated: 2026-11-22
---

## Why

kr0 (2026-11-21): "lets make the industrial part look and feel huge. this is where they manufacture giant war machines for the state, they have a nuclear power plant here!" One painting that sells the size of the Foundry Belt's industrial part from where the player stands: an 8 m crew mech small in the street, the State's plant towering over it. It sets the scale every hero structure spec (ASSET-088 to 092) is checked against.

## Look

- **Camera:** street level, eye about 1.7 m, looking up 15 to 20 degrees, wide lens; the crew mech (Tim-o family, salmon and sage, single cyan eye, a pink tag) in the left foreground from behind, three-quarter, so it reads as 8 m against everything else.
- **Overhead:** the pipe run (ASSET-091) crosses the street 12 m up on trestles, just above the mech's head: the first scale cue.
- **Looming:** a 115 m hyperbolic cooling tower (ASSET-089) with a steam plume, the 70 m containment dome and turbine hall of the nuclear plant (ASSET-088), the 100 m brick chimney (ASSET-090), and the lit mouth of the assembly bay (ASSET-092) with a half-built State war machine inside.
- **Palette roles (bible):** State structures in concrete, gunmetal, slate and white with red only as beacons and hazard bands; rust and ochre on pipes and furnace steel; sodium orange as lamp light only; pink and cyan only on the crew mech and its tags.
- **Scale cues:** 6 m street lamps, 2 m doors, a 3 m truck; every hero structure at least 6 times the mech's height.
- **Mood:** wet asphalt, steam lit orange from below, many small red beacons on the tower lip and dome ring, the sky dark indigo.
- No text, letters, logos or numbers anywhere; kr0's industrial zone renders (`art/hardlight/kit/foundry/refs-industrial/`) are reference for kinds of structures and scale only, never their models, textures or decals.

## Scale next to the 8 m mech

| Part | Size | Mechs / note |
| --- | --- | --- |
| Crew mech (scale unit) | 8 m | bible |
| Pipe run, pipe crown | 14 m (centre 12 m) | ASSET-091 |
| Containment dome | 70.6 m | ASSET-088 |
| Cooling tower | 115 m | ASSET-089 |
| Chimney | 101 m | ASSET-090 |
| Assembly bay | 54 m | ASSET-092 |

## View only

All of it: key art, no game asset.

## Prompt

Ink comic concept art, bold black ink outlines, flat cel shading with two tones, watercolour wash, grimy cartoon dystopia at night: indigo blue-black sky, wet cold-grey asphalt, sodium orange street lamps, many small red State beacon lamps, steam lit from below. Street-level view looking up an industrial avenue of a vast State war-machine foundry. In the left foreground, seen from behind three-quarter, an 8 metre tall round-bodied scrap-built crew mech, salmon pink with pale sage green bolt-on parts, one cyan eye, a hand-painted pink tag on its shoulder. Just above its head a huge rusted double pipe run on steel trestles crosses the street. Beyond, looming far above: a gigantic pale concrete hyperbolic cooling tower with a ring of small red beacon lamps on its lip and a thick steam plume, a squat pale containment dome with a red band and red beacons next to a long turbine hall with a row of lit windows, a 100 metre tall banded brick chimney, and on the right the open lit mouth of an enormous assembly hall with a gantry crane and a half-built giant gunmetal war machine skeleton inside, sparks of welding. Sodium street lamps, wet asphalt reflections, the mech is tiny against the structures. No people, no text, no logos.

## Method

r1 is a 0 CU scripted scale block-out, not a painting: the image generators were not reachable in this session (the Gemini key was refused, the Scenario connection is not authorized here; ASSET-085 hit the same). `art/drafts/ASSET-093/r1/scale_study.py` builds every hero structure at the sizes above as flat-colour shapes in the bible palette, an 8 m crew-mech stand-in beside each, and renders night views with Freestyle ink lines (`blender -b -P art/drafts/ASSET-093/r1/scale_study.py -- <out> [key nuclear cooling chimney pipes assembly]`). Each sheet is a low street-level view and a flat elevation on the same ground line. The Prompt above is for r2, the ink painting, once kr0 picks what to paint and a generator is reachable; r2 sends the canon references in `reference_images` (kr0's industrial renders are not sent). If kr0 keeps a block-out as 2D reference, r2 may also send it as the composition guide.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-21 | Blender 5.3 bpy, Cycles CPU 24 samples, Freestyle | `art/drafts/ASSET-093/r1/ASSET-093-r1-scale-key.png` | 0 | Scale block-out at the sizes above. Self-check: palette roles hold (red only on State bands and beacons, pink and cyan only on the crew mech), no text in the render (labels on the sheet strip only), mech reads at 8 m. Weak: flat shapes, no grime, no painterly ink; that is r2's job. |

## kr0's marks

- 2026-11-22 (Review Desk, ASSET-093): keep. No note, no images starred; the r2 ink painting moved to canon as `art/levels/foundry-belt/canon/industrial-key-street-v1.jpg`. The r1 Blender block-out stays in `art/drafts/ASSET-093/r1/` as a draft.
