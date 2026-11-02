# Hardlight Raid M1: reviewer, round 1 of 3 (2026-11-02)

Scope: `git diff origin/main...hardlight -- unity/ art/hardlight` (implementer commits 8dc4851..f5e1d59, juicer commits 608e6e2..584f8bb), read cold against the M1 plan on `BOARD.md`, `tests/reference-sim/sim.js` (T), the plan-mode reports `feedback/synthetic/game-feel/2026-11-02-hardlight-slice-plan.md` and `feedback/synthetic/narrative-consistency/2026-11-02-hardlight-slice-names.md`, and TDD-D26.

**Verdict:** the rules and view split is clean. `Hardlight.Sim` has `noEngineReferences`. The juicer's commits leave `Sim/` alone (they touch only `Runtime/`, `Runtime/Feel`, `Runtime/Dressing` and `Shaders/`). The feel layer only reads sim state. Camera effects are applied in begin/end camera rendering and then put back, so they never reach `HlInput.Aim`. No `Time.timeScale` and no `UnityEngine` in Sim. No Dictionary or HashSet iteration drives sim order. Two things stand between kr0 and a start-to-extract run: **difficulty with no armour recovery (H1)** and **chained jump-jets letting the mech fly (H2)**. Everything else is Medium or Low.

Severity: **High** blocks kr0 playing start to extract, or breaks a plan rule. **Medium** should be fixed in M1. **Low** can be fixed when convenient or noted.

## Juicer pass (newest)

| # | Sev | Where | Problem | Action (owner) |
| --- | --- | --- | --- | --- |
| J1 | Low | worktree `unity/ProjectSettings/ProjectSettings.asset` (unstaged) | The juicer note says "now restored", but `runInBackground: 1` is still set. It is the only real content change among the seven line-ending files. | Verifier: do not stage any of `ProjectSettings/` or `Settings/`. Revert `runInBackground` to 0, or keep it on purpose and record that. |
| J2 | Low (scope) | `Runtime/Dressing/HlDressing.cs` (401 lines) | Street dressing (signs, shutters, graffiti, crates, cables, light pools) is level art. It is not in the juicer's M1 list. kr0's "looks like the ink concepts" ask justifies it, but the plan does not. | Architect: add one line under the M1 plan saying the dressing is accepted. |
| J3 | Low (feel) | `HlDressing.cs:108` crates and bins at the wall foot | They have no colliders, so the 5 x 5 m mech foot walks through 1.3 to 1.5 m crates, and shots pass through them. This reads as clipping at the chase camera's height. | Juicer: keep crates out of the mech's walk band. Either place them where `Nav.Stand` fails (a wall foot under 2.5 m from the face) or hide them while the mech overlaps them. |
| J4 | Low | `HlCameraFx` / `HlFeel` hit-stop | This is fine: it uses `unscaledDeltaTime`, holds views only, and the sim keeps ticking. The only note is that `holdMechPos` freezes the Breaker for up to 80 ms while the sim mech moves up to 0.64 m, so the mech pops when the hold ends. | Juicer: optional ease-out over 1 or 2 frames. |

## Implementer pass

### Playability (kr0: start to extract)

