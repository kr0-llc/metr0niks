---
id: ASSET-089
name: Foundry hero cooling tower, 115 m hyperbolic shell (skyline landmark)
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
canon: [art/levels/foundry-belt/canon/industrial-cooling-tower-v1.jpg]
tags: [foundry, industrial, cooling-tower, hyperbolic, steam, landmark, skyline, hardlight]
canon_tags:
  - "art/levels/foundry-belt/canon/industrial-cooling-tower-v1.jpg | foundry hero cooling tower 140 m hyperbolic lattice skirt ladder night ink concept"
updated: 2026-11-22
---

## Why

kr0 (2026-11-21): "lets make the industrial part look and feel huge. this is where they manufacture giant war machines for the state, they have a nuclear power plant here!" Slice A already plans the cooling tower, chimney and pipe run; this spec makes the tower huge. The playable towers in FoundryGen are 40 to 55 m (r 16 to 17, ASSET-085); this is the reactor's tower, more than twice that, so the towers read as a size class above everything else.

## Look

- **Silhouette:** the classic hyperbolic waist: 80 m across at the foot, 52 m at the waist (85 m up), 56 m at the lip; rolled lip; it must never read as a bucket (ASSET-085 note).
- **Foot:** a ring of raking concrete legs 9 m high (a V lattice) over a dark gap, the steam glow inside; a mech can stand in the gap, which is the scale shot.
- **Shell:** pale concrete, two thin gunmetal rings at 42 and 78 percent of the height, streaks of grime down from the lip, a caged ladder and a pipe rack running in at the foot.
- **Lip:** eight red beacons; a thick steam plume, lit orange from below by the plant.
- **Palette roles:** concrete, gunmetal rings, rust on the pipe rack, red beacons only; no faction colour on the shell.
- **Variation:** one hero tower (115 m) and a second at 105 m (waist 48 m) for a pair on the skyline.
- No text, letters, logos or numbers anywhere; kr0's industrial zone renders (`art/hardlight/kit/foundry/refs-industrial/`) are reference for kinds of structures and scale only, never their models, textures or decals.

## Scale next to the 8 m mech

| Part | Size | Mechs / note |
| --- | --- | --- |
| Height | 115 m (pair: 105 m) | 14 mechs |
| Foot diameter | 80 m |  |
| Waist | 52 m at 85 m |  |
| Lip | 56 m across |  |
| Leg ring | 40 raking legs, 9 m high, 0.9 m thick | a mech fits between legs |
| Pipe rack | 3.2 m pipe at 4 to 6 m |  |

## View only

View only: the hero towers stand at the district edge behind the playable cooling towers, replace mode, no collision. The playable towers (FoundryGen, ASSET-085) keep their 40 to 55 m and their steam vents.

## Prompt

Ink comic concept art, bold black ink outlines, flat cel shading with two tones, watercolour wash, grimy cartoon dystopia at night: indigo blue-black sky, wet cold-grey asphalt, sodium orange street lamps, many small red State beacon lamps, steam lit from below. Concept sheet of one gigantic hyperbolic concrete cooling tower at night in a grimy industrial megacity, low three-quarter view from its foot plus a flat side elevation. Pale concrete shell with a narrow waist and a rolled lip, two thin dark rings, grime streaks, a caged ladder, a ring of raking concrete legs at the base over a dark glowing gap, a rusted pipe rack running in. Eight small red beacon lamps on the lip and a thick steam plume lit orange from below. An 8 metre tall round-bodied salmon and sage crew mech with one cyan eye stands between the legs at the foot, tiny against the tower. No people, no text, no logos.

## Method

r1 is a 0 CU scripted scale block-out, not a painting: the image generators were not reachable in this session (the Gemini key was refused, the Scenario connection is not authorized here; ASSET-085 hit the same). `art/drafts/ASSET-093/r1/scale_study.py` builds every hero structure at the sizes above as flat-colour shapes in the bible palette, an 8 m crew-mech stand-in beside each, and renders night views with Freestyle ink lines (`blender -b -P art/drafts/ASSET-093/r1/scale_study.py -- <out> [key nuclear cooling chimney pipes assembly]`). Each sheet is a low street-level view and a flat elevation on the same ground line. The Prompt above is for r2, the ink painting, once kr0 picks what to paint and a generator is reachable; r2 sends the canon references in `reference_images` (kr0's industrial renders are not sent). If kr0 keeps a block-out as 2D reference, r2 may also send it as the composition guide.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-21 | Blender 5.3 bpy, Cycles CPU 24 samples, Freestyle | `art/drafts/ASSET-089/r1/ASSET-089-r1-scale-cooling.png` | 0 | Scale block-out at the sizes above. Self-check: palette roles hold (red only on State bands and beacons, pink and cyan only on the crew mech), no text in the render (labels on the sheet strip only), mech reads at 8 m. Weak: flat shapes, no grime, no painterly ink; that is r2's job. |

## kr0's marks

- 2026-11-22 (Review Desk, ASSET-089): keep. No note, no images starred; the r2 ink painting moved to canon as `art/levels/foundry-belt/canon/industrial-cooling-tower-v1.jpg`. The r1 Blender block-out stays in `art/drafts/ASSET-089/r1/` as a draft.
