# Hardlight multiplayer: plan (architect, 2026-11-02)

Status: **Proposed for kr0** (rows in section 8). Nothing is built. No sim rule changes except the co-op rules in section 8.

**Ask (kr0):** "incorporate the multiplayer capability from the multiplayer prototype. make sure the multiplayer hosting and sharing system is streamline and robust."

## 1. What we have
- `unity/Assets/NetPoc/` (1,064 lines, own assemblies): `NetConnect` (anonymous sign-in, Sessions + Relay over WSS, LAN direct UDP 7777, status and error strings), `NetPocBoot` (IMGUI menu, flags), `NetMech`/`NetMatch` (owner-authoritative POC, throwaway). Proved on builds: Relay about 83 ms, LAN 17 ms. `tools/playtest/` builds the Windows and WebGL zips; `smoke.ps1` connects two copies.
- Hardlight is already built for it: `Raid(seed, players, ..., loadouts[], level, plan)`, `Step(PilotInput[])`, `PilotInput` quantized to 1/256 and 1/16 m, `InputLog` replays to the same `StateHash` (a same-build guarantee, TDD-D26), `Mech.InMap/Braced/Idx` per mech, `HlSaveStore(dir, player)` one file per player, stats per player.
- Missing: any network code in Hardlight, a lobby that builds a `Raid`, a build id.

## 2. Net model: host-authoritative input relay (lockstep on the host's clock)
The sim is deterministic and cheap to feed (about 20 bytes per pilot per tick) but has no serialisable state (grid, nav, chunks, enemies, RNG). Snapshots would need a full `Raid` serialiser: days of work and a second source of bugs. So:
1. **The host owns seed, level, plan, loadouts and the tick clock.** Clients send their own `PilotInput`, tagged with the tick it was sampled for.
2. **Input delay D.** An input applies at `tick + D`: 4 ticks (67 ms) on LAN, from measured RTT on Relay (RTT/2 in ticks, clamped 4 to 12, shown in the HUD). The host's own mech uses the same D, so nobody has an edge.
3. **The host broadcasts one frame per tick, `[tick, PilotInput x N]`** (reliable NGO named messages; no NetworkObjects, so the prefab-list and scene-management pitfalls do not apply). Every machine, host included, calls `Raid.Step` only on a frame, so all sims are the same sim.
4. **Late inputs:** if a client's input for tick T is not at the host when T closes, the host repeats that pilot's last input (held move, no new presses) and the frame is final. A client missing a frame stalls (holds its last pose) up to 250 ms, then shows "Reconnecting".
5. **Desync detection:** every 60 ticks each machine sends its `StateHash` for that tick; the host compares. On a mismatch the host writes `desync-<time>.json` (both hashes, tick, last 120 inputs), toasts both, and resyncs the client by the rejoin path. A second mismatch within 30 s ends the room.
6. **Late join and rejoin are one path.** The host sends `{build, seed, districtSeed, level, plan, loadouts, players, InputLog so far}`; the joiner builds a `Raid` and fast-forwards without rendering (a 300 ms slice per frame, "Syncing 63%"). A 5-minute raid is 18,000 ticks; step 1 measures the cost (budget under 4 s). **A new person cannot join a raid in progress**; only a dropped pilot may rejoin their own slot (same player token) within 60 s. While gone the mech stands idle and stays a target.
7. **No prediction or rollback** (it needs `Raid` save and restore). Instant parts stay local so a 100 ms delay reads as weight: fire stamp, sound and the ring press mark go off on the input frame (GF-11). Prediction is a follow-up if playtests say no.
8. **Up to 4 pilots:** costs nothing in the model (N inputs per frame; `Raid` takes N). Ship the lobby for 2 with `MaxPilots` = 4 behind a flag; art and balance for 3 and 4 wait. Tested at 2.

