# Foundry slice 6a "Op flow in the game": review round 1

Reviewer, 2026-11-17. Branch `foundry-6a` in `/home/user/wt-6a`, `git diff e84b7c09..HEAD` (f2530b79 code, 8edfd1ec tests, 8fc379fb docs). Read against build plan section 7, campaign spec sections 1 to 6, 9 and 11, the BOARD 6a hand-off, and kr0's rulings (one op at a time; a destroyed truck loses the raid, no truck resume). `npm test` passes on the branch. Runtime, Net and Dev were read by hand for compile errors, since there is no Unity compiler here.

**Verdict:** the logic core (`OpFlow`) is sound and well tested. I found no compile errors in `HlGame.Ops.cs`, `OpFlow.cs`, the HlGame hooks or the Net and Dev edits: names, types, overloads and namespaces all resolve (`Feel.AudioGate`, `NetLink.Toasts`, `Campaign.Rules`, `Mathf.Clamp(int, float, float)`, nested interpolated strings). The sim is untouched. Two high items need a fix before the verifier: the safety of kr0's real save, and the dev and QA tools that set a level, which now break silently. The rest are medium and low.

## High

**H1. kr0's real save rests on a fail-open guess about the "automated run".**
- Where: `Runtime/HlGame.Ops.cs:27-34`, `HlGame.cs:24`, `HlGame.cs:67`.
- `PersistCampaign` is now `true`. A run writes `persistentDataPath/hardlight/player-0.json` unless one of these is true: batchmode, `AudioGate.TestRun`, `-hlpreflight`/`-autopilot`, or `SaveDirOverride`.
- `TestRun` comes from `AudioGateTestHook`. After the PlayMode domain reload, the hook reads it through reflection into the internal `TestRunnerApi.IsRunActive`. That read is designed to fail *open*: "anything doubtful: never leave the Editor muted". For audio that is right. For the save it is the wrong direction.
- An agent that drives a non-batchmode Editor Play session also writes kr0's file. That covers unity-cli or MCP play, the verifier's hand run asked for in the hand-off ("First Light, map, op 2 ..., death, resume"), and playtester or screenshot passes. Agents share kr0's machine. In those runs `freshsave` (not sandboxed, `DevConsole.cs:169`) moves kr0's real save to `.bak`.
- Fix:
  1. Make an explicit opt-in or out the authority: a `-hlsavedir PATH` / `HL_SAVE_DIR` override and an `-hlnosave` flag, read in `SaveDirFor`.
  2. Put the rule in the metr0niks-unity skill and the verifier and playtester briefs: every agent Editor or player run passes it.
  3. Add a test that a game started with neither flag nor override, under the Test Runner, never resolves to `persistentDataPath`. Or assert `Store.Dir != persistentDataPath/hardlight` in a PlayMode `[SetUp]` base class.

  Until this is done, the verifier must not hand-run in the Editor without `SaveDirOverride`.

**H2. The dev `level N`, `restart` and every level scenario now play something else, silently.**
- Where: `HlGame.cs:183-193`, `Dev/DevConsole.cs:255-261,283-292`, `Dev/DevScenario.cs:68-70`, `Dev/Scenarios/level5-final.json`, `mobperf-*.json`.
- A solo `DropIn` always plays an op step at the op's alert, so `Save.Level` no longer reaches the raid. `level 5; restart` plays First Light at alert 1. `level5-final` ("wave 5 final boss at level 5") and the `mobperf-*` level-3 scenarios run at alert 1.
- Once First Light is taken in the sandbox and no op is in progress, `restart` opens the city map, and `Restart()` then reads `Ctx.Raid`: a stale raid, or an NRE that is caught as "error". The scenario reports "no raid".
- The hardlight.md spec lists `level N` as "Commonly used", and the playtester and tuning sweeps lean on scenarios. Nothing in the diff or the docs says these changed.
- Fix: in a dev-sandboxed session, `level N` should drive the raid. Options: a dev `OpStamp` override that `DropIn` honours (alert = N), or `restart` falls back to the climb path when `Session.Sandboxed` and a level was set. Also make `Restart()` say "no raid: the city map opened" when the drop did not start a raid. Add a DevConsole test for `level 3; restart` giving `Raid.LevelNo == 3`.

## Medium

