# Review: Unknown stops slices 2 and 3 (962d48de Defector, 50cc9b0d Night Bazaar), round 1

Reviewer, 2026-11-20. I checked both commits against GDD-D153 (decisions/gdd-decisions.md), the BOARD plan "Unknown "?" stops" (slices 2 and 3), `design/prototypes/hardlight.md` and `hardlight-tdd.md` section 8. There is no Unity or dotnet here, so I read the C# by hand against the real signatures (asmdefs, `Raid` ctor, `SplitMix`, `StateHasher`, `Parts`, `SalvageRules`, `Loadout`, `HlGame`). `tests/reference-sim/sim.js` has no campaign, stop, Crackdown-deal or Plans rules, so there is nothing to compare against it. `npm test` passes at HEAD in a clean worktree. The live tree fails only on an untracked `feedback/synthetic/game-feel/2026-11-20-unknown-stops-audit.json` with no Markdown summary: that is another agent's work in progress, not these commits.

**Verdict: ship with fixes.** Reading by hand, I found no compile breaker in the four places I was asked to check. The golden and hash paths are safe, and the v13 code layout is consistent. Two must-fix items, both small.

## Must fix

1. **Draft art is wired as the shipped stop art.**
   - Where: `unity/Assets/Hardlight/Resources/Ui/Safehouse/ChapelLoops.asset:19-21` (`StopScenes`), `unity/Assets/Hardlight/Runtime/Ui/ChapelLoops.cs:33-36` (`ForStop`, `StopPosterPath`), `unity/Assets/Hardlight/Runtime/Ui/SafehouseScreen.cs:340`.
   - Problem: ASSET-083 and ASSET-084 are `review` in `art/CANON.md:99-100`, not canon. The plan says "ASSET-083 stall and ASSET-084 alley art **when canon**, else code-drawn panel over chapel art". D153 (11) says "the code-drawn view (or chapel art) ships first". CLAUDE.md says to never treat a draft as canon.
   - The tests lock the drafts in: `HardlightNightBazaarTests.cs:300` and `HardlightUnknownStopTests.cs:116` assert `ChapelScene == 10 + type`.
   - Fix: gate the stop art behind one flag, e.g. `ChapelLoops.StopArtCanon = false`. With the flag off, `ForStop` and `StopPosterPath` return null and the screen falls back to a chapel scene. Change the two tests to expect the fallback, and add one test with the flag on. Flip the flag when kr0 marks keep on the Review Desk.
   - If kr0 has already said keep, record it on the art spec and in the BOARD note, and drop this item.
2. **`Raid.exposedBit` is internal, but the juicer is told to read it.**
   - Where: `unity/Assets/Hardlight/Sim/RaidCombat.cs:255`.
   - Problem: the slice 2 implementer note on BOARD sends the juicer to `Raid.exposedBit` for the weak-point tick (`MobAiFx`, in `Hardlight.Runtime`). `Hardlight/Sim/AssemblyInfo.cs` exposes internals only to `Hardlight.Tests` and `Hardlight.PlayModeTests`, so that code would not compile.
   - Fix: make it `public static int ExposedBit(Enemy e)`. It is pure and reads no state, so this is safe. Update the call in `hitEnemy` and in `HardlightDefectorTests.cs:249-256`.

## Focus checks (all pass)

- **`Metr0niks.Core.Stops` from `Hardlight.Sim`:** `Hardlight.Sim.asmdef` references `Metr0niks.Core`. `RaidCombat.cs` already has `using Metr0niks.Core`, and no `Metr0niks` or `Stops` name in `Hardlight.*` shadows it. `Stops.PlansDamage` is a `float` const and `Stops.Unit` is a nested public enum. This compiles.
- **Internal `exposedBit` in the tests:** `Hardlight.Tests` is in `InternalsVisibleTo`, so the tests compile. Only the juicer's use breaks (must-fix 2).
- **`out` parameters:**
  - `HlGame.BuyAtStall` (`HlGame.Ops.cs:253`) assigns `malfunction` before the co-op early return, then passes it through `out`.
  - `Campaign.BuyAtStall(int)` forwards with `out _`.
  - The test's `g.BuyAtStall(0, out _)` and the screen's `out bool burnt` both resolve.
