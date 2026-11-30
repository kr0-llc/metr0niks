# Review: QA fixes round 1 (branch qa-fixes-1, 1df314ea7..37967d357)

Reviewer, 2026-11-30, one round (kr0 2026-11-23). Checked against BOARD.md (the QA fixes round 1 row), hardlight-tdd.md section 7 Timing, hardlight.md (dev route, freshsave), GDD Co-op (gdd.md:557) and feedback/synthetic/qa/2026-11-30-anomaly.md. Unity tests not re-run; results taken from the hand-off: npm test green; simtest known reds only; utest --changed 36/36, then scoped NetCore 111, NetFlow 14, NetBoot 3, LibCamFeel 21.

## Verdict
No must-fix items; OK to land.
- Nothing under Sim/, Gen/ or Core/Rules changed, nothing on the wire changed, no goldens move, protocol stays 113 (no bump).
- The host's own setup reaches its game one Pump later. The host decides every frame and sends it to both machines, so this cannot desync them.

## Checked and fine
- QA-1: raidStart unchanged; EndRaid clears heldSetup (NetHost.cs:163, 175, 184, 342); the only reader is HlGame.Coop.cs:126 TakeSetup. The guest's 30 s limit applies only during a raid and ends at the first Frame, a Lobby message or EndRaid. A rejoin's Start also opens the wait, but the host is already sending frames, so it ends at once. Four NetCore tests pin it.
- QA-6: the join flow checks approval before its timeout (NetFlow.cs:126-137), so pumping first is the fix. The second pump in the same frame (NetLink.cs:156) finds an empty queue.
- QA-5: Opening.ConsoleFresh = All & ~Trained; two Core tests; spec updated.
- QA-4: SetHud(false) (HlGame.cs:299) is the only place the HUD is hidden, and it runs only on the garage, title, splash, report and lobby screens.
- -hlport: parse tests; Rejoin keeps the port; spec and TDD updated.

## Minor (next slice)
1. NetSession.cs:67 (code not changed here): a crashed guest who relaunches within about 30 s gets "room full". The old 10 s door drop made the join flow retry until the transport's 30 s timeout cleared the old connection; "room full" does not retry, so the join now fails at once. Rare, recoverable by joining again after about 30 s, no desync. Fix: Approve lets in any pilot whose build matches (or caps at MaxPilots + 1) and leaves the limit to the host's Hello check, which kicks an old same-token connection (NetHost.cs:506-508) and refuses an unknown token as room full (NetHost.cs:520). Add a NetCore test for a same-token Hello while the old connection is open. Open question for kr0 until built.
2. NetLink.cs:74: nothing tests the pump in ApprovalOf; the new flow test uses a fake approval and would have passed before the fix. Move the logic into an engine-free helper or test NetLink over loopback.
3. HlGame.Ops.cs:45: no test runs freshsave itself; check Save.Opening == ConsoleFresh after it.
4. LiberationZoneView.cs:192: the LIBERATED stamp now also hides on the report screen; check in play if it should stay.
5. The guest shows RECONNECTING for up to 30 s while the host builds, and a host crash mid-build is seen only after 30 s. Show a "host is building" message while InStartHandoff is set (already listed by the implementer).
6. Merge with main (115): keep main's protocol, no bump; expect a conflict in hardlight-tdd.md section 7.
7. ApprovalOf now pumps the client, though it reads like a check; rename it or comment it.

## Determinism
No change under Sim/, Gen/ or Core/Rules. The new clock reads (handoffSince, LastHandoff) are guest-side network timing and a log line; nothing new reads the clock inside the sim.
