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

## Night pass (windows, wall mask, State windows)
Captures in `night/` (S3's night merged in a local test branch, not committed): `night-D1|D2|C1|12`, `close-sign`, `close-awning`, `street-A|B` (slots on a big wall), `night-hospital-25|25b`, `night-station-24`, `motion-strip-night-12`, `compare-windows-off-vs-on-D1|C1` (the pair frames differ in haze/rain timing, so weak evidence; the street frames show the slots clearly).
- Wall mask: UndercityKitView.FindWalls (connected coplanar vertical faces, >=12 m2, >=3 m each way, >=50% of their rectangle) sets vertex alpha 1; uv0 carries the face's bay and floor coordinates (whole numbers at the cell edges). Signs, awnings and the lamp arm took no slot in `close-sign`, `close-awning`.
- ~30% of cells lit at full night, sodium / tungsten / white / teal, strips 7% of cells. `KitShadeWindows` = 1.
- State and civic windows: HlInkLit `_StateWindows` (default 1) turns the pink and cyan lit-window accents of facade kinds 2 to 5 (clinic, transit, State annex, megacorp) into warm white and white; scoped by facade kind, so it applies wherever those kinds are used (any district), and noodle (1), the old cell (0), the Foundry hall (6) and the kit neon are unchanged. Not seen in a capture: the hospital and station frames are too far to read windows.
- Seen: the hospital's cyan cross and strips (night-hospital-25) come from the kit neon mesh (glow faces), not from windows; that is S8 or kit-data territory. The plaza paving reads flat brown in `night-station-24` / `night-hospital-25` (not from S5).
- S4 ring towers: `UndercitySkyline.cs` draws them with `litMat` and has no wall flag or bay uvs; lit windows there need S4's file to build the same two channels (or a ring-specific window path). Not done.
- Windows at 10 m look large and slanted on oblique walls at street-A; at C1 and 12 they read as rows.
- Tests: HardlightUndercityKitViewTests and HardlightDayNightLookTests passed; HardlightBuildingsLookTests failed one: `Roofs_EachRoofIsStillOneObject` (10 expected, 6 found), a roof-merge test I did not touch; not checked on main.

## Night round 2
Frames `night/r2-*.jpg` (street-A, street-B, night-C1, megablock-a, megablock-b, hospital, ring-south, ring-east).
- Panes: 1.2 x 1.6 m with a mullion, rows of exactly 3.5 m from the face's foot (uv0.y), columns along the face tangent (uv0.x, bays of about 2 m), alpha = floors / 128; 38% lit, tall faces (8+ floors) get strip rows; the lit pane is computed before the see-through fade and exempt from it.
- Seen: at mid range (street-B, megablock-a, ring) panes are crisp rectangles in floor rows. NOT FIXED: street-A (a wall a few metres from the lens) still shows grainy white speckle inside the panes. Pattern looks like the 4x4 Bayer stipple, so something other than the colour-pass clip still stipples there; suspects: the depth prepass hole (HlClipDepth) feeding the outline pass, or the HlBayer clip in the neon/halo passes. The exemption in the colour pass did not clear it. Needs one experiment (disable HlClipDepth for window pixels, or look at the outline pass) on a free token.
- Ring (ring-south, ring-east): sodium and warm white rows on the far towers (`ringMat`, `_KitWindowStyle` 1, 14% lit); at the south frame the dots are dense and a little grainy at 100+ m; no pink, lilac or cyan dots seen.
- Civic glow: CivicGlow (cyan and lilac to white, pink to State red, amber kept) for podium-band (5) and hospital lots, in the kit neon copy. The hospital frame did not frame the cross (camera inside podium geometry), so it is NOT confirmed on a capture.
- Tests: KitView 9/9, DayNightLook 22/22, UndercityHaze 9/9, Outskirts 13/13 pass; two new EditMode tests (FindWalls, CivicGlow). KitView material test now allows +2 (kit and ring materials).

## Night round 3 (speckle, street level, megablock glow)
- Speckle cause (found by diagnostic frames: it stayed with the see-through fade off and `_SeeThrough` 0, so it was never the stipple): my per-face hash seed used the wall's plane coordinate (`ws.x` or `ws.z`), which is not constant on a wall off the axes, so the on/off hash changed per pixel. The seed is now the normal and floor count (constant per face). Frames `night/r3-street-A-after.jpg`, `r3-slum-after.jpg`: flat solid panes.
- Street level (`_KitGround`, default 1 via `KitShadeGround`): darker plinth to 1.4 m, dark glass panes (55% of cells) and door slots (12% of ground-floor cells) on the wall's bay grid within 12 m, panel steps +70% near the ground, lit ground-floor windows and lit door slits at night. `night/r3-compare-lane.jpg` and `r3-compare-east.jpg` (left before = `_KitGround` 0, right after) at the hero poses (mech (47,3,142) looking +z, (440,4,300) looking +x, chase-style camera). Seen: lane and megablock walls now read as storeys of dark panes; the plinth is subtle.
- Megablock glow: `IsCivic` now covers bands 4 and 5, any megablock shape and the hospital, so their kit glow faces go white, red or sodium (CivicGlow). The east megablock's pale cyan panes were my own teal windows; teal is gone (pale tungsten), no cyan in `r3-compare-east`. The vertical yellow strip on the tank at the east pose is sodium kit glow.
- Hospital (`r3-hospital-1`): the cross is white, not cyan; the lilac strips at the floors and the red-and-cyan "+" sign in the plaza are dressing (UndercityDressing), not kit glow, so they are unchanged. Red on white is not achieved: the kit's cross face is white or cyan in the data, so it goes white.
- Tests: HardlightDayNightLookTests 22/22 passed on this state; HardlightUndercityKitViewTests was not run after these edits (the slot queue held it past the token); round 2 passed.

## Round 4 (Undercity palette, street stipple, lane walls)
- Voxel columns: `BoardPalette.UndercityRole` (view only, set by DistrictView.Init for an Undercity level, `UndercityRecolour` is the A/B) makes Transit and Megacorp blocks gunmetal, concrete and dark blue-grey, AwnTeal/Glass/Slate/Indigo grey, NeonPink sodium, NeonCyan and WinCyan warm white, Magenta red; PadPaint and Holo unchanged. `night/r4-compare-avenue-up.jpg` (before, after): the teal megablock faces are gone. The purple pane's source (`Ink.Magenta`) was not confirmed by a hide shot; it now maps to red if it is that.
- Street stipple: `HlInkLit` no longer clips upward faces below y 1.6 (colour, DepthOnly and DepthNormals passes). I could NOT reproduce the street loss at the market pose with the HlInkLit street (`r4-compare-market-stipple.jpg` before and after look alike); S3's finding is the NeonHalo pools (`HlNeonHalo.shader` calls HlClipColour), which is not HlInkLit: it needs the same exemption there (owner: whoever holds HlNeonHalo.shader).
- Lane walls: the lane's walls are kit meshes. FindWalls found almost no wall (21 of 6621 vertices) because its thresholds were too strict for these meshes (relief splits the faces). Now 8 m2, 2.5 m, 30% fill, 12 degrees, 0.3 m: 15462 of 791449 vertices flagged and the lane walls carry dark navy panes with light sills and a darker plinth (`r4-compare-lane.jpg`). Panes are navy glass (not a darkened wall colour) so they read on dark walls at night. Voxel walls get the same grid on world bays (`InkWallGrid`, `_KitGround` on the district materials).
- Palette: the remap is more neutral (gunmetal near neutral, pale ochre), `KitShadePalette` 0.95, because S3's night grade tips cool tones green. The lane walls still read olive-green in `r4-compare-lane.jpg`: that is mostly the night grade on a neutral grey; I did not touch the grade.
- Teal crate in the hero lane frame: not in my frames (mech and props differ); not traced.
- Tests: KitView 10/10, DayNightLook 22/22, BuildingsLook 17/17, UndercityNight 12/12 pass; shader and C# compile in all capture runs.

## Round 5 (Krew check, pane size, lime)
- Krew check (`night/r5-krew-*`, `UndercityRecolour` on and off): the recolour only touches the Undercity's baked columns (the map uses AwnTeal only among the roles it changes) and the kit-building material. Spliced relay (3 spliced, `r5-krew-a-relay-*`): the cyan ring and beacon are unchanged. Mech beside a megablock wall: pink unchanged. Netsight: cyan grid and pink pad marks unchanged. Krew sign (`c-crew-sign`): 38 Crew pieces exist, the first at (285.8, 7.1, 45.4); my frame shows only orange there, so no Krew sign was framed. The Uplink "taken" state is a map-screen state (CityMapScreen), not a world surface; not shot. No Krew thing was caught; no new exemption or test was needed beyond `UndercityRole` leaving PadPaint and Holo alone.
- Pane size: the huge white panel at the far right of the lane frame was my pane on a 200%-scaled lot: bays and floors were in unscaled mesh metres. Now in world metres (lot scale from the instance matrix), so a pane is 1.2 x 1.6 m everywhere. Colour mix about 50% warm yellow, 35% sodium, 15% white (the white lower, so it does not clip), emission 1.9. Frames `r5-pane-fix-lane|east|east-low`.
- Lime: the kit's lime strips on slum and megablock towers (neon mesh, colour (0.47, 0.89, 0.04), vertex colour `b6f23a` in `UndercityHousingView.NeonHex`) passed CivicGlow unchanged on civic lots. CivicGlow now works by hue: lime, green, teal, cyan and blue go white, pink and magenta go State red, lilac white, amber and red stay. `r5-compare-C1-high-day-before-after.jpg` and `...-night-...`: the lime strips are white. Some pale blue tower tops at the far edge of C1 remain (not traced).
- Play-camera frames (chase-style, mech in frame): `r5-play-camera-night.jpg`.
- Tests: KitView 10/10, DayNightLook 22/22, BuildingsLook 17/17, UndercityNight 12/12 pass on the final state.

## Round 6 (Krew signs by data, neutral asphalt)
- Krew signs by data: a Krew sign is a `UcPiece` with `Colour == UcColour.Crew` (plan, hex `ff4f9a`) or an old shop neon Item tinted Crew by `TintOld` (at most one per 48 m block). On current main the plan places 18 Crew pieces (the 38 counted earlier was before S6's map): SignBlade, SignBladeStack, SignArrow, SignGrille and Puddle (their light pool), all `ff4f9a`. ShopGlow acts on kit glow faces only and UndercityRole on voxel roles and kit walls, so neither touches them. Permanent test `HardlightUndercityKrewSignsTests` builds the Undercity dressing and asserts every Crew piece is the Krew pink, every other old-sign tint is a shop colour (no cyan, lime or violet), and the Krew pink is in the drawn neon mesh. It passes. Frame `night/r6-krew-sign-near.jpg`: the nearest lit Krew sign (a vertical sign at (285, 10, 324)) is hot pink.
- Asphalt: `BoardPalette.UndercityRole` now sets the Undercity's Street to `4a4d52` and Deck to `505358` (`UndercityNeutralStreet` is the A/B; other districts keep `4a4656`). `night/r6-st05-day-before-after.jpg`, `r6-st05-night-before-after.jpg` (station 05, chase camera): day is neutral grey with a cool cast, no violet; night unchanged in feel. The square in that frame has no S7 ground marks to judge, so their contrast on the new grey was not checked. `HlLook.FlatShadowTint` (S3) leans blue (blue channel 1.3 x the shadow share), which still tints the street's shadow step cool; if that reads violet it needs a lower blue gain there.
- Tests: KitView 11/11, KrewSigns 1/1, DayNightLook 22/22, BuildingsLook 17/17, UndercityNight 12/12, Outskirts 13/13.

## Round 7 (asphalt: neutral by day, blue-grey at night)
Mean RGB of a bare road patch (a fixed 220 x 80 px box, lower middle of the 1600 x 900 chase-camera frame; JPEG so a few counts of error), before then after:
| Frame | Before | After |
| --- | --- | --- |
| st05 day (lit road) | (64, 67, 74) | (64, 67, 74) unchanged: b/r 1.16, a slight cool cast |
| st02 day (in shadow) | (37, 39, 55) | (37, 39, 48) |
| st05 night | (34, 40, 40) green lean | (35, 37, 45) |
| st02 night | (27, 31, 37) | (28, 30, 41) |
- Day: the lit road was already neutral grey (`4a4d52`); the violet S3 saw is the flat look's shadow step: `HlLook.FlatShadowTint` has blue at 1.3 times the share. In the Undercity by day the shadow's blue is now 1.08 times red (HlLook, `flatUc`; the night teal fill takes over as the night comes in; other districts keep 1.3).
- Night: S3's grade leans the road green, so `HlInkLit` multiplies the Undercity street's albedo (only on materials with `_KitGround`, street faces) by (1.0, 0.9, 1.15) scaled by the night blend; `_HlStreetNightTint` (w 1) is a dev knob for other values; day untouched. Result: red lowest, blue above green.
- Frames: `night/r7-st02-night-before-after.jpg`, `r7-st05-day-before-after.jpg`, `r7-st05-night-before-after.jpg`, `r7-st02-day-before-after.jpg` (chase camera, mech in frame). S7's puddle patches and dashes still read on the night road.
- Tests: KitView 11/11, KrewSigns 1/1, DayNightLook 22/22, BuildingsLook 17/17, UndercityNight 12/12, Outskirts 13/13, ThrowFeel 23/23.

## Hospital tint
`UndercityKitView.CivicLit1` (and `CivicLitTint`, the A/B): on `IsCivic` lots DrawKit copies the near and far material through it, so the lit vertex colours that are teal, blue, violet or green (hue 65 to 345, saturation over 0.3) go to a grey-white at half their peak, pink and magenta to State red, greys, warm whites and amber stay; the wall flag in alpha is kept. Frames in `hospital/` (left before, right after): `st25-*`, `hospital-plaza-*`, `hospital-close-*`, day and night. Seen: the change is small at these cameras: the hospital's strips and cross already read white and the walls tan by day in both; the teal, blue and violet vertices are mostly the dark glass and window faces, which now sit grey-white instead of tinted. The red-and-cyan "+" sign in the plaza (left of the hospital) is dressing, not kit, and is unchanged.
