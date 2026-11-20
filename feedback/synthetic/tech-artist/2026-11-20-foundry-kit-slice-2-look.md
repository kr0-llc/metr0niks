# Foundry kit slice 2: look review (tech-artist, review mode)

2026-11-20. Read-only on code. Branch `claude/project-thread-udktbq`. Plan: `design/plans/2026-11-20-foundry-city-kit.md` sections 2 and 3. Spec: `art/specs/ASSET-081-foundry-kit-pieces.md` (review, not canon).

**Look target (canon, ASSET-079).** kr0: "I like them all. Mix as you see fit." Structure from B (`art/levels/foundry-belt/canon/kit-concept-b-overwatch-street-v1.jpg`): base, body and cap, chunky trims at the base top and the cornice, one long lit clerestory strip over the roller doors. Surface from A (`kit-concept-a-jsr-street-v1.jpg`, `kit-concept-a-jsr-district-v1.jpg`, kr0 starred the district): big flat colour masses, a thick ink silhouette, few inner lines, rust streaks drawn as shapes, sawtooth north lights glowing orange in rows. Mood from C: dystopia.

**Captures judged** (same camera, kit off and on): `art/hardlight/playtest/2026-11-20-foundry-kit/slice2/kit-{off,on}-{street,mid,high,street-night}.png`. Preview: `art/hardlight/kit/foundry/preview/kit-f-sheet.png`. Atlas: `unity/Assets/Hardlight/Art/Meshes/Tex/foundry-kit-f-trim.jpg`.

**What these captures cannot show.** There is no view at 140 m or past the 160 m LOD1 ring, no capture of a chunk crossing 64 m, and no moving footage, so I cannot judge the LOD swap, the far voxel match or shimmer from them. The findings on those are taken from the code and are marked *predicted*. GPU cost was not measured, and these figures are estimates. The Sim hash (`git diff -- unity/Assets/Hardlight/Sim unity/Assets/Metr0niks/Sim | sha1sum`) is `da39a3ee5e6b4b0d3255bfef95601890afd80709` (no diff). This review edits no code.

## Layer table

| Layer | Canon (A/B) | Game, kit on | Verdict |
| --- | --- | --- | --- |
| Line: silhouette vs seam | Thick outer line on each mass; inner lines are few and thinner | Silhouette and seams get the same 1 px screen-space line. Each 4 m bay draws about 6 to 8 lines from belt, pilaster and rail bevels, plus the lines painted in the atlas (mid capture) | **Gap**: no hierarchy; reads as a grid |
| Line: near 6 m | Clean, chunky | Good: corner pier, cornice, roller doors and plinth read well (`kit-on-street.png`) | Pass |
| Line: mid 22 m | Masses with a few bands | Pinstripe: two rust lines per storey plus double lines on each bay line (`kit-on-mid.png`) | **Gap** |
| Line: far 90 m | Roofs read as tooth rows with glowing strips | Facades become rust and blue stripes; the line fades to fog from 40 m (`HlInkOutline.shader:304`) | **Gap** |
| Tone | Two bands per surface | Unchanged `HlInkLit` v2 two-tone; the base shade at 0.72 reads well | Pass |
| Texture (atlas) | Rust streaks as wide shapes; grime rises from the street | Streaks are 5 to 10 cm wide and are gone by about 20 m. The grime wave repeats on every storey because middle bays map V from 0 per piece | **Gap** |
| Colour: trim share | Rust or ochre on base top, cornice, corners and reveals (about 10 % of a face) | Rust belt on every storey, a rust sill rail, rust bevels: about 25 to 30 % of a face | **Gap** (main cause of "busy") |
| Colour: neon | Pink and cyan are the only saturated light | Kit off at night shows cyan and pink neon high on the far blocks. Kit on loses it (`kit-on-street-night.png`, top centre) | **Gap**, canon pillar |
| Glow: windows | Long lit clerestory strip; many warm windows at night | Day: about 4 % of bays lit, and lit all day. Night: fewer lit windows than kit off, because the skin covers the voxel facade's night window schedule | **Gap** |
| Glow: furnace band | Low strip over the roller doors, seen from the street | On the top middle floor of the long faces only, so the street camera never sees it (`KitPlan.cs:433`) | **Gap** |
| Sawtooth from above | Rows of teeth with glowing orange glazing | Rows read (better than kit off), but the glazing draws dark: the `sawtooth-roof-segment` catalogue row has `Glow = false` (`KitCatalog.cs:91`), so the GLB's glow role takes `dark` (`KitMeshes.cs:268`) | **Gap**, cheap fix |
| Sawtooth from street | Jagged skyline | Not shown in these captures (halls too tall, no yard view) | Unjudged |
| LOD0 to LOD1 at 64 m | n/a (no pop) | *Predicted* pop: LOD0 bevels draw normal-edge lines and LOD1 is flat. The LOD1 blank bay is one code-built mass quad with no belt (`KitMeshes.cs:216`), but LOD1 window bays keep a trim belt rect, so belts turn into dashes at 64 m. Hard swap, no fade | **Gap**, needs capture |
| Kit to voxel at 160 m | n/a | *Predicted* pop: no Foundry kind exists in `HlFacade.hlsl` (kinds 1 to 5 only). The far voxel face shows window cells and no rust bands, so stripes and the lit count change at the ring | **Gap**, needs capture |
| Shimmer | Stable | *Predicted* crawl: chamfers of 0.1 m on belts and pilasters fall under a pixel beyond about 40 m at 1080p and feed the normal-edge pass. The atlas's 1 to 2 px hairline seams also shimmer | Unverified, needs a moving capture |
| Paper, motion | Unchanged | Unchanged | Pass |

