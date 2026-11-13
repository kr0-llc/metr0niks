# Review: Ubuntu playtest scripts (73e5a5c9) - 2026-11-13
Scope: build.sh, preflight.sh, smoke.sh, HardlightBuild.Linux(), playtest-scripts-check.mjs. Read against the .ps1 originals and hardlight-tdd section 11. `bash -n` passes (npm test green); shellcheck is not installed; nothing was built or run.

## Must-fix
1. **Preflight gates a different binary than the one pushed.** It runs the Linux player, then butler pushes the Windows folder. Nothing ties them: no check that the two builds share an id, that HEAD did not move, or that the tree is clean. `sha` is `rev-parse --short HEAD`, so uncommitted edits ship under a commit name. Fix: before `--push`, refuse a dirty tree (`git status --porcelain` outside unity/Builds); read `build` from player.json and require it to equal the `-hlBuildId` just passed to both builds; compute the id once (the `date` is called per build, so it can split at midnight). State in the TDD that the Linux preflight stands in for the Windows one.
2. **`--push` with `--dev` ships the development build** (dev console) to itch. The .ps1 had the same hole, but it is worse here. Fix: `[ "$dev" = 1 ] && [ -n "$push" ]` exits 2.
3. **Muting is not actually applied to the preflight and smoke players.** AudioGate mutes only batchmode or test runs. These players run non-batch (xvfb), so the only mute is `PULSE_SERVER=unix:/nonexistent`. Unity's audio falls back to ALSA, which can still reach kr0's speakers. kr0's rule (2026-11-13) is automated runs start muted. Fix in the game (implementer): AudioGate.Muted also true when `-hlpreflight` or `-autopilot` is on the command line and `-audio` is absent. Keep the Pulse override as a second layer. Until then, say in the report notes that muting is unverified.
4. **A missing metric passes its budget.** `pj` prints "" for an absent field, then `round ""` gives 0, and 0 <= max. If `finished` is true but a field is missing or misnamed, the row says pass. Fix: in `round`, print empty for empty input so `add_row` fails it (it already fails empty values).
5. **Hash pin may never match on Linux.** `hash3600.value` was recorded from the Windows build on kr0's PC. If the Linux Mono player differs, every preflight is NO-GO, and `--record-hash` would then overwrite the Windows pin silently. Fix: key the pin per platform (`hash3600.linux`), or confirm one run first and say so. Also the case `hashTick != 3600` skips the comparison and still reports GO. Under software rendering slow frames make that likely, so GO would hide the determinism check. Make it a FAIL (or a visible "not compared" row).

## Should-fix
- Perf budgets (16.7 ms avg, p99 33.4) came from a Windows GPU. Under xvfb the GL is llvmpipe, so frame rows will fail for the wrong reason. Run with the real DISPLAY, or add a `gpu` check that refuses to judge frame rows on llvmpipe and says so.
- The report header prints HEAD's sha, not the sha of the player tested. A stale `--exe` reads as GO for HEAD. Print `pj build`, and fail if its sha is not HEAD.
- Channel parsing is right (`*:*` keeps USER/GAME:CHANNEL; default `:windows`), but the target check happens after preflight and the Linux build. Move the `--only win|all` and butler checks to the top so a bad call fails in seconds, not after two Unity builds. `--push` with `--only linux` fails late.
- `--push USER/GAME:` (empty channel) goes to butler as-is. Reject it.
- butler's exit code is only caught by `set -e`; the "Pushed ..." line is safe, but add an explicit `|| exit` with a message.
- smoke.sh: `--record` is silently a no-op note; `secs - 5` and `secs - 60` go negative if `--seconds` is small. Pipes there are read-only; no exit codes are swallowed that matter.
- Shader editor check: `tail ... | while` feeds notes via a temp file (fine); `wc -l` minus 1 assumes a header line, as in the .ps1. Confirm.
- Zip: `cd && zip -r .` stores relative forward-slash paths, correct. The zip is not what butler gets (folder, as in the .ps1), so READ ME FIRST.txt travels in the folder. Fine.

## Nits
- Header comment says Unity must be closed; add a lock check (`unity/Temp/UnityLockfile`) for a clear error, since another agent will use this worktree.
- `Linux()` only builds, no stripping or backend difference from Windows documented; note Mono vs IL2CPP in hardlight-tdd.
- The npm check only proves key names appear in the text, not that they are read. Acceptable.
- hardlight-tdd.md / TESTERS-HARDLIGHT.md: TDD section 11 should name preflight.sh and the Linux stand-in (not checked in this commit).

## Verdict: FAIL for the itch push as written
Fix items 1, 2 and 3 and make item 4 fail closed. Items 1 and 5 decide whether the lead's `--only win` then preflight then push is trustworthy. Fine to run build and preflight for information meanwhile; do not `--push` yet. Round 1 of 3.

# Round 2 (b950241c) - 2026-11-13
`bash -n` and `npm test` pass, but that check only parses, so it did not catch the first item. Nothing built or run.

## New blocker
**N1. build.sh was gutted by the fix.** `git show b950241c -- tools/playtest/build.sh` deletes lines 32-90: `stamp`, `mkdir`, `unity_build`, the Windows build and zip, the Linux build, smoke, the preflight call and the butler lookup. The file is now 42 lines and ends in the push block, which uses `$butler`, `$winDir` and `$stamp`, none of them defined. Under `set -u` any `--push` that passes the guards dies on an unbound variable; any run without `--push` builds nothing and exits 0. `buildId` is computed and never used. The preflight-before-push gate is gone from the file, so it cannot be relied on. Restore the deleted block from 73e5a5c9, keep the new guard block (before the builds), and move only the `butler` push to the end, after the preflight. Add a test that greps build.sh for `unity_build`, `preflight.sh` and `-hlBuildId "$buildId"`, so a truncation fails `npm test`.

