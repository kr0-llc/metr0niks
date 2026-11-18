# Foundry slice 3 review (RaidSpec, garrisons, MissionTune, protocol 10)

Reviewer, 2026-11-18. Branch foundry-s3, commits 2b303135, 184c57f8, 5d92f766 on 8a3f80c6 (merge 96dc380c ignored). Read cold against build plan sections 4 and 13, TDD-D37 and D41, and the district design. Static read only: no Unity run, so every compile and test claim below is unverified.

Verdict: no block on the Undercity/Uplink path. Two rule and determinism-adjacent problems to fix before slice 5 builds on the garrison (R1, R2), one per-tick cost (R3).

## What holds

- **Undercity byte-identical.** The old constructor chains to `RaidSpec.Uplink(level)`, which is plain. `Spec.Hash` writes nothing for a plain spec with the default tune, and `HashGarrisons` returns early with no garrisons. The new enemy hash block is gated on `Site >= 0 || RespOf >= 0`. The golden tests change only `const` to `public const` and no value. District and FoundryGen gain defaulted trailing params (alert 2 = old behaviour, Undercity ignores it).
- **HlEv.** The 3 + 18 + 11 new members are appended after `DeckLand`, so no existing id moves. `HardlightFeelTests` loops every HlEv through `FeelCues.For`; unhandled types fall to the default, so no new failure is expected.
- **Warden hookup.** `Spec.Boss == Warden` on a rules profile without the switch swaps in `RulesProfile.WardenUplink`. A guest reading the spec bytes without bit 2 reaches the same rules, so host and guest agree. See R6 for the wholesale replace.
- **Rules vs plan.** Sight 25 m with `Los`, gunfire 40 m (`Firing || Beaming`, measured from the guard), alert only for `e.Site == g.Id`, response every 15 s, cap 4 alive (the clock waits while capped), 40 to 70 m ring, quiet 20 s: all match section 4 and section 13. `Math.Round(int*float)` is deterministic. No trig. Lists are iterated in insertion order. The `cands` list is filled and its index drawn before `dropIn` reuses it. `Rng` is drawn only in `pickAroundSite`, which is unreachable without a garrison.
- **Furnace draft.** `HeatWaveOn = Has(HeatWave) || FurnaceDraftOn` is a bool OR, so it never stacks. The only remaining `Condition.HeatWave` read in `Hardlight/` is this one. Convoy is excluded in `FurnaceDraftOn`.
- **Wire.** Flag bits 1, 2, 4, 8 (the const names are 1/2/4/8 as byte values) do not collide. Write order tune, spec, mission matches read order. `FromWire` refuses kind > 2, profile outside 0..1 (as `ProfileId` stands), rule > 1, boss > 1. The mission block refuses a name-hash mismatch and a field-count mismatch. A mission bit with no spec bit builds `Uplink(Level)`. `Alert` always comes from `Level` on both ends, and `WiresSpec`/`WiresMission` are separate, so a plain spec with a changed tune sends bit 2 only.
- **Protocol 10** is pinned in `HlBuild`, `NetCoreTests`, `HardlightFlagTests`, `HardlightSalvageTests`, `HardlightTuneDataTests` and `hardlight-tdd.md`. No stale "9" pin found outside archive and decisions.
- **Views.** The three Runtime guards use `lv.Profile`/`d.Level.Profile` and each file has `using Hardlight.Gen`.
- **Net assembly and Gen.** `RaidSpec` exposes a `ProfileId` field, but Net only touches `IsPlain`, `Tune`, `Alert`, `With`, `WireBytes` and `FromWire`, never `Profile`, so CS0012 is unlikely. Residual risk is low and cannot be confirmed without a compile. The Net asmdef has no Gen reference, as noted.

## Findings

### R1 (high) A guard killed in one hit never raises the alert
`Sim/RaidGarrison.cs:75-80` (`updateGarrisons`). `updatePlayer` runs before `updateGarrisons` in `Step` (`Raid.cs:213`, `222`). A guard killed that tick has `Alive == false` and `Hp == 0`, so the `!e.Alive` skip at line 75 drops it before the `Hp < GuardHp` check. Only a surviving guard registers as "hit".
Gunfire alerts only while `m.Firing || m.Beaming`, which is the primary Fire button. A Heavy shot, an ability or a collapse sets neither. A heavy-weapon kill of a guard outside 25 m (or out of line of sight) alerts nothing, and an alert site with no hit and no gunfire never starts.
Effect: silent kills of whole garrisons. That breaks "a guard was hit" (plan section 4) and cheapens the Strike's quiet bonus (+15 per quiet site) before slice 5 exists.
Fix: for `!e.Alive && e.GuardHp > 0` (corpses stay in the list until `RemoveAll` at the end of `Step`) set `cause = 2` and zero `GuardHp`. Consider heavy shots as gunfire (`Heavy` press or the HlEv shot events) and add a test: kill a full-HP guard in one hit at 30 m with no LOS and assert `SiteAlert`. `AGuardWhoIsHitAlertsItsSite` only subtracts 5 Hp.

