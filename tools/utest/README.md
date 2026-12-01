# utest: faster Unity tests for agents

`npm run utest` picks the test classes your change needs, skips the ones that
already passed on the same code, and runs the rest in a few batchmode Editors started by the Unity CLI
(`unity test <project> --mode … --filter … --output …`, command override `UNITY_CLI`),
each Editor taking many classes in one `--filter`. One Editor start costs
about 22 s, so fewer starts is most of the win.

## Three common commands

    npm run utest                       # same as --changed: what a thread runs while building
    npm run utest -- --changed          # classes touched by your diff (since merge-base with origin/main)
    npm run utest -- --class A,B        # short or full class names
    npm run utest -- --final            # every EditMode class (add --playmode for PlayMode); a slice set's last check only:
                                        # the whole suite runs once per main tip (the Stabilize run and the main-tip gate)

Add `--plan` to any of them to see the picks, the shards and the predicted wall
time without running anything. Other flags: `--since <ref>`, `--jobs N`
(default 2, env `UTEST_JOBS`; never more than `UTEST_MAX_RUNNERS`, 3), `--no-cache`, `--no-here`, `--stats`.

`--changed` picks a class when its file changed, when it mentions (whole word)
a type declared in a changed non-test file, or, for changes under `Sim/`,
`Net/` or `Assets/Core/`, the guards HardlightGoldenHashTests,
HardlightCoopReplayTests and the three NetCore classes (NetCoreTests, NetCoreRaidTests, NetCoreRaidPauseTests). Each pick prints its reason.
Changes to assets, shaders or scenes are not mapped: it warns, use `--class`.

**Wide types pick by member** (kr0 2026-12-01, "can these tests be faster?"). A changed type that 25 or more test classes name
(`HlTune`, `Raid`, `HlGame`, `EnemyKind`) picks only the classes that name a member the diff touched: the declarations on the
changed lines, and for a line inside a body the method, property or field that encloses it (a one-line type gives its name, an
enum line its members). Reason lines read `uses HazTripHits (changed in …; HlTune is named by 112 classes)`. If any change in a
file cannot be placed (an attribute on a type, a line between members) or the file is untracked, that file picks by type as
before. `StateHash` is never a member pick: a change there moves pinned hashes, which the guards hold. The desk fixes of
2026-12-01 replayed: 85 classes instead of about 140, every class that really failed still picked. The cost is a test that
reaches a changed member only through other code (a whole raid in a view test): `--final` once at a slice set's last check
catches it, as before.

`--class` on a sim-tier class (the goldens, the co-op replay) prints a note: those pins are .NET 8 values and fail under the
Editor's Mono by design, so `npm run simtest -- --class …` is the reference and a Mono hash is never recorded.

## Tiers

utest is tier 2 of the test pyramid (`tests/sim/README.md`). `--final` and `--changed` leave out sim-tier classes (they run under
`npm run simtest`, no Editor) and `[Category("Nightly")]` classes. `--with-sim` puts the sim tier back, `--nightly` adds the Nightly
classes (alone, it runs only them). `--class` runs exactly what it names.

## Explicit tests

A class filter makes Unity run that class's `[Explicit]` tests too (NUnit counts the parent match), which ran 50-minute sweeps in `--final` and the sentinel closed the shards as hung (2026-11-23). So: a class whose every test is Explicit (the `*Measure` and `*Probe` classes) is left out of `--final` and `--changed` and runs only by `--class`; a class with both kinds is passed to Unity as one anchored regex per non-Explicit test method, so its Explicit tests never run through utest. Run those by hand in the Editor.

## Runner folders

A shard runs in one free project folder: this checkout's `unity/` (needs a
`Library`) or a pool folder `~/Developer/Metr0niks-run-<n>/unity` (env
`UTEST_POOL`, with `<n>`). A folder is busy if any process has it as
`-projectPath` or our `.utest.lock` is held. Pool folders get your
`Assets`, `Packages` and `ProjectSettings` by `rsync -a --delete` first.
When every folder is busy it waits for one (up to `UTEST_WAIT_MIN`, 60 min).

**One run, its own folders** (2026-12-01, after another run's tree landed in run-4 and a full suite failed to compile
`FeedbackLogs`): a run keeps every folder it locks until it ends, and its next shard reuses one of them first, so no other
run syncs a tree into it between two of our shards. Each folder remembers the checkout that last ran there (`.utest.owner`);
a run tries its own folders first, then unowned ones or ones whose checkout is gone, then the rest, so a thread usually
lands on a folder that already holds its tree (little to sync or recompile). The lock is taken atomically: a lock caught
empty while being written counts as held for 15 s, and a stale one is taken by rename, which only one run can win. After
each shard a dry-run rsync checks the folder's `.cs`/`.asmdef` still match the checkout; if not, the shard is **VOID**
(not a failure, nothing cached) and says to run it again.

**Editor cap** (2026-11-23, `tools/editors/README.md`): a shard also waits while 6 Unity Editors are open on the machine
(`HL_EDITOR_CAP`), while 3 test runs from any checkout are going (`UTEST_MAX_RUNNERS`), or while under 12 GB is free.
The pool has 6 folders, but only 3 run at once; the others are spares for when a folder is held.

    npm run utest -- --pool-init 3 [--seed <warm unity dir>]

copies the seed's `Library` (refused if the seed is busy) and the sources.

## Cache

`~/.cache/metr0niks-utest` (env `UTEST_CACHE`), shared by every checkout. The
key is the git tree of `unity/Assets`, `Packages`, `ProjectSettings` plus any
uncommitted or untracked change there, so a docs-only commit keeps it. A class
whose tests all passed is stored; a later run with the same key prints
"cached pass". Failures are never cached.

`tools/utest/durations.json` holds median seconds per class (used to balance
shards); a local overlay updates it after each run. Reseed with
`node tools/utest/utest.mjs --import-durations <dirs...>`. Unknown classes count 15 s.

## What it never does

It never opens, closes or kills an Editor, never runs in a busy folder, never
touches `Library`, `Temp` or `UserSettings` of a folder it does not own, never
caches a failure, and never pushes. Audio stays muted (`METR0NIKS_AUDIO` unset).
Exit code is 0 only when every selected class passed (cached counts).
