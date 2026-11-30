---
id: ASSET-113
name: "Bell-E concept art: hero, four-view sheet, weapons callout"
category: character
status: review
owner: art-director
lore_ids: [faction.crew]
target: concept
size: 1856x2304, 3168x1344, 2400x1792
format: jpg
tool: scenario
model: "Gemini 3.1 Flash (Scenario)"
credit_budget: 100
reference_images: [art/characters/breaker/canon/turnaround-v1.jpg, art/drafts/ASSET-113/r1/ref/bell-e-blender-4-views.jpg]
canon: []
tags: [sailout, bell-e, frame, mech, concept, turnaround, weapons, ink, progress-page]
canon_tags: []
updated: 2026-11-30
---

## Why

kr0, 2026-11-30 (relayed by the coordinator): 2D concept art of Bell-E in the Metr0niks style, like the Breaker's, for the "Making of Metr0niks" progress page and SailOut. Bell-E is the FRAME pack mech `Frame_M_BW` (paid Asset Store pack, `unity/Assets/SailOut/SOURCES.md`), 4 m in SailOut, moving like the Breaker.

## Licensing

The art is our own stylized drawing of the mech for our progress page and SailOut; no pack file is copied into the repo. The only pack-derived image is the Blender reference render in `ref/` (a render of the mesh, used as the model's input, not for publishing). Treat the concepts as ours to show; do not publish the pack's textures or meshes.

## Look

- Squat, bulbous camo mech: egg torso, small domed head with one red eye, tall artillery cannon on the back, rotary SAW with drum on the left forearm, 16-tube rocket pod on the right forearm, jet pack, short legs, splayed feet.
- Ink-comic look of the Breaker r6 turnaround: black ink line, flat watercolour wash, chipped edges, cream paper.

## Prompt

Recipe: the Breaker r6 recipe, below. Each prompt names both references, the parts list from Look, the palette, and no text or logos. The weapons reroll says the SAW is a gun, not a blade.

### Recipe

- Scenario, Gemini 3.1 Flash, 2K. Reference 1: the Breaker turnaround (`asset_xGJjzhoDGEzKdz8TtJCrm8Jn`) for the ink line and watercolour wash on cream paper. Reference 2: a headless Blender render of `Frame_M_BW.fbx` with its Woodland camo textures in front, three-quarter, side and back (`ref/render-frame-mech.py`, Scenario `asset_MQDb5Fzpk2VmLGGvPHqnKDaj`), for the exact parts.
- Palette: kept Bell-E's olive splinter camo (its identity in SailOut), gunmetal frame, sodium-orange and red warning stripes from the Hardlight palette. No Krew pink yet; a Krew repaint is a later option.
- Prompts are in the run table below (one line each).

## Runs

| Run | Date | Asset ids (prefix `asset_`) | Credits | Result |
| --- | --- | --- | --- | --- |
| r1 hero | 2026-11-30 | 5d3h5QtHdPDQE69EwprKWCK2 (a), uwNy5zN5PLPt3pS38GvMV8rf (b) | 40 | Front three-quarter, 4:5. a: chunkier, orange chevrons; b: cleaner line, red eye glows |
| r1 four views | 2026-11-30 | Wk3anTrf7A72nJ5mTwY1zAxC | 20 | Front, 3/4, side, back at 21:9; parts match the render (jet pack and artillery cradle on the back) |
| r1 weapons | 2026-11-30 | JHobVrhXXQnddzXqmW3uA3B3 (retired), wMLSu6Bi8iY6sc8Pqsa3Yq6d | 40 | First take drew the SAW as a saw blade (`_retired/`); reroll: four comic panels, rotary SAW with drum, rocket pod, artillery lob, melee fist |

## kr0's marks

None yet.
