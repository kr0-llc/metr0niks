# Two-player net test and playtest pipeline

2026-11-01 · Claude, for kr0 · Milestone M3 of the [Unity multiplayer plan](../decisions/2026-10-31-unity-multiplayer-prototype-plan.md), done early in a throwaway scene. No GDD rule changes; TDD-D22 to D24 stay Proposed.

## What exists

- **Scene:** `unity/Assets/Scenes/NetPoc.unity`, rebuilt from code by **Metr0niks > Net POC > Rebuild scene and prefab** (`unity/Assets/NetPoc/Editor/NetPocSetup.cs`). Code in `unity/Assets/NetPoc/` (own assemblies, nothing shared with `Metr0niks/`).
- **Play:** each player drives their own mech, the host orange and the guest cyan (GDD co-op colours). WASD or left stick moves, mouse or right stick aims, click or right trigger fires. The two players break five pink pylons together for a shared team score. Off-screen partners get an edge tag with the distance.
- **Who decides what:** each owner moves its own mech (owner-authority `NetworkTransform`, position and yaw only, interpolated). Shots go to the host as an RPC; the host raycasts, applies damage, keeps the score and pylon hp in network variables, and plays the tracer on both screens. No friendly fire. This is a connection test, not the TDD's netcode: the sim port, input-up and snapshots-down, prediction and the 100 ms buffer come with the C# sim (M1 to M3 proper).
- **Connecting:**
  - **Online:** Multiplayer Services 2.4.1 Sessions with Relay. The host clicks *Host a room* and gets a 6-character code; the guest types it. Relay runs over secure WebSockets, so a WebGL guest can join a Windows host. No port forwarding, no server of ours.
  - **LAN:** *Host on LAN* listens on UDP 7777 and shows the PC's addresses; *Join IP* connects. Needs no account or internet, and is the fallback if Relay is down.
- **Cloud link:** `unity/` is now linked to kr0's existing Unity Cloud project **Kr0** (`aa6f027b-…`), the only project in the org. Players sign in anonymously; no accounts. If kr0 wants a separate Metr0niks cloud project, create it in the Unity dashboard and change `cloudProjectId` in `ProjectSettings.asset`.

## How testers play it without the Editor

| Way | What the tester does | Cost | State |
| --- | --- | --- | --- |
| **Windows zip** (recommended first) | Download, unzip, run `Metr0niks-NetPoc.exe`, host or join with a code | Free | Built by `tools/playtest/build.ps1` (about 70 MB zipped) |
| **WebGL in a browser** | Open a link, join with a code. Can join a Windows host. Cannot host LAN | Free | Built by the same script; needs a host page |
| **Two copies on one PC** | `tools/playtest/smoke.ps1` runs a host and a guest on autopilot and fails unless both see two mechs, the guest receives the shared match, pylons break on both screens, nothing logs an exception, and (online) the guest joined through Relay | Free | Passed on LAN (about 17 ms) and through Relay (about 83 ms) on 2026-11-01; captures in `art/net-poc/` |

Where the zip or WebGL folder goes is the open choice, and it is kr0's because it is outward-facing:

1. **itch.io, restricted page (recommended).** One project, two uploads: the Windows zip as a download and the WebGL zip as "playable in browser". A restricted page with a password or download keys keeps it private to invited testers. `butler push` can upload from the script in one line once kr0 makes the page and an API key. Free; testers need no account.
2. **The studio site (kr0-llc/kr0-game-studio).** Every old prototype already lives there, so the WebGL build fits as a new lab page. Public unless the site gates it.
3. **GitHub Release on kr0-llc/metr0niks.** Attach the zip to a release; only people with repo access can download it.
4. **A shared Drive folder.** Quickest for two or three friends; no browser play.
5. **Later: Steam Playtest** once there is a Steam app; **Unity Build Automation** if builds should run in the cloud on every push (paid minutes).

## Pipeline

```
powershell -File tools/playtest/build.ps1            # Windows zip + WebGL zip in unity/Builds/ (git-ignored)
powershell -File tools/playtest/build.ps1 -SmokeTest # then run two copies here and check they connect
powershell -File tools/playtest/smoke.ps1 -Lan       # the check without the cloud
```

- `build.ps1 -Push user/game` uploads the Windows and WebGL folders to itch.io with butler (channels `windows` and `html5`) after the smoke test. Butler is installed at `%USERPROFILE%butlerbutler.exe` (v15.32.0, from broth.itch.zone). It reads the key from `BUTLER_API_KEY` or a one-time `butler login`; the script never sees it.
- Builds run Unity in batch mode (`NetPoc.EditorTools.NetPocBuild.Windows` / `.WebGL`), so the Editor must be closed on that checkout, or run it from a second worktree. Player settings for the build (product name, windowed 1280x720, run in background, Gzip WebGL with the decompression fallback for any static host) are set for the build and put back.
- Each zip is stamped with the date and commit, and carries a `READ ME FIRST.txt` for testers (`tools/playtest/TESTERS.md`): how to host and join, controls, what to report, where the log is.
- The builds take command-line flags for automation: `-host`, `-join CODE`, `-hostlan`, `-ip ADDR`, `-autopilot`, `-shot PATH`, `-shotafter S`, `-quitafter S`, `-profile NAME`, `-record DIR`. `smoke.ps1 -Record` saves frames from both copies and `NetPoc.EditorTools.NetPocVideo.Stack` turns them into one portrait MP4 (host on top, guest below) with the Editor's own encoder, so no ffmpeg is needed. A WebGL page takes the same as a query string (`?join=ABC123&autopilot`).

## Findings

- The Editor throttles Play mode when its window is not focused, so Relay sessions stall in an Editor driven from the CLI (game time ran about 7 s in 60 s). Standalone builds with run-in-background do not, so network checks run on builds, not in the Editor. Multiplayer Play Mode would have the same focus problem; not set up.
- Two copies on one PC need different Authentication profiles, or the second one signs in as the same anonymous player and the join is refused. The builds pick a random profile unless `-profile` is given.
- In-scene network objects need NGO scene management; the POC turns it off (one scene, nothing to sync) and the host spawns the match object instead.
- A network prefab added to `NetworkConfig.Prefabs` from code is not saved with the scene. The guest then skips that object without any error, which is how the shared score first went missing. The POC keeps its prefabs in `Assets/NetPoc/Prefabs/NetPocPrefabs.asset`, and a test checks the scene uses it.
- With Relay, each side picks its own protocol: the joiner must ask for WebSockets too (`JoinSessionOptions.WithNetworkOptions`), or Unity Transport refuses with "Mismatched Relay configuration".
- The gun sits off the turret's centre line, so shots converge on the aim point; mouse aim snaps to a pylon under the cursor, else to gun height. Mechs are on Ignore Raycast, so shots pass through partners.
- Two copies on one PC through Relay measured about 83 ms round trip (both legs go out to the Relay region and back); LAN about 17 ms. Netcode's 30 Hz tick adds to both.
