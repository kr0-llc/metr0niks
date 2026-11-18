# Buildings pass, build note (tech-artist, build mode, 2026-11-18)

kr0 (release pass): "improve the buildings". Built items 1 to 3 of `2026-11-18-buildings-review.md` and the day half of item 4 (the release lead asked for it after the 2026-11-18 playtest, finding 8: "day is flat pastel and clean"). Every change is view only, behind a `LookProfile` switch, on by default. Branch `buildings-pass`, not pushed.

## What changed

| Item | Switch (default) | What it does |
| --- | --- | --- |
| 1 Kind-aware facade | `look facade on` | `_FacadeKind` per district material (DistrictView sets it from `BuildingKinds.Of(band, wall byte)`, the same key as the colour block, so no new material and no new draw call). `HlFacade.hlsl` draws each kind's own rhythm inside the existing 4.2 x 3.6 m cell, so the night window schedule (`HlWindow`, `HlNeonMath`) does not change: noodle shacks get small irregular and twin windows, balcony rails, brick and a storefront band with a lintel; clinics get ribbon windows; transit gets louvre bays and transom windows; the State annex gets triple slits, paired pilasters, cornices and a rusticated plinth; megacorp towers get a curtain wall with a reflection streak. Unlit glass varies per window (dark, blinds, warm curtain, sky). Sodium spill: orange two-step pools up the first 6 m, a lamp every 16 m (one in five out), only as night comes in. Facade ink now fades out at 140 m (was 80 m). |
| 4 (day) Grime | part of `facade`, tunable `grime` | Soot and water-stain patches several metres across, long rain streaks, rust seep under noodle and transit sills, walls 8 percent darker and 20 percent less saturated. Not faded with distance, so far towers get the value range too. |
| 2 Sign words | `look signwords on` | `SignWords.cs`: one pure table of 19 lines (ASSET-050's 8 State slogans and 6 names, plus 4 descriptive shop lines and the annex plate; every line proposed, Chinese unchecked by a native reader). `SignAtlas` sets them once at start with an OS font (Noto Sans CJK, PingFang, Hiragino, YaHei, SimHei...) into one R8 atlas on the same neon material; fallbacks: no CJK font gives English only, no font gives the old radicals. Shop neon (fascias two lines, blades and verticals stacked Chinese) names one shop per building and kind; State plates get a red LED ticker with a slogan under them (State red only); megacorp ad faces say Sky Glow in megacorp cyan or magenta (never crew pink). kr0 Noodle (零号面) is the easter egg: only on a noodle shack whose neon is already brand pink, with a slashed 0. Panels keep the text's aspect (no stretch) and the uv is mirrored so text reads the right way round. Crew graffiti keeps the radicals. |
| 3 Roof variety | `look roofs on`, tunable `roofvariety` | Five new roof props (water tower, antenna, vent stack, roof shack, sodium lamp mast); the main prop is one of the kind's set, 70 percent of roofs get a second prop clear of the first; rectangular roofs get a crown by kind (broken parapet, coped parapet, parapet with a bare sign frame, stepped parapet with corner piers and a red State flag, a megacorp glass fin with a cyan beacon). Props and crown merge into one mesh per roof: the same one draw per roof as before. |

Tunables (`LookProfile`, clamped by `FacadeValue`): `FacadeFade` 140 m (60..220), `Sodium` 0.8 (0..1.5), `RoofVariety` 0.7 (0..1), `Grime` 1 (0..2). Settable by `LookProfile.SetFacadeValue(name, value)`; the dev console does not route them yet (see change requests).

## Files

- `unity/Assets/Hardlight/Shaders/HlInkLit.shader` (facade branch, sodium, two material properties in UnityPerMaterial), new `HlFacade.hlsl`
- `unity/Assets/Hardlight/Runtime/DistrictView.cs`: `BuildMaterials` sets the facade; one line in `Recolour` re-applies it on a look flip (slightly outside "BuildMaterials only"; needed for `look facade off`), plus a `FacadeKindOf` helper
- `unity/Assets/Hardlight/Runtime/Dressing/{LookProfile,BuildingKind,HlDressing,HlDressing.Props}.cs`, new `SignWords.cs`
- Tests: new `HardlightBuildingsLookTests.cs` (15); `HardlightDayNightLookTests` (switch names), `HardlightDressingRuleTests` (roof prop in the kind's set; seed 42 signature re-pinned: colour only, the megacorp ad face is now megacorp cyan or magenta)

## Gates

- `unity recompile`: zero errors (shader: no errors, two old integer-divide warnings in `HlWindow`).
- EditMode: HardlightBuildingsLookTests 15/15; HardlightAmbience 17/17; HardlightBoards 44/44; HardlightDayNight 27/27; HardlightNeon 10/10; HardlightStateSkin 24/24; HlNeonMath 16/16; HardlightDressing 30/31 on the last run, the one failure the seed 42 signature (4532540.2 against 4532541.6, colour only), re-pinned after that run to the observed value. The re-pinned suite was not run again before the Editor closed: verifier, run `--filter HardlightDressing` once.
- Sim hash: `git diff 2cab12d4 -- unity/Assets/Hardlight/Sim unity/Assets/Core unity/Assets/Hardlight/Gen | sha1sum` = `da39a3ee5e6b4b0d3255bfef95601890afd80709` (empty) before and after.

## Captures (`art/hardlight/look/2026-11-18-buildings/`, seed 1234, level 1, freeze, HUD off)

- `before-*.png`: taken at the start, before any edit (day `look night 0`, night `look night 1`; chase and far views).
- `after-*.png`: the same views after. The camera settled differently after the restart, so for an exact same-camera A/B use `ab-off-*.png` (same session and camera as `after-*`, with `look facade off`, `signwords off`, `roofs off`, which is the old code path): `ab-off-day-far` vs `after-day-far`, `ab-off-night-far` vs `after-night-far`, `ab-off-state-dusk` vs `after-state-dusk` (civic street, `look night 0.6`, State tickers).

What I see: by day the walls are darker and dirtier and each kind reads by its windows; roofs show water towers, sign frames and parapets; shop neon carries Chinese and English (热汤面 HOT SOUP 24H, 虚拟逃脱); State banners carry red slogan tickers. The tickers and fascia text are still small at the far camera.

## Cost

No new material, texture set or draw call for facades (per-material float), one atlas (2048 x 1024 R8, about 2.7 MB with mips) in place of the 512 x 512 glyph atlas, State tickers are quads in the existing per-region neon and lit meshes, roofs keep one draw each. Fragment cost on walls: one extra fbm and two noises for grime plus the kind branch (uniform per material, so no divergence inside a draw). GPU time is unmeasured (no profiler run); measure on kr0's Mac with the Frame Debugger and Profiler at 1080p.

## Not done

- Item 4, wet street and sodium reflections on the ground: not built.
- Road ink dashes (playtest finding 8): they are the `DecalKind.Crack` decals in `HlDressing.Ground.cs` (`r < 70` band, three or four strokes each), not in my files. Change request for the file owner: halve them, for example `r < 58` for cracks (the patch and puddle bands stay as they are).
- Dev console: `look facadefade|sodium|roofvariety|grime <n>` are not routed (`DevConsole.Look`, not my file); `look facade|signwords|roofs on|off` already work through `LookProfile.Set`, and the dressing rebuilds itself for `signwords` and `roofs`.
- `design/prototypes/hardlight-tdd.md` not updated (not claimed). Proposed text: "District walls carry `_FacadeKind` per material (DistrictView, from BuildingKinds.Of) and draw kind facades from HlFacade.hlsl inside the HlWindow cell; sign text is set at start into one R8 atlas from an OS font (SignAtlas), falling back to English or to the radical glyphs."
- Mac and Windows: the atlas is untested off Linux (OpenGL Core here). The readback is checked in code with a marker glyph and flipped if upside down; if a Mac build shows no sign words, the cause is the font list (`SignAtlas.ZhFonts`).
- Uplink mast, raid start time, the empty rooftop and plaza planes: untouched.

## Proposed wording for the art director (not canon)

"Buildings: each kind reads at 40 m by its windows, trim and crown; by day the walls are stained and sooty, not pastel; signs carry real Chinglish lines set in engine (shops pink, cyan or warm; State slogans red; megacorp cyan and magenta); at night windows, shop neon and sodium lamps are the only saturated light."

## Round 1 fixes (reviewer `feedback/synthetic/2026-11-18-buildings-review-r1.md`, pass-with-fixes)

1. Clinic ribbon facade moire: paired 1.8 m panes with a 0.3 m mullion on a continuous sill and head band, soft pane edges (`max(fw * 2, 0.02)`), and pane frames that fade later than the fine lines. Re-captured `ab-off-state-dusk.png` against `after-state-dusk.png`: the panes read as windows again; there are still horizontal tone bands from the glass rows.
2. Words at street level: the lit sign on a shop's shutter (undercity shops only, `NeonAllowed`) now names the shop, framed, at full neon (crew tags elsewhere keep the radicals). Tickers are 4.4 to 6 m wide and up to 1.4 m tall. Close-up: `after-closeup-night.png` (shoulder camera) shows "虚拟逃脱 VR ESCAPE ROOM" on three shutters and the vertical sign.
3. Atlas fail-safe: glyphs are drawn with UI/Default (in this project's Always Included Shaders) with `_TextureSampleAdd (1,1,1,0)` instead of the font's own GUI/Text shader. If the flip marker or any placed entry comes back blank, the build returns null and the dressing keeps the radical glyphs. The chosen font and build time are logged once (`HLSIGNS atlas font Noto Sans CJK SC Bold (Chinese) in 28 to 79 ms` on this Linux PC). Still untested on Metal and DX11: needs a Mac and a Windows player smoke.
4. Readback goes into one `byte[]` (red byte of `GetRawTextureData`), slash and graffiti row write into it, `SetPixelData` builds the R8 texture: the two Color32 arrays are gone.
5. kr0 Noodle: the egg is dropped whenever the sign's neon is not brand pink, with or without a building key; on a shutter it also needs the building's own neon to be pink.
6. Tests: pinned word ids for fixed keys, two `Place` calls with seed 42 match (words, colours, positions), HlInkLit compiles without errors in the Editor (`ShaderUtil.ShaderHasError`) and takes `_FacadeKind`. The atlas tests still `Assume`-skip the upright check without a CJK font.
7. `design/prototypes/hardlight-tdd.md` is not updated (not claimed for this pass; wording above). The dev console now routes `look facadefade|sodium|roofvariety|grime <n>` (one line in `DevConsole.Look`).
8. `streak` in the megacorp branch is now `glint`.