- **`ChapelLoops.asset` YAML:** `StopScenes` matches the serialized field name. The GUIDs resolve: `3a19...` is `stop-bazaar-loop.webm` and `318f...` is `stop-defector-loop.webm`, in `StopType - 1` order. Both posters are in `Resources/Ui/Safehouse/`. (The content issue is must-fix 1.)
- **Golden and hash safety:**
  - `updateCrackdown` keeps the old line verbatim when `CrackTimeEvery` is 1.
  - `hitEnemy` skips the new step when `WeakPoints` is 0.
  - `HashCrackdown` adds `0xD153` and both fields only when one is set, before the tier-0 early return, so a default raid hashes byte for byte as before. The test `TheDefaults_HashAsBefore_AndADealHashesItsField` pins this.
  - `RulesProfile.With` is a `MemberwiseClone`, so the new ints copy.
  - The co-op wire normalises rules through `RaidSetup.WireRules`, which yields null or WardenUplink, so the deals never reach a guest. Co-op starts use `run.Rules` (kept), not `SoloRaidRules`.
- **Wipe timing:** `gap = 60 * 2` = 120 ticks, and 60 ticks once `CrackdownLate` (`CrackLateMul` 2). Time alone reaches 150 points at about 5:00.
- **Resume code v13:**
  - The writer and reader agree: `StopDone` byte, `Exposed` byte, `StallBought` as `ushort` (`CampaignCode.cs:72`, `:127`), and `StopBytes` 4.
  - `OpBlockBytes` is the only offset anyone uses (tests and `HardlightBlackoutTests`), and all of them read the constant.
  - `Validate` caps `StallBought` at `StallMaskAll` 511, and v10 to v12 codes are refused as older.
  - The round trip uses a 9-bit mask.

## The deviations the implementer flagged

- **StallBought per good (9 bits) instead of per slot:** accept. `SalvageRules.Pool` only shrinks on a buy, so keeping "lacked or bought here" in a fixed shuffle gives a stock that never shifts. A per-slot mask could not tell a good bought here from one owned before. The plan's line on BOARD should say so (the architect may fold it).
- **Protocol stays 28:** accept. The defaults run the old code, the deals ride solo raids only, and the wire never carries the new fields.
- **Continue counts as walking on:** accept. It is consistent with D153 (4) ("take a deal ... or walk on", then met again "with Continue and Quit"). There is a UX risk, though: the Chapel holds Continue back until the vow is answered, while the Defector and the Bazaar let Continue quietly forfeit an open deal. Ask game-feel. A one-line note under the cards ("Continue walks on") would cover it.

## D153 rule by rule

- (4) One choice a visit:
  - Defector: `DefectorOpen` plus `MarkStopDone` on a deal, a walk on or a solo Continue.
  - Bazaar: `StallOpen`, each good bought once, as many as the bank covers.
  - Repair stays open. Met again shows what was taken.
  - Tests: `ADeathBackToTheDefector...` and `ADeathBackToTheStall...`.
