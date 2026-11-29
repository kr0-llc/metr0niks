---
id: ASSET-104
name: Undercity State kit (podium fortress, camera masts, drone docks, State screens), kitbashed
category: level
status: retired
owner: tech-artist
lore_ids: [faction.government, place.the-city]
target: mesh
size: "6 GLBs (0.63 MB), 8,934 triangles"
format: glb
tool: hand
model: "hand kitbash: Blender 5.3 headless, art/hardlight/kit/kitbash/blender/state/build_state.py, from pack_01 and pack_08 pieces; 0 CU"
credit_budget: 0
reference_images: [art/levels/megacity/canon/state-propaganda-v1.jpg]
reference_approved_by: kr0
canon: []
tags: [undercity, state, fortress, surveillance, camera, drone-dock, screen, kitbash, draft, hardlight]
updated: 2026-11-29
---

## Why

S8 of the Undercity look swarm (critique 2026-11-23, "Oppressive State architecture and surveillance"): the State was nearly absent (8 cameras, all on vaults, no State buildings with weight). kr0 said yes (2026-11-23, questions 2 and 3): cameras and sight cones are dressing only, and S8 may kitbash new State pieces from the kit's pack_01 and pack_08 pieces as drafts.

## Look

- State family only (art/bible.md): gunmetal `3b4048` with a lifted `4b515c` and a deep `262930`, concrete `858993`, white `e8e5de`, State red `e0283c` on thin slots, sodium orange `ff9a2e` on dock edge lights. No pink and no cyan anywhere (a test pins it).
- **st-fortress** (35 x 30 x 32 m, 4,512 triangles): the Night Neon Block of pack_08 stretched low and wide, windows blanked to gunmetal, thin elongated glow faces turned into red slots, on four splayed concrete legs 12 m tall, a thin red slot up each leg and two between them; a pack_01 manifold cap on the roof. A command mass over the cream slab, placed only where a whole footprint of podium is bare.
- **st-leg** (6.4 x 2.5 x 20.5 m, 1,280): the splayed plinth leg on the podium's west wall: a pack_01 foundation slab for a foot, a tapering concrete shaft, a red slot flush on the wall, a gunmetal cap and a bullnose crown. About 1.5 m of it reaches into the street.
- **st-mast** (10.4 m, 324) and **st-camhead** (380): the camera mast and its turning head (a pack_01 intake wing as the housing, a cold white lens). The sim's vault cameras have the red lens; these do not.
- **st-dock** (10 x 10 x 3 m, 1,680): a drone dock for megablock roofs: foundation slab, white ring, eight sodium lights, a U hangar hood and a docked drone.
- **st-screen** (10 x 16 m, 758): a State screen case with a dim State red field and the eye pictogram; the words are set on at runtime in the shop signs' font (English State board words only until the lore-writer's text arrives).
- The annex skin and the sight cones are not meshes: the skin is gunmetal panels with red slots built at runtime over the vault building's voxel faces, and each cone is a pale warm light volume (vertex alpha, no colour change, no lock-on).

## Prompt

None: no model. The script is the record: `art/hardlight/kit/kitbash/blender/state/build_state.py`. Deterministic.

## Runs

| Run | Date | Tool / model | Asset ids | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r1 | 2026-11-23 | hand, Blender 5.3 | none | 0 | 6 pieces, preview `art/drafts/ASSET-104/_retired/r1/state-sheet.jpg`, in-game captures `art/hardlight/playtest/undercity-look-s8/` |

## kr0's marks

- 2026-11-29 (Review Desk, ASSET-104): drop. No note. The r1 preview sheet moved to `art/drafts/ASSET-104/_retired/r1/`. - 2026-11-29 (thread, decision card): "Pull them out." The State kit layer is off in the game (`UndercityState.KitShown = false`: no fortress, legs, masts, camera heads, docks, banners, screens or annex skin; the podium keeps its State civic paint). The seven GLBs moved from `unity/Assets/Hardlight/Art/Kitbash/state/` to `art/drafts/ASSET-104/_retired/unity/state/`, and `Resources/Undercity/UcStateRefs.asset` is empty. The Blender script stays as the record.
