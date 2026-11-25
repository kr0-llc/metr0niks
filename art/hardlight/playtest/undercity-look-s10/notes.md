# Undercity look S10 (branch uclook-s10): podium, night light, red wash to the hologram

View only. No Sim/, Net/, map, collision, camera, ProjectSettings. New: `UndercityGround.cs` (pure plan), `UndercityGround.View.cs` (region meshes, boot), `HardlightUndercityGroundTests`. Edited: `HlNightPools` (static `Extra` wet sources, `ExtraVersion`; merged with the focus/kerb-map version of main).
The string thinning and the asphalt marks were dropped by the lead.

## What was added
1. Podium (stations 24, 25): 16 m joint lattice, drains, stain patches (lighter and darker grey slab), red walk bands every 56 m with white edge lines and chevrons pointing east, dashed white lines, red and white hazard wedges and rings round the terminal, up to 6 State emblems (ring, inner ring, eye), on bare slab only. On walls that face the slab: low light strips, red State banners, notice boards, lit windows (sodium and warm white). Marks lie 2 to 5 cm over the slab.
2. Night light: additive pools (NeonHalo, one mesh per 256 m of x, off by day) cold white and red on the podium, sodium on open slum asphalt; extra wet-street sources through `HlNightPools.Extra` (so they follow the focus system).
3. Red wash: red ground pools every 12 m along z 205 (x 24..250) and z 262 (x 250..podium), strength and radius growing with x (`RedGrow`, 0.25 to 1), red wall washes on the first wall each side, red on deck undersides; where the route crosses a deck or lip the pool lies on that floor.

## Honest read of the afters (sheets: sheet-stations-1/2.jpg, sheet-hologram.jpg; before = current main, same session)
- Podium day and night: it no longer reads as an empty plane. Grid, bands, emblem and hatching read from the chase camera. It is loud: the red band is saturated and the emblem sits under the mech at 24. The slab outside the marks is still dark and empty at night; only the marks and a few pools read, the wide floor itself does not light up.
- Defect: 25 night has a blown white hot spot where a cold-white pool meets a white dash line. Strength 0.62 is too hot; lower it.
- Stations 01, 06, 20 night: a mild lift (sodium pools, warm). Better than before but still mostly the mech plus existing neon; do not call it solved.
- Red cue: grows from faint (H-01) to clear (H-03, H-04 under the deck, H-05, H-06). H-01 and H-02 still read mostly warm brown, not red.
- Fixtures on walls (W-01..W-03 night frames): banners, boards, strips and windows read; the white windows are bright blocks.
- The seed was not the same between the before and after runs: the string lights differ between them (more strings in some befores), and draw counts are noisy (about plus or minus 15).
- The green kit building near 24 and 25 is not mine.

## Draws (night, before = layer off, after = layer on; noise about +-15)
24: 726 to 717, 25: 703 to 700, 01: 442 to 437, 06: 479 to 479, 20: 417 to 408; H-01..H-06: 583/573, 513/506, 639/656, 3864/3872, 390/387, 432/427. The layer is at most 3 meshes per 256 m cell (lit, glow, pool).

## Tests
Unity: GroundTests 9/9, GroundFixTests 6/6, NightTests 16/16, ViewTests 15/15, PropsGrounded 50/50, FloatingProps 7/7, DressingRuleTests 31/31, HlNeonMathTests 16/16, LookTests 1 failed of 22 (the known `Signs_AllThreeHeightBandsOnEverySeed`). No pin moved.