- (5) Repair: the Bazaar is 1 scrap per 2, rounded up, Tithe or not (`StallRepairPrice`, `TheStallRate_IgnoresTheVows`). The Defector has no repair. `TheShippedTable_DrawsEveryType_AndEveryOpOffersARepair` covers the repair floor.
- (7) Night Bazaar:
  - Goods: the 7 weapons and their ids match the GDD.
  - Prices: 2 x `Parts.Price`. Shotgun 44 x 2 = 88; Rail 192.5 rounds to 192 (banker's rounding), x 2 = 384. Netsight goods are 200.
  - Fitted at once (`Fit` path; the old part stays owned).
  - Supply goes in the first empty open slot, else it waits. The third slot opens holding the first unlocked power not in the hand.
  - Malfunction:
    - Netsight goods only, 1 in 3 on its own stream (op seed, run, step, good).
    - It installs, burns `floor(max x 0.25 + 0.5)`, never below 1, and the loss goes into `CheckpointArmor` when standing on the checkpoint.
  - All of this is implemented and tested.
- (8) Defector:
  - Prices are 40 and 60 x `LevelScale.Scrap`: 48, 56, 64, 72 and 72, 84, 96, 108.
  - The Plans unit is drawn from the unexposed types (-1 when all five are exposed).
  - The Wipe:
    - It survives a death and a quit (flag bit 3).
    - It drops on this pilot's own extract and on `LeaveOp`.
    - `Validate` refuses a Wipe with no stop reached.
  - x1.25 sits right after Trace (`Ping`), GDD damage order step 9.
  - Exposed bits: walker, Bulwark, sniper, Elite walker (Riot Captain), and the boss without `W` (Juggernaut; `BossKind` has only Juggernaut and Warden).
  - All of this is implemented and tested.
- (9) Bounds: each stream is fixed by op seed, run and step. A death or quit keeps `StopDone`, `StallBought` and `Wipe`. No stop pays scrap. Plans are capped at 5 by the mask.
- (10) Co-op: `HlGame` refuses every deal and buy when `StopIsCoop`, and `LeaveRestStop(true)` marks nothing (tested). Exposed types reach solo raids only, through `SoloRaidRules`.

## Should fix

1. **`CampaignSave.CurrentVersion` is still 7.**
   - Where: `unity/Assets/Core/Campaign/CampaignSave.cs:33`.
   - Problem: the built table changed twice, and `StallBought` changed meaning (slot bits to good bits). `Stops.cs` (the "Which stop types are built" comment) and slice 1 review item 6 both say the disk save version is bumped when disk saves are on, and they can be turned on (`persist on`, `-hlsavedir`).
   - Fix: bump to 8 and clear `StopDone` and `StallBought` in `Migrate` for `Version < 8`. Update TDD section 8.
2. **No test covers `HlGame.SoloRaidRules`.**
   - Where: `HlGame.Ops.cs:266`.
   - Problem: the `ReferenceEquals(withStops, r ?? Campaign.Rules)` branch is subtle.
   - Fix: add one test each for vows plus a Wipe (both apply), for no vows and no deal (null, so the raid keeps its default), and for a co-op host start (no `WeakPoints`, `CrackTimeEvery` 1). Make the method `internal` or drive it through `DropIn`.
3. **The MALFUNCTION message can overstate the loss.**
   - Where: `SafehouseScreen.cs:597`.
   - Problem: it prints `MalfunctionLoss()`, the nominal 25%, even when the armour clamps at 1.
   - Fix: print `before - after`.
4. **Stale `Validate` message.**
   - Where: `OpProgress.cs:98`.
   - Problem: it still says "a stall slot past the stall is bought".
   - Fix: say "an unknown Bazaar good is marked bought".
5. **Missing lore entries.** The Defector and "St0len OEM Plans" appear in player text (`StopText`) with no lore entry. `lore/style.md` asks for one (proposed is fine) before a new proper noun appears in any line. Hand to the lore-writer with the placeholder lines (`StopText`, marked LORE-WRITER).
6. **No test for Exposed in a new campaign.** Add one that `CampaignSave.NewCampaign` starts with `Exposed` 0 after a campaign that exposed types (D153 (8): never carried to a new campaign).
7. **`Stops.BazaarWeapons` is a mutable `public static readonly string[]`.** Its order rides the save. Expose it as `IReadOnlyList<string>` or keep the array private behind an accessor.

## Fun risks (for game-feel, build mode after slice 3)

- **The deals are invisible in the raid.** The juicer layer is not built yet: no WIPED tag on `CrackdownMeter`, no weak-point tick, no MALFUNCTION shake. Until it is, the fun criterion "the Plans tick reads in a fight" is not met. The slice is not Done until the juicer pass and game-feel.
- **The Plans' value swings at one price.** A Juggernaut or Riot Captain pick meets one unit per mission at most, while a walker pick meets many. Consider weighting the draw or the price by how common the unit is. That is a tuning call for kr0.
- **The Bazaar may be too dear.** At op 2's bank, a 384 Rail rifle may read as unreachable rather than aspirational. Check it against the economy sweeps.

## Scope

- The implementer rebuilt the views in `SafehouseScreen.cs` and `ChapelLoops.cs`, which are juicer-claimed, and edited `HlGame.cs`, outside the claims. The notes say so and the edits are plain-view only. That is acceptable, but the juicer should own the next pass on these files.
- No GDD text changed. `hardlight.md` and `hardlight-tdd.md` follow the code versions 12 and 13.
