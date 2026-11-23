# Foundry industrial floor: look plan (tech-artist, 2026-11-22)

**Ask.** kr0 (2026-11-22): "The floor still doesn't look good and district appropriate." Refs: `art/hardlight/kit/foundry/refs-industrial/ref-5-floor-trenches.jpg` (poured slabs with sawn joints, service trenches with pipe bundles, hatches, stencilled bay numbers, ramps, bollard and pump fittings), the r2 ink paintings `art/drafts/ASSET-088..093/r2-ink/` (drafts, not canon: wet dark concrete, rails set in the floor, sodium pools, hazard stripes on barriers, chequer and slab joints under the assembly bay), `art/bible.md` (8 m mechs; doors, lamps and cars are the scale cues).

**Status.** Plan only: nothing built, no Unity run, no capture of mine. Every claim about the current look below is read from code and from the existing captures `art/hardlight/playtest/2026-11-21-op2-hands-on/01-weigh-gate-two-rings.png` and `art/hardlight/playtest/2026-11-21-foundry-walkthrough/bridge-canyon.jpg`. The playtester's before captures (section 7) confirm or correct it. View only: no `Sim/`, no `Gen/` voxel change, goldens unchanged.

## 1. How the Foundry ground is drawn today

| Layer | Where | What it does on the Foundry |
| --- | --- | --- |
| Voxel top faces | `Gen/FoundryGen.cs:311` fills the whole floor (y 0 to 1) with `Ink.Street`; `Paint` lays `Rail` lines, `Lane` outlines and the `Pave` depot on the same layer | The floor is one ink byte. Top face at world y 1.0 |
| Ground material | `DistrictView.BuildMaterials`: one `HlInkLit` material per (band, ink byte), greedy column meshes with a submesh per byte, no UVs | Street colour from `BoardPalette`: `Base` `#4f6482` (cool blue slate, the Undercity's road) or, in the default FLAT look (`LookProfile.DefaultShader = Flat`), `FlatBase` `#4a4656` (violet charcoal). No Foundry entry: the same road as every district |
| Shader, top faces | `Shaders/HlInkLit.shader` | FLAT skips wash, dry brush, grime and hatch (lines 175, 261, 381, 439), so the floor is one flat block, stepped only by light. The "ground ink" branch (7 m slab seams, voronoi cracks, manholes, line 352) is gated on `ws.y < 0.7`; the voxel street top sits at y 1.0, so as far as I can read it never fires on this floor (to confirm in the before captures: no 7 m seams are visible in either capture) |
| Ground decals | `Runtime/Dressing/HlDressing.Ground.cs` `PlaceGround`: one merged quad mesh on `litMat` (vertex colour), group 0 for the ground | Per 1 m cell hash: grime blots (2.8 %), patches and puddles (pool and wall rules), crack zigzags (1.1 %, 0.11 m black strokes), a "worn lane dash" (2 %, 0.35 x 2.4 m, **fixed yaw 90**, jittered anywhere inside every Foundry street and the Convoy lane band), kerb ink, litter, rubble |
| Fog | `HlStreetFog` (HlLookFog pass) | Warm low, cool high; sinks the street end. Unchanged by this plan |
| Kit | `KitPlan` / `DistrictView.Kit` | Walls, roofs, clutter, landmarks. Nothing on the floor |
| Decal system | none besides the merged quads above | |

`Tex/street-*.jpg` are prop bakes (kiosk, barricade, cars), not ground.

## 2. Diagnosis: why it reads generic and wrong at the gameplay camera

Gameplay camera: `ChaseCamera` play distance 19 m, height 7.5 m, 12 degree rest pitch, FOV 60. The floor fills the lower half of the frame, so it is the biggest single surface the player sees.

1. **No structure.** Real industrial floors read through their joint grid (ref-5: 6 to 8 m poured slabs, sawn joints, trench runs along the machine lines). Ours has no joint at any scale: the only lines are random crack zigzags, so the eye gets noise, not scale. With no repeating module, nothing on the floor says "8 m mech, 8 m slab".
2. **Wrong marks for the district.** The lane dashes are a road's marks, scattered over 24 to 32 m wide streets with a fixed yaw: on a north-south street they lie across the street (`bridge-canyon.jpg`, foreground). A foundry floor has walk lines, bay boxes, hazard chevrons at doors, bay numbers, trench covers and drains, never road dashes except on the Convoy lane.
3. **Wrong palette.** Cool blue slate or violet charcoal, the same road as the Undercity and the Glass Quarter. The district's own roles (`design/city-planning.md` palettes: Foundry = Rust, Ochre, Sodium yards, WinWarm furnaces) never reach the floor, and the kit's warm walls (`look kitwalls warm`) stand on a cold floor, so the buildings look pasted on.
4. **Flat value.** FLAT gives the floor one colour per light step. Stains, wet patches, oil under pipe runs, scorch by the furnace, wear in the walk lanes: none exist, so the floor has no value range and no story of use.
5. **Decal scale is wrong.** 2 to 3 m blots and 0.1 m crack strokes are too small to read from 19 m and too many to be quiet: at 1080p a crack stroke is about 2 px and boils as the camera moves (the "scribble" of the 2026-11-18 playtest).
6. **Outlines.** The ground draws no outline today (decals sit 1 to 3 cm up, under the ink pass's depth threshold), which is right and stays so; the problem is that nothing on the floor is inked at all, while every wall is.

## 3. Options

All three keep the voxels the only truth (TDD-D52): no recess, no collider, nothing a mech could mistake for a step or a hole it can fall into.

**(a) A Foundry ground atlas on the existing street material, world-space on the 8 m grid.** `HlInkLit` gains a ground branch for upward faces at the floor (y within 0.2 m of 1.0), switched by a material float (no keyword, no variant), active only on the street materials while a Foundry level is loaded. Each 8 m world cell (lattice anchored at the grid origin, the same lattice the kit's counting test uses) samples one tile of a channel-packed atlas. A **ground tile map** (a runtime `Texture2D`, one texel per 8 m cell: 75 x 60 for the 600 x 480 m grid, point filtered, about 18 KB, rebuilt at level load) says which tile, which rotation, and which overlay each cell draws. It is written by a pure, engine-free `GroundPlan.Build(level, grid, seed)` on its own hash stream (like `KitPlan`), so the layout follows the district: trenches along hall fronts, bay boxes and numbers at hall doors, chequer plate under gantries, scorch by the furnace, rail sleepers in the rail band. Cost: **0 draw calls, 0 materials**, 1 atlas + 1 map texture bound to the existing street materials, 2 texture samples per floor pixel (3 in overlay cells). GPU about 0.1 to 0.2 ms at 1080p desktop, 0.3 to 0.5 ms on an integrated-GPU browser (estimate, **unmeasured**). Risk: SRP Batcher compatibility (the new properties must sit in `UnityPerMaterial` in every pass), atlas mip seams (handled in section 4), and the ws.y gate on decks.

**(b) A decal atlas on merged quads.** Bay numbers, hazard stripes, oil and rust, manholes as textured quads merged into the ground decal mesh, on a new alpha-tested decal material sharing the same atlas. Cost: 1 new material, +2 web draw calls (lit and depth-normals for the static group; more for any breakable chunk group), and a `clip` in a world shader is a cost risk on tile-based GPUs. Free placement (off the 8 m grid, any rotation), which (a) cannot do. Most of what (b) would draw fits the 8 m cells of (a) as overlays.

**(c) Modelled pieces from the Blender kit.** Crane and gantry plinths (ref-8 stepped plinth), bollards, pump fittings, trench end housings (ref-5 small pieces), rail buffer blocks, as kit clutter on the existing F set and F atlas (`KitPlan` places them, merged per 64 m chunk). Cost: 0 new materials; draw calls +0 in any chunk that already draws F (every hall chunk), +1 to +3 in a chunk that does not (yard and quay chunks); triangles inside the kit's 180k web row. Trenches as real recesses are **out**: a hole in the view that the sim does not have breaks honest floor (a mech walks over a pit) and needs a `FoundryGen` slice with a golden re-cut.

### Recommendation

**(a) as the floor, (c) for a few raised pieces, (b) held back.**

| Piece | Choice | Draw calls added (web / desktop) | Materials added |
| --- | --- | --- | --- |
| Slabs, joints, trenches, hatches, drains, chequer, rail sleepers, scorch, stains, walk lines, hazard chevrons, bay boxes, bay numbers | (a) atlas + tile map on the street materials | 0 / 0 | 0 |
| Foundry floor colour | `BoardPalette`: a Foundry street colour, so `StreetColour` and the `HlOutskirts` skirt follow | 0 / 0 | 0 |
| Old road decals on the Foundry | `PlaceGround`: no lane dashes (the Convoy lane centre line moves into the tile map), no crack zigzags, no blue patches; puddles at wall feet, kerb ink, litter, rubble stay | 0 (fewer quads) | 0 |
| Plinths, bollards, pump posts, trench end housings | (c) kit clutter on F, only in chunks that already draw F | 0 / 0 in F chunks; at most +3 web overall if a yard chunk gets one | 0 |
| Free-placed decals | (b) only if the 8 m overlays prove too gridded in the after captures; then it is the plan's one new material ("St", one of slice 5's three reserved slots) | +2 / +2, from slice 5's 18 web / 26 desktop | 1 |

**Budget check.** The kit's walls hold 81 of 90 web draw calls (counting test, 8 m lattice, BOARD Foundry heroes slice A); landmarks 12, slice 5 (St, I, tags) 18; row 120 web / 200 desktop (TDD-D52). The recommended mix adds 0 draw calls and 0 materials; with the fallback (b) it adds 2 web and the one material, both inside slice 5's reserve. Texture memory (TDD-D52 row, 24 desktop / 6 web MB; kit today 10.67 / 1.33 MB): the ground atlas is 2048 BC7 mipped 5.33 MB desktop (16.0 of 24), 1024 DXT5 mipped 1.33 MB web (2.67 of 6); the tile map 18 KB. Web download about +1 MB (the 3 MB row; today's kit download is not recorded, so the verifier measures it). No new shader, keyword, pass or package; no `ProjectSettings/` or URP asset change.

## 4. Technical approach (a)

**Shader (`HlInkLit.shader`, one branch, no keyword).**
- Properties (in `UnityPerMaterial`, every pass): `_GroundAtlas` (2D), `_GroundMap` (2D), `_GroundParams` (x on 0/1, y floor height 1.0, z fade start m, w fade end m), `_GroundTile` (x tile metres 8, y map width in cells, z map depth in cells, w overlay strength), `_GroundPaint` (bone), `_GroundHazard` (hazard yellow), `_GroundInk` (joint ink colour). Defaults off, so every other material is unchanged.
- Gate: `_GroundParams.x > 0.5 && n.y > 0.7 && abs(ws.y - _GroundParams.y) < 0.2`. Runs in INK, CEL ALL and FLAT alike: the atlas is albedo, not wash, so the flat look keeps its flat light steps and the floor still has its marks.
- Cell: `c = floor(ws.xz / 8)`, map texel `c / (w, d)` read with `LOAD` (no filtering); local uv `frac(ws.xz / 8)` rotated by the cell's 2 rotation bits and optional mirror.
- Atlas sample with `SAMPLE_TEXTURE2D_GRAD`, derivatives from the continuous `ws.xz / 8` scaled into the tile, so a cell border never jumps a mip. Each 512 px atlas cell holds a 480 px tile with a 16 px wrapped gutter; the gradient is clamped to mip 4 (gutter still 1 px there).
- Composite (channels in section 5): `albedo *= lerp(0.72, 1.18, R)` (tone around the street colour), `albedo = lerp(albedo, paintColour, G * wear)`, joint and edge lines `albedo = lerp(albedo, _GroundInk, A * lineFade * edgeMask)`. Overlay cell: second sample, same rules, `* _GroundTile.w`.
- Line width: the A channel is painted at a 6 px line (desktop atlas); with mip filtering it is about 1 to 1.5 px at 20 m, below the world pen line, so the hierarchy holds (silhouette brush > facade seam > floor joint).
- Far fade: lines fade between z and w (default 55 to 100 m desktop, 40 to 80 m web), tone and paint between w and w + 30 m, to the tile average, so nothing shimmers far off; `HlStreetFog` then takes the street end as today. `look quality low`: overlays off (one sample).
- Cost: about 30 ALU and 2 to 3 samples on floor pixels only. To measure on kr0's PC: frame debugger draw count kit on minus off (must be 0), GPU ms with `look ground on|off` at the poses of section 7.

**Data (`GroundPlan`, pure, `Runtime/Dressing/Kit/GroundPlan.cs`, its own hash stream).** One record per 8 m cell: base tile (4 bits), rotation and mirror (3 bits), overlay tile and sub-index (8 bits), edge mask (4 bits: drop the joint on a side that lies within 1.5 m of a wall foot, so a joint never doubles the kerb ink), wear (8 bits). Packed into RGBA8. Placement grammar, first match wins:
1. Cells holding a gameplay mark (Convoy capture and control rings, the truck spot, pads, stop plazas' 12 x 3.5 m truck spots, the extract ring) get plain slab with **no overlay and no paint** within 2 m of the mark: the floor never competes with a ring.
2. Rail band: rail tile between the `Rail` byte lines (sleepers across, ballast tone); level crossings chequer with hazard edges.
3. Gantry and crane footprints, the plate store, the dock and quay apron: chequer plate.
4. Hall fronts (kit hall faces on a street): a trench run 4 to 6 m off the face along base bays; at each roller door a bay box, a hazard chevron across the door mouth, and a two-digit bay number counted along the row from 01.
5. Within 24 m of the furnace works, the ladle gantry, the slag spill crust lane: scorched slab; slag yard: scorch throughout.
6. Under the pipe run, pipe racks, trestle and gantry legs: oil and rust overlays (stain sheet).
7. Convoy lane: walk lines along both lane edges and a centre line in worn bone, the one place road-like paint remains.
8. Housing streets (H1 to H6): patched tarmac tile, no trench, no bay numbers.
9. Everything else: slab A or B by hash, a drain or hatch slab once per 24 m of street at the wall side, wear higher in the middle of streets.

**Colour.** A Foundry street colour in `BoardPalette` (INK and FLAT), passed into the street materials only while a Foundry level is loaded, so `StreetColour(band)` and the outskirts skirt follow. Constraints for the art-director to pick the hex: warm grey concrete, hue 25 to 40 degrees, saturation at most 0.12, value 0.30 to 0.40 (below the kit walls, so pink, cyan, sodium pools and State red read on it). Starting points to try: `#5b5651` soot concrete, `#625a52` rust-stained concrete. Paint colours from the existing roles: bone `#e2d8bc` at most 60 % worn strength, hazard from Ochre (under 0.55 saturation, so neon stays the only saturated light); the Convoy route line stays the brightest line on the floor.

**Toggle.** `look ground on|off` (a `LookProfile` name), on by default in the Foundry once kr0 passes the after captures, off under `look old`; off falls back to today's floor exactly, for A/B. Tests (EditMode): `GroundPlan` is deterministic per seed and kit on or off gives the same sim hash; no overlay or paint within 2 m of any gameplay mark; rail tiles only in the rail band; the map texel packing round-trips; the street materials carry the ground properties only on the Foundry; the counting test's draw calls are unchanged.

**Ink outlines on ground detail.** None from the outline pass: the floor is one depth plane and all detail is albedo, so the depth and normal edge pass sees nothing new and nothing boils. The ink look on the floor comes from the painted A channel (joints, trench edges, grate bars, hatch rims) in `_GroundInk`, the same ink as the facade seams. Raised pieces of (c) are real geometry and take the normal world silhouette line. The trench is painted with its depth (dark interior, lit far lip, pipe bundle seen through the grate): at the 12 to 25 degree look-down of the play camera a painted recess reads; the lack of parallax shows only in a low photo shot, which is acceptable for a floor no mech can enter.

## 5. Atlas layout the Blender and painting swarm must follow

**One atlas, `foundry-ground`**, `unity/Assets/Hardlight/Art/Meshes/Tex/foundry-ground.png` (source paintings under `art/hardlight/kit/foundry/ground/`), 2048 x 2048 desktop, 1024 x 1024 web (add a 1024 row to `tools/web/webgl-texture-sizes.py`), linear (not sRGB), mipped, bilinear, repeat, compressed BC7 desktop, DXT5 web. 4 x 4 cells of 512 px; each cell is one 8 m tile painted at 480 px (60 px/m desktop, 30 px/m web) plus a 16 px gutter that the pack script fills by wrapping the tile's own opposite edge. Painters deliver the 480 px tile only.

**Channels (the pack script builds them from palette-keyed paintings; painters never paint channels by hand):**

| Channel | Meaning | Painted as (key colour in the source) |
| --- | --- | --- |
| R | Tone around the street colour: 0.5 = the street, lower = stains, wet, soot, trench interior; higher = worn and dusty | Greyscale value of the painting |
| G | Paint coverage (worn: broken edges, never a perfect fill) | Pure bone `#e2d8bc` or pure hazard `#d6a75c` areas |
| B | Paint colour: 0 bone, 1 hazard | Which of the two keys |
| A | Ink line: joints, trench and hatch rims, grate bars, stencil outlines | Pure ink `#141425` strokes, 6 px at 480, hand-wobbled, never ruler-perfect |

**Cells (row, column; every base tile tiles seamlessly on all four edges; the 8 m sawn joint sits on the tile border at half width, 3 px, so two neighbours make one 6 px joint):**

| Cell | Tile | Notes |
| --- | --- | --- |
| 0,0 | Slab A, plain | Quiet; at most two faint stains |
| 0,1 | Slab B, plain | A different stain set; A and B alternate by hash |
| 0,2 | Slab with a 4 m joint cross | The finer bay grid near hall doors |
| 0,3 | Patched tarmac | Housing streets; two repair patches |
| 1,0 | Trench run | A 2 m grated trench along the tile's centre line, pipe bundle under the grate (ref-5), tiles along its axis |
| 1,1 | Trench end or corner | Stops a run, or an L turn |
| 1,2 | Trench T | A branch off a run |
| 1,3 | Hatch slab | Two service hatches and a small pump stencil |
| 2,0 | Chequer plate | Weld seams on a 2 m grid, rust at the seams |
| 2,1 | Rail band | Sleepers every 0.8 m across, ballast tone, no rails (the rails stay the `Rail` voxel byte) |
| 2,2 | Scorched slab | Slag spatter, burn rings, cooled drips |
| 2,3 | Drain slab | A round manhole and a channel to a grate, darker wet tone |
| 3,0 | Overlay: hazard edge | A 1 m chevron band along one edge; rotation picks the edge |
| 3,1 | Overlay: bay box and walk line | A bone L corner and a 0.3 m walk line along an edge |
| 3,2 | Overlay: digits | Ten stencil digits 0 to 9 in a 5 x 2 grid (96 x 240 px each), bone, with stencil bridges |
| 3,3 | Overlay: stain sheet | Four 4 m quadrants: oil splat, rust bloom, tyre smear, puddle |

Overlay cells keep R at 0.5 and G at 0 wherever nothing is painted, so an overlay changes only its marks. Style rules for every tile: the hardlight-ink line (`art/style/hardlight-ink.md`), at most two values of tone per stain, no text other than the digits, no logos, no copied pack textures (ref-5 is kinds and scale only). Blender route: a 8 x 8 m plane per tile, the trench, hatch and grate modelled and baked top-down orthographic to tone (R) and line (A, a Freestyle pass), paint drawn on top; or paint the 480 px tile directly. Either way the result goes through one pack script and is judged at the play camera, not flat on screen.

## 6. LOD and far fade

No mesh LOD: the floor is the voxel columns already drawn. Mips plus the distance fade in section 4 are the LOD: lines out by 100 m (80 m web), paint and tone by 130 m (110 m web), then the plain Foundry street colour under `HlStreetFog`. The tile map never changes with distance. Repetition: 12 base tiles, rotation and mirror, wear per cell and overlays; the overview capture checks that no 2 x 2 pattern repeats visibly.

## 7. Before and after captures (playtester, this worktree)

Same seed and pose before and after; before = today's build (or `look ground off` once built), after = `look ground on`. Each pose by day (`look night 0`) and night (`look night 1`), `photo on`, 1920 x 1080, `screenshot <name>`. Record the camera yaw after `tp` and keep it.

| # | Name | Setup | Checks |
| --- | --- | --- | --- |
| 1 | `floor-weigh-gate` | `convoy 4242`, play camera at the depot truck, drive to stop 1 (136,66) | Same frame as `01-weigh-gate-two-rings.png`: rings still the strongest floor mark, no dash noise |
| 2 | `floor-canyon-halls` | `tp 200 200`, face north up the canyon street | Hall doors, trench runs, bay numbers, joint grid foreshortening |
| 3 | `floor-rail-crossing` | `stop 3`, play camera at (330,66) facing east | Rail band sleepers between the rail lines, hazard edges at the crossing |
| 4 | `floor-quay-dock` | `stop 8`, play camera at (480,184) | Chequer plate, oil and rust stains, the quay apron |
| 5 | `floor-under-pipes` | North street under the pipe run, `cam shoulder` | Closest view: line width, mip seams, stain scale against a mech's foot |
| 6 | `floor-overview` | `cam topdown` over (300,200) | Tiling and repetition at 90 m and more, far fade, the outskirts skirt matching the floor colour |

Also from kr0's PC: frame debugger draw calls kit on minus off (expect +0), GPU ms on and off at poses 2 and 6, and one web build frame time at pose 2.

## 8. Files a build would claim

`Shaders/HlInkLit.shader` (the ground branch), `Runtime/Dressing/Kit/GroundPlan.cs` (new), `Runtime/Dressing/HlDressing.Ground.cs` (Foundry decal mute), `Runtime/Dressing/BoardPalette.cs` and `LookProfile.cs` (the colour and the toggle), `Runtime/DistrictView.cs` (bind atlas and map to the street materials on Foundry levels), `Runtime/HlMeshRefs.cs` and `Resources/HlMeshRefs.asset` (the atlas reference for player builds), `tools/web/webgl-texture-sizes.py`, the atlas and its sources, a `Tests/HardlightFoundryFloorTests.cs`, and `design/prototypes/hardlight-tdd.md` section 9 in the same commit. (c) pieces go through `KitPlan`/`KitCatalog` and the kit's owner.

## 9. Open questions for kr0 and the art-director

1. The Foundry floor colour: pick one of the two warm concrete starting points or a third inside the constraints of section 4.
2. Bay numbers: two-digit stencils counted along each hall row (proposed), or none.
3. Is the 8 m slab the right module, or should halls get the 4 m bay grid everywhere near them (cell 0,2)?
4. If the after captures read too gridded, spend the one material on (b) free decals?

## 10. Slice F1b: make the marks read at the gameplay camera (tech-artist, 2026-11-22)

**Ask.** F1's after captures (`art/hardlight/playtest/2026-11-22-foundry-floor-after/`) showed the slab grid and lanes reading, but trenches, bay numbers and stains barely showed at the 7 poses (HUD on, pitch 12 and 35). F1b is view only and keeps F1's budget: 0 draw calls, 0 materials, no keyword, property or sampler; protocol, pins and goldens unchanged. Captures: `art/hardlight/playtest/2026-11-22-foundry-floor-f1b/` (same 28 poses, lenses matched, 3-way compares before | F1 | F1b).

| Layer | Why it did not read in F1 | F1b change | Cost |
| --- | --- | --- | --- |
| Trenches, placement | Only along `FoundryLevel.Halls`, and every numbered door broke the run into pieces under the 12 m minimum (24 m of overlay cells: corner, number, corner); 11 runs on seed 4242 | Along the faces of the halls, the shed and the smelter (`GroundPlan.TrenchFaces`); a run breaks only 1.2 m short of a number's panel and may share a cell with it; minimum run 10 m; bay corners after the trenches; a pump stub only on runs of 20 m or more. Seed 4242: 36 runs, 116 pieces planned (cap 160) | Pieces merge into existing set F chunk meshes: +0 draws (renderers 1,169, submeshes 2,095, materials 47 on and off, as F1); drawn pieces 100 (F1 39-42), trench ends 116 and pump stubs 110 triangles at LOD0 only, so about +7k LOD0 triangles |
| Trenches, look | The atlas's 6 px rims and 0.15 m bars mip to grey past 15 m; the pit's tone sat inside the floor's 0.76-1.24 range | Shader: the pit x 0.62, a lit steel lip, a 0.14 m ink edge kept at 2.4 px or more by screen gradients; atlas: 0.23 m bars on a 0.6 m pitch at tone 0.70, a 12 px outer ink | About 12 ALU on trench pixels |
| Bay numbers | 1.6 x 4 m glyphs in the 8 m cell holding the point 4 m out: on the lattice that cell is often half under the wall, so the glyphs were cut; paint at 35-50 % of bone on a mid floor | 2.4 x 6 m glyphs (4 m on a shallow apron) placed in world metres 1.5 m off the wall before each loading door of a hall, the shed and the smelter, bottom toward the approach; a soot-dark panel (x 0.6) 0.35 m round them; bone at 0.68 (value about 0.67, under the zones paper's 0.72 = Dust - 0.10) | One glyph sample and about 20 ALU on panel pixels; a `Numeral` strip in the map |
| Stains | The stain sheet's R was mapped through the floor's tone curve: an oil core was 11 % darker, so under FLAT (no wash, no grime) it vanished | The sheet painted about twice as deep; `HlGroundStain` maps R to tone at 0.9 gain (rim about -7 steps, core about -12) with a hue by kind (oil brown-black, rust warm, puddle cool); a kerb (a street cell beside a yard, a wall foot) counts as a cause, so street and lane coverage reaches the zones paper's 2-3 % | About 8 ALU on stain pixels |
| Dock bollards, buffer stop | Their chunks draw no set F, so a draw would be added | Not brought back (the brief allowed it only at 0 draws) | - |

**For the art-director (proposed wording, not a style change):** "Floor stencils may reach 0.68 of the bone key when they sit on a soot-dark stencil panel; elsewhere the 60 % worn cap stands." The zones paper's oil band (-6 to -10 steps) is met at a stain's rim; the core goes a little past it so the stain reads under FLAT.

**Still owed (kr0's PC):** GPU ms with `look ground on|off` at poses 2 and 5 and one web frame; the trench's lack of parallax in a low photo shot; whether 6 m numbers are too loud next to the Convoy route line.
