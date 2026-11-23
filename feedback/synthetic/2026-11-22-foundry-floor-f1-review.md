# Review: Foundry industrial floor, slice F1 (round 1)

Reviewer, 2026-11-22. Branch `claude/foundry-industrial-floor`, tip 9a048e9b, diff `origin/main...HEAD` over `unity design BOARD.md tools`. Plans: `design/plans/2026-11-22-foundry-industrial-floor.md` (F1 row), `-look.md` (option (a) plus (c) pieces), `-zones.md` (FG1-FG16). `npm test` passes (exit 0, art spec check 99 specs including ASSET-094..099). Unity EditMode tests were not run (no Unity in this review), so the verifier must run `HardlightFoundryGroundTests` (18) and `HardlightFoundryHeroTests`.

**Verdict: pass, with should-fix items. No must-fix.**

## What holds

- **View only.** The diff touches nothing under `Sim/`, `Gen/`, `Net/`, `Core/` or `Metr0niks/`. The layering and detmath checks pass, and the protocol is unchanged. The K3 test compares the state hash, grid and chunk bytes with the floor on and off over 240 Strike ticks on seed 4242.
- **Determinism of GroundPlan.** Both files use only `System`, `System.Collections.Generic` and `Hardlight.Gen`. There is no UnityEngine, clock or Rng: it uses its own integer hash `GroundPlan.H`. The cell loops run in fixed order. The Dictionary in `Doors` is only used for lookups. The floats are positions and arc radii, never fed back into a decision through trig. The `HlDressing` decal skip is per-cell hashed (`h`), so dropping a mark does not shift any other decal. A test checks that the same seed gives the same hash and that the packed map round-trips.
- **Undercity and other districts unchanged.** The shader branch is gated by a material float (`_GroundParams.x`, default 0), the floor height and `_UseVertexColor < 0.5`. That means the kit chunks and the hero mesh (vertex colour) never enter it. `GroundMaterials` writes x = 0 on every non-Foundry mount. `MountGround` re-derives `BoardPalette.FoundryGround` and calls `Recolour()` on every `Init`, so a view reused across districts drops the concrete. Tests: `OnTheUndercity_...` (decals identical with the look on and off, mode 0, street colour its own) and `TheFloorOnAndOff_...` (mode 0 for every ink with the floor off).
- **WebGL2 safety.** No keyword, variant or pass is added. The new textures are 1 sampler (atlas) and 1 texelFetch (map), so HlInkLit uses about 3 own units plus URP's shadow, SSAO and probe textures, well under 16. Byte unpacking uses floats ≤ 255 with `round`, `floor`, `fmod` and `exp2`, which is exact at highp. There are no uint casts. `int2(cf)` into `LOAD_TEXTURE2D` is plain GLSL ES 3.0. The CBUFFER sits in the SubShader `HLSLINCLUDE`, so every pass sees the same `UnityPerMaterial` (SRP Batcher stays compatible). The screen gradients are taken before any branch. Each arc strip stays inside one quadrant, so `atan2` never crosses its cut.
- **Texture import.** `sRGBTexture: 0`, mips on, bilinear, repeat, 2048 by default. The WebGL override is `overridden: 1` at 1024. Mip clamping and gutters are in normalised UV, so the 8 px web gutter still holds at the clamped mip (mip 3 at 1024). The `webgl-texture-sizes.py` change only widens the walk to `.png.meta`, and `foundry-ground.png` is the only PNG in `Tex/`.
- **Heroes and kit.** `FoundryHeroes.WaterShade` becomes `ShadowShade * GrimeShade`, which is already in `FoundryHeroes.Shades`. `HeroPart.Water` is the last part built, so the A, A+B and A+B+C mesh pins hash only vertices before it and do not move. The water-colour assertion (HeroTests:304) reads `WaterShade` itself. The ground pieces are merged only where `fkBuf.Sub[SetF].Count > 0`, so no submesh is added. Renderers, submeshes and materials are tested equal with the floor on and off.
- **GLB sizes** (parsed from accessors): plinth 4 x 0.30 x 4 (LOD1 0.22), bollard 1.05, pump stub 1.1, trench end 0.95, buffer stop 0.95. All are under the 1.2 m D cap and match `PieceSize`.
- **FG rules with tests:** FG1, FG2, FG4, FG7, FG9, FG11, plus quiet cells, the piece rules, `look ground` and K3.