**What already works and should stay:** the corner piers, the stepped rust cornice with brackets, the darker 8 m base, the roller and personnel doors, the chunky window frames at street level, and the sawtooth rows as a silhouette from 90 m. Overall the kit is a clear step towards B's structure. The surface is where it falls short of A.

## Ranked findings (look bought per cost)

### 1. Too much rust trim: the per-storey belt, the sill rail and the trim-coloured bevels make the grid
- **Canon:** B and A show trim only at the base top, the cornice, the corners, window reveals and door jambs. The body between them is one flat mass.
- **Game:** `kit-on-mid.png`. Each 4 m storey gets a rust belt (`build_kit.py:27-31` `belt()` with role `trim`, on every middle bay) and a rust sill rail on `bay-blank` (`build_kit.py:56-57`). Pilaster bevels are trim-coloured too (`pilasters()` edge role `trim`). The code-built panels put `trim` on all four bevels (`KitMeshes.cs:432-456`).
- **Cause:** the trim role is used for floor rhythm, which belongs to the mass.
- **Smallest change:** (a) **implementer**, `KitMeshes.Emit` (`KitMeshes.cs:268`): for `it.Zone == KitZone.Middle` on halls, the shed and the smelter, map role `RTrim` to the mass colour one tone darker (`KitColour(mass, x, 0)`). Keep trim on Base, Top, Cap, corner piers, window reveals and the furnace band. This is one line, put behind a look flag (for example `look kitbelts`) so kr0 can A/B it. (b) **art-director**, `build_kit.py`: delete the sill rail from `bay-blank` LOD0, and give middle bays no belt at all (or a 0.05 m flush groove with no chamfer). Then the floor line is at most one faint line, not two rust lines and four bevel lines.
- **Cost:** 0 GPU. It removes about 12 triangles per middle bay and a third of the normal-edge pixels.
- **Risk:** the facade may read too blank. The windows, pilaster shadow lines and the furnace band carry the rhythm instead. Re-capture at mid 22 m.

