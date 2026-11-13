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
