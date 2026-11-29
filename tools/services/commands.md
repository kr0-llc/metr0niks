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
