# Review: Hardlight playthrough fixes (round 1 of 3)

Reviewer, 2026-11-07. Diff `db481e3..HEAD` (a937ed6, 029d340, b102c19, 606c0be) against the plan in `BOARD.md` "Hardlight playthrough fixes: plan (2026-11-07)", `design/prototypes/hardlight.md` Controls and `hardlight-tdd.md` section 7. I read it cold and ran no Unity tests. No `Sim/` file changed (diff stat checked), so this slice carries no rule port and has nothing to compare against `tests/reference-sim/sim.js`. Goldens are untouched.

Verdict: **fix before verify.** Fixes 2 and 4 deliver most of kr0's ask. Fix 3 adds two ways for a guest to get stuck after a raid that the old 4 s `Link.Leave` used to hide. Fix 1 still lags in play: the paper map and the close re-mesh.

## Findings, newest problem first

### 1. Co-op: a guest who rejoins after the host's EndRaid is stuck in a dead raid (regression, high)
Where: `NetHost.EndRaid` (removes disconnected pilots), `NetHost.OnHello` (Lobby branch), `HlGame.NetTick`.
What happens: the guest drops near the end, the host's raid ends and `EndRaid` deletes the guest's slot. The guest presses Rejoin, so `OnHello` runs in Lobby, gives a fresh lobby slot and sends `Welcome`, and never sends a `Start`. The guest's `HlGame` stays in `Phase.Raid` with `ended == false`. It never gets a Setup, its raid never reaches the end tick, and the only way out is pause > Abandon, which counts as a **death** even though the team extracted. Before this change the host closed after 4 s and the rejoin got `HostClosed`.
Do: when a client in `Phase.Raid` (or a rejoining client whose game is still in a raid) receives `Welcome` or `Lobby` from a host in Lobby, end its raid the "host ended" way: no death, InRaid cleared, the plan 8b host-vanished path. Then put it in the co-op garage or the lobby. Alternatively the host answers a rejoin token from the raid that just ended with Reject `HostClosed`-like semantics. Test: NetCoreTests, a guest drops before the end tick and rejoins after the host's EndRaid; it must not sit in Raid.

### 2. Co-op: a guest that misses the end tick never ends (high)
Where: `HlRunner.FastStep` (`Raid.Events.Clear()` without dispatch), `NetClient.OnMessage` Lobby guard, `NetHost.OnMessage` Hash guard.
(a) When the guest is more than 90 frames behind (`FastForwardBacklog`), FastStep drops `Extracted`/`RaidLost`. `HlGame.OnSim` never runs and `OnNetRaidOver` never calls `NetClient.EndRaid`. Being 90 frames behind is about 1.5 s: a browser guest on a throttled tab, a GC spike, or the first-close stall in finding 4. The client then ignores every Lobby message forever (`if (Phase == NetPhase.Raid) break;`). Host Lobby broadcasts keep `LastRecv` fresh, so the host-silence timeout never fires either. The event drop existed before this change, but the old 4 s Leave turned it into a "host left". Now it is a permanent stuck room.
(b) A guest that asks for a resync (`AskResync`, Hash -1) after the host's EndRaid gets no answer, because the host now drops Hash outside Raid and `log` is cleared. The guest sits in Raid with empty Frames, same stuck state.
Do: in `HlGame.Update`, add a fallback: `run.NetLive && run.Raid.State != RaidState.Playing && !ended` runs the end path (Extracted or RaidLost from `Raid.State`). For (b), when a client in Raid with no frames queued receives a `Lobby` message for more than about 2 s, give up the raid via the host-ended path rather than ignoring it. Tests: guest fast-forwards across the end tick; guest asks to resync after the host's EndRaid.

