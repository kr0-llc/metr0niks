# Review: workstream B, Readable threats (3500b580, 3eea6fef, 9ee863c3)

Reviewer, cold read, 2026-11-11. Views only. Not re-run in Unity (EditMode reported green).

## Checks that pass
- `git diff 8b6ac7ce HEAD -- unity/Assets/Hardlight/Sim` is empty. `HlHud.cs` and `HlTune.WalkerRecover` are untouched. No scope creep beyond the plan's files (Feel/HlAudio, HlFeel and RosterCues are juicer plumbing for the cues).
- Determinism and net: the new code only reads `Raid` (X/Y/Z, State, T, Head, Cx/Cz, HitDone, Move.MechRadius). `TellVoices`, `GroundTells` and `RamPose` write no sim state and feed no hash. Clock reads (`Time.time`, `Time.deltaTime`) are in views only.
- Sfx append is right: `RamWindup, BashWind, SniperDrop` come last in the enum (FeelCues.cs:~27), with no explicit values, so the old indices are unchanged. No saved data uses Sfx.
- Lane and fan geometry match the sim. The lane half-width is `R + MechRadius + 0.3` (RaidEnemies.cs:243). The fan uses `BashHitR` and `ShieldHalfAngle` about `Head`, and `bash()` uses the same Head (RaidBulwark.cs:124-130). The fan ends on the state leaving Tell, which is the frame `bash()` runs.
- Ground tell latency: the lane and fan are created inside `OnSim` on the event frame (0 s, well inside 0.1 s).

## Must-fix
1. **TellVoices ledger leaks on interrupted tells, so the next tell of that enemy is silent.** FeelCues.cs:~246-262. A tell is only closed by `WalkerCharge`, `BulwarkBash` or `SniperShot`. `Raid.reboot()` (Raid.cs:512) sends a Tell/Charge enemy to Hunt and zeroes `Wind` with no end event, and the sniper's Off path does the same. After a Blackout circle ends, the walker's or Bulwark's next `WalkerTell`/`BulwarkTell` is refused by `Begin` and its loud cue never plays. A sniper whose wind was zeroed this way keeps `SniperTell` "active", so its next laser tone is dropped. This breaks "cues fire once per tell" in exactly the Blackout case. Fix: close the ledger by state, not only by event. Each frame (or on `EnemyOn`, and on death) drop keys whose enemy is no longer in Tell/Charge (walker, Bulwark) or has `Wind <= 0` (sniper). A simpler fix: handle `HlEv.EnemyOn` and the enemy-death event by `End`ing all three kinds for `e.A`. Add a test for "Tell, EnemyOn, Tell again is voiced". Today's tests only cover the happy path.
2. **Tests do not cover the three wiring points that make the feature visible.** HardlightThreatTellTests only calls static helpers (`BeamWidth`, `RingRadius`, `PlateTarget`, `RamPose.Of`) and `GroundTells`. Nothing checks that `SniperView` turns the ring on at the tell (it was `locked` only before; SniperView.cs:194 is the real change), that `HlFeel` calls `tellVoices.Filter` (HlFeel.cs:~81), or that the lane is removed on a Blackout reboot (the state leaves Tell, which `Struck` handles, but it is untested). If someone reverts SniperView.cs:194 to `ring.SetActive(locked)`, all tests stay green. Add one EditMode test that builds a SniperView (or exposes the ring-visible predicate) with `Wind` in the tracking phase. Add one that runs a `HlFeel`-level event through the filter if it is cheap.

## Should-fix
3. **Per-frame allocation in `PlaceArc`.** GroundTells.cs:196 and :201 do `(Vector3[])arcBuf.Clone()` every frame for every live fan (18 Vector3, plus `RecalculateBounds`). Keep a `Vector3[]` on the `Tell` and copy into it, or use `Mesh.SetVertices(List<Vector3>)` with a pooled list. The fan lives 0.55 s, so the cost is small, but this is the per-frame GC the pool was built to avoid.
4. **Lane length uses the const, not the live tune.** GroundTells.cs:51 `RamLength` is `HlTune.WalkerChargeSpeed * HlTune.WalkerCharge`. The sim moves at `Move.WalkerChargeSpeed` (RaidEnemies.cs:242), which `HlMoveTune` can change (sweeps, difficulty). Pass `raid.Move.WalkerChargeSpeed` into `PlaceLane`. Keep the const for the test. The lane also does not stop at a wall; the sim ends the run on `bl != 0` (RaidEnemies.cs:251). A lane drawn through a wall tells the player the ram is longer than it is. Consider clipping the length with the same body-ray the sim uses, or accept and note it.
5. **No dedupe of lanes and fans.** `AddLane` and `AddArc` (GroundTells.cs:154, :177) do not check `Tracks(who, mode)`. If a tell event is delivered twice for the same enemy (net resim, a replayed frame), two overlapping lanes stack their alpha. The helper `Tracks` already exists; call it first.
6. **Pool pressure.** `MaxTells = 12` and `Take()` evicts `live[0]` (GroundTells.cs:102), the oldest. The header comment says `MaxCreakShades` exists so a collapse cannot evict the boss slam ring. Lanes and fans (one per tell, several walkers or Bulwarks per wave) are a second source that can evict a still-running slam ring (the oldest entry is often the slam). Cap lanes plus fans, or raise `MaxTells` and evict the oldest creak shade first.
7. **Sniper ring material is never destroyed.** SniperView.cs:146 `new Material(over)` once per sniper view, with no `OnDestroy`. Small, but views are rebuilt per raid; destroy it with the view. Same pattern for the `Mesh` in `Tell.Sector` and `quad` (GroundTells has no `OnDestroy`).
8. **`SniperDrop` plays even when no tone was running.** RosterCues.cs (`SniperTell` B 1): `Filter` strips only `Stop`, not the blip, so a cancel that arrives with the ledger already clear still plays "laser goes dark". Low harm; mention for the game-feel pass.
9. **The boss's WalkerTell keeps `Trauma 0.05`.** FeelCues.cs:~148 silences only the Sound for non-walkers. The boss gets a small shake on top of its own BossTell. Probably unwanted. Zero `Trauma` in the same branch.
10. **HardlightRosterFeelTests.cs:21 change is justified but weaker.** The old line asserted that a cancelled laser is silent. The new behaviour is a short blip plus a `Stop`, so `Sound == None` is rightly gone, and the replacement asserts `Stop == SniperLaser`. Add `Assert.AreEqual(Sfx.SniperDrop, ...Sound)` so the changed contract is pinned, not just the cut.

