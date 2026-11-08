# Review: Hardlight dev console in co-op (round 1)

Reviewer, 2026-11-08. Commits bf768f9..d648a7f (`git diff bf768f9~1..d648a7f`) checked against BOARD.md "Dev console in multiplayer: plan (2026-11-08)" and its implementer note, `design/prototypes/hardlight.md` Dev tools and `hardlight-tdd.md` section 7. No GDD rule is touched and nothing is ported from `tests/reference-sim/sim.js`, so there is no `T` comparison to make.

**Verdict: pass with fixes.** The design holds up. The dev bytes ride slot 0's input inside the closed frame, so the host, the guest, the `InputLog`, the rejoin Backlog and a desync resync all see the same bytes on the same tick. The Sim change does nothing unless bit 7 is set, and solo never sets it. A guest cannot inject anything: `NoDev` zeroes guest slots, and the sim reads only `inputs[0]` anyway. Two items need a fix before the verifier (R1-1, R1-2). The rest are small.

## Items, newest problem first

**R1-1 (medium, lost command, no desync): a dev stamp can be overwritten when the input delay shrinks.**
Where: `Net/NetHost.cs` `CloseFrame` writes `pending[0][n + DelayTicks] = LocalSampler()`, and `Dev/NetDevQueue.Stamp`.
The problem: every 2 s `Pump` can lower `DelayTicks` by 2 or more. On the next k closes, `n + DelayTicks` points at ticks that already hold a host sample, and the new sample replaces them. `Stamp` dequeued its op (and cleared `dirty`) when it built the overwritten input, so the op or flag change disappears without a trace. The console has already printed "god on (co-op: every pilot, on the next frame)", the queue's `Flags` says God, and neither raid has it until some later op re-sends the flag byte. Both machines still agree, so this is not a desync. (A Netsight `Power` press can be lost the same way. That bug predates this slice and is out of scope here.)
Fix (implementer): when `CloseFrame` overwrites an entry in `pending[0]` that carries `DevOps.Set`, keep the old entry's dev bytes if the new sample has none. If both carry an op, keep the old one and re-queue the new one. Another option is for `NetDevQueue` to keep an op until it sees it in `LastClosed`/`Frames`. Add a `NetCoreTests` case: stamp god, lower `DelayTicks` by 3 before that tick closes, and assert god lands on both raids.

**R1-2 (medium, scope and save): host dev ops pay out to the guest's real save; the plan's "no exploit-hunter" rests on a false claim.**
Where: BOARD plan, Specialists line ("the save is already sandboxed by `EnsureSandbox`"); `Sim/RaidDev.cs` `ApplyDevInput`.
The problem: `EnsureSandbox` only runs on the machine whose console opened or ran a command. A guest in the Editor who never opens their own console plays on their real save. If the host runs `killall`, `wave 6`, `god` or `freeze`, the guest gets real raid results: banked scrap, contracts summed over both pilots, and the climb. `ApplyDevInput` is in `Hardlight.Sim`, which ships in every build, so a non-development guest whose `HlBuild.Id|Protocol` matches a development host would apply the ops as well. Please verify whether a dev build and a release build of the same commit can share an Id.
Fix (implementer, then kr0): in the Sim, set a deterministic `DevTouched` (or similar) bool in `ApplyDevInput`. The guest's report or bank step should then either sandbox the save or refuse to bank (say which one in `hardlight.md`). Another option is to carry a "dev host" bit in the Setup flag byte or in `HlBuild.Id`, so a release build refuses the room. Then either correct the Specialists line or schedule a short exploit-hunter brief.

**R1-3 (low, test gap): no test that a co-op `InputLog` with dev ops replays to the same hash.**
Where: `Tests/Net/NetCoreTests.cs`. The TDD Messages row and the `RaidDev.cs` header both say a co-op raid with dev ops "replays from its log like any other". The rejoin test only exercises the Backlog path.
Fix: in `CoopDev_HostSpawnAndWaveGiveEqualEnemiesAndHashes` (or a new test), build an `InputLog` from the host's frames, call `Replay()`, and assert `StateHash` equals the host's hash.

**R1-4 (low, doc made false): two doc claims no longer match the code.**
- `hardlight-tdd.md` section 7, "Late input" row, still reads "the last input repeated, with the power press cleared". Add "and the dev op".
- The class comment in `Sim/RaidDev.cs` above the hooks says "Called between ticks only". `ApplyDevInput` now runs inside `Step`, after `Tick++` and before `devPre`, and it calls `DevJumpWave`, `DevKillAll`, `ClearEnemies` and `SpawnAt` mid-tick. Update the comment. The behaviour itself is fine: it runs at the top of the tick, before any list is iterated.

