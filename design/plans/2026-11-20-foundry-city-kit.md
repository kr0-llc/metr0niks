# Foundry Belt city kit: build plan and performance budget

Architect, 2026-11-20, thread "Build Foundry Belt modular city kit". The build half of the kit spec; the city-rules half (grid, 34 pieces, recipes, checks K1 to K15) is [`design/city-planning.md`](../city-planning.md) section 13. kr0 (Review Desk, 2026-11-20): "create some sort of modular kit so the buildings don't look random. We also want things to be performant"; on ASSET-079: "I like them all. Mix as you see fit." Decision row: [TDD-D52](../../decisions/tdd-decisions.md) (Proposed). Study: `research/2026-11-20-cyberpunk-metropolis-kit.md`. **Every number marked (T) is a tunable set here, not measured.** When a slice lands, its as-built facts move to `design/prototypes/hardlight-tdd.md` section 9 (rendering) and section 11 (budget table), and `hardlight.md` (look, `look kit`).

## 1. How the kit attaches to the district view

- **Truth stays in voxels.** `FoundryGen` writes the grid; collision, sight, nav, breaking and every hash read voxels only. The kit is a view layer in `Runtime/` built from the same seed. It writes no voxel and holds no rule (TDD-D16).
- **Plan, then meshes.** A pure, engine-free `KitPlan.Build(layout, grid, seed)` returns a list of instances: piece id, set, position, facing, size, tint, owning sim chunk id. It draws from its own `Rng` stream (seed folded with a constant), never the sim's, so kit on or off gives the same sim hash (K3) and one seed gives one city (K5). Bays follow section 13: per face, corner + n bays of 4 m + corner; per mass, base + floors + top band.
- **Where the layout comes from.** Runtime holds only `RaidLevel` today (`District` drops the `FoundryLevel`). Slice 1 calls `FoundryGen.Generate(seed, 1, DistrictProfile.Foundry)` (the default alert 2: the district does not keep the raid's alert, and voxels do not depend on it; only the Strike supports in the K10 guard cells can differ at alerts 4 and 5) once more in the view to read `Halls`, `Shed`, `StateRects` and the marks (same seed, same result; cost counted in the load budget). Slice 2 replaces that with one unhashed layout reference on `RaidLevel`.
- **Skin mode (walls, trims, clutter: every D piece).** The mesh sits 0.02 m proud of the voxel face and covers it. The voxel face is not suppressed, so no column is remeshed when a skin shows or hides. Relief stays inside the piece's section 13 depth (0.5 m unless its row says more).
- **Replace mode (landmarks whose silhouette is not a box: stack, cooling tower, gantry, spire top).** The `DistrictView.PlazaKit.cs` pattern, generalised: the landmark's voxels are left out of the column mesh while its mesh is mounted and come back when a chunk under it breaks.
- **The far view is the voxel face.** Beyond the last LOD distance the kit chunk is not drawn and the greedy-meshed face shows with a Foundry facade kind in `HlFacade.hlsl` (same 4 m bay rhythm and colour block). That is the impostor: it costs nothing new. Today's sawtooth teeth, furnace windows and Rust band are already voxels; the kit skins them.
- **Breaking.** On `ChunkFall` or `ChunkBroken` the instances owned by that sim chunk are dropped and their kit chunk is re-merged (at most one kit chunk a frame). The falling piece and the rubble show as voxels, as today.
- **Other views.** Kit renderers hide while `DistrictView.Override` is set (the Netsight hologram). `look kit on|off` (`LookProfile.Kit`) rebuilds on `LookProfile.Changed`; off is today's district exactly.
- **Chunk rule.** A kit chunk is 64 x 64 m (4 x 4 voxel columns; 10 x 8 = 80 in the 600 x 480 m district). Everything on a wall or roof is **statically merged** into one mesh per kit chunk, per LOD, per set material. LOD1 is merged for every chunk at load; LOD0 (which also carries the clutter) is merged on demand for chunks within the LOD0 ring and freed outside it. No per-instance draw path: one code path, the same on WebGL. Free-standing repeated props (masts, barricades) stay ordinary renderers as today. An instance belongs to the chunk holding its pivot; a conveyor bridge (span up to 25 m) belongs to its west or south anchor's chunk and lists every span chunk it rests on.

## 2. Performance budget

**Baseline today (from the docs).** Frame budget 16.7 ms average, 33.4 ms p99, 250 ms worst; raid build 3000 ms; build folder 600 MB; reserved memory 2048 MB (`tools/playtest/preflight-budgets.json`, set on kr0's PC; no lower-spec target stated). 200 mobs: 7.3 to 7.5 ms, 176 materials, 4335 renderers (RTX 3090, 1080p, 2026-11-13). Web: first load about 70 MB (TDD-D51), mesh textures already capped at 1024 or 512 by `tools/web/webgl-texture-sizes.py`. District: up to 1140 column renderers (16 m columns), a submesh per ink colour, all shadow casters. **Not recorded anywhere:** the Foundry district's draw calls, its triangles (`DistrictView.Triangles` exists) and any browser frame time. Slice 1's verifier records these first, kit off, seed 4242, and writes them into this table.

| Item | Desktop | WebGL | How the verifier measures |
| --- | --- | --- | --- |
| Frame target | 16.7 ms avg, 33.4 ms p99 (existing) | 33.3 ms avg on an integrated GPU, 16.7 ms on a desktop GPU (T) | Preflight probe; in the browser, the perf trace (`DiagLog`) |
| Kit's share of the frame, kit on minus off, same camera | at most 2 ms (T) | at most 4 ms (T) | Unity profiler, 5 points on the run centreline and the 9 truck spots |
| Kit renderers in view | at most 48 (T) | at most 32 (T) | Frame debugger; counting EditMode test on the ring |
| Draw calls added, all passes (lit, depth-normals, ink mask) | at most 200 (T) | at most 120 (T) | Frame debugger, kit on minus off |
| SRP batches added | at most 24 (T) | counted as draw calls (batcher support on WebGL2 unconfirmed) | Frame debugger |
| Kit triangles in frame | at most 350k (T) | at most 180k (T) | Profiler rendering stats, kit on minus off |
| Kit triangles in the rings, no frustum cull (upper bound) | at most 600k (T) | at most 320k (T) | Counting EditMode test, seeds 1 to 60 |
| District total in frame (voxels + kit + dressing) | at most 1.0 M (T) | at most 500k (T) | Profiler rendering stats |
| Wall bay, triangles LOD0 / LOD1 | 80 / 16 (T) | same meshes | Counting EditMode test over the catalogue |
| Corner pier, LOD0 / LOD1 | 120 / 24 (T) | same | same |
| Roof segment (tooth cap, parapet, cornice), LOD0 / LOD1 | 40 / 12 (T) | same | same |
| Clutter piece, LOD0 / LOD1 | 150 / not drawn (T) | same | same |
| Landmark, LOD0 / LOD1 / LOD2 | 8000 / 3000 / 800 (T) | 8000 / 3000 / 800 (T) | same |
| LOD0 ring (clutter ends with it) | 0 to 64 m (T) | 0 to 48 m (T) | EditMode test on the LOD pick; captures |
| LOD1 ring | 64 to 160 m (T) | 48 to 112 m (T) | same |
| Voxel face only (the impostor) | past 160 m (T) | past 112 m (T) | same; `look facadefade` is 140 m today |
| Instances per kit chunk / in the district | 600 / 16,000 walls + 3,000 clutter (T) | same | Counting EditMode test |
| Unique kit materials | at most 6: one per set (F, H, St, I), one glow, one tag decal (T) | same | Counting EditMode test; mass and trim colours ride on vertex colour |
| New shaders, keywords, variants | 0 (`HlInkLit` as is; new facade kinds in `HlFacade.hlsl`) | 0 | `HardlightShaderTests`, preflight shader check |
| Trim atlases | 4 (one per set), 2048 x 2048 (T); slice 1 ships 1 placeholder | 4, 1024 x 1024 by the WebGL override | Importer metas; the override script's dry run |
| Kit texture memory (atlases + landmark textures) | at most 24 MB (T) | at most 6 MB (T) | Memory profiler; estimate 2.73 MB per 2048 DXT1 with mips |
| Kit mesh memory (sources + merged) | at most 12 MB (T) | at most 12 MB (T) | Memory profiler; counting test (`KitCatalog.MeshBytes`: 36 bytes a vertex, 2 bytes an index) |
| Added download | at most 40 MB of build folder (T) | at most 3 MB Brotli before landmarks, 8 MB with them (T) | `tools/web/build.sh` "Download size", before and after |
| Load: layout + plan | at most 400 ms in slice 1, 150 ms from slice 2 (T) | twice that (T) | Stopwatch log line in the raid build; preflight "raid build" |
| Load: LOD1 merge, all 80 chunks | at most 350 ms (T) | at most 1200 ms, nearest first, no frame over 50 ms (T) | same; frames over 50 ms in preflight |
| LOD0 merge or a re-merge after a fall | 1 chunk a frame, at most 4 ms (T) | 1 chunk a frame, at most 8 ms (T) | Profiler marker `Kit.Merge` |
| Shadow casters added | 0 for skins and clutter (the voxel columns already cast); at most 8 landmarks (T) | same | Frame debugger shadow pass |

## 3. Asset pipeline

- **Mesh source (the orchestrator's hybrid stands).** Walls, roofs and trims are Blender-scripted (`bpy`, headless). Reason against a pack for walls: a pack brings its own grid and textures, which breaks the 4 m grid and the one-atlas rule. Until a piece's `.glb` exists, `KitMeshes` builds it in code from its section 13 size (a bevelled box mapped to the atlas), so slice 1 does not wait on Blender or on art.
- **Layout.** Scripts in `art/hardlight/kit/foundry/blender/`: `kit_common.py` (grid, bevels, strip UVs, LODs, export), `build_kit.py` (one function per piece id; `blender -b -P build_kit.py -- --set F`), `trim_layout.json` (the strip table). Output `art/hardlight/meshes/foundry-kit/<set>/kit-<set>-<piece-id>-lod<n>.glb` plus a preview sheet and a README; copies in `unity/Assets/Hardlight/Art/Meshes/FoundryKit/`; atlases in `unity/Assets/Hardlight/Art/Meshes/Tex/foundry-kit-<set>-trim.jpg`, where the WebGL size override already looks.
- **Naming.** The piece id is section 13's, unchanged (`bay-blank`, `corner-pier`, `sawtooth-roof-segment`); sets are `f`, `h`, `st`, `i`. Size variants add the size (`corner-pier-3`, `bay-blank-top-2`).
- **UV rule.** Every piece maps to horizontal strips of its set's atlas: 128 px per metre at 2048 (64 on web), U may tile along a strip, V never crosses a strip, no unique unwrap (landmarks excepted). The atlas is value and ink line only; colour comes from vertex colour (section 4 roles), so three trim tones and the housing mass colours cost no material.
- **Pivot and snap.** Origin at the piece's lower-left corner on the wall plane; +X along the face, +Y up, +Z out of the wall. Sizes are whole metres, a bay exactly 4.000 m. No vertex behind the wall plane, none past the piece's relief. Roof pieces pivot at the lower-left of their footprint.
- **LODs.** Authored by the script, not decimated: LOD0 with bevels and insets, LOD1 the flat panel with the same UVs. Landmarks are decimated to 35 and 10 percent.
- **Import.** glTFast (installed; no new package), then Hardlight > Build > Rebuild Mesh Refs; kit meshes stay readable for the merge, merged meshes are uploaded non-readable. No new `Resources.Load`.
- **Ink and outlines (ask of the tech-artist).** Kit materials are `HlInkLit` with the atlas as base map, on `SpillLayer`. The line comes from the screen-space ink pass, so bevels of 0.15 m or more with hard normals draw it, and the atlas carries the fine lines. The tech-artist: confirms the line weight at 20, 60 and 140 m against `kit-concept-a-jsr-*`; adds the Foundry facade kinds so the far voxel face matches the kit; hides the LOD swap (dither or matched tone); measures the depth-normals cost.
- **From existing kits.** ASSET-031 (trim kit sheet; the `HlDressing` roof and trim builders): cornice, shutter, vent, tank, AC, antenna, pipe, cable, fire escape, balcony, re-snapped to the bays. ASSET-050 and ASSET-069 (street kit meshes): `street-mast` lamps, `street-barricade` as `state-barrier`, kiosk and vending on housing bases, the derelict hulks in yards. ASSET-029 (sign sheet) for `sign-arm`. The CC0 Quaternius Downtown City MegaKit, if kr0 imports it: clutter props only, re-mapped to our atlas in Blender.
- **Generated landmarks (Trellis 2, about 45 CU each).** `state-booth`, the ladle gantry's vats and hook, the plate store crane, the spire's dish and light ring: 4 meshes, 180 CU, up to 270 CU with one fix round on two of them. Over 100 CU: kr0's budget card before slice 3. Stack, cooling tower, gantry truss and conveyor bridge are scripted (0 CU). New asset spec: the next free id (ASSET-081) for the kit pieces and atlases, by the art-director.

## 4. Slices (smallest first; each ships to main with compile and scoped tests)

| # | Adds | Files | Tests (EditMode, new `Tests/HardlightFoundryKitTests.cs`) | Who, track |
| --- | --- | --- | --- | --- |
| 1 | **Hall skin, view only.** Grid, wall bays, corners, base, middle and top band, tooth caps on halls and the shed, one placeholder atlas, `look kit` (default off). No Sim or Gen change, no golden moves, no protocol bump | New `Runtime/Dressing/Kit/{KitCatalog,KitPlan,KitMeshes}.cs`, new `Runtime/DistrictView.Kit.cs`; hook lines in `DistrictView.cs`; `Dressing/LookProfile.cs`; placeholder atlas | K1, K3 (grid bytes and sim hash equal kit on and off; goldens unchanged), K4 for halls and shed, K10, K15 (ids resolve); plan determinism; the counting tests of section 2; a fallen chunk drops its instances | implementer (plan, view), tech-artist (materials, far facade kind), art-director (atlas spec). Full crew, no juicer |
| 2 | **The Foundry set.** Blender pieces for F, St and I; D roof pieces and clutter; recipes for smelter, scale house, spire base; variation tuple; unhashed layout reference; switch on by default after the capture review | `art/hardlight/kit/foundry/**`, `Art/Meshes/FoundryKit/**`, the Kit files, `Gen/FoundryGen.cs` (the reference only), `Shaders/HlFacade.hlsl` (tech-artist) | K4 (all section 12 kinds), K5, K11 and K12 for D pieces, K13; goldens unchanged | tech-artist, art-director, implementer. Full crew |
| 3 | **Landmarks, view only (replace mode).** Stack, towers, gantry, spire top, booth, crane | `DistrictView.Kit.cs`, landmark `.glb`s, art spec | K7 for the existing landmarks; a broken chunk shows its voxels again; landmark triangle and caster counts | art-director (budget card), tech-artist, implementer. Full crew |
| 4 | **Structure (Gen; waits on kr0, questions 2 and 3).** Housing H1 to H6 as real masses with the H set, fences, walls and gates, roof flues, tanks and shacks, the conveyor bridge. One golden re-cut, one protocol bump | `Gen/FoundryGen.cs`, `Gen/DistrictProfile.cs`, the Kit files, tests | K2, K6, K7, K8, K9, K11, K12, K14, K15 (re-cut); F1 to F16 still pass | implementer, then exploit-hunter and anomaly-hunter audits. Full crew |
| 5 | **Mood and web lock.** Rain for op 2 if kr0 says yes; final atlases; every row of section 2 measured in the browser and moved into `hardlight-tdd.md` | `Runtime/Feel/HlLook*.cs` (tech-artist's), atlases, docs | Budget counting tests pinned to the measured values | tech-artist, verifier. Quick fix unless a budget fails |

## 5. Risks, and what would make a store pack the better choice

- **Blender is not in the cloud container.** Scripts run on kr0-linux; the code-built pieces cover the gap. If scripted pieces still read as boxes after slice 2's capture review, use the pack for clutter first.
- **The swap from kit to voxel face pops.** The far facade kind and the ring distances are the fix; if it still pops, lengthen LOD1 and pay triangles.
- **The ink outline doubles geometry cost** (depth-normals and mask passes). The draw-call row counts all passes; skins cast no shadows to pay for it.
- **Merged mesh memory on web.** LOD0 is resident only near the camera; if 12 MB is passed, LOD1 bays drop to one quad per run of blank bays.
- **A second `FoundryGen.Generate` in slice 1** costs load time and about 28 MB of transient grid; slice 2 removes it.
- **Choose a store pack for walls only if:** two capture rounds fail kr0's "real city" read with scripted pieces; or the kit cannot hold the web rows of section 2 while a pack's own LODs can; or kr0 wants the look sooner than slices 2 and 3 take. Cost of that choice: kr0 buys and imports it, its grid is fitted to our bays, and its textures are replaced by our atlas to keep the ink look.

## 6. Questions for kr0 (merged with the city-planner's four)

1. **Rain:** on for op 2 at night only (off on low quality and on the web's low setting), or stay off as you ruled on 2026-11-14? Recommended: on for op 2.
2. **Housing:** are lots H1 to H6 right, as real buildings that block and break (goldens re-cut once), counted as Slum lots with shop neon on the base? Recommended: yes.
3. **Roofs and the bridge:** flues, tanks and shacks as real cover on roofs, and the conveyor bridge as a walkable roof link? Recommended: yes to both; the alternative is view-only low pieces and a closed tube.
4. **Spend and target:** Blender-scripted kit, the CC0 Quaternius pack for clutter if you import it, and up to 270 CU for four generated landmarks; and is 30 fps on an integrated-GPU browser the web floor? Recommended: yes to both.
