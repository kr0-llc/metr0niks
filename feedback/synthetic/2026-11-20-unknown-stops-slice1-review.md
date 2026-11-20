# Review: Unknown stops slice 1 (commit 45eb4734), round 1

Reviewer, 2026-11-20. Checked against GDD-D153 (decisions/gdd-decisions.md), the BOARD plan (Plans, "Unknown "?" stops", slice 1), `design/prototypes/hardlight.md` and `hardlight-tdd.md`. I could not compile it (there is no Unity or dotnet here), so I read the C# by hand. `npm test` passes on this tree. `tests/reference-sim/sim.js` has no campaign or stop rules, so there is nothing to port-compare.

**Verdict: ship with fixes.** I found no compile errors and no byte-layout bugs, and the draw matches D153 (3). One rule mismatch (co-op vows) must be fixed or explicitly ruled on before slice 2 builds on it.

## What I checked and found sound

- **Compile.** Static field order in `Ops.cs`: `All`, `Built` and `Districts` each come from a static method and none reads another at type init. `ResetBuilt` reads `Districts`, which is declared later, and that is legal. The `Stops.Built(StopType)` method and the `built` field do not clash. `StopType?` lifts correctly in comparisons and in `HlGame.CurrentStop`'s conditional. Every needed `using Metr0niks.Core` is there (HlGame.Ops.cs, SafehouseScreen.cs, the new test files). No `Stops`/`StopType` name clashes with another type anywhere under `unity/Assets`. `SplitMix` is a mutable struct held in a local, which is fine. Every API the tests call exists with a matching signature: `BeginRaid(int,int,int)`, `ResolveInterrupted`, `OpFlow.Extracted`, `CheckRoomStamp`, `SafehouseScreen.Create/Show/Title/Cards/Repair/Continue`, `Campaign(save)`.
- **Renamed or removed callers.** A grep of all `*.cs` under `unity/Assets` (and of `tools/`, `tests/`) finds no live `SalvagePending`, `VowAsked`, `VowAnswered`, `MarkVowAsked`, `StepKind.Safehouse/Bazaar/Salvage`. Only comments remain. All callers of `Vows.Offer` use the new 4- or 5-argument form, so no old 3-argument call can silently bind `step` to `run`. `OpFlow.Views` is sized from the enum, so it follows the renumbering. Mission kinds 0 to 2 keep their bytes; only `Hold` moves. The Protocol 28 bump is conservative and correct.
- **Resume code v11.** `OpBlockBytes` = 33 + 4 + 8 + 4 + 3 + 8 = **60** (it was 63). Encode and decode go in the same order: flags gain `WipeFlag` 8, `Run` replaces the pending-salvage int32, and 3 stop bytes follow the vow mask. `Validate` keeps `StopDone` (route length 6 or less), `Exposed` (5 bits) and `StallBought` (3 bits) inside a byte, so the `(byte)` casts never truncate a valid save. The unknown-flag check now allows bit 3. The tests cover the dev flag at offset +5 and the Wipe bit.
- **CampaignSave 6 to 7.** The routes keep their stop positions (op 2: steps 1 and 3; op 4: steps 2 and 4), so a v6 op in progress still validates: its checkpoint is still an Unknown step and its `Paid` bits fit. Old `VowAsked` JSON is ignored by `JsonUtility`.
- **The draw against D153 (3):**
  - Equal odds among built types not yet drawn this run.
  - Extra stops draw from every built type.
  - A test table with nothing built falls back to the Chapel.
  - `Run` goes up only on the fresh-start path of `StartOp` (a first run, a Sweep, or after `LeaveOp`). The resume branch returns before the increment, so a refused start counts nothing. Death, quit, crash and code load leave it alone.
  - `Clear` drops `StopDone`, `Wipe` and `StallBought` but keeps `Run` and `Exposed`.

  I ported `SplitMix` and `TypeAt` to JS. The fixed-seed tests come out as follows:
  - Over 3,000 runs: step 1 981/999/1020, step 3 1025/987/988, both inside the ±90 band.
  - "New run" sees 3 types within 30 runs.
  - On the 4-stop route the first three stops are always distinct, and the 4th draws all 3 types.
  - With Chapel and Defector built, only Chapel and Defector appear.
  - Across 30,000 campaigns at run 1 the split is 10131/9941/9928, so there is no seed bias.
- **Determinism.** Nothing changed under `Sim/`. No floats in the draw, and no clock or Unity reads in Core. The detmath ban check passes.
- **Docs.** `hardlight-tdd.md` §8 (saves, code) and §10 (tests) and `hardlight.md` were updated. The GDD was not touched (gdd-keeper folds it later, as planned).

## Must fix (implementer)

