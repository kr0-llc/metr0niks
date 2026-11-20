# Quaternius Downtown City MegaKit: what the Foundry kit uses

Source: Downtown City MegaKit [Source] by Quaternius, **CC0 1.0** (public domain; `License_Source.txt`). Credit: "Quaternius, CC0". kr0 downloaded it and accepted it for clutter (2026-11-20, Review Desk, q-foundry-kit-spend). The pack itself stays in kr0's Downloads, read only; only the files below are copied, unchanged. Inspection: `research/2026-11-20-quaternius-downtown-megakit.md`.

## Copied (`_source/`, byte copies of `Exports/glTF/<Name>.gltf` and `.bin`; the underscore keeps them off the Review Desk, which lists every model under art/)

No pack texture is copied or shipped: the `.gltf` files still name their `T_*` textures, which are missing on purpose (the Blender importer warns, and nothing uses them).

| Source | Pack tris | Kit piece (set f, round 3) | Kit tris (LOD0 / LOD1) | What changed |
| --- | --- | --- | --- | --- |
| `Prop_ACUnit` | 136 | `wall-ac` | 28 / - | Round-overs (0.02 to 0.08 m) welded into sharp corners; real size 0.9 x 0.6 x 0.35 m on a 1 m slot, raised 0.15 m on two angle brackets we added; body trim role on the trim strip, front face on the roller strip so the slats read as a louvred grille |
| `Metal_Column_Small_Bottom` | 112 | `pipe-stack` | 36 / - | A 0.28 m square riser with its sleeve joint; stretched from 3 m to one 4 m floor; back face on the wall dropped, a top cap added (the pack column is open); centre 0.5 m from the pivot like `pipe-run`, so floors stack end to end; pipe strip on the sides |
| `Metal_Column_Small_Top` | 120 | `canopy-post` | 35 / - | The post with its cap, 3 m nominal (stretch Y to the canopy deck), authored in the canopy's frame: centre 0.5 m along x, z 1.6 to 1.92 under the fascia; free standing, every side kept but the foot |
| `DoorFrame_Metal_Single` + `Door_2` | 239 + 186 | `door-metal-side` | 80 / 16 | Too detailed for the bevel rule (0.02 to 0.1 m mouldings; welding them mangled the 0.1 m jambs) and over the 150 clutter budget, so it is a 4 x 8 base bay inside the bay budget: the frame rebuilt chunky from the pack's measured layout (2 x 3 m outline, 2.7 m header from the transom glass, 0.12 m jambs set 0.2 m proud, sidelights, transom bar and glass) around one `Door_2` leaf at its 1.0 x 2.2 m outline on the door strip; plinths, pilasters and base top belt as `bay-loading-door-4` |
| `Prop_Drain` | 10 | `drain` | 2 / - | Its 0.59 m top face only (the 0.04 m rim is under the bevel rule), 0.02 m over the ground, centred in a 1 x 1 ground footprint; roller strip, so the slats read as bars |
| `Prop_ManholeCover` | 118 | `manhole` | 14 / - | Its rim outline (0.93 m) cut to 16 sides, flat, 0.02 m over the ground, centred in 1 x 1; plated strip (riveted edge, rust) |

Every piece: pack materials to our roles (`MI_Trim*`, `MI_Ornaments` and metal to trim; `MI_Glass` and interiors to glass; brick and concrete to mass), UVs box-mapped by the face's main axis onto `foundry-kit-f-trim.jpg` strips at 128 px per metre along U (V fitted to the facet), hard normals, pivots refit to the kit contract (`art/hardlight/kit/foundry/README.md`), LOD0 only except the door bay. Built by `art/hardlight/kit/foundry/blender/pack_pieces.py` (called from `build_kit.py`).

## Outputs

- `unity/Assets/Hardlight/Art/Meshes/FoundryKit/Pack/kit-f-<id>-lod<n>.glb`
- Draft copies: `art/drafts/ASSET-081/meshes/f/pack/` (drafts until kr0 marks ASSET-081)
- Rows in `art/hardlight/kit/foundry/pieces.json` carry `"dir": "FoundryKit/Pack"`, the source, and `"pending_id": true`.

## Ids

All six ids are new and **pending kr0's yes** before `KitCatalog` takes them (section 13 of `design/city-planning.md` names "AC units" and "pipe stacks" as wall clutter but has no ids for them): `wall-ac`, `pipe-stack`, `canopy-post`, `door-metal-side`, `drain`, `manhole`.

## Not used

`Metal_Column_3` and `_4` (stepped steel angles, they read as corner trim, not pipes), `Metal_Column_Small_Center` (a plain shaft; `_Bottom` has the joint), every brick, sign, marble, street and building piece (slice 4 decides the housing walls).

## Housing set h (ASSET-083, slice 4b)

Copied to `_source/` as used (byte copies, no textures): `WornBrick_Plain_3`, `WornBrick_Plain_4`, `WornBrick_Inset_Plain`, `WornBrick_Bottom`, `WornBrick_WindowTriple`, `WhiteBrick_Window`, `WhiteBrick_Column`, `Brick_Window_Square_Single`, `Brick_CornerColumn_Bottom`, `_Center`, `_Top`, `Cornice_WornBrick_Center`, `Cornice_WhiteBrick_Center`, `Cornice_Metal_Center`, `Cornice_Small_Metal_Center`, `Roof_4x4`, `DoorFrame_WornBrick`, `DoorFrame_MetalBrick`, `Metal_FirstFloor_Window`, `Door_3`, `Prop_Awning`, `Prop_Awning_Long`, `Prop_FireEscape_Bottom`, `_Center`, `_Top`.

The pack's walls are 0.2 m slabs whose windows and doors sink behind the wall face, with 0.02 to 0.1 m mouldings; the kit contract allows nothing behind the wall plane and draws ink only on steps of 0.15 m or so. So, as with `door-metal-side`, every housing piece keeps the pack's measured layout (window and door outlines, sill and head heights, cornice profile, awning pitch and valance, fire escape deck and rail heights, the 2 m module as half a 4 m bay, 3 and 4 m floors) and is rebuilt chunky in `art/hardlight/kit/foundry/blender/build_housing.py`. No pack vertex or texture ships; brick is drawn as value in `foundry-kit-h-trim.jpg`. Per-piece sources, sizes and triangles: `art/hardlight/kit/foundry/blender/README-housing.md`. Copied but not used in r1 (kept as the layout reference): `WornBrick_Inset_Plain`, `WornBrick_WindowTriple`, `Cornice_WhiteBrick_Center`. Not used: `Prop_Bollard` (no section 13 id), every sign, marble, street and building piece.
