# Review: Mob performance (views only), round 1

Reviewer, cold read. Diff `origin/main..HEAD` minus art and tuning-runs; plan on BOARD.md. `npm test` passes. Unity not run (read-only). Sim and Core are untouched, no rule changes, so no `reference-sim` comparison applies. The pacing change reads `Raid.Los` only, so it feeds nothing back to the sim.

## Must-fix

1. **The 6-builds-per-tick cap can hide a live threat.** `ActorViews.Capture` (`ActorViews.cs` ~L130) skips any enemy with no view once 6 builds are used in the tick. It does not check `e.Dropping`. The note's reason ("they are still dropping in") only holds for enemies that are dropping. Pool misses are common: Ticks, Bulwarks, the Boss and Carriers are never pooled, a 5th sniper is a miss, and the pool key `(Kind, Elite, H, R)` misses whenever H or R differ. An unbuilt enemy that is not dropping can be shot at, and a sniper can wind up unseen, because the tell, beam and ring live on the view. The HUD reads the sim, so a marker may exist for an enemy with no body. Do: always build when `e.Alive && !e.Dropping`, or exempt the Boss, Sniper and any enemy within the wind-up range. Apply the cap only to dropping enemies. Add a test: 8 non-dropping, non-poolable enemies all have views after one Capture.
2. **Shared Tripo materials will go stale across raids once `ambience` merges.** `sharedTripo` (static in `EnemyView`) is never cleared. Ambience's `TripoKit.ResetGrade()` clears `govMats`, `eliteMats` and `legMats` at each raid start. After that:
   - The next raid's first view grades its own new material (`SetGovRamp`, flags), then `ShareTripoMaterials` swaps in the old canon and destroys the new one. The old canon is not in `govMats`, so `RegradeGov` (the live StateSkin toggle) never reaches it.
   - A StateSkin toggle between raids shows the old grade.
   - The canon also loses its Elite and leg marks.
   Do: clear `sharedTripo` in `ActorViews.Init` (or from `ResetGrade`). Key the canon on `LookProfile.StateSkin` as well, or re-register the canon with `GradeGov`/`MarkElite`/`MarkLeg`. Add a test: grade, `ResetGrade`, spawn, and the spawned view's material is in `GradedCount`.
3. **F1 twin can leave a walker or drone invisible.** `EnsurePrimitive` is called only from `TripoKit.Set`. `EnemyView.ApplyTripo(false)` (`EnemyView.Tripo.cs` L91-96) with no twin hides `tripoRoot` and shows nothing. The implementer admits this (deviation b). Any future direct caller makes enemies vanish. Do: have `ApplyTripo(false)` call `EnsurePrimitive` itself (cheap guard), so the hide cannot happen without a twin. Add a test.

## Should-fix

4. **No evidence the MaterialPropertyBlock beats per-material `_Flash` under fire.** An MPB renderer leaves the SRP Batcher, and `InkLit` has `enableInstancing`, so check that it instances. The tests prove "few writes, cleared at rest" (counters). They do not prove the frame cost. Do: add a minigun-on-200 capture (every enemy flashing) to `run.sh` beside `m200`. Note the result in the table. If it regresses, prefer a per-material write on the shared material and a flash only on the hit enemy.
5. **Flash and lights-out now reach every mesh in the view, including hidden-then-shown parts built later.** Anything built after the first `Render` must set `rendsDirty` (the Carrier crate does). The Sniper beam and ring are lines and are skipped, which is intended. Add a one-line comment on the contract at `rendsDirty`, because the next lazy part will forget it.
6. **Pool rebind coverage.** `Rebind` resets the fields it knows. Not reset: `tripoOn` and Tripo pose state (the `nextTick`/`held*` reset is there), the Elite parts' visibility, and `TripoKit` registration for the parked view (parked views still take F1 `EnsurePrimitive` and build twins, 26 hidden views at start). The test `AParkedViewIsReusedWithIdFlashAndOffStateReset` covers id, flash and off only. Do: extend it to stagger tilt, Marked, a latched Tick (not pooled, fine), crate, and a sniper that was mid-wind-up when parked (the ring and beam are off, `landT` is zero). The Juggernaut and Tick are not pooled, so the D104 and D105 hooks are untouched.
7. **Pool bins are unbounded in number.** `MaxParked = 64` applies per `(Kind, Elite, H, R)`. If H varies per wave, bins multiply and each parked view stays in memory with its Tripo mounts. Quantise the key, or cap the total parked count.
8. **Sniper bake is static for the whole session.** `SniperBake.meshes`/`mats` hold the first sniper's cached materials. This is right today, but ambience regrades shared materials by mutating them in place. Confirm the bake references the same cached `RM` materials after a regrade (it does if nothing replaces them). Note it in the TDD section. The 14 renderers per sniper are a good trade, but the plan target (renderers under 3000) is missed, and the note says why (Tick twin, Juggernaut slice). Do not close the BOARD item as done.
9. **Shadows.** `TrimShadows` drops shadows on drones and ticks and on parts under 0.6 m. Walker body and legs keep theirs, so ground contact survives. The test asserts a sample, not the walker's leg parts at the real Tripo scale. Make the walker-leg case explicit, since a leg mesh under 0.6 would lose the contact shadow.

