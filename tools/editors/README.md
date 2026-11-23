# Idle Editor closer

Closes Unity Editors on kr0-linux that sat idle, so forgotten Editors stop holding RAM. There is no cap on open Editors (one per worktree); this only takes away the ones nobody is using.

- **Idle** means under 2% of one CPU core averaged over the last 30 minutes (an idle Editor measures 0.0%; importing, compiling, tests and Play Mode all run well above it).
- **Never closed:** batch runs (`-batchmode`, they quit on their own), kr0's checkout `~/Developer/Metr0niks/unity`, and any Editor whose project has `Temp/hl-keep-open` (an agent that needs its Editor through a long pause: `touch <project>/Temp/hl-keep-open`; Unity wipes `Temp/` when the Editor closes).
- **How it closes:** `unity close <project> --force`, which **does not save**. Save scenes before walking away from an Editor. Agent Editors also quit without the "save changes to scene?" dialog (`QuitWithoutScenePrompt.cs`, Hardlight Runtime Editor): on quit, dirty scenes are dropped, except in kr0's checkout or a project with `Temp/hl-keep-scene-prompt`.
- **Log:** `~/.local/share/metr0niks-editors/idle.log` (one line per close); samples in `state.json` next to it.
- **Tune:** `HL_IDLE_MINUTES`, `HL_IDLE_CPU` (0.02 = 2%), `HL_IDLE_KEEP` (colon-separated projects) in the service's `Environment=`.
- **Check by hand:** `node tools/editors/idle-close.mjs --dry-run` (prints what it would close; it needs two runs 30 minutes apart to judge).

| File | What |
| --- | --- |
| `idle-lib.mjs` | the pure rules, tested by `tests/editors/idle-check.mjs` |
| `idle-close.mjs` | the run: reads `ps` and `/proc`, closes, logs |
| `systemd/` | `metr0niks-idle-editors.{service,timer}`, every 5 minutes |

**Install** (once, and again after a change here): `mkdir -p ~/.local/share/metr0niks-editors/bin && cp tools/editors/idle-*.mjs ~/.local/share/metr0niks-editors/bin/ && cp tools/editors/systemd/* ~/.config/systemd/user/ && systemctl --user daemon-reload && systemctl --user enable --now metr0niks-idle-editors.timer`. Stop it: `systemctl --user disable --now metr0niks-idle-editors.timer`.
