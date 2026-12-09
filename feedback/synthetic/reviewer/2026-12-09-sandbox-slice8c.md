# Reviewer: Sandbox slice 8c (part stats per raid, protocol 154)

Uncommitted tree on `work` over origin/main `b8f79c75`, read cold against `design/plans/2026-12-09-sandbox-redesign.md` ("Slice 8c plan", "Slice 8c notes"), the 8a and 8b reviews, CLAUDE.md, `design/prototypes/hardlight-tdd.md` and the Unity sim (`Core/Campaign/Loadout.cs`, `Sim/{HlMoveTune,Raid,RaidDev,InputLog}.cs`, `Net/{NetMsg,NetHost}.cs`, `Lab/{LabKnobs,LabSession}.cs`, `Sandbox/{SandboxApp,SandboxApply,SandboxTune}.cs`). One round (kr0 2026-11-23). This slice changes no GDD rule (the defaults are unchanged), and no GDD edit was made.

Run here: `npm run simtest -- --class HardlightPartsTuneTests`: **28 passed, 0 failed** (21.8 s). Nothing else was run (no Editor).

**Verdict: pass after the must-fixes.** The sim and wire side is sound. Must-fix 1 is a sure Unity-tier red that the implementer could not see without an Editor.

## Must-fix

1. **`LabMoveTests` breaks on the new non-float field `HlMoveTune.Parts`.** `unity/Assets/Hardlight/Tests/Lab/LabMoveTests.cs:52` (`EveryHlMoveTuneFieldHasASlider`) and `:59` (`EveryMoveKnobAtMinAndMaxBuildsARaidThatSteps`) loop over every public instance field of `HlMoveTune`. That now includes `Parts`. `LabKnobs.Find("Parts")` is null, so the first test fails, and `K("Parts")` throws "no knob Parts" in the second. Fix: filter both loops to `f.FieldType == typeof(float)`, as `HlMoveTune.WireFields` and `HardlightTuneDataTests.cs:77` already do. Then grep the tests again for `typeof(HlMoveTune).GetFields` (only these two are unfiltered today).
2. **Reserve protocol 154 before the push.** This is the same reason as 8a must-fix 3 and 8b must-fix 3: a cloud thread has no ledger. Run `npm run reserve -- protocol`. If 154 is taken, renumber `Net/HlBuild.cs:14` and the eight pins.
3. **Run `npm run utest -- --changed` and attach the output before the push.** None of `LabKnobs.cs`, `SandboxApply.cs` or the Unity-tier tests has compiled yet (plan notes, "Not verified here"). The run must show must-fix 1 fixed, plus `LabTests` (the two new tests and the all-min part raid), `HardlightDevCampaignTests.DevRules_APartsTune_...`, `NetCoreRaidTests.APartsTunedSetup_...`, the `NetCoreTests` and `NetMapSyncTests` pins, and `SandboxTests` (`Apply_EveryKnobMapsToAFieldOrIsManual` over 189 more knobs). Report any failure apart from the known `SandboxTests` protocol pin (see minors).

## Minor (fold into slice 9's plan)