### 3. Partner events still move my camera and flash my screen (medium, kr0 ask 4)
`HlFeel` and `HlHud` are scoped now, but these places are not:
- `Feel/ItemFx.cs:64`: a partner's rail Shot calls `feel.CameraFx.PushToward(..., 0.5f)` on my camera. Guard it with `!PilotScope.IsOther(e, runner.LocalIdx)`. The juicer listed this as open; it needs a claim.
- `Feel/FeelCues.cs:123` `PodTaken`: V is the taker's mech index, but `PilotScope.MechOf` does not cover it, so a partner taking a pod gives me Punch -1.5 and Trauma 0.05. Add PodTaken with `(int)e.V` (when >= 0) as the mech, or special-case it in `FeelCues.For(e, local)`.
- `KnockImpact` (`HlFeel.cs:133`, cue HitStop 0.05): a partner's heavy knocks an enemy into a wall and I get hit-stop. The event carries no mech. Either the sim-side event gets one (needs a Sim edit plus a hash check, so not this slice) or the view drops hit-stop for KnockImpact in co-op.
- `SniperLock` (Flash 0.12), `SniperShot` B=1 (Flash 0.3, Trauma 0.3) and `BulwarkBash` B=1 (`RosterFx` Impact frame) flash my screen when the target was my partner. These are enemy events with no mech id. Same option: an off-screen scope in co-op, or leave them as world events and say so in the feedback map.
- `Ui/LoopHud.cs:49`: the extract and Overtime prompt reads `r.Mechs[0]`, so the guest sees the host's scrap and armour ("Keep {m.Scrap}"). This is the same class of bug kr0 reported. Use `run.LocalIdx`.
- Other `Mechs[0]` reads that make the guest's view follow the host: `HlLook.cs:192` (see-through focus: blockers between the guest's camera and the guest's mech do not stipple; the stipple centres on the host), `HlPodFx.cs:146` (pod arrows point from the host), `HlAmbience.cs:84` (combat mix from the host's position), `HlBlackoutFx.cs:156`, `HlDashFx.cs:110`. HlLook is the one a guest will notice. The others can go on a follow-up list.

### 4. Netsight close still re-meshes the district after any collapse while open (medium-high, kr0 ask 1)
Where: `NetsightView.OnEvent` sets `gridMoved` on any ChunkBroken, ChunkFall or ChunkLanded. `RestoreStreetMaterials` then returns false and the close runs `district.ApplyOverride()`, which re-meshes every column (the implementer saw about 0.8 s for one frame in the Editor).
Why it matters: this is a demolition game and the sim keeps running while the map is open. In co-op the partner keeps shooting, and Blackout or the mortar break chunks, so in real play closing after something broke is common, not rare. The PlayMode test toggles on an idle district, so it never hits this path.
Do: restore the kept arrays for unchanged columns and re-mesh only the columns whose chunks changed while the map was open. Add a PlayMode or EditMode test: break a chunk while open, then close and assert `LastSetOpenMs` stays under budget.

### 5. The paper map still lags the camera (medium, kr0 ask 1; the spec line is now half true)
Where: `Ui/NetsightScreen.cs:21`, `OpenTime = 0.3f, CloseTime = 0.18f`. The map group reaches full alpha at t of about 0.78, so about 0.23 s to open. On close the paper frame and flaps stay on screen for 180 ms after the camera is already back in 80 ms.
`hardlight.md` Controls now says "0.12 s in, 0.08 s out", but that is true only of the camera. The juicer flagged it as open (a); it is part of kr0's ask, not polish.
Do: claim `NetsightScreen.cs` and set 0.12 / 0.08 (or snap the close). Update the range test in `HardlightNetsightMapTests`.

### 6. Under a deck, the mouse has a dead zone after you walk in (low, fun risk)
Where: `ChaseCamera.Follow`. `Pitch` is clamped to the view's -35..55, and `DeckPitch` clamps only the rendered pitch to 30. Walk under the deck while looking down 55° and you must move the mouse through 25° that do nothing before the view moves. The old `Min(Pitch, 4)` had the same problem, but now kr0 will be aiming down there on purpose.
Do: when `low` reaches 1, write the clamp back into `Pitch` (or clamp `Pitch` to the deck range as `low` rises).

