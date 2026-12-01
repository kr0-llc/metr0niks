# Hardlight 2026-12-01: released

**Pushed 2026-12-01 on kr0's go:** build `2026-12-01.487332a95` (main 487332a95, Shoulder default camera and kr0's 2026-12-01 feedback fixes) to `kr0nies/metr0niks` `windows-hardlight` and `linux-hardlight`, version `20261201-0130-487332a95`. Checks: Linux preflight (100 s) frames avg 6.4 ms, p99 13.8 ms, 0 errors, 0 exceptions, 0 broken shaders, hash pin re-recorded (b5dbc7fdb); NO-GO on load time only (drop-in 22.4 s of 20, raid build 7.4 s of 5), accepted for this release. QA: LAN co-op equal StateHash to tick 4200, 120 s solo autopilot to tick 5400, 0 exceptions. The dry run below was at 78a994f91.

Draft for the next itch push. Windows and Linux only (web is low priority, kr0 2026-12-01). Since the live itch build `20261129-2128-e183c8b37` (both channels, checked with `butler status kr0nies/metr0niks` on 2026-12-01). The final build id and sizes go in when the QA and red-test threads report green and kr0 says "cut release".

## Player-facing notes (paste into the itch devlog)

**The city map.** The op hub is now a city map in the Netsight look. Dao briefs whatever you select. In co-op the map is shared: you see your partner's cursor and name, and DEPLOY is a vote that starts one countdown for the whole room.

**Undercity, op 1, rebuilt.** The op now runs First Light (a Liberation), an unknown stop, then the Uplink raid.
- First Light teaches the game: a short tutorial before the waves, and waves 1 and 2 each teach one thing. You can skip it.
- Liberation: hold the zone and bring down three State cameras to liberate it.
- The Uplink raid has no waves: a steady stream of State units, responses to every relay you splice, then the hack and the boss.
- The boss fight reads better: a callout when it wipes your drones, tethers, and a ripple.
- Lose any mission and you lose the op run, op 1 included.
- Credits roll after the Undercity.

**Alert Level.** Crackdown is now Alert Level: a scrolling strip at the top right with a timer for the whole op.

**Stops.**
- Unknown (?) stops with four powers.
- Night Bazaar sells at 75% of the garage price, and has a Relink spike for a solo reboot.
- The Chapel offers three of five vows, including Swarm (twice the drones, at half health).
- Stolen plans are back at the Defector.
- The stop panel has Repair and Save & Quit.

**Garage and Krew.** A simpler garage and Dao's greeting.

**Feel and fixes.**
- Relays, vaults and terminals are easier to use: wider reach, 2.5 s splices and breaches, and progress you keep if you step away.
- Enemies no longer show through buildings when the camera cuts away (Trace still finds them).
- Shootable hazards in the Undercity, and a new look for its holograms and ads.
- Top-down camera: a free mouse cursor to aim and shoot.
- Contracts are gone. Convoy: Impound is now the kill switch.
- Co-op: smoother start handoff, and a slow first launch no longer fails a join or rejoin.
- Many HUD fixes: one objective strip, a low-armour warning, a marker for off-screen snipers, a cleaner OP LOST list.

Co-op note: this is a new network protocol (122). Both players need this build.

## Build and upload (dry run 2026-12-01, main 78a994f91)

Build id `2026-12-01.78a994f91`. Each target builds in its own pinned worktree, one Editor at a time (no platform switch, one slot).

| | Path on kr0-linux | Size | Time |
| --- | --- | --- | --- |
| Windows folder (butler pushes this) | `~/Developer/Metr0niks-build-win/unity/Builds/Hardlight-Win64` | 632 MB | 4 min |
| Windows zip (testers) | `~/Developer/Metr0niks-build-win/unity/Builds/Metr0niks-Hardlight-win64.zip` | 377 MB | |
| Linux folder | `~/Developer/Metr0niks-build-linux/unity/Builds/Hardlight-Linux64` | 633 MB | about 4 min |