| # | Sev | Where | Problem | Action |
| --- | --- | --- | --- | --- |
| H1 | **High** | `HlTune.MechArmor` 100, `DroneShotDmg` 7, `DroneFireEvery` 1.25; no healing anywhere in `Sim/` | The T numbers are kept, but T's recovery is gone. In T a mech gets `pods.perWave` 1 (+0.4 chance) repair pods healing 40% each, and an Elite drops a repair pod (`T.elite.pods`). In M1 the whole raid has an armour budget of 100. Each drone in sight deals about 5.6 dps, and waves hold 22 drones in total. The autopilot dies on waves 2 to 5 on every seed, and kr0 was at 9 armour by wave 2. game-feel's plan review listed "armour recovery with no pods" as not judged. As built, kr0 cannot reach extract. | Architect/kr0 decide; implementer builds. Suggested M1 stand-in, marked "until M2 pods" in `HlTune`: restore 40% armour on `WaveCleared` (T's one pod a wave), or refill at each breather. Add a test that armour rises after a wave clear. Then rerun the five-seed autopilot and record survival per wave. Do not lower `DroneShotDmg` first: it is T's number. |
| H2 | **High** (rule and fun) | `Raid.cs:165` jet | The jet needs `JetCd<=0 && Over<=0` but **not `Grounded`**. If you chain Space every 1.2 s, each cycle gains about +15 m (0.6 s at Vy 20 / g 6, then 0.6 s at g 30), and the jet heat of 10 per 1.2 s is below the 20/s drain. A mech that is not shooting can climb without limit, even above the grid top, because `Blocked` clamps to `H-1`. Walkers can never reach it, and the climb (GF-6) means nothing. | Implementer: require `p.Grounded` (or give one air jet that resets on landing). Add a test: a second Space press in the air does not raise `Vy`. |
| M1 | Medium (fun) | `HlRunner` pacing log | Camera-based first contact was 19.9 s, against the 10 s fun criterion. The longest gap is not reported. Wave 1 drops at 1 s, but 60 to 100 m out behind the Undercity walls. | Verifier/game-feel: measure on the verifier run. If it is still above 10 s, the implementer lowers `SpawnFar` for wave 1 only, or puts wave 1's drop in line of sight of the insertion. |

### Rule mismatches against T and the plan

| # | Sev | Where | T or plan | Hardlight |
| --- | --- | --- | --- | --- |
| R1 | Medium | `HlTune.TorsoTurn` 5, `LegTurn` 7 x 0.6 = 4.2 | T `player.torsoTurn` 11, `legTurn` 7; the plan has neither | Unplanned change. It drives the "legs and torso apart" criterion and the juicer's torso-lag reticle, so it is probably intended. Record it in the plan or as a `HlTune` comment with its reason. |
| R2 | Low | `HlTune.EliteScrap` 2 | T `elite.scrap` 1.5 | Use 1.5, or note it. GF-8 only sets health and damage. |
| R3 | Low | `RaidCombat.knockBot` / `stepKnock` | T: only a Perfect knock breaches (`knockBot(...,perfect)`), with `launchDmg` 26 per voxel; the knocked bot takes no damage | A Good knock also puts 45 structural into a chunk. The knocked body takes 10 damage (`HitKind.Impact`), and that kill also earns the +15% demolition scrap bonus, which T gives only for collapse or hazard. Decide; if kept, record it under GF-5. |
| R4 | Low | `RaidEnemies.stepDrop` | T drop-in damage is 10 x `emul(b)` within 1.2 units | Not x `EliteDmg`. |
| R5 | Low | `Raid.moveMech:145` | T has no slow while the ring is up | Top speed x0.7 during the ring. Not in the plan; note it or remove it. |
| R6 | Low | `firePile:103` reach | T `d > reach + b.r` | Adds `+ MechRadius` (2.4 m). This is reasonable for a 10 m mech; note it. |
| R7 | Low | Dash | Plan GF-1: "durations set so the length lands"; T 12 x 0.15 = 1.8 u = 11.25 m | 22 m/s x 0.4 s = 8.8 m (the plan's own number, so this is a plan inconsistency, not an implementer error). |
| R8 | Low | Collapse | T `collapse.botDmg` 80, `playerDmg` 40, `gravity` 22 | `LandEnemyDmg` 400 (kills an Elite at 320), `LandMechDmg` 30, `FallGravity` 30. Fine for "a span kills something"; note it. |
| R9 | Low | Tick order, `Raid.Step` | T: flow, players, bots, separate (mechs vs every bot, mech vs mech), remove dead, **wave**, shots, scrap, **collapse last** | Hardlight: players, **collapse and landings**, flow, **wave before bots** (a spawn acts on its spawn tick), bots, separate (walkers only, no mech vs mech), orbs, scrap, remove dead. This is fine for a separate game; mech vs mech separation is needed before co-op. |
| R10 | Low | `HlTune.ScrapMagnet` 3 x 4 = 12 | x6.25 would be 18.75 | Note it. |

### Determinism and multiplayer readiness

| # | Sev | Where | Problem | Action |
| --- | --- | --- | --- | --- |
| D1 | Medium | `HlTune.MechSpeed` is `public static float` | Mutable global tuning outside `StateHash`. A sweep that sets it leaks across tests, and two raids in one process (host plus replay check) can disagree. | Make it const, or move sweepable numbers onto a per-`Raid` tune object that goes into the hash seed. |
| D2 | Medium | `Raid.StateHash` | Leaves out state the rules read: Mech `Grounded`, `DashT`, `JetT`, `ShoveT/X/Z`, `Cool`, `Retract`, `PileT`, `ComboT`, `Prev`, `AimX/Y/Z`; Enemy `Vx/Vy/Vz`, `Cd`, `KnockT`, `KVx/KVz`, `KStruct`, `Dropping`, `Marked`, `Elite`, `Strafe(T)`, `Cx/Cz`, `StuckT`; Orb velocity and `Life`; Scrap velocity and `Settled`; Raid `WaveT`, `ExitT`, `Done`, `Queue` contents, `EnemyIds`; chunk `Timer`, `DropV`. A desync shows up ticks later and points at the wrong tick. | Hash every field a rule reads, or document which are derived. Add a test that flips one omitted field and expects a different hash. |
| D3 | Low | `System.Math.Sin/Atan2` throughout | Not bit-identical across Mono, IL2CPP and ARM. TDD-D26 is host-authoritative with snapshots, so replay only has to match on the same build. | Write in TDD-D26 that `StateHash` equality is a same-build guarantee. |
| D4 | Low | Single-pilot assumptions | `pickSpawn` falls back to `Mechs[0]` even when dead. `extract` uses `?? Mechs[0]`. There is no revive (GDD-D24) and no mech vs mech push. `HlRunner`, HUD and Feel are hard-wired to index 0 (expected for M1). | List these for the M4 co-op draft. |

### Per-frame garbage

| # | Sev | Where | Problem | Action |
| --- | --- | --- | --- | --- |
| G1 | Medium | `District.Ray` (`District.cs:387`) | Allocates three arrays (`float[] o, d`, `int[] h`) per call. It is called every tick per drone (the ceiling probe), every tick by `HlInput.Aim`, and per minigun shot. At wave 5 that is about 500 calls/s, about 1,500 allocations/s, inside the sim. | Unroll into scalar locals. |
| G2 | Low | `HlHud.Tick` | Sets `comboX.text`, `wave.text` (interpolated) and `scrap.text` every frame, which allocates strings. | Set them only when the value changes. |
| G3 | Low | `InputLog.Record` | One new `PilotInput[]` per tick, kept forever (about 1 MB per 5 min). | Use a flat `List<PilotInput>` with stride `Players`, or a capped ring for the runner. |
| G4 | Low | `firePile` `new[] {2.5f, 6f}`; `Nav.Flow` `foreach` over `IList<int>` (boxed enumerator); `HlAutopilot.Steer` `new[] { gn }` | Small, once per heavy or once per second. | Static arrays; an index loop. |

### Missing tests (the plan says one per rule)

| # | Sev | Rule | Gap |
| --- | --- | --- | --- |
| T1 | Medium | Auto-extract after wave 5 banks the scrap; `RaidLost` banks 0 | No end-state test. This is the path kr0 needs. |
| T2 | Medium | Wave N spawns in band N (plan test list) | Only band 1 is tested (`Spawns_LandOnStandableNodesFarFromTheMechs`). Add bands 2 to 5, or a run that records the band of each spawn. |
| T3 | Medium | Elite: double health, +25% ram damage (GF-8) | Only the wave table is checked. Spawn an Elite and assert `MaxHp` 320 and a ram of 27.5. |
| T4 | Low | The last 2 of a wave are marked (GF-7) | Not tested. |
| T5 | Low | Overheat during the ring is a Miss; `HeavyDenied` when not charged; Perfect raises the combo; combo decays at 16 s; ATB x1.25 at combo 4 | Not tested. |
| T6 | Low | Kill scrap: Perfect x2, Elite, combo %, collapse +15%; magnet and pickup | Not tested. |
| T7 | Low | Drone orb hits a mech for 7; a span landing hurts a mech for `LandMechDmg`; `unstick` redeploys after 6 s | Not tested. |
| T8 | Low | The replay test runs 20 s with no collapse or knock in it | Extend it to a run with a span drop. |

## Checked and fine

- `PilotInput` is quantized: move to 1/256, aim to 1/16 m. The move vector is world-space with the camera yaw applied on the client, which works for network input. Presses between ticks are latched.
- The ring windows match T to the tick at 60 Hz: Perfect at plus or minus 5 ticks, Good at plus or minus 18, auto-Miss at 1.3086 s against 1.31.
- Heat, lockout drain, ATB, combo, stagger, hit order (grade, stagger, resist, rounded once) and drone and walker scrap ranges match T.
- The wave table and drop order (boss slot, walkers, drones) match T.
- Pillar: one Perfect is 150, equal to `PillarHp`; minigun is 22/s, so 6.8 s.
- Span rule: a cap holds while either pillar stands; a span falls when an end cap loses both.
- The juicer left `Sim/` alone: `git ls-files -s` hashes are recorded and the diff confirms it.
- NC-2: no HUD string says "police", "Breaker", "Blackout" or "Netsight".

---

# Round 2 of 3 (2026-11-02)

Scope: commits 2248aab, 19caa27, f707414, aab5406, 322991c (implementer) and 40e18b4, 9bcbabe (juicer), read against the round 1 table above and the implementer's round 1 note on `BOARD.md`.

**Verdict:** every High and Medium from round 1 is fixed or has a stated reason. The juicer's two commits change only `Runtime/Feel` and `Runtime/Dressing`, and still only read sim state. The new sim rules (wave repair, drone wind-up, marked range, spawns in sight) are deterministic, use the one RNG, and each has a test. Nothing new blocks kr0 from playing start to extract. What is left: two fun risks for game-feel and kr0 (the 19.9 s gap and how easy orbs now are), and three Low items.

## Round 1 items, status

| Item | Status |
| --- | --- |
| H1 armour | Fixed. `waveRepair` restores 40% on `WaveCleared` (marked "until M2 pods"), capped at max, with the `Repaired` event and two tests. With the balance lever the autopilot extracts on 3 of 5 seeds (0 of 5 before). |
| H2 jet | Fixed. `Mech.JetReady` allows one jet per airtime and resets on landing. It is hashed and has two tests. |
| M1 first contact | First contact improved to 2.4 s. The longest gap is still 19.9 s (see N2). |
| R1 to R10 | R2, R4, R5, R10 brought in line with T. In R3 the impact damage and its bonus are gone, as in T; the half breach on a Good knock is kept under GF-5. R1, R6, R7, R8 are kept with reasons in `HlTune`. R9 adds mech vs mech separation. All acceptable. |
| D1 | Fixed. `HlTune.MechSpeed` is const; `Raid.MechSpeed` is set per raid and hashed. |
| D2 | Fixed, with one leftover (N4). |
| D3, D4 | Documented (the comment in `StateHash`; the D4 list on the board for M4). |
| G1 to G4 | Fixed. `District.Ray` uses a scalar `Slab`, equivalent to the old slab test. The HUD sets text only when a value changes. `InputLog` is one flat list. `LanceHeights` is static, `goal1` is reused, and `Nav.Flow` uses an index loop. |
| T1 to T8 | Covered by 19 plus 3 new tests in `Tests/HardlightReviewTests.cs`: end states, bands 2 to 5, wave 1 in sight, Elite health and ram, marking, heavy denied, combo, Perfect-kill scrap, orb damage, replay with broken chunks, wind-up, dash beats an orb, marked drone closes in. Not covered: combo decay at 16 s, ATB x1.25 at combo 4, `unstick`, span landing on a mech (Low). |
| J1 | Fixed. `runInBackground` is no longer changed; only line endings remain in the seven unstaged files, and none of them is staged. |
| J3, J4 | Fixed. Crates are trampled by the mech's foot (`HlDressing.Tick`, view only, with dust and chips), and the hit-stop eases out over 30 ms. `HitStopEasesOutWithinTwoFrames` now passes at 0.03 against the 2-frame limit of 0.0334, which also clears the failure the implementer reported from 40e18b4. |

## New findings, newest first

| # | Sev | Where | Problem | Action (owner) |
| --- | --- | --- | --- | --- |
| N1 | Low (perf) | 40e18b4 `HlDressing.BuildCrates` | Each crate is now its own GameObject and MeshRenderer, adding draw calls to the 2,024 already counted at wave 5 (the SRP batcher should absorb them, since they share one material). `Tick` loops over every crate each frame; this is cheap and allocates nothing. | Verifier: report the crate count and draw calls in the wave 5 fps run. If it is in the hundreds, the juicer should cull by distance or batch per street region. |
| N2 | Medium (fun) | 19caa27 / aab5406 pacing | The longest stretch with no enemy in view is 19.9 s, against the 15 s criterion (it was 30.9 s), around waves 4 to 5 while the podium band is out of sight. The measurement came from an autopilot run with unlimited armour, so it is a proxy for a human run. | game-feel (build mode) grades it. If game-feel blocks on it, the implementer either brings the marked range (`MarkedRange`) in earlier or redeploys any hunting enemy that has been out of sight for 10 s. |
| N3 | Medium (fun, decision) | aab5406 `HlTune` drone numbers | Drones now fire every 2.2 s, their orbs fly at 10 m/s, the hit box is 2.2 x 4.5 m, and each orb follows a 0.45 s still wind-up. Orbs are now 1.25x the mech's speed (T: 1.93x). From 40 m an orb takes 4 s, so any sidestep beats it, and drone threat is now only at close range. The autopilot surviving 3 of 5 seeds suggests that a human who dodges may find drones trivial and the raid easy now that the repair is in. These are the coordinator's prototype numbers, away from T. | game-feel: judge drone threat on captures or a human run. Architect: list the drone numbers and `WaveRepair` under Open questions so kr0 sees that they replace T values. |
| N4 | Low (determinism) | 2248aab `Raid.StateHash` comment | `Enemy.LastGrade` is listed as "views", but `killBot` reads it (`LastKind == Heavy && LastGrade == Perfect` doubles the scrap), and it is not hashed. `Mech.Cue` only gates the `HeavyDenied` event, so it is fine to leave out. | Implementer: hash `e.LastGrade` and correct the comment. |
| N5 | Low (perf) | 19caa27 `pickSpawn` first pass | It now runs a voxel line-of-sight ray for every in-band nav node 60 to 100 m out (or 40 to 90 m for wave 1), on every spawn (one per 0.8 s while a wave drops) and every redeploy. That can be about 1,000 rays, roughly 100k cell steps per spawn, in a single tick. | Implementer: log the slowest `Step` during a wave 4 drop. If it is over about 2 ms, sample candidates (for example, check line of sight only on up to 64 random in-band nodes drawn from `Rng`, keeping it deterministic). |
| N6 | Low | 19caa27 `pickSpawn` first pass when `first` | The wave 1 path skips the path-length check and ignores `walks`. This is harmless today because wave 1 has only drones, but a later wave table with a walker in wave 1 could drop it on a ledge it cannot leave (`unstick` would catch it after 6 s). | Implementer: apply `walks` (require a finite `PathMetres`) in the first pass too. |
| N7 | Low (view) | 19caa27 `HlRunner` autopilot yaw | With F9 on, the camera swings toward the torso aim at 120 deg/s. This is fine and view only; noted because the pacing numbers now depend on it. | None. |

## Determinism and separation check (round 2)

- The juicer's commits change no file under `Sim/`.
- The new sim code uses only `Rng` (the drone cooldown jitter and spawn choice), and iterates lists in order.
- `Wind` is hashed. `DroneTell` and `Repaired` are appended last in `HlEv`, so existing event values are unchanged.
- The feel layer reacts to `DroneTell` and `Repaired` with views and sound only.

Open after round 2: N2 and N3 go to game-feel and kr0. N1, N4, N5, N6 are Low and go back to the implementer and juicer. One review round is left; after it, whatever remains goes under Open questions on `BOARD.md` for kr0.

---

# M2 round 1 (2026-11-02), read at 7e51f34

Scope: `git diff 4839bdb..7e51f34`, only what could break kr0's playtest or the save: the EX-1 write order, per-mech banking, pod reachability, the prompt keys, the death reset, and the title -> garage -> raid -> report loop. Style and Low items skipped.

**Verdict:** the loop holds. No High. Two Medium items, both on the save file, that kr0 could hit in a playtest.

| # | Sev | Where | Problem | Action |
| --- | --- | --- | --- | --- |
| M2-1 | Medium | `TitleScreen` NEW CAMPAIGN -> `HlGame.NewCampaign` -> `Store.Write` | Overwrites the existing save with no confirmation and no backup, whether it is kr0's live campaign (one stray click or Enter on the title loses the climb) or a file that failed Validate (the plan says a bad file is never silently swapped; here the user chose it, but the evidence is gone). | Implementer: on NEW CAMPAIGN when a file exists, rename it to `player-0.bak.json` (or ask "Replace level N, bank B?") before writing. Same in `ResetBrokenSave`. |
| M2-2 | Medium | `HlSaveStore.Write` (unguarded); called from `DropIn`, `OnSim` Extracted, `EndByDeath`, `NewCampaign` | An IO failure (locked file, full disk, a sync client holding `player-0.json`, `File.Replace` quirks) throws. At `Extracted` it throws inside `HlRunner.StepOnce`'s event loop: `ended` is already true so the report still shows, but the bank is not on disk and the player is never told; the remaining `SimEvent` listeners for that tick are skipped. At `DropIn` it throws from the button handler after the in-raid mark is set in memory. | Implementer: catch in `Write`, set `LastError`, toast it in `HlGame`, and keep the state in memory so the next write point retries. Add a test with a read-only `SaveDirOverride`. |

## Checked and fine

- EX-1 order: the in-raid mark is written in `DropIn` before `run.Restart` and the first tick; `RaidLost` -> `Lose` -> one write; `Extracted` -> `Advance` -> one write holding bank, level + 1, wear and the cleared mark. The report counts up from `BankBefore` to the bank already on disk. `Write` goes through `.tmp` then `File.Replace`/`Move`; a leftover temp never replaces the save (tested).
- `Validate` covers version, bank 0..MaxBank, level and highest 1..5, level <= highest + 1, seed, unknown or duplicate or unowned or wrong-slot parts, Mk 1..3, wear 0..1 and NaN. `Migrate` turns JsonUtility's `""` back into null. A failed file shows the error and RESET THE SAVE; CONTINUE is hidden.
- A raid left mid-way loads as a death (`ResolveInterrupted`, written at once). Death: level to 1, scrap lost, no wear, seed kept before the climb's first extract. Climb complete: level 1, new seed, everything kept.
- Per-mech banking: `extract()` gives floor cubes (with `Worth`) to the nearest mech; `Advance(raid, idx)` banks `Mechs[idx].Scrap` and wears that player's fitted non-starter parts; tested for two mechs and two files.
- Prompt keys: Enter or numpad Enter latches `Extract`, F latches `Overtime`, read on the next tick; `updateChoose` checks Overtime first, then Extract or the 6 s timer. Latches are cleared each tick so a stray Enter in the garage cannot carry into the raid. A death from an orb still in flight during the prompt is an ordinary death, not a softlock. Esc pauses the sim and the timer. The autopilot answers Extract.
- Pods: `podNode` only takes nodes with a finite flow distance of 25 to 55 m from a mech, and nav nodes next to a 2 m riser are not standable, so a treads build can walk to every pod. A wave with no candidate drops nothing and moves on.
- Loop: Title -> Garage (auto-creates a campaign if none) -> Drop in -> raid -> `ended` 1.6 s -> Report -> Garage; Esc steps back from Garage and Report; Abandon counts as a death. Raid input is polled only in a live raid, so menu clicks reach the UI. A script reload during Play disables the runner with a warning instead of throwing per frame.
