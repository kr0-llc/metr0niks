# Claude desktop watchdog

Reopens Claude desktop on kr0-linux when it is gone, so the project's threads come back while kr0 is away (kr0, 2026-11-23, after the
kernel ran out of memory and killed the app; the Editor cap and the memory sentinel in `tools/editors/README.md` keep that from happening).

- **Every minute** (`metr0niks-claude-watchdog.timer`): if kr0 is logged in to the desktop and Claude desktop is not running for two runs in
  a row (about a minute, so an update or a restart by hand is not fought), it reopens it with `gtk-launch com.anthropic.Claude`.
- **GPU crash loop** (2026-11-25): if Claude's log shows its GPU helper failing to start (`gpu-recovery ... terminal crash loop`), it reopens with `--disable-gpu`, so the app stays up on software rendering.
- **At most 3 reopens an hour**, then it only logs, so an app that dies on start is not looped.
- **Log only, no messages** (kr0's choice): `~/.local/share/metr0niks-watchdog/claude-desktop.log`, one line per event with free memory, swap,
  the Unity Editor count and the last OOM kill from the kernel log. After a restart, read it with the sentinel log
  (`~/.local/share/metr0niks-editors/sentinel.log`) to tell kr0 what happened.
- **Quit Claude on purpose:** `touch ~/.local/share/metr0niks-watchdog/paused` first (remove it to resume), or stop the timer.
- **Limits:** it lives in kr0's desktop login, so it does nothing after a reboot until kr0 logs in. Threads that were mid-turn lose that turn.
- **Check by hand:** `bash tools/watchdog/claude-watchdog.sh --dry-run`.

**Install** (once, and again after a change here): `mkdir -p ~/.local/share/metr0niks-watchdog/bin && cp tools/watchdog/claude-watchdog.sh ~/.local/share/metr0niks-watchdog/bin/ && cp tools/watchdog/systemd/* ~/.config/systemd/user/ && systemctl --user daemon-reload && systemctl --user enable --now metr0niks-claude-watchdog.timer`. Stop it: `systemctl --user disable --now metr0niks-claude-watchdog.timer`.