## Nits

10. Static counters (`BlockApplies`, `CaptureScans`, `LastPacingRays`, `SniperBake.Bakes`) sit in runtime code only for tests. Several tests (`TwoIdleFramesApplyNothing`, `CaptureWith300Enemies...`) assert the counter rather than the rule (no idle write, one scan per view). Keep them, but name them `...ForTests`.
11. `PacingScan` can leave `any == false` on a frame where an enemy in view has line of sight but sits past the 8-ray window. `LongestGap` then reads up to `ceil(n/8)` frames too long (about 0.4 s at 200 in view). It is log-only today. Say so in the comment, or count a gap only after a full cursor lap.
12. `Kill()` uses `DestroyImmediate` outside play mode in `ActorViews.Init` and `Capture`. Fine, and guarded by `Application.isPlaying`.
13. The proposal for a spatial grid in `Separate()` is correctly left as a proposal (it is not hash-neutral). No scope creep found.
14. TDD sections 9 and 11 are updated and match the code. They should also record deviations (a) to (e) and the bin-key choice.

## Merge notes

- **`TripoKit.Mount` collides with `bosslook`.** Both add a trailing `bool enemy = false`. Bosslook's version sets `ActorLayer | (enemy ? EnemyLayer : 0)`; this branch's sets `EnemyLayer` alone and also adds `shadows`. Keep this branch's meaning, then check the bosslook call sites (`TickView` `enemy: true` for hull and legs, same intent). Rewrite the bosslook comment "a mech or the boss takes the 6 px actor line": `EnemyView.MarkActorParts` runs on every kind in `Make`, so the Boss's Tripo parts end up on EnemyLayer only (3.2 px). Before this slice they carried both layers and so also read thin. Decide with kr0 whether the boss wants 6 px, and if so exempt `Kind == Boss` in `MarkActorParts`.
- **Ambience:** `GovGrade`/`GradeRubble`/`RegradeGov`/`ResetGrade` are in different hunks, so they merge textually. The behaviour clash is item 2. Also, `EliteSkin` now calls `TripoKit.MarkElite`; `ShareTripoMaterials` keys on `(name, Elite)`, which is compatible once the canon is re-registered.
- **`TickView`:** bosslook adds `legMesh[]`, `SetFarLod`, `TickGait`. This branch only adds `ShareTripoMaterials` for Ticks (in `Make`) and `TrimShadows` (no shadows). `SetFarLod` swaps `sharedMesh`, so `TrimShadows`' size check is unaffected. The 40 ticks keep their ~30 renderers each until the Juggernaut slice drops the twin.
- **`EnemyViewRoster.cs`:** this branch edits comments, and bosslook edits `RosterLook` (made public) and adds `TellPivot`. Expect a small textual conflict.
- **`HlRunner.cs`:** no overlap seen with the other two branches.

## Verdict

**Changes requested (round 1 of 3).** Items 1 to 3 first. The performance work itself is sound: sim hash untouched, mask on one layer, MPB cleared at rest, pools and the bake are tested. Do not claim "renderers under 3000" or "0 frames over 50 ms"; the note already admits both. Needs a quiet-machine rerun of `run.sh` before the numbers go into the TDD as final.