### 7. Missing camera-floor test at pitch -35 (low)
Looking up from -35° puts the lens below the pivot by about dist·sin35 (≈ 9.8 m at 17 m). It stays above the street only because the fat ray hits ground cells. Near the grid edge (the case `HlAim`'s floor-plane fallback exists for) there may be no ground cell. `UnderTheDeck_PitchedUp_...` throws away `camPos`.
Do: assert `camPos.y > FloorAt(camPos) + 0.5` in the pitched-up tests, and add an open-sky -35 case.

### 8. The `HlAim` near-floor skip branch is effectively dead (low, test gap)
The ray passes the pivot's depth at the pivot's height, which is 7.5 m or more above the feet. So `toFeet < skip` never holds for the chase views, and no test exercises the branch. That is harmless, but the implementer note credits it with part of fix 2.
Do: either drop it or add a test where it changes the result (a low Shoulder view). The real fix is `DeckPitch`.

### 9. Map cursor height is inconsistent at the start (low)
`NetsightBlend.CursorStart` uses `FloorAt(x, z, 1, m.Y)` (the street under a deck), but `HlInput.Poll` re-floors with `FloorAt(..., 40)` (the deck top) on the first mouse move. Casting before moving targets the street; one nudge later it targets the deck. Use the same probe height in both places.

### 10. Docs (low)
`hardlight-tdd.md` Feel layer row does not mention `FeelCues.For(e, localIdx)` / `HlFeelHud.Partner` scoping or the `SetOpen` material keep (juicer open c). It has to be updated before Done. The "After a raid" row in section 7 should also name the stuck cases above once they are fixed, plus the rule that a rejoin after the end gets no slot back. The GDD is untouched, and I found no build wording in it.

### 11. Small notes
- Host side: a partner leaving on the report gives two toasts ("<name> left" from `OnGone`, then "Your partner left. Back to solo."). Drop one.
- Guest side: if the host closes while the guest is on the report, `CoopGarageNow` sees `Phase == Ended` and shows no "Back to solo" toast; it relies on the `HostLeft` note. That is fine, but it is not covered by a test. The PlayMode tests are host-only, so add a guest-side "Continue leads to the co-op garage" check.
- `NetHost.tokenOf` keeps the entries of removed pilots after `EndRaid`. Harmless, but clean it in the removal loop.

## What is right
- No Sim edit; Protocol stays 3; `EndRaid` on both sides is symmetric, and the loopback tests cover the same end hash, Ready reset, a pilot dropped mid-raid and a second Setup.
- Netsight blend on unscaled time, the cursor on my mech, `RevealTime` 0.1, and the close material swap on an idle district.
- `PilotScope` covers every A-side and B-side mech event in `HlEvents.cs` except PodTaken (V side). `HlHud` and `HlFeelHud` gate correctly, and `LocalIdx` replaces `Mechs[0]` in `HlFeel`.
- `DeckPitch` actually opens floor aim under the deck, with a real-seed test.

## Open questions
None for kr0 yet (round 1). Items 1 to 5 go back to the implementer (1, 2, 3 LoopHud) and the juicer (3 feel, 4, 5 with a claim on `NetsightScreen.cs` and `ItemFx.cs`).

# Round 2 (2026-11-07)

Diff `606c0be..HEAD`: 2c57e31, 5aa2819, dd56db5 (implementer) and 1df3506 (juicer). I read it cold and ran no Unity tests. Still no `Sim/` change.

Verdict: **pass to the verifier.** Every round 1 finding is fixed or answered. I found no new break that blocks; the items below are low and can ride along or go to kr0.

## Round 1 findings, checked

| # | Status | How |
| --- | --- | --- |
| 1 Rejoin after EndRaid stuck | Fixed | `NetClient.HostInLobby` plus `HlGame.LeftBehind` run `RoomEndedWithoutMe`: no death, InRaid cleared, toast, then the co-op or solo garage through `CoopGarageNow`. It uses `Link.Client` (the new client), not the runner's old feed, which is right. A mid-raid rejoin is not caught: the host is in Raid, so it sends no Lobby. Both cases are tested. |
| 2a End stepped over by FastStep | Fixed | `HlGame.MissedTheEnd` in `Update` runs `OnExtracted` or `EndByDeath` from `Raid.State`. It runs before `NetTick`, so `LeftBehind` cannot fire on the same frame. It also covers a host whose own runner fast-forwards. |
| 2b Resync after end | Fixed | `LobbyGiveUp`: 2 s of Lobby with `Frames.Count == 0`. A guest that really is still stepping always has frames queued: the host sends every frame up to the end tick before its first Lobby, and the channel is ordered. So the timer cannot fire on a healthy guest. Tested. |
| 3 Partner leaks | Fixed | ItemFx rail push is gated. PodTaken V is now the owner. KnockImpact goes through `KnockLedger`. Sniper and Bulwark strikes go through `TargetOf`. LoopHud, HlLook, HlPodFx, HlAmbience and HlBlackoutFx read `LocalIdx`, and HlDashFx streaks follow each mech. RosterFx Hurt and Impact go through `HlFeelHud.Partner`. The only `Mechs[0]` left in Runtime is an unused local in `ReportScreen.Open` (delete it) and the solo `Restart`. |
| 4 Close re-mesh | Fixed | `ColumnSwap` replaces `DistrictView.Override`. `DistrictView.Update` re-meshes dirty columns, and `NetsightView.LateUpdate` runs after it, re-keeps the fresh street and puts the hologram back on before the frame draws. So there is no one-frame street flash and the close never re-meshes. Columns made while the map is open are caught by the child-count change. The 8 synthetic tests cover break, re-mesh on the closing frame, a new column and the time budget. |
| 5 Paper map lag | Fixed | `NetsightScreen` 0.12 / 0.08, with a test tied to `NetsightBlend`. `hardlight.md` "0.12 s in, 0.08 s out" is now true. |
| 6 Pitch dead zone | Fixed | `Pitch` is written back from `DeckPitch`. |
| 7 Lens below floor | Fixed | Tested in the open at -35. |
| 8 Dead `HlAim` branch | Fixed | Removed, with a one-line reason. |
| 9 Cursor height | Fixed | One probe, `NetsightBlend.CursorFloor`, used by the start and the mouse. Tested. |
| 10 Docs | Mostly | Section 7 "After a raid" and the Feel row are updated. See R2-4. |
| 11 Small notes | Partly | `tokenOf` is cleaned. The double toast and the guest-side PlayMode Continue test are not addressed (see R2-5). |

## Round 2 findings, newest problem first

### R2-1. A guest who gives up after a resync loses an extract the team made (low, fun risk, question for kr0)
`LobbyGiveUp` ends the guest's raid the host-ended way: nothing banked and no climb, even when the host's raid ended in Extracted. It is rare, needing a frame gap in roughly the last second of the raid, and with no protocol change the guest cannot step to the end. But it is a silent loss of a whole raid's scrap.
Options: (a) accept it and keep the toast, which already says "nothing banked"; (b) a later protocol bump sends the end state (Extracted or Lost and the tick) in the Lobby message so a guest who gave up can bank. This is a kr0 call, so I list it under Open questions.

### R2-2. `TargetOf` skips dead mechs on post-step state (low)
`FeelCues.TargetOf` runs after `Raid.Step`, so a sniper shot that kills me sees `Mechs[me].Dead`. It then picks my partner as the target, and my killing hit gets no flash from the SniperShot cue. MechHit and MechDead with A = me still flash, so this is cosmetic.
Do: don't filter on `Dead` (nearest mech only), or prefer a mech with a MechHit at the same tick.

### R2-3. Leaving from the Dropped overlay after the room ended still counts as a death (low, edge)
A guest who drops near the end and then picks Leave instead of Rejoin goes through `Abandon`, so `EndByDeath` runs, even though the raid is already over on the host. They cannot know that. It is plan 8b as written, but worth one line in the toast or a kr0 note. No code change is required this slice.

### R2-4. TDD Feel row describes the round 1 mechanism (low, docs)
`hardlight-tdd.md` Feel layer row still says `SetOpen` "keeps each district column's street materials on open". It should name `ColumnSwap`: no `DistrictView.Override`, and the `LateUpdate` re-keep of re-meshed columns. It should also name `FeelCues.Of` with `KnockLedger` and the nearest-mech target inference (an inferred target is a view-side guess, which is worth stating). The juicer had no claim on the TDD, so the verifier should make this edit.

### R2-5. Leftovers (low)
- Host: when a partner leaves on the report, the host still gets two toasts.
- No guest-side PlayMode check yet that the report's Continue leads to the co-op garage, and no PlayMode check of `RoomEndedWithoutMe`. The verifier's two-player run should cover both by hand.
- `ReportScreen.cs:52`: an unused `var m = r.Mechs[0]`.

## Open questions for kr0 (from this review)
- R2-1: when a guest's connection drops a frame in the last second and the guest has to give up, should it still bank the extract the team made? That needs a protocol bump; today it banks nothing.
