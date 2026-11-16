# Review: Foundry slice 1, ops and the campaign save (round 1)

Nov 16, 2026 · reviewer · branch `foundry-s1`, diff `7d25120..HEAD` (68cce5b, 39b0b46, d102281, 8b34946, d988a7e) · against the [build plan](../../design/plans/2026-11-16-foundry-belt-build-plan.md) sections 0, 2 and 13, the [exploit-hunter plan report](exploit-hunter/2026-11-16-foundry-s1-ops-save.md), the [campaign spec](../../design/plans/2026-11-16-campaign-spec.md) sections 4 and 5, and TDD-D40/D41.

**Verdict: changes needed.** One Hardlight EditMode test breaks with code version 5 (H1). Everything else is small. I read the C# as a compiler would. Nothing was compiled, and `npm test` passes on the branch. Apart from H1, I expect every new and edited test to pass on both profiles. I traced each assertion by hand, including the Variant profile: `MechArmor` 80, `SweepPay` 0.5, `RepairPerScrap` 5, `MaxAlert` 4, `SalvageAlertUp` 2.

## What holds

- **Name clash `CampaignSave.Ops` vs `static class Ops`: compiles.** Inside `CampaignSave`, every `Ops` means the field (`Ops.Validate`, `Ops.InOp`, `Ops.CarriedArmor`, `Ops.FillMissing`), and the class never uses the static table. `OpProgress`, `Campaign`, `CampaignCode`, `OpsTests` and `CampaignOpSaveTests` have no member called `Ops`, so `Ops.X` there binds to the type. The "Color Color" rule does not apply, because the field's type is `OpProgress`. No other assembly declares `StepKind`, `DistrictId`, `DistrictRule`, `OpBoss`, `OpDef` or a type `Ops`. `NetCodeFlowTests` has a private `Ops` list field, which is harmless.
- **JsonUtility.** `OpProgress` is `[Serializable]` and has public fields only. Its `uint`, `int`, `bool` and `byte[]` fields are all types the Unity serializer supports; `CampaignSave` already round-trips `byte[] NetMk` and `Hand`. `TheSave_RoundTripsThroughJsonUtility_MidOp` and `QuittingAtARestStop_KeepsTheOpThere` cover this, so the verifier's Unity run settles the `uint` question. Old files are safe either way: `Migrate` replaces `Ops` whenever `Version < 4` or `Ops == null`, whether or not JsonUtility built a default instance.
- **Usings and signatures.** `Array.Copy` and `Math` need `using System`, and it is present. `Core` keeps `noEngineReferences`. `RaidResult` is a struct and gains only fields, so every object-initialiser caller still compiles (`CampaignExtensions.Advance`, `CampaignTests`, `SalvageRulesTests`, `HardlightSalvageTests`, `HardlightLoopTests`). `Advance`, `Lose` and `ResolveInterrupted()` keep their signatures. `HlSaveStore.Load` runs `Migrate` before `Validate`.
- **.meta files.** All 4 new files have one, each GUID is unique in `Assets`, and the minimal format matches the folder.
- **Old saves and codes.** A v3 or v2 file migrates to `ForOldSave(Records.Extracts)`. Codes of versions 1 to 4 read the same way, which closes the EX-7 First Light replay. `CampaignCodeTests` fixtures were updated, and `ItemPartTests` and `NetsightUpgradeTests` pins were bumped.
- **Scope.** The diff touches only `Core/*`, its tests, `hardlight-tdd.md` and `BOARD.md`. It does not touch `Raid*`, `Gen`, `HlHud`, the garage UI, `HlGame` or `PersistCampaign`. The goldens cannot move.
- **Exploit-hunter fixes.** Each applied fix is in the code and tested:
  - EX-1: `Paid` mask, and a replayed step pays `SweepPay` with no crate.
  - EX-2: resume, never restart; `LeaveOp`; Sweep comes from `IsDone`; no garage refill inside an op.
  - EX-3: `OpId`, `OpStep`, `Kind` and `Present`; a mismatched result banks at Sweep pay; `LoseRaid(false)`.
  - EX-4: `CrateOps`, decided per pilot.
  - EX-5: `CheckpointArmor` and the `MinStartArmorFrac` floor.
  - EX-7: `Unlocked == UnlockedBy(Done)`, armour bound, Sweep tied to Done, `Checkpoint <= Step < route`.
  - EX-8: `OpSeed` and `SalvagePending`.
  - EX-9: the price is the ceil of the whole call.
