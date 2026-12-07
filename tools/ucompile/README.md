# ucompile: Unity compile check without an Editor

`npm run ucompile` compiles every project assembly (Hardlight, Core, SailOut, Sandbox, their tests and Editor code) of this
checkout in about 10 to 25 s, with no Unity Editor, no Editor slot, no runner folder, no inotify watchers and no Library writes.
Run it before `utest`: a change that does not compile never waits for a runner.

    npm run ucompile                         # this checkout's working tree (tracked + untracked files)
    npm run ucompile -- --ref origin/claude/x   # a pushed branch or any commit, read from git (nothing checked out)
    npm run ucompile -- --only Hardlight.Runtime   # one assembly and what it needs
    npm run ucompile -- --warnings           # also C# warnings

**How.** Unity writes a compiler response file per assembly (`Library/Bee/artifacts/<dag>/<Assembly>.rsp`: defines, references,
analyzers, language version). ucompile reads them from the warm folder whose compile is newest (this checkout's `unity/`, then
the utest pool `~/Developer/Metr0niks-run-<n>/unity`; `--library <unity dir>` or `UCOMPILE_LIBRARY` to choose), swaps each
source list for the checkout's files (a new file joins the assembly of the nearest `.asmdef`/`.asmref` above it, a deleted file
drops out, a git-ignored file such as a linked pack is read from the warm folder), points project references at the fresh
outputs and runs Unity's own `csc` (the dotnet and csc.dll the dag names) in dependency order, 4 at a time. Outputs go to a temp
folder and are deleted.

**What it does not catch.** A new assembly (`.asmdef`) or a package change: no Unity compile has written its rsp yet, so it says
so and leaves it to utest. IL post-processing and Unity's own asset or serialization errors: those need the Editor (utest).

**Cloud threads** (no Unity, no dotnet). `watch.mjs` on kr0-linux (`metr0niks-ucompile.timer`, every 3 min) checks every new
tip of an origin `claude/*` branch that changes `unity/` and, with `--publish`, writes the output to the branch `ci/ucompile`:

    git push -u origin <your branch>          # then a few minutes later:
    git fetch origin ci/ucompile && git show FETCH_HEAD:$(git rev-parse HEAD).txt

The timer is off until kr0 says yes to the results branch (it is a push to origin). Without `--publish` it only logs.

**Main-tip gate.** `tools/maintip/gate.mjs` runs ucompile before the Unity classes; a tip that does not compile gets
`Unity COMPILE FAIL` on BOARD.md with the first error and takes no runner.
