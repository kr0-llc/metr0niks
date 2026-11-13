# Cyberpunk lighting inside the ink look (tech-artist review, 2026-11-13)

kr0 (2026-11-13): "Let's iterate on the new look. We want cyberpunk aesthetic and better more modern lighting."
Mode: review, read-only, no Editor (machine at its Editor limit). Code read on branch `ambience` in
`/home/kr0/Developer/Metr0niks-ambience` at `fefb3fa0` plus its uncommitted work; captures `art/hardlight/playtest/2026-11-13-ambience/01..06`
(no `r2-*` existed when I looked). Every GPU number below is an **estimate** for a GTX 1060 / RX 580 class card at 1080p,
not measured: the only measurement we have is the mob-perf run on an RTX 3090 (`research/2026-11-13-mob-performance.md`: CPU-bound,
2.5 ms empty frame, about 1 ms per megapixel of fixed full-screen work). Unity 6000.6.5f1, URP 17.6.0.
Sim hash rule: `git diff -- unity/Assets/Hardlight/Sim unity/Assets/Metr0niks/Sim | sha1sum` was `da39a3ee5e6b4b0d3255bfef95601890afd80709`
(empty diff) in this worktree and in the ambience worktree, before and after this review. No code touched.

## What "modern cyberpunk lighting" means here

Canon: `art/levels/megacity/canon/avenue-canyon-v4.jpg` (mid-value lavender-slate facades, pink and cyan neon bars and a cyan hologram
ring that glow softly into the haze, rain streaks, lamp heads, red lasers as light) and `black-market-street-v1.jpg` (neon signs that
throw coloured light onto the wall behind them, warm interiors spilling onto the crowd, sodium lamp pools). Style rules: `art/style/hardlight-ink.md`
Pillars and Night scenes ("neon and lasers are the only saturated light", indigo and slate washes, layered blue haze). So "modern" in our
ink means **light that lands**: neon that colours the surfaces around it in banded pools, glow that blooms into haze, and a grade that
keeps the base desaturated while every light source stays saturated. Not PBR gloss, not photo reflections, not dark-and-moody: canon
night facades are mid-value (around `#5a5f8a` to `#8a93a3`), so ink lines still read on them.

## Layer table (canon vs game, ambience captures 03-new and 05-new)

| Layer | Canon | Game today | Verdict |
| --- | --- | --- | --- |
| Line | dark ink over mid-value walls | reads well; JFA actor lines | keep |
| Tone | facades mid slate, neon pools on walls | facades two-band, some too light (03-new white block left of centre); no neon spill on walls or street | gap |
| Colour | saturated neon only, desaturated base | Volume `ColorAdjustments.saturation -18` (`HlLook.cs:72,119`) runs in post over everything, neon and bloom included | gap |
| Glow | soft bloom haze around every neon bar | signs bloom (`HlNeon` x3); windows (`HlInkLit.shader:210`, x1.0) do not reach the bloom threshold 1.0 (`HlLook.cs:188`), so they read as pastel paint chips | gap |
| Haze | neon-tinted haze in depth | sky lobes only (`HlInkOutline.shader:188,223`); fog is flat indigo Unity fog | gap |
| Street | rain-dark, faint streaked light | pale blue-grey, cracks and seams, no light from signs | gap |
| Motion | neon steady, holo rings | hum only (`HlNeon.shader:54`), no animated ads | gap (small) |

Facts read from the assets: the PC renderer is already **Forward+** (`unity/Assets/Settings/PC_Renderer.asset:56`, `m_RenderingMode: 2`;
`HlInkLit.shader:80` compiles `_CLUSTER_LIGHT_LOOP`), so many lights need no kr0 call. HDR on, grading LDR (`PC_RPAsset.asset:26,79`),
tonemapping None (`InkVolumeFactory.cs:34-35`). Light cookies and light layers supported (`PC_RPAsset.asset:75-76`), cookie atlas 2048.
SSAO is live, full resolution (`PC_Renderer.asset` SSAO block: `Downsample: 0`, intensity 0.4, radius 1.2) and already drives the v2 hatch
(`HlInkLit.shader:277-284`). The ink pass runs at `BeforeRenderingPostProcessing` (`InkOutlinePass.cs:45`) and reads colour, depth and
normals in one full-screen raster pass (`InkOutlinePass.cs:72-87`), so bloom sees the inked, graded frame: new screen-space effects should
live inside that pass, not as new passes. Lamps: 4 pooled unshadowed point lights (`HlWeather.cs:17-18,55-59`).

## Ranked techniques (look per cost)

