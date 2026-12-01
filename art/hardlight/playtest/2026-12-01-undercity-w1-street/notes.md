# w1-street: C2, C1, A1, A5 (seed 4242, night frames a2 a5 a6 c6 c7 c8 r1 r3 e1 e1b)

Files: UndercityPlan.cs, .Street.cs, .Roofs.cs, UndercityDressing.cs, HlDressing.Props.cs, BoardPalette.cs; tests HardlightUndercityW1StreetTests (new), ClutterCuts and Look tests re-pinned.

## C2 overhead
- HangLow 11 -> 12 (11 m clear), MarketLow 9.2 -> 10.5 (9.5 m clear), the 9.8 market floor removed (Street.cs HangLow/MarketLow, Span `lo`). Measured lowest string: 11.30 m clear street, 9.81 m clear market (seeds 4242, 7, 99).
- Density: string spacing 10 to 22 m of street (was 3 to 16), keeps lowered, LaneWireKeep 40 -> 25, spacing 14, second web cable 1 in 4. Overhead wires 201/185/195 per seed; at most 10 to 13 within 25 m of any one wire (cap test: 16). Swag lights 34/23/38 (were 52).
- Skipped swag/span with the cloth off now still takes its `last[key]` slot (critic note 4).
- Skybridge tubes: HlDressing.Props BuildBridges, Undercity only, start at y 24 (UcBridgeMinY), so none under 23 m.
- Roof frame panels: legs at least 8 m (FrameLegsMin) over their roof.
- State banners: 1 on seed 4242 still hangs.

## C1 wall projection (seed 4242, min bottom above floor / max proud)
Blade/SignBlade 8.00 / 1.20; BladeStack 8.00 / 1.20; Arrow 8.43 / 0.50; Grille 8.57 / 0.40; Mouth awning 3.00 / 0.28; kerb awning 4.13 / 0.28; Stall box 2.20 / 0.30, pill 2.36 / 0.30, round 2.20 / 0.25; StateNotice 2.20 / 0.08; lane-wall pieces below 8 m clamped to 0.30. Counters and piles (up to 2.0 m) are trampled like crates (existing hook), exempt. BladeLo 8, BladeHi 14, corner stacks start at 8 m (wall 12 m+).

## A1 cloth (ClothOn now true)
Procedural vertex-colour garments (shirt with sleeves, trousers with two legs, sheet with stripe, towel) with pegs, in faded grey, cream, ochre, dull blue, brick; weathered tarps (stain band, seam, patch, grommets); State banner red with white bands. Laundry/tarps only on slum side lanes (span under 15 m, not market, not fight lane), one per 40 m (6 laundry + 3 tarps over 3 seeds); roof laundry only between two kit roofs. Plaza sails stay off (SailsOn false), swag cloth off. No new meshes or textures, no Blender.
NOT verified by eye: no frame of the cloth could be captured (shared Editor queue and Temp overwrites); a2..e1 frames show no grey panel. Laundry on seed 4242 hangs at (236..247, 13 m, 154.5), tarps at (275..286, 15 m, 126.5) and (275..286, 15 m, 353.5): worth one look.

## A5 palette
BoardPalette: KrewPink/KrewCyan, IsKrewTone (pink 300-345 deg, cyan band), StateSafe, MegacorpMagenta (a64fd8, 49 deg off Krew pink), MegacorpHue (turns hue to 35+ deg off); Undercity AwnRed ink now State red b8283c. No State piece (StateNotice, StateRed) is pink or cyan; tests on the mapping. NOT done: the NIGHT MKT poster is canon commerce-atlas art (BoardRefs.CommerceTint, Billboards.Mesh), outside this task's files: A3 owner should route it through BoardPalette.MegacorpHue / StateSafe or retint.

## R2 follow-up
Mark.Arrow and Mark.Dashes random branches removed from the market floor, ground-marks and lane wall code (Patch, Oil, Manhole, hatch, grate, tyre, crates, bays, gutter, stencil stay).

## Draw calls and tris, k2 -> after (includes other builders' changes in the tree)
e1 372->330 / 605k->572k; e1b 368->318; r1 4611->3964 / 1.64M->1.46M; r3 5274->4361 / 2.40M->2.05M; c6 1826->1385; c7 5926->5319; c8 5492->4849; a2 5558->4839; a5 1773->1252; a6 1997->1439 (tris 730k->856k). CableLine pieces drawn 1118 -> 688, SignBlade 36 -> 31.

## Tests
W1StreetTests 17/17, ClutterCuts 10/10, GroundFix 6/6, KrewSigns 1/1. LookTests: Signs_AllThreeHeightBands (roof False on seeds 26, 27) fails identically with FrameLegsMin 1.5, so pre-existing; Look_UndercityOff... byte-equal (pre-existing, critic finding 2) and Band_ test (timeout) not mine; Overhead threshold re-pinned 24000 -> 9000 and Stacks 6000 -> 4500 for the new density.

## Fix pass (frames in ../2026-12-01-uc-fix-street/: a5 a6 a8 a9 c6 c7 r7 r1, night)
1. Stations a8 and a9 re-posed on the real cloth: a8 (260,4.55,388) pitch -50 under the laundry at (253..266, 14 m, z 381.5); a9 (147,4.55,84) pitch -20 down the open lane x 140-153 at the tarp (140..154, 15 m, z 59.5). Both now show cloth (laundry garments on two wires; the tarp as a tan sheet across the lane).
2. Civic recolour (UndercityKitView): the pink-red cap at 345 degrees removed (pink and pink-red up to 360 go State red), pale cyan and teal (150 to 205 degrees, from 0.08 saturation) go grey-white in CivicLit1 and CivicGlow; the authored map's hospital is a kit instance with no lot, so DrawKit now also takes a kit mesh named Hospital as civic (IsCivicMesh). Visible effect in a6: the hospital tower's top-left lit panel is now white. The pink board with a cyan cross on the pole in a6 did NOT change: it is not kit geometry, it is a Billboards/atlas picture (commerce or State cut), so it needs the ads owner (retint or route through BoardPalette.StateSafe / MegacorpHue). Tests: HardlightUndercityKitViewTests 12/12, plus Fix_CivicRecolour... in W1StreetTests.
3. Cloth: now hangs only over walkable side lanes (floor open to 4 m under the span and 5 m before and after, a wall at both ends, not a map edge), one row in three of a cloth lane, laundry 55% and tarp 45%, spacing 30 m; garments are 1.1 m tall at most and the clearance counts them (laundry lo = 12 + sag 0.3 + 1.1 + 0.2). Result on seed 4242: 3 pieces (tarp at 147,59 over an open lane; tarp at 278,252 and laundry at 260,381 in two 12 m courts). The aim of 8 to 14 is not reachable under the 11 m clearance: probes show the slum walls stand only 1 to 4 m above the 11 m reference level (13 to 15 m tall), and a string needs a wall voxel to tie to at 13.6 m or more. Options for kr0: allow cloth at 9.5 m clear (market rule), raise the slum walls, or tie cloth to poles.
4. Float lint: the halo of a roof frame sat 0.15 m off its panel, so with the 8 m legs it floated past the 1.2 m halo reach; it now sits 0.05 m off the panel and the lint welds it to the panel and its legs. HardlightFloatLintTests now reports only the 2 kit near pieces that were red before wave 1 (kit lod (230.9, 43.5, 127.2) and (65.1, 53.5, 128.8)).
Tests: W1StreetTests 19/19, ClutterCuts 10/10, KitViewTests 12/12, FloatLint red only on the 2 older kit pieces.