## Round 1 items
1. Same build as pushed: **FAIL**. The id is computed once but never passed. `HL_EXPECT_BUILD` is read by preflight.sh and exported by nothing. The stale-player check (build sha equals HEAD) is good, but there is still no clean-tree check at all: the coordinator's "clean tree that excludes unity/Builds" is not in the commit. Add `git status --porcelain -- . ':!unity/Builds'` (and decide whether `unity/.vscode` and Library-side noise count; today BOARD.md and several ProjectSettings assets are modified in this worktree, so a strict check would refuse every push until committed, which is correct). Also set `export HL_EXPECT_BUILD="Application.version buildId"` only if the format matches `pj build` (`<version> <id>`); safer to compare the id suffix.
2. `--push --dev`: **PASS** (exit 2 before any build). `--only` and USER/GAME and empty-channel guards: **PASS**, and early.
3. Mute: **PASS in principle, one note.** `Muted = Decide(batch, TestRun || Automated, OptIn)`. A normal launch, a tester's co-op build and `-hlhostlan`/`-hljoin` pass neither `-hlpreflight` nor `-autopilot`, so they are never muted; HlPreflightProbe documents that the preflight never passes `-autopilot` and relies on `-hlpreflight`. Opt-in (`-audio`, `METR0NIKS_AUDIO=1`) still wins. Risk: anyone who plays with `-autopilot` by hand for a juice check now hears nothing without `-audio`; say so in HlNetBoot's flag doc and TESTERS-HARDLIGHT.md. The new test uses `Decide(testRun:true)` as a stand-in for `Automated`; it does not touch the static, which is acceptable.
4. Missing metric: **PASS** (`round` passes empty through; `add_row` fails empty).
5. Hash: **PASS.** Per-platform pin (`windows`, `linux` empty = FAIL until `--record-hash`), off-tick and missing hash are rows that FAIL, the record regex only writes the linux key, and preflight.ps1 reads `windows`. Note the first Linux preflight is a guaranteed NO-GO, so the first push needs a clean `--record-hash` run committed first; say that in the commit or BOARD.
6. Should-fix: stale `--exe` (build sha vs HEAD) **PASS**; smoke `--seconds` raised to 70 **PASS**; early push checks **PASS**; butler `|| exit` **PASS** in text but unusable until N1 is fixed (also `$?` inside the `||` brace is butler's code, fine). llvmpipe perf rows: **not addressed**, still open. TDD section 11 and the TESTERS note about the Linux stand-in: **not addressed**.

## Verdict: FAIL (round 2 of 3)
Fix N1 first (it makes the script do nothing), then the clean-tree check and `HL_EXPECT_BUILD` export. Mute, hash pin and fail-closed metrics are accepted. Do not push to itch until a full `build.sh --only win --push ...` has been read through once more.

# Round 3 (6e169a9e) - 2026-11-13 (last round)
Ran the dry-run and the refusal cases myself (no Unity, no build); `npm test` passes (includes the new truncation test).

## Results
- **N1 (build.sh gutted): PASS.** Unity builds, DontShip strip, READ ME, zip, smoke, preflight and butler are all back. The order is right: guards, builds, preflight, push last. `-hlBuildId` carries the single `buildId` to both builds.
- **Refusals: PASS.** `--dev --push` exit 2; `--only linux --push` exit 2; empty channel `a/b:` exit 2; `ab` (no USER/GAME) exit 2. All fire before any Unity command.
- **Dry-run of the lead's command: PASS as a plan.** Windows build, Linux build, `HL_EXPECT_BUILD=2026-11-13.6e169a9e` preflight, then `butler push .../Hardlight-Win64 kr0nies/metr0niks:windows-hardlight --userversion <stamp>-<sha>`. Channel parsing is correct (`:windows-hardlight` kept). The dry run shows the dirty-tree refusal, which a real run would hit now (ProjectSettings and three Settings assets modified, `unity/.vscode` untracked). Commit or discard them before pushing for real.
- Clean-tree check (excluding `unity/Builds`): PASS, with the caveat above.
- Mute, hash pin, fail-closed metrics, stale-exe check: unchanged from Round 2, accepted. `-autopilot` doc note added in HlNetBoot/TESTERS.

## One must-fix left (fails closed, but blocks every push)
**R3-1. `HL_EXPECT_BUILD` can never match.** preflight.sh line 112 compares `$(pj build)` with `$HL_EXPECT_BUILD` by equality. The player writes `rep.build = Application.version + " " + HlBuild id` (HlPreflightProbe.cs:130), and `bundleVersion` is `0.1.0`, so `pj build` is `0.1.0 2026-11-13.<sha>` while the script passes `2026-11-13.<sha>`. Every real `--push` would end in "Preflight NO-GO". Fix: compare the id part only: `[ "${b##* }" != "$HL_EXPECT_BUILD" ]` with `b="$(pj build)"`. If the id is missing (Resources has no HlBuild, so it reads "editor"), that also fails, which is right. A tiny node/bash test with a fake player.json would pin this; npm test does not cover it.

Should-fix still open (not blocking): llvmpipe frame rows under xvfb (run with the real DISPLAY or the first Linux preflight may NO-GO on frame time); TDD section 11 note on the Linux stand-in; first preflight is NO-GO until `--record-hash` writes the linux pin (a deliberate FAIL). Do the pin run before the first push.

## Final verdict: FAIL, one line from PASS
Fix R3-1 and the script is safe to run for real once butler is installed, the tree is clean and the linux pin is recorded. Review rounds are used up; if R3-1 is fixed by the implementer without a further review, list it under Open questions on BOARD.md for kr0.
