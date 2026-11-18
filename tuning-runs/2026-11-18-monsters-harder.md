# Monsters harder (GDD-D138), 2026-11-18

Stub: the verifier fills the After columns. Evidence: `feedback/synthetic/qa/2026-11-18-playtester.md`. Probe: QaRunner `kiter` and `ace`, seeds 4 to 6, levels 1, 3, 5.

| Knob | Before | After | Notes |
| --- | --- | --- | --- |
| `HlTune.DroneFireEvery` | 2.2 | 1.7 | |
| `HlTune.DroneShotSpeed` | 10 | 12 | |
| `HlTune.DroneBurstFrom` / `DroneBurstGap` | none | level 3 / 0.6 s | new |
| `HlTune.OpeningGrace` | 6 | 4 | |
| `HlTune.WalkerSpeed` | 1.3 x SpeedK | 1.6 x SpeedK | |
| `HlTune.WalkerCooldown` | 1.5 | 1.1 | tell 0.5 kept |
| `HlTune.EliteDmg` / `EliteCooldownMul` | 1.25 / none | 1.4 / 0.5 | |
| `HlRoster.TickLatchRange` / `TickBlastDmg` | 3.2 / 6 | 4.0 / 10 | |
| `HlRoster.SniperEveryHard` (level 3 up) | 4.0 | 3.2 | `SniperEvery` kept for the Warden |
| `HlRoster.BulwarkSpeed` | 1.1 x SpeedK | 1.4 x SpeedK | |
| `RulesProfile.Waves` rows 1 and 2 | {3,0,0} {3,1,0} | {3,1,0} {4,1,0} | |

Before (playtester, ace, armour lost over 3 runs): L1 near-boss 160, orb 100, walker-ram 28; L3 walker-ram 128, orb 106; L5 walker-ram 171.
Targets: kiter loses armour to something other than orbs at L3; ace L1 extract 1/3 to 1/3 or 2/3 with at least 100 armour lost before wave 5; L1 waves 1 and 2 land at least one hit on a pilot who never dodges; L5 not worse than 2/3 dead before wave 4 (spiky today).
After: (verifier)
