# Review: Hardlight crew Flag (middle click), round 1 of 3

Reviewer, 2026-11-08. Diff `origin/main..HEAD` (implementer 5bfbb9c, 1f4f740, 4312c2a, 3c625a3; juicer 63763a2, 74a2c7f) against BOARD.md "Middle-click callout marker: plan (2026-11-08)", GDD-D91 (Proposed), `design/prototypes/hardlight.md` Controls, `hardlight-tdd.md` sections 6 and 7. No reference-sim rule is ported (the Flag is not in `tests/reference-sim/sim.js`), so there is no `T` comparison.

## Verdict

**Fix, then re-review.** The sim and `StateHash` are untouched, and confirmed flags agree on every machine. The bugs are all on the local side: a flag can be sent long after the press that made it, and the instant echo can disagree with its frame. Items R1-1 and R1-2 must be fixed. The rest are should-fix or notes.

## What holds (checked, no action)

- **Sim and hash.** The only sim read of `Px..Pz` is `Raid.cs:215`, `castSlot`, and it runs only when `inp.Power != 0 && p.PrevPower == 0`. `FlagBoard.Stamp`, `HlInput.Read` and `NetHost.KeepFlag` write `Px..Pz` only when `Power == 0`. The flag bytes reach no other line in `Sim/`. `GetHashCode` and `Equals` on `PilotInput` are used nowhere in netcode or hashing. No `Raid*.cs` change.
- **Both machines agree.** `Feed` runs after every step (`StepOnce`, `StepNet`, `FastStep` with `Silent`) on the frame's inputs. `Resolve` and `TargetAt` re-check the target on each machine's identical raid at the frame tick. The Backlog writes inputs with `W.Input`, so a rejoin rebuilds the board (`StartNetRaid` clears it first). `LateRule.Repeat` clears both fields. Lists keep insertion order, and the dictionaries are only used for lookups, so iteration order is safe.
- **A guest cannot abuse it.** Unknown kinds (> Crate) are dropped. A bad `FlagId` falls back to Here. A pilot can only remove their own flags. Each pilot has a 15-tick gap on frame ticks and at most 3 live flags. Positions are quantised ints, so they can never be NaN. The bytes never reach the sim.
- **Input.** Middle mouse has no other binding in the raid (only the Lab and archive cameras use it). The flag is skipped over UI when the cursor is free. `ClearLatched` clears it. Poll is gated by Paused, InputMuted and DevMuted.
- **Not Ping.** The word is Flag. The look is a diamond with no ring or outline. The map legend reads "FLAG · middle click" and the hint reads "MIDDLE flag", next to "R ping". The GDD is untouched; the GDD text waits for kr0 in D91.
- **Docs.** The TDD byte count (37) matches `W.Input`. Protocol is 5, and a protocol 4 peer is refused (tested).

## Findings, newest first

### Juicer pass (63763a2, 74a2c7f)

**J-1 Should fix. Fun risk: a near Enemy flag leaves its target.** In `art/hardlight/flag/flag-solo.png`, "ENEMY 21 M" is top-clamped at the top right, about 400 px from the drone it flags. `EnemyLift` 3.5 m plus `PinHeight` 168 px pushes a near target off the top, and `TopClamp` turns the pin into an edge pin. The partner then cannot tell which body it means. `FlagView.cs:20,121,134`: shrink the lift with distance, for example `EnemyLift * clamp(dist/60, 0.3, 1)`. Or, when the point itself is on screen, drop the stem and put the diamond on the body's top before using the edge mode. Recapture a 15 to 25 m enemy flag.

**J-2 Should fix: a new flag can go undrawn.** `FlagView.LateUpdate` walks `pins.Pins` oldest first and stops at `MaxViews` 8. Fading pins count, so with 6 live flags and 2 fading, the newest press is not drawn until a fade ends, which can take 0.3 s and also skips its burst. Draw live pins before fading ones, or walk newest first.

**J-3 Low. Perf: allocations every frame.** `foreach` over an `IReadOnlyList<T>` boxes the enumerator, once per frame in `FlagView.LateUpdate` (`pins.Pins`) and once per frame while the map is open in `NetsightScreen.DrawFlags` (`board.Live`). Use index loops. While the mech moves, `v.Words.text` is rebuilt on every metre change (a string concat and a Text mesh rebuild per pin per frame at speed). Throttle it to 10 Hz or round to 5 m past 100 m.

