# Undercity look S5: kit shading

State: compiled and captured in Unity 6000.6.5f1 (batchmode PlayMode, Vulkan, a temporary harness that was not committed). Day and night stations, 1600x900.

## What changed
- `Ink/Shaders/InkNoise.hlsl`: `InkKitShade(...)`, procedural, world-space, no textures, no clock, one pass.
- `Shaders/HlInkLit.shader`: five properties (default 0) and a hook gated on vertex colour and the five floats; with all five at 0 nothing else changes.
- `Runtime/Dressing/Undercity/UndercityKitView.cs`: `KitMat()`, a copy of `litMat` with the floats on, for "kit near" and "kit far" only. Props, signs, decals and the skyline keep `litMat`. Static defaults `HlDressing.KitShadePalette|Grime|Streaks|Panels|Windows` (1 each).
- `Ink/Shaders/InkLit.shader` (voxel surface) is untouched: the brief named the wrong shader.
- One test line changed outside the claim: `HardlightUndercityKitViewTests.Damage_DropsExactlyThatChunksBuckets...` allowed +0 materials; the kit material is +1 by the lead's ruling, so it now allows +1.

## Material floats (0 off, 1 full; default 1 on kitMat, 0 on the shader)
`_KitPalette`: desaturate then tint gunmetal / concrete / ochre / rust by a smooth ~40 m position noise (rust is brown x 0.68, R:G 1.8; State red R:G over 30). Bright saturated colours (State red, pink, cyan, neon) are protected.
`_KitGrime`: two ink steps of soot in the first 6 m. `_KitStreaks`: vertical rain streaks on walls. `_KitPanels`: three value steps per 3 x 3.2 m panel.
`_KitWindows`: warm slots and a few sodium or white strips, 22% of cells at full night, steady, 2.4 HDR. Night = max(`_HlNightBlend`, `_HlNeon.x`); both 0 when unset.
Night captures: `LookProfile.SetNight(NightMode.On)` (what `look night on` does) plus `Shader.SetGlobalFloat("_HlNightBlend", 1)`, from the harness only.

## Captures
`day-*`, `night-*` for D1, D2, C1, 12; `compare-<feature>-off-vs-on-<D1|12>.jpg` (left off, right on) for palette, grime, streaks, panels; `compare-windows-off-vs-on-night-*`; `compare-all-off-vs-on-*` at the four stations; `motion-strip-12.jpg` (view moving 2.5 m per frame).

## Numbers
125 kit buildings, 383,627 kit triangles (unchanged; shader only). Editor UnityStats at the stations (draws / triangles, coarse, may lag a frame): D1 28 / 1,006, D2 3,279 / 1,069,955, C1 157 / 305,346, 12 8,882 / 1,671,818. No before run in the same harness; geometry is identical and the one structural change is one extra material. GPU ms not measured.

## What I saw, and what is left
- Day: greens and teals go gunmetal and grey, creams and terracotta go ochre and brown; no State red shift; crew cyan and purple neon trim and orange signs unchanged.
- Night: lit slots and white strips appear on walls, steady.
- Motion strip: world-space, so streaks and panels stay on the walls across the 3 frames; I saw no swimming at that scale, not a long-run test.
- Open: at D1 range a slot or strip can land on a kit sign board (white block over the sign); needs a vertex attribute or mask. Same ask for a true per-building tint and value: a vertex-colour alpha or uv1 per building id from UndercityKitView (for S6).
- Open: the ochre band is strong on some walls at 12 and C1; lower `_KitPalette` or the ochre chromaticity.
- Open: the 3.2 m window cells read big at street range.

## Shader looks
All the required captures (day, night, on/off, motion strip) are in FLAT, the shipped default. The hook sits before the `!cel && !flatLook` wash line and is not gated by the look, so it works in every look; its streaks and panels are hard-edged value steps, not wash. `litMat._Grime` is 0, so INK has no double grime.
Look comparison (evidence only, nothing ranked, default unchanged): `look-compare.jpg` rows FLAT, CEL ALL, INK; columns D1 day, D1 night, C1 day, C1 night, all with the kit floats on, same cameras. Single frames in `looks/`, plus `looks-PLAIN-CEL-D1-day.jpg` (PLAIN left, CEL right). Seen so far: the kit shading shows in every look, nothing breaks, actors unchanged; INK keeps its own wash blotches on top. No per-look gating was needed.

## Lead's pick (2026-11-23, from the FLAT captures)
Shipped defaults on `kitMat`: palette 0.85, grime 0.6, panels 0.5, streaks 0 (off), windows 0 (off).
- Palette and grime stay: greens and teals go gunmetal and grey, bases darken in crisp steps (compare-all-off-vs-on-C1, -D1).
- Streaks off: they read as soft wash blotches on the flat walls (compare-streaks-off-vs-on-12).
- Windows off: slots land on sign boards, awnings and thin parts (compare-windows-off-vs-on-night-D1). Redo with a wall mask in the night tuning pass after S3.
- The capture frames in this folder were shot with every float at 1, before this pick; the shipped values were not re-shot.