### 2. Line hierarchy: thick silhouettes and thin, early-fading seams (the JSR read)
- **Canon:** A puts a 3 to 4 px outer line on each building and 1 px inner lines, with only a few inner lines.
- **Game:** depth edges and normal edges get the same width. World lines fade to fog from 40 to 250 m (`HlInkOutline.shader:302-305`). The thresholds `depthThreshold 0.2, normalThreshold 0.5` (`HlLook.cs:248`) catch every 45 degree chamfer.
- **Smallest change (tech-artist, `HlInkOutline.shader`, no new keyword):** for world pixels, draw a depth edge (a relative depth jump over a threshold) at 2 px by adding a ring of 4 taps at a 2 px offset. Fade normal-only edges earlier, with `smoothstep(30, 70, cd)`, and keep depth edges to 140 m. Add a global float `_HlWorldLineWeight` (0 = today) as the A/B toggle via `look`.
- **Cost (estimate, unmeasured):** 4 extra depth taps full screen, about 0.1 to 0.2 ms at 1080p on the 3090, and 0 passes or variants.
- **Risk:** thicker lines on the near column edges and on actors behind walls. Gate it off for Actor/Enemy layer pixels (`actorNear` already exists). The co-op read stays the same because the line is view only.

### 3. Sawtooth north lights draw dark: one catalogue flag
- **Canon:** in A district (starred), every tooth's steep face is a lit orange strip, and that is the district's signature from above.
- **Game:** `kit-on-high.png`. The teeth read as rows, but the glazing is dark. `KitCatalog.cs:91` registers `sawtooth-roof-segment` with no glow, so `Emit` gives the GLB's glow-role faces the `dark` colour on the plain material (`KitMeshes.cs:240, 268, 274`).
- **Smallest change:** **implementer**, pass `glow: true` for `sawtooth-roof-segment` in `KitCatalog.cs`, or set `glowOn` for roof slope variants in `Emit`. The Blender piece already authors the glazing as glow (`build_kit.py:276-300`).
- **Cost:** 0 new materials, because the glow submesh exists. It adds a few hundred glow triangles per hall.
- **Risk:** it is lit all day, like the furnace band. Finding 4 makes it follow the night schedule.

### 4. Windows: too few lit, static, and the kit hides the voxel night schedule
- **Canon:** B and A show one long glowing strip per hall over the roller doors, warm windows, and more lights as night falls.
- **Game:** a window bay is placed one in three or four (`KitPlan.cs:104-107`) and lit at `LitPct = 16`, so about 4 % of middle bays glow. The glow material is a constant `WinWarm * 1.5` (`DistrictView.Kit.cs:157-160`) and does not read `_HlNeon.x`, so day and night look the same. The skin sits over the voxel face, so the facade's `HlWindow` schedule (many more lit cells at night) is hidden. Compare `kit-off-street-night.png` with `kit-on-street-night.png`: the kit-on night is darker and less alive.
- **Smallest changes:**
  - (a) **implementer**, `KitPlan.cs:433`: put the furnace band on the **first** middle floor (`m == 0`, straight over the 8 m base) instead of `m == mid - 1`. That matches B's clerestory over the doors, which the street camera at 6 m sees.
  - (b) **implementer**, `KitMeshes.Emit`: send **every** window pane to the glow submesh, with the lit roll passed in the vertex colour alpha (or a second roll as a 0..1 value), instead of choosing lit panes at merge time.
  - (c) **tech-artist**, `HlInkLit.shader`: when a material float `_KitWin` is above 0.5 (set on the kit glow material only), a pane is lit when its roll is below `lerp(0.16, 0.45, _HlNeon.x)`, using the same schedule as `HlWindow`. An unlit pane falls back to the dark glass colour. The furnace band and sawtooth glazing keep roll 0, so they are always lit and brighter at night: emission times `lerp(1.0, 1.8, _HlNeon.x)`.
- **Cost:** about 10 ALU on glow-submesh pixels only, no keyword and no variant. The glow triangle count grows by the window pane count (about 2 triangles per window bay).
- **Risk:** this must stay hash-only with no clock, so both co-op machines show the same lit set (it is view only either way).