- **Spec rules.** Section 4 unlock graph, alerts, routes, bosses and signature rules match the table. Section 5 rules hold: armour carries as a whole number clamped after a refit; an op starts full; a death keeps banked scrap and goes back to the checkpoint; quitting at a rest stop saves there; the uplink extract takes the node; a Salvage yard adds +1 alert, capped.
- **Tunables.** Every new number lives in the `RulesProfile` Campaign block (`RepairPerScrap`, `SweepPay`, `CratePerOp`, `MaxAlert`, `MinStartArmorFrac`, `SalvageAlertUp`, `ConvoyDelivery`, `ChargePay`, `QuietPay`) or in the `Ops.All` table. I found no literals in the logic; `step < 8` is the byte width.

## Findings, worst first

### H1. `HardlightBlackoutTests.Migrate_CampaignCodeDecode_TurnsACodeCarryingId2IntoAValidHand` now fails (must fix)

`unity/Assets/Hardlight/Tests/HardlightBlackoutTests.cs:458` finds the hand at `bytes.Length - 10`. At code version 4 that was correct (hand 3 + NetMk 4 + Supply 1 + HandOpen 1 + crate 1). Version 5 appends the 29-byte op block, so `h` now points at op-block offset 19. The test writes 1 and 2 into the top bytes of `CheckpointArmor` (0x02010000) and leaves the hand alone. `Validate` then refuses the code ("armour above the mech's maximum"), and `Assert.IsNull(..., "the code is accepted")` fails.

The implementer only searched `Core/Tests` for byte-position fixtures, so this one was missed.

**Fix:** use `int h = bytes.Length - 10 - CampaignCode.OpBlockBytes;` and update the stale comment on lines 458 and 465. The current tail is hand(3), NetMk(4), Supply(1), HandOpen(1), crate(1), then the op block. Claim the file on BOARD.md first, since it sits outside the slice's claimed files.

### M1. Op crates can come from any raid step, but the spec puts the crate on the uplink raid only

Campaign spec section 5: "one salvage crate per op, on the first Elite of its uplink raid (none in Sweeps)." Two places in the code allow more:
- `Campaign.cs:41` (`ToLoadout`) gives a crate pool to every first-run raid step.
- `Campaign.cs:301` (`CompleteRaid`) keeps `res.CrateItem` on a Convoy or Strike.

The tests encode the wider rule. `OneCratePerOp_KeptPerOp…` (`CampaignOpSaveTests.cs:278`) and `TheSave_RoundTrips…MidOp` (`:316`) bank a crate on the Convoy step. Once slices 3 to 5 put Elites in Strikes and Convoys, the op's crate drops early.

**Fix:**
- In `ToLoadout`, add `|| CurrentStep != StepKind.Uplink` to the in-op `none`.
- In `CompleteRaid`, strip `CrateItem` unless `op.Route[p.Step] == StepKind.Uplink`.
- Move those two tests' crate extracts onto the uplink step.
- Add one assertion that a Convoy or Strike extract with a crate item banks no item.

### M2. Plan ground rule: no test pins the Campaign block defaults

Plan section 0 says: "A test per home … pins every default to this plan's table." `RulesProfile.cs:97-107` adds the block, but no test asserts `RulesProfile.Default`: `RepairPerScrap` 4, `SweepPay` 0.60, `CratePerOp` true, `MaxAlert` 5, `ConvoyDelivery` 40, `ChargePay` 25, `QuietPay` 15, plus the two added fields `MinStartArmorFrac` 0.25 and `SalvageAlertUp` 1, cited to EX-5 and spec section 5. `TestProfiles.Variant` changes these values; it does not pin them.

**Fix:** add `CampaignTuneTests.Defaults_MatchThePlan`, or a single test in `OpsTests`, that asserts each default with the plan's section 13 table as its source.

### L1. A resume code can be refused mid-op when wear rounds the max armour down

`CampaignCode.Encode` stores wear as `Math.Round(wear * 255)`, so a decoded part can carry up to 0.5/255 more wear. `MechStats.MaxArmor` is a rounded float. With two armour parts fitted (treads + slag), the decoded max can land 1 below the encoded one. A save carrying full armour (`CarriedArmor == max`, the state right after `StartOp` or a full repair) then fails `Validate` inside `Decode` (`CampaignCode.cs:109`, check at `CampaignSave.cs:102-106`): "op armour above the mech's maximum". This is rare, but it rejects a legitimate code.

**Fix:** in `Decode`, before `Validate`, clamp `CarriedArmor` and `CheckpointArmor` to `new Campaign(s, rules).MaxArmorNow()` while `InOp` (the same clamp that `ClampCarried` does). Or encode wear with `Math.Floor`. The issue goes away when slice 9 removes wear.

### L2. EX-7 leaves two hand-editable states open

