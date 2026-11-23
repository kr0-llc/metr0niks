# Review: mag-winch mech pulls reel home and drum-lock (GDD-D170 (7))

Reviewer, 2026-11-22, round 1. The diff is uncommitted in the working tree: `unity/Assets/Hardlight/Sim/RaidItems.cs` (+`mechStop`, the B 5 branch in `updateWinch`, the last-pulse length in `winchPulse`), `Tests/HardlightWinchReelTests.cs` (one test renamed, four added), and one line each in `design/prototypes/hardlight.md` and `hardlight-tdd.md`. I checked it against the GDD-D170 row (item 7, kr0 "yes to both"), the BOARD plan "Mag-winch latch and reel pulses" and round 1 of the review (`2026-11-21-mag-winch-reel-review.md`). There is no `tests/reference-sim/sim.js` counterpart: the winch's latch and pulses are new to Hardlight, so I had no T numbers to compare. I did not run the Unity tests. That is the verifier's job.

## Verdict

The rule is right for a Good or Perfect latch. Light targets are unchanged, because the new branch is gated `WinchOn != 1` and the light `last` test (`WinchNo == WinchPulses - 1`) is untouched. The EX-4 shove-priority guard still holds (`(p.WinchOn == 1 || p.ShoveT <= 0)` at the queue, line 258). So does the spear-slam guard (`SlamDmg = 0` on a mech pull, line 301). The drum lock cannot fire mid-yank or mid-shove: line 262 requires `WinchYankT <= 0 && ShoveT <= 0 && !WinchQueued`. The dead-pulse threshold (`dist <= 0.05`) and the drum-lock tolerance (stop + 0.05) match, so no dead click is left on a mech pull. There is no new state: `mechStop` is pure and reads only `Move.MechRadius` and `t.R`. Three items need fixing before this merges: R-1 (needs a kr0 call), R-2 and R-3.

## Findings, newest problem first

**R-1 (high: rule fidelity and fun; ask kr0). A Miss latch's one pulse reels the mech home.** `RaidItems.cs:295` uses `p.WinchLeft == 1`, so a Miss latch's only pulse is a full reel home. The rule says "the third pulse" reels home, and a Miss latch has no third pulse. The light branch (`:283`, `WinchNo == WinchPulses - 1`) still pulls 8 m on a Miss, and the TDD line says so. The two branches now disagree.
- It is also an exploit. A tap Miss skips the ring hold (about 1 s). Its one click then carries the mech up to about 30 m to any wall or walker (32.5 m reach, about 0.9 s at 30 m/s) for the same 28 heat. A Good latch needs a 1 s hold and three clicks to cover the same ground. Tap-Miss becomes the best traversal and gap-closer, which is the "tap Miss that skipped the ring" problem D170 (6) set out to fix.
- **Fix:** use the light test for mech pulls too (`bool last = p.WinchNo == HlTune.WinchPulses - 1;`), so a Miss pulls 8 m. Then flip `D170_7_AMissLatchsOnePulseOnAWallReelsHome` to assert 8 m, and correct the spec and TDD lines.
- If the implementer wants to keep the current reading, it is a rule question for kr0 (Open questions on BOARD). It should not ship as an implementer interpretation.

**R-2 (high: geometry). A long reel home to a moving heavy enemy overshoots into it, or through it.** `winchPulse` fixes the shove's length and direction when the pulse starts (`:293-301`). Only the cable end follows the target (`:249`), and nothing ends the shove early.
- The worst case is a sprinting walker (`SprintSpeed` 5.82 m/s) closing during a 25 m reel home (about 0.85 s). It closes about 5 m, more than the walker's whole `mechStop` (about 5.2 m). The mech ends at the walker's centre and `PushMechs` pops it out on either side.
- The old 8 m pulses (about 0.27 s, about 1.6 m of closure) mostly hid this. An Elite (x1.4) or a charging Juggernaut on a boss latch is worse.
- **Fix:** in `updateWinch`, while a mech pull is yanking (`WinchOn == 3`, `yanking`), end the yank once the mech is within the stop: `if (Dist2(p.X, p.Z, t.X, t.Z) <= mechStop(t)^2) { p.ShoveT = 0; p.WinchYankT = 0; }`. Alternatively, re-aim `ShoveX/Z` each tick at the target over the remaining distance. Either is deterministic.
- **Test:** a walker walking toward the mech during the reel home. The mech must never come closer than `w.R + MechRadius` on the flat, and must not end on the far side.

