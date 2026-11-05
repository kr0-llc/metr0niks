# Review: Netsight ability upgrades and garage picker (round 1 of 3)

Reviewer read the whole working-tree diff cold. Nothing was compiled (no unity, dotnet or mono). Verdict: no compile blocker found by reading; 1 high, 3 medium, 3 low rule or test items.

Checked and clean: every `Bandwidth.Cost(` and `.Bw`/`r.Bandwidth` call site across `unity/Assets` (Tests, Dev, Lab, Legacy) uses the new signature and none still reads `Raid.Bandwidth`; `DrawCursor`, `HandText`, `perfectPays` callers match; `NetsightRules.cs` needs no asmdef change (same `Metr0niks.Core` asmdef, `noEngineReferences`, no engine types); `Hardlight.Sim` `AssemblyInfo` has `InternalsVisibleTo("Hardlight.Tests")` for the new `internal` `dropPod`, `perfectPays`, `nodeClearOfMechs`; `NetMsg` qualifies `Metr0niks.Core.Loadout` inside `W` where `Loadout` is a method; cost table 40/34/28, 25/21/18, 50/43/35, 20/17/14 verified by hand against `(base*pct+50)/100`; upgrade price 35/70; Ping off the hand; default hand {1,4,0}; "You need more bandwidth" exact text in `HlHud.cs:231` and `NetsightScreen.cs` Denied; Blackout shutoff (91e77c5) not touched (only the cost and spend lines of `castPower` changed); every `MigrateHand` test expectation traced by hand and passes.

## 1. HIGH (not a compile error): `unlock slot3` writes a save that fails Validate
- `unity/Assets/Hardlight/Dev/DevConsole.cs` (Unlock): `case "slot3": save.HandOpen = CampaignSave.MaxHandOpen; return "hand slot 3 open";`
- `unity/Assets/Core/Campaign/CampaignSave.cs` (Validate): `if (Hand[i] == 0) return "an open hand slot is empty";`
- Hand stays {1,4,0} with HandOpen 3, so the next `game.Save` writes a save that `HlSaveStore` (Migrate then Validate, `HlSaveStore.cs:36-37`) rejects on load. `Migrate` does not repair an empty open slot either. The plan only asked Validate to reject a non-zero entry at or past HandOpen; the extra "open slot is empty" rule is the cause.
- Do: either drop that Validate rule, or have `unlock slot3` fill slot 3 (a free unlocked power, else leave HandOpen at 2) and have `Migrate` fill an empty open slot. Add a test: `unlock slot3`, save, load, Validate null.

## 2. MEDIUM: golden hashes will fail until re-recorded (tests that cannot pass today)
- `unity/Assets/Hardlight/Tests/HardlightGoldenHashTests.cs:44,50`: `Level1SoloRunKeepsItsStateHash`, `Level3PairWithLoadoutsKeepsItsStateHash`; `Raid.cs` StateHash replaced `h.F(Bandwidth.Value)` with per-mech `h.F(p.Bw.Value)`. Known to the implementer. Verifier must re-record in Unity (`-RecordHash`, `tools/playtest/preflight-budgets.json`) in its own commit. Would not stop a compile.

## 3. MEDIUM: Supply spends Bandwidth then can drop nothing
- `unity/Assets/Hardlight/Sim/Raid.cs` (supplyDrop): `if (n < 0) return;` after `castPower` already ran `p.Bw.Spend(cost)` and emitted `PowerCast`. If no nav node is 4 m clear (all nodes dead or crowded) the pilot pays 50 and gets no pod. Do: check for a node before spending, or refund and emit `PowerDenied`; add a test. Not a compile issue.

## 4. MEDIUM: remote or edited loadouts bypass the locks in the sim
- `Raid.cs` (castSlot): `castPower(p, (Power)hand[slot - 1], x, y, z);` and `NetMsg.cs` R.Loadout accepts any `HandValid` hand, so a client sending {5,1,4} casts locked Supply and slot 3, and `NetMk` of 3 on an unlocked-never ability. GDD D79 puts the lock in the save, so this is only a co-op cheat surface today; note it for when the unlock rule exists. Not a compile issue.

## 5. LOW: `QaRunner.Hands` are 2-long arrays
- `Tests/QA/QaRunner.cs:42`: `new byte[][] { new byte[] { 1, 4 }, new byte[] { 4, 1 } }` with a loop `SetHand(k, hand[k])` over `hand.Length` is fine and compiles; just confirm the QA run still reaches its Bandwidth-spent budget (Supply was the third cast option and is now never castable by `QaPolicies.PlanCast`, so `Pick(... Power.Supply ...)` is dead code). QA metric only.

## 6. LOW: tests that depend on unseen fixtures (cannot verify by reading)
- `HardlightNetsightUpgradeTests.cs` `Coop_AKill_PaysOnlyTheCreditedPilot`: a drone at (30,9,140) hit with `hitEnemy(d, 4, 1, ...)`; passes only if the drone has `Hp=1`, is `Alive` and the pilot 1 credit path (`LastBy`) is set by `hitEnemy` (looks right) and `KillBandwidth(Drone) == HlTune.BwDrone`.
- `Coop_AChunkBreak_PaysOnlyTheBreaker`: breaks the first standing pillar with `p.Hp + 1`; if damage is armour-scaled or the pillar needs a creak step it may not break in one call.
- `Supply_LeavesTheMainRng...`: `a.dropPod()` vs `b.dropPod()` equality of `Rng.S` holds only if `supplyDrop` calls nothing that touches `Rng` (reading shows it does not).
- `NodeClear_IsFalseUnderAMech_AndTrueFarAway` silently skips its first assert when `NodeAt` is -1.

## 7. LOW: cosmetic
- `HlHud.cs` line after `readonly int[] shownPower`: the next field line is indented one space too far. Compiles.
- `NetsightScreen.Denied(int, bool, float need)` no longer uses `need`. Compiles.

## Determinism notes (no defect)
- Supply stream: `new SplitMix(Seed * 7919 + 13 + supplyCasts * 104729)` is int arithmetic (unchecked by default, as `Raid.cs:143` already relies on), `supplyCasts` hashed once above 0 (`0x5C1`), main `Rng` untouched.
- Per-mech `Bw.Value` hashed; `Loadout.Hash` adds `0xA7E` plus levels only when any level is above 1, so a default loadout hash is unchanged. `Offered` is deliberately unhashed.
- Protocol 1 to 2 and the NetMsg tail (3 hand bytes, 4 level bytes) written and read in the same order. `CampaignCode` v2 tail (4 levels, Supply flag, HandOpen = 6 bytes) read in write order; v1 codes read with defaults; `HardlightBlackoutTests` offset `Length - 10` is correct.

## Missing tests worth adding
- Save round trip through JSON (`JsonUtility`) for a version 2 save with HandOpen 3 (covers item 1).
- Supply with no clear node (item 3).