**M1. A co-op op raid does not play the step's seed.**
- Where: `HlGame.Coop.cs:45` (`Link.Host.Seed = ChosenSeed`), `NetHost.cs:107`.
- Solo uses `OpFlow.RaidSeed(OpSeed, step)` (EX-8: a death and a retry play the same raid). The room still plays the host's garage roll, which re-rolls on every `ShowGarage` and `OpenLobby`. A co-op wipe then replays a different layout, plan and twist. That is the reroll EX-8 closed for solo, and the brief asks for "seeds per op step".
- Fix: in `PushRoomOp`, when `RoomOp().IsOp` and no seed is typed, set `Link.Host.Seed = OpFlow.RaidSeed(Campaign.Progress.OpSeed or the op's seed for a fresh First Light, step)`. Add a test.

**M2. The host decides the room's op twice, so the machines can disagree.**
- Where: `HlGame.Ops.cs:177-189`, `NetHost.cs:59-78`.
- Guests take the op from the last Lobby message (`NetHost.OpId/OpStep/...`), and the host's `EffectiveLevel` (the sim's level) also uses those stored fields. The host's own `PrepareNetOp`, though, recomputes `RoomOp()` from its live campaign.
- `PushRoomOp` runs only from `PushPilot`, that is from the lobby screen, `ReturnToLobby`, HlNetBoot and dev lobby commands. A start from the co-op garage after a raid that moved the host's op (`NetTick` accepts a setup in `Phase.Garage`) can leave the stored op stale.
- The result: the sim plays the stale alert, guests stamp the stale step, and the host stamps another step, or `None` and runs the climb `Advance`.
- Fix: the host's `PrepareNetOp` should read back `Link.Host.OpId/OpStep/OpKind/OpAlert`, the same values the guests got. Also call `PushRoomOp` in `ShowGarage` when `coopGarage`, and after every op state change.

**M3. A typed seed overrides the op step's seed, which re-opens the EX-8 reroll in solo.**
- Where: `HlGame.Ops.cs:57`.
- A player who dies on a step can type a new seed and retry an easier layout, plan or twist. The hand-off states "a typed seed wins" as a choice, but no decision row or exploit-hunter check backs it.
- Fix: one of these:
  - ignore a typed seed inside a non-Sweep op;
  - allow it only in a dev-sandboxed session;
  - log it as an open question for kr0 or the exploit-hunter (`BOARD.md` open items).

**M4. The garage and the briefing show a seed, level and twist that the drop will not play.**
- Where: `Ui/GarageScreen.cs:288-296`, `Ui/BriefingScreen.cs:48-49`.
- Both show `c.PlanFor(game.ChosenSeed)` at `Save.Level`, but the op raid plays `RaidSeed(OpSeed, step)` at the op's alert.
- The hand-off's open item (e) names only the report's level line. Add these two screens to it, or expose `HlGame.NextRaidPreview()` (seed, level, plan) from `HlGame.Ops` for 6b to bind. GarageScreen is out of 6a's files, so a BOARD note is the minimum.

**M5. With the disk save now live, a second "New campaign" or `freshsave` destroys the real save.**
- Where: `HlSaveStore.cs:62-68`, `HlGame.cs:135`.
- `Backup()` deletes the old `.bak` before it moves the file. New campaign twice leaves the `.bak` holding the first fresh save, and kr0's campaign is gone.
- `ResumeFromCode` (`HlGame.cs:148`) backs up nothing, so the next write point overwrites the file.
- This was harmless while saving was off, and 6a turns it on.
- Fix: timestamped backups, or keep the `.bak` when it is newer than the file. Back up in `ResumeFromCode` too, and put a confirmation on the title screen's NEW CAMPAIGN (6b or UI thread).

**M6. The node rule differs for the pilot whose step it is and for a guest.**
- Where: `OpFlow.cs:175-179` and `190-199`.
- A guest needs `alive` (spec 11: "alive when the terminal was activated"), but the pilot whose own step it is takes the node through `CompleteRaid` even when downed and carried out.
- Fix: one rule for both. Either pass `alive` into the own-step path for the last step (keep the step pay, withhold `Take`), or record that kr0 accepts the asymmetry. The `Dead` flag is also set for a downed pilot, so a pilot who activated the terminal and was then downed loses the node. That approximation is already noted in the hand-off as (b).

**M7. Tests that are missing.**
- No Net round-trip test exists:
  - `SetOp` leads to the Lobby bytes, then `NetClient.HostOp*`;
  - a Lobby without the trailing fields reads as no op (`R.More`);
  - `EffectiveLevel` equals the op alert, clamped.

  `NetCoreTests` can do all three with the existing rig.
- No PlayMode test of city map → `PickOp(2)` → raid → extract → `Phase.RestStop` → `ContinueFromRestStop` or `QuitAtRestStop`.
- No test of the `Phase.CityMap` Esc → garage → Drop in → city map loop.
- No `NetPlayTests` case shows that the guest's `RaidOp` equals the host's.