- **A stale protocol pin, not from this slice.** `unity/Assets/Sandbox/Tests/SandboxTests.cs:426` still expects `"protocol":151`. This is the main-tip `SandboxTests` red. Pin it to `HlBuild.Protocol` so the next bump does not break it again.
- **The `PartsTune` drop rule and the Lab's "changed" test disagree.** `PartsTune.Set` drops an entry only when it equals the part's own value bit for bit, but `LabSession.Changed` and `SandboxTune.Compare` use a 1e-6 tolerance. Suppose a slider lands on 0.55000001 for `strider.DashMul`. The raid keeps the entry, so its tune is not default and its hash moves, but the session lists nothing changed and `ToPreset` drops the key. A reload then does not reproduce the hash. Fix: snap to `Base` inside the knob's `Set` when the value is within 1e-6 of it.
- **The test proof is thinner in two places.** `TheSetupWire_RefusesAPartsBlockFromADifferentPartList` corrupts the *first* run of 4 bytes that equals `PartsTune.WireHash`. A chance earlier match would make the test throw for a different reason. Seek to the parts block instead (for example, read the tune floats with a `BinaryReader`). Also, the all-min `LabTests` assert (`Speed > 0`) holds by the clamp itself. `ATunedRaid_ClampsTheTotals` is the real proof, so do not count the Lab one as evidence.
- **Pin the wire's size limits.** `NetMsg` writes the part index as a `byte` and the count as a `ushort`, and nothing asserts `Parts.All.Length <= 255`. Add one line to `HardlightPartsTuneTests`.
- **Bars above the 200 cap.** A tuned bar may reach 400 (`TunedBarMax`), but `MechStats.StatMax` is 200 (Garage bars, `OpProgress.ArmorCap`). Carried armour is clamped through `MaxArmorNow`, and dev raids bank nothing, so no save goes invalid. Still, any HUD bar scaled by `StatMax` overflows in a tuned raid. Either cap the slider so totals stay under 200, or let slice 9's Garage editor draw against 400.
- **A cost in tuned raids only.** `HlMoveTune.IsDefault` runs on every `StateHash` and now walks a `SortedDictionary`, whose enumerator allocates. It also does a linear `Parts.IndexOf` per field per part at derive time. Neither matters at today's sizes. If a tuned co-op raid ever shows GC spikes, cache the count check first (it already short-circuits when the tune is empty).
- **Console gaps, already noted.** The bare `tune` listing and the co-op `tune profile` count (`DevConsole.cs:567`, `:646`) list floats only, so a parts-only profile in co-op reports "0 tune numbers set". `DevConsole.cs` was not claimed: fold it into slice 9.
- **The Nightly run gets longer.** `LabLiveTests.LiveKnob_EqualsRebuild` adds 378 raids of 300 ticks, and the timeout is now 30 min. It pushes at tick 0 with full armour, so it passes trivially for the part knobs. Consider skipping `PartsGroup` there, because `HardlightPartsTuneTests.AMidRunWrite_...` is the real proof.
- **Stale TDD text, not from this slice.** The TDD's Lab live tuning row still says "All 84 sliders". It should name the "Parts" group (189 knobs, outside `Groups`). Note also that `RulesHash` now covers the 189 knobs, so profile `rulesHash` values from before 8c cannot be compared with new ones.

## The design choice: `PartsTune` on `HlMoveTune.Parts`, not a separate Setup field

