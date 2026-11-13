# Tick drone (spider bot) meshes (ASSET-049)

Two Tripo P2 parts for the tick drone, made 2026-11-13 from kr0's canon sheet (`art/characters/tick-drone/canon/turnaround-v1.jpg`, crops in `crops/`). Drafts until kr0 marks them. Spec: `art/specs/ASSET-049-tick-drone-meshes.md`.

| File | Part | Tris | Ref asset | Mesh asset |
| --- | --- | --- | --- | --- |
| `tick-hull.glb` | Round body: one eye at the front (+Z), band, vents, underside sockets | 7,516 | asset_LYFmQF36PCWR6Y7FNfAb7a5U | asset_uyZkHbhGQhm8qWouzx3zSFLC |
| `tick-leg.glb` | One straight leg, hip ball to foot tip; mount six times | 3,004 | asset_wtCk6EP7MejTS8EUb8WeU2G2 | asset_83SmCzZqjGPkDeTW1sSYpQ8w |

`-ref.jpg` is the image Tripo saw, `-thumb.jpg` a front, side and three-quarter render. `_retired/` holds the first hull mesh (side-view ref: a second hatch and a plain yellow band) and the failed refs.

## Rig data

`tick.rig.json`, scene frame as for the other Tripo units (front +Z). The leg's hip ball is at u 0.50, v 0.97, w 0.48 and the foot tip at v 0.02; it is straight, so the view bends nothing but the hip (TickView swings each hip about X; climbing tilts the body). The hull's six sockets are on the underside rim but not cleanly modelled: place the hips by eye in the showroom, at TickView's current hip positions (side x ±0.55 of the body radius, y −0.15, three per side), and let the legs hide any gap. Leg length about 0.75 of the hull height in the preview.

## Not done

Unity import, `TickView` Tripo section, F1 flip, grade: the lead thread owns `EnemyView*`/`TickView` and the climbing; this needs kr0's PC or that thread.