**M8. `DevRaidSavePlayTests` puts `PersistCampaign` back to the old default.**
- Where: `Tests/PlayMode/DevRaidSavePlayTests.cs:17,23`.
- `[TearDown]` sets `PersistCampaign = false`. Every PlayMode test that runs after it in the same domain then plays memory-only, which makes test order matter. The comment "saving is off by default" is now false.
- Fix: save the old value and restore it, as the `HardlightLoopTests` edit does.

## Low

- **L1. Lobby message changed with no protocol bump.** `NetHost.cs:284`, `HlBuild.cs:9`: the rule there is "bump on any message change". The `BuildId` check already stops mixed builds, so the trailing-field compatibility never matters in practice. Bump to 8 now, or keep the note to fold it into DetMath commit 2. The BOARD hand-off already says so; make sure the DetMath slice owner sees it.
- **L2. The solo start armour is not in `InputLog`.** `HlGame.Ops.cs:63-68`: `Mechs[0].Armor` is written after `Raid` is built, so `run.Log.Replay()` of a solo op raid starts at full armour and its hash diverges. This is documented, and no runtime path replays solo logs today. It goes away with slice 3's `RaidSpec`. Keep it on the slice 3 checklist.
- **L3. The stand-in banner is short and doubled.** `HlGame.Ops.cs:198-202`: `standInT` drops in every `OnGUI` event (Layout, Repaint, input), so the "6 s" banner lasts about 2 to 3 s and depends on frame rate. Count down in `Update` instead. The text also shows twice, because `Toast` gets the same string.
- **L4. `GUI.matrix` is changed and never put back.** `HlGame.Ops.cs:206`: set it back after `EndArea`. The same applies to the `GUI.enabled` toggles if an exception is thrown mid-draw.
- **L5. Music and look have no case for the new phases.** `Feel/HlMusic.cs:36-44` and `Feel/HlLook.cs:115`: `CityMap` and `RestStop` fall through to the raid or end cue (raid music if `ended` is false, as after dev `op N` from the title). The look treats them as not-menu, so they keep the last raid's night blend. Add both phases to the menu or garage cases. These are one-line changes in juicer files; hand them over.
- **L6. A crash resolves as the guest's own death.** `Core/Campaign/Campaign.cs:186`: the comment says "a guest left in another pilot's op passes ownStep false", but the code calls `LoseRaid()`, which is true. That matches open item (c), but the Core comment claims behaviour that was not built. Fix the comment, or record `InRaidOp`/`InRaidStep` in the save (a version bump, so Core's owner) so it can be decided.
- **L7. The lobby level picker is dead in an op room.** `NetHost.EffectiveLevel` ignores it, and `LobbyScreen` still offers it. Note this for 6b.
- **L8. The city map has no co-op entry.** In co-op, a host with First Light taken and no op in progress plays the old climb raid, and can pick an op only from a solo garage. Spec 11 ("the room plays the host's op") implies a way to pick one. That is acceptable for a placeholder; record it for 6b.
- **L9. `LastOpNote` never reaches the player.** It only goes to the log. A guest is never told their raid banked at Sweep pay, or that they took a node. Toast it, or leave it for 6b's report line.

## Checked and fine

- **Op progress.** `OpFlow.SoloDrop`, `Current`, `OwnStep`, `Extracted`, `Lost` and `CompleteRaid` agree on step and kind. Rest stops checkpoint on arrival (`ReachRestStop` inside `CompleteRaid`). `PickOp` resumes without rewinding, and `StartOp` rewinds only on a fresh pick. One op at a time: `StartOp` refuses, and the map greys out the other ops.
- **Death.** A death goes through `LoseRaid(OwnStep)`, which returns to the checkpoint with checkpoint armour. A guest's death in another pilot's op touches nothing. A lost Convoy truck takes the same path (kr0's ruling).
- **Quit at a rest stop.** Quitting saves, and a later Drop in stands at the stop (tested with a temp `HlSaveStore`).
- **Phase enum.** The two new values are appended. No `(int)Phase` is serialised, and no array is indexed by Phase.
- **Climb fallback.** A raid with no op still goes through `Advance`/`Lose`.
- **Lobby fields.** The trailing fields read safely (`R.More` on a `MemoryStream`), and an old Lobby message leaves the op at zero.
- **Seed range.** `RaidSeed` stays in 1..`MaxSeed`.
- **Sim.** No file under `Sim/`, `Gen/` or `Core/` changed.
- **Stand-ins.** Every step plays in the Undercity, with a toast, as the plan allows.