**R1-5 (low, view, fun): the guest is never told when the host's flags change.**
Where: no view reads `Raid.Dev` changes in co-op. When the host types `freeze on` or `god on`, the guest sees frozen enemies or takes no damage with no explanation. The plan's Player moment ("both of us watch the same five walkers drop") only works if the guest knows the host did it.
Fix: add a view-only toast on every machine when `Raid.Dev` flags change, or when a dev op lands ("Host: god on", "Host: 5 walkers"), reading the raid after the step. This is a juicer-sized change and does not touch `Sim/`.

**R1-6 (low, edge case): the console state can leak between the lobby, the pause menu and the raid.**
Where: `Dev/DevHost.cs` `Toggle`.
- If the console is opened in the co-op lobby (`NetLive` false), it sets `Held = true`. If the raid then starts with the console still open, the mech is not muted. Net stepping ignores `Held` and `Poll` stops, so `Input.Read` keeps returning the last polled state.
- If the console mutes the mech and the Esc pause then opens and closes, the pause clears `InputMuted` while the console is still open, so WASD typed into the console drives the mech.
Fix: in `DevHost.Update`, re-assert `InputMuted` every frame while `open && run.NetLive`, and clear `Held` when `NetLive` turns on.

**R1-7 (info, policy): the policy table makes sense.**
- Any: view or local commands only.
- Lobby: the player's own sandboxed save, refused mid-raid. `Refit` and `Hand` skip the raid when `Ctx.Net`.
- HostRaid: only the bytes that ride the frame.
- HostLobby: `tune`, which reaches the guest through `Link.TuneSource` into the Setup flag byte.
- Off: everything that would need a per-mech op or the host's clock.

Notes for kr0:
- `killall` credits every kill to `Mechs[0]` (`LastBy = 0`), so the host's mech gets all the scrap and Bandwidth.
- `restart` is off, so a host cannot redo a co-op drop from the console.
- `Cmd.Mutates` sits beside `Cmd.Net` (a documented deviation). That is acceptable, but `RefreshUi` now also runs for queued HostRaid commands, before the frame lands.

**R1-8 (info, pre-existing): the desync JSON leaves out the dev bytes.**
`HlGame.Coop.cs` `WriteDesyncReport` also leaves out `Px/Py/Pz`. This is already listed under "not done". It is fine to leave for now, but it belongs on Open questions if the slice closes without it.

## Checked and fine

- **Same tick everywhere.** The host steps from its own `Frames`, exactly as the guest does. `ApplyDevInput` runs before `devPre` and `updatePlayer` on the tick the frame carries. `Stamp` is called once per `CloseFrame`. "god on; spawn walker 5" lands as one input: flags plus op. Two ops land on consecutive ticks.
- **Late-rule repeats.** `Repeat(last[0])` keeps `Set` plus the current flags and drops the op. Re-applying the flags does nothing new (it also resets `NoClip` and `FlyY`, which co-op never sets). Guest slots are already zeroed in `last[s]`.
- **Rejoin and resync.** The Backlog writes `log[]` through `W.Input`, which now carries 4 more bytes (30 to 34, as the TDD says). The rebuilt raid starts with `Dev` at default, the same as the host, because `ApplySession` returns early under `Ctx.Net`. This is covered by `CoopDev_ARejoiningGuestFastForwardsThroughADevOp`.
- **Guest injection.** `NoDev` runs in `PendingFor` for `slot > 0` before `last[]` and the log. The sim reads only `inputs[0]`. `DevStamp` is gated on `Feed.IsHost && LocalIdx == 0`. The console refuses guests and covers this in `DevConsoleTests`. The loopback test checks `LastClosed[1]`.
- **Inert without bit 7.**
  - The new `Step` line is a single byte test on `inputs[0]`.
  - Solo inputs come from `Input.Read`, `ScriptedInput` or the autopilot, which never stamp.
  - `Dev` is hashed only while `Any`.
  - `PilotInput.GetHashCode` feeds no state hash.
  - Goldens are unedited (3/3 per the implementer).
- **Determinism of `ApplyDevInput`.** There are no clock, Unity or dictionary reads. `Enum.IsDefined` is deterministic. The spawn row reproduces the solo `Spawn` math (`Forward(m.Aim)`, 3.5 m spacing, 25/40 m). `PackSpawn` fits `EnemyKind` (6 values in 4 bits) and n up to 40 (in 6 bits). Float behaviour between a WebGL guest and a desktop host is the same as for any sim tick and predates this slice.
- **Protocol.** Bumped to 4. The pin test was renamed `ProtocolIsFour`. That file sits outside the claimed set, which the note records.
- **Docs.** `hardlight.md` Dev tools and the TDD Protocol and Messages rows were updated, and no build-specific wording reached `gdd.md`.
