# Review: Cyberpunk lighting round 1 (branch neon, 0606e2f4..e5207e0b), reviewer, 2026-11-13, round 1

Read cold: diff, plan on BOARD.md, `HlNeonMath`/`HlNeonSpill`/`HlLut`, both shaders, the five capture pairs. No Unity run; `npm test` passes; Sim/Core hash is `da39a3ee` (empty). Volume asset hygiene is fine: `HlRunner.cs:141` uses a `CreateInstance` profile, so no asset is dirtied.

## Must-fix
1. **Plan deviation: the 18 dressing pool lights move to SpillLayer** (`HlNeonSpill.Relayer`, `HlNeonSpill.cs:88`). Plan item 6 says "Lamps stay on Default and are unchanged"; the Claims list `HlDressing` for a renderer bit only. Under neon, crew mechs and enemies lose the pink/cyan pool light they had (range 20, 2.4) on every sign. Neon off restores it, so the A/B is not a pure add. Tests (`Spill_MovesTheDressingPoolsToTheSpillLayerAndBack`) pin the move, not the plan. Hand back: either keep the pool lights on Default and accept the pink on enemies (plan said exclude only the new 16), or get kr0's yes and log a decision row. Also state in the BOARD note that mechs lose coloured street light, since this runs against "my mech's pink edge picks it out".
2. **Red wall at 03-on** (`s4-03-on`, far left): the pink sign on orange brick throws a saturated red wash over a whole wall. It reads government red, the colour that must mean "enemy" (GDD-D82 and hardlight-ink Pillars). Hand back: shift spill colour toward the sign's hue away from 350 degrees (or cut intensity on pink signs against warm albedo) and add a test that a pool on the brick albedo is not `HlPalette.IsGovernmentRed`.
3. **Unexplained warm cast on the crew mech** (`s4-07-on`, `s4-11-on`, `s4-03-on`: backpack/shoulder goes cream where `off` is dark). Nothing in the diff should light a mech warm (pool lights are off it, windows are not lights). Find it (bloom spread from the 1.6-2.2 windows at threshold 1.1, or a Default-layer lamp) before round 2. If bloom, it is a fun cost: the player mech loses its read.

## Should-fix
4. LUT test covers only the three canon hexes (`Lut_HoldsTheCanonHexes`). Enemies are shaded reds: the protect term needs sat 0.35+ and value 0.15+ (`HlNeonMath.Protect`), and magenta mids are +0.06R/-0.03G/+0.05B. Add a test over the government-red ramp (value 0.2 to 1.0, and after the 0.82 desaturation) that `IsGovernmentRed` still holds through `LutMap`.
5. Grade mask is `max(col)` over 0.9 to 1.1 on linear HDR. A lit white facade or a pool pixel (`l.color` carries intensity 3) can pass 0.9 and escape desaturation, so "emissive only" is not exact. Add a test or capture check that a key-lit facade stays under the knee.
6. Hot-pink windows, `s4-civic-on`: four adjacent pure-pink rooms at about full chroma, the same colour as crew pink and the pink HUD arrows. 1 run in 12 is allowed by the plan, but at 160 m fade and 4 rooms it reads as UI. Consider tinting accents toward magenta-violet (not ff4f9a) or capping the accent run length.
7. Haze: top-left tower in `s4-20-on` goes lavender from what looks like under 40 m. The plan criterion is "nothing within 40 m". The shader uses `cd0` (eye distance?); check it is linear depth, and add a capture or test at 40 m.
8. Rubble piles that land later keep Default only (HlDressing comment), so under neon they lose the pool lights while neon off lights them. Cosmetic but a mismatch between A and B.
9. Not pinned by the source-scan: `(h >> 16u) & 3u` sodium share, `(h >> 20u) & 1u` pink/cyan pick, `0x9E3779B9u` in `hr`. Two files could drift without a failing test.