### 5. Neon lost under the kit at night (canon pillar: neon is the only saturated light)
- **Canon:** pink and cyan crew neon read at night.
- **Game:** `kit-off-street-night.png` shows cyan (around x 400, y 30) and pink (around x 730, y 95) neon high on the far blocks. In `kit-on-street-night.png` they are gone, and the pale pink and cyan window cells of the day voxel facade are gone too (`kit-off-street.png` vs `kit-on-street.png`).
- **Cause (likely, not confirmed):** the skin, 0.3 to 0.5 m of relief, covers neon-coloured voxel cells or sign quads mounted flush with the voxel face.
- **Smallest change:** **implementer**. Confirm in the Editor which object the neon is. Then either have `KitPlan` skip the bays whose cells carry a neon or sign anchor, or push those sign renderers out by `KitLift` plus the piece relief, the way cracks already lift (`DistrictView.Kit.cs:183`).
- **Cost:** 0 GPU.
- **Risk:** gaps in the skin around signs. That is acceptable, since they read as a sign recess.

### 6. Far match and the LOD swaps (predicted; needs captures at 70 m and 170 m)
- **Game (code):** the kit drops to the voxel face past 160 m with no Foundry kind in `HlFacade.hlsl`, so the far facade has generic window cells and no base, band or cornice. At 64 m the LOD0 to LOD1 swap is a hard switch (`DistrictView.Kit.cs:296-304`). The LOD1 blank bay is a code-built quad with no belt (`KitMeshes.cs:216`), while LOD1 window bays (GLB) keep the belt rect, so belts dash out at 64 m.
- **Smallest changes:**
  - (a) **Tech-artist:** add a Foundry hall kind (6) to `HlFacade.hlsl` with a 4 m bay rhythm, the 8 m base 0.72 darker, a rust base-top band and cornice band, and a warm strip on the first middle floor (matching 4a). It should have no per-storey cells. DistrictView then sets `_FacadeKind` for Foundry hall walls.
  - (b) **Implementer:** give the LOD1 code-built blank bay the same trim policy as LOD0 after finding 1 (with belts gone from middle bays, both LODs match).
  - (c) Only if a pop is still visible after (a) and (b): a 0.25 s screen-door dither cross-fade, using a per-renderer `_KitFade` set through a MaterialPropertyBlock on at most 2 renderers at a time.
- **Cost:** (a) is about 15 ALU on far wall pixels only. (c) breaks SRP batching for the renderers that are fading, at most 2 at a time.
- **Risk:** finding 1 must land first, or the far kind has to copy a stripe pattern that is about to go.

### 7. Atlas: grime repeats per storey, streaks too thin, hairlines double the geometry
- **Canon:** A and B show rust streaks under sills as wide drawn shapes and one grime gradient rising from the street per building.
- **Game:** the panel strip's grime wave (atlas rows 380 to 470 and 1290 to 1450) shows on every storey, because middle bays map V from 0 per piece (`build_kit.py:55`, `v=('phys', 0.0)`). In `kit-on-street.png` a pale wave crosses each storey on the right wall. Streaks are 5 to 10 cm and dissolve by about 20 m. Vertical hairline seams every 3.8 m (atlas x 240, 725, 1208, 1690) sit on the pilaster bevel lines, which gives the tram-line doubling in `kit-on-mid.png`.
- **Smallest changes:**
  - **Art-director**, `paint_atlas.py` and `trim_layout.json`: add a clean panel band with no grime for Middle and Top pieces, and keep the grime wave for Base pieces only. Paint streaks as 0.25 to 0.4 m tapering shapes at about 20 % value contrast, one or two per bay, under sills and the cornice. Remove the vertical hairline seams wherever a pilaster or pier already draws the edge.
  - **Implementer**, `Emit`: pick the strip by zone.
- **Cost:** 0, with the same 2048 atlas.
- **Risk:** none for performance. The streaks must survive the 1024 WebGL mip.