The checksum is unkeyed, so this only blocks accidents. Both checks belong in `OpProgress.Validate` (`OpProgress.cs:71` and `:87`):
- **`Done` is not closed under `Requires`.** A code with `Done` = op 4 only validates, and its `UnlockedBy` opens op 5. Add: every done op is `Unlockable(id, Done)`, i.e. `(Done & ~UnlockedBy(Done)) == 0`.
- **A first run can sit past raid steps that never paid.** For example, op 2 at `Step` 4 (the uplink) with `Paid[1] == 0`. On a non-Sweep op every raid step before `Step` has its `Paid` bit, because a first-run completion always sets it, so add: on a non-Sweep op, every raid step `i < Step` has `StepPaid(Op, i)`. That makes a skipped route invalid.

### L3. `StartOp` has no mid-raid guard

`Campaign.cs:251`: `LeaveOp` refuses while `Save.InRaid`, but `StartOp` on the op in progress will reset `Step` and `CarriedArmor` to the checkpoint during a raid. The death is not counted, and the `InRaid` mark stays set. Slice 6a's flow should never call it there; the guard is cheap.

**Fix:** `if (Save.InRaid) return "in a raid";` at the top, plus one assertion in `LeaveOp_IsRefusedMidRaid…`.

### L4. EX-3's `AliveAtActivation` was not added, and the hand-off does not say so

EX-3 asked for `OpId`, `StepKind`, `Present` and `AliveAtActivation`. The code has the first three (`Campaign.cs:382-386`), and the BOARD hand-off lists the deviations without naming this one.

**Fix:** either add the field and require it for `Take` on the last step, or write on BOARD.md (and in the `RaidResult` comment) that `Present`, meaning the pilot extracted, covers it in Hardlight because a dead mech cannot extract. Either way slice 6a needs to know.

### L5. An op crate also sets the climb's `CrateTaken`

`BankExtract` (`Campaign.cs`, the shared extract) sets `Save.CrateTaken = true` for any crate item, including one banked inside an op. While the climb path and ops coexist, which lasts until 6a, an op crate stops climb crates until a climb completes or a death drops the level.

**Fix:** in `BankExtract`, set `CrateTaken` only when `!Save.Ops.InOp`; `CompleteRaid` already sets `CrateOps`. Low priority, because 6a retires the climb path.

### L6. `LeaveOp` then `StartOp(id, newSeed)` rerolls `OpSeed`

`Clear()` zeroes the seed, and the caller supplies a new one. Spec section 5 says the Bazaar stock "is fixed per op, so leaving and returning doesn't reroll it". Read strictly, that covers leaving the op too. The cost is high: the op restarts at step 0 and paid steps replay at 60%. But code v5 is being fixed now, and a per-op seed later would mean code v6.

**Fix (cheap):** derive the seed instead of taking it, for example `OpSeed = mix(Save.ClimbSeed, id)`. Alternatively, record for kr0 that leaving the op may reroll the stock.

### L7. `MinStartArmorFrac` changes the spec's "armour as it was"

Spec section 5 says a relaunch resumes "with armour as it was". The 25% start floor (EX-5) is a rule addition. It is named and tunable, which is right, but it belongs on plan section 16 (Open for kr0) and gets GDD wording when 6a makes it playable.

### L8. Documentation nits

- `hardlight-tdd.md:179`: the `CampaignCode` bullet still says "versions 1 and 2 still read" and does not list the op block in the byte layout. Make it "versions 1 to 4 read with `OpProgress.ForOldSave`; version 5 appends the 29-byte op block". The `CampaignCode.cs` header comment has the same gap.
- `CampaignCode.cs` keeps "An in-raid mark is never stored (a code is a garage state)". That is still true for `InRaid`, but a v5 code now carries a mid-op position. Say so.
- Optional: rename the field `CampaignSave.Ops` to `OpState` or `Progress` (matching `Campaign.Progress`) while no v4 file exists yet. Today it compiles, but any later `Ops.Count` written inside `CampaignSave` will bind to the field and fail with CS1061. The rename changes the JSON key, so do it now or never.

## Open questions for kr0 (via the architect)

- May a pilot refit in the garage mid-op? `Buy` and `Fit` have no `InOp` guard. The spec puts refits at the Safehouse and repairs in the garage between ops. A refit only clamps armour down, so this is not an exploit, just an unwritten rule.
- One op in progress at a time, with `LeaveOp` first (already on BOARD.md).

## Hand-off

