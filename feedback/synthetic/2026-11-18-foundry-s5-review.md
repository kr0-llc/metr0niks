# Foundry slice 5 (Strike) review, 2026-11-18

Reviewer: Metr0niks reviewer (read-only). Range: `96dc380c..HEAD` (329045d8, 58cb6774) on `foundry-s5`. Read against build plan sections 6 and 13, GDD-D129/D131, TDD-D37. Nothing was built or run (no Unity in this thread); findings are from reading the code and the tests.

Verdict: rules match the plan on every number. One real softlock and a few correctness and fun risks to hand back. The Uplink path stays byte-identical on reading.

## Findings, newest problem first

### High

1. **Softlock: a site whose support chunks are shot down before planting can never be blown.** `RaidStrike.cs:148` skips a leg whose chunk is not Standing or Creaking, so `plantTarget` returns null for it forever. A one-leg site (the chimney, the pump house) has no fallback. Players or an enemy can break a standing chunk with fire, and the Strike has no timer and no other exit (`Choosing` and `Extract` exist only on the Uplink path). `blown` then stays below `Strikes.Count`, the pickup never lights, and the raid cannot end except by death. Fix: when every leg chunk of an Open site is Falling or Gone, count the site as Blown (pay `ChargePay`, no `Collapse`, check `lightPickup`), or keep it plantable at the leg's footprint. Add a test that breaks the chimney base with `District.Damage` and asserts the Strike can still finish.

### Medium

2. **Double damage on the same collapse.** `blow` hits every enemy in the footprint with `LandEnemyDmg` (`RaidStrike.cs:235`, 400) and every mech with `ChargeMechDmg` (`:229`) the moment the fuse ends. About 1 s later `ApplyLandings` (`RaidWorld.cs:202`) crushes the same footprint again (`LandEnemyDmg`, and `LandMechDmg` 30 on a mech, gated by `LandCd`, which the blast does not set). A mech standing there takes 40 + 30. The plan says the support breaks "as a collapse (GDD collapse damage, `ChargeMechDmg` 40)", so the intent is a single collapse hit. Decide: either the blast hit replaces the landing hit (set `m.LandCd` in `blow`) or the blast hit goes. The test (`HardlightStrikeTests.cs` `TheCollapse_HurtsAnEnemyAndAMechInTheFootprint`) asserts only `>= ChargeMechDmg`, so it hides this.
3. **Blast damage lands before anything falls.** The hurt happens at detonation, but the chunks only start creaking then (`CreakTime` 0.9 s, then fall). A mech 2 m off a base takes 40 with no visible cause; the planter who walked away "as the chimney comes down behind me" can still be hit if inside the pad. Consider applying the hurt when the support lands, or at least telling the juicer the damage precedes the fall by `CreakTime`.
4. **Blast area and collapse area disagree.** The hurt box is the bounding box of the site's support chunks plus `ChargeBlastPad` 2 (`:212-231`). The drop set (`collapseSet`, `:247`) also takes base chunks within `CollapseR` 2 and everything stacked on them. A mech under a stacked or neighbouring chunk gets only the landing hit; one in the pad but under nothing gets 40 for no collapse. Use the drop set's footprint for both.
5. **`PlantR` to the footprint edge: acceptable, with a limit.** `ReachSq` (`:158`) measures to the chunk's bounding box, which fits an 8 m chimney base (a centre-measured 4 m would make the leg unreachable). It is the right call for ground blocks (12 m street chunks, `HlTune.StreetChunk`). The risk is an L-shaped or large prop chunk: its bounding box includes air, so a mech can plant "within reach" at a corner nowhere near a leg and, if that corner is more than 25 m from the guards, plant unseen (the quiet bonus). Also the planter ends 4 m from the edge but the blast pad is 2 m, so a normal plant is outside the hurt box. Recommend: keep, but document the deviation in the plan or as a TDD row (hardlight-tdd Foundry rules), and add a test that the reach to a leg of the real Foundry district is not met from a point more than `PlantR` from every cell of the chunk (cell test instead of box test) if sites have non-convex chunks. Ask kr0 if the bounding-box reading is acceptable; it changes a plan number's meaning.
6. **Disarm range is not "standing on the charge".** `stepCharge` (`:189`) counts any awake, alerted enemy within `PlantR` of the footprint edge and within 8 m height; a drone hovering 4 m off the wall disarms. The plan says "an enemy on the charge". Probably fine for play (it makes charges guardable), but it is a loose reading; a tighter radius or a "ground enemy only" rule would honour the text. Flag for kr0 / architect, no code change needed if accepted.

### Low

7. **`collapseSet` includes `Rubble` in the stacked filter (`:263`) but `District.Collapse` rejects Rubble (`District.cs:478`)**: dead branch, harmless. Rubble sitting on a collapsing base falls through `Settle` anyway.
8. **Perf: `District.Collapse` runs `Settle()` (a whole-district BFS) once per chunk** in the drop set (dozens of chunks on one tick, `District.cs:476-483`). Spike, not a determinism problem. A batch overload (mark all Creaking, one `Settle`) would remove it.
9. **Duplicate source of truth.** `District.FillSupportChunks` fills `Site.SupportChunk` (`District.cs:95`) but `RaidStrike.initStrike` recomputes every leg's chunk with `SupportChunkAt` (`:76`) and never reads `SupportChunk`. Harmless; use one.
10. **`SupportChunkAt` is evaluated when the raid first steps, not at district build.** If a chunk is already broken by then (a Dev op, a test) the leg is -1 and the site is unplantable (same softlock as finding 1). Covered by the fix for 1.
11. **Quiet bonus is paid on the plant tick, before `updateGarrisons` runs that tick** (`Raid.cs:222-223`): a mech seen on that exact tick still earns the bonus. One-tick window; acceptable, mention only.
12. **`finalDone` is redundant** (`lightPickup` can run only once because `blown` only rises); keep as a guard, no action.
13. **Arrays sized by `Mechs.Count` at init** (`plantT`, `pickT`, `plantAt`): safe while the mech count is fixed per raid; would throw if a mech ever joins mid-raid.

