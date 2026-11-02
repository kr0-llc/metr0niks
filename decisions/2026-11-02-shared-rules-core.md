# Shared rules core: plan (architect, 2026-11-02)

Status: **Proposed for kr0** (TDD-D26, revised). Nothing here is built. No rule changes: it moves code and keeps every test green.

**Ask (kr0):** "hardlight is the current prototype. the rules core should be the same across prototypes as much as possible; some prototypes will have slightly different rules or experiments. structure the code in a clean way to allow for this. hardlight is an important prototype so the rules there matter."

## 1. What the code looks like today

- Both sims are ports of `tests/reference-sim/sim.js` and do not share a line. `Metr0niks/Sim` is 5 files, 1,953 lines (`Match.cs` alone 1,303). `Hardlight/Sim` is 21 files, 3,088 lines.
- Same names in two namespaces: `Grade`, `HitKind`, `EnemyKind`, `EState`, `PodType`, `Mech`, `Enemy`, `Pod`; an input struct (`MechInput`, `PilotInput`); an RNG (`Rng` Park-Miller, kept for sim.js parity; `HlRng` SplitMix); a `StateHash`; a tuning table (`Tune`, an instance per match; `HlTune`, static consts).
- Hardlight has rules the voxel build lacks: parts, loadout, campaign, save, pods, contracts, stats, Netsight, levels. It has 132 EditMode and 8 PlayMode tests against 22 for the voxel sim. So Hardlight is the reference and the voxel build adopts from it.
- What really differs is the world (voxel grid and clusters against a chunk and support graph with nav), the unit scale, and the experiments.

## 2. Proposed structure

```
unity/Assets/Core/Sim/       Metr0niks.Core.Sim       noEngineReferences, references nothing (not even the Gen assemblies)
unity/Assets/Core/TestKit/   Metr0niks.Core.TestKit   nunit; abstract rule suites (section 5)
unity/Assets/Core/Tests/     Metr0niks.Core.Tests     EditMode: core only, the synthetic profile, layering
unity/Assets/Hardlight/Sim/  Hardlight.Sim            references Core.Sim + the Gen assemblies it has now
unity/Assets/Metr0niks/Sim/  Metr0niks.Sim            references Core.Sim
```

`Core/Sim` folders, namespace `Metr0niks.Core`:

| Folder | Holds (from) |
| --- | --- |
| `Det/` | `SplitMix` (HlRng), `ParkMiller` (Rng), `IRng`, `StateHasher` (the FNV helpers in `Raid.StateHash`), `InputLog<T>`, `EventBuffer<T>`, `FixedClock` (60 Hz, `HlTune.Hz/Dt`) |
| `Profile/` | `RulesTune`, `Scale`, `Features`, `RulesProfile`, the strategy interfaces |
| `Rules/` | `Grade`, `TimingRing`, `Heat`, `Atb`, `Combo`, `ScrapPayout`, `DamageTable` (grade multipliers, knock, stagger) |
| `Roster/` | `RosterId`, `EnemyStats` (health, damage, speed, tell, charge, recover in GDD units) |
| `Waves/` | `WaveTable`, `LevelScale`, `PodRules`, `Contracts`, `Conditions` (from `RaidRules`, `RaidPods`) |
| `Campaign/` | `Parts`, `Loadout`, `Campaign`, `Save` (validate, migrate), `MatchStats` |

Rule of entry: a rule goes in Core if the GDD defines it and it needs no world geometry. Anything that asks "what is at this x, y, z" does not.

## 3. How shared rules are shared

Components, not one big class. Core exposes small stateful pieces with explicit state structs (for example `Heat.Step(ref HeatState s, RulesProfile p, float dt, float gain)`, `TimingRing.Grade(p, pressTick, releaseTick)`). Each prototype keeps its own tick order and calls them: `Raid.Step` and `Match.Step` stay where the experiments live. The state structs are hashed through `StateHasher`, so a moved rule keeps its hash contribution.

## 4. How a prototype differs: the `RulesProfile`

One immutable object built at start, passed to the sim, and mixed into `StateHash` with its own `ProfileHash`:

