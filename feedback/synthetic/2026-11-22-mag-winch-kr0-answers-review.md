# Review: mag-winch, kr0's answers on GDD-D170 (2), (8), (9), (10)

Reviewer, 2026-11-22, round 1. The diff is uncommitted on top of main `14e693c6`: `Sim/RaidItems.cs`, `Net/HlBuild.cs` (protocol 41) with its six pins, `Tests/HardlightWinchReelTests.cs` (`D170_2_*`, `D170_8_*`, and re-worded Review 1 and EX-2), and the `hardlight.md` and `hardlight-tdd.md` lines. I checked it against the GDD-D170 row as kr0 answered it. There is no `tests/reference-sim/sim.js` counterpart: the winch and tick riding are Hardlight-only, so there are no T numbers to compare. I did not run the tests.

## Verdict

- **(2) reversed:** the heavy-target pause line is removed. A walker's stun now just runs.
- **(2) for light targets:** `updateBot` skips the stagger clock while a body is knocked, so the implementer's manual decrement in `updateWinch` is needed. Its tick accounting is exact for one pilot:
  - On the pulse tick, `winchPulse` sets `KnockT` before the decrement line, so that tick is counted once.
  - On the last knock tick, `KnockT` is still `0.5 dt > 0` at the mech step, so it is counted there and `updateBot` skips it.
  - It reads `SlowT` before `updateBot` decrements it, the same as `updateBot` does.
  - It is deterministic: no new state, mech-index order.
  - The condition is too wide, though (K-1).
- **(8):** built through the existing `shakeTicks`, deterministic (it iterates `Enemies` in order and uses `DetMath`), and covered for a Good latch.
- **(9):** no code, and the spec line says it.
- **(10):** the spec and TDD now say "walker" (TDD: "in code a heavy target").
- **Protocol 41:** all six pins are moved.

Must-fix: K-1, with a test. The rest is low.

## Findings, newest problem first

**K-1 (medium: rule, co-op). The light-target stun decrement counts any knock and every latched pilot.** `RaidItems.cs:273`: `if (p.WinchOn == 1 && t.KnockT > 0 && t.Stag > 0) t.Stag -= ...` is keyed on the target, not on this pilot's yank.
- (a) Two pilots latched to the same drone. Nothing stops this: `fireWinch` does not check whether another mech already holds the target. Both pilots' `updateWinch` take a tick off while either one yanks, so the stun runs at x2. A Perfect 1.5 s stun lasts about 1.2 s if a 0.27 s yank runs in it (two pilots) and about 0.6 s if the 0.9 s reel home runs in it.
- (b) A latched drone knocked by something else, for example a partner's pile Perfect (19 m knock), has its stun counted during that knock. An unlatched drone's stun is paused during the same knock.
- Both are deterministic, but they are not the rule.
- **Fix:** gate the line on this pilot's own yank: `p.WinchOn == 1 && t.KnockT > 0 && t.KnockBy == p.Idx && p.WinchYankT > 0 && t.Stag > 0`. `winchPulse` sets `KnockBy = p.Idx`, and `WinchYankT` and `KnockT` fall in step after the mech-step decrement, so the last tick is still counted.
- **Test:** two mechs latched on one Perfect-stunned drone, one pulse from one of them. After the yank, `Stag == PileStun - (2 + Ticks(8)) * Dt` (once, not twice).

**K-2 (low: rule gap, as stated by the implementer). If the cable drops mid-yank, the rest of the yank's ticks are not taken off the stun.** On B 3 (overheat) or B 4 (pilot death, revive, teleport), `winchDrop` lets a light target's knock finish (GF-6). From then on, `updateWinch` no longer runs, so the stun is paused for the rest of the knock: up to about 1.1 s on a third-pulse reel home from 40 m. B 0, B 1 and B 5 all wait for the yank, so only these two rare cases hit it.
- **Option A:** in `winchDrop`, for `WinchOn == 1` with `t.KnockT > 0 && t.KnockBy == p.Idx`, take the rest of the knock off the stun at once: `t.Stag = max(0, t.Stag - t.KnockT * (SlowT > 0 ? VentSlow : 1))`. This is close, not tick-exact under Vent.
- **Option B:** add a hashed per-enemy flag "this knock's stun runs", and let `updateBot` decrement `Stag` inside its knock path. This is tick-exact, but it is new state.
- It is fine to land with the gap written in the TDD line. Name it there if it is not already.

**K-3 (low: missing tests).**
- (a) The Perfect case of (8): the hooked riding tick ends with `Stag == PileStun` and `WinchStun == true`, and the others keep `TickShakeStun`. The coordinator states this, but only Good is tested.
- (b) A riding tick on the pilot's own mech. `hit.Latch` can be `p.Idx` if the ray meets one at short range. `shakeTicks` then throws the pilot's own riders, and the hooked one sits inside 7 m, so it drum-locks (B 5) at once. That is a 28-heat shake-off when a dash does the same for 10, so it is not an exploit. But the rule says "a partner": decide the behaviour (allow it, or skip own riders) and pin it with a test.

**K-4 (low: credit and views).** `shakeTicks(Mechs[hit.Latch], 0, ...)` credits the thrown ticks' `KnockBy` to the partner, and emits `TickShaken` with the partner's index. So any knock credit and the shake cues (`PilotScope`, the shake juice) belong to the partner, as if they had dashed.
- The rule does not say who gets credit. A clean option is to pass the winch pilot's index as `KnockBy` (the shake still frees the partner).
- **For the juicer:** check that the partner does not get a "you shook them off" feel for someone else's cable.

