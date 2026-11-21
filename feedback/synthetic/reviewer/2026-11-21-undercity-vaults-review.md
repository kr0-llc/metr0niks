# Review: Undercity vaults and cameras (GDD-D166), branch `vaults`

Reviewer, 2026-11-21, round 1 of 3. Read cold against the GDD-D166 row (EX-1 as kr0 changed it: the doors seal at the Uplink's activation), BOARD.md "Undercity vaults and cameras: plan" with the implementer and juicer notes, `design/prototypes/hardlight.md` and `hardlight-tdd.md`. No code edited.

**Diff used:** `git diff origin/main...HEAD` (three dots, merge base `0c709161`). The branch is **42 commits behind `origin/main`**, so the two-dot diff you named also shows main's newer work reversed (DevConsole, HlOutskirts, the Foundry walk fix, HlRain, garage files and more look "deleted"). The slice itself is 42 files, about 2,700 lines.

**Verdict: concerns.** No blocker in the rule core. Two items must be fixed before land (R1, R2). R3 is a rule mismatch with a one-line fix. The rest are low.

## Findings, most urgent first

| # | Sev | Where | What | Fix |
| --- | --- | --- | --- | --- |
| R1 | high (land) | `Net/HlBuild.cs:14` | The branch's protocol is 31 and main's is 32. This sim change adds Vault and Camera marks and a new hash term, but the protocol was never bumped. A guest on main and a host on `vaults` would pass the join check and then desync on the first breach or broken camera. | After the rebase, set it to 33 with a "GDD-D166 vaults, sim change, no message change" note. |
| R2 | high (land) | the whole branch | 42 commits behind main. Main touched `RaidGen`'s neighbours (FoundryGen, FoundryStructure, DistrictProfile), `RaidConvoyStops`, `MissionHud`, `NetsightScreen`'s neighbours and the preflight linux tick-3600 pin (`3231134e`). The "goldens unchanged" proof was made on the old base. | Rebase onto main, don't merge the old tree. Rerun GoldenHash, the Foundry Convoy pair, the autopilot runs and the preflight tick-3600 pin on the rebased tree. A camera that autopilot fire breaks within 3,600 ticks moves the pin legitimately (+2 Crackdown); re-record it with a reason if so. |
| R3 | medium (rule) | `Sim/RaidItems.cs` `shellImpact` (about line 258) | GDD-D166 (5): "one hit from **any** weapon or heavy breaks a camera". The mortar (Active) breaks none. The implementer noted this deviation (BOARD note 5), but no decision covers it, and `hardlight-tdd.md` lists every `camRay` site without saying the mortar is left out. | Add `camBlast(s.By, s.X, s.Y, s.Z, r)` in `shellImpact`. It runs in `updateShells`, before `updateVaults`, so tick order holds, and it hashes only once a camera falls. Add a test. Alternatively, ask kr0 to change the wording to "any gun or heavy". |
| R4 | medium (determinism, fragile) | `Sim/RaidVaults.cs:77-79, 99-126` | `initVaults` runs lazily on first use: a view getter, `camRay`, or `updateVaults`. It reads `Level.Grid` (`WatchersOf` LoS), which is the same grid `District` mutates. Today it always runs before any damage: weapons call `camRay` before `District.Damage`, and tick 1 has no damage. A future path that damages voxels before the first `camRay` or `updateVaults` (a constructor-time collapse, a dev op, a lab spawn) would give a host and a guest different watcher sets, and the hash would not catch it until a camera matters. | Call `initVaults()` eagerly at the end of the `Raid` constructor (after `RefreshFlow`/`initConvoy`) and make the getters plain. The hash is unchanged (`HashVaults` is still gated). |
| R5 | low (garbage) | `Runtime/Feel/VaultFx.cs:374`, `Sim/RaidVaults.cs:95` | `foreach (var v in raid.Vaults)` over `IReadOnlyList<Vault>` boxes an enumerator every frame in `Hold()`. `VaultsLeft` does the same wherever a view polls it. | Use index loops, as `NetsightVaults.Cracked` already does. |
| R6 | low (garbage) | `Runtime/Feel/VaultFx.cs:426` | While a mech is in reach, `KeyMap...Label(Act.Use).ToUpperInvariant()` and the concat in `VaultFeel.Prompt` allocate two strings a frame. | Cache the label, and rebuild only when `KeyMap` changes or the prompt first shows. |
| R7 | low (perf, moves hashes if changed later) | `Sim/RaidVaults.cs:307-330` | `pickSquad` pass 0 runs a `Los` per ring node per living mech, uncapped, on every breach and every queued drop (up to 4 a breach). `podNode` caps pass 0 at 64 candidates. | Cap it the same way (or stride the nodes) **before land**. After land, any change re-picks nodes and moves hashes. |
| R8 | low (perf) | `Sim/RaidCombat.cs:192-193` | The pile casts the same `District.Ray` twice per lance height (once for `propRay`, again for `camRay`/`vaultStrike`). | Reuse `pw` from the line above. |
| R9 | low (rule edge) | `Sim/RaidVaults.cs:259` with `RaidItems.dropCrate` | Solo: crack the podium vault (the crate lies at the door, unopened, `CrateItem` still 0), then kill the Elite. `crateWanted()` is true at both drops, so two crates fall. The pilot can open one; the other ends as `CrateLost` on the report, a phantom loss. This follows the D166 wording ("has no crate item") but reads badly. | Make `crateWanted` also count crates on the street and a living `CarrierId` against the pilots who still want one. It is a no-op for every old raid, so the goldens hold. |
| R10 | low (Gen) | `Gen/VaultSites.cs:81-97` with `WatchersOf` (108-124) | Cameras are placed per vault in mark order, but watchers are re-derived as "the 2 nearest with a line". Vault B's new camera can be nearer to vault A's door than A's own cameras. A then takes B's camera, and A's own camera mark is orphaned: it is not in `Raid.Cameras`, so it is never drawn and cannot be broken. Shared cameras show one watch line on Netsight (`VaultCamera.Vault` is the first vault only). | Either give `Camera` marks a `Holds[0]` = vault mark index and make `WatchersOf` prefer them, or add a VaultSites test that every Camera mark VaultSites adds is some vault's watcher, over seeds 1 to 300. |
| R11 | low (rule edge) | `Gen/VaultSites.cs:53-78` | About 1 seed in 150 (60 and 210) puts two street vaults in one band. D166 (1) says "one each in bands 2, 3 and 4". | Open question for kr0 (below). Accept the fallback and add "nearly always" to the row's text, or leave that band empty (3 vaults). |
| R12 | low (rule edge) | `Gen/VaultSites.cs:105, 235-245` | `CameraPoint` puts the lens at mark Y + 1.5 = door floor + `up` + 0.5, so cameras sit 8.5 to 12.5 m up, not 8 to 12. | Run `up` from 8 to 11, or set the lens at +1.0. Check the VaultSites test bound. |
| R13 | low (show) | `Runtime/Ui/NetsightVaults.cs:24, 82` | D166 (6): Netsight shows "the vaults left". The card says "VAULTS n OF 4" with n = **cracked**, which reads as progress, not as what's left. | Have game-feel or kr0 pick one wording ("VAULTS 3 LEFT" or keep it) and match the row. |
| R14 | low (view timing) | `Runtime/Feel/VaultFx.cs:278, 304, 160-165` | The nudge counts on `Time.unscaledDeltaTime`, so it can fire under a solo pause. `OnSim(WaveCleared)` also fires during a rejoin fast-forward unless `SimEvent` is muted there. | Tick the nudge on the sim tick (`raid.Tick` delta) or skip it while `HlGame` is paused, and ignore `WaveCleared` while fast-forwarding (`Silent`). |
| R15 | low (API) | `Sim/RaidVaults.cs:30-52` | `Vault` and `VaultCamera` have public mutable fields (`Cracked`, `HoldTicks`, `Broken`...) handed to views through `Raid.Vaults`. No view writes today (checked VaultFx and NetsightVaults). | Make the setters `internal` (tests share the assembly via InternalsVisibleTo, as `vaultStrike`/`camBlast` already do). |
| R16 | cosmetic | `Sim/RaidCombat.cs:110` | The shotgun's `camRay` line is indented one level short. | Indent it. |

## Missing or weak tests

- `HardlightVaultTests.cs:283` `ASweep_PaysTheStashAtTheSweepShare` is a tautology. It asserts `round(10 x SweepPay) == 6` itself and never runs the Sweep bank (`Campaign.CompleteRaid` / `SweepScrap`). Drive a Sweep raid's bank with the stash in the wallet.
- `:358` `TheSquad_LandsFromTheBreacher_35To55m_OutOfSight` checks only the distance. Add the LoS assert (no living mech's eye sees the landing node), since that is the rule's point.
- `:183-211`: the winch hook and the buster blast are tested only through the `vaultStrike` hook. Only the pile goes through the real fire path (`:213`). The plan asked for pile, winch and buster at 2.9 and 3.1 m. Add `fireWinch` and `fireBuster` cases at the door (they cover the call sites in `RaidItems.cs:178-179` and `RaidCombat.cs:135-137`).
- No mortar-on-camera test (R3).
- `:740`: the co-op test runs two `Raid`s in one process with the same inputs, so it can only fail if the code itself is nondeterministic. A `NetCoreTests` loopback pair with a hold and a breach would cover the input path (`Ext` Use bit) too. Optional.
- No test that a stray minigun ray past a camera breaks it in a raid that never visits a vault, and that this moves the hash (the gate in `HashVaults`). Cheap, and it documents why goldens can move.

## Checked and fine

- No `UnityEngine` in `Gen/VaultSites.cs` or `Sim/RaidVaults.cs`. The one `Dictionary` (`initVaults` `camOf`) is lookup only and never iterated.
- Draws: the stash, pod type and extra come from `VaultStream(seed, index)` (`SplitMix`), the squad nodes from the raid `Rng` inside `updateVaults`/`breach`, in vault-list order, once a tick, after `updateCrates`. Weapons record strikes in `updatePlayer` earlier in the same `Step`. `VaultSites` uses its own `Rng(seed ^ 0x7A17)` after the layout and writes no voxel.
- Hash gate: `HashVaults` writes nothing until `vaultsTouched` (a hold tick, a breach or a broken camera). `squadQ`, `capBumpUntil`, `squadNext`, holds, cameras and `Enemy.Vault/SquadAt` are hashed after that. `ScrapCube.Source` was already hashed.
- `crateWanted()` + `CrateItem == 0` and `SalvageRules.Pick(..., 1)` are no-ops for an old raid (one crate, id 1).
- EX-1 as kr0 set it: `VaultsSealed = Choosing || Phase >= Boss` (`ExtractPhase` Waves, Approach, Boss...), so the approach (lit, not activated) is still open, and the seal drops holds, strikes and the queue. Tests cover the seal, the queue drop and the squad surviving activation.
- Cap logic: the first drone lands while alive <= 5 (so at most 6), the rest wait for `squadRoom`, `crackPatrol` uses `min(CrackCap, CrackWaveCap) + VaultCapBonus` only in Waves before FinalClear, and tier 0 still spawns nothing (`CrackGroup[0] = 0`).
- Views: VaultFx and NetsightVaults only read sim state. Pools are reused, and the counters are taken as they stand on a raid change (no replayed breach on a late join).

## Not reviewed here

- The game-feel build report (`feedback/synthetic/game-feel/2026-11-21-undercity-vaults-build.*`, verdict `concerns`) is **untracked** in the worktree. Commit it and fold its items before the verifier. game-feel is the fun gate.
- city-planner and narrative-consistency reviews named in the plan's Specialists line are not in the branch. The Dz33 `VaultNearby` line does not exist yet (the fallback toast shows).
- Unity EditMode rerun of the vault suite after the build-audit fixes is owed to the verifier (BOARD note).

## Open questions for kr0 (if still open after round 3)

1. Mortar and cameras (R3): fix to match "any weapon", or reword D166 (5)?
2. Band fallback (R11): two street vaults in one band on about 1 seed in 150, or 3 vaults on that seed?
3. Netsight count (R13): "n OF 4 cracked" or "n left"?