## 3. Hosting and sharing (one clear path)
- **HOST button** (title and pause menu): signs in, creates the session, opens the lobby with a **6-character room code** (alphabet without 0, O, 1, I), **Copy code** and **Copy invite**. The invite is one line: `Hardlight Raid | join code K7MP3Q | build 2026-11-02.ab12cd | <play link, when kr0 picks one>?join=K7MP3Q`.
- **JOIN** is one field. Paste anything: the code, the whole invite, lowercase, spaces, 0 for O. `NetCode.Clean` takes the first valid 6-character token. Enter joins. WebGL also reads `?join=CODE` from the URL; `-join CODE` stays for tests.
- **LAN fallback:** a LAN tab on the same screen (Host shows this PC's IPv4 addresses and port; Join takes an IP). It is offered by itself when sign-in fails or times out: "Can't reach the online service. Play on this network instead?"
- **Timeouts and retries** in `NetFlow`, a plain state machine with an injectable clock and transport so it is unit-tested: sign-in 10 s, create or join 15 s, approval 10 s. Transient failures (timeout, Relay 5xx) retry twice with 1 s and 2 s backoff, status "Retrying (2/3)". Never retried: bad code, room full, version mismatch, host closed.
- **Toasts**, plain words and the next step, one per cause: no such room; room full; "The host runs build X, you have Y: get the new zip"; no internet (offers LAN); LAN unreachable (firewall hint); host left; you were dropped (Rejoin button); desync. Raw exception text goes to the log only. 5 s, stackable, in the HUD ink look (`Hardlight/Ui`).
- **Version check, two layers:** a public session property `build` (JOIN fails before connecting) and the `ConnectionApproval` payload `{build, protocol, profileHash}`. `HlBuild.Id` is `date.commit`, written by the build script into `Resources/HlBuild.txt`; in the Editor it is `dev`, and two `dev` builds match. `Protocol` is bumped on any message change.
- **Host leaves:** a clean quit sends `Bye`; a vanished host is caught by a 5 s no-frame timeout. Clients see "The host left. This raid is over." and go to their garage. A client who leaves: the host sees "Pilot 2 left", the mech stands idle, the code stays valid for a 60 s rejoin. The session is locked and unlisted once the raid starts, and closes when the host leaves.

## 4. Lobby, garage and per-player rules
- **Lobby** (after HOST or JOIN, before the raid): two pilot cards (orange P1, cyan P2) with name, level, Highest, loadout summary, ping and a **Ready** toggle. The host also sets Level (capped, section 8) and Seed. Start enables when all are ready, then a 3 s countdown anyone can cancel. An empty slot shows the code with the Copy buttons.
- **Garage per player:** each machine keeps its own `player-0.json` and garage (parts, bank, wear). In the lobby a player can refit, then Ready sends their `Loadout` (a few bytes per slot). The host builds `Raid` with `loadouts[0..N)`. **Each machine applies its own result** (bank, wear, level, records, `InRaid`) on the `Extracted` or death event for its own mech, with `HlCampaign` unchanged.
- **Netsight, powers, brace:** per-mech state already. A pilot's Tab braces only their mech and opens only their overlay; the partner's brace shows as a cyan tag over the mech. Powers ride in `PilotInput.Power`. Bandwidth is one pool per `Raid` (the team's), to be confirmed in step 1. **Pods:** nearest-mech pickup, as the sim does. **Scrap:** each cube goes to the mech that touches it; each machine banks its own `Mech.Scrap`. **Extract and Overtime:** one prompt, 6 s; rule in section 8.
- **HUD for P2:** the local pilot sees their own bars as today; the partner gets a small card (cyan frame for the guest, orange for the host; the local pilot is "you") with armour, heat and ATB, plus an edge arrow with distance when off screen. Cyan is `PInk.Cyan`.

## 5. Files and ownership
Implementer, unless noted:
- `unity/Assets/Hardlight/Net/` asmdef `Hardlight.Net` (refs `Hardlight.Sim`, `Unity.Netcode.Runtime`, `Unity.Networking.Transport`, `Unity.Services.Core`, `.Authentication`, `.Multiplayer`; has engine references; `Hardlight.Sim` never references it). Files: `NetCode.cs` (clean, format, invite), `NetMsg.cs` (messages, `FrameBuffer`), `NetFlow.cs` (host and join state machine), `NetSession.cs` (Relay and LAN, ported from `NetConnect`), `NetHost.cs`, `NetClient.cs`, `NetLobby.cs`, `NetErrors.cs`, `HlBuild.cs`.
- `Hardlight/Runtime/`: `HlRunner` gets an `INetFeed` seam (steps only on frames when networked; the solo path is unchanged), `HlGame` a Lobby state, `HlHud` the partner card and ping; lobby and toast screens in `Hardlight/Ui/`. Juicer: P2 hooks in `Feel/` after step 5.
- Tests: `Hardlight/Tests/Net/` (asmdef `Hardlight.NetTests`) and `Hardlight/Tests/PlayMode/NetPlayTests.cs`.
- `tools/playtest/`: `build.ps1 -Game hardlight`, `smoke.ps1 -Game hardlight`, `TESTERS.md`, and a Hardlight build class in `Hardlight/Runtime/Editor/` that stamps the build id. `unity/Assets/NetPoc/` stays as reference until step 6; removing it needs kr0's yes.
- `Hardlight/Sim/` is not edited except for a separate "sim: accessor only" commit if a step needs one.

## 6. Builds and tests
- **Testers** get what NetPoc gave them: a Windows zip (about 76 MB) and a WebGL zip from `tools/playtest/build.ps1`, with a `READ ME FIRST.txt` (host, copy, send; join, paste). Where they are hosted is still kr0's open question (itch.io restricted page recommended; `-Push` stays off until he answers).
- **EditMode:** code clean-up (O/0, case, whole invite, junk); `NetFlow` on a fake clock and transport (timeouts, two retries then the right toast, no retry on bad code, full or version); frame buffer (order, gap stall, late repeat); two `Raid`s fed the same frames end with equal `StateHash`; one corrupted input trips the desync path; a rejoin from the `InputLog` equals the live hash; version mismatch rejected; loadouts reach the `Raid`; slot 1 is cyan.
- **PlayMode, two NetworkManagers in one process: not feasible.** NGO's `NetworkManager.Singleton` and the shared transport make two in one Editor process unreliable, and Multiplayer Play Mode stalls when unfocused. Instead `NetPlayTests` runs `NetHost` and `NetClient` over a **loopback transport double** in one process (all protocol logic, with injected delay, loss and drops) and a short real-`UnityTransport` 127.0.0.1 test is attempted only if it is stable on the CI-less box; otherwise the real transport is proved by the smoke test.
- **Smoke test** `smoke.ps1 -Game hardlight -Lan` (and online through Relay): a host and an `-autopilot` guest in two Windows copies for 120 s. Pass: both reach the raid, equal `StateHash` at ticks 600, 1800 and 3600, both mechs move, no exceptions, a killed and restarted guest rejoins, a killed host gives the guest the host-left toast. Captures to `art/net-hl/`. One WebGL guest to a Windows host by hand. No network checks in the Editor.
- `npm test` stays; its layering script also fails if `Hardlight.Sim` references `Hardlight.Net`.

## 7. Steps (each ends with EditMode green and `npm test` passing)
| # | Step | Size |
| --- | --- | --- |
| 1 | Audit and tests for 2 mechs: extract, Overtime, pods, scrap, Bandwidth, Netsight; measure `Raid.Step` cost for fast-forward | S |
| 2 | `Hardlight.Net` core on a loopback transport: messages, frame buffer, host clock, hashes, rejoin; delay, loss and drop tests | L |
| 3 | `NetSession` (Relay, LAN) from NetPoc, `NetFlow` retries and timeouts, error toasts text, build id and version check | M |
| 4 | Title HOST and JOIN, lobby, copy, paste and invite, garage to Ready, networked `HlRunner` feed; solo untouched | L |
| 5 | Partner card, ping and lag in the HUD, brace tag, juicer P2 hooks | M |
| 6 | Build script and smoke (LAN, Relay, WebGL guest); reviewer, exploit-hunter, verifier; NetPoc retired with kr0's yes | M |

## 8. Decisions for kr0 (Proposed rows, to add when he opens them)
- **TDD:** Hardlight netcode is the host-authoritative input relay above, input delay, no prediction, no snapshots (the TDD snapshot text stays for the voxel build).
- **GDD co-op rules:** (a) raid level = the host's pick capped at the lowest `Highest` among pilots; (b) a client whose host vanishes is not counted dead and banks nothing, and their `InRaid` clears with no wear; a pilot who quits on purpose keeps the death; (c) Extract takes any living pilot's press, Overtime needs every living pilot's.

## 9. Risks and out of scope
- About 100 ms input delay on Relay may blunt the Heavy timing ring. The ring is drawn from the press time and graded on the sim tick, so the grade is fair, but the hit lands late. Mitigation: the local press mark and a small D on LAN; if still bad, prediction becomes its own plan.
- Rejoin fast-forward time on long raids. One slow machine stalls only itself (the host keeps its clock).
- Float determinism holds for the same build and CPU class (TDD-D26). A WebGL guest on a Windows host is the real risk, caught by the hash check; if it fails, WebGL guests stay a listed gap.
- WebGL: Copy needs a click, paste goes through the field, no LAN host, WSS only.
- Out of scope: accounts, friends, room browse, matchmaking, voice, dedicated servers, spectators, cross-build play, a new person joining mid-raid, art and balance for pilots 3 and 4, a public upload.
- **Specialists:** exploit-hunter (audit) on co-op scrap, pod and Bandwidth sharing, level-cap carry (a high host dragging a low friend; two saves trading scrap) and leave-to-dodge-death; game-feel after step 6 on the 2-player raid; narrative-consistency none.
