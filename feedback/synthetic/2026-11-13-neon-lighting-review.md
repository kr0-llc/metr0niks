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
