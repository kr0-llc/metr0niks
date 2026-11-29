# Services page generator

`tools/SERVICES.md` is generated from the systemd units checked in under `tools/*/systemd/` (and `tools/desk/`). Do not edit it by hand.

- `npm run services:build` writes `tools/SERVICES.md`.
- `node tools/services/build.mjs --check` exits 1 when the page differs from what the script would write. It runs in `npm test`.

## What a unit carries

The script takes `Description=` (the "what" column), the timer schedule (`OnCalendar`, `OnUnitActiveSec`, `OnBootSec`), and these keys in the unit's `[Unit]` section (systemd ignores `X-` keys). Put them on the service and on its timer.

| Key | Value |
| --- | --- |
| `X-Metr0niks-Status` | `on`, `off` or `on-ask`: what kr0 wants. `on-ask` means start it only when kr0 asks |
| `X-Metr0niks-Readme` | Repo path of the README that explains the unit (the script checks it exists) |
| `X-Metr0niks-Note` | Optional short note shown after the status |

A new unit without a valid status or readme makes the script fail.

## Static text

- `commands.md`: the start, stop and check table and the install paragraph.
- `tasks.md`: the claude.ai scheduled tasks section.

Edit those files or a unit, then run `npm run services:build` and commit `tools/SERVICES.md` with it. Installed copies in `~/.config/systemd/user/` change only when the unit is installed again (`systemctl --user daemon-reload` after).