1. **Co-op Chapels still offer vows, which breaks D153 (10) ("repair, no vows"), and a comment claims otherwise.**
   - Where: `unity/Assets/Core/Campaign/Campaign.cs:444-448` (`VowOffer` says "Solo only: a co-op Chapel has no vows" but reads the solo `CurrentStop` and has no co-op gate), `:457-459` (`SeeSafehouse`), `:469`/`:484` (`TakeVow`/`SkipVow`), and `unity/Assets/Hardlight/Runtime/Ui/SafehouseScreen.cs:438` (in co-op it still lays out vow cards and blocks Repair and Continue until a vow is answered).
   - Effect: in a co-op session a Tithe vow still pays +100 scrap into the bank.
   - What to do: give `VowOffer`/`SeeSafehouse`/`TakeVow`/`SkipVow` the same `coop` flag as `SafehouseRepair`, and have `HlGame` pass `CoopStops` (null offer, nothing collected, `TakeVow` refused).
   - Test: in `HardlightUnknownStopTests` or `HardlightSafehouseVowTests`, a co-op Chapel shows no cards, Repair is live, and `TakeVow` is refused.
   - If the architect instead rules that "vows sleep in co-op" (the GDD-D144 behaviour, `VowText.CoopSleeps`) still holds under D153 (10), correct the comment at :444 and record the ruling on BOARD. One of the two must happen; today code and comment disagree.

## Should fix (implementer, this slice or as slice 2's first item)

2. **Co-op-ness is read from live link state, and part of the stop flow ignores it.**
   - Where: `HlGame.Ops.cs:147-149` (`CoopStops = InCoop || Link.Feed != null`).
   - Once slice 2 builds the Defector, two things go wrong:
     - A link that drops while the pilot stands at a stop flips the title from CHAPEL to the solo draw mid-visit. That breaks the fun criterion "a death never changes what a stop showed".
     - `VowOffer`/`SeeSafehouse` read the solo draw while the title and repair read co-op.
   - What to do: decide co-op once, on arrival at the stop (for example a flag set in `ShowRestStop`), and have every stop call read that one value.
3. **No v6 to v7 migration test for an op in progress.**
   - `CampaignSave.cs:149` sets `Run = 1` only when `InOp`. Nothing tests a v6 save stood at a stop: it should migrate to Run 1, pass Validate, and keep its step and checkpoint.
   - The migration also drops the old answered-offer bits, so a migrated mid-op save is offered the vows again at a stop it had already answered (D153 (9): never repeat a choice). The impact is low because `PersistCampaign` is off.
   - What to do: add the test to `VowsTests` or `CampaignOpSaveTests`, and accept the re-offer in a comment (or mark `StopDone` for the checkpoint step on migration).
4. **A code can resume an op whose district is not built.**
   - `OpProgress.Validate` does not check `Ops.DistrictBuilt`.
   - `OpFlow.SoloDrop` (`OpFlow.cs:187`) and `HlGame.PickOp` (`HlGame.Ops.cs:170`) gate only `Startable && !Playable`.
   - So an edited `HL1-` code (the FNV is a checksum, not a lock) with op 3 in progress drops straight into op 3's Sabotage.
   - What to do: in both guards, send a not-`Startable` op in progress to the city map so it can be left, or refuse it in `Validate`. Add a test.
5. **`RulesProfile.SalvageAlertUp` is now dead.**
   - Nothing reads it, but `OpsTests.cs:89` still asserts it is 1 and `TestProfiles.cs:21` sets it.
   - What to do: retire it, or comment it as retired with the Salvage yard (GDD-D153), and drop the assert. RulesProfile is not the implementer's claimed file, so hand this to whoever holds it.
6. **Stop types are build data, but codes are not versioned by them.**
   - `Stops.built` decides the draw, and the code stays version 11 when slice 2 or 3 turns a type on.
   - So a slice-1 code at a Chapel can reload in a slice-2 build as a Defector, with that stop's `StopDone` already set. The stop changes type, and its one choice reads as already made.
   - What to do: either bump `CampaignCode.Version` in the slice that builds each type, or accept this in the TDD (§8) as a known cross-build reroll. This is a question for the architect and for the exploit-hunter's D153 (9) audit.

## Nits (juicer or implementer, no round needed)

- `SafehouseScreen.cs:438` comment "a Bazaar or Salvage stop never has one" is stale.
- `SafehouseScreen.cs:457`: the non-Chapel note reads "The Unknown isn't built yet". Juicer: replace it with the stop type's line.
- The route chip and route line read "Unknown", where D153 (11) asks for "?". `PlayerWords.RestStopCaps`/`RestStopNext` still say "REST STOP". Both are already listed for the juicer on BOARD.
- `DevConsole.OpError` only special-cases op 2, so `op 3` now answers "its district is not in this build". That is fine, but the dev console help could say so.
- The three new `.meta` files have no trailing newline. Unity rewrites them; this is harmless.

## Missing tests vs the plan

- In the plan's `StopsTests` list, "run count never on a code load" and "on a restart" are covered (`ACodeLoad_…`, `LeavingAndStartingAgain_…`). The co-op cases are covered only for the type and repair, not for vows (see item 1).
- The plan names `Runtime/Feel/Tests/HardlightChapelFeelTests.cs` for the juicer. It is untouched here, which is expected before the juicer pass.

## Fun risk

None new in slice 1: every stop is still a Chapel, and the only player-facing changes are the CHAPEL title, the "not built yet (the X district)" line and the new NextOpsLine. Item 2 is the fun risk to close before slice 2 ships the Defector.

## Open questions (for the architect, then kr0 if needed)

- Item 1: under D153 (10), is co-op "no vows offered" or "vows sleep"?
- Item 6: version the code per built stop type, or accept the cross-build reroll?
