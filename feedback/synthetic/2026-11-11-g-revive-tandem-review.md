# Review: G co-op revive, Tandem, spectate (branch `g-juice`, 3ac4c5e1..a4d58ff0) - 2026-11-11, reviewer, round 1

Plan: `design/plans/2026-11-11-revive-tandem-plan.md`, master plan G (`2026-11-08-hardlight-plan.md:64-66`), GDD Co-op "Partner down and revive", Combat "Tandem", Damage order step 5, Feel "Grade stamps"; `hardlight-tdd.md`. Rules reference `tests/reference-sim/sim.js:2372-2387` (`revive()`). Not re-run: Unity (builders report EditMode 2105 total, 0 failed; NetPlayTests 9/9). Paths are under `unity/Assets/` unless noted.

## Checked and fine
- **Revive timing.** `reviveCheck()` runs on the clear of waves 1-3 (`Hardlight/Sim/Raid.cs:598`, before `Breather`), first thing in `openExtract` for wave 4 (`RaidExtract.cs:64`), and on the Overtime call before `beginWave(6)` (`Raid.cs:628`). Not on the wave-5 clear, the charge end, the Overtime clear (`Done`) or the one-wave `beginChoose` path; `Mechs.Count < 2` returns. Matches GDD and sim.js `callOvertime`.
- **Payer and price.** The richest living mech that holds the price pays it, strict `>` in index order (same as sim.js). `Revive.Price` is integer half-up: 40/44/48/52/56, the same as `Math.round(40*lvm("pay"))`. The short wallet leaves the wallet untouched, emits `ReviveShort` and checks again at the next clear. Stats get `ReviveSpent`/`Revives`.
- **Determinism.** `standBeside` uses no RNG: it scans `Nav` in index order with a strict `<` tie-break and reuses the sim's existing `Forward`/`FloorAt`/`Blocked`. Enemy `PerfBy/PerfT/Chained` are hashed behind a tag only when `PerfBy >= 0`, and solo never anchors, so the solo goldens stay unchanged. Events are appended at the end of `HlEv`. No protocol change (stays 7), and the TDD says so.
- **Tandem.** The bonus applies only to a Perfect `HitKind.Heavy` that passed `shieldStops` (early return at `RaidCombat.cs:203`). It requires a partner anchor and `!Chained`, multiplies x1.5 right after `PileMult` (GDD step 5), adds `StaggerTime + 1`, and gives `BwTandem` 5 to the chainer and to the anchor if alive. The kill credit stays `LastBy`. The chain event fires before `killBot`.
- **Open questions are each one named spot.** Q1 is `RulesProfile.RevivePriceStep` 0.10 (with a test at 0.2 giving 72). Q2 is a comment (`RaidRevive.cs:11`): the sim has no connection state, so there is nothing to branch on. Q3 keeps Bandwidth by omission and documents it in `ReviveReset`. Q4 is the `!chained` branch in `tandemMark` (`RaidCombat.cs:246`).
- **Views read and never write.** `Spectate.Target` and `ActorViews.Stand` only read `Raid`. The PERFECT suppression (`HlRunner.cs:346`, `TandemCues.Chained`) is an indexed loop over `IReadOnlyList`, so it boxes no enumerator and allocates nothing. It matches only when a `Tandem` is in the same tick: a Heavy by the chainer, or the EnemyHit with the same enemy and chainer. `Tandem` is not in `PilotScope`, so both screens get the full cue. `Stand` runs after `Capture`, so setting Prev=Cur stops the slide, and it undoes the 70-degree tilt and re-enables the Breaker. The spectate camera comes back the frame `Dead` clears. PartnerCard rebuilds its strings only when its key changes. TandemFx pools 4 LineRenderers.