## Nits
- BOARD plan item 4 still says seed from `District.Hash()`; the close note and code use `Raid.Seed` and `LevelNo`. Update item 4 so the plan matches.
- `HlNeonSpill.Relayer` iterates `IReadOnlyList<Light>` with `foreach`: boxes a `List<Light>.Enumerator` every 0.5 s. Use an index loop. `Pick` itself is allocation-free.
- A rebuilt dressing's new pool lights sit on Default until the next 0.5 s pick; up to half a second of pink on enemies after `look decals|kinds|signrule`.
- Plan item 4 said one run per block of 4; the build uses blocks of 11 (27%). Fine and documented in the TDD; say so in the plan.

## Checked and fine
- `_LIGHT_LAYERS`: one fragment keyword on the ForwardLit pass only (x2 variants). Every renderer touched ORs the bit; the Actor/Enemy lines use `& ~Actor | Enemy`, which keeps bit 0, so mechs, enemies and the boss keep the key light and lamps. Main light is not gated. `#pragma target 3.5` is below any Windows or Linux target we ship.
- Window numbers and haze match `HlNeonMath` (canon hexes to linear verified); seed derives from `Raid.Seed`/`LevelNo`, no clock. Spill picking is camera-local view only.
- `neon off`: old window branch, `_HlNeon` 0, bloom snapshot/restore, `ColorLookup` removed, saturation restored, lights disabled. Exact apart from items 1 and 8.
- GDD untouched; look facts are in `hardlight.md` and `hardlight-tdd.md`. No Gen or Sim edit.

## Fun criteria (captures 03, 07, 11, 20, civic; seed 4 only, no seed 42 pair)
| Criterion | Result |
| --- | --- |
| Pool per lit sign within 30 m (03) | Partly: pink and cyan signs pool; item 2 red wash |
| Windows bloom, in runs, 25-30% | Pass (07, 11, civic show runs); loud at civic |
| Past 60 m tinted, near 40 m clear | Far pass; 20 top-left doubtful (item 7) |
| Facades desaturated, light full | Pass; LUT and grade barely move facades |
| Enemies red, outline reads at 40 m | Pass in 20 (red walker, darker); only drones elsewhere |
| Tells read as with neon off | Not gradable: no sniper ring, ram lane or Bulwark fan in any frame |
| Crew pink/cyan and HUD legible | Mixed: arrows fine; mech loses read (item 3), pink windows (item 6) |
| Frame-time delta under 1.5 ms | Not measured yet; verifier owns `tuning-runs/2026-11-13-neon-gpu/` (absent) |

## Verdict
Changes needed. Must-fix 1 to 3 go back to the tech-artist; the playtester owes seed 42 and a frame with a sniper, walker and Bulwark under a pink sign. Round 1 of 3.

# Round 2 (reviewer, 2026-11-13, 6fc770b2 and db924e03)

Read the diff `e5207e0b..neon`, the new tests, and 22 new captures (seeds 4 and 42, plus `s4-tells-b/c`). `npm test` passes. Sim hash still empty.

## Round-1 items
| Item | Status |
| --- | --- |
| Must 1: pool lights moved to SpillLayer | Fixed. Relayer and its test removed; `Spill_LeavesTheDressingPoolsExactlyAsTheyAre` snapshots layer, colour, range, intensity, position before, on and off. Neon is a pure add again. |
| Must 2: red wall at 03 | Fixed in code and test (`SpillOnWarmBrick_NeverReadsGovernmentRed` runs the real grade and LUT over brick albedos and checks the test bites on the round-1 colour). Capture `s4-03-on`: the wash is now hot magenta, not red. Still the loudest thing on screen, see should-fix 1. |
| Must 3: warm cast on the mech | Fixed, root cause was lit rooms drawn on actors (their materials are `_SeeThrough 0`). The mech backpack matches `off` in 03, 07 and tells frames. |
| Should 4: LUT on shaded reds | Fixed (`Lut_KeepsTheShadedGovernmentRedRampRed`, with contribution sweep). |
| Should 5: knee | Moved to 1.25-1.55, pinned in the shader scan, `GradeKnee_...` asserts a lit white facade and pools sit below it and the dimmest window (1.6 x channel) is above it. |
| Should 6: pink windows | Fixed: violet `c84dff` or cyan, first 2 rooms of a run only. Civic frames show no pink block. |
| Should 7: haze under 40 m | Not re-tested. Captures `s4-20-on` and `s42-20-on` look right; no test or measured depth. Still open, low risk. |
| Should 8: rubble | Fixed (`HlDressing.Ground.cs`); rubble now carries SpillLayer on landing. |
| Should 9: scan pins | Fixed (accent, sodium, `0x9E3779B9u` pinned). |
| Nits | Plan item 4 reworded; relayer boxing gone with the relayer. |