- **`RulesTune`**: every number as a field (not a const), defaults the GDD's in GDD units; `sim.js` `T` stays the origin, checked by one test against a snapshot of `T` (a Node script writes `tests/reference-sim/tune-snapshot.json`).
- **`Scale`**: `Len`, `Speed`, `Time` multipliers. Hardlight today is Len 6.25 and Speed 1.82; the 80% mech (GDD-D64) is a Hardlight value, not a Core rule. The voxel profile is 1.
- **`Features`**: named bit flags for whole-rule switches (`NetsightBrace`, `AirDash`, `PerfectKillBonus`). A flag needs two real users or a kr0 experiment, a name in one table, and a test per side. Flags are hashed.
- **Strategy interfaces** only where a rule changes shape: `IBandwidthRule` (kr0 will rework it), `IDashRule`. Sealed implementations, called once per tick, never per voxel.
- **Order of preference:** a tuning value, then a flag, then a strategy. Never a subclass of a core component, never a copy. A layering test fails if a prototype sim declares a type with a Core type's name.
- `HlProfile.Reference` = Core defaults + Hardlight values. `HlTune` keeps only Hardlight's geometry consts (chunk sizes, street band, nav rules). `VoxelProfile` = Core defaults at scale 1. Sweeps use `profile.With(...)`.
- kr0's answers as variants: EX-2 payout is `RulesTune.NormalKillScrapMul` 0.5 (GDD-D61); solo Netsight is `Features.NetsightBrace` on (GDD-D67); the air dash is `Features.AirDash` on in Hardlight; Bandwidth sits behind `IBandwidthRule`.

## 5. Hardlight as the reference, and the tests

- Where Hardlight and the voxel build disagree on a GDD rule, the Hardlight behaviour moves into Core and the voxel profile changes only by value or flag. The voxel suite (22 tests) stays green at every stage; where it would not, the difference becomes a profile value and is written down.
- **Shared suites run once per variant.** `Core.TestKit` holds abstract suites (`RingRules`, `HeatRules`, `AtbRules`, `ComboRules`, `ScrapRules`, `WaveRules`, `RosterRules`, `PodRules`, `PartsRules`, `SaveRules`) with `abstract RulesProfile Profile`. Expected numbers come from the profile (`P.Tune.RingPerfect * P.Scale.Time`), never literals. `Hardlight.Tests` has `class HardlightRingRules : RingRules { Profile => HlProfile.Reference }`; `Metr0niks.Sim.Tests` has the voxel one; `Core.Tests` runs a synthetic third profile (odd scale, flags flipped) to prove no hidden constant. NUnit then reports every rule per variant.
- Variant-only tests stay in the prototype (chunks, support graph, nav, voxel clusters, Scuttler packs, Netsight overlay).
- Each Hardlight test moves into a suite when its rule moves, with the same assertion, parameterised.
- **Layering check** in EditMode and in `npm test` (a Node script reading the asmdefs): Core references nothing and has no engine references; the two prototypes do not reference each other; no duplicate type names.
- **Characterization hashes:** `StateHash` tests compare two runs and no golden constants exist today. Before each stage the implementer records `StateHash` of three scripted 600-tick runs (Hardlight levels 1 and 3 with a loadout, the voxel seed) in the stage's first commit; every move commit keeps them equal.

## 6. Staged migration

Each stage is its own commit set and leaves green: Hardlight EditMode and PlayMode at least their current counts, voxel 105 under its filter, `npm test`, and the characterization hashes equal. A move commit changes no assertion and no number. Gameplay changes (GDD-D60 to D64) land as separate commits, never inside a move.

| Stage | What | Size (implementer days) |
| --- | --- | --- |
| 1 | Create `Core.Sim`, `Core.TestKit`, `Core.Tests`, the three asmdefs, the layering check. No code moves. | 0.5 |
| 2 | `Det/`: SplitMix, ParkMiller, `IRng`, `StateHasher`, `InputLog<T>`, `EventBuffer<T>`, `FixedClock`. Both sims switch. Hash and replay tests unchanged. | 1 |
| 3 | `Profile/`: `RulesTune`, `Scale`, `Features`, `RulesProfile`. `HlTune` consts become `HlProfile.Reference` fields (about 140 lines, read across all 21 files); `Raid` and `Match` take a profile. | 1.5 |
| 4 | `Rules/`: Grade, ring, heat, ATB, combo, scrap payout, damage table. Hardlight code lifted first, the voxel `Match` then calls the same functions. Shared suites replace the duplicated tests. | 2 to 3 |
| 5 | `Roster/` and `Waves/`: roster table, wave table, levels, pod timing, contracts, conditions. The roster rename (GDD-D66) is one commit here, after kr0 says yes to the edits in `proposals.md`. | 2 |
| 6 | `Campaign/`: parts, loadout, campaign, save, stats. The voxel build has no garage yet, so Hardlight is the only caller; the suites still run with the voxel profile because the rules need no world. | 1.5 |
| 7 | Optional: `IRulesWorld` (ground height, ray, structure damage, flow) with the shared hitscan, knock and collapse damage behind it, and a shared tick skeleton. Decide after stage 6, on the duplication left. | 4 to 5 |

