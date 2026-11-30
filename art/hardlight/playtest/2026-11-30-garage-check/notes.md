# Garage cyan Breaker check (2026-11-30)

**Question:** `2026-11-30-district1/garage-cta.jpg` shows the Breaker on the garage platform as a flat cyan figure. Real bug?

**Answer: not a game bug. It is an Editor capture artefact.** Unity's async shader compilation (`EditorSettings.asyncShaderCompilation`, on) draws an object with a flat cyan placeholder shader while its variant compiles. The capture caught the mech's HlInkLit variant mid-compile. Player builds never draw the placeholder.

Evidence (Editor play mode, main at 3133de422, 1920x1080, audio muted):

- `01-garage-first-visit.jpg`, `02-shotgun-preview.jpg` (140 scrap, shotgun previewed, the bad capture's exact state), `03-after-cache-evictions.jpg` (13 builds through the 6-mech cache), `04-f1-primitives.jpg` (F1, Tripo off), `05-powers-tab.jpg`: no cyan on the mech in any of them. A turntable sweep (7 yaws) and a city-map round trip with 5-frame bursts gave the same result (cyan share on the mech 0.7 to 1.5%; the bad capture has 18.5%).
- `garage-cta-hover.jpg` from the same session is normal, so the cyan lasted only a moment.
- `06-repro-shader-compiling-placeholder.jpg`: I forced HlInkLit to reimport (a comment appended, then reverted) and captured at once. The mech's parts show the same flat cyan placeholder while it compiles.
- `07-after-compile-settled.jpg`: once compiling finished, the normal pink-slate look returned.

Suspects ruled out: GarageStage, GarageBayPlate, the `_SeeThrough` knob (0 on Tripo and garage materials), F1, Netsight (paints crew pink), GarageMech cache eviction, GarageFx preview beats, HlCrewPool.

For future captures: wait until `ShaderUtil.anythingCompiling` is false before you shoot.
