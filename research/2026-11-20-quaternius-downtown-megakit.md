# Quaternius Downtown City MegaKit: what fits the Foundry kit (2026-11-20)

kr0 downloaded the Source version to `/home/kr0/Downloads/Downtown City MegaKit[Source]` (1.1 GB; read only, never moved).
The license file is copied to `art/hardlight/kit/packs/quaternius-downtown/License_Source.txt`: **CC0 1.0 Universal**, public
domain, models by Quaternius. No attribution needed; we credit it anyway in the art spec.

## What is in it

- **Formats:** `Exports/glTF` (315 pieces, `.gltf` + `.bin`, textures by URI), `Exports/FBX`, `FBX (Unity)` with `Collisions`,
  `glTF (Godot)`, `FBX (Unreal Engine)`; `Blends/ModularCity.blend` (one file, every piece) with the textures; engine sample
  projects as zips (Unity URP 2022.3, Godot 4.5, UE 4.27).
- **Materials:** PBR, 1k to 2k textures per material family (`T_RedBrick`, `T_WhiteBrick`, `T_WornBrick`, `T_Concrete`,
  `T_MetalConcrete`, `T_Trim`, `T_RoofSlate`, `T_Ornaments`, `T_Shop_Signs`, decals, fake interiors with HDR cube maps). 25
  material instances; most used: `MI_Trim_MetalConcrete` (130 pieces), `MI_Trim` (95), `MI_InteriorWall` (92), `MI_Glass` (46).
- **Grid:** walls are **2 m wide** modules at **1, 3 or 4 m** high (`Brick_Plain_1/3/4`), 0.2 m thick; cornices 2 x 1 m; roofs
  2 x 2 m; window walls 2 or 4 m wide, 3 or 4 m high. Two pack modules make one of our 4 m bays; its 3 and 4 m floors match our
  storeys. Pivot conventions differ from ours (refit in Blender: lower-left on the wall plane, +Z out).
- **Triangles (median 64 per piece):**

| Category | Pieces | Triangles | Fit for us |
| --- | --- | --- | --- |
| Brick, WhiteBrick, WornBrick walls (plain, window, bay window, columns, 90 deg) | 62 | 2 to 1250 | **Housing (H set), slice 4**: plain and window walls, columns; recoloured by role, no brick texture |
| Cornice (brick, metal, trim, marble) | 35 | 6 to 295 | Housing and shed cornices; metal cornice also on industrial sheds |
| Roof (flat 2 x 2, slate mansard, slate with dormer) | 13 | 2 to 390 | Flat roof tiles for housing; mansards do not fit the belt |
| Door, DoorFrame (metal single, metal brick, worn brick, wooden) | 11 | 186 to 860 | Metal and worn-brick frames and doors: housing bases, shed side doors (LOD0 only) |
| Metal columns and trims | 19 | 6 to 578 | **Clutter now**: metal columns as pipe stacks and canopy posts |
| Prop_ACUnit | 1 | 136 | **Clutter now**: wall AC on middle floors (inside the 150 budget) |
| Prop_FireEscape (bottom, centre, top) | 3 | 1280 to 1824 | **Housing, slice 4**, after a Blender cut to about 300 per floor (rails as quads), LOD0 only |
| Prop_Awning (plain, long) | 2 of 7 | 118 | Housing shop bases; branded ones (Bakery, Carmines, Pub) not used |
| Prop_Bollard, Drain, ManholeCover | 3 | 10 to 190 | Street clutter (the bollard needs a cut to 150) |
| Stairs (entrance, rails) | 11 | 116 to 876 | Housing stoops, maybe |
| Prop_Sign_* (English shop names) | 13 | 12 to 2994 | **No**: our signs are the Chinglish sign atlas |
| Marble, Ornaments, Planters, ColumnArch, EntranceArch | 32 | 8 to 1772 | **No**: downtown civic, not the belt |
| Street, Sidewalk, Decals | 67 | 2 to 892 | **No**: our streets are the voxel ground |
| Building_Large_1 to 3 (whole buildings) | 7 | 18k to 76k | **No**: over every budget |

## Style

The pack is a realistic-stylised New York downtown: red and white brick, marble, PBR detail, interiors behind glass. Untouched it
does not match the ink look (flat colour masses, thick lines, no PBR). It works only **retextured**: in Blender each material maps
to one of our vertex-colour roles (brick and concrete to mass, `MI_Trim*` and metal to trim, `MI_Glass` and interiors to glass,
lit interiors to glow), UVs are remapped onto our trim atlas strips (box map, 128 px per metre), the pack textures are dropped,
and its 0.02 to 0.05 m bevels are kept only where they are 0.15 m or more (else no ink line). No pack texture ships.

## Recommendation

1. **Slice 2b (now):** import `Prop_ACUnit`, `Metal_Column_3/4/Small_*` (pipe stacks, canopy posts), `DoorFrame_Metal_Single`
   with `Door_2` (shed side doors), `Prop_Drain` and `Prop_ManholeCover`: clutter on the hall middle floors and bases so AC units and
   lamps do not float on blank walls.
2. **Slice 4 (housing H1 to H6):** the worn-brick and white-brick plain and window walls (2 m, 3 and 4 m high), brick columns and
   90 degree corners, brick and metal cornices, flat roof tiles, metal door frames, the fire escape cut to budget, two plain awnings,
   the bollard cut to 150.
3. Do not import signs, marble, ornaments, planters, streets or whole buildings.

Copies of what a slice uses go to `art/hardlight/kit/packs/quaternius-downtown/` (source `.gltf`/`.bin` as used, the license, a
README of what was changed), the retextured GLBs to `unity/Assets/Hardlight/Art/Meshes/FoundryKit/Pack/`.