- **Implementer:** H1, M1 and M2 are required. L1 to L3 are quick, and I recommend doing them now. L4 to L8 are notes and doc edits.
- **Verifier, after the fixes:** run the Core and Hardlight EditMode suites (`CampaignOpSaveTests` and `OpsTests` under both fixtures, `HardlightBlackoutTests`, `HardlightLoopTests` resume and interrupted tests, `CampaignCodeTests`), and confirm the JsonUtility `uint` round trip.
- The juicer and game-feel do not apply, since this slice has no Player moment.
- This was round 1 of at most 3.

## Round 2 (diff `8b34946..HEAD`: 56d1158, d75e632, 29bdf35)

**Verdict: changes needed, one line.** All round 1 findings are fixed. One test that this round edited now contradicts the code (R2-1). `npm test` passes, and nothing was compiled.

### Round 1 findings: status

| Item | Status |
| --- | --- |
| **H1** | Fixed. The hand offset is now `- 10 - OpBlockBytes`, with OpBlockBytes now 33. The comments are updated, and BOARD.md claims the file. |
| **M1** | Fixed. `ToLoadout` and `CompleteRaid` both gate the crate on `StepKind.Uplink`. The tests now cover a crate stripped on the Convoy and on the Strike, and kept on the uplink raid. |
| **M2** | Fixed. `OpsTests.Defaults_MatchThePlan` pins all nine Campaign-block defaults. |
| **L1** | Fixed. `Decode` clamps the op armour to the decoded max before `Validate`. The guard on `Op` and `Step` keeps `ToLoadout`/`CurrentStep` from indexing out of range on a bad block. |
| **L2** | Fixed. `Validate` now rejects an op marked done before the ops it needs, and a first run that sits past a raid step that never paid. Both are tested. The `Paid` bits always come from a real full-pay extract, so states the real flow produces still validate. |
| **L3** | Fixed. `StartOp` refuses while in a raid, and this is tested. |
| **L4** | Answered in the `RaidResult.Present` comment: in Hardlight a dead mech cannot extract. |
| **L5** | Fixed. An op crate no longer sets `CrateTaken`, and this is tested. |
| **L6** | Fixed. `SeedBase` is drawn once and kept for good, and `OpSeed = Ops.SeedFor(base, id)` (SplitMix, range 1..MaxSeed). `Validate` checks that `OpSeed` matches. The code block carries `SeedBase`, and OpBlockBytes went up by 4. Tested. |
| **L7** | Moved to plan section 16, item 10. |
| **L8** | Fixed. The field is renamed `OpState`, and no `.Ops` references remain outside the net test fake. The TDD and the code comments are updated. Garage refit and one-op-at-a-time are now plan section 16 items 11 and 12. |

### R2-1. `StartOp_OnTheOpInProgress_ResumesItNeverRestarts_AndKeepsTheOpSeed` now fails (must fix)

`CampaignOpSaveTests.cs:88-89`. The line added for L6, `LeaveOp(); StartOp(2, 5555)`, restarts op 2. That is correct: `StartOp` takes the not-in-op path, which sets `CarriedArmor = MaxArmorNow()`.

The next, unchanged line still asserts `ArmorNow() == Max(Floor, 30)`, but the value is now `Full`: 100 on Hardlight, 80 on Variant. The test fails on both fixtures.

**Fix:** move the `ArmorNow` assertion up, so it runs straight after the resume check (`StartOp(2, 999)`), before `LeaveOp`. Optionally, after the restart, assert `Step == 0` and `ArmorNow() == Full`, since a left op starts over at full armour.

### Checked, no finding

- **New code compiles as written.** `SplitMix` is in `Metr0niks.Core` and has an `(int)` constructor and `Range(int, int)`. `unchecked(seedBase * 31 + id)` compiles. Inside `CampaignSave`, every reference uses `OpState`.
- **The other new and edited tests pass when traced by hand on both profiles:**
  - `EachOpHasItsOwnSeed…`: `Clear` keeps `SeedBase`.
  - `TheOpsCrate_IsOnItsUplinkRaidOnly…`
  - `AnOpsCrate_LeavesTheClimbsCrateMarkAlone`
  - the `Validate` additions: op 1 and op 4 done, which the closure check refuses; step 4 with the Convoy unpaid.
  - the JSON and code round trips, which now put `CrateOps` in by hand.
  - `ACodeWithABadOpBlock`: the offsets are unchanged.
- **Older steps of the Validate test still fail for the reason they name.** The new unpaid-step check runs after the step, checkpoint and seed checks.
- **No file has to be migrated.** No v4 file without `SeedBase` exists, because `PersistCampaign` is still off.

The implementer fixes R2-1, then the verifier runs the Core and Hardlight EditMode suites. This was round 2 of at most 3.