### 8. Colour masses: all slate and rust
- **Canon:** A district mixes warm rust, brick and ochre masses, with tenements in several colours and halls in one warm mass each.
- **Game:** every hall is slate mass with rust trim (`KitPlan.cs:104`). Combined with the blue night wash, the whole street is one blue.
- **Smallest change:** **implementer**, recipes. Give the hall a per-building mass picked from {Slate, Rust, Brick or Ochre if the district palette has them} by the building tone, and keep trim the darker partner. Ask the art-director to confirm the pairs against the palette.
- **Cost:** 0, because colour is vertex colour.
- **Risk:** red must stay government only. Use rust or brick that is clearly not `#e0283c`.

### 9. Shimmer and line crawl (unverified)
- **Game:** these are stills. The 0.1 m chamfers (`BELT`, `pilasters c = 0.1`) are under a pixel beyond about 40 m and will break up in the normal-edge pass when the camera moves.
- **Change:** findings 1 and 2 remove most of the thin chamfers and fade normal edges by 70 m. After that, record a 10 s orbit at 22 m and 60 m, kit on, on kr0's PC.
- **Cost:** none.

### 10. Cost not measured yet
- Plan section 2 asks for the kit's frame share, draw calls (lit, depth-normals and ink mask), triangles in frame, and the depth-normals cost. None of these is in the slice 2 captures.
- The verifier should measure kit on minus kit off at the 5 run points with the frame debugger on kr0's PC.
- Section 3 asks for line weight at 20, 60 and 140 m. Only 22 m exists, and the 60 and 140 m captures are still owed.

## Who does what

| # | Change | File | Owner |
| --- | --- | --- | --- |
| 1a | Middle bays: trim role to mass, darker tone (look flag) | `Runtime/Dressing/Kit/KitMeshes.cs` (`Emit`) | implementer |
| 1b | Drop sill rail; no belt on middle bays | `art/hardlight/kit/foundry/blender/build_kit.py` | art-director |
| 2 | Silhouette 2 px, normal edges fade 30 to 70 m, global toggle | `Shaders/HlInkOutline.shader`, `Feel/HlLook.cs` | tech-artist |
| 3 | Sawtooth glazing glows | `Runtime/Dressing/Kit/KitCatalog.cs:91` | implementer |
| 4a | Furnace band on the first middle floor | `Runtime/Dressing/Kit/KitPlan.cs:433` | implementer |
| 4b | All panes on glow submesh, roll in vertex alpha | `KitMeshes.cs` | implementer |
| 4c | Night window schedule on kit glow (`_KitWin`) | `Shaders/HlInkLit.shader`, `DistrictView.Kit.cs` material setup | tech-artist |
| 5 | Keep neon and signs visible over the skin | `KitPlan.cs` or dressing sign offset | implementer (confirm cause in the Editor first) |
| 6a | Foundry hall facade kind 6 | `Shaders/HlFacade.hlsl`, `DistrictView.cs` kind pick | tech-artist |
| 6b | LOD1 blank bay matches LOD0 trim policy | `KitMeshes.cs` | implementer |
| 6c | Dither cross-fade, only if still popping | `HlInkLit.shader`, `DistrictView.Kit.cs` | tech-artist |
| 7 | Clean and grime panel strips, wide streaks, no doubled hairlines | `blender/paint_atlas.py`, `trim_layout.json`; strip pick in `KitMeshes.cs` | art-director, implementer |
| 8 | Per-building hall mass colour | `KitPlan.cs` recipes | implementer, art-director confirms pairs |
| 9, 10 | Orbit capture, GPU and draw-call numbers, 60 and 140 m captures | captures, profiler | verifier on kr0's PC |

Suggested order: 1, 3 and 4a first (cheap, biggest change in the read), then 2, then 4b and 4c, then 6 once the trim policy is settled, then 7 and 8.

## Wording proposal for the art-director (not a style change)

For ASSET-081's spec: "Trim marks structure, not storeys: the base top, the cornice, corners, reveals and door jambs. A middle floor is mass only."