1. **Grade so neon is the only saturated light, bloom tuned for ink.** Canon: base desaturated, neon full. Today: post saturation -18
   desaturates neon too (`HlLook.cs:119`); bloom threshold 1.0, intensity 1.25, scatter 0.5, white tint (`HlLook.cs:188`). Change: Volume
   saturation back to 0; do the base desaturation in the ink pass grade (`HlInkOutline.shader:200-204`) masked off where luminance > 1
   (HDR = emissive), so signs, lasers, windows and lobes keep full chroma; bloom threshold 1.1, scatter 0.65-0.7 (wider, softer haze like
   the canon halos), tint a pale lavender `#d8d0ff`, `highQualityFiltering` off. GPU ~0 (bloom already paid; a few ALU in the ink pass).
   CPU 0. Risk: wider scatter softens far ink lines near signs; cap intensity at 1.25. No asset change, no package.
2. **Window light per floor.** Canon: lit rooms in rows, warm. Today: 16% of windows lit at 1.0, random per cell (`HlInkLit.shader:209-210`).
   Change: hash on (floor row, run of 2-4 cells) so lit rooms come in runs per floor; 25-30% lit; emission 1.6-2.2 so they bloom; mostly
   tungsten `#ffd08a` and sodium, 1 in 12 pink or cyan; a slow per-room on/off every 20-90 s from `_Time`. GPU ~0 (ALU in an existing
   branch). Risk: busy facades at distance; keep the existing `fade` (line 181). No asset change.
3. **Neon sign spill lights (Forward+).** Canon: `black-market-street-v1.jpg`, every sign colours its wall. Today: none; only 4 sodium lamps.
   Change: one pooled point light per neon sign and halo, colour = sign colour, range 6-10 m, intensity ~2, unshadowed, the 16 nearest the
   camera re-picked every 0.5 s like `HlWeather` does; `HlInkLit`'s banded pool (`HlInkLit.shader:296-301`, two hard steps) already
   draws light as ink-wash bands. Exclude the `EnemyLayer` with rendering layers (light layers are on), so a pink sign never paints a
   government unit (the canon colour rule). GPU 0.2-0.4 ms (16 clustered lights, 1080p); CPU ~0.05 ms. Risk: too many pools flatten the
   two-band rule; cap 16, one band per light. No asset change.
4. **Neon-tinted haze in depth.** Canon: layered blue haze, pink and cyan glow in it. Today: Unity linear fog, flat indigo; lobes only on
   sky and skyline. Change: in the ink pass, mix `HlNeonLobes(uv)` into a depth and height fog term for geometry beyond ~60 m, plus a
   low ground haze; lamp and sign cones as additive unlit meshes in `HlWeather`'s emissive mesh (no depth write, so not outlined).
   GPU 0.05 ms (pass ALU) + 0.1-0.2 ms (cone overdraw). Risk: haze washes the far fight; keep it out of the first 40 m. No asset change.
5. **Rim light in crew colours on mechs.** Canon: crew mechs read by a pink or cyan accent from behind. Today: `_SkinRim` 0.9, a thin
   fresnel step at 0.62 and 0.82 (`HlInkLit.shader:306-311`, `TripoRig.cs:290`); in 03-new and 05-new it is barely visible. Change: widen the
   first step to 0.5 and weight it by an up-back virtual light so it sits on shoulders and backs; Rim 0.9 to 1.4 is `TripoRig.cs` (Hardlight
   lead): change request, not an edit. GPU ~0. Risk: rim on a government unit must stay off (it is per skin, fine).
6. **Wet street (`_HlWet`, behind a toggle).** Canon: avenue-canyon-v4 shows a rain-dark street with faint streaks, not a mirror. Change in
   the ink pass: for ground pixels (normals texture y > 0.8), mirror the world position about the ground height, project, take 3-4 taps
   smeared down-screen, keep only the HDR excess (`max(c - 1, 0)`) and the sky lobes, break it with the paper grain into vertical strokes,
   darken the street 10% when wet. GPU 0.15-0.3 ms. Risk: "never glossy 3D" (pillar 1): keep it streaked and faint; screen-space misses
   off-screen signs; with `NarrowGlobals` on (`InkOutlinePass.cs:83`) any new global texture must be declared with `UseGlobalTexture`.
7. **Holographic ads and animated signs.** Canon: avenue-canyon-v4 cyan ring hologram, `megacorp-ads-v1.jpg`, `billboards-v1.jpg`.
   Today: static glyph neon with hum. Change: a `_Scroll` and `_Scan` mode in `HlNeon` (glyph rows scroll, scanlines, a 1-frame glitch every
   few seconds), and a new `HlHolo` transparent shader for 2-3 hero holograms per district (needs `HlShaderRefs.Required` and the refs
   asset). GPU 0.1-0.3 ms (large transparent quads). Risk: `HlNeon` says "a slow hum, never a flicker" (`HlNeon.shader:2`): a glitch needs
   the art director's wording first; keep holograms out of the fight lane so they never read as a tell.