## Round 2 (diff 27d55865..HEAD; `npm test` passes; Unity not run)

Round-1 items:
- **1 cap hides threats: fixed.** The cap now holds back only `e.Dropping` enemies (`ActorViews.Capture`); a landed enemy always gets its view. A dropping enemy cannot be hit (`RaidCombat` skips `Dropping`), so nothing hostile goes unseen. A sniper mid-jump (`Dropping` true, `Wind` 0) has no tell to show either.
- **2 stale shared materials: fixed on this branch, NOT safe against `ambience` as it stands (new must-fix, below).** `ResetShared()` and `pool.Clear()` run in `Actors.Init`. The pool no longer carries views across raids, which costs a 26-view prewarm per raid inside the build budget. `TripoKit.RegisterShared` is an empty hook until ambience adds its sets.
- **3 F1 twin: fixed.** `ApplyTripo(false)` calls `EnsurePrimitive`; `TripoKit.Set` drops destroyed views. Fine.
- **Boss line: fixed.** `MarkActorParts` gives `Kind == Boss` ActorLayer only (6 px), the rest EnemyLayer only.
- **4 MPB cost:** `mobperf-200-fire` scenario and a run were added (numbers in `round2/README.md`; the file was not in `git ls-files` when I looked, so check it is committed). Accepted as evidence, not re-run by me.
- **5 `rendsDirty` contract:** commented. **6 rebind tests:** extended (156 test lines added). **7 bins:** `MaxBins = 12`. **8 bake:** documented. **9 shadows, 10 nits:** counters renamed `...ForTests`; pacing comment added. The walker-leg shadow assert is not in the diff I read; keep it as an open nit.

### New must-fix (merge order with `ambience`)
`ambience` calls `TripoKit.ResetGrade()` from `HlFeel.Update` when `runner.Raid != seenRaid`, i.e. a frame AFTER `HlRunner` has run `Actors.Init`. So the order is: `ResetShared`, prewarm builds and grades 26 views (canon materials enter `govMats`/`eliteMats`/`legMats`), then `ResetGrade` empties those sets. Prewarmed walkers are taken from the pool for the whole raid and never rebuilt, so their materials are never regraded: a live StateSkin toggle (`RegradeGov`) misses walkers, and an Elite pooled view loses its Elite mark on regrade. `RegisterShared` as written cannot help, because it is called at build time, before the clear. Do (whoever merges second): either make ambience's `ResetGrade` not clear the sets for materials that `ResetShared` re-registered, or call `ResetGrade` from `Actors.Init` before `ResetShared`/`Prewarm` and drop the `HlFeel` call. Add a test in the merged tree: after `Init` plus the `HlFeel` raid-change step, `GradedCount` covers a pooled walker's material and `RegradeGov` changes it.

Other merge notes against `bosslook`: Mount `enemy` semantics (keep this branch's, rewrite their comment) and the boss line are now consistent with this branch. `origin/main` does not yet have ambience's grade code in `Runtime` (grep empty at my fetch), so the merge is still ahead.

### Unmet targets: do they block a push?
- **200 mobs landing at once, worst frame 72 ms** (target under 50), and **4335 renderers at 200** (target under 3000). Neither blocks. Waves are 3 to 6 units plus packs, so the 200-at-once spawn is a stress probe, not a shipped case. Before this slice the same probe was 232.7 ms. The cap now only delays dropping enemies, so the spike is bounded by landed non-pooled builds (Ticks, Bulwarks, Boss), a handful at a time. Renderers at normal wave sizes sit far below the 200-mob figure; the Tick twin cost belongs to the Juggernaut slice. Record both on BOARD as known limits (keep the "under 3000" line open), not as Done.
- A quiet-machine rerun of `run.sh` is still owed before the numbers are written as final. That is a verifier task, not a code gate.

### Final verdict
**Approve with one condition.** This branch is good to push. The condition is on whichever of the two branches merges second: fix the `ResetGrade` ordering above, with a test, before `ambience` and this slice are both on main. If ambience lands first (it is being pushed now), add the fix to this branch's merge; if not, put it on ambience's. Open questions for kr0 on BOARD: none from me, apart from the two unmet targets recorded above.
