# Undercity look S10 (branch uclook-s10): podium, night light, red wash to the hologram

View only. No Sim/, Net/, map, collision, camera, ProjectSettings. New: `UndercityGround.cs` (pure plan), `UndercityGround.View.cs` (region meshes, boot), `HardlightUndercityGroundTests`. Edited: `HlNightPools` (static `Extra` wet sources, `ExtraVersion`; merged with the focus/kerb-map version of main).
The string thinning and the asphalt marks were dropped by the lead.

## What was added
1. Podium (stations 24, 25): 16 m joint lattice, drains, stain patches (lighter and darker grey slab), red walk bands every 56 m with white edge lines and chevrons pointing east, dashed white lines, red and white hazard wedges and rings round the terminal, up to 6 State emblems (ring, inner ring, eye), on bare slab only. On walls that face the slab: low light strips, red State banners, notice boards, lit windows (sodium and warm white). Marks lie 2 to 5 cm over the slab.
2. Night light: additive pools (NeonHalo, one mesh per 256 m of x, off by day) cold white and red on the podium, sodium on open slum asphalt; extra wet-street sources through `HlNightPools.Extra` (so they follow the focus system).
3. Red wash: red ground pools every 12 m along z 205 (x 24..250) and z 262 (x 250..podium), strength and radius growing with x (`RedGrow`, 0.25 to 1), red wall washes on the first wall each side, red on deck undersides; where the route crosses a deck or lip the pool lies on that floor.

## Tuning round (lead review)
- Red wash under decks: pools on the ground at half the spacing and 0.7 of the radius, no wall (pillar) wash, deck underside at 0.05 x growth (a faint tint only). The growth curve is steeper (0.12 + 0.7 x), so H-04 is not weaker than H-03. Wall washes softened (0.06 + 0.34 x, smaller).
- Podium paint is darkened with the night level (the paint material scales to 0.5 at full night); ground tones (stains, joints, drains) are a separate unscaled mesh. Day red is a worn State red (c23a2c); emblem rings are thin (0.6 m red, 0.2 m white), eye smaller.
- Pools: cold white is now a blue-grey (0.6, 0.68, 0.8) at 0.14 to 0.16; crossings 0.16; red 0.34 to 0.42; extra low pools every 14 m either side of each walk band. No pool clips to white.
- Windows warm (f2b866, ffd9a0) and emission halved.
- Before and after frames: one session, fixed seed (draw counts now agree to within +6).

## Honest read of the afters (sheets: sheet-stations-1/2.jpg, sheet-hologram.jpg)
- H-04: ground pools with dark asphalt between, a faint red on a pillar foot; no flood. It reads about as strong as H-03. H-05: a red patch on the lip and a halftone red haze on the left remain (softer, still the largest red area before H-06). H-06 is the strongest and reads orange-red. H-01 and H-02 are faint, as asked.
- 24 and 25 night: no glare, no hot spot. The band is dark red paint, the emblem a dim stencil; the grid and stains read round the mech. But the white lines almost vanish at night and the pools are subtle; the slab is readable, not lit. It is the weakest result of the pass: if the lead wants more night presence, raise the paint scale (0.5) rather than the pools.
- By day the podium reads as a plaza with a stencilled emblem and a worn red band.
- 01, 06, 20 night are unchanged from the previous round (sodium pools, mild).

## Draws (night, layer off / on, same seed)
24: 725/731, 25: 697/703, 01: 436/436, 06: 478/478, 20: 421/418; H-01..H-06: 574/574, 514/514, 658/659, 3875/3882, 384/383, 421/421.

## Tests
GroundTests 9/9, GroundFixTests 6/6, NightTests 16/16, ViewTests 15/15, FloatingProps 7/7, DressingRuleTests 31/31, HlNeonMathTests 16/16, LookTests 1 failed of 22 (known `Signs_AllThreeHeightBandsOnEverySeed`), PropsGrounded 50/50. No pin moved.