## Checked and correct

- **Uplink / Undercity byte-identical.** `HashStrike` returns at once when `Strikes.Count == 0`; `Strikes` fills only in `initStrike`, which runs only for `RaidKind.Strike` (`RaidObjective.cs:16`). `FillSupportChunks` returns on `Level.Mission == null`. No golden or test data file was touched; the only test edit is `HardlightRaidSpecTests.cs` (Strike now has guards, other kinds unchanged). The new `AnUplinkRaid_HashesNoStrikeState` test is shallow (it asserts `Strikes.Count == 0`, not hash equality); the existing golden tests carry the real check.
- **Numbers match plan section 13**: `PlantHold` 4, `FuseTime` 25, `DisarmHold` 3, `ChargeMechDmg` 40, `PickupHold` 2, `PlantR` 4 (`MissionTune.cs:46`). New tunables (`ChargeBlastPad`, `CollapseR`, `PickupR` 4) are appended at the end of `MissionTune`, as TDD-D37 requires; the plan's section 13 table does not list them yet: add three rows.
- **Hold resets**: letting go or walking off zeroes the hold (`:130-136`); the plant is credited to the first mech to reach 4 s (holds are per mech, not pooled: a two-mech 2 s + 2 s does not plant; fine, say so in the spec).
- **Quiet bonus once per site** (`QuietPaid` survives a disarm and a replant) and only when `Alerts == 0`. **Double response**: `Alerts >= 2` sets `Mul = 2`; `RaidGarrison` reads `Mul` for both rate and cap (`:110,:112`) and hashes it. **Final response once** (`finalDone`, test checks "never again" over 30 s). Wave 3 size, `Counts` + `Roster`.
- **Disarm** excludes shut-off (`Off > 0`), dropping and unalerted-guard enemies; the timer resets when the enemy leaves; a disarm clears the plant state and does not repay.
- **Pickup**: `updatePickup` runs only when `PickupOn`; `Extract` button and `Choosing` exist only under `WavesOn`, so there is no extract without planting all three (the plan's exploit). Any one mech holding 2 s extracts everyone; matches the spec.
- **Determinism**: only `Rng.Range` in `pickAroundSite` (the raid's stream, tick order), `Chunks` list order for `collapseSet`, no trig, no Linq in sim, no clock. `dropSet` is cleared per call.
- **Collapse and nav**: `District.Collapse` only sets Creaking and calls `Settle`; the fall, `Clear`, `NavDirty` and rubble landing then follow the existing `Step`, `LetGo`, `TryLand` path, so nav rebakes and `RefreshFlow` (`Raid.cs:221`) behave as for any collapse. `LastBy = by` credits the planter (`OnBreak` stats, kills). Chunks already made Creaking by an earlier `Settle` in the same loop are skipped by `Collapse` (state check), so no chunk is let go twice.
- **Hot files**: `Raid.cs` (+1 line, the hash call), `District.cs` (+31, all additive), `MissionTune.cs` (+4, appended). Ownership fine for a slice 5 thread.

## Tests

Good: plant reach and hold, letting go, fuse, all three gallery legs, enemy and mech damage, disarm and the post guard, quiet bonus once and not after an alert, pay, double response, pickup lit once and wave-3 size, extract after `PickupHold`, no pickup early, three seeds in six orders, co-op hash replay.
Gaps (hand to the implementer):
- no test for a support broken by fire before planting (finding 1);
- no test that the blast and the landing do not double-hit (finding 2);
- no test that nav is dirty after a charge collapse (`District.NavDirty` or a path through the fallen site);
- `TheCollapse...` asserts `>= ChargeMechDmg` only; make it exact once finding 2 is settled;
- the 20-seed sweep is `Explicit` (about 30 s a seed), so default runs cover seeds 1 to 3 only: the plan's "seeds 1 to 20" is met only when the verifier runs `StrikeSweep`;
- `QuietBonus` test sets `Alerts`/`State` by hand rather than playing an alert; acceptable but not a play path.

## Unity compile risk

`PlantHoldPlayTests.cs` uses `HlInput.Read(r, 0)` (public, `HlInput.cs:147`, matches `IInputSource`), `InputTestFixture`, `Keyboard`, `Press`/`Release`; the PlayMode asmdef references `Hardlight.Runtime`, `Unity.InputSystem` and `Unity.InputSystem.TestFramework`, so it should compile. Items to confirm in the Editor: `InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>()` (the fully qualified name is fine), `Setup()` is `public override` (the base is `virtual public void Setup()` in the Input System test fixture), and `RaidSpec.Uplink(2).With(...)`, `r.ClearEnemies()`, `r.Strikes`, `PlantShare` are public (they are). In `RaidStrike.cs`, `Emit(...)` calls pass ints for float parameters (fine), `h.U(s.State)` widens a byte to ulong (fine), `using Hardlight.Gen` supplies `Site` and `MarkKind` (check that `MarkKind.Support` exists in `Gen/RaidGen.cs:9`; it does). No compile blockers found by reading; the verifier's EditMode run is the proof.

## Scope and docs

No scope creep. Docs owed: add `ChargeBlastPad`, `CollapseR`, `PickupR` to plan section 13; record the edge-measured `PlantR` (finding 5) and the loose disarm range (finding 6) in the TDD (`hardlight-tdd.md` Foundry rules) so kr0 can accept or reject them.
