# Street kit meshes (uplink area breakables)

Spec: `art/specs/ASSET-069-street-kit-grime-meshes.md` (kept by kr0 2026-11-18), from the canon refs of `art/specs/ASSET-050-street-kit-meshes.md` (`art/levels/megacity/canon/street-kit-grime-*-v1.jpg`). Layout and counts: `design/city-planning.md` §11. The look is the grimy dystopian future (kr0's fix mark on r2, 2026-11-18: "this reads as metro"). The r2 metro-look meshes are kept in `r2-metro/` as possible ancient decoration; rusted r2 hulks are in `derelict/`.

![preview](street-kit-preview.jpg)

## Parts

All parts are one mesh with one baked ink texture, unlit-friendly (metallic 0, roughness 1). Units are metres, Y up.
**Pivot:** base centre (y 0, centred on x and z). **Front:** +Z (Unity forward). No joints.

| File | Tris | Size x / y / z (m) | Notes |
| --- | --- | --- | --- |
| `street-mast.glb` | 3,861 | 2.8 / 14.0 / 5.9 | Cabled State mast, sodium head, red lamp, camera |
| `street-kiosk.glb` | 4,002 | 3.4 / 4.0 / 3.7 | Patched-plate kiosk, violet sign (tinted 40+ degrees off crew pink), shadow card behind the shutter |
| `street-vending.glb` | 3,989 | 1.7 / 2.5 / 1.4 | Gunmetal armoured vending machine, violet screen |
| `street-barricade.glb` | 3,838 | 4.3 / 1.5 / 1.2 | Concrete barricade, State red band, chevrons |
| `street-patrol-car.glb` | 8,000 | 6.5 / 3.9 / 10.0 | Armoured State patrol hull on wheel pods, red lamps; 6.5 m wide, scale x about 0.77 for a 5 m slot |
| `street-ambulance.glb` | 8,000 | 4.3 / 4.2 / 10.0 | Megacorp armoured ambulance, six wheel pods, cyan stripe and cross |
| `street-metroliner-car.glb` | 8,000 | 6.4 / 6.0 / 26.0 | Sealed bullet-nose State pod on a mag-rail shoe (r3 b); place 3 nose to tail; scale x and y to 5 m |
| `street-metro-pod-c.glb` | 8,000 | 6.0 / 5.8 / 26.0 | Variant c, heavier roof cables |

Unity uses copies in `unity/Assets/Hardlight/Art/Meshes/` (`PlazaKitTable.cs`); the m3 meshes were copied over the r2 copies on 2026-11-18 (same `.meta` files, so GUIDs hold), and the two derelict hulks were added as background wrecks (`StreetPropKind.Wreck` in `Runtime/Dressing/StreetProps.cs`); kr0's PC still has to rebuild the mesh refs (Hardlight > Build > Rebuild Mesh Refs) and verify them.

## How they were made

1. Refs cut from the ASSET-065 r2 breakables sheet (`art/drafts/ASSET-050/r2/crops/`), and one isolated metroliner car drawn with Gemini 3.1 Flash (`art/drafts/ASSET-050/r2/metroliner-car-ref.jpg`). The critic gated every ref before meshing.
2. Trellis 2 image-to-3D (`model_trellis-2`, 45 CU, resolution 1024, decimation 100k, texture 2048). It kept the ink texture as well as Tripo at a fifth of the cost; Hunyuan 3D 2.1 failed the same test.
3. `fit/decimate.py` (python, needs trimesh, pymeshlab, xatlas, scipy, Pillow): quadric decimation of the geometry to budget, a new UV atlas, the texture re-baked from the source surface, ground-shadow sheets removed, then base-centre pivot, yaw and metres.
   `python3 fit/decimate.py raw.glb out.glb TRIS SIZE [YAW]`, where SIZE is a height in metres or `L<metres>` for the longest side, and YAW is degrees or `auto` (long axis onto X) with an optional `+deg`.
   The settings used: mast `4000 14 90`, kiosk `4000 4 0`, vending `4000 2.5 -90`, barricade `4000 1.5 auto`, patrol car and ambulance `8000 L10 auto+90`, metroliner car `8000 L26 auto+90`.

## Not in this kit

The van, planter and State monument are drawn on the sheet but were not asked for as meshes. A concrete barricade may also come from Concrete Props Pack (free on the Asset Store, see `research/2026-11-16-asset-store-free-street-props.md`) if kr0 adds it.

## kr0's fix mark (2026-11-18) and round r3

kr0 marked these r2 meshes fix: they read as a modern metro, not the grimy dystopian future; the cars and train look anachronistic. They now live in `r2-metro/`, replaced by the m3 meshes below. Round r3 (spec `art/specs/ASSET-050-street-kit-meshes.md`) drafts grimy-future 2D refs for the live breakables in `art/drafts/ASSET-050/r3/`, and derelict variants (same geometry, brown rust and faded texture) in `art/drafts/ASSET-050/r3/derelict/`, as background decoration, not breakables. kr0 kept both on 2026-11-18.

## Derelict decoration (kr0 keep, 2026-11-18)

Rusted, ancient hulks of the r2 vehicles, for background dressing only: not breakables, not State or megacorp kit in service. Same geometry, pivot, size and triangle count as the r2 file; only the baked ink texture is weathered (brown mottled rust, faded paint, dead lamps, dark glass). Made locally at 0 CU by `art/drafts/ASSET-050/r3/derelict/weather.py`; the kept preview is `art/levels/megacity/canon/street-kit-derelict-v1.jpg`.

| File | Tris | Size x / y / z (m) | From |
| --- | --- | --- | --- |
| `derelict/street-patrol-car-derelict.glb` | 8,000 | 4.9 / 3.5 / 10.0 | `r2-metro/street-patrol-car.glb` |
| `derelict/street-ambulance-derelict.glb` | 8,000 | 4.1 / 4.4 / 10.0 | `r2-metro/street-ambulance.glb` |

The metroliner, kiosk and vending hulks were retired (`art/drafts/ASSET-050/r3/derelict/_retired/`).

## Grimy-future meshes (m3, kr0 keep 2026-11-18)

The Trellis 2 meshes from the kept r3 refs (canon `art/levels/megacity/canon/street-kit-grime-*.jpg`), made in `art/drafts/ASSET-069/m3/` (`fix.py`, `render.py`), are now the parts listed at the top. The How-they-were-made steps above describe r2; m3 used the same Trellis settings and `decimate.py`, plus `m3/fix.py` (turns, magenta tint, critic fixes).
