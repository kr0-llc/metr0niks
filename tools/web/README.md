# Web stack (TDD-D44)

How the browser build is built, served, watched and triaged. Plan: [design/plans/2026-11-18-online-play-plan.md](../../design/plans/2026-11-18-online-play-plan.md).

| Piece | What it does |
| --- | --- |
| `build.sh` | `bash tools/web/build.sh` builds the WebGL player (about 15 min, Brotli, hashed names) into `unity/Builds/Hardlight-WebGL`. |
| `serve.mjs` | `node tools/web/serve.mjs [dir] [port]` serves the build on 8377 (`.br` and `.gz` with `Content-Encoding`) and takes what the game posts. This is the only server the public tunnel may point at. |
| `dashboard.mjs` + `dashboard.html` | `node tools/web/dashboard.mjs` the private dashboard on **http://127.0.0.1:8378**. |
| `feedback-pull.mjs` | `npm run feedback:pull` copies new feedback into the repo for triage. |

## serve.mjs API

All POST bodies are JSON; the server adds `received`, never lets a client choose a path (ids are made here, the build id is reduced to `[A-Za-z0-9.-]`).

- `POST /api/event` (4 KB): one usage event (`event` = `session_start`, `raid_start`, `raid_end`; `build`, `uid`, `surface`, `level`, `raidSeed`, `kind`, `outcome`, `seconds`) appended to `events/<date>.ndjson`.
- `POST /api/raid` (1 MB): one raid's telemetry to `raids/<build>/<id>.json`: `district {w,d,cell}` metres, `tracks` (one array per mech, `[t,x,z,...]` with x and z in decimetres at 1 Hz), `grid` (`[col,row,enemy-seconds]`, 4 m cells), `events` (`{t,e,x,z,a,b}`, metres; `e` is kill, down, lost, crate, pod, scrap, revive, extracted, ...).
- `POST /api/feedback` (6 MB): `text` (cut to 500), `box {x,y,w,h}` (0..1 of the image, origin top left), `system`, `level`, seeds, `tick`, `mech {x,z}` and `shot` (PNG base64) to `feedback/<id>/{report.json,shot.png}`; `status` starts at `new`.

## Data folder

`HL_WEB_DATA`, default `~/.local/share/metr0niks-web` (outside the repo): `events/`, `raids/<build>/`, `feedback/<id>/`. Every post carries a `surface` (where the game ran: `web` by default; a lab or desktop build sets its own), so feedback from every surface lands in the same folder and the dashboard filters by it.

## Dashboard (local only)

Tabs: Usage (sessions, unique guests, raids started and finished, outcomes, raids per level, median raid seconds, per day, build and surface), Heat maps (build, level, layer: players, enemies, pickups, kills, deaths; drawn top-down from the district size, with the number of raids behind it), Feedback (newest first, screenshot with the box over it, text, level and tick, system, a status select: new, triaged, planned, fixed, wontfix), Raids (each with a link to its heat map).

**It binds 127.0.0.1 only** and refuses to start with `--host` or `HL_DASH_HOST` set to anything else; it rejects requests whose Host header is not `127.0.0.1` or `localhost`. It is read-only on the data folder except the status field in `feedback/<id>/report.json`. The tunnel must never point at 8378. Port: `HL_DASH_PORT` (default 8378).

## feedback:pull

`npm run feedback:pull [-- --dry-run]` copies every item with status `new` to `feedback/human/web/<id>/` (`report.md` with text, level, build, surface, tick, box and system, and a relative link to `shot.png`; the PNG is copied), then sets the source status to `pulled`. It never overwrites an existing folder (the item is skipped and stays `new`). This is how Claude triages feedback from every surface: run it, read the new folders, record verdicts as human feedback.
