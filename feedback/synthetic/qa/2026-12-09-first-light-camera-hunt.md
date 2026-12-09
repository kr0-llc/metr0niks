# First Light camera hunt, 2026-12-09: NOT PLAYED, build is bricked

Build: dev Linux player of main 13bab1cef (`/home/kr0/Developer/Metr0niks-qa-linux/unity/Builds/Hardlight-Dev-Linux64`, built 2026-12-09 09:37Z), Xephyr :81, `-hlport 7781`, fresh `-hlsavedir`.
Question: are the State cameras hard to find, or did the agent not explore? Answer: not answerable this run. The hunt was never reached.

## What happened
- Title shows only the DROP IN card; the red dev console is open on its own with a NullReferenceException on every frame (2486 TypeInitializationException lines in `player.log` within ~20 s). Proof: `2026-12-09-first-light-camera-hunt/01-title-null-ref.jpg`.
- Clicking DROP IN does nothing visible; no title menu, no NEW CAMPAIGN, no raid. Dev console is buried under the error spam.
- Root cause (read from code, not run in Editor): `LookProfile` static initializer throws. `LookProfile.Snapshot.cs:28` `SnapshotSwitches = BuildSnapshotSwitches()` loops over `Names`, which is declared in `LookProfile.cs:24`. Static field initialisers across partial-class files run in compile order, which is not guaranteed: in the player `Names` is still null, so `BuildSnapshotSwitches` NREs and the whole type (`TypeInitializationException`) is dead. Hit from `DistrictView.OnEnable`, `HlLook.Init`, `HlRunner.Restart`, `VaultFx.TickHud`. Likely introduced by 13bab1cef (Sandbox slice 4, Look tab); the Editor probably orders the files the other way, so tests stay green.

## Fix (not applied)
Make `SnapshotSwitches` lazy (`static string[] _sw; public static string[] SnapshotSwitches => _sw ??= BuildSnapshotSwitches();`) or move `Names` and `SnapshotSwitches` into one file. Add a player-build smoke test (launch, wait 5 s, grep log for TypeInitializationException).

## Camera findings
None. No per-camera times. The claim that QA agents did not explore is neither confirmed nor refuted. Re-run the hunt on a build that starts.

## Go/no-go
Any build from 13bab1cef is a NO-GO: the player cannot start a raid.