## New-code checks
- **Spill chroma cut** (`HlInkLit`: `l.layerMask == 2u`): matches only a light whose layers are exactly SpillLayer. Dressing pool lights (Default, 1u), lamps, muzzle and weather lights never match, and mechs and enemies do not match any spill light at all. Inside `_LIGHT_LAYERS`, so it exists in the same variants. No effect on non-spill lights or actors. Fine.
- **`step(0.5, _SeeThrough)` on windows:** wall materials use the shader default 1; the only 0 setters are `TripoKit` (actors, props), `HlWeather` lamp head and `GarageKit`. District, dressing blocks and bridges are not set to 0, and the captures still show windows on every wall. The cost is that Tripo-mounted props (and any Tripo facade pieces) lose windows under neon, which is intended. Add a note in the TDD if a Tripo wall piece is ever added.
- **Knee 1.25-1.55:** signs (x3), lamp heads (2.4), lasers and windows at full fade keep chroma; sign cores and the sniper beam read full in `s4-tells-c-on`.
- **Rubble SpillLayer:** correct and tested by the existing "dressing carries the layer" test; mount uses TripoKit materials (actor-like, `_SeeThrough 0`), so lit rooms stay off the rubble.

## New should-fix
1. `s4-03-on` and `s42-03-on`: the left brick wall under the pink sign is a flat, nearly opaque magenta slab, much stronger than the plan's "two-band pool". Not a rule problem. Consider capping spill intensity on pink signs on warm albedo, or ask kr0 in round 2 look review.
2. Far windows fade by multiplying emission, so beyond about 100 m they drop under the knee and go pale and desaturated (`s4-07-on`, far towers). Keep chroma by fading in alpha, or start the knee later; low priority.

## Fun criteria (round 2, seeds 4 and 42)
| Criterion | Result |
| --- | --- |
| Pool per lit sign within 30 m | Pass; pink and cyan signs pool on their walls |
| Windows bloom, runs, 25-30% | Pass; runs per floor in 07, civic and s42 frames |
| Past 60 m tinted, near 40 m clear | Pass on captures; no measurement |
| Facades desaturated, light full | Pass |
| Enemies red, outline reads at 40 m | Pass: walker, drones and the Bulwark crate read red in all four tells and s42 frames, no pink cast |
| Tells (sniper ring and beam, Bulwark, drone markers) as with neon off | Pass in `s4-tells-b` and `-c`; ring, beam and crate identical in read. Walker ram lane not in any frame |
| Crew pink, cyan and HUD legible | Pass; mech edge reads, arrows fine, no pink windows |
| Frame-time delta under 1.5 ms | Not measured; verifier owns it |

## Final verdict
Approved with notes for review rounds 1 and 2 (2 of 3 used). Two small should-fixes above go to the tech-artist as optional polish. Gates before Done: the verifier's frame-time A/B (`tuning-runs/2026-11-13-neon-gpu/`, not yet present), a walker ram-lane frame, and game-feel on the tells. Nothing left for kr0 under Open questions.
