# Shared rules core (TDD-D26)

Status: **Accepted by kr0, 2026-11-02**, and built through stage 6 on `hardlight` (see Result). No rule changed: the move kept every test and every golden state hash.

**kr0:** "consolidate all the rules core. assume hardlight is the default. keep it simple. use best practices for unity code."

## The idea

One engine-free assembly, `Metr0niks.Core`, holds the rules every prototype shares. Hardlight's numbers are its defaults. A prototype that differs overrides values in one small `RulesProfile`; it never forks a rule. No framework, no interface hierarchy, no subclassing of a rule.

```
unity/Assets/Core/               Metr0niks.Core        noEngineReferences, references nothing
  Det/                           SplitMix, ParkMiller, StateHasher, FixedClock, InputTape<T>
  Profile/                       RulesProfile (numbers + Features flags), Default = Hardlight
  Rules/                         Grade, TimingRing, Atb, Heat, Combo, ScrapPayout, WaveTable, PodRules, LevelPlan/LevelScale
  Campaign/                      Parts, Loadout/MechStats, CampaignSave, Campaign, SeedCode
  Tests/                         Metr0niks.Core.Tests  EditMode; every shared rule runs once per profile
unity/Assets/Hardlight/Sim/      Hardlight.Sim         Core + the Gen assemblies; world, tick order, enemies, Netsight
unity/Assets/Metr0niks/Sim/      Metr0niks.Sim         Core; voxel world, its Tune (sim.js units)
```

Dependency direction: `Core <- Hardlight.Sim <- Hardlight.Runtime / Hardlight.Net` and `Core <- Metr0niks.Sim <- Metr0niks.Runtime`. The two prototypes never reference each other. `tests/core/layering-check.mjs` (part of `npm test`) fails on: an engine reference or any reference in Core; a clock or an unseeded random in Core; a prototype sim declaring a type Core declares; a prototype referencing the other.

## How a prototype differs

- `RulesProfile.Default` is Hardlight. A variant is `RulesProfile.Default.With(p => p.RingGood = 0.4f)`. A sim takes a profile when it is built (`new Raid(..., rules)`, `new Campaign(save, rules)`) and treats it as read-only.
- Order of preference: a number, then a `Features` flag (a whole-rule switch; today only `AirDash`), nothing else. A flag needs a test on each side.
- Core rules are small static functions with explicit state (`Atb.Fill(rules, atb, dt, ...)`, `TimingRing.Judge(rules, held)`), so each prototype keeps its own tick order and calls them. Anything that asks "what is at this x, y, z" stays in the prototype.
- Determinism: one seeded RNG per sim, the 60 Hz `FixedClock`, no wall clock, no `Dictionary` iteration in a rule, allocation-free hot paths (`StateHasher` is a struct passed by ref).

## What stays per prototype

Hardlight: district, chunks and support graph, nav, enemy stats and movement, weapons, the Raid tick order, Netsight, views. Voxel: world, map, voxel damage, its enemy roster, `Tune` in sim.js units (the ring is in pixels there). Scale (`LenK`, `SpeedK`, mech size) is Hardlight geometry in `HlTune`; the profile carries only values already in the prototype's metres.

## Result (stages 1 to 6, one commit each)

1. `Core` asmdefs and the layering check; golden state hashes recorded for both sims first.
2. Determinism kit moved (`HlRng` is `SplitMix`, the voxel `Rng` is `ParkMiller`, both state hashes use `StateHasher`).
3. `RulesProfile`: the shared numbers left `HlTune` for it.
4. Rules, campaign, save and seed moved to Core; Hardlight's `Raid` calls them.
5. Voxel: shares `Grade`, `PodType`, the RNG and hasher, and calls Core's combo, heat lock and ATB through `Tune.ToRules()`.
6. Shared suites run on Hardlight and on a `Variant` profile.

Follow-ups, not done: the voxel ring, waves, scrap and pods differ in shape (pixels; bots, loaders, snipers) and stay in `Match`; the old Hardlight tests that now duplicate a Core suite can be deleted one by one; the state hash does not include the profile (add a profile id to the net handshake when a second profile ships); the one-roster rename (GDD-D66) is still waiting on kr0.