**J-4 Low. Scope creep: it runs in every scene.** `FlagView.Boot` (`RuntimeInitializeOnLoadMethod AfterSceneLoad`) builds a DontDestroyOnLoad canvas and two AudioSources in every Play session: the Lab, other prototypes, and other assemblies' PlayMode tests. It is harmless (it hides when there is no `HlRunner`), but create it lazily on the first `HlRunner.Instance` or from the Hardlight scene.

**J-5 Fun risk, for kr0's ear.** `FlagChirp` is two notes a perfect fifth apart (587/880 Hz). `PingCast` is also a fifth (1320/1980 Hz). It is lower and shorter, but the shape is close. Have kr0 listen to both back to back. The partner chirp at 0.26 has not been heard in a fight mix (the juicer note says so).

**J-6 Note: the evidence overstates.** The juicer note says `git diff -- Hardlight/Sim` was empty "before and after: no sim change". It was run on the working tree after the implementer had committed. `origin/main..HEAD` does change `Sim/PilotInput.cs` (fields, `Equals`, `GetHashCode`). That is harmless, because `Raid` reads none of them. Reword the BOARD line to "PilotInput gained view-only fields; `Raid*.cs` unchanged; goldens 3/3".

**J-7 Note, fun: discoverability.** The bottom control strip has no "MMB flag" hint (`HlHud` was not claimed). A solo player only learns the key from the map hint. Add it in a follow-up claim of `HlHud`.

### Implementer pass (5bfbb9c, 1f4f740, 4312c2a)

**R1-1 Must fix: a refused echo still sends the flag later.** `HlInput.PressFlag` stores `flag` on any press during Poll. `HlRunner.cs:284` refuses the echo when Autopilot or ScriptedInput is on or the raid is not Playing, but `flag` stays pending. `SampleDevices` returns a plain input while the local mech is dead or muted, so the flag is not sent. It is sent with the next `Read`, possibly many seconds later: after a co-op revive, when F9 autopilot is switched off, or after the Choosing prompt. A dead pilot's press is echoed (the echo checks only `Raid.State`, not `Mechs[LocalIdx].Dead`), then ends `Lost` after 45 ticks, and then the stale flag lands on revive. The plan also scopes dead pilots out ("flags for a dead pilot's camera beyond seeing them"). Fix:
- Gate `PressFlag` on: local mech alive, `Raid.State == Playing`, `!Autopilot`, `!ScriptedInput`.
- Clear `flag` whenever its echo is refused.
- Clear `flag` in the muted or dead branch of `SampleDevices`.

Add a test: a dead pilot's middle click sends nothing after the revive.

**R1-2 Must fix: the echo gap and the frame gap use different clocks.**
- `FlagBoard.Echo` measures the 15-tick gap on the local `Raid.Tick` at press time. `Feed` measures it on frame ticks.
- The frame tick is the sample tick plus the input delay, which moves between `MinDelay` 4 and `MaxDelay` 12. When the delay shrinks between two presses, the echo is accepted but the frame drops the press. The dangling echo is then matched, by order, to the pilot's next frame press. That press takes the old serial quietly, with no Placed. Its own echo stays as a second marker at the same spot until `Lost` (45 ticks).
- When the delay grows, the echo is refused but the frame places the flag: the partner sees a flag that the presser saw "fail".
- Two more paths send a press other than the echoed one. A second press inside one sample overwrites `flag`: the echo is refused by its gap, but the newer press goes on the wire. `NetHost.KeepFlag` has the same problem: "the newer press wins" when it should keep the press that was echoed.

Fix:
- (a) Make the sender authoritative. `PressFlag` ignores a press while one is pending, and a press its echo refused is never sent. `KeepFlag` keeps the older press.
- (b) Match an echo to its frame by a 2-bit press counter in `Flag` bits 4 to 6 (bits 0 to 2 are the kind, bit 7 is the map bit), not by order. Or make `Feed`'s gap at most `RepeatGap - (MaxDelay - MinDelay)` (7 ticks), so a press the sender accepted is never dropped by the frame.