**Accept it.** Riding on the tune gets transport for free: the Raid constructor, `InputLog` (through `With`'s deep clone), `LabSession` and `PushLive`, profiles and the console. It also gets the dev mark for free (`IsDefault`, `SameAs`, `DevRules`, `DevSetup`, `GuestDevRoom`), with no new branch. That is exactly EX-3's ask. It has three costs, and future code must respect them:

- `HlMoveTune` is no longer "all floats", which is what caused must-fix 1.
- It now holds a mutable reference, so every clone path must deep-copy. `With` does. `FromArray` builds a fresh instance, and the reader attaches `Parts` after it. Any future clone helper must deep-copy too.
- `HlMoveTune.Default.Parts` is a shared mutable instance. The tests assert that it stays empty. Keep "never edit Default; use With" as the rule.

A separate Setup field would have needed parallel plumbing in five places and a separate dev check. That is worse.

## Checked and fine

- **Core stays engine-free.** `PartsTune.cs` uses `System` only. `StateHasher` is in `Core/Det`, so the type is in the same assembly. `Metr0niks.Core.asmdef` has `noEngineReferences: true` and no references. Sim, Net, Lab and Sandbox already reference `Metr0niks.Core`, and no asmdef changed. `NetMsg`, `HlMoveTune`, `LabKnobs` and `SandboxApply` already had `using Metr0niks.Core`. Inside `HlMoveTune`, the field `Parts` shadows the type, which is why `Metr0niks.Core.Parts.All` is fully qualified there. That is correct.
- **The defaults are bit for bit unchanged.** `MechStats.Of(l, rules)` forwards with `null`, and an empty or null tune runs the old lines verbatim, with the same per-fitted-part order of `turn *= ...`. That is pinned for every part at wear 0 and 0.4. `HlMoveTune.Hash` appends parts only when non-empty, and `Raid.StateHash` hashes `Move` only when it is not default. A default tune writes the same Setup bytes as no tune (tested).
- **Clamps.** These apply only when tuned, after the sums. No stock combination reaches them (lowest stock Speed is about 60, highest Armor about 185, lowest products 0.375 for turn and 0.55 for dash), so an override on an unfitted part changes nothing (tested). The check ranges keep the per-part multipliers at or above 0.25 (turn and torso) or 0.1 (dash), and the products are floored at 0.1, so no mech has a frozen turn.
- **Wire.**
  - The parts block sits after the tune floats, and only when the TuneBit is set. That bit is set for a parts-only tune, because `IsDefault` includes the parts.
  - The reader checks `WireHash` (FNV over the ids and field names, in a property, not a static initialiser), then `count <= MaxEntries` *before* allocating, then the index, field, repeats (via `seen`) and `CheckValue`, which refuses NaN and ±infinity.
  - Entry order is the `SortedDictionary` key order (part × 16 + field), the same on every machine.
  - Host and guest build from the same Setup, so both derive the same stats at the drop. `DevSetLoadout` is never reached in co-op (`DevConsole.cs:705` guards on `!Ctx.Net`, and `PushLive` is solo Lab/Sandbox only), so no new desync path exists.
- **Mid-run re-derive.** `DevSetLoadout` keeps the armour fraction and reads `Move.Parts`. A write without a re-derive changes nothing, and a push at the drop equals a build with the tune (both tested, in the sim tier).
- **EX-3.** There is no Cost or Rarity field. The check and `TrySet` refuse those keys. A reflection test pins that no Core method outside `PartsTune`, `MechStats` and `Loadout` takes a `PartsTune`, and that prices do not move under a full tune. Within this tree, `Move.Parts` is read only by `Raid` (the drop), `RaidDev` (`DevSetLoadout`) and the wire.
- **LabKnobs.** It builds 189 knobs in group `"Parts"` from `PartsTune.RangeOf`, all Live. `"Parts"` is not in `Groups`, and `SandboxApp.cs:632` iterates `Groups`, so the slider column skips them, while `SandboxTune`, `ToPreset` and `Compare` (which iterate `All`) carry them. `PartsGroup` is a const. `All = Build()` comes textually after `Groups`, `RestartKeys` and `SpawnKeys`, and `PartsTune.FieldNames` is that type's own static. `LabKnobs` and `HlMoveTune` are not partial. No initialiser-order hazard.
- **Docs.** The plan notes, the TDD Tuning data row and the "Constants still const" row, the `hardlight.md` console line and the BOARD claim line are all updated. Both new files have `.meta` files.

## Fix pass (implementer, 2026-12-09)

- **Must-fix 1 fixed.** `LabMoveTests` `EveryHlMoveTuneFieldHasASlider` and `EveryMoveKnobAtMinAndMaxBuildsARaidThatSteps` filter to `f.FieldType == typeof(float)`. A grep of the Unity tier for other reflection over `HlMoveTune` fields found only `HardlightTuneDataTests:77` (already filtered); `LabKnobs.T`, `SandboxApply` and the tests' `GetField(key)` calls look fields up by name, and `HlMoveTune` itself uses `WireFields` (floats only). Nothing else trips on `Parts`.
- **Must-fix 2 and 3** (reserve protocol 154, `npm run utest -- --changed`) stay with the verifier: no Editor and no ledger here.
- **Minor, protocol pin.** `SandboxTests` passes and expects `HlBuild.Protocol`.
- **Minor, drop rule.** `PartsTune.Set` drops an override within 1e-6 of the part's own value (`PartsTune.DefaultTolerance`, the Lab's `Changed` tolerance). Test: `ASetWithin1e6OfThePartsOwnValue_DropsTheEntry_SoASliderResetUnMarksTheRaid`.
- **Minor, bars above 200 (EX-6).** `TunedBarMax = MechStats.StatMax`. Test: `AFullyMaxedTunedLoadout_KeepsAllFiveBarsWithinStatMax_...` (slider and wide extremes, both ends, every bar).
- **EX-7.** `TunedDashMin = 0.31` clamps the dash product and is the `DashMul` range minimum. Test: `ATunedDashProduct_IsFlooredSoTheCooldownStaysAtLeastTheDash`.
- Run: `HardlightPartsTuneTests`, `HardlightGoldenHashTests`, `HardlightWeaponTuneTests`, `HardlightPowerTuneTests`: 95 passed, 0 failed. `detmath-ban`, `layering-check` and `report-check` pass. The Unity-tier edits (`LabMoveTests`, `SandboxTests`) are not compiled.
- Left open: the thinner-proof and wire-size-limit minors, the console gaps and the Nightly cost (slice 9).