## Should-fix (implementer), newest problem first

1. **Road marks can drop without the floor.** `HlDressing.FoundryFloor` (`HlDressing.Ground.cs:55`) is `LookProfile.Ground && GroundPlan.On`. `DistrictView.GroundWanted()` also needs the atlas in `HlMeshRefs` and a layout whose grid matches. If either is missing, the Foundry loses its grime, cracks and lane dashes but draws no floor, leaving a bare slab. Use one source of truth: a static `GroundPlan.Wanted(District)` (or `HlMeshRefs.Texture(...) != null` folded into `FoundryFloor`) that both `PlaceGround` and `GroundWanted` call. Add a test case with the atlas missing, or with `GroundPlan.On` true but the layout mismatched.
2. **Missing FG tests that the plan's F1 row lists.**
   - "Bay numbers only in stop plazas and yards" (FG5) has no test. Assert that every `Digits` cell's zone is in {Convoy plaza, WorksYard, Assembly, Quay}, or whatever `Doors` allows.
   - FG3 is not tested. Check neighbours differ by at least 1 step for every pair, and the repour rate per zone ±30 %. Note that `Tone` can reach zone −7 (a ±3 roll, then a 2-4 repour, then a ±1 neighbour bump). Either FG3's ±3 exempts repours (say so in the zones paper) or clamp the tone.
   - FG6 (every quay cell over water is banded) and FG8 (a drain every 16 ± 4 m, none in the lane) are cheap plan-level checks.
   - FG10 and FG12 are partly in scope for F1 (plinths, plates); FG13 belongs to G.
   - "the old decal group still follows a falling chunk" and "photo mode keeps it" (plan F1 row) have no test.
3. **Loose GLB height assertion.** `TheGroundPieceGlbs_ReachTheRuntime_AtTheirSizes` uses `Math.Max(h, 1.1f)`. A plinth re-export at 1.0 m would pass, although its contract is 0.3 m, the plan's "low proud ≤ 0.3 m" row. Assert `size.y <= h + 0.02f`.
4. **Atlas width depends on the build target.** `Assert.AreEqual(2048, atlas.width)` fails in an Editor whose active target is WebGL. Assert `width == 2048 || width == 1024`, or read the importer's default `maxTextureSize`.

## Docs

- **The F1 row in the main plan is stale.** `design/plans/2026-11-22-foundry-industrial-floor.md` line 87 still says "one new material", `FoundryGround.cs`, `look floor` and `HardlightFoundryFloorTests.cs`. The build is the look paper's option (a): 0 materials, `GroundPlan.cs`, `look ground`, `HardlightFoundryGroundTests`. The BOARD plan summary also says "one new material ... draws +0 to +9". The implementer note on BOARD explains the deviation, but the plan text should be corrected by the architect.
- **The look paper and the build disagree on the map.** The paper has 1 texel a cell (75 x 60, 18 KB); the build uses 4 texels a cell (300 x 60, 72 KB). TDD s11 states the real figure. Add a line to the look paper.
- `hardlight-tdd.md` s9 and s11 and `hardlight.md` (`look ground`) are updated. No GDD wording changed.

## Fun and scope

- **No scope creep.** The dock-water reshade and the Undercity mark mute are both in the look paper.
- **Fun risks:**
  - Paint caps hold, but tells over paint (FG15) and the line fade at 40/80 m on the web are capture questions. The verifier needs the walker charge lane and slam ring over paint, and web frame ms with the floor on and off (GPU cost unmeasured).
  - `frac(sin(dot(id, k)) * 43758.5)` in `HlGroundWater` with world-scale ids can vary between GPU vendors. This is view only and harmless, but swell dashes may look different on Intel and ANGLE.

## Open questions

None for kr0 from this round. The colour (`#5b5651`) and the D height (1.2 m) are already listed as kr0's.
