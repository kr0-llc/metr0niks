# Undercity look swarm, S3 Lighting and night (2026-11-23)

Branch `uclook-s3`. kr0 answered question 1 "yes": the Undercity plays at night in rain by default; `look night off` is the day switch; other districts keep their defaults. All captures are the FLAT look (the default), 1600 x 900, chase camera, stations from `undercity-tour-2026-11-23/tour-facts.md`, 40 frames plus 2.5 s of real time after placing the mech so the pools fade in. A temporary PlayMode harness (not committed) took them; `cam.Render()` into a 4x MSAA render texture.

## Captures and their tour "before"

| After (this folder) | Before (tour, same camera) |
| --- | --- |
| `B-01-insertion-street.jpg` | `../undercity-tour-2026-11-23/B-01-insertion-street.jpg` |
| `B-05-market-square.jpg` | `../undercity-tour-2026-11-23/B-05-market-square.jpg` |
| `B-17-overpass-deck.jpg` | `../undercity-tour-2026-11-23/B-17-overpass-deck.jpg` |
| `B-24-uplink-terminal.jpg` | `../undercity-tour-2026-11-23/B-24-uplink-terminal.jpg` |
| `C2-high-se.jpg` | `../undercity-tour-2026-11-23/C2-high-se.jpg` (the tour's C2 is day; its B night set has no C) |
| `fight-market-square.jpg` (readability frame) | `../undercity-tour-2026-11-23/B-05-market-square.jpg` (same street, no units) |

Mean luma (0 to 255, after): B-01 36.4, B-05 36.3, B-17 28.9, B-24 83.6, C2 38.5. The tour frames' luma was not measured.

## What changed

1. **Default.** `HlDayNight.TargetFor`: in a raid with the Undercity look on and `look night` at auto, the driver is 1 (full night) and the sim's blend is not read. `look night off` gives day, `look night 0.3` a fixed blend. Menus stay day. Sim untouched.
2. **Night key (`HlLook.UndercityNight`, blended in by `HlDayNight.Blend(t, foundry, undercity)`).** Other districts still end on `HlLook.Night`.
3. **The flat look has no board grade** (`_HlFlat.x` skips `_HlGrade`), so a dark night is the post Volume plus a LUT, not the old grade knobs. New `HlNeonMath.LutGradeUc` and `HlLut.Build(true, ...)`: compresses a pale surface to about half, lets full white through, teal shadows, sodium highlights, and holds crew pink, crew cyan, State red and the sodium and stall oranges at identity so signs, units and lit rooms stay the brightest things. The LUT is built in code (a 1024 x 32 RGBA32 strip, 128 KB at runtime, no asset).
4. **Pools.** New `HlNightPools` (Runtime/Feel): one mesh, one draw, soft additive ground quads under and in front of every lit sign and screen, in the sign's hue at full value (a pale sign pooled grey and went slate), one per 6 m cell, 1,510 quads (3,020 triangles) on the map. No lights, no shadows, no collision. The 12 spill lights keep their budget and take range x1.6 and intensity x1.5 in the Undercity at night. The 22-light budget is unchanged (12 spill, 6 pool, 4 lamps).
5. **Teal fill.** The flat look's shadow step tint (`_HlFlatShadow`) blends to teal (0.34, 0.50, 0.58 at the default shadow) as the night comes in, so a face away from the sodium key reads teal, not grey.
6. **Sky.** The painted skyline sinks with the lens in the Undercity like the Foundry's (`HlLook.UcSkyDrop`: from 20 m up, extra height over 420 m): C2's gap under the band is gone. The sky is now a dark indigo with a dim warm horizon.
7. **`_HlNightBlend`.** `Shader.SetGlobalFloat("_HlNightBlend", t)` in `HlLook.ApplyAt` (0 by day, 1 at full night, back to 0 on destroy). S5's reader is not on main, so no capture shows lit windows from it.

## Post volume values (read live, `HlLook.PostReport`, new)

| | Before (`look undercity off`, night on) | After (Undercity default) |
| --- | --- | --- |
| Bloom threshold / intensity / scatter / tint | 1.1 / 1.25 / 0.68 / d8d0ff | 1.35 / 1.9 / 0.70 / d8d0ff |
| Grade: post exposure (EV) / contrast / saturation | 0 / 20 / 0 (flat) | -0.7 / 26 / 0 |
| Colour filter, vignette | (0.99, 0.99, 1.0), 0.20 | unchanged |
| LUT contribution | 0.5 (neon LUT) | 0.85 (Undercity LUT) |
| Ambient | (0.26, 0.27, 0.42) | (0.05, 0.07, 0.12) |
| Key light | (0.70, 0.78, 1.00) x 0.55, moon blue | (1.00, 0.62, 0.30) x 0.90, sodium |
| Fog colour | (0.16, 0.16, 0.30) | (0.05, 0.08, 0.13) |
| Point lights on at B-01 | 22 | 22 |

Bloom threshold 1.35 is above a lit wall (albedo x 1.08 plus a pool, about 1.1 to 1.3), so only emissives (signs, lit rooms, lamp heads) bloom.

## Readability gate (fight frame)

Red units, the yellow tell lane and the pink mech all read at the chase camera in `fight-market-square.jpg`. What kept them readable: the exposure stays at -0.7 EV (a first try at -1.2 crushed the mech); the LUT holds pink, cyan and red at identity so the units are not squashed; mechs and enemies keep their thick actor line; the bloom threshold stays above the units' own colour. The HUD reticle and markers are not in this frame (render texture, no overlay UI): not verified at night. Pickups and relay sites: not in the frame, not verified.

## Cost

One extra draw (the pools mesh, 6,040 vertices), no new lights, no new textures, one runtime LUT of 128 KB. Draws and triangles per station were not re-measured: the profiler counters read 0 in batchmode (tour-facts.md says the same).

## Open items

- `_HlNightBlend` is set but nothing reads it on this branch; S5 reads it for lit windows. Not seen in a capture.
- **The podium** (B-24) is a flat cream slab that the LUT turns into brown mud; it needs S5's palette and S8's fortress, not more light.
- **The bare plane** left of C2 reads magenta-purple (the far ground in the fog colour plus the haze lobes); S4's ring and fog own it.
- Pools sit on the street under signs only; shop mouths keep S7's small puddles. A pool lands on a low roof when a sign faces one.
- Bloom is only read, not seen on a lit window yet (S5).
