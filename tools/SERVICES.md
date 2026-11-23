# Background services and scheduled tasks

**Editor cap (kr0, 2026-11-23):** at most 6 Unity Editors on kr0-linux at once (batch runs, tests and builds count), at most 3 utest runners; `npm run editor:slot` before starting one. Details in [tools/editors/README.md](editors/README.md).

Everything that runs on its own for Metr0niks: the systemd user units on kr0-linux and the claude.ai scheduled tasks. Each unit's details live in the README named in its row; this page is the one place to see them all and start or stop them.

## On kr0-linux (systemd user units)

All are user units: no sudo. They keep running after logout only with `loginctl enable-linger $USER` (once). Unit files are checked in next to their tools; the installed copies are in `~/.config/systemd/user/`.

| Unit | What it does | When | Source and README |
| --- | --- | --- | --- |
| `metr0niks-web.service` | Serves the web build on 127.0.0.1:8377 and takes what the game posts (usage, raid telemetry, feedback) into `~/.local/share/metr0niks-web` | always on | `tools/web/systemd/`, [tools/web/README.md](web/README.md) |
| `metr0niks-autodeploy.timer` (runs `metr0niks-autodeploy.service`) | Builds the latest main when the game changed and swaps it into the web server | every 10 min, 2 min after boot | same |
| `metr0niks-dashboard.service` | Private dashboard (usage, heat maps, feedback, raids) on 127.0.0.1:8378, over Tailscale only | always on | same |
| `metr0niks-tunnel.service` | Cloudflare tunnel from `play.kr0.space` and `kr0.space` to 8377 (needs `~/.config/metr0niks-web/tunnel.token`) | always on, once the domain is on Cloudflare | same |
| `metr0niks-feedback-push.timer` (runs `metr0niks-feedback-push.service`) | Pushes new player reports from the feedback button to main (`feedback/human/web/<id>/`) in its own clone `~/Developer/Metr0niks-feedback` | every 15 min, 5 min after boot | same, section feedback:push |
| `metr0niks-idle-editors.timer` (runs `metr0niks-idle-editors.service`) | Closes Unity Editors idle 30 min (skips kr0's main checkout, batch runs, `Temp/hl-keep-open`) | every 5 min | `tools/editors/systemd/`, [tools/editors/README.md](editors/README.md) |
| `metr0niks-sentinel.timer` (runs `metr0niks-sentinel.service`) | Memory sentinel: removes `/dev/shm` left by dead Editors, closes orphaned and hung batch runs, and under memory, swap, shm or load pressure or over the 6-Editor cap closes the newest batch run or an idle Editor (never kr0's checkout or `Temp/hl-keep-open`) | every minute | `tools/editors/systemd/`, [tools/editors/README.md](editors/README.md) |
| `metr0niks-claude-watchdog.timer` (runs `metr0niks-claude-watchdog.service`) | Reopens Claude desktop when it has been gone a minute (at most 3 times an hour); logs each reopen with memory and the last OOM kill; pause with `~/.local/share/metr0niks-watchdog/paused` | every minute, while kr0 is logged in | `tools/watchdog/systemd/`, [tools/watchdog/README.md](watchdog/README.md) |
| `metr0niks-desk.service` | Local Project Desk on 127.0.0.1:4317 | always on, if installed | `tools/desk/`, [tools/desk/README.md](desk/README.md) |

**Start, stop, check** (put the unit name in `<unit>`; for a timer job, use the `.timer` to switch the schedule and the `.service` for one run now):

| Do | Command |
| --- | --- |
| See them all | `systemctl --user list-units 'metr0niks-*' --all` and `systemctl --user list-timers 'metr0niks-*'` |
| Switch on (now and at boot) | `systemctl --user enable --now <unit>` |
| Switch off (now and at boot) | `systemctl --user disable --now <unit>` |
| Pause until the next boot | `systemctl --user stop <unit>` |
| Run a timer's job once now | `systemctl --user start metr0niks-<name>.service` |
| Restart after a code change | `systemctl --user restart <unit>` |
| Status and log | `systemctl --user status <unit>`, `journalctl --user -u <unit> -n 50` |
| After editing a unit file | `systemctl --user daemon-reload` |

**Install or update** copies the unit files (and, for the timers, a stable copy of the script) and enables them; the exact line is in each README's Install paragraph. autodeploy refreshes its own scripts and `serve.mjs` in `deploy/bin` and restarts the web and dashboard units when `tools/web` changes on main; the feedback push and idle-editor scripts are refreshed only by re-running their Install line.

## On claude.ai (scheduled tasks)

Each run starts a new thread in the Metr0niks project. kr0 can switch them on or off, run or change them on claude.ai (a thread cannot edit a project task's prompt). Ids are in `review/desk.json`.

| Task | What it does | When | Instructions it follows |
| --- | --- | --- | --- |
| Metr0niks Review Desk submit (`notify`) | Transcribes kr0's submitted desk marks and routes them to their threads; also triages new web feedback pushed by `metr0niks-feedback-push` and routes it through the coordinator | when kr0 presses Submit on the desk (or Ping Claude) | [review/README.md](../review/README.md), Submitting and reading marks |

The Review Desk sync task was deleted on 2026-11-23 (kr0): the desk is synced only when kr0 asks, by a thread running `npm run review:sync` (review/README.md, Sync).
