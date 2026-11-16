# Hardlight code and architecture review (2026-11-16)

kr0 on the Review Desk, 2026-11-16: "Now that Hardlight is the main game, do a dedicated code and architecture review and consolidate the code base. We might need to improve animations too. I think they are done in code rather than like part of the mesh." The spatial-grid call (`design/proposals.md`, marked Later) folds in here.

Method: three read-only reviewers (Sim/Gen/Net/Core; Runtime/UI/Dev/Lab/tests; animation) read the code on main at `ef1f34a`, every finding with file:line; the lead spot-checked the P1 and the dead-code claims. Paths are under `unity/Assets/` unless noted. **P1** risk or bug, **P2** worthwhile consolidation, **P3** nice to have. **Safe** = behaviour-neutral (goldens and tests prove it); **kr0** = needs your call.

## Size today

| Folder | C# lines | Ships | Compiles by default |
| --- | --- | --- | --- |
| `Hardlight/` | 64,000 (17,000 of them tests) | yes | yes |
| `Core/` | 2,700 | yes | yes |
| `Legacy/` | 12,800 | no | no (`METR0NIKS_LEGACY` define) |
| `MetroLab/` | 13,600 | no | **yes** |
| `Voxel2/` | 3,400 | no | **yes** |
| `FrameMech/`, `ProtofactorMech/`, `CircuitForms/` | 4,200 | no | **yes** |

The layering is sound: `npm test` already proves Sim and Gen are engine-free, Net never reaches into views, and Hardlight never references Legacy. Net only touches the `Raid` constructor and `PilotInput`. No P1 bugs in the views.

## P1: risks

1. **Co-op determinism across platforms (kr0).** The join check compares `HlBuild.Id|Protocol` (`Hardlight/Net/HlBuild.cs:12`, `NetSession.cs:30`), and the id is `date.commit`. `Core/Det/StateHasher.cs:6` says determinism holds for one build on one runtime, and the Sim calls `Math.Sin/Cos/Atan2` about 50 times (RaidBoss, RaidEnemies, RaidBulwark). A Mac pilot and a Windows pilot on the same build id can drift apart, because each platform's C math library may round differently. Options: refuse cross-platform joins (add OS and CPU to the id; cheap, blocks Mac+Windows co-op), or make the Sim's trig platform-proof (a lookup table or fixed-point angles; a few days, re-records the goldens).
2. **Unstable sort in the Sim (safe, re-record if it moves).** `Hardlight/Sim/Raid.cs:751` `nearestShare` uses `Array.Sort(key, idx)`, which is unstable; two nodes at the same distance can order differently on another runtime. Sort by (distance, node id).

## P2: consolidation

**Old labs compile into every Hardlight Editor reload (kr0).** MetroLab, Voxel2, FrameMech, ProtofactorMech and CircuitForms (about 21,000 lines, 17 assemblies) have no define gate, and MetroLab, FrameMech and ProtofactorMech reference `Hardlight.Runtime`, so each Runtime change recompiles them and a Runtime refactor can break them. Gating them the way `Legacy/` is gated (one `METR0NIKS_LABS` define, `tools/legacy.mjs`-style on/off, `npm test` check) is reversible and keeps the files; it speeds reloads and frees Runtime to change. What they use from Runtime: `HlLook.ActorLayer/MakePaper/ActorLinePx/JfaFirstStep`, `HlShaderRefs.Find`, `Hardlight.InkKit`, and MetroLab's `HlRunner`.

**Sim**
- `Raid.cs` (978 lines) splits by pure moves into partials: types (8-117), powers and Blackout (371-570), waves (572-668), spawning (669-825), flow fields (826-900), hash (920-978). (safe)
- The node-picking scan is copied about six times (`Raid.cs:686-735`, `RaidEnemies.cs:86-101`, `RaidExtract.cs:271-316`, `RaidPods.cs:83-105`) with the line-of-sight test inlined three times. One `MechSees` helper and one candidate gatherer. (safe)
- `Raid.Dist2` exists but about 50 inline squared-distance copies and 39 `Sqrt(dx*dx+dz*dz)` remain; `Forward()` is re-inlined in RaidBoss, RaidBulwark, RaidEnemies, RaidTick. Replace only where the float expression is identical, so the hash cannot move. (safe)
- `Gen/Rng.cs` is a second copy of `Core/Det/SplitMix.cs`, without the `hi <= lo` guard (`Pick` on an empty array divides by zero). Add the guard; Gen stays reference-free. (safe)
- **Spawn hitch:** `pickSpawn`, `pickNear` and `podNode` cast line of sight from every nav node to every mech on each call, which matches the 232 ms 200-mob spawn hitch in `research/2026-11-13-mob-performance.md`. Cache the candidate list per tick and band; the `Rng` draws stay the same. (safe)

