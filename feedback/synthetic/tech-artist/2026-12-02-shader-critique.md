# Shader look critique and pass, Undercity and Hardlight (2026-12-02)

Asked by kr0 (desk reply on reports cae6afa0 and 13cc2d90): critique and pass of the shader look. The report screenshots are pink-washed by the feedback tool, so every frame below is my own capture (UndercityCritiqueCapture, pinned seed 4242, Shoulder lens, 1920x1080) in `art-shader-capture/before`, `after` (first pass) and `after2` (final). Stations: r1, r2, r3, a2, a3, e1, c8, t0 at night; r1 and t0 by day. Garage, city map, Foundry raid and the gameplay Top-down lens were NOT captured (see Open).

## Layer table (canon: art/style/hardlight-ink.md, art/bible.md)

| Layer | Canon | Game (before) | Verdict |
| --- | --- | --- | --- |
| Line | black ink, thicker on silhouettes | present on buildings and mech, confident | ok |
| Tone | two bands, wash bloom | two bands read; lamp pools have stepped wash edges | ok |
| Texture | hatching in shadow | not visible at game camera in any frame | gap, low value |
| Paper | cream grain, vignette | night frames have almost none (paperTint 0.04) | by design at night |
| Colour | night = muted indigo `#5a5f8a`, slate; neon the only saturated light | shadows and streets lean teal-green and brown (road reads olive-brown, buildings green) | wrong hue, fixed |
| Wet floor | "wet glossy streets", cold highlight `#8a94a3` | only source lobes and puddle darkening (0.84); a lit shop front and the far road throw nothing back, the street reads matte | main gap, fixed |
| Rim | crew rim cyan | rim is pilot colour only (pink), no cool edge against warm street | gap, fixed |
| Fog/depth | layered blue haze | far street fades fine; haze is sodium-brown (Haze 0.34,0.28,0.17) | ok, a later option |
| Sky | indigo night, neon only saturated | flat navy with scanline bars; day sky pale and fine | ok |
| Consistency | one look across props, mech, UI-3D | Undercity night is the most developed; day street is flat grey (r1 day) | see ranked list |

## Ranked findings (look bought per cost)

1. Wet street does not read wet (HlInkLit.shader wet block, `c *= lerp(1, 0.84, puddle)` and source lobes only). No sky-sheen, so with rain gone the streets read as dry matte asphalt. Fix: grazing-angle cold sheen (Fresnel on view elevation), puddle darkening 0.84 to 0.74. Cost: about 12 ALU on up-facing world surfaces within 135 m, no pass, no variant. Risk: low; gated by `look wetsheen`.
2. Night shadow tint is teal, canon is indigo (HlLook.UndercityNight.ShadowTint 0.30,0.42,0.52). Fix: times (1.03,0.90,1.12) weighted by night depth, so the road and walls lean slate-indigo. Cost 0. Risk: low; `look indigo off` is the old teal.
3. Mech has no cool edge (HlInkLit `_SkinRim` block). Fix: one hard cyan step at the silhouette at night, crew skins only (`_SkinLight.a`), never the government orb that shares `_SkinRim`. Cost 2 ALU. Risk: low; `look rimcyan`. The effect is subtle on pink-heavy mechs (visible on gun arms and the limb edges).
4. Day street is flat mid-grey with no value structure (r1 day): same two-band wash, no sheen at all, paper show-through weak. Proposed, not built: day grade lift of the shadow tint toward the paper cream, +0.05 lift in `HlLook.Day.Grade.w`. Cost 0.
5. Lit shop fronts and big windows do not reflect on the road (r1 night). Proposed: feed lit-window runs as wet sources (HlNightPools sources list, 32 cap) with a long vertical smear. Cost: source cap pressure and 1 more lobe per source; needs a plan, not a constant tweak.
6. Hatching never shows at 4 px per metre (hatch density 1): consider halftone only in the TopDown lens. Not built.
7. Fog haze colour sodium-brown at distance warms the skyline; an indigo haze (0.20,0.22,0.34,0.26) would match "layered blue haze". Not built (needs far-skyline captures I did not take).

## Changes made (all behind `look wetsheen|indigo|rimcyan on|off`; `look new` on, `look old` off)

- `Shaders/HlInkLit.shader`: wet sheen block after `c += wetAdd * _HlWet.w`; puddle darkening `0.84 - 0.10 * _HlWetK.w`; new global `_HlRimCyan` and a cyan outer rim step (smoothstep 0.78 to 0.84, 0.6) for crew skins at night.
- `Runtime/Feel/HlNightPools.cs`: `WetSheenGain = 0.9` written to `_HlWetK.w`.
- `Runtime/Feel/HlLook.cs`: `IndigoShadow`, `UcIndigoShift`, `_HlRimCyan` global.
- `Runtime/Dressing/LookProfile.cs`: `WetSheen`, `Indigo`, `RimCyan` switches (Get, Set, SetAll).
- `Tests/HardlightShaderPassTests.cs`: 2 EditMode tests (switches, indigo rule).
- Sim/Core diff hash before and after: `da39a3ee5e6b4b0d3255bfef95601890afd80709` (empty diff, unchanged).

## Tests

HardlightShaderPassTests 2/2, HardlightDistrict1LookTests 8/8, HardlightDayNightLookTests 26/26, HardlightAmbienceLookTests 16/18: the 2 failures are `BoardPalette_*` (BoardPalette.cs, which this pass does not touch; the expected colours are stale), pre-existing. `unity recompile`: zero errors.

## Open

GPU ms unmeasured (no profiler capture; the added work is ALU only and no new pass). Garage, city map, Foundry raid, the gameplay Top-down lens and Foundry 2 were not captured, so the pass is verified on Undercity night only. Day is untouched. The strip of `look` night-only sheen also reaches Foundry streets that use the wet block (HlWet on), unseen.