The plan said the echo is keyed by its stamped tick. The note explains why that changed; record the final rule in `hardlight-tdd.md` section 7. Add a test in which the delay changes from 12 to 4 between two presses 16 ticks apart: one marker each, no Lost.

**R1-3 Should fix: a crosshair Here flag can land somewhere other than its echo.** The echo uses the press-time `HlAim.Point`. The frame uses `AimX..Z` from the later `Read`, after the mouse may have moved, and at 150 m a quick flick moves it metres. The kind and id are resolved at press time, but the position comes from `Read`. The 3 m re-flag removal can then disagree: the echo hides a flag that the frame keeps. Since `Px..Pz` is free whenever `Power == 0`, always carry the press point in `Px..Pz`, so bit 7 means "at P". Fall back to the aim point only when a hand cast holds `Px` that tick.

**R1-4 Missing tests.**
- `Flags_NeverChangeTheStateHash` sets `Flag` but never writes `Px..Pz`, so the reuse of the map point is untested. Add a test with map flags written through `FlagBoard.Stamp` (Power 0, `Px..Pz` changed), plus one map flag on the same tick as a hand cast (`WithSlot`). Check that the hash equals a no-flag run and that the cast lands at the cast cursor.
- A `KeepFlag` case where both inputs carry a flag, asserting the rule chosen in R1-2.
- The dead-pilot case from R1-1.

**R1-5 Note: the desync JSON lacks the flag bytes.** `HlGame.Coop.cs` does not list the flag bytes. This is already listed as Not done; carry it to Open with R1-8 of the dev-console review.

## Hand-off

Implementer: R1-1, R1-2, R1-3, R1-4 (claimed files `HlInput`, `HlRunner`, `FlagBoard`, `NetHost`, tests). Juicer: J-1, J-2, J-3, and J-4 optional. Orchestrator or BOARD: J-6 wording, J-7 to `design/proposals.md` or the next HUD claim. kr0: J-5 listen, GDD-D91 mark. Verifier: still owed a two-build co-op run (partner colour, quieter chirp, echo with real delay).

# Round 2 of 3

Reviewer, 2026-11-08. Diff `74a2c7f..HEAD` (implementer e444254, 7d8479f; juicer 1d9bb56) against the round 1 items above. I only read the code; I ran no tests.

## Verdict

**Pass to the verifier, with one small fix.** Every round 1 item is fixed except J-7, which is a bookkeeping item. The sim and hash are still safe. There are three new findings, all low. N-1 is worth a one-line fix in round 3 or with the verifier's pass. N-2 and N-3 are notes.

## Round 1 items

| Item | Status | Evidence |
| --- | --- | --- |
| R1-1 stale flag after a refused echo | Fixed | `PressFlag` takes a press only from a live mech in Playing, and only when no other press is pending. `HlRunner` calls `DropFlag` when the echo is refused (Autopilot, ScriptedInput, dead, gap). `SampleDevices` drops the pending flag on its muted or dead path. Tested by `ADeadPilotsMiddleClick_IsNeverPending` and PlayMode `MiddleClick_UnderTheAutopilot_IsNeverSentLater`. |
| R1-2 echo and frame on different clocks | Fixed | The sender is authoritative: the 15-tick gap is on the sender's tick, and a press the echo refuses is never sent. `FrameGap` is 7, which is 15 minus `MaxDelay - MinDelay`; a test asserts this against `NetConfig`, so a config change will fail it. The echo is matched by slot and a 2-bit counter. `KeepFlag` now keeps the older press. Tested by `DelayDropsFrom12To4_...`, `Echo_MatchesItsFrameByThePressCounter` and the `KeepFlag` net test. The rule is in TDD section 7, "Crew Flag echo". |
| R1-3 crosshair flag lands at the later aim | Fixed | The press point now rides in `Px..Pz` (bit 7 `FlagAtP`) whenever `Power == 0`. On a cast tick it falls back to the aim point, and the aim is never written. Tested by `ACrosshairFlag_LandsAtThePressPoint_NotTheLaterAim`. |
| R1-4 missing tests | Fixed | `MapFlagsInPx_AndAFlagOnACastTick_NeverChangeTheHash_AndTheCastKeepsItsCursor`: `Px..Pz` rewritten every 30 ticks plus a flag on a Ping cast tick, with the same hash as a no-flag run and the cast keeping its cursor. The other three tests are listed in the rows above. |
| R1-5 desync JSON lacks the flag bytes | Open, as agreed | Carry it to Open on BOARD with the dev-bytes gap. |
| J-1 near Enemy flag leaves its target | Fixed | `FlagPins.EnemyLift` scales with distance, and `Fit` has Full, Compact and Edge modes. The retaken capture shows "Enemy 19 m" on its drone. |
| J-2 new flag can go undrawn | Fixed | `FlagPins.Order` draws live pins first and does not allocate. |
| J-3 per-frame allocations | Fixed | Index loops in `FlagView` and `NetsightScreen.DrawFlags`. The distance text updates at most every 0.1 s and rounds to 5 m past 100 m. |
| J-4 runs in every scene | Accepted | A hidden watcher object still boots in every scene. The canvas, clips and voices are built only on the first bind to a runner. That is enough. |
| J-5 chirp sounds like Ping | Fixed in code, still for kr0's ear | The chirp is now a falling minor third (740 then 622 Hz) against Ping's rising fifth. |
| J-6 sim-change wording | Fixed | BOARD line reworded. |
| J-7 no middle-click hint in the HUD strip | **Not recorded** | Neither BOARD nor `design/proposals.md` has it. The orchestrator should add a row, for example "Flag hint in the HlHud control strip (needs an HlHud claim)". |