**Views and UI**
- UI builders (`Img`, `Label`, `Box`) are copied in `HlHud.cs:916,929`, `Ui/HlUi.cs:42,54`, `Ui/NetsightScreen.cs:77`, `Feel/HlFeelHud.cs:66`, `Feel/FlagView.cs:223`, `Feel/HlPodHud.cs:71`. Use `HlUi`. (safe)
- Sprite-from-pixels boilerplate in six files (`FlagView`, `HlFeelHud`, `HlPodHud`, `NetsightArt`, `GarageScreen`, `HlBlackoutFx`); `Ink/Kit/InkUiArt.cs:14` already has the helper. "Make a primitive, take its mesh, destroy it" appears about 15 times: one cached `PrimitiveMeshes`. (safe)
- Crew pink and the "Metr<color=#ff4f9a>0</color>niks" markup are typed out by hand in 15+ places; `Color Hex(string)` is defined four times. One `Brand` class. (safe)
- The ink look is set in three layers, each overriding the last (`HlRunner.cs:135-141`, `Feel/HlLook.cs:239-262`, `HlRunner.cs:147-200`); the pre-v2 values are dead by default and F11 flips the A/B in the shipping build. One source of truth. (look-sensitive: tech-artist, check against the boards)
- `Garage/GarageMech.cs:66,77` scans every material in memory (`Resources.FindObjectsOfTypeAll<Material>`) twice per uncached mech build: a garage hitch. Register owned materials instead.
- `Ui/PartnerCard.cs:99,118` rebuilds two strings per partner per frame; gate them on change as `HlHud` does.
- `HlHud.cs` (1,056 lines): split tips (716-856), build, and `ExtractHud` (971+) into partial files. (safe, but the UI redesign thread will touch this file: do it with them)

**Tests**
- About 12 copies of `Idle(Mech, byte)`, 14 of `Quiet()/Solo()/Pair()` raid factories and 4 of `Drone(...)`: one shared `RaidFixtures`. (safe)

## P3: dead code and leftovers (all safe)

