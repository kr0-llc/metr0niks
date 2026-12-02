# Ads not rendered properly (kr0 report ee21e71c), district seed 4, mech (72, 427.3)

Station `r9b-insertion-ads` (shoulder, yaw 90; day and night) and `r9c-insertion-board-close` (free cam), appended to the harness Views list. Frames: `before/`, `after/`.

## What was wrong
The circled board is the route ad mast (UCCR screen look 14: pos 83.5, 14.5, 430.5, 3.6x5, face -x), a Hardlight/Screen panel. Dark ink lines (wall edges, floors, cables, the pole behind it) ran across its picture, so the face looked scribbled and see-through. The other boards, the atlas remap, UVs and aspect, wall stand-off and facing were checked and are fine (remap copy keeps mips, filter, wrap, sRGB; face is front-facing).

## Cause
`UndercityLandmark.Screens.cs` ScreenMaterial set `renderQueue = 3000`. URP's depth and depth-normals prepasses draw queues up to 2500 only, so the screen (which has both prepass passes) was never in the depth texture the ink outline reads. The outline saw what lies behind the screen and drew it over the picture.

## Fix
`Runtime/Dressing/Undercity/UndercityLandmark.Screens.cs` (ScreenQueue const, ScreenMaterial): queue 2450, after the opaque queue (a farther wall cannot paint over it), main pass still blends with no depth write. Also restored `_Mode 0`, which a trailing comment had swallowed (default was already 0, no change in look). Foundry untouched (Undercity landmark screens only).

## Test
`Tests/HardlightUndercityAdsRenderTests.cs`: queue within (2000, 2500], material uses it, remap keeps mips/filter/wrap/aniso/size/sRGB. 3/3 pass; HardlightHoloAdsTests 12/12, HardlightUndercityLandmarkTests 10/10.
