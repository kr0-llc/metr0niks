# The test pyramid

Unity test passes took 3 to 5 hours on kr0-linux because every test, even pure rules, needed a batchmode Editor competing with the agent
Editors for CPU. The tests now run in tiers (kr0, 2026-11-23). Run the lowest tier that covers your change; go up only when it passes.

| Tier | What is in it | Command | Needs | When |
| --- | --- | --- | --- | --- |
| 0. Node | Tools, docs, layering, lore, schemas | `npm test` | node | every push (pre-push hook) |
| 1. Sim | Every EditMode test file that builds without the engine: Core, Gen and Sim rules, maps and lint, relays, hazards, economy, campaign, replays and goldens that need no engine | `npm run simtest` | .NET 8 SDK, no Editor | every change to `Core/`, `Gen/`, `Sim/` or a sim test; the pre-push hook and the main-tip gate run `--changed` (the classes the commits pick) |
| 2. Unity fast | The rest of EditMode: views, HUD, kit and look, Editor tools, Net | `npm run utest -- --changed` (while building), `--final` (a pass) | an Editor slot | view, Runtime, Net or asset changes; after each push to main the main-tip gate runs `--changed` on the tip (`tools/maintip/README.md`) |
| 3. Nightly | `[Category("Nightly")]` classes: autopilot playthroughs, seed sweeps, long raids, PlayMode | `npm run simtest -- --nightly`, `npm run utest -- --final --nightly` and `--playmode` | both | once a day, before a release, or by `--class` when you touch them |

`[Explicit]` tests (measures, probes, 50-minute sweeps) stay out of every tier and run only by name.

## Sim tier: `npm run simtest`

    npm run simtest                         # build + every non-Nightly sim test (minutes, no Editor)
    npm run simtest -- --class RelaySitesTests,HardlightConvoyTests   # exactly these classes, Nightly or not
    npm run simtest -- --nightly            # only the Nightly sim classes
    npm run simtest -- --all                # both
    npm run simtest -- --list               # the classes in the tier
    npm run simtest -- --build-only         # compile check of Core, Gen, Sim and the sim tests
    npm run simtest -- --jobs 3             # parallel test processes (default: cores - 1, at most 6; env SIMTEST_JOBS)
                                            # every checkout on the machine shares SIMTEST_SLOTS test processes (default
                                            # cores / 3, 5 on kr0-linux); a shard waits for a free slot (2026-12-07)
    npm run simtest -- -- --blame-hang-timeout 10m   # anything after -- goes to dotnet test

How it works: `tests/sim/` holds plain SDK projects that compile Unity's own sources in place (nothing is copied):
`Metr0niks.Core`, `Hardlight.Gen` and `Hardlight.Sim` (the three `noEngineReferences` asmdefs) and `Hardlight.Tests` (named so Sim's
`InternalsVisibleTo` covers it). `tools/simtest` picks the test files: every file under `Core/Tests`, `Hardlight/Gen/Tests`,
`Hardlight/Tests` and `Hardlight/Runtime/Feel/Tests` (not `PlayMode/`, `Lab/`, `Net/`) with no hard engine marker (`UnityEditor`,
`GameObject`, `Mathf`, `Vector3`, `Resources.Load`, `[UnityTest]` and the like). Engine-free files of `Runtime/`, `Net/` and `Web/` are
compiled in too, so a rules test that reads one constant from a view helper still runs. `UnityShim.cs` stands in for `Debug.Log` and
`Application.dataPath`, nothing more. The working folder is `unity/`, so tests read `Assets/...` as in the Editor.

The compiler decides the rest: a file that does not build outside Unity is appended to `tests/sim/exclude.txt` with the date and the build
runs again, so the tier never fails on a test that needs the engine. Commit `exclude.txt` with your change. An error in `Core`, `Gen` or
`Sim` is a real compile error and fails the run.

utest reads the same list: `--final` and `--changed` leave sim-tier classes to `npm run simtest` (`--with-sim` runs them in Unity as
well; `--class` always runs what it names). A Sim, Net or Core change still picks the guards (golden hash, co-op replay) by `--changed`;
when they are sim-tier, `npm run simtest` runs them.

Moving a test down the pyramid: keep rules tests free of view types. When one assert needs a view helper, put that assert in the view
test class (`HardlightExtractViewTests.AtFull_WithTheBossAlive_TheCardSaysCharged` is the pattern) and drop the file from `exclude.txt`.

Speed (2026-11-23, 4-core cloud box): build 7 to 10 s; the whole non-Nightly tier, 2100 tests in 115 classes, about 10 min in 3 processes. The same
classes ran about 2.5 hours of class time in the Editor (ExtractTests 1004 s there, 192 s here). Results: `tests/sim/.build/results/shard*/r.trx`.

Never claim a Unity result from the sim tier: views, Runtime, PlayMode and hands-on play still need the Editor.

## Install .NET 8

- kr0-linux (no sudo needed): `curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 8.0 --install-dir ~/.dotnet`,
  then `export PATH="$HOME/.dotnet:$PATH"` in `~/.bashrc` (or `sudo apt-get install -y dotnet-sdk-8.0`).
- Cloud threads: `apt-get update && apt-get install -y dotnet-sdk-8.0`.

## Nightly tier

Tag a whole class with `[Category("Nightly")]` (class level only, so utest can leave it out whole). It belongs there when it runs long
raids or many seeds: autopilot playthroughs, seed sweeps, long replays. A rule's single fast check never goes Nightly; split the class
instead. utest: `--final --nightly` adds them, `--nightly` alone runs only them.
