# Editor cap, memory sentinel and idle closer

Three guards keep kr0-linux (125 GB RAM, 8 GB swap, 16 cores) from running out of memory.

## Cap and sentinel (kr0, 2026-11-23)

**Why.** On 2026-11-23 the kernel ran out of memory at 02:32 and 04:57 (EST) and killed the Claude desktop app, which took every thread offline. Twelve Editors were open (5 agent Editors, 6 utest runners, a hazards run), swap was full, and `/dev/shm` held 52 GB, 39 GB of it leaked: each Editor's DataStore keeps a `udsMem*` segment there (about 1.5 GB) that stays behind when the Editor is killed. One Editor tree costs about 7 to 9 GB with its Burst server, import workers and segment.

**The cap.** At most **6 Unity Editors** at once, interactive, batch runs, tests and builds together (`HL_EDITOR_CAP`); at most **3 of them utest runners** (`UTEST_MAX_RUNNERS`); a new one starts only with **12 GB** free (`HL_EDITOR_START_FREE_GB`). **kr0's seat** (kr0 2026-12-07): kr0's own interactive Editor on the main checkout (`HL_KR0_PROJECT`) keeps one seat, so `editor:slot` and utest start at most **5 crew Editors**, open or not; kr0's Editor never blocks a runner and the total stays at 6. Six trees are about 50 GB, which leaves room for a WebGL build, the desktop apps and margin. Enforced by:
- `npm run editor:slot -- --project <unity dir>`: run it before `unity open` or any other Unity start; it waits (up to 60 min, `--timeout`) and exits 0 when a slot is free. `npm run editor:slot -- status` lists what is open.
- `npm run utest`: each shard waits for a slot as well as a free folder; default `--jobs 2`.
- the web autodeploy: skips and retries while the cap is full (`tools/web/deploy-lib.mjs`, `EDITOR_CAP`).
- **Reservations** (`reserve.mjs`, 2026-11-23): checking the cap and then starting was a race (several threads' shards checked in the same second, all started, and the sentinel killed the extras). `editor:slot` and every utest shard now take a reservation under a machine-wide lock (`~/.local/share/metr0niks-editors/slots/`). A reservation counts as an open Editor and 8 GB until that project's Editor shows in `ps`, its holder exits, or 3 minutes pass, so open the Editor right after `editor:slot` returns. Every Unity start, including custom batch runs, must go through `npm run editor:slot -- --project <dir>`.
- the sentinel, below, for anything that starts without asking. Over the cap with memory fine, it waits 3 runs (`HL_SENTINEL_OVER_GRACE_RUNS`) before closing extras.

**The sentinel** (`sentinel.mjs`, `metr0niks-sentinel.timer`, every minute). Each run:
1. Removes `/dev/shm` files left by dead Unity processes (`udsMem*`, `sem.udsMem*` no process holds or maps, `mono.<pid>` of a dead pid), once 5 min old.
2. Closes batch runs whose driver died (parent is init or `systemd --user`) after 5 min, and batch runs older than 150 min (hung). A batch run whose `-logFile` has not grown for 20 min is hung too (`HL_SENTINEL_SILENT_MIN`; 2026-11-23: three utest shards spun at full CPU with silent logs for over an hour).
3. Under pressure closes one more Editor per run, or two at level 2: newest batch runs first (the run that tipped the machine over loses the least work), then interactive Editors that used under 2% of a core since the last run, oldest first. Busy interactive Editors are never closed. Pressure: under 16 GB free (level 1), under 8 GB or under 16 with swap 90% full (level 2), more Editors than the cap, `/dev/shm` over half full, or 1-minute load over 3 per core.
4. **Unattended Editors** (kr0 2026-11-23: an Editor sat on "Scene Backup Detected" while kr0 was away). An interactive Editor showing a blocking dialog (Scene Backup Detected, Enter Safe Mode, Bug Reporter or crash windows, Script Updating Consent, Non-Matching Editor, Package Manager Error; `wmctrl -lp`) on two runs in a row is killed, `Temp/hl-keep-open` or not. Then every project no Editor has open loses its `Temp/__Backupscenes` to `~/.local/share/metr0niks-editors/scene-backups/` (moved, never deleted), so its next start does not stop on that dialog. `npm run editor:slot -- --project <unity dir>` does the same move right before a start.
5. **Low disk** (2026-11-24, drive at 97%). No new Editor starts under 30 GB free (`HL_EDITOR_DISK_MIN_GB`; `editor:slot` and utest wait). Under 100 GB free (`HL_SENTINEL_PRUNE_BELOW_GB`) the sentinel deletes the `Library` of projects idle 48 h (`HL_SENTINEL_PRUNE_IDLE_H`; no Editor, no Library, Logs or Temp change), oldest first, until 150 GB is free (`HL_SENTINEL_PRUNE_TO_GB`). A Library is a cache: Unity rebuilds it on the next open (several minutes). Never kr0's checkout, the utest pool (`Metr0niks-run-<n>`), the deploy clone (`Metr0niks-web`), an open project or `Temp/hl-keep-open`.
6. **Old worktrees** (kr0 2026-11-24). Still under 60 GB free after step 5 (`HL_SENTINEL_WT_PRUNE_BELOW_GB`): `git worktree remove --force` on Metr0niks worktrees whose HEAD is merged into origin/main, with no uncommitted tracked change, untouched for 3 days (`HL_SENTINEL_WT_IDLE_DAYS`) and no process or Editor inside, oldest first, until 150 GB is free. Branches stay; untracked files in them are lost. Each one is logged in `~/.local/share/metr0niks-editors/worktree-prune.log`. On 2026-11-24 kr0 had 91 such worktrees removed by hand (about 220 existed, ~5 GB each, mostly `art/`).
- **inotify** (`npm test` once failed with ENOSPC on a file watcher): the limit is 65536 watches; raising it needs sudo, kr0 runs once: `echo 'fs.inotify.max_user_watches=524288' | sudo tee /etc/sysctl.d/60-inotify.conf && echo 'fs.inotify.max_user_instances=1024' | sudo tee -a /etc/sysctl.d/60-inotify.conf && sudo sysctl --system`.
- **Never closed:** kr0's checkout `~/Developer/Metr0niks/unity` (`HL_IDLE_KEEP`; its dialogs and backups are left for kr0) and, except for step 4, any project with `Temp/hl-keep-open`.
- **How it closes:** batch runs get TERM with their children, KILL after 20 s; interactive Editors `unity close --force` (does not save).
- **Log:** `~/.local/share/metr0niks-editors/sentinel.log`, a line only when it acts or sees pressure. **Check by hand:** `npm run editor:sentinel -- --dry-run`.
- **Tune:** `HL_EDITOR_CAP`, `HL_SENTINEL_WARN_GB` (16), `HL_SENTINEL_CRIT_GB` (8), `HL_SENTINEL_HUNG_MIN` (150), `HL_SENTINEL_SILENT_MIN` (20), `HL_SENTINEL_ORPHAN_MIN` (5), `HL_SENTINEL_IDLE_CPU` (0.02) in the service's `Environment=`; defaults in `cap-lib.mjs`.

**Install** (once, and again after a change here): `mkdir -p ~/.local/share/metr0niks-editors/bin && cp tools/editors/*.mjs ~/.local/share/metr0niks-editors/bin/ && cp tools/editors/systemd/* ~/.config/systemd/user/ && systemctl --user daemon-reload && systemctl --user enable --now metr0niks-sentinel.timer metr0niks-idle-editors.timer`. Stop it: `systemctl --user disable --now metr0niks-sentinel.timer`.

## Idle closer

Closes interactive Unity Editors that sat idle for 30 minutes, so forgotten Editors stop holding RAM.

- **Idle** means under 2% of one CPU core averaged over the last 30 minutes (an idle Editor measures 0.0%; importing, compiling, tests and Play Mode all run well above it).
- **Never closed:** batch runs (`unity test`, `unity build`, `unity run`, which start the Editor with `-batchmode` and quit on their own), kr0's checkout `~/Developer/Metr0niks/unity`, and any Editor whose project has `Temp/hl-keep-open` (an agent that needs its Editor through a long pause: `touch <project>/Temp/hl-keep-open`; Unity wipes `Temp/` when the Editor closes).
- **How it closes:** `unity close <project> --force`, which **does not save**. Save scenes before walking away from an Editor. Agent Editors also quit without the "save changes to scene?" dialog (`QuitWithoutScenePrompt.cs`, Hardlight Runtime Editor): on quit, dirty scenes are dropped, except in kr0's checkout or a project with `Temp/hl-keep-scene-prompt`.
- **Log:** `~/.local/share/metr0niks-editors/idle.log` (one line per close); samples in `state.json` next to it.
- **Tune:** `HL_IDLE_MINUTES`, `HL_IDLE_CPU` (0.02 = 2%), `HL_IDLE_KEEP` (colon-separated projects) in the service's `Environment=`.
- **Check by hand:** `node tools/editors/idle-close.mjs --dry-run` (prints what it would close; it needs two runs 30 minutes apart to judge).

| File | What |
| --- | --- |
| `cap-lib.mjs` | the cap and sentinel rules, tested by `tests/editors/cap-check.mjs` |
| `probe.mjs`, `slot.mjs`, `sentinel.mjs` | reads the machine; the slot gate; the sentinel run |
| `idle-lib.mjs` | the idle rules, tested by `tests/editors/idle-check.mjs` |
| `idle-close.mjs` | the run: reads `ps` and `/proc`, closes, logs |
| `systemd/` | `metr0niks-sentinel.{service,timer}` every minute, `metr0niks-idle-editors.{service,timer}` every 5 minutes |

**Install** both with the line above. Old line, idle closer only: `mkdir -p ~/.local/share/metr0niks-editors/bin && cp tools/editors/idle-*.mjs ~/.local/share/metr0niks-editors/bin/ && cp tools/editors/systemd/* ~/.config/systemd/user/ && systemctl --user daemon-reload && systemctl --user enable --now metr0niks-idle-editors.timer`. Stop it: `systemctl --user disable --now metr0niks-idle-editors.timer`.
