---
id: ASSET-049
name: "Tick drone (spider bot) Tripo meshes"
category: enemy
status: canon
owner: art-director
lore_ids: [faction.government, enemy.tick-drone]
target: mesh
size: 1024x1024
format: glb
tool: scenario
model: model_tripo-p2-image-to-3d
credit_budget: 100
reference_images: [art/characters/tick-drone/canon/turnaround-v1.jpg, art/boards-hardlight/ink-enemies.jpg]
reference_approved_by: kr0
canon: [art/hardlight/meshes/tick-drone/tick-hull.glb, art/hardlight/meshes/tick-drone/tick-hull-ref.jpg, art/hardlight/meshes/tick-drone/tick-leg.glb, art/hardlight/meshes/tick-drone/tick-leg-ref.jpg]
tags: [ink, enemies, tick-drone, spider-bot, scuttler, mesh, tripo, hardlight]
canon_tags: []
updated: 2026-11-13
---

## Why

kr0, 2026-11-12 (Hardlight lead thread, routed here): "Start making meshes for the spider bots with our scenario workflow we used for drones." The spider bots are the tick drones (Scuttler packs). The tick drone is primitives only today (`TickView.cs`); the lead thread owns the wall-climbing behaviour (GDD-D104). kr0's top-up go, 2026-11-13: "continue with the meshes i have bought top-up."

## Look

- From kr0's canon sheet (ASSET-008, `art/characters/tick-drone/canon/turnaround-v1.jpg`): a round red armoured ball, exactly one red lamp eye in a hooded socket at the front, one black and yellow hazard band, gunmetal lower half, a vented hatch on the back, six short legs.
- Two Tripo parts (the playbook's quadruped plan): the hull with bare leg sockets, and one leg reused six times so each can swing at the hip (walk and climb).
- Red on gunmetal, no pink or cyan, no gun.

## Prompt

Part template; files `art/prompts/ASSET-049-hull-r1.txt`, `-hull-r2.txt`, `-leg-r1.txt`, `-leg-r2.txt`. References: crops of the canon sheet (`art/hardlight/meshes/tick-drone/crops/`), then the ink enemies board. Tripo settings as the playbook; face limits hull 8,000, leg 3,000.

## Runs

| Run | Date | Tool / model | Asset ids (ref, mesh) | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| hull r1 ref | 2026-11-13 | Gemini 3.1 1K | asset_LYFmQF36PCWR6Y7FNfAb7a5U | 13 | Front three-quarter, one eye, band. Critic fail (only two sockets visible, small hatch) |
| leg r1 ref | 2026-11-13 | Gemini 3.1 1K | asset_2TDPpttGnPjGQdpwaTsKqzT3 | 13 | Bent L. Critic fail (ball off axis); retired |
| hull r2 ref | 2026-11-13 | Gemini 3.1 1K | asset_ipnFsLz9NDwKtiB2RpzxHmQp | 13 | Side view from below. Critic pass |
| leg r2 ref | 2026-11-13 | Gemini 3.1 1K | asset_wtCk6EP7MejTS8EUb8WeU2G2 | 13 | Straight, ball on the axis. Critic pass (watch: plate slightly off axis) |
| hull mesh a | 2026-11-13 | Tripo P2 | from hull r2, asset_hmptg3NNArFu9bFdR8zNTALK | 240 | Retired: Tripo invented a second hatch and lost the band's stripes; `_retired/tick-hull-sideview-two-hatches-band-lost.glb` |
| leg mesh | 2026-11-13 | Tripo P2 | from leg r2, asset_83SmCzZqjGPkDeTW1sSYpQ8w | 240 | `tick-leg.glb`, 3,004 tris |
| hull mesh b | 2026-11-13 | Tripo P2 | from hull r1, asset_uyZkHbhGQhm8qWouzx3zSFLC | 240 | `tick-hull.glb`, 7,516 tris: one eye at the front, band, vent; the band's stripes read muddy. Picked over mesh a, though the critic failed its ref for socket count: the canon front reads, and Tripo makes its own underside |

Total 772 CU. Critic: `feedback/synthetic/critic/2026-11-13-asset-049-part-refs.md`. Rig data: `art/hardlight/meshes/tick-drone/README.md` and `tick.rig.json`. Preview: `tick-assembled-preview.jpg` (six legs hung by eye, not a rig).

Canon: kr0 marked keep on the Review Desk on 2026-11-13 (`feedback/human/2026-11-13-review-desk-marks.md`). The files stay where they were made: `art/hardlight/meshes/tick-drone/tick-hull.glb`, `art/hardlight/meshes/tick-drone/tick-hull-ref.jpg`, `art/hardlight/meshes/tick-drone/tick-leg.glb`, `art/hardlight/meshes/tick-drone/tick-leg-ref.jpg`.

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-13 | hull mesh b, leg mesh | keep | (no note) |
