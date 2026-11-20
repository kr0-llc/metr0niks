# Foundry city kit, housing set h (ASSET-083)

Tenement and workshop block pieces (`design/city-planning.md` section 13, Recipes and Housing) and their trim atlas, for slice 4b (BOARD.md slice 4 plan). Spec: `art/specs/ASSET-083-foundry-housing-set.md` (status review, not canon). Set f (halls) is `../README.md`; every convention there holds here unless this file says otherwise.

## Rebuild

From the repo root (Blender 5.3 at `/snap/bin/blender`, headless; the atlas needs system Python with numpy and PIL):

```
python3 art/hardlight/kit/foundry/blender/paint_atlas.py --set h                          # H atlas, both copies
blender -b -P art/hardlight/kit/foundry/blender/build_housing.py                          # GLBs, both copies, set h rows in pieces.json
blender -b -P art/hardlight/kit/foundry/blender/preview_housing.py -- --out /tmp/hprev     # tiles and the two-building assembly
python3 art/hardlight/kit/foundry/blender/preview_housing.py --compose /tmp/hprev          # preview/housing-sheet.png
```

`build_housing.py -- --only <id>` rebuilds one piece (pieces.json left alone). The build fails if a piece leaves its box, a GLB lacks COLOR_0, TEXCOORD_0 or NORMAL, the GLB's triangle count differs from the built one, or a count is over budget. Deterministic (no random in the meshes, a seed per atlas strip). `paint_atlas.py` without `--set h` paints set f's atlas exactly as before; `build_kit.py` and `compose_sheet.py` keep and skip the set h rows.

| File | What |
| --- | --- |
| `build_housing.py` | One function per piece id, LOD0 and LOD1; export and the set h rows in `pieces.json` |
| `trim_layout_h.json` | The H strip table (below); `kit_common` reads it in place of `trim_layout.json` for this set |
| `paint_atlas_h.py` | Paints `foundry-kit-h-trim.jpg` (called by `paint_atlas.py --set h`) |
| `preview_housing.py` | Preview tiles, a tenement and a workshop block, and the sheet |
| `../foundry-kit-h-trim.jpg` | The atlas (copy at `unity/Assets/Hardlight/Art/Meshes/Tex/foundry-kit-h-trim.jpg`; the WebGL override caps every `Tex/*.jpg` to 1024, so it is covered once Unity makes its `.meta`) |
| `../preview/housing-sheet.png` | The sheet: street and high views on top, every piece below (LOD0 left, LOD1 right) |
| `unity/Assets/Hardlight/Art/Meshes/FoundryKit/H/kit-h-<id>-lod<n>.glb` | The meshes (same bytes in `art/drafts/ASSET-083/meshes/h/`, drafts until kr0 marks ASSET-083) |

## Frame, roles, UVs, heights

- Frame, pivots and roles as set f: metres; +X along, +Y up, +Z out of the wall; origin at the lower-left on the wall plane; nothing behind z 0; roof pieces on y 0 with +X along and +Z across. `COLOR_0` mass (1,0,0), trim (0,1,0), glow (0,0,1), glass (0,0,0). No material exported; the H material is one `HlInkLit` on `foundry-kit-h-trim`.
- **Heights (section 13 housing grid):** middle bays are authored at 3 m (`nominal_h` 3, a 3 m storey); base bays at 4 m; the top band is `bay-blank` stretched by hgt / 3; corner piers at 16 m. Detail y fractions: middle bays window 0.8 to 2.4 m (sill 0.66 to 0.8); base bays plinth 0 to 0.5, base top belt 3.55 to 4.0, shutter and roller box 0 to 3.3, shopfront opening 0 to 2.9 and sign board 2.95 to 3.45; piers plinth 0 to 0.5, belt 3.55 to 4.0 (the 4 m base top), cap 15.6 to 16. The pier's foot and belt are under 4 m, so `KitMeshes`' hall rule (keep the foot to 8 m, stretch above) also holds, only stretching brick between 8 m and the cap.
- **Brick keeps its course size:** every wall face maps V to one 3 m storey of the brick strip (`mass`): middle bays y 0 to 3; base bays y 0.5 to 3.5; pier shafts in storey sections, each on another 4 m of U (so worn patches never stack). A storey-stretched top band stretches its brick by the same factor.
- **Colour roles the implementer maps (section 13 palettes):** tenement mass Rust, Ochre or AwnTeal, trim a darker partner; workshop Ochre mass, Rust trim. `bay-shutter`'s curtain and roller box and the `canopy` cloth are the **trim** role: colour them AwnTeal (section 13 "AwnTeal shutters"; AwnRed only as awning cloth). Boards on `bay-plated` are trim too (another colour from the wall). Shopfront display and transom are **glow** (WinWarm at night, or shop neon on the base only); windows are **glass** (lit per instance as set f's windows; mark `bay-window` a window in the catalogue). The roof deck is **mass** on the roof strip: colour it Rust.
- **Variety:** every strip is 4 m periodic-safe; the per-instance U shift `((Variant + Tone) % 4) x 4 m` picks other windows (glazing has 16 one-metre patterns; a bay uses two), other boards, another shutter (segment 2 is half up), other brick patches and another deck layout. The preview places raw GLBs with no shift, so it shows the repeats the shift removes.

