# Review: Hardlight code consolidation, Batch 1 (2026-11-16)

Reviewer, round 1. Change: `309c40a..82fc56f` on `claude/project-thread-q794th` (7 code commits plus the BOARD hand-off). Plan: BOARD.md "Code consolidation", Batch 1 plan and Claims. No C# compiler or Unity in this container, so the compile check below is by reading and grepping, not by building.

**Verdict: pass, with one condition.** I found no compile error and no behaviour change except the one the plan asked for (item 2, the `nearestShare` tie-break). The verifier must run `HardlightCoopReplayTests.TandemRevivePair` and the three `HardlightGoldenHashTests` goldens in the Editor before main. If one of them moves, apply finding 1.

## Findings (newest problem first)

### 1. `nearestShare` tie-break can move the long golden (determinism, needs the verifier) — `unity/Assets/Hardlight/Sim/Raid.cs:741-761`
- The old code sorted `float[] key` / `int[] idx` with `Array.Sort(key, idx)`, an unstable introsort. The new code sorts `NearKey` by `(D, N)`. When no two distances are equal, both sorts give the same order, because a strict total order has only one sorted result. The pick `nearBuf[Rng.Range(0, keep)]` draws the same number from `Rng` in both versions, so the draw count is unchanged.
- When distances are equal, the new code picks differently. `Dist2` of grid nodes against a mech can tie exactly, for example two nodes mirrored about the mech's x or z line. A tie inside the kept quarter can change which node the pick returns. Candidates are added in ascending node id (`pickSpawn`, Raid.cs:719-731), so "then node id" is the same as a stable sort by candidate order. That is the right rule to keep.
- Exposure: this code runs only on spawn passes 2 and 3. The 1800-tick goldens (`Level1Solo`, `Level3Pair`, `Level1SoloWithElite`) probably never reach those passes. `TandemRevivePair` (`HardlightCoopReplayTests.cs:27`, ends at tick 16433, reaches wave 3) can.
- **Fix if the hash moves:** pick one.
  - (a) Accept the move. Re-record it in its own commit, following `hardlight-tdd.md` section 10 "Re-record": a cause line above the constant (2026-11-16, nearestShare tie order) and a line in the TDD's golden table.
  - (b) To keep Batch 1 strictly neutral, keep the old sort on reused buffers, `Array.Sort(keyBuf, idxBuf, 0, c.Count)`. That is the same algorithm as the old full-array call. Then move the `(distance, id)` order to a later rule-change commit.
- If nothing moves, add one line to the TDD saying the order is now `(distance, node id)`, so the tie rule is written down. It currently appears only in a code comment.

### 2. Test fixtures: no behaviour change (no action) — `unity/Assets/Hardlight/Tests/RaidFixtures.cs`
- I compared every removed copy with the shared one:
  - `Idle`: the removed bodies are byte-identical apart from the extra `mx, mz` (default 0, passed straight through) and the parameter name `buttons` in Revive. No call uses `buttons:` or `b:` as a named argument.
  - `Quiet`: the removed copies are all `new Raid(Seed, players|1, waves: false)`.
  - `Drone`: the removed copies in Decision and Review are Cd 99 / Stag 100, the same as the fixture.
- No test passes `Idle`, `Quiet` or `Drone` as a method group. Doing so with the optional parameters would not compile against `Func<Mech, PilotInput>`.
- The files that kept their own helper still get their own version, because in C# a member of the enclosing class hides a `using static` import:
  - Blackout `Quiet` (God on)
  - Contract `Quiet(Contract, …)`
  - Loop `Quiet(Loadout, …)`
  - Overclock `Quiet()` (explicit ctor)
  - Netsight `Drone` (Cd 0)
  - NetsightUpgrade `Drone(4 args)`
- None of those files calls the fixture's version with a different number of arguments.
- `RaidFixtures` is `public static` in `Hardlight.Tests` and is the only type with that name. The `.meta` guid `80bbc204…` is unique.

### 3. Reused buffers: safe (no action) — `RaidItems.cs:88-89,99,266`, `RaidCombat.cs:85-86,142`
- `blastDone` is used only through `Clear()` and `Add()`, and nothing iterates it, so HashSet order cannot matter.
- Both blast loops call only `District.ChunkAtCell` and `District.Damage`. `Damage` can fire `OnBreak`, `OnBlocks` and `OnFall` (Raid.cs:189-191), but those only update stats and Bandwidth and cannot start another blast, so the set cannot be re-entered.
- `railIds` and `railSums` are cleared to 0 at the top of each shot, which matches the old `new int[3]`. Their size is 3, which matches `HlTune.RailVoxels`. Nothing keeps a reference to them after the shot.
- `LanceHeights` is read once per pile by `foreach`. It is refilled with the same float expressions (`2.5f * Move.MechScale`, `6f * Move.MechScale`).
- All three are instance fields, so parallel QA raids do not share them. `nearOrder` is a stateless static.

### 4. `Separate()`: same pairs, same order (no action) — `RaidWorld.cs:90-99`
- `Push` (RaidWorld.cs:126-135) writes only positions. It never changes `Kind`, `Latch` or `Climbing`, so testing `aStill` once before the loop gives the same skips as testing it on every pair.
- The `b` side test and the kind and armour filter keep their order. The armoured mech push for `a` still runs.
- `share` was never read: the old body already used `* 0.5f`. All 3 call sites are updated. There are no other `Push(ref` callers in Sim or Tests.

### 5. `Rng.Range` guard: neutral on every run that worked before (no action) — `Gen/Rng.cs:18`
- When `hi == lo`, the old code called `Next()` and then threw on `% 0`.
- When `hi < lo`, the old code returned a garbage int from a wrapped `ulong` modulus.
- So no run that finished before could reach either case. The Sim and Gen call sites I checked (`RaidGen`, `CityGen`, `RaidSniper`, `RaidPods`, `RaidExtract`) use constant or guarded ranges.

### 6. Dead-code removal and the rename compile clean (no action)
- I grepped `unity/Assets` for every removed symbol, including `.unity`, `.prefab` and `.asset` files. The search covered all of `unity/Assets`, including Legacy, MetroLab, Voxel2, the tests and the docs. The only hits are separate symbols that stay:
  - `Legacy/Metr0niks/Sim/Tune.PodFall`
  - Legacy `InkPoc.Breaker.PoseScenarioMesh`
  - stale copies under `.claude/worktrees/`, which are not part of the Unity project
- Breaker's `phase`, `lagPitch`, `lagRoll`, `torsoYawWorld` and `LegYaw` are still used, so removing the mesh path leaves no unused-field warning. The project has no `-warnaserror`.
- The new comparer code compiles in C# 9 under Mono:
  - `NearKey` and `NearOrder` are private nested types, so their accessibility is consistent.
  - The overload `Array.Sort<T>(T[], int, int, IComparer<T>)` exists.
  - `Raid.cs` already has `using System.Collections.Generic`.
  - `Hardlight.Sim.asmdef` has `noEngineReferences: true`, and the change adds no UnityEngine use.
- `HlEv.Retired` stays at the old position and has no other references. QA `evByType` prints names only for events that fired, and this one is never emitted.

### 7. Scope: clean (no action)
- Every file touched is in the Claims list, plus `BOARD.md` and the matching `hardlight-tdd.md` lines (the `PodFall` and `HlEv.Retired` mentions). No changes to `HlHud`, `ActorViews`, `TripoRig*`, `EnemyView*`, UI or Garage.

## Open questions
- None for kr0. The verifier owns the hash run in finding 1.