## On-screen risks for the verifier's captures
- **Sniper ring through decks.** It uses `Hardlight/NetMark`, drawn over the district. From the first tell frame it is a 6.2 m radius ring that closes to 2.6 m while it tracks the mech. With two or three snipers it could read as noise. Judge it at chase-camera distance, and check that the ring stays visible for a mech on a ledge (`aim.y - ChestY + 0.15`).
- **Walker pose snap.** `RamPose` Tell ends at Drop 0.16, Pitch -16, Dig 30. Charge starts at Drop 0.10, Pitch +22, Dig 8. That is a 38 degree flip in one frame unless EnemyView.Tripo.cs smooths it (the rotation at line 122 is built straight from `lean`). It may read as a snap (good for a lunge) or as a pop. Check in the capture.
- **Bulwark plate.** `BackMax 2.8` is more than twice the old pull-back and starts at 35% (0.98 m) on the first tell frame. Check that the plate does not clip the body or the core, and that the break flash (0.22 s white slab) is not mistaken for the bash.
- **Lane on slopes and ledges.** It is drawn flat at `walker.Y + 0.2`. A ram off an edge floats the strip.
- **Cue loudness.** The ram wind-up is 0.95 and the sniper lock is 1.0. With the cues stacked at one moment (wave with walker, Bulwark and sniper), check that the mix does not clip. `Master` scales it, but there is no limiter.

## Done criteria not checkable here
The playtester ace re-run (ram share of damage under 40%, seeds 4-9) and the `art/hardlight/playtest/2026-11-08-tells/` captures belong to the verifier; the slice is not Done until they exist.

## Verdict
**Changes requested (round 1).** No rule, determinism or net problem; Sim is untouched and the Sfx append is safe. Fix must-fix 1 (silenced retell after a Blackout reboot) and add the wiring tests in must-fix 2; take items 3-5 in the same pass. The rest can ride with the capture review.

## Round 2 (commit 9adaab25, diff against 9ee863c3)

`git diff 9ee863c3 9adaab25 -- unity/Assets/Hardlight/Sim` is empty. Still views only. The commit also touches BOARD.md and this file (the builder appended to it).

- **Must-fix 1 (ledger leak): fixed.** FeelCues.cs `TellVoices.Note` closes all three tell kinds for the enemy on `EnemyOff`, `EnemyOn` and `EnemyKilled`. A running laser tone is cut on those events. Tests cover a reboot for each of the three kinds, a kill, and a shut-off with the laser running.
- **Must-fix 2 (wiring untested): fixed.** `HlFeel.CueFor` is now the one routine `OnSim` plays through, and a test drives it (tell, silent repeat, voiced again after a reboot). `SniperView.Pose()` and `Winding()` are public, with `RingShown` and `BeamShown`. A test checks the ring is on during tracking, before the lock, and off afterwards. Reverting the SniperView change now fails a test.
- **Should-fix 3 (arc allocation): fixed.** The per-`Tell` `Verts` buffer, a static `fanTris`, `SetPositions` and `SetVertices` remove the per-frame `Clone()`.
- **4 (lane length): fixed.** The lane uses `raid.Move.WalkerChargeSpeed` and is clipped by `ClipToWall` (a district ray at y+2). Tests cover the live tune and a wall.
- **5 (dedupe): fixed.** `AddLane` and `AddArc` check `Tracks`, with a test.
- **6 (pool eviction): fixed.** `Take()` skips slam rings (non-creak rings), with a test that lanes and fans do not evict them.
- **7 (leaks): fixed.** `SniperView.OnDestroy` destroys the ring material. `GroundTells.OnDestroy` destroys the materials, the fan meshes and the quad.
- **8 and 9: fixed.** A cancel with no tone running is silent, and the boss `WalkerTell` has no shake. Both have tests.
- **10: fixed.** The roster test now also pins `Sfx.SniperDrop` on the cancel.

Left for the verifier (look risks, not code): sniper ring clutter with several snipers, the walker Tell-to-Charge pose snap, Bulwark plate clipping, the lane floating off ledges, cue loudness stacking. The playtester re-run and tell captures are still owed.

Minor notes, no action needed: `ClipToWall` casts at a fixed y+2 and does not check ram-height floors; an `EnemyOff` that ends the ledger entry does not hide a tell that is still being drawn by `GroundTells` (the enemy keeps its Tell state while off, and the lane expires on its Life or the state change).

**Verdict: pass.** No must-fix items remain.