8. **Light cookies for shaped spill.** Change: spot lights with rectangle or louvre cookies for the biggest signs, cone cookies for lamps;
   `HlInkLit` needs `#pragma multi_compile_fragment _ _LIGHT_COOKIES` (variants x2). GPU +0.05 ms per cookie light on screen. Risk:
   low, but most of its look is already bought by item 3's banded pools; do it last.
9. **SSAO as hatch.** Already built (`HlInkLit.shader:277-284`). Change: SSAO `Downsample` on (half res); the hatch is coarse, so the look
   holds and it saves ~0.3-0.5 ms that pays for items 3-4. This edits `PC_Renderer.asset`: **kr0's yes**.
10. **HDR grading with a tonemapper and a teal/magenta LUT.** A `ColorLookup` override works in today's LDR mode with a LUT built in code
   (32-size strip, teal shadows, magenta mids, sodium highlights, contribution 0.4-0.6), GPU ~0; that part is cheap and could join round 1
   once item 1 lands. Switching `m_ColorGradingMode` to HDR and a Neutral tonemapper (so neon cores keep hue instead of clipping white) is
   a URP asset change: **kr0's yes**. Risk: the cream paper and canon hexes drift; an EditMode test checks `#ff4f9a`, `#38e1ff`, `#e0283c`
   come out within a hue tolerance of the LUT mapping.

Not recommended: real SSR or planar reflection cameras (a second scene render, CPU-bound already), raymarched volumetrics (no URP
built-in; a package or 1-2 ms), deferred (Forward+ already does many lights).

## Plan for the architect

Prerequisite: the ambience branch lands first (same files: `HlLook.cs`, `HlWeather.cs`). Sim untouched; record the Sim hash rule above.
Round 1, cheap wins, under 1.5 ms (items 1, 2, 3, 5, 10 LDR LUT; est. 0.3-0.5 ms):
- Claim `unity/Assets/Hardlight/Runtime/Feel/HlLook.cs` (bloom, Volume saturation 0, LUT override behind `LookProfile.Night`).
- Claim `unity/Assets/Hardlight/Shaders/HlInkOutline.shader` (emissive-masked grade) and `Shaders/HlInkLit.shader` (windows, rim shape).
- New `unity/Assets/Hardlight/Runtime/Feel/HlNeonSpill.cs` (16 pooled sign lights, enemy layer excluded) and `HlLut.cs` (LUT in code).
- Claim `Runtime/Feel/Tests/` for EditMode: LUT keeps canon hexes, spill pick count and range clamp, window lit ratio per floor.
- Change request to the Hardlight lead: `TripoRig.cs:290` Rim 0.9 to 1.4. Toggle all under `look neon on|off` for kr0's A/B.
Round 2, bigger pieces (items 4, 6, 7, 8; est. 0.5-1.0 ms more):
- `HlInkOutline.shader` + `Ink/Render/InkOutlinePass.cs` (neon haze, `_HlWet` streaks, declared globals); `HlWeather.cs` (cones).
- `Shaders/HlNeon.shader` scroll and scan mode; new `Shaders/HlHolo.shader` + `Runtime/HlShaderRefs.cs` + `Resources/HlShaderRefs.asset`.
- kr0 calls, asked once on the Review Desk: SSAO half-res in `PC_Renderer.asset`; HDR grading and Neutral tonemapping in `PC_RPAsset.asset`.
- Update `design/prototypes/hardlight-tdd.md` section 9 in the same commits; captures before/after at the 03 and 05 cameras on kr0's PC.

## Asset Store gaps (names only, for the store shortlist)

- Hologram and scanline shader samples for URP 17 (Render Graph era) to compare against `HlHolo`.
- Neon sign and ad artwork atlases (shapes, icons, non-text glyph panels) beyond our procedural glyphs.
- Light cookie textures: window blinds, louvres, sign rectangles, lamp cones.
- Rain splash and ripple flipbooks for the wet street.
- Colour grading LUT strips (teal/magenta night) as a starting point for `HlLut`.
- Low-cost fake volumetric cone meshes or light-shaft shaders (no raymarching).

## Open for kr0's PC

Every capture and GPU number above is unmeasured; a per-pass GPU profile (Frame Debugger / profiler GPU module) at 1080p on kr0's PC
is the first step of round 1. SSAO half-res and HDR grading wait for kr0's yes. The glitch wording for neon goes to the art director.