## Pieces (measured)

| Key in pieces.json | Section 13 id | Size w x h (m) | Relief | tri0 / tri1 | Budget | Pack layout kept | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `kit-h-bay-blank` | `bay-blank` | 4 x 3 | 0.3 (measured 0) | 2 / 2 | 80 / 16 | `WornBrick_Plain_3`, `WhiteBrick_Plain_3` | One brick face; also the top band |
| `kit-h-bay-window` | `bay-window` | 4 x 3 | 0.3 | 70 / 14 | 80 / 16 | `WhiteBrick_Window`, `Brick_Window_Square_Single` | Two 1.1 x 1.6 windows, frames and reveals 0.12 proud, head ledge, deep sills; glazing segments 0 and 1 |
| `kit-h-bay-plated` | `bay-plated` (boarded) | 4 x 3 | 0.3 | 50 / 14 | 80 / 16 | `WhiteBrick_Window` | The window openings boarded 0.08 proud (trim, plated segments 0 and 2), sills kept |
| `kit-h-bay-blank-base` | `bay-blank` at the base (set f's variant name) | 4 x 4 | 0.3 | 16 / 6 | 80 / 16 | `WornBrick_Plain_4`, `WornBrick_Bottom` | Plinth, brick, base top belt |
| `kit-h-bay-shutter` | `bay-shutter` | 4 x 4 | 0.4 | 60 / 16 | 80 / 16 | `DoorFrame_MetalBrick` | 3.2 x 2.7 roller shutter, guide jambs, roller box, plinths, belt |
| `kit-h-bay-workshop-front` | `bay-workshop-front` | 4 x 4 | 0.3 | 76 / 16 | 80 / 16 | `DoorFrame_WornBrick`, `Metal_FirstFloor_Window`, `Door_3` | Lit display over a stall riser, mullion, 2.3 m door, transom bar and light, blank sign board |
| `kit-h-corner-pier-2`, `-3`, `-4` | `corner-pier` | 2, 3, 4 x 16 | 0.5 | 90 / 20 | 120 / 24 | `Brick_CornerColumn_*`, `WhiteBrick_Column` | Chamfered brick shaft 0.4 proud in storey sections, plinth, belt at 4 m, cap |
| `kit-h-parapet` | `parapet` | 4 x 1 | 0.4 | 24 / 4 | 40 / 12 | `Cornice_WornBrick_Center`, `Cornice_Small_Metal_Center` | Brick upstand, course band at the roof line, stepped coping, scupper at x 3.5 |
| `kit-h-cornice` | `cornice` | 4 x 1 | 0.45 | 32 / 4 | 40 / 12 | `Cornice_Metal_Center` | The metal cornice's profile scaled out to 0.45, two brackets (housing recipes cap with `parapet`; built for completeness) |
| `kit-h-parapet-deck` | roof deck, a variant of `parapet` | 4 x 4 roof tile | roof | 4 / 4 | 40 / 12 | `Roof_4x4` | Two 4 x 2 quads on the roof strip (the second on another 4 m segment), on y 0 |
| `kit-h-canopy` | `canopy` | 4 x 1, 1.5 out | 1.5 | 38 / - | 150 / - | `Prop_Awning`, `Prop_Awning_Long` | The plain awning's pitch (0.65 m over 1.5 m) and 0.3 m valance, both sides of the cloth, cheeks, head bar, two arms. Local y 0 is the valance foot: place its top (y 1) under the base belt, at y 2.55 on a 4 m base |
| `kit-h-fire-escape` | `fire-escape` | 4 x 3, 1.5 out | 1.5 | 60 / - | 150 / - | `Prop_FireEscape_Bottom`, `_Center`, `_Top` | Center's 1424 tris cut to deck, 1 m rail (bars on the grate strip, both faces), mid and top rails, corner posts, one stair flight to the next deck; one a floor from floor 2 |

Rows carry `set: "h"`, `id`, `dir: "FoundryKit/H"`, `atlas`, `w`, `h`, `relief`, `nominal_h`, `kind`, `tri0`, `tri1`, `budget0`, `budget1`, `bounds0`, `bounds1` and `source`; the two variants carry `variant_of` and `variant`. Keys are prefixed `kit-h-` so no set h row shadows a set f row of the same id (the set f GLB test and `ReadPieces` look rows up by bare id).

## Strip table (`trim_layout_h.json`, 2048 px, 128 px per metre)

| Strip | Rows (px from top) | Metres | Role | Use |
| --- | --- | --- | --- | --- |
| 0 mass | 0 to 384 | 3.0 | mass | Painted brick, one storey: faint 0.25 m courses, worn patches (at most one a 4 m segment) with stronger courses and darker bricks, rust under the two `bay-window` sills, streaks and soot from the head, grime at the foot. Every wall face, V pinned to a storey |
| 1 glazing | 384 to 640 | 2.0 | glass | 16 one-metre windows: sash, four panes, blind, curtain, a boarded pane, a crack, an AC box, a dark room |
| 2 roller | 640 to 896 | 2.0 | trim | Shutter curtains, one per 4 m: slats, bottom rail and lock plate, dents and streaks; segment 2 half up, segment 3 older |
| 3 plated | 896 to 1152 | 2.0 | trim | Boards, one per metre: planks, riveted sheet, cross-braced boards, corrugated sheet |
| 4 roof | 1152 to 1408 | 2.0 | mass | Rust and tar roof deck: tar paper laps, a rusted sheet patch in half the 4 m segments, ponding stains, rust specks; no ink at head or foot |
| 5 glow | 1408 to 1536 | 1.0 | glow | Shopfront display: near white, mullions every metre, shelves and goods as flat shapes, one dimmer pane a segment |
| 6 trim | 1536 to 1664 | 1.0 | trim | Every trim facet: ink at both long edges, sparse rivets, short drips |
| 7 plinth | 1664 to 1792 | 1.0 | trim | Plinths, stall risers, pier feet: concrete, grime and splash, joints every 2 m |
| 8 awning | 1792 to 1920 | 1.0 | trim | Canvas stripes 0.5 m wide, hem, head shadow, rain stains |
| 9 grate | 1920 to 1984 | 0.5 | trim | Fire escape decks, treads, rail panels: light bars every 0.125 m on a dark ground |
| 10 door | 1984 to 2048 | 0.5 | trim | Door leaves, one per metre: panels or a wired glass light, kick plate, handle |

`HlMeshRefsBuilder.KitStrips` can read this file unchanged: it finds `trim`, `glazing`, `roller` and `roof`, and falls back from `panel` to `mass` (the brick).

## Gaps against section 13 (ids not invented)

- **Variant names used:** `bay-blank-base` (set f's base-zone variant name, here 4 x 4) and `parapet-deck` (section 13's roof deck, "a variant of the cap id ... `parapet` on a housing roof"; file name per set f's `kit-<set>-<id>[-<variant>]`). Neither is a new id.
- **Not built here, H-set ids in section 13:** `balcony-cage`, `sign-arm` (029, picture-only), `cable-bundle`, `roof-antenna`, `roof-ac-cluster` (the plan routes these to the 031 code); `roof-tank`, `roof-shack`, `flat-roof-plant` (S voxels, code-built stand-ins first, plan 4b); `pipe-run` and `pipe-run-h` on the H atlas (set f's GLBs map the F atlas; an H-material instance needs an H copy or the F material).
- **Bollard:** section 13 names no bollard id ("bollards ... stay section 12's"; slice 4 out of scope), so `Prop_Bollard` was not cut.
- **Fire escape:** 60 tris a floor, under the 150 clutter budget (the brief said about 150 to 300); the balusters are drawn by the grate strip, not modelled. No separate top or bottom module (section 13 has one id): the top floor's stair runs to the parapet; no drop ladder at floor 2.
- **Shop neon:** the glow role carries WinWarm or neon; no separate neon role exists in the contract, so a pink or cyan shop sign is the implementer's colour on the workshop front's glow or a 029 sign.
