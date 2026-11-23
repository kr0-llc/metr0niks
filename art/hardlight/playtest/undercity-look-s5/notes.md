# Undercity look S5: kit shading (notes)

State: shader code written, NOT compiled, NOT captured. See "Not run" and "Board requests".

## What is in the branch
`Ink/Shaders/InkNoise.hlsl`: `InkKitShade(albedo, emis, ws, n, amt, windows, night, dist)`, procedural and world-space, no textures, no clock.
`Ink/Shaders/InkLit.shader` (Hardlight/Kit/InkLit, the voxel surface): calls it. Material floats, all default 0 (off, today's look):
`_KitPalette`, `_KitGrime`, `_KitStreaks`, `_KitPanels`, `_KitWindows` (0..1 each). Night: reads global `_HlNightBlend` (0 if unset) and
`_HlNeon.x` (HlLook's window schedule, which `look night on` already drives), whichever is larger. Emission is 2.4 HDR on lit slots only, so it blooms only
when the night blend is up. Palette: gunmetal, concrete, ochre, rust (rust = brown x 0.68, R:G about 1.8, far from State red R:G over 30), sodium, white. No pink or cyan.
Bright saturated colours (State red, crew pink, cyan, neon) are protected from the remap.

## Why the buildings do not change yet (needs the lead)
The 125 kit buildings are not drawn with Hardlight/Kit/InkLit. UndercityKitView buckets merge into HlDressing's region `lit` mesh, drawn with
`litMat` = `HlPalette.Lit` = Hardlight/InkLit (`Shaders/HlInkLit.shader`), which my brief says I must not touch, as is HlDressing.cs. My edit to both was
blocked, so I did not make it. For the effect to reach the buildings the lead needs:
1. `Shaders/HlInkLit.shader`: add the five properties and the CBUFFER half floats, `float _HlNightBlend;`, and in the fragment, right before
   `float w = InkFbm3(ws * _WashScale);`:
   `float3 kitEm = 0; if (_UseVertexColor > 0.5 && (_KitPalette+_KitGrime+_KitStreaks+_KitPanels+_KitWindows) > 0.001) InkKitShade(albedo, kitEm, ws, n, float4(_KitPalette,_KitGrime,_KitStreaks,_KitPanels), _KitWindows, max(_HlNightBlend, _HlNeon.x), distance(ws, _WorldSpaceCameraPos));`
   and `+ (winGlow + kitEm) * fogKeep` in the emission sum.
2. `Runtime/Dressing/HlDressing.cs` `Materials()`: `litMat.SetFloat("_KitPalette", 1f)` and the same for Grime, Streaks, Panels, Windows.
   Caveat: litMat is shared by all lit dressing (props, signs, decals). The hook gates on vertex colour and the protect mask keeps red, pink, cyan; a
   dedicated kit material for the buckets (view code, S1 or the lead) would avoid the spill onto props.
3. Per-building hash is a smooth ~40 m position noise, not a per-building id (the shader cannot know the building). A true per-building value needs a vertex
   attribute (the Bucket colour alpha or uv1) from UndercityKitView.

## Not run
No Unity Editor was started: the fresh worktree has no Library (a full import of 14k files with 5 of 6 Editor slots taken), so no shader compile, no
tests, no captures (D1, D2, C1, 12 by day and night, on/off comparison, 3-frame strip) and no draw or triangle counts. Cost estimate from the code only:
about 6 value-noise lookups and 4 hashes per pixel when all features are on, one pass, no new variants, no textures.
For night captures: `look night on` (sets _HlNeon.x), or `Shader.SetGlobalFloat("_HlNightBlend", 1)` from a capture-only script.