## Must-fix
1. **`ReviveReset` leaves the Overclock timer running (rule mismatch with T).** sim.js `revive()` clears `d.oc=0`. `updatePlayer` returns early for a dead mech (`Raid.cs:216`), so `Mech.Overclock` stays frozen and comes back with the revived mech: double fire rate and faster ATB. Fix: add `d.Overclock = 0;` to `RaidRevive.cs:72` and assert it in `Revive_ClearsHeatRingAndCombo_KeepsBandwidth`. While there, name the other timers that survive death on purpose in the comment (`AbilCd`, plasma `BeamE/BeamLock/BeamCool`, `Cool`, `Prev`), or reset them.
2. **`standBeside` measures against the payer's Y, not the payer's floor** (`RaidRevive.cs:53,57`). A wave often clears while the payer is mid-jet, or standing on a roof chunk with no nav node within 2 m. In both cases no node passes, and the fallback puts the revived mech inside the payer, in the air, with `Grounded = true` (`:71`). That breaks the plan's "standable node within 3 m". Smallest fix: compare against `float gy = FloorAt(s.X, s.Z, Move.MechRadius, s.Y)` instead of `s.Y`, and on the fallback use `(s.X, gy, s.Z)`. Add a test where the payer is 6 m up at the clear and assert the revived mech is on a floor and not blocked.
3. **The fun-criterion test passes without the feature** (`Hardlight/Tests/HardlightTandemTests.cs:169`). A level-1 walker has 160 hp, and a plain Perfect pair already deals 90 + 135 = 225, so it dies with or without Tandem. Use a level-4 walker (256 hp: plain 225 survives, Tandem 90 + 203 = 293 kills). Assert both halves: the plain pair outside the window leaves it alive, and the Tandem pair kills it. The same numbers belong in the game-feel brief (see fun risks).
4. **Two plan tests are missing:** "a shield-blocked Perfect does not anchor" (a Bulwark hit from the front, then `PerfBy == -1`), and "hash and `InputLog.Replay` match" with a revive and a Tandem in the log. `Hash_CoversTheAnchor` and the loopback test cover equality between machines, not replay.

## Should-fix
5. **Tandem window on a float clock** (`RaidCombat.cs:241`). `Clock = Tick * Dt`. At about 1000 s the float spacing near the clock value is about 6e-5, and the difference of two such clocks can exceed the 1e-4 epsilon, so an exact 90-tick chain can fail late in a long raid. Both machines agree, so this is not a desync, but the rule edge drifts. Store `PerfTick` (int) and compare `Tick - e.PerfTick <= round(TandemWindow * Hz)`. This also hashes cheaper.
6. **Armour rounding** (`Core/Rules/Revive.cs:16`). `Math.Round` is half-to-even, while sim.js `Math.round` is half-up (40.5 gives 40 here, 41 in T). Use `MidpointRounding.AwayFromZero` or `Math.Floor(x + 0.5)`.
7. **Revive placement differs from T.** sim.js puts the revived mech 1.4 m to the side (`cos(leg+1.57)*1.4`, `groundNear`). The build aims 3 m to the right (`HlTune.ReviveSide`) within 3 m (`ReviveNear`). That is inside the plan's "within 3 m", so it is fine, but note it in the TDD revive paragraph as a deliberate change (bigger mechs).
8. **No golden covers G.** `Level3Pair` did not move, because it stops inside wave 1 before any Perfect anchors or any revive. The loopback tests guard equality, but nothing pins the values. Add one pair golden that runs past a revive and a Tandem, or say in the TDD that none exists.
9. **Chained Heavy skips all of `Hud.OnEvent`** (`HlRunner.cs:346`), including `tips?.Feed`. This is harmless today because `RingStart` finishes the Heavy tip first. Cleaner: skip only the grade line inside `HlHud` (pass a flag), or note the coupling.
10. **Docs.** The `hardlight-tdd.md` counts line still says 2065 / 41 new, which predates the juice tests (now 2105). The plan put `TandemBw` in `RulesProfile`, but the build uses `HlTune.BwTandem`. That is consistent with D99 moving every Bw constant to HlTune, and the TDD records it. Add one line to BOARD.

## Fun risks (for game-feel)
- The Tandem hit-stop is 5/60 = 0.083 s against a Perfect's 0.08 s, a 3 ms difference nobody can feel. The difference has to come from the stamp, the chord and the -8 punch. The muted-capture criterion should judge the stamp and the punch, not the hold.
- At level 1 the x1.5 changes nothing on walkers: they fold to any Perfect pair. The extra damage is felt from about level 4, or on Elites and the boss.
- A pilot downed during the Approach or the boss phase stays down unless Overtime is called. They cannot vote, so the survivor alone decides. The banner says "REVIVE IF OVERTIME IS CALLED", which is clear, but the wait can run several minutes. Watch it in the captures.
- Deliberate deaths, wallet sharing and Tandem stacking (x2 x1.5 x1.5 stagger x1.25 Ping) go to K, as planned.