Both compiled clean. The Linux build was killed once by the Editor sentinel for machine load (load average about 50 from other threads' simtest runs) and passed on the retry.

**Preflight: not valid yet.** The one run (65 s, seed 4242) was NO-GO at load average about 38: drop-in 31.8 s, frame average 26.8 ms, raid build 8.8 s, and the raid stopped at tick 2008, so no tick-3600 hash. Size 632 of 750 MB, boot 14.9 s, 0 errors, 0 exceptions, 0 broken shaders all passed. Rerun it on a quiet machine before the push. The Linux hash pin is from 2026-11-29 (`1670611405279893324`); protocol moved from about 109 to 122 since, so expect to re-record it (`--record-hash`) after reading the report.

### Final cut (on kr0's "cut release")

1. Sync both build worktrees to the release commit (untracked Unity `.meta` files that main now tracks block the checkout; move them aside):
   `git -C ~/Developer/Metr0niks-build-win checkout --detach <sha> && git -C ~/Developer/Metr0niks-build-win clean -fdq -e unity/Library -e unity/Builds`, same for `-build-linux`.
2. In each worktree: `npm run editor:slot -- --project $PWD/unity && DISPLAY=:1 bash tools/playtest/build.sh --only win` (in `-build-win`) and `--only linux` (in `-build-linux`), then `git checkout -- unity/ProjectSettings/ unity/Assets/Settings/`. With free slots and a quiet machine, `build.sh --parallel` builds both at once.
3. Drop the Linux `*_BackUpThisFolder_ButDontShipItWithYourGame` folder (the serial Linux path does not remove it; 252 KB).
4. Preflight on a quiet machine: `cd ~/Developer/Metr0niks-build-linux && HL_EXPECT_BUILD=<build id> DISPLAY=:1 bash tools/playtest/preflight.sh --exe unity/Builds/Hardlight-Linux64/Metr0niks-Hardlight.x86_64 --seconds 65`.
5. Upload (only on kr0's go):
   - `butler push ~/Developer/Metr0niks-build-win/unity/Builds/Hardlight-Win64 kr0nies/metr0niks:windows-hardlight --userversion <yyyymmdd-hhmm>-<sha>`
   - `butler push ~/Developer/Metr0niks-build-linux/unity/Builds/Hardlight-Linux64 kr0nies/metr0niks:linux-hardlight --userversion <yyyymmdd-hhmm>-<sha>`
   - check with `butler status kr0nies/metr0niks`.

Do not use `build.sh --only all --push` from one worktree: in the serial path it builds Linux in the Windows worktree (a full platform switch).

### Risks found
- `metr0niks-autodeploy.timer` is enabled but elapsed (last ran 2026-11-25). Its `autodeploy.sh` runs `build.sh --parallel --with-web --push kr0nies/metr0niks`, which would push to itch and Firebase on its own if the timer is restarted (a reboot or `systemctl --user restart`). That goes against "push only when kr0 says so".
- Fixed the same day: `tools/playtest/TESTERS-HARDLIGHT.md` rewritten as a 5-minute quickstart for Windows, Linux and Mac, now in every player folder (Linux had none).
- `unity/Assets/Hardlight/Lab/FoundryLabFeedback.cs` was on main without its `.meta`; added with this draft.

## itch page text (paste into the game page; butler can't set it)

**Metr0niks** is a co-op mech game. Pilot an 8 m mech through a locked-down city: splice relays, crack State vaults, hack the Uplink and get out. Solo, or two players online or on LAN.

**Play in 5 minutes**
1. Download for your system, or get the **itch app** (it updates by itself).
   - **Windows:** unzip, run `Metr0niks-Hardlight.exe`. On "Windows protected your PC": More info, Run anyway.
   - **Linux:** unzip, `chmod +x Metr0niks-Hardlight.x86_64`, run it.
   - **Mac** (Apple Silicon and Intel, unsigned): right-click `Metr0niks.app`, Open, Open. On macOS 15+: try once, then System Settings > Privacy & Security > Open Anyway. Still blocked: `xattr -dr com.apple.quarantine /path/to/Metr0niks.app`.
2. **NEW CAMPAIGN**, open **KREW'S GARAGE**, pick a frame, **EQUIP**, click each Netsight power, **TO METR0NIKS**, then **DEPLOY** to the Undercity. The first mission teaches the controls.
3. Dropping into a mission freezes for about 20 s while the district builds. It hasn't crashed.

**Controls:** WASD move, mouse aim, left mouse gun, right mouse heavy (release on the ring for a Perfect), Shift dash, Space jump-jet, hold E to splice or hack, Tab map, R Trace, T camera, Esc pause. Rebind in Settings.

**Co-op:** CO-OP, then HOST A MISSION and send the room code. Your friend types it and presses JOIN. Both need the same version.

**Found a bug?** Settings > Diagnostics > Report a bug saves a zip; send it to kr0. Every download has a READ ME FIRST.txt with all of this.