**R-3 (high: co-op). No protocol bump.** This changes the sim with no message change: pulse lengths, and a new B 5 path on mech pulls. `Net/HlBuild.cs:14` is still `Protocol = 34`, and a peer on the current main 34 would desync on the first wall or walker winch. Every earlier sim change took a bump (30, 33 and 34 all did).
- **Fix:** bump to 35 with a note ("35: GDD-D170 (7) mech pulls reel home and drum-lock, sim change, no message change"). Update the protocol line in `hardlight-tdd.md` section 7, update the protocol pin test, and add `Net/HlBuild.cs` to the claim.

**R-4 (medium: missing test). Nothing tests the drum-lock guards.**
- (a) Not mid-yank: a pulse 1 or 2 that lands exactly at the stop (wall 9-10 m out) keeps `WinchOn` while `WinchYankT > 0`. It then lets go with B 5 on the tick the yank ends, with pulses still left. This is item (7)'s main in-play case, and no test covers it.
- (b) Not mid-shove: within the stop, with an outside `ShoveT = 0.3` set, there is no B 5 until it ends.
- Add one test for each.

**R-5 (medium: missing test). Pulse 2 of a mech pull is untested.** `Pulse_AWallReelsTheMech8Metres_NeverIntoIt` measures only pulse 1, and the two new reel-home tests set `WinchLeft = 1` / `WinchNo = 2` by hand. Add a test that runs pulses 1 and 2 on a wall 25-30 m out and asserts each `WinchReel.X2 == 8`, then that the third is longer. Today's `WinchLeft == 1` check is only a proxy for "the third".

**R-6 (low: feel, sim). Home is not really home.** When a shove ends, the mech keeps top speed (8 m/s, `moveMech` clamps it) and slides about 1.25 m (decel 25.6 m/s²). That eats the 1 m clearance, so a reel home to a walker ends in body contact and against a wall ends grinding. This was already true at each pulse end (see the comment in `Pulse_AWalkerReelsTheMech8Metres`), but now every mech latch ends this way. The new tests measure on the yank's last tick, before the slide, so they would not catch it.
- **Option:** zero the mech's `Vx/Vz` when a winch yank ends (the mech-side twin of GF-6). That is a sim change in the same protocol bump.
- Otherwise note it in the spec, and leave it as an open question for game-feel.

**R-7 (low: views, for the juicer, not this diff). The final pulse's sounds no longer match a long reel.** `HlSynth` ReelFinal plays its lock clack at a fixed 0.3 s (`Late(Metal(...), 0.3f)`), but a mech reel home now lasts up to about 1 s. The clack lands mid-flight, and the drum-lock B 5 cue can follow right after. Time the clack from `WinchReel.Y2`. The juicer's camera push (1.3 m, FOV +3.5) may also feel small for a 30 m pull. Not a block.

**R-8 (low: docs). The GDD text is now stale.** `design/gdd.md:200` and `:301` still say "a wall or walker yanks the mech 8 m toward it", and none of D170 is folded in. It is fine while the rule is tagged In progress, but give it to gdd-keeper when D168/D170 lands. The spec line (`hardlight.md:49`) and TDD line (`hardlight-tdd.md:99`) are accurate for the code as written. If R-1 changes the code, change their "or a Miss latch's one" wording too.

## Checked and fine