## Scope
No `HlHud.cs` and no juicer change under `Sim/`. `ReviveText` lives in `Spectate.cs` and is pure, which is fine. No GDD edit, and no build wording added to the GDD.

## Verdict
**Changes requested.** Items 1 and 2 are sim rule fixes. Items 3 and 4 are tests. 5 and 6 are small and should ride along. Determinism is sound: no RNG, solo hashes unchanged, anchor hashed, views read-only. Round 1 of 3.

---

## Round 2 (2026-11-11, reviewer; branch `worktree-agent-ae6672e22cb61be5f`, `3fe6c238` back to `0e20bd68`)

Read the diff and the tests; did not re-run Unity (the golden and the replay below rest on the builder's Editor run).

**Must-fix**
1. Overclock - PASS. `ReviveReset` sets `d.Overclock = 0` (`RaidRevive.cs`). `Revive_ClearsHeatRingAndCombo_KeepsBandwidth` sets 9 and asserts 0. The kept timers (`AbilCd`, `BeamE/BeamLock/BeamCool`, `Cool`, `Prev`, `PrevPower`) are named in the comment and in the TDD.
2. Placement - PASS. `standBeside` measures against `gy = FloorAt(s.X, s.Z, MechRadius, s.Y)` for the node filter, the floor re-check and the fallback. `Revive_WhenThePayerIsInTheAir_StandsOnTheFloorBelow` puts the payer 6 m up, and asserts the revived mech is on a floor, within 2 m of the payer's floor, not blocked and within `ReviveNear`. It does not pin whether a node or the fallback was used; both are valid.
3. Tandem kill test - PASS. `ALevel4Walker_OutlivesAPlainPerfectPair` (out of window, alive) and `ALevel4Walker_FallsToATandemPair` (chain, dead) use 256 hp. The numbers hold: 90 + 135 = 225 < 256 < 90 + 202.5. Both halves are asserted.
4. Shield test - PASS (with a plan change). `shieldStops` returns false for a Perfect heavy after `breakShield` (`RaidBulwark.cs:26`), so "a shield-blocked Perfect" cannot occur; the plan line was wrong, not the build. The replacement tests are right: a Perfect breaks the shield and anchors, and a Good from the front deals 0 and leaves `PerfBy == -1`. The Good half is weak (a Good never anchors anyway), but the 0 damage proves the block.
5. Replay and golden - PASS, not run by me. `HardlightCoopReplayTests` reaches a Tandem (autopilots) and a revive (guest stands still, dies, host pays) from `PilotInput` only, asserts both happened, and compares `InputLog.Replay().StateHash()` with the live raid. The `Raid` and `InputLog` constructors agree (seed, 2 players, level 3). Golden `TandemRevivePair` is new; no existing golden moved (anchor hash is behind `PerfBy >= 0`).

**Should-fix**
6. Tandem window - PASS. `PerfTick` int, `Tick - PerfTick <= round(1.5 x 60) = 90`; hashed as an int. Tests move `Tick` by 91 (out) and 90 (in, `Wait(1.5)`).
7. Armour half-up - PASS. `Math.Floor(x + 0.5f)`; test 81 x 0.5 = 40.5 gives 41.
8. Tips with a chained Perfect - PASS. `Hud.OnEvent(e, noGrade)` skips only the grade line; the HUD test asserts the line stays "GOOD" with the flag and prints "PERFECT!" without it. Not asserted: that `tips.Feed` runs on a chained event (it follows the early `break`; the code path is simply no longer skipped).
9. TDD - PASS. Counts (2112), placement-from-floor, kept timers, PerfTick, the "deliberately wider than sim.js" note and the golden are all in `hardlight-tdd.md`. The line "a Perfect always breaks a Bulwark's shield, so no Perfect is shield-blocked" is correct.

**Left for verifier**
- Run EditMode `Hardlight` and Core, then confirm `TandemRevivePair` 931423305006614396 and the replay on a clean Library (the golden is Editor-recorded; the 34 Voxel2 failures are the copied Library, not G).
- BOARD line for `TandemBw` living in `HlTune` (round 1 item 10) is still the verifier's to add.

**Verdict: pass.** All 5 must-fixes and 4 should-fixes are met with tests that assert the rule; no new problems; no rule mismatch with T. Round 2 of 3; no Open questions for kr0.
