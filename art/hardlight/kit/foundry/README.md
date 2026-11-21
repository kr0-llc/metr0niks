# Foundry city kit, set f (ASSET-081)

Blender-scripted wall, trim, roof and clutter pieces for the Foundry Belt halls, and their one trim atlas. Spec: `art/specs/ASSET-081-foundry-kit-pieces.md` (status review, not canon). Plan: `design/plans/2026-11-20-foundry-city-kit.md` sections 2 and 3. Piece ids: `design/city-planning.md` section 13. Look targets: `art/levels/foundry-belt/canon/kit-concept-a-jsr-district-v1.jpg` (kr0 starred), `kit-concept-a-jsr-street-v1.jpg`, `kit-concept-b-overwatch-street-v1.jpg`.

## Rebuild

From the repo root (Blender 5.3 at `/snap/bin/blender`, headless; the atlas needs system Python with numpy and PIL):

```
python3 art/hardlight/kit/foundry/blender/paint_atlas.py                       # atlas, both copies
blender -b -P art/hardlight/kit/foundry/blender/build_kit.py -- --set f        # GLBs, both copies, pieces.json
blender -b -P art/hardlight/kit/foundry/blender/preview.py -- --out /tmp/kitprev   # --only a,b  --no-assembly
python3 art/hardlight/kit/foundry/blender/compose_sheet.py /tmp/kitprev        # preview/kit-f-sheet.png
```

`build_kit.py -- --only <id>` rebuilds one piece (pieces.json is then left alone). The build fails (exit 1) if a piece leaves its box (behind the wall, past its relief, outside w x h), a GLB lacks COLOR_0, TEXCOORD_0 or NORMAL, the GLB's triangle count differs from the built one, or a count is over budget. Everything is deterministic: no random in the meshes, a fixed seed in the atlas.