- **Dead in Sim and Core:** `HlTune.WaveRepair` (`:40`), `HlTune.PodFall` (`:112`, still named in the TDD), `RulesProfile.ExtractDelay`, `Loadout.HandPowers/PowerCount`, `NetsightRules.InHand`, `District.IsGrounded`, `Nav.ColOf`, `RaidExtract.ApproachT/ChargeT`, `RaidStats.SrcContract`, `NetCode.Alphabet/IsCode`, `NetHost.DevCarried`, the unused `share` parameter of `RaidWorld.Push`, `Core/Det/ParkMiller.cs` (Legacy-only; move it to Legacy).
- **Dead in views:** the Scenario-mesh path in `Ink/Kit/Breaker.cs:207-262` (only Legacy's own copy calls it, and its resource is gone); `DistrictView.ApplyOverride`, `GarageKit.ClearCache`, `NetsightDash.DashCount`, `HlDayNight.DayCells`, `TipNudges.IsNudge`, `LobView.LaunchOf`, `SniperView.MeshOf`, `TripoRig.RepaintAll`, `JuggernautRig.StrideFor`, `Spectate.Watching`.
- **Overtime:** rules are clean. `MusicCue.Overtime` and `music-overtime.mp3` still ship; `HlEv.OvertimeStart` is never emitted (keep the id, rename it `Retired`). `SaveRecords.Overtimes` stays for the share code.
- **Ping vs Trace:** the R ability is still called Ping in code almost everywhere (`HlTune.Ping*`, `Mech.PingCd`, `Enemy.Ping`, `HlEv.PingStart`, `HlHud` ping* fields, `Sfx.PingCast`, `HlPowerFx.Hand`), now that Ping means the middle-click marker. Rename to Trace; keep every numeric id.
- **Per-shot garbage:** `RaidItems.cs:96` (two arrays per rail shot), `RaidCombat.cs:85` (`LanceHeights` allocates per access), `RaidCombat.cs:141` and `RaidItems.cs:263` (a `HashSet` per buster shot and mortar landing), `Raid.cs:744`. Reuse fields.
- Stale comments: "InkPoc" in eight Runtime files, `sim.js`/reference-sim pointers in Raid, RaidCombat, RaidEnemies. Dev hotkeys F1 (Tripo toggle, `ActorViews.cs:168`) and F9 (autopilot, `HlRunner.cs:258`) live in shipping code; move to `Dev/`. `LoopbackNet` (tests only) lives in the shipping Net assembly.

## The spatial grid (`Separate()`)

`RaidWorld.cs:84-107` is O(n²): 0.81 ms per tick at 200 enemies, 1.76 ms at 400 (gate 1 ms).

1. **Now, safe:** the sniper, latched and climbing tests on `a` don't depend on `b`; skip the inner loop when they hold (the mech push still runs). Same pairs, same order, same hash.
2. **Then, a live grid (kr0, as a TDD row):** `Push` is an exact no-op for pairs that don't overlap, so skipping them is exact. The problem is that pushes move bodies mid-pass. Keep the grid live: for each `i` in order, gather `j > i` from the cells within reach, sort by `j`, run the same filter and `Push`, re-bucket any body that moves and regather `a`'s candidates if `a` changed cell. Prove it with the brute force as an oracle: bitwise-equal positions and `StateHash` every tick, 3,600 ticks, 400 mobs, seeds 1 to 20, with the boss, Bulwark and elites; the three goldens must not move.

## Animation: yes, it is all code

You're right. All 25 game meshes in `Hardlight/Art/Meshes` are rigid (no skin, no clips), and no Hardlight code uses an `Animator`. Every actor is posed by code each frame: the mech's sine gait (`Ink/Kit/Breaker.cs:137-199`, `TripoRig.cs:212-266`), the walker's four-leg sine (`EnemyView.Tripo.cs:113-171`), the tick's tripod gait (`TickView.cs:141-196`), the sniper's IK (`SniperView.cs:196-265`) and the Juggernaut's pose function (`JuggernautRig.cs:219-584`). The one skinned try, the sniper, was reverted for CPU cost (`SniperView.cs:272-274`).

**What works:** the Juggernaut and the tick are pure functions of sim state, so they look identical on every co-op screen, for late joiners and at any frame rate, cost nothing on the network, and can't disagree with a rule. **What's weak:** the hero mech is the stiffest actor (one sine, no contact or passing poses, the rigid leg can't really bend), its gait and the walker's accumulate per-frame state so co-op partners can see different steps, timing is mixed (enemies on twos, mech and boss smooth), and every rig is hand-tuned magic numbers. Gait phase plus swing is written five times, stride four, bob and roll four, stagger lean copied word for word (`ActorViews.cs:715`, `EnemyView.Tripo.cs:125`), two-bone IK three times.

**Recommendation: a hybrid.** Authored clips drive the body (mech walk, strafe, jet and land; walker walk and ram; Juggernaut slam, roar, grab and throw; idles); code keeps aim, foot plants, recoil, pile wind-back, stagger and every sim-timed tell, layered on top. Play clips through Playables sampled from sim time (`(tick - stateStart)/60` or gait phase, never `Time.time`) so co-op stays in sync, quantised to twos for the ink look. The clips can animate the existing rigid parts' transforms, no skinning, which suits hard-surface mechs and dodges the sniper's CPU cost. Generic rigs (not Humanoid), bones named after today's pivots, clips named `<actor>_<state>`.

- **Phase 0, safe now:** one `ProcGait` (phase from sim tick, swing, lift, bob), one `TwoBone.Solve`, one `Envelope.SnapHoldEase`, shared stagger and hover; per-actor tuning structs the Lab can edit. No visual change, pinned by pose snapshot tests. Makes the mech and walker gaits deterministic.
- **Phase 1, pilot (kr0):** police walker walk and ram clips on its existing parts, A/B on F1, checked in the mob perf test.
- **Phase 2 (kr0):** Breaker locomotion clips, the biggest visible gain.
- **Phase 3 (kr0):** the Juggernaut's one-off beats; its gait IK stays.

Risks: re-rigging rigid Tripo parts can break the measured seats; skinning costs CPU at mob scale; `ActorViews.cs`, `TripoRig*` and `EnemyView*` are owned by the Hardlight lead.

## Plan

1. **Batch 1, safe, now (this thread):** Sim/Core/Gen/test-only items that no open thread claims: dead code above, the stable sort, the Rng guard, the `Separate()` hoist, per-shot garbage, Ping-to-Trace names in Sim, the `Raid.cs` partial split, test fixtures, the Breaker Scenario path, Overtime music. Each commit proven by the Sim hash diff and the EditMode suite on kr0's machine before it reaches main.
2. **Batch 2, safe, views:** UI builder, sprite and primitive-mesh helpers, `Brand`, `PartnerCard` strings, the garage material scan, the procedural animation Phase 0. Coordinated with the UI redesign and polish threads, which touch the same files.
3. **kr0 decides:** gate the old labs; cross-platform co-op; the spatial grid as a TDD row; animation phases 1 to 3; the one-source ink look.
