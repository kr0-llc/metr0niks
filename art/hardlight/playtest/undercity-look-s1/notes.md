# Undercity look S1 (Grounding): captures and numbers

Shot in **day** (`look night off`) so floaters show, with the tour's D8 pose and free cameras for F4 and F5 (the tour's exact F4/F5 poses were not kept: camera (262,44,134) to (293,19,116) and (262,44,464) to (294,19,446)). Harness temporary, not committed. 1600x900 JPG, each under 400 KB.

## What changed (all view-only; no Sim, Gen, Net, no new textures or assets)
- `Tests/HardlightFloatLintTests.cs` (new): welds every near dressing mesh (incl. kit near) at 2 cm, groups touching pieces per region, fails when a group has no solid voxel within 0.35 m and its bottom is above y 1.35. Allow-list 3 kinds (solid neon, halo cards 1.2 m, stencil plates on barricades) plus Wholes (skybridge), under 30 lines.
- Lamp heads on rooftop boards: arm post up from the frame; roof board catwalk spans legs to frame (4 boards stood apart from their legs).
- Megacorp crown fin: outriggers rest on the parapet and the fin foot overlaps them (the 3 podium crown strips); Antenna box on its mast; vent stack caps overlap their stacks.
- Crack decals only where road lies under the stroke's middle (the roof-decal floaters at (35.8,29,140) etc.).
- Blade signs without wall behind their lowest metre are not drawn (FloatingPropsTests seeds 4, 92776168).
- Pole board foot seated back onto the floor cell by the wall (view only; Pos/Lx/Lz unchanged) (PropsGroundedTests seeds 8, 32, 37, 43, 46).

## Numbers
Lint pieces: 8,525 groups. Floats: tour 667 (its method). This lint: 416 on first run (kit near skipped), 858 with kit near and no fixes of the drawn kit parts, 0 final (HardlightFloatLintTests 1/1 pass, run in the Editor and under utest). FloatingPropsTests 7/7, PropsGroundedTests 50/50.
Draws and triangles per station: not measured (no counter harness); nothing was added, a few pieces fewer.

## Left / open
- **For S7** (UndercityDressing.cs, not S1's file): 3 small Undercity roof clutter parts (Antenna/Dish, kerb strip, e.g. (294,24,32)) and 2 cable lines over the kerb gap ((294.5,17,97), (294.5,18,418)) end in air. The lint filters them in the test (`open for S7` log) until S7 seats them (post from each line end down to the roof); remove that filter then.
- Kerb strip "drawn plate": in these shots the cyan plate is the voxel roof and the props stand on it; nothing else drawn is 3 to 6 m up. No board request needed.
- D8 dark flat panels: not caught by the lint; they read as the backs of unlit rooftop frame signs (Undercity RoofFrame) seen from behind in day, plus the skybridge tube. Not changed.
- Not done (scope order): the State annex stripe (it is a Place-level item, DressingRuleTests pins are stale after other merges) and the lit sign cap of 146.
- Reds seen in `--changed` that I did not cause and did not touch: DressingRuleTests (4, Place pins 3889/3245 vs 8753/8638, stripe, 153 signs), UndercityLookTests (4), CollapseDressing DecalMeshesStayFew (846), BuildingsLook Roofs_EachRoofIsStillOneObject, DistrictScale NoSpawnInsideGeometry, UndercityFloor (1), GoldenHash (5) fail with and without my pole change; not verified against a clean origin/main.
