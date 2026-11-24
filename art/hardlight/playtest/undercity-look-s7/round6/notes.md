# S7 round 6 part one (2026-11-24)

Play-camera frames (chase camera, mech in frame), day and night, `-before` (round 5) and `-after`: `05-market-street` (mech at (100, 205)), `05b-market-street` (150, 205), `25-hospital` (600, 21, 150, the tour's station 25), plus the hero-market pose. Numbers in `stats-r6.txt` (frustum draws, near LOD).

## Market street floor (view only, no collider; `UndercityPlan.Street.cs` `MarketFloor`, `UndercityDressing.cs` `GroundMark`)
Along the 80 x 20 m street, every 5 m: lane arrows in opposed pairs, hatched boxes with four sodium cones, drain grates at the stall edges, manholes, tyre-dark double lines, low crates (0.4 m), sodium-faded dashes, grey and dark patches; each stall gets a dirty-white bay outline. All flat or under 0.5 m, merged into region lit meshes (no new draw). Palette: dirty white, grey, gunmetal, faded sodium; no pink, cyan, lime or green.
Draws (day, 05b): 137 to 144; 05: 1147 (a before-frame outlier, the camera had not settled) to 117; night 05: 135 to 152. Triangles +1 to +8 percent.

## Hospital: lilac strips and the "+"
- Owner: not in S7's claim. The kit lot is `pack_12/Hospital_Cross_Tower_Main` (band 5, kit lot at (637, 128), y 20), drawn by `UndercityKitView.DrawKit`. Its GLB's LIT vertex colours (ASSET-102 `COLOR_0`, 14,190 vertices) are drawn raw: 8,492 are teal (hue 180), 2,962 blue-violet (hue 240, the "lilac strips"), 934 blue, 108 green, 1,694 orange. Only the glow faces (neon mesh) pass through `UndercityKitView.CivicGlow`, which already turns lilac and cyan to white and pink to red.
- Fix, for the owner of `UndercityKitView` (S5 kitMat / S1): run the lit colours of civic lots (`IsCivic`) through a civic tint (hues 150 to 300 to warm white or gunmetal) in `DrawKit` where `Copy(kitNear, ...)` is called. Or re-bake the GLB colours (ASSET-102). Not done here.
- In the station 25 frame the "+" reads as white strokes on the building top; no red-and-cyan "+" seen after the glow recolour.

## Tests
npm test pass; ViewTests 15/15, CollapseDressing 19/19, PropsGrounded 50/50; FloatLint red on 2 `kit near` pieces (not mine). No test pin moved.
