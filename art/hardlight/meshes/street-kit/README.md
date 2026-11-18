# Street kit meshes (uplink area breakables)

Spec: `art/specs/ASSET-050-street-kit-meshes.md`. Concept: `art/levels/megacity/canon/uplink-breakables-v1.jpg` and `station.jpg` (ASSET-065, canon). Layout and counts: `design/city-planning.md` §11 (breakables and the metroliner station). Status: draft until kr0 marks them on the Review Desk.

![preview](street-kit-preview.jpg)

## Parts

All parts are one mesh with one baked ink texture (1024 px, unlit-friendly: metallic 0, roughness 1). Units are metres, Y up.
**Pivot:** base centre (y 0, centred on x and z). **Front:** +Z (Unity forward). No joints.

| File | Tris | Size x / y / z (m) | Front (+Z) | Notes |
| --- | --- | --- | --- | --- |
| `street-mast.glb` | 4,000 | 1.1 / 14.0 / 5.7 | lamp arm points +Z | 14 m sodium light mast; the lamp head is the only Sodium surface |
| `street-kiosk.glb` | 4,000 | 3.9 / 4.0 / 4.8 | roll-up shutter and awning | 4 m kiosk; z includes the awning |
| `street-vending.glb` | 4,000 | 1.5 / 2.5 / 1.2 | magenta panel | Megacorp magenta panel, not crew pink `#ff4f9a` |
| `street-barricade.glb` | 2,730 | 5.3 / 1.5 / 1.6 | either long face | Grey concrete jersey barricade, long axis on X; a ground shadow sheet Trellis added was cut off |
| `street-patrol-car.glb` | 8,000 | 4.9 / 3.5 / 10.0 | grille | State patrol car with red roof lamp |
| `street-ambulance.glb` | 8,000 | 4.1 / 4.4 / 10.0 | cab | Cream and teal, no State red |
| `street-metroliner-car.glb` | 8,000 | 5.1 / 6.8 / 26.0 | either end (middle car) | One car, place 3 nose to tail. Height includes the bogies; §11 says 5 x 5 x 26, so scale y by 0.73 in the prefab if the deck needs the 5 m box |

Vehicles are scaled to 10 m long (§11: vehicles 10 x 3 x 5 m); their natural height is kept, so they read a little tall. Scale y in the prefab if a slot needs exactly 3 m.

## How they were made

1. Refs cut from the ASSET-065 r2 breakables sheet (`art/drafts/ASSET-050/r2/crops/`), and one isolated metroliner car drawn with Gemini 3.1 Flash (`art/drafts/ASSET-050/r2/metroliner-car-ref.jpg`). The critic gated every ref before meshing.
2. Trellis 2 image-to-3D (`model_trellis-2`, 45 CU, resolution 1024, decimation 100k, texture 2048). It kept the ink texture as well as Tripo at a fifth of the cost; Hunyuan 3D 2.1 failed the same test.
3. `fit/decimate.py` (python, needs trimesh, pymeshlab, xatlas, scipy, Pillow): quadric decimation of the geometry to budget, a new UV atlas, the texture re-baked from the source surface, ground-shadow sheets removed, then base-centre pivot, yaw and metres.
   `python3 fit/decimate.py raw.glb out.glb TRIS SIZE [YAW]`, where SIZE is a height in metres or `L<metres>` for the longest side, and YAW is degrees or `auto` (long axis onto X) with an optional `+deg`.
   The settings used: mast `4000 14 90`, kiosk `4000 4 0`, vending `4000 2.5 -90`, barricade `4000 1.5 auto`, patrol car and ambulance `8000 L10 auto+90`, metroliner car `8000 L26 auto+90`.

## Not in this kit

The van, planter and State monument are drawn on the sheet but were not asked for as meshes. A concrete barricade may also come from Concrete Props Pack (free on the Asset Store, see `research/2026-11-16-asset-store-free-street-props.md`) if kr0 adds it.

## kr0's fix mark (2026-11-18) and round r3

kr0 marked these r2 meshes fix: they read as a modern metro, not the grimy dystopian future; the cars and train look anachronistic. They stay in use until r3 meshes replace them. Round r3 (spec `art/specs/ASSET-050-street-kit-meshes.md`) drafts grimy-future 2D refs for the live breakables in `art/drafts/ASSET-050/r3/`, and derelict variants (same geometry, brown rust and faded texture) in `art/drafts/ASSET-050/r3/derelict/`, as background decoration, not breakables. Neither is in this folder until kr0 keeps them.

## Derelict decoration (kr0 keep, 2026-11-18)

Rusted, ancient hulks of the r2 vehicles, for background dressing only: not breakables, not State or megacorp kit in service. Same geometry, pivot, size and triangle count as the r2 file; only the baked ink texture is weathered (brown mottled rust, faded paint, dead lamps, dark glass). Made locally at 0 CU by `art/drafts/ASSET-050/r3/derelict/weather.py`; the kept preview is `art/levels/megacity/canon/street-kit-derelict-v1.jpg`.

| File | Tris | Size x / y / z (m) | From |
| --- | --- | --- | --- |
| `derelict/street-patrol-car-derelict.glb` | 8,000 | 4.9 / 3.5 / 10.0 | `street-patrol-car.glb` |
| `derelict/street-ambulance-derelict.glb` | 8,000 | 4.1 / 4.4 / 10.0 | `street-ambulance.glb` |

The metroliner, kiosk and vending hulks were retired (`art/drafts/ASSET-050/r3/derelict/_retired/`).

## Grimy-future meshes (m3, drafts)

kr0 kept the r3 grimy-future refs (canon `art/levels/megacity/canon/street-kit-grime-*.jpg`). Their Trellis 2 meshes are in `art/drafts/ASSET-069/m3/` (preview `street-kit-m3-preview.jpg`) and replace the files above only after kr0 keeps them.