## New findings, newest first

**N-1 Low, should fix: `KeepFlag` drops a map flag's point on a cast tick, which makes a TDD claim false.**
- `NetHost.KeepFlag` clears `FlagAtP` whenever `s.Power != 0`, even for a map flag (`FlagFromMap`).
- `HlInput.Read` keeps `FlagAtP` for a map flag on a cast tick, because `Px..Pz` then holds the same map cursor.
- So on the `KeepFlag` path, a map flag falls back to the braced mech's aim point. That point can be far from where the pilot flagged on the map.
- The TDD "Crew Flag echo" row says "else a map flag shares the cast cursor", which is false on this path.
- `FlagBoard.Stamp` has the same rule: AtP only when `Power == 0`. The new hash test asserts that rule ("the flag rides the aim point on a cast tick" for a map stamp), so it locks in the inconsistency.
- In play this is rare: it needs the host's delay to shrink and a hand cast on that same tick. It does not touch the sim: `Px..Pz` stays the cast's in every case.
- Fix: in `KeepFlag`, and in `Stamp` when `atMap`, keep `FlagAtP` when the flag came from the map. Update the test's assert to match.

**N-2 Low, note: the 2-bit press counter can be reused while an old frame is still in flight.** `Echo` drops an older echo with the same counter (the wrap). If that older press's frame then arrives late (RTT over 45 ticks, 750 ms), it matches the newer echo. It quietly moves that echo to the old point, and the newer press's own frame then raises a second Placed. This needs four presses inside about 60 ticks plus a 750 ms stall. Bit 6 of `Flag` is free: widening the counter to bits 4 to 6 (3 bits) costs nothing and pushes the case out of reach. This is not a determinism issue: echoes are local, and confirmed flags still agree.

**N-3 Note for the verifier: the gap's margin assumes the delay is the only drift.**
- The echo gap is measured on `Raid.Tick` at the press. The frame gap is measured on the tick the sample carries.
- `FrameGap` 7 covers a delay step of up to 8.
- If a guest's sampler ever tags samples while its `Raid.Tick` is frozen (a stall), the two clocks could drift by more than 8. The cost would only be a refused frame press, then a `Lost` echo, never a desync.
- In the two-build run, flag twice about 0.3 s apart through a forced stall (`StallAfter`) and check for one marker each and no `Lost`.

## Hand-off

- Implementer, optional round 3: N-1, and N-2 if cheap. Both are in claimed files (`NetHost`, `FlagBoard`, `HardlightFlagTests`).
- Orchestrator: J-7 to BOARD or `design/proposals.md`; R1-5 to Open.
- Verifier: the two-build co-op run, with N-3's stall check, partner colour, partner chirp volume and the echo under real delay.
- kr0: listen to the chirp next to Ping (J-5), and mark GDD-D91.