| File | What |
| --- | --- |
| `blender/kit_common.py` | Grid and budgets, the `Piece` builder (faces, bevelled extrusions, frames, pipes), strip UVs, role vertex colours, custom normals, glTF export, GLB read-back |
| `blender/build_kit.py` | One function per piece id, LOD0 and LOD1 each; export and `pieces.json` |
| `blender/pack_pieces.py` | Round 3: clutter imported from the Quaternius Downtown City MegaKit (CC0), retextured onto our roles and atlas; sources and changes in `art/hardlight/kit/packs/quaternius-downtown/README.md` |
| `blender/trim_layout.json` | The strip table (below) |
| `blender/paint_atlas.py` | Paints the atlas |
| `blender/preview.py`, `blender/compose_sheet.py` | Preview renders (Cycles CPU, unlit role shader, Freestyle ink) and the sheet |
| `render_overview.py` | Overview round (kr0's fix note on ASSET-081): the piece sheet in rows by role (3/4 and front elevation, labelled with id, size and LOD0 triangles) and example buildings from section 13 recipes (hall, shed, smelter, scale house, a street with the conveyor bridge, and a tenement and a workshop block from the housing set ASSET-086 when its worktree is there), day and night. Renders: `blender -b --python art/hardlight/kit/foundry/render_overview.py -- overview --out DIR`, then `-- examples --out DIR`; sheets: `python3 art/hardlight/kit/foundry/render_overview.py --compose DIR` (writes `art/drafts/ASSET-081/r3-*.png`) |
| `foundry-kit-f-trim.jpg` | The atlas (copy at `unity/Assets/Hardlight/Art/Meshes/Tex/foundry-kit-f-trim.jpg`) |
| `pieces.json` | Measured triangles per LOD and the GLB bounds, per piece |
| `preview/kit-f-sheet.png` | Assembled hall (street and high) and every piece, LOD0 left, LOD1 right |
| `art/drafts/ASSET-081/meshes/f/kit-f-<id>-lod<n>.glb` (drafts until kr0 marks them; the Review Desk shows them on the ASSET-081 card) | The meshes (same bytes in `unity/Assets/Hardlight/Art/Meshes/FoundryKit/`) |

## Frame, roles, UVs (the contract)

- Metres. glTF frame: +X along the face, +Y up, +Z out of the wall; origin at the lower-left corner on the wall plane; no vertex at z < 0. Roof pieces: +X along the ridge run, +Z across, +Y up, on y = 0. Bounds are in `pieces.json` (`bounds0`, `bounds1`). glTFast mirrors one axis when it converts glTF (right-handed) to Unity (left-handed), X as far as I know, so in Unity a piece may run along -X from its pivot unless `KitMeshes` flips it back; check one piece against its bounds before wiring them all.
- `COLOR_0` (linear float RGBA): mass (1,0,0), trim (0,1,0), glow (0,0,1), glass and dark recess (0,0,0). One role per face, so each vertex has exactly one.
- `TEXCOORD_0` on horizontal strips of the 2048 atlas, 128 px per metre, U tiles, V inset 4 px inside its strip. No material is exported (`export_materials NONE`); the implementer assigns `HlInkLit`.
- Hard normals everywhere (faces own their vertices) except pipe barrels and collars, which are smooth.
- **Heights:** walls are authored at their nominal height and the implementer scales Y by hgt / `nominal_h`: middle and top bays 4 m, base bays 8 m (section 13's hall base; the contract text says "base 6 m", but section 13 and `KitCatalog.HallBase` say 8, and `nominal_h` in pieces.json is the number to read), piers and the buttress 16 m. Horizontal detail lines sit at these y fractions of the nominal height, if the implementer ever stretches only between two of them:
  - 4 m bays (round 2: no belt, no blank rail, no lintel): window sill 0.21 to 0.26, opening 0.26 to 0.85 (pair 0.26 to 0.8625); furnace sill 0.225 to 0.3125, glow 0.3125 to 0.7875, head 0.7875 to 0.925. The streak strip's head is pinned at the sill (0.2625 on window bays, 0.225 on the band).
  - 8 m base bays: plinth 0 to 0.1375; base mass V pinned 0.1375 to 0.925 (no service rail since round 2); roller door 0 to 0.775, roller box 0.775 to 0.8875; personnel door 0 to 0.2875, hood 0.325 to 0.3725; top belt 0.925 to 1.
  - 16 m piers: plinth 0 to 0.075; belt 0.475 to 0.5125 (the base top at 8 m: keep it there, so stretch only above it); cap 0.95 to 1.
  - Roof: the tooth rises 3.0 m over 7.5 m, the glazed face drops back to z 8; ridge cap to y 3.2.

## Pieces (measured)

| Id | Section 13 id | Size w x h (m) | Relief | tri0 / tri1 | Budget | Notes |
| --- | --- | --- | --- | --- | --- | --- |
| `bay-blank` | `bay-blank` | 4 x 4 | 0.3 (measured 0.2) | 10 / 2 | 80 / 16 | Mass only: plain-step half pilasters on both bay lines (two neighbours make one 0.5 m pilaster), clean panel strip; LOD1 one quad. Also the top band |
| `bay-window` | `bay-window` | 4 x 4 | 0.3 | 50 / 10 | 80 / 16 | 2.5 x 2.35 window, framed with reveals, chunky sill (no lintel); glass role on the glazing strip, segment 0; streak strip under the sill |
| `bay-window-pair` | `bay-window` variant | 4 x 4 | 0.3 | 64 / 14 | 80 / 16 | Two narrow windows on a shared sill, streaks under it; glazing segment 1. **Gap:** not a section 13 id |
| `bay-window-deep` | `bay-window` variant (r3, **pending id**) | 4 x 4 | 0.45 | 54 / 10 | 80 / 16 | Deep reveal for the night street: frame 0.4 proud with 0.24 m reveals, deep sill; glazing segment 2; glass role, so the per-instance Lit swap makes it a thick warm box at mech height |
| `bay-plated` | `bay-plated` | 4 x 4 | 0.3 (measured 0.2) | 20 / 6 | 80 / 16 | r4: whole-bay sheet plating, a course not a sticker: two full-width sheets (mass role, plated strip), the upper lapped 0.06 m over the lower at y 1.9 to 2.0, one trim batten on the lap seam (the bay's only trim), pilasters as every bay; LOD1 the two sheets and the batten flat |
| `bay-furnace-band` | `bay-furnace-band` | 4 x 4 | 0.4 | 30 / 8 | 80 / 16 | Continuous clerestory (no floor belt; streaks hang from its sill): sill and head run edge to edge, glow 1.9 m tall, only thin posts on the bay lines, so a row is one strip |
| `bay-blank-base` | `bay-blank` at the base | 4 x 8 | 0.45 | 24 / 6 | 80 / 16 | Plinth with a chamfer, pilasters, top belt (no service rail). **Gap:** a zone variant of `bay-blank` |
| `bay-loading-door` | `bay-loading-door` | 8 x 8 | 0.45 | 72 / 14 | 80 / 16 | 5.2 x 6.2 roller door (mass role, slat strip), chunky jambs, roller box header, plinth either side, top belt |
| `bay-loading-door-4` | `bay-loading-door` size variant | 4 x 8 | 0.5 | 70 / 14 | 80 / 16 | Personnel door 1.2 x 2.3 under a hood, plinth either side. **Gap:** section 13 has no personnel door id |
| `corner-pier-2`, `-3`, `-4` | `corner-pier` | 2, 3, 4 x 16 | 0.5 | 72 / 24 | 120 / 24 | Chamfered shaft with a centre groove (mass role, panel strip), plinth, belt at the 8 m base top, capped top (trim role): no trim per storey |
| `pier-buttress` | `pier-buttress` | 1 x 16 | 0.5 | 20 / 14 | 80 / 16 | Mass: deep foot, shallower shaft; trim only on the set-off at the base top and the sloped cap |
| `parapet` | `parapet` | 4 x 1 | 0.45 | 20 / 4 | 40 / 12 | Coping and a scupper (the downpipe's head) at x 3.5 |
| `cornice` | `cornice` | 4 x 1 | 0.5 | 32 / 4 | 40 / 12 | Three-step oversized cornice with two brackets |
| `sawtooth-roof-segment` | `sawtooth-roof-segment` | 4 along x 8 across, 3.2 up | roof | 30 / 10 | 40 / 12 | Corrugated slope (trim role since r3, the rust roof strip), glazed steep face (glow role (0,0,1), glow strip, recessed 0.14 m, upstand and head in trim), ridge cap, gutter, gable triangles at both ends |
| `pipe-run` | `pipe-run` (vertical) | 1 x 4 | 0.5 | 94 / - | 150 / - | Downpipe, one floor; pipe centre 0.5 m from the pivot (place the pivot 0.5 m left of the bay line); strap with wall plate, joint collar |
| `pipe-run-h` | `pipe-run` (horizontal) | 4 x 1 | 0.5 | 100 / - | 150 / - | One bay, pipe centre 0.5 m up, two brackets. **Gap:** `-h` suffix is not a size variant |
| `canopy` | `canopy` | 4 x 1.1, 2 out | 2.0 | 36 / - | 150 / - | Sloped steel deck, fascia, two struts; section 13 allows 2 m out over margin cells only |
| `roof-ac-cluster` | `roof-ac-cluster` | 4 x 2 x 1.5 (roof) | roof | 44 / - | 150 / - | Two units on a skid with a duct; fan grilles in the glass role |
| `wall-ac` (Pack) | none (**pending id**) | 1 x 0.75 | 0.35 | 28 / - | 150 / - | Quaternius `Prop_ACUnit`, real size, on two brackets; louvred front (roller strip). Wall clutter on a middle bay |
| `pipe-stack` (Pack) | none (**pending id**) | 1 x 4 | 0.3 | 36 / - | 150 / - | Quaternius `Metal_Column_Small_Bottom`, a 0.28 m riser with a sleeve joint, one floor; centre 0.5 m from the pivot (as `pipe-run`) |
| `canopy-post` (Pack) | none (**pending id**) | 1 x 3 | 2.0 | 35 / - | 150 / - | Quaternius `Metal_Column_Small_Top`, in the canopy's frame (z 1.6 to 1.92); stretch Y to the canopy deck (3.92 m under a canopy at 3.3) |
| `door-metal-side` (Pack) | none (**pending id**) | 4 x 8 | 0.45 | 80 / 16 | 80 / 16 | Shed side door bay: the pack's frame and `Door_2` leaf rebuilt chunky (2 x 3 m frame, sidelights, transom), plinths, pilasters, base top belt |
| `drain` (Pack) | none (**pending id**) | 1 x 1 ground, 0.02 up | ground | 2 / - | 150 / - | Quaternius `Prop_Drain` top face, roller strip as bars |
| `manhole` (Pack) | none (**pending id**) | 1 x 1 ground, 0.02 up | ground | 14 / - | 150 / - | Quaternius `Prop_ManholeCover` rim, 16 sides, plated strip |

Clutter has no LOD1 file (`tri1` 0: not drawn past the LOD0 ring, plan section 2). Reliefs differ from slice 1's `KitCatalog` guesses (bay-blank 0.12 there, 0.3 here; bay-window 0.2 there, 0.3 here; parapet 0.3 there, 0.45 here; sawtooth "relief 0.3" there, a 3.2 m roof piece here); all wall pieces stay inside the 0.5 m cap except `canopy` (2 m, as its section 13 row says).

## Strip table (`blender/trim_layout.json`)

| Strip | Rows (px from top) | Metres | Use |
| --- | --- | --- | --- |
| 0 mass | 0 to 256 | 6.3 | The hall base only, V pinned from the plinth top (y 1.1) to the base top (y 7.4). Flat value a touch darker, rust streaks 0.25 to 0.4 m wide from the base top belt, one ragged grime mass from the plinth, a few cracks; no ink lines or seams |
| 10 panel | 256 to 384 | 1.0 | Middle floors, the top band, pilasters, pier shafts, the buttress, parapet and gable faces, V fitted. Clean flat value, a faint wash over 16 m in U only (about 1.5 %); no lines, grime or streaks, constant in V so nothing repeats per storey |
| 11 streak | 384 to 512 | 4.0 | Mass under a sill (window bays, the furnace band), the strip head pinned at the sill. The panel value with one or two rust streaks per 4 m U segment, 0.25 to 0.4 m wide, 1.5 to 3.5 m long, about 20 % value contrast, inside 0.7 to 3.3 m of each segment |
| 1 glazing | 512 to 768 | 2.0 | Windows, one pattern per 4 m U segment: 3 panes and transom; 4 tall panes; 2 x 2 with a cracked pane; dirty with one boarded pane |
| 2 glow | 768 to 896 | 1.0 | Furnace band and roof north lights: near white, mullions every 0.5 m, a transom, about one pane in seven dimmer |
| 3 roller | 896 to 1152 | 2.0 | Roller door curtain: slats, heavy bottom rail, grime and rust at the foot |
| 4 trim | 1152 to 1280 | 1.0 | Every trim facet: thick ink at both long edges, one sparse rivet row, drips (no 2 m joints since round 2). Facets taller than wide run it along their length |
| 5 plinth | 1280 to 1408 (r3; was 1280 to 1536) | 1.0 | Plinths and pier feet: concrete, heavy grime and street splash, cracks (the r2 drawing at half the rows) |
| 6 plated | 1408 to 1664 (r3; was 1536 to 1792) | 2.0 | r4: whole sheet plating, one sheet per 4 m segment: flat value a touch under the panel (segment 3 older and darker), rivet rows 0.25 m apart along head and foot, one or two wide rust streaks from the head row, short drips, thin ink at the sheet edges; no patches or outline box. Mass role on `bay-plated`, trim on the canopy deck, AC casings and pack pieces |
| 7 roof | 1664 to 1920 (r3; was 1792 to 1920) | 2.0 | **Corrugated rust sheet metal** (r4; r3 read as clay tile in game): every feature runs down the slope. A major rib every 0.5 m (lit crest, shaded flank, dark trough line) and a faint minor rib; 1 m sheets of near-equal value, one darker oxidised sheet per 4 m segment (sometimes two) the full length; one straight lap across the full width at the strip head (light ink, short shadow, rivet row on the crests); a purlin rivet row mid-sheet; rust streaks from the rivets and wide ones (0.2 to 0.35 m) from the lap; rust patches stretched down the slope; narrow rust at the eave; no ink at head or foot. V fitted down the slope, head at the ridge. A code-built deck repeats the strip every 2 m, so its laps fall every 2 m; a sawtooth slope (about 8 m) is one sheet length, ridge to eave |
| 8 pipe | 1920 to 1984 | 0.5 | Pipes: ink edges, a joint collar every 2 m |
| 9 door | 1984 to 2048 | 0.5 | Personnel door leaf per 2 m segment: panels, kick plate, handle |

**Variety for free:** every strip is safe under a U shift of k x 4 m (u += k x 0.25). One instance field in `KitPlan` (0 to 3, from the variation tuple) picks another window pattern, plate and set of streaks, which answers "every bay has the same window" without new meshes.

**WebGL:** `tools/web/webgl-texture-sizes.py` overrides every `*.jpg` in `Art/Meshes/Tex/` with DEFAULT 1024 unless a prefix says otherwise, so `foundry-kit-f-trim.jpg` is already covered at 1024 (the importer `.meta` appears when Unity imports the file; run the script after that).

## Round 2 (2026-11-20): trim marks structure, not storeys

The look reviews (`feedback/synthetic/tech-artist/2026-11-20-foundry-kit-slice-2-look.md`, `feedback/synthetic/2026-11-20-foundry-kit-slice-2-review.md`) found the halls read as 7 to 8 storey office blocks. Rule now in the ASSET-081 spec: *trim marks structure, not storeys: the base top, the cornice, corners, window reveals and door jambs. A middle floor is mass only.*

- Middle bays: no floor belt, no sill rail, no lintel; pilasters are a plain step (no 0.1 m chamfer) on the panel strip, so each bay line draws two shadow lines and no painted ones.
- Base: the service rail is gone; plinth and base top belt stay. Piers and the buttress: mass shafts, trim at the foot, base top and cap.
- Atlas: `mass` is base only; new `panel` and `streak` strips (table above); no vertical seam lines in mass, panel, streak or trim.
- Unchanged ids, file names, pivots, roles and frames. Bounds changed only for `bay-blank` (max z 0.2, the pilasters) and `bay-plated` LOD1 (the plates sit at z 0.005 and 0.01).
- **For the implementer (code side, not in these files):** the code-built stand-ins read the strip named `mass` (`HlMeshRefsBuilder.KitStrips`), which is now the grimy base strip: point their middle-floor panels at `panel`. A top-band `bay-blank` may swap its mass V from `panel` to `streak` (same 128 px height, a constant V offset) so rust hangs from the cornice. A corner pier placed per storey (the fallback in `KitPlan`) squeezes the plinth, belt and cap into every floor; place one pier over the full height or skip the middle-zone copies. The top band's 8 m wide `bay-blank` loses the mid pilaster; place two 4 m ones if the rhythm should run to the cornice.

## Round 3 (2026-11-20): pack clutter, rust roofs, a deep window

kr0's desk answers: roofs are Rust "more of a texture" (streaks, patches, panel variation, never a flat fill); north lights may glow; hall middles may be plated; the four r2 ids accepted; Quaternius clutter accepted.

- **Pack clutter** (`blender/pack_pieces.py`, `art/hardlight/kit/packs/quaternius-downtown/README.md`): `wall-ac`, `pipe-stack`, `canopy-post`, `door-metal-side`, `drain`, `manhole`, all **pending ids**, GLBs in `FoundryKit/Pack/` (draft copies in `art/drafts/ASSET-081/meshes/f/pack/`). Rows in `pieces.json` carry `"dir": "FoundryKit/Pack"` and `"pending_id": true`. Ground pieces (`drain`, `manhole`) use the roof frame (+x along, +z across, +y up) and sit 0.02 m over y = 0.
- **Rust roof strip:** `roof` grows to 256 px (rows 1664 to 1920) with the texture above; `plinth` shrinks to 128 px and `plated` moves to 1408. `panel`, `trim`, `glazing` and `roller` keep their rows, so `HlMeshRefsBuilder.KitStrips` and the code-built stand-ins are unchanged. Every GLB on the moved strips is rebuilt (same triangles and bounds, new UVs): base bays, piers, `bay-plated`, `canopy`, `roof-ac-cluster`, the sawtooth.
- **Sawtooth slope role: mass to trim.** Section 13's hall palette is "Slate mass, Rust trim, Rust roof texture"; the trim role gives the slope the hall's Rust with no code change. The glazed face stays glow (WinWarm at night or dark glass, the implementer's call per kr0's answer). If the implementer would rather give roofs their own colour, swap the slope back to mass in `sawtooth()` (one word) and colour roof mass Rust.
- **Flat roofs:** no flat roof GLB exists; code-built hall and shed roofs should sample the `roof` strip (U along the edge at 128 px/m, V fitted across, 4 m U segments; an instance U shift of k x 4 m picks another sheet layout, or a row of teeth repeats the same 4 m pattern). That needs `KitStrips` to read a fifth name, `roof` (code side).
- **Lit windows:** confirmed in `KitMeshes`: a piece the catalogue marks as a window draws its glass role on the glow material when the instance is Lit (`litGlass = p.Window && it.Lit`), and glow-role faces glow when the piece glows or is Lit. So `bay-window`, `bay-window-pair` and the new `bay-window-deep` light per instance with no new mesh. Pack glass (the side door's sidelights and transom, `wall-ac` has none) stays dark unless the catalogue marks that piece a window.
- **For the implementer:** `bay-window-deep` sits in the top-level `FoundryKit/` folder, so the "every GLB is in HlMeshRefs" test needs Hardlight > Build > Rebuild Mesh Refs (the builder also picks up `Pack/`). Unity made `.meta` files for the new GLBs and the `Pack` folder; they are not in the art commit.

## Round 4 (2026-11-20): rust sheet roofs, plating as courses, amber glow

From the tech-artist's look review of slice 2b (`feedback/synthetic/tech-artist/2026-11-20-foundry-kit-slice-2b-look.md`, changes 1, 2 and 6) and the captures in `art/hardlight/playtest/2026-11-20-foundry-kit/s2b/`, against `kit-concept-a-jsr-street-v1.jpg` and `kit-concept-a-jsr-district-v1.jpg`. kr0 chose rust roofs ("rust is more of a texture no?"), so the roofs stay rust; the wall colour roles are unchanged (whether hall walls go warm is a question for kr0, change 2).

- **Roof strip, why it read as tile:** r3 gave each 1 m sheet its own value and a lap at its own height, and the code-built deck repeats the strip every 2 m, so from 90 m the roof was a brick bond of small rust rectangles. r4 keeps every shape long down the slope: 0.5 m ribs with a dark trough line (about 4 px a rib at 90 m, so the ribs read as stripes, not noise), oxidised sheets as full-length dark columns, one straight full-width lap per strip with a rivet row, streaks and patches stretched down the slope. Same rows (1664 to 1920), so no UV moved and no GLB changed for it.
- **`bay-plated` as courses:** two whole-bay sheets in the mass role with a lap seam and a trim batten (rivet row) on it, 20 / 6 tris (was 40 / 6). Same id, file name, budget, pivot and bounds (LOD1 max z 0.005, was 0.01). The plated strip is repainted to match (sheet, rivet rows, wide streaks, no patches); the canopy deck, AC casings and pack pieces that sample it get the same cleaner sheet.
- **For the implementer:** lay `bay-plated` in runs of 3 or more neighbours on one floor, never a lone bay (tech-artist change 6, `KitPlan.MidRoll`); colour its mass role as the wall mass, optionally one tone darker (`KitMeshes` plate colour role). Kit glow to the amber below.
- **Amber glow (proposed, working):** kit glow `#ffa940`, a furnace amber for the glow role (furnace band, north lights, lit windows) in place of WinWarm cream `#ffcf8a` on the kit. It sits between the tech-artist's `#ff9a2e` and `#ffb347`: deep enough to be the warmest thing in the frame as in concept A, a step lighter and yellower than Sodium `#ff9a2e` (the bible's street-lamp light), so lamp pools and furnace glass stay two lights (section 13: "orange furnace windows are WinWarm, not Sodium"). Not a unit colour; no faction meaning. The preview sheet uses it. kr0 has not seen it.
- `paint_atlas.py`: the plated strip has its own rng (7082), so the `pipe` strip's random rust specks moved (the stream after plated changed); nothing else moved.

## Gaps against section 13

- **Not built in this run (section 13 F-set or all-set pieces):** `bay-shutter`, `bay-workshop-front` (H set), `roof-flue-stack` (S, waits on slice 4), `cable-bundle`, `roof-antenna`, `flat-roof-plant`, `roof-tank`, the landmarks (slice 3), `fence`, `yard-gate`, `yard-wall`, the St pieces.
- **Ids that need a yes before `KitCatalog` takes them:** `bay-window-pair` (a second window bay), `bay-blank-base` (the base-zone blank), `bay-loading-door-4` (the personnel door bay), `pipe-run-h` (horizontal run). Section 13 has `pipe-run` for both directions and no personnel door; the plan's naming rule allows size variants (`-4`) but not style variants.
- **Downpipe ends:** the parapet carries a scupper as the hopper head; no shoe at the foot (the joint collar stands in).
- **Gable ends:** each tooth closes both ends; inside a run they meet back to back (hidden, 2 triangles a tooth). The tooth's smooth slope sits over FoundryGen's 1 m voxel steps, so a stair corner may poke through near the ridge; the implementer can lift the segment a few cm or suppress those voxels.
- **Sawtooth orientation:** the glazed face looks +Z. In the concept the north lights face away from the main street; the implementer picks the facing per hall.
- **Pipe ends** are open: a lone run shows a short magenta back face in the preview; runs stack end to end.

## Self-check (r1, against ASSET-079 and `art/bible.md`)

Pass:
- **Sawtooth silhouette:** angled teeth with a lit steep face; from the high view three rows read like the starred A-district concept. LOD1 keeps the profile (10 triangles).
- **Furnace band:** one continuous glowing clerestory with fine mullions, framed by a deep sill and head, as in the B-street concept; no longer scattered windows.
- **Base band:** plinth with grime, a roller door with a roller box, a personnel door with a hood, buttress and pier plinths; the base reads as its own band.
- **Trims:** belts at every floor line, a stepped cornice with brackets, corner piers with a groove and an 8 m belt: Overwatch-chunky at street distance.
- **Grime:** rust streaks, plated patches, grime rising from the plinths are in the atlas as value; downpipe and horizontal runs exist.
- **Palette roles:** no red, pink or cyan anywhere in the kit; WinWarm only on the furnace band and roof glazing (glow role); glass is its own dark role. No text.

Still reads as a box:
- **`bay-blank` and `bay-blank-base`** are a flat panel between pilasters; a long run of them is still a flat wall with stripes. The atlas streaks are subtle at 128 px/m; at 60 m they will mostly vanish.
- **Every LOD1** is a flat panel by design; the 64 m swap will drop sills, cornice and piers to paint. The far facade kind (tech-artist) has to carry the rhythm.
- **Rust was busy (r1):** fixed in round 2 (above).
- **Glass** windows are dark slate with light mullions; lit windows depend on the implementer's per-instance Lit swap.
- The preview is Cycles with Freestyle, not `HlInkLit` with the screen-space ink pass: line weight in game will differ. The verdict needs in-game captures at 20, 60 and 140 m.

## Landmarks (ASSET-085, slice 3, r1)

Six replace-mode landmarks (plan section 1: the landmark's voxels are left out while the mesh is mounted and come back when a chunk under it breaks), scripted on the same roles and atlas strips (no new strip). Spec, footprints, voxel fit and Scenario candidates: `art/specs/ASSET-085-foundry-landmarks.md` (status review, not canon).

```
blender -b -P art/hardlight/kit/foundry/blender/build_landmarks.py                                 # GLBs, both copies, landmark rows in pieces.json
blender -b -P art/hardlight/kit/foundry/blender/preview_landmarks.py -- --out /tmp/lmprev
python3 art/hardlight/kit/foundry/blender/preview_landmarks.py --compose /tmp/lmprev           # preview/landmarks-sheet.png
```

- **Files:** `unity/Assets/Hardlight/Art/Meshes/FoundryKit/Landmarks/kit-f-<id>-lod<0|1|2>.glb`, same bytes in `art/drafts/ASSET-085/meshes/`. The build fails if a mesh leaves its footprint box, lacks COLOR_0, TEXCOORD_0 or NORMAL, or passes 8000 / 3000 / 800.
- **Frame:** +X = world +x, +Z = world +z, +Y up; pivot at the footprint's lower-left on the ground it stands on (spire-top on the spire roof, y 48; conveyor-bridge on its underside). `pieces.json` rows have `kind: landmark`, `w` (x), `depth` (z), `h`, `tri0`..`tri2`, `bounds0`..`bounds2`, `world`, `pivot`, `scale`, `recipe`. `build_kit.py` now keeps these rows when it rewrites the file, and `compose_sheet.py` leaves them off the wall sheet.
- **LODs:** authored (fewer sides, rows and details), not decimated; LOD2 keeps the silhouette and the role blocks.

| Id | Footprint x by z, height | tri0 / tri1 / tri2 | Roles (recipe) |
| --- | --- | --- | --- |
| `smelter-stack` | 8 x 8, 60 | 1776 / 576 / 184 | mass Rust (plated sheet courses, plinth), trim Ochre (bands at 12, 24, 36, 48; cap), glass the throat |
| `cooling-tower` | 34 x 34, 50 (scale XZ by 2r / 34, Y by h / 50) | 2742 / 1318 / 178 | mass Stone (shell, inside), trim Slate (two rings, lip, ring beam, legs), glass the core and the gap at the foot |
| `ladle-gantry` | 60 x 12, 33.6 | 2200 / 1016 / 520 | mass Rust (legs, girders, portal), trim Ochre (deck top, rails, rims, trolley), glow the slag in the four vats and the ladle |
| `state-booth` | 4 x 4, 4 | 232 / 208 / 66 | mass Slate, trim GovRed (sill band, barrier housing only), glass gunmetal (roof slab, glazing), glow the beacon (GovRed) |
| `spire-top` (pending id) | 10 x 10, 48 (world 48 to 96) | 712 / 464 / 146 | mass Slate, trim GovRed (light ring band only), glass gunmetal (ledges, drum details, dish back, masts), glow the ring lamps and the antenna tip (GovRed) |
| `conveyor-bridge` | 4 x 4, 4 (a module; tile along X) | 90 / 28 / 12 | mass Rust (cladding, underside), trim Ochre (truss, walk top on the roof strip), glass the window band and the end caps |

**For the implementer (code side):** the State pieces need trim and glow coloured GovRed (`#e0283c`, HlPalette.GovRed) and glass as gunmetal (Vault `#3e4258`) rather than the hall mapping; the gantry and stack glow is the kit amber. Shadow casters: at most 8 landmarks (plan section 2); the four towers, the stack, the gantry and the spire top are 7. The tower draws vary per seed (r 16-17, h 40-55): scale each instance from the same draws FoundryGen makes. The conveyor bridge waits on slice 4's voxels.