### R2 (medium) An unalerted guard has no gravity
`Sim/RaidEnemies.cs:32`. The `Site >= 0 && !Alerted` return sits before the AI that calls `Fall`. Slice 5 collapses the guards' own support (a charge blow, or the gallery), and a guard standing at its post would hover in the air, still alive, until something alerts the site. A stunned walker above this line does call `Fall` (line 29).
Fix: call `Fall(b, dt)` for non-drone guards before the return (drones hover by design), and add a test with a guard whose chunk is removed.

### R3 (medium) `MissionTune.IsDefault` allocates every tick
`Sim/MissionTune.cs:94-102`, called from `RaidSpec.Hash` (`RaidSpec.cs:44`) from `Raid.StateHash` (`Raid.cs:1010`). `HlRunner` passes `StateHash` to `Feed.AfterStep` every tick (`HlRunner.cs:456`, `469`). Each call runs `ToArray()` twice (the instance and `Default`), each with about 110 reflective `GetValue` calls and boxing. That is two arrays and a few hundred allocations per tick on every machine, solo included, and it was not there before (`Move.IsDefault` has the same pattern but the tune was added to the same path).
Fix: cache `Default`'s array and bits once (static), and compare against fields without reflection or boxing (generate `ToArray` from a compiled delegate list, or hold a `bool Dirty` set by `With`/`TrySet`/`FromArray`). `Spec.Hash` can also skip the call when `Tune` is the shared default instance.

### R4 (medium) A wire MissionTune is accepted unchecked
`Net/NetMsg.cs:149-151`, `Sim/MissionTune.cs:70-77`. `FromArray` takes any floats: NaN, infinities, negative or huge ints, a `ResponseCap` of -1 or a `QuietAfter` of NaN. The field count and name hash are checked, the values are not. The host is trusted in practice, but a corrupt frame or a stray dev `TrySet` can hang guards (NaN never compares true) or flood response drones, and a desync would look like a netcode bug.
Fix: refuse non-finite floats, and clamp or refuse negative ints, in `FromArray`; add a test that a NaN and a negative cap are refused with `InvalidDataException`. Also note `int` fields travel as float, so any int above 2^24 round-trips lossy; none today.

### R5 (low) IL2CPP and WebGL stripping of reflected fields
`Sim/MissionTune.cs:60-62` uses `GetFields`/`GetValue` as `HlMoveTune` does, so it shares that risk: the browser guest (`RelayProtocol.WSS`) builds with managed stripping. Fields only reached by reflection can be stripped, which gives a field-count mismatch that the wire refuses cleanly (the name hash would differ between a desktop host and a browser guest). Worth a `[Preserve]` or `link.xml` entry for `MissionTune` and a WebGL join test when the verifier gets to it.

### R6 (low) Warden spec replaces the rules wholesale
`Sim/Raid.cs:179`. `Rules = RulesProfile.WardenUplink` drops any custom `RulesProfile` (a tuned lab or sweep profile) when the spec asks for the Warden. Safer: `Rules = Rules.With(p => p.Bosses = RulesProfile.WardenUplink.Bosses)`. Co-op already normalises through `WireRules`, so only solo and lab paths are affected.

### R7 (low) Smaller points
- `Sim/RaidGarrison.cs:86-91`: `quietSite` clears `Alerted` for every guard, so a quieted guard freezes wherever it stands (also mid-air, see R2) and keeps the alert state off while response drones live on. That matches the file header ("stand down where they are") but is not in the plan; flag for game-feel in slice 5.
- `RaidGarrison.cs:79-90`: `cause = 0` overwrites in the inner loop with no early exit; harmless but every mech x guard pair still runs a `Los` ray while any mech is inside 25 m.
- `Sim/RaidGarrison.cs:56`: `AddGuard` after the site is already alerted leaves the new guard unalerted. Slice 5 should add guards before the first tick or set `Alerted = g.Alerted`.
- `Runtime/HlGame.Ops.cs:89`: the comment "until slice 3's RaidSpec" is now stale (the armour input still isn't on `RaidSpec`); either add `StartArmor` to the spec or reword the comment.
- `Sim/RaidStrike.cs` and `RaidConvoy.cs` are empty stubs: a Strike or Convoy raid has no waves and no end condition, so it can only be reached by the dev path. Nothing in the host builds a spec yet (`NetHost.cs:110` sets none), which matches the slice scope but means the wire path has test coverage only.

## Docs
`design/prototypes/hardlight-tdd.md` (section 4, section 7) carries protocol 10 and the flag bits. No claim made false that I could find. R3 adds a TDD note once fixed.

## Hand-back
Implementer: R1, R2, R3, R4 (tests with each). R5 to the verifier. R6 and R7 at the implementer's discretion. Round 1 of 3.