- Light targets: the drone, tick and sniper paths, the perched-sniper rules and the light B 5 are untouched.
- `D170_7_AtItsStop*` would also pass without the click, because B 5 fires on the idle tick. That is fine, because the rule says "at once".
- Determinism: no new fields, no iteration-order change, no clock or Unity reads. The hash is unchanged in shape (nothing to add).
- Scope: four files, all within the existing winch claim (apart from R-3's `HlBuild.cs`).

## Round

Round 1 of 3 for this amendment. Back to the implementer: R-1 (code fix, or BOARD Open question for kr0), then R-2, R-3, R-4 and R-5. R-6 is the implementer's call, R-7 goes to the juicer and R-8 to gdd-keeper.

## Round 2 (2026-11-22)

I re-read the uncommitted tree: `Sim/RaidItems.cs`, `Net/HlBuild.cs`, the winch tests, the five protocol pins, and `hardlight.md` and `hardlight-tdd.md`. I did not run the tests.

### Resolved

- **R-1.** `winchPulse` now uses `p.WinchNo == HlTune.WinchPulses - 1` for mech pulls, the same test as the light branch. A Miss latch's one pulse pulls 8 m, and `D170_7_AMissLatchsOnePulseOnAWallPulls8Metres` pins it. The spec and TDD lines match.
- **R-2.** In `updateWinch`, a heavy pull that is yanking (`WinchOn == 3 && WinchYankT > 0`) ends `ShoveT`, `WinchYankT` and `ShoveX/Z` once the mech is within `mechStop`. The check runs after `moveMech`, so the mech can land at most one tick (0.5 m) inside the stop. The stop has 1 m of slack, so it never overlaps. Covered by `R2_AWalkerWalkingIntoTheReelIsNeverOverrun`. The check is deterministic and adds no state.
- **R-3.** The protocol is 35, with a note. All five pins (Flag, Salvage, TuneData, UnknownStop, NetCore x2) are moved, and the TDD section 7 row is updated. No other literal 34 pin is left.
- **R-4.** `R4_NoDrumLockDuringTheYank_ThenB5WithPulsesLeft` and `R4_NoDrumLockDuringAnOutsideShove` cover the two guards.
- **R-5.** `R5_AFarWall_Pulses8And8ThenHome` checks 8, 8, then home on a wall 25-32 m out (`FaceAWall` gained min/max and two more ring radii).
- **R-6.** A mech pull's `Vx/Vz` are zeroed when its yank ends with no chained pulse and no other shove. This sits after the queued-pulse fire, so GF-7 chaining is kept. `R6_TheMechStopsWhereThePullEnds` covers it.

### New

**N-1 (medium: geometry and rule). A long reel can outlive the latch, and then R-2 and R-6 no longer apply.** `RaidItems.cs:265`, `if (p.WinchT <= 0) { winchDrop(p, 1); return; }`, has no yank guard. Both the R-2 stop and the R-6 zero live in `updateWinch`, which only runs while latched.
- A player who waits about 0.8 s between clicks fires the third pulse at around 2.4 s. The reel home takes up to about 0.9 s, so it outlives the 3 s latch. The cable drops with B 1 (timeout: the slack-fizzle cue mid-reel instead of "spent").
- The fixed shove then finishes its full precomputed length, through a walker that walks in (R-2 comes back), and ends with the old slide (R-6 comes back).
- An overheat mid-yank (B 3, for example from tick drones' heat) does the same.
- **Fix, either:**
  - (a) Hold the timeout while a yank runs (`if (p.WinchT <= 0 && p.WinchYankT <= 0)`). The overheat drop stays immediate.
  - (b) In `winchDrop`, when a mech pull (`WinchOn` 2 or 3) has `WinchYankT > 0`, also clear `ShoveT` and zero `Vx/Vz`.
  - (a) is the better feel. (b) is still needed for B 3 and B 4.
- **Test:** `WinchT = 0.3`, third pulse on a walker that walks in. Assert that the mech is never closer than `R + MechRadius`, and that the release is B 0 (with a) or that the mech stops at the drop (with b).

**N-2 (low: feel, for game-feel; not a block).** R-6 also ends pulses 1 and 2 dead when the next click is not already buffered. Before, they glided out at top speed. Mech pulls now read stop-start unless the pilot clicks inside the yank. This may be what we want: it is the mech-side twin of GF-6, and "it stops where the pull ends" is clear. But it is a feel change beyond the reel home, so name it in the game-feel brief. A pull that ends in the air now drops straight down; that is fine, just note it.

**N-3 (low: test robustness).** `R2_AWalkerWalkingIntoTheReelIsNeverOverrun` asserts `>= w.R + MechRadius` with no tolerance, for 40 ticks after the latch let go. By then `PushMechs` is holding them exactly at contact, and float rounding in `Push` can land a hair under. Use `w.R + MechRadius - 0.01f`, or assert only until the release tick (R-2's own window) and loosen the rest.

### Still open (handed elsewhere)

- **R-7** goes to the juicer (ReelFinal clack timing; view files only). Not reviewed here.
- **R-8** goes to gdd-keeper at land (`gdd.md:200` and `:301` still say 8 m).

### Round 2 verdict

Close: N-1 is the only must-fix. N-3 is a one-line test fix and N-2 is a note for game-feel. Round 3 would only need to check N-1 and its test.

## Round 3 (2026-11-22, last round)

I checked only N-1, N-3 and the juicer's R-7 change. I did not run the tests.

### Resolved

- **N-1.** Three changes close it, and none adds state.
  - `updateWinch` holds the 3 s timeout while a yank runs (`WinchT <= 0 && WinchYankT <= 0`).
  - A buffered release no longer starts a pulse after the 3 s (`p.WinchT > 0` on the queue line), so the hold cannot stretch a latch beyond its one running yank (at most about 0.9 s).
  - `winchDrop` clears `ShoveT`/`ShoveX/Z` and zeroes `Vx/Vz` for a mech pull (`WinchOn` 2 or 3) with `WinchYankT > 0`. That covers B 2, B 3 and B 4.
  - Order of operations is right. R-6's zero runs before the timeout check, so a late pulse 1 or 2 stops dead and then drops B 1. A late third pulse drops B 0 (spent) before the drum-lock check.
  - `N1_ALateThirdPulseFinishesInsideTheLatch_B0` genuinely exercises the hold: the walker cuts the reel at about 0.6 s, past the 0.3 s of latch left. `N1_AnOverheatMidYankStopsThePush` covers the drop path. The TDD line records both.
- **N-3.** Both distance asserts now allow 0.01 m (`R2_*`, `N1_ALateThirdPulse*`).
- **R-7 (juicer, views only).** No change under `Sim/`, and no view reads or alters sim state; it reads only the `WinchReel` Y2 and the `WinchRelease` B already emitted.
  - The lock clack is its own `HlSynth` voice (`LockClack`), and ReelFinal lost its fixed `Late(..., 0.3f)`.
  - `ItemFx` arms `ClackT = WinchCues.ClackAt(Y2)` on the last pulse. The clack plays when the timer runs out, or on a B 0 or B 5 release if that comes first; either path clears the timer, so it plays once.
  - A B 2, B 3 or B 4 release drops a pending clack, which is right: no lock on a snap or a death. The raid-change reset clears `ClackT` and `FootT`.
  - The `winchClips` array grew to `LockClack + 1`. Appending to the end of `Voice` keeps the earlier byte values.
  - The new pure-function test covers `ClackAt` and `ClackOnRelease`.

### Accepted caveat (low; no fix needed now)

`winchDrop` reads "a yank running" from `WinchYankT`. If an enemy shove overwrote `ShoveT` mid-yank and the latch then drops in the same window (overheat, target death, snap, pilot death), the enemy's shove is cancelled too.
- It needs two events to coincide, it only helps the pilot, and the overwrite itself already cancels the winch's push (that part predates this change).
- A clean fix would need a "this shove is the winch's" flag, which is new hashed state. Not worth it now. Leave it for the exploit-hunter's next winch audit, and name it in the TDD line.

### Nits (non-blocking)

- The `hardlight-tdd.md` mag-winch views sentence does not mention `LockClack` or the clack timer. Add a clause when the verifier updates the line.
- Game-feel should hear the clack on a 1 s reel home in the next capture. N-2 (pulses 1 and 2 now stop dead without a buffered click) stays on that game-feel brief.

### Verdict: ready to land

R-1 to R-7, N-1 and N-3 are resolved, and nothing must be fixed before landing. It still needs the verifier's EditMode run: `HardlightWinchReelTests`, `HardlightItemTests`, `NetCoreTests` including `Frames_AGuestsWinchReelKeepsTheHashesEqual`, the protocol pin classes, the goldens and the item feel tests. R-8 goes to gdd-keeper at land.