**K-5 (nit: docs).**
- The `hardlight-tdd.md:97` heading still says "protocol 34"; give it the protocols it has passed through, or drop the number.
- The `RaidItems.cs:139` comment still says "heavy ones (walkers, the Elite, Bulwarks...)". That is fine as code naming under (10), but say "walkers" where the comment describes the rule.
- gdd-keeper should fold (2) reversed, (7) (as "a wall or walker latch"), (8), (9) and (10) when this lands. `gdd.md:200` and `:301` still say 8 m and say nothing of riding ticks.

## Checked and fine

- The (8) hooked tick: its throw is cancelled (`KnockT`, `KVx/KVz` 0) after `shakeTicks`. It keeps the 0.9 s shake stun on a Good latch, which matches "knock them all off with a stun". A Perfect writes 1.5 s through `hitEnemy` (`e.Stag = stun`, then `staggerWritten`), and the shake wrote no `WinchStun`, so the EX-2 lockout is not set. It drops from the partner's back under `Fall` while stunned, and is then reeled.
- `Review1` and `EX-2` still hold, now with no pause at all. `D170_2_TheStunRunsThroughAPullOnAWalker` and `...AYankOnADrone` pin exact tick counts.
- No new hashed state. Protocol 41 has a note, and the TDD section 7 row is updated.

## Round

Round 1 of 3. Back to the implementer: K-1 with its test, then K-3 (a) and (b). K-2: the implementer's call (fix, or a TDD note). K-4: kr0 or the implementer for credit, and the juicer for the cue. K-5: docs and gdd-keeper.

## Round 2 (2026-11-22)

I re-read `Sim/RaidItems.cs`, `RaidCombat.cs`, `RaidTick.cs`, `HlEvents.cs`, the winch tests and `hardlight-tdd.md`. I did not run the tests.

### Resolved

- **K-1.** The decrement is now `p.WinchOn == 1 && t.KnockT > 0 && t.KnockBy == p.Idx && p.WinchYankT > 0 && t.Stag > 0`.
  - The tick count is still exact. `WinchYankT` and `KnockT` both start at `(n - 0.5) dt` and both lose `dt` before the next mech step, so the n knock ticks are counted once each. A chained pulse sets both again before the decrement line.
  - A second pilot's pulse overwrites `KnockBy`, so only the pilot whose knock is running counts.
  - `K1_TwoLatchesOneYank_TheStunLosesEachTickOnce` pins it.
- **K-2.** Option A is built: in `winchDrop`, for a light target with this pilot's knock running, `Stag -= KnockT`.
  - It is off by up to half a tick (the pulse rounds the knock to `(n - 0.5) dt`), and it ignores a Cryo slow. The TDD notes this.
  - `K2_AYankCutShort_TheStunStillRunsWithTime` allows 1.5 ticks.
  - B 0, B 1 and B 5 never reach this code, because they wait for the yank.
- **K-3a.** `K3a_APerfectOnARidingTick_TheHookedOneHasTheWinchStun` checks that the hooked tick has `PileStun` with `WinchStun`, and that the other tick keeps 0.9 s with no flag.
- **K-3b.** `firePile` lists the pilot's own riders (`ownRiders`, ids) before the heavy's smash (`shakeTicks(p, 1)`, the existing rule), and the cable ray passes them.
  - The `hit.Latch != p.Idx` guard backs this up.
  - The list is transient, filled and read in the same call (`fireWinch` has one caller, `firePile`, which fills it first). It is not state and does not need hashing, and it is iterated in `Enemies` order, so it is deterministic.
  - `K3b_APilotsOwnRiderIsNeverHooked` covers it.
- **K-4.** `shakeTicks` gets `by` and how 3: thrown like how 0, with `KnockBy` set to the winch pilot. `TickShaken` B stays the partner and V is 3, documented in `HlEvents.cs`.
  - `PilotScope.MechOfB` routes the event to the partner, which is right: it is their riders coming off. The juicer is handling V 3 in parallel.
  - `D170_8_*` asserts `KnockBy == 0` and V 3 on every event.
- **K-5.** The TDD heading now says protocol 41, and the mag-winch line covers the K fixes (yank cut short, own riders, V 3, the Cryo approximation). The `RaidItems.cs` comment says "walkers (in code the heavy kinds...)".

### New (nit only)

- `RaidCombat.cs:181`: after the change, the `shakeTicks(p, 1, grade);` line is indented 24 spaces instead of 12. Cosmetic; fix it in passing.

### Still open elsewhere

- The juicer's V 3 view change. I have not reviewed it; it is views only.
- gdd-keeper should fold (2) reversed, (7) as "wall or walker", (8), (9) and (10) at land.

### Verdict: ready to land

Nothing must be fixed first. The verifier runs EditMode `HardlightWinchReelTests`, `HardlightItemTests`, the tick tests (`shakeTicks` changed: how 0 and 1 should be unchanged with `by` defaulting to -1), `NetCoreTests` with `Frames_AGuestsWinchReelKeepsTheHashesEqual`, the protocol-41 pins and `HardlightGoldenHashTests`.