Stages 1 to 6 are about 9 to 10 days of one implementer. Hardlight keeps shipping: its feature threads and the gameplay rows (GDD-D61, D62, D64) either land before stage 3 or queue behind the stage that owns the file (section 8).

## 7. What stays prototype-specific

- **Hardlight:** `District`, `Chunk`, the support graph, `Nav`, `RaidWorld` (movement on ramps, jets, ground checks), the `Raid` tick order, enemy movement and AI state machines, the Raid Lab and City Lab generators, the Netsight overlay, all views, ink look and feel.
- **Voxel build:** `World`, `MapGen`, voxel clusters and rubble, Scuttler packs and the Bulwark's world behaviour, Grime Micro views.
- Enemy numbers and tells are shared (`EnemyStats`); enemy behaviour stays per prototype until stage 7 shows the two converge.
- One roster (GDD-D66): the table lives in Core; a prototype lists the ids it spawns. The edits kr0 still has to approve (GDD names, lore ids, code ids) are in `design/proposals.md`; no lore becomes canon here.

## 8. Risks

1. **Behaviour drift in a move.** Mitigation: characterization hashes, no assertion edits in a move commit, one rule family per commit.
2. **RNG parity.** The voxel build must keep Park-Miller (sim.js parity), Hardlight SplitMix. Two types behind `IRng`; hot paths use generics on the struct, no boxing.
3. **Over-abstraction.** Flags and strategies sprawl. Cap: a flag needs two users or an experiment; `Features` is one table; the reviewer checks each new entry.
4. **Core as a dumping ground.** The entry rule in section 2 and the layering check.
5. **Float constants.** Turning `const float` into fields can change folded expressions (for example `7f * 0.6f`). Characterization hashes catch it; keep the same operation order.
6. **Unity asmdefs.** Test assemblies need `UNITY_INCLUDE_TESTS`, the nunit precompiled reference and `autoReferenced: false`; the TestKit is a non-test assembly that the test assemblies reference. Run one stage-1 compile before moving code.
7. **Two live prototypes.** A stage touches `Hardlight/Sim` and `Metr0niks/Sim` at once and collides with feature work. One stage in flight at a time; the juicer and views are unaffected because `Sim` public names change only in stages 2 and 5.
8. **Renames in stage 5** reach tests, lore ids, art folders and sim.js parity notes. Last, one commit, `lore:check` green.
9. **Location.** `unity/Assets/Core` moves to `game/` with the build if TDD-D22 is accepted.
10. **The 80% mech** changes nav clearance (11 m head, 5 m foot) and the 12 m street breach; the profile scales the mech, and `HlTune` geometry is re-tuned in that gameplay commit, not here.

## 9. Plan summary

- **Files claimed:** implementer: new `unity/Assets/Core/**`; edits to `unity/Assets/Hardlight/Sim/**`, `unity/Assets/Hardlight/Tests/**`, `unity/Assets/Metr0niks/Sim/**`, `unity/Assets/Metr0niks/Tests/**`, `tests/` (layering and snapshot checks). Juicer: none. Views change only to follow renamed types, by the implementer, one line each.
- **Tests that prove it:** the shared suites per variant, the synthetic profile, the layering check, the tune snapshot against `sim.js`, and the characterization hashes.
- **Out of scope:** new rules, the GDD edits, canon lore, networking, new packages (none), `ProjectSettings/`.
- **Player moment / fun criteria:** none; no player-visible change. **Specialists:** none for the refactor; narrative-consistency in `plan` mode on the roster edits after kr0 says yes.
- **Unity:** the implementer loads `unity:unity-cli` and follows the `metr0niks-unity` skill.
- **Asks of kr0:** accept TDD-D26 as revised; approve stage 7 only after stage 6; approve or change the roster edits in `proposals.md`; confirm the GDD-D61 reading (a Perfect kill pays what it paid before).
