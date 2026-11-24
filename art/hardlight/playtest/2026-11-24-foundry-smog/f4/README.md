# F4 smoke columns, under `look smog` only (2026-11-24)

Spec: `feedback/synthetic/tech-artist/2026-11-24-foundry-megafactory-look.md` P4 and the F4 row. Everything below applies only with `look smog on` (Foundry, off by default); smog off is today's mesh exactly (70 puffs, same sizes, same sources; a test pins it).

Method as `../README.md`: op 2 Convoy `convoy 4242`, chase pitch 5, photo mode, `look night off`, audio muted, god and freeze, 2560 x 1440, the same five stations and yaws, `HlGame.Instance.SetPaused(false)` before every shot (a temporary PlayMode harness in a clean pool project, not committed). The smoke clock ran 6 s before `freeze on`; frozen smoke still renders (its path is a function of the sim tick, so the staggered plume is intact). Before = the round-3 `../*-smog-on.png`. I read all five f4 PNGs: no menu, plumes visible, the walker at 60 m (red body, orange visor) and the drone at 100 m in 08 still readable. Round 1 of the capture (`flue albedo = stack smoke`) put a near-black star-shaped flue puff in the top-left of 05; the flue is now a lighter charcoal and smaller (Size1 12 to 9 m), and that round is not kept.

## Changes
- `FoundrySmoke.cs`: `Look(kind, mouthR, smog)`. Stack smoke Size 12 to 45 m (was 6 to 21), rise 140 (55), life 22 s (11), drift 260, spread 20. Vapour 0.9 to 2.3 of the lip radius (was 0.5 to 1.15), rise 140 (70), life 26 s (16), drift 280. Puffs a source under smog: vapour 16, smoke 20 (were 12, 14), so the longer plume stays continuous.
- 5 roof flues (new `SmokeKind.Flue`, `FoundrySmoke.Flues`): 4 hall roofs spread along x (every k-th hall) and the scale house, taken from the kit plan (`DistrictView.FoundryKitPlan.Buildings`). Mouth at roof height + 5 m, never under 20 m over the street; puffs 2.5 to 9 m, 9 each. The gantry crane is a hero on the far quay outside the grid, so it got no flue (open item).
- `MaxPuffs` 96 to 160. Smog on: 48 vapour + 40 smoke + 6 fume + 45 flue = 139 puffs (quality low about 70: 24 + 20 + 0 + 25). Smog off: 70.
- `HlSmoke.cs`: `Sync(..., smog, plan)` rebuilds the mesh when smog or the kit plan changes; smog off passes no plan, so today's mesh never rebuilds for it.
- `HlSmoke.shader`: the chimney ember shows by day at 0.96 (40 % of night's 2.4) under smog (it was 0.3), read from `_HlSmogSky`.
- `HlInkOutline.shader` sky pass: under smog only, world-fixed flat dark smog masses (fbm on azimuth and elevation, slow drift `_HlSkyT * 0.0025`, two flat bands) from elevation 10 degrees up, so the ochre horizon band is untouched.

## Frame cost
One mesh, one renderer, one material: still 2 draws (forward and depth-normals), no shadow caster. Puffs 70 to 139 (vertices 280 to 556, triangles 278 to 278x2). The sky roll adds three fbm taps in the sky branch only (no extra draw). GPU ms unmeasured; fill is the risk (45 m puffs, 22 s life) and was not profiled on the web build.

## Median luma (PIL, Rec.709, 640 x 360; sky = top 35 %). The mock is 0.181 (sky 0.180)
| Station | round 3 | F4 | sky r3 / F4 |
| --- | --- | --- | --- |
| 01 depot | 0.218 | 0.221 | 0.189 / 0.192 |
| 03 uplink west leg | 0.220 | 0.223 | 0.188 / 0.188 |
| 05 furnace gate | 0.223 | 0.219 | 0.188 / 0.190 |
| 07 north street | 0.223 | 0.226 | 0.192 / 0.192 |
| 08 readability | 0.214 | 0.214 | 0.185 / 0.173 |

## Verdict against `05-furnace-gate-after-2d-mock.jpg`
- **Plumes: yes.** The stack plume is now a 140 m column that bends over and fills the top-centre of 01, 03 and 07 and crosses the crane in 05; the roof flues give black-grey puffs over the halls (clearest in 08). In 08 the sky is no longer empty.
- **Day ember: too red.** At 40 % the chimney plume reads rust red-brown in 01, 03 and 07 (the Sodium ember on the charcoal). It is dramatic and it is near State red; if kr0 sees GovRed there, drop it to 0.6 in `HlSmoke.shader` (one number).
- **Smog roll: too faint.** It shows as soft dark ovals at the top right of 01 and 03 and a dark wash at the top right of 07 and 08, not the mock's "two large smoke masses behind the roofline". Medians barely moved (0.00 to 0.01). A stronger roll needs the mask threshold (0.50) and the 0.82 weight raised, or a bigger band; not done so as not to wash the sky.
- **Still short of the mock:** the mock's top third is smoke; here it is a column and a wash. More roll, a lower and wider roof plume near the furnace, and P3 molten glow (F3) are what is left. Readability holds: crew pink and cyan are the brightest colours, the State walker keeps its red and visor.
- **Not done:** quality low and night under smog unshot; GPU ms unmeasured; web build unchecked.
