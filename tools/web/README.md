# Web stack (TDD-D53: the web home is Firebase Hosting, https://metr0niks.web.app)

How the browser build is built, deployed, watched and triaged. Since 2026-11-23 the local `serve.mjs` server and the tunnel are off, and the autodeploy timer is off: a release build is deployed only when kr0 asks. Plan: [design/plans/2026-11-18-online-play-plan.md](../../design/plans/2026-11-18-online-play-plan.md).

| Piece | What it does |
| --- | --- |
| `build.sh` | `bash tools/web/build.sh` builds the WebGL player (about 15 min, Brotli, hashed names) into `unity/Builds/Hardlight-WebGL`. |
| `autodeploy.sh`, `deploy-lib.mjs`, `deploy-state.mjs`, `systemd/` | Auto deploy of main (section below): timer, deploy clone, releases, rollback. |
| `serve.mjs` | `node tools/web/serve.mjs [dir] [port]` serves the build on 8377 (`.br` and `.gz` with `Content-Encoding`) and takes what the game posts. This is the only server the public tunnel may point at. |
| `dashboard.mjs` + `dashboard.html` | `node tools/web/dashboard.mjs` the private dashboard on **http://127.0.0.1:8378**. |
| `unity/Assets/WebGLTemplates/Metr0niks/` | The page the hosted build ships in (`HardlightBuild` sets `PlayerSettings.WebGL.template = "PROJECT:Metr0niks"` under `-hlWebHosted` only and restores it): ink black, cream frame, slashed-zero wordmark, DEV BUILD badge with the id from `/version`, loading screen with canon key art (ASSET-052 poster), real progress bar, rotating tips, controls card, bug-report hint, phone and no-WebGL2 message, error card with Reload, fullscreen button, and the page-level usage events (next section). Self-hosted font (Bangers, OFL) and images in `TemplateData/`; no CDN. |
| `feedback-pull.mjs` | `npm run feedback:pull` copies new feedback into the repo for triage. |
| `firebase-pull.mjs` | `npm run firebase:pull` copies what Firebase players sent (Firestore `intake`) into the data folder as surface `firebase`; run first by `feedback-push.sh`. See `webapp/README.md`. |
| `feedback-push.sh`, `feedback-route.mjs` | kr0-linux pushes new feedback to main every 15 minutes; `npm run feedback:route` lists reports not yet triaged and routed (section feedback:push). |

## Firebase only since 2026-11-23

kr0, 2026-11-23: "let's push to web.app only instead of local. turn down the local server". `metr0niks-web.service` (serve.mjs on 8377) is stopped and disabled, and the Tailscale Funnel on 443 (`https://kr0-home.tail0245a1.ts.net`) is off. The auto deploy below still builds each release into `deploy/current` (now only a staging folder) and deploys it to https://metr0niks.web.app; players' reports come back through Firestore and `npm run firebase:pull`. Desktop F2 feedback from every scene (the shared modal in `unity/Assets/Feedback`) now goes to the same Firestore `intake` collection over the REST API (`FeedbackFirestore.cs`, `FeedbackIntake.DefaultBaseUrl` = `firestore://metr0niks`; the Firebase API key is public), so `npm run firebase:pull` reads it too; `HL_FEEDBACK_URL` / `hl.web.baseUrl` still point a build at a serve.mjs-style http(s) server. To bring the local server back: `systemctl --user enable --now metr0niks-web.service && tailscale funnel --bg 8377`.

## Web release (by hand, kr0's go only)

**Taken down (kr0 2026-12-08): the game is not shared on the web.** `metr0niks.web.app` now serves only a redirect to the landing page (`webapp/paused/`), which shows a short "taking a break" modal pointing to itch.io; the landing site has no browser link. Firestore (feedback intake) stays on. A deploy re-enables hosting: run one only when kr0 asks to bring the web build back.

The hosted game at https://metr0niks.web.app has its own release, separate from itch and the auto deploy (kr0 2026-12-01), and never runs from a timer or a systemd unit. Web is low priority: release it only when kr0 asks.

1. `HL_WEB_MANUAL=1 npm run web:deploy` (`tools/web/deploy-firebase.sh`): checks out origin/main detached in `~/Developer/Metr0niks-web` (the auto-deploy clone, warm `unity/Library`; else `~/Developer/Metr0niks-webdeploy`), waits for 16 GB free and an Editor slot, builds WebGL (about 7 min warm), stages it into that worktree's `webapp/public` and prints the download size. It deploys nothing. When no Unity input (`unity/Assets`, `Packages`, `ProjectSettings`) changed since the live build and that build is still in the worktree, it re-stages it with the current page and skips the build (`--rebuild` forces one). The hosted build sets Unity's WebGL Code Optimization to Runtime Speed (`HardlightBuild.WebCodeOptimization`, kr0 2026-12-01: frame rate first; the log line `HLBUILD WebGL code optimization: A -> RuntimeSpeed` names what the Editor had). Before the build `tools/web/pack-caps.sh` links the packs the desktop builds link (`_DLNK`, `FlatKit`, `Frame_M_BW`, `_IndustrialZone`, `Protofactor`; without them the web build silently ships without the Flat Kit look and Bell-E) and swaps `Frame_M_BW` for a real copy whose texture metas carry a WebGL 1024 cap (`webgl-texture-sizes.py --pack`; the shared master is never written). Bell-E's 26 maps at 4096 took the download from 130 to 256 MB (2026-12-08). The droid kit (`Resources/Droids`) comes from `HL_KIT_FROM` when the clone lacks it: point it at a checkout that has it (`~/Developer/Metr0niks-build-linux/unity`).
2. Check it: `npx firebase-tools serve --only hosting` in that `webapp/`, play one raid in Chrome as a guest; note the title and raid heap (the build logs it; 4 GB is the cap, the last measured raid peak was 2.08 GB on 2026-11-26) and the time to the drop.
3. On kr0's go: `npm run web:deploy -- --no-build --go`, then `curl -s https://metr0niks.web.app/version.json` names the new build.

Every load of the hosted page (kr0 2026-12-01): the page stays dark (`webapp/shell/gate.js`), the warning glitches in (the browser build is much slower, a link to the itch download, I'M OK WITH LESS), the card glitches over to the sign-in choice (Google or guest; a signed-in player gets CONTINUE or SIGN OUT), and only after the pick does the page glitch in and the game start loading (the template's `HlGate.then(start)`). Signing out reloads, so it starts again from the warning. Nothing is remembered between loads. The template change needs a new WebGL build to take effect.

## Auto deploy (off; deploys run only on kr0's ask)

Status: the timer is off (kr0, 2026-11-29: no auto deploy). Run `systemctl --user start metr0niks-autodeploy.service` once, or `npm run release:parallel`, only when kr0 asks for a deploy. The rest of this section describes what the script does when it runs. **Never the same build twice** (kr0 2026-12-01): before deciding, the script reads `butler status kr0nies/metr0niks` (`HL_ITCH_TARGET`); if both itch channels already carry origin/main's commit it stops with `skip already on itch`, and otherwise it compares the Unity inputs with the commit on itch instead of the last local build, so a push that changes no Unity input since the itch build skips too. When butler can't answer, `deploy/itch-commit` (written after each successful push) stands in. `HL_DEPLOY_DRY=1` prints the verdict and builds, pushes and restarts nothing. When the timer was on, a user timer ran `autodeploy.sh` every 10 minutes (and 2 minutes after boot; `Persistent=true` catches up after sleep).

**What it does each run:** `flock` (two runs never overlap), `git fetch origin main` in the deploy clone, then `deploy-state.mjs decide`:
- compares the last deployed commit (`state.json`) with origin/main for `unity/Assets unity/Packages unity/ProjectSettings` only; a docs, tools or lore push does not rebuild (the commit is just remembered);
- skips and logs when less than 16 GB of memory is available (`MemAvailable`; set `HL_DEPLOY_MIN_FREE_GB` to change it). It also waits while the machine-wide Editor cap is full (6 Unity Editors, `HL_EDITOR_CAP`; the build is one more; `tools/editors/README.md`). A WebGL build peaks near 8 GB. The log line names the Editor count (the deploy clone's own batch run is not counted);
- skips while the last finished build is younger than 45 minutes (cooldown; `HL_DEPLOY_COOLDOWN_MIN`, 0 turns it off). A build costs 22 to 33 CPU-minutes over about 13 minutes, and busy evenings had pushed one every 10 to 20 minutes, taking about 2 cores from agents' Unity runs all day; the build also runs under `nice -n 10`;
- after a failed build keeps the old release and retries the same commit at most 3 times; a newer commit starts again;
- otherwise `git reset --hard origin/main` in the clone, `bash tools/web/build.sh`, and on success a new release folder, the previous release's OWN `Build/*` files hard-linked in (a player who loaded the old page can still fetch its hashed files). Each release records the files its build produced in `.own`, and only those go forward, so a release holds its own files plus the previous one's and old data files (120 MB each) are freed when their release is pruned, `current` repointed atomically (temp symlink, `mv -T` style rename), the newest 3 releases kept, `state.json` and `deploy.log` written. It no longer deploys to Firebase (kr0 2026-12-01): the hosted web game has its own manual release, below (`HL_FIREBASE_DEPLOY=1` brings the old step back for one run).

The decisions are plain functions in `deploy-lib.mjs`, tested by `tests/web/deploy-check.mjs` (changed paths, retry and free-memory logic, prune keep 3, the link swap, state.json); `autodeploy.sh` only calls them.

**The deploy clone** `~/Developer/Metr0niks-web` is a throwaway: a plain `git clone` of `git@github.com:kr0-llc/metr0niks.git` (made with `--reference` to the main checkout to save time). The script resets it to origin/main before every build, so never edit or commit there. Its `unity/Library` stays between builds, so only the first build is slow (a full import, 15 to 40 minutes). Nothing touches your other checkouts.

| Path | What |
| --- | --- |
| `~/.local/share/metr0niks-web/deploy/current` | symlink to the live release; this is the folder `serve.mjs` serves |
| `.../deploy/releases/<yyyymmddThhmmss>-<buildId>/` | the newest 3 builds; `.own` lists the `Build/` files this build made |
| `.../deploy/tools-tree` | hash of `tools/web` at the last unit restart |
| `.../deploy/state.json` | last deployed `commit`, `buildId`, `finishedAt`, `seconds`, `result`, `size`, `release`, `log`; `failed` `{commit, attempts, at}` and `lastFailure` after a failed build |
| `.../deploy/deploy.log` | append-only: one line per deploy, failure or skip |
| `.../deploy/logs/` | one build log per run |
| `.../deploy/bin/` | stable copy of `autodeploy.sh`, `deploy-lib.mjs`, `deploy-state.mjs`, `serve.mjs` (a script or server must not change under a running process; refreshed from main on every run, once the deploy tools are on main) |
| `~/.config/systemd/user/metr0niks-*.{service,timer}` | the units; copies in `tools/web/systemd/` |

**Units** (systemd user): `metr0niks-web.service` (`node tools/web/serve.mjs ~/.local/share/metr0niks-web/deploy/current 8377`), `metr0niks-dashboard.service` (127.0.0.1:8378), `metr0niks-autodeploy.service` (oneshot) and `metr0niks-autodeploy.timer`. The clone is reset to origin/main on every run (not only before a build). The dashboard runs from the clone (it needs `minimaps/` and `dashboard.html` beside it); the server runs the stable `deploy/bin/serve.mjs` (no dependencies, so a reset never changes a running server). Both are restarted when the `tools/web` tree on main changes (`deploy/tools-tree` remembers the last one). `/version` on the server returns `{buildId, deployedAt}` of the build being served (`build-id.txt`, cached 5 s).

**Disk and quota:** the data folder holds `deploy/`, so the 3 releases (about 125 MB of own data each plus the previous release's links) count toward `HL_WEB_MAX_BYTES` (default 5 GB) at server start. `serve.mjs` never serves anything of the data folder except the `current` folder itself.

**Install** (once): `mkdir -p ~/.local/share/metr0niks-web/deploy/bin ~/.config/systemd/user && cp tools/web/{autodeploy.sh,deploy-lib.mjs,deploy-state.mjs,serve.mjs} ~/.local/share/metr0niks-web/deploy/bin/ && cp tools/web/systemd/* ~/.config/systemd/user/ && systemctl --user daemon-reload && systemctl --user enable --now metr0niks-web metr0niks-dashboard metr0niks-autodeploy.timer`. To keep them running after logout: `loginctl enable-linger $USER` (may ask for sudo).

**Check:** `systemctl --user status metr0niks-autodeploy.timer` (next run), `journalctl --user -u metr0niks-autodeploy -n 50`, `cat ~/.local/share/metr0niks-web/deploy/state.json`, `tail ~/.local/share/metr0niks-web/deploy/deploy.log`, `curl -s http://127.0.0.1:8377/version`.

**Force a build now:** `systemctl --user start metr0niks-autodeploy.service` (a no-op when the commit is already deployed or nothing under the Unity folders changed; to rebuild anyway, delete `state.json`).

**Roll back:** pick an older release and repoint the link, no restart needed (the server reads through the link):
`cd ~/.local/share/metr0niks-web/deploy && ls releases && ln -s releases/<name> current.new && mv -T current.new current`.
The next timer run will build again only when main has a newer Unity change than `state.json`'s commit; to pin the rollback, `systemctl --user stop metr0niks-autodeploy.timer`.

## serve.mjs API

All POST bodies are JSON; the server adds `received`, never lets a client choose a path (ids are made here, the build id is reduced to `[A-Za-z0-9.-]`).

- `POST /api/event` (4 KB): one usage event (`event` = `session_start`, `raid_start`, `raid_end`; `build`, `uid`, `surface`, `level`, `raidSeed`, `kind`, `outcome`, `seconds`) appended to `events/<date>.ndjson`.
- `POST /api/raid` (1 MB): one raid's telemetry to `raids/<build>/<id>.json`: `district {w,d,cell}` metres, `tracks` (one array per mech, `[t,x,z,...]` with x and z in decimetres at 1 Hz), `grid` (`[col,row,enemy-seconds]`, 4 m cells), `events` (`{t,e,x,z,a,b}`, metres; `e` is kill, down, lost, crate, pod, scrap, revive, extracted, ...).
- `POST /api/feedback` (6 MB): `text` (cut to 500), `box {x,y,w,h}` (0..1 of the image, origin top left), `system`, `level`, seeds, `tick`, `mech {x,z}` `logs` (the session log: scrubbed of home folders, emails and secrets, capped at 200 KB, written to `logs.txt` and kept out of `report.json`) and `shot` (PNG base64) to `feedback/<id>/{report.json,shot.png,logs.txt}`; `status` starts at `new`.

**Page events** (sent by the template before Unity loads, same-origin `fetch` with `keepalive`, every event carries `sid`, `build` from `/version` and `surface: "web"`): `page_view` (`ref` = referrer host only, never a path or query; `screen` small under 1024 px, medium under 1600, else large; `supported`), `load_start`, `load_25`, `load_50`, `load_75`, `load_done` (`ms` since the page started), `load_error` (`message` cut to 120), `page_hidden_before_load` (the tab was hidden or closed while loading; `ms`, `progress`). `sid` is random per visit in `sessionStorage`: no cookies, no fingerprint. A phone or a browser without WebGL 2 gets `page_view` with `supported: false` and the message, and loads nothing.

## Landing page (kr0.space; local server off since 2026-11-23)

`GET /` on `kr0.space` or `www.kr0.space` (or `HL_WEB_LANDING_HOSTS`) returns `landing.html` from beside serve.mjs: the wordmark, Play in browser (`https://play.kr0.space/`) and the itch page. Every other path and host is the build, so the page borrows `/TemplateData/` font and key art and shows `/version`. autodeploy copies `landing.html` into `deploy/bin` with the server. All three hostnames route through the one tunnel to `http://localhost:8377`.

## Data folder

`HL_WEB_DATA`, default `~/.local/share/metr0niks-web` (outside the repo): `events/`, `raids/<build>/`, `feedback/<id>/`. Every post carries a `surface` (where the game ran: `web` by default; a lab or desktop build sets its own), so feedback from every surface lands in the same folder and the dashboard filters by it.

## Dashboard (local only)

Look: the Metr0niks look (ink, cream panels, hot pink, halftone, the display font served from the template's `TemplateData/Bangers-Regular.ttf`, the one copy). Tabs (arrow keys move between them): Usage (the **load funnel** first: visits, load started, loaded, game session, raid started, raid ended as bars with counts and drop-off, median load time, the count of visitors who left before the load finished, load errors, phones; also by day and by build. The page steps count distinct `sid`; the game steps count distinct `uid` on the web surface, because the game cannot see `sid`. The maths is `loadFunnel` in `dashboard.mjs`, tested in `tests/web/dashboard-check.mjs`), then sessions, unique guests, raids started and finished, outcomes, raids per level, median raid seconds, per day, build and surface), Heat maps (build, level, layer: players, enemies, pickups, kills, deaths; drawn top-down from the district size, with the number of raids behind it), Feedback, three views that refresh every 8 s while open: **Inbox** (newest first, screenshot with the box over it, text, level and tick, system, a status select: new, triaged, planned, fixed, wontfix), **Triage** (the summary, themes, severity, suggested routing and "not triaged" reports, from `feedback/triage.json` in the repo, which Claude rewrites when asked to triage new feedback; the ids are the feedback folder names) and **Board** (kr0's calls: Put on board, Later, Drop, Ask me, with a note, saved in `<data>/triage-decisions.json`, plus a Copy as BOARD rows button and `/api/board.md`; Claude reads that file to update `BOARD.md`), Raids (each with a link to its heat map).

**It binds 127.0.0.1 only** and refuses to start with `--host` or `HL_DASH_HOST` set to anything else; it rejects requests whose Host header is not `127.0.0.1` or `localhost`. It is read-only on the data folder except the status field in `feedback/<id>/report.json`. The tunnel must never point at 8378. Port: `HL_DASH_PORT` (default 8378).

## feedback:pull

`npm run feedback:pull [-- --dry-run]` copies every item with status `new` to `feedback/human/web/<id>/` (`report.md` with Game, Scene, Kind, Marked, text, level, build and surface; Tick, Seeds, Mech and Box, read from the top of an old Hardlight report or from a modal report's context when it has them; the scene's Context as a JSON block and system, a relative link to `shot.png`, and a Logs section with a link to `logs.txt`, its size and its error lines; the PNG and the log are copied), then sets the source status to `pulled`. It never overwrites an existing folder (the item is skipped and stays `new`). This is how Claude triages feedback from every surface: run it, read the new folders, record verdicts as human feedback.

## feedback:push and feedback:route

Feedback lands only on kr0-linux (the data folder is never served), so cloud threads cannot pull it. `feedback-push.sh`, run by `metr0niks-feedback-push.timer` every 15 minutes, runs `feedback:pull` in its own clone (`~/Developer/Metr0niks-feedback`) and pushes any new reports to main ("Feedback: push N new player report(s)"). A failed push keeps the local commit and retries next run (rebase, never reset), because pull has already marked the reports `pulled`.

**Install** (once, on kr0-linux): `cp tools/web/feedback-push.sh ~/.local/share/metr0niks-web/deploy/bin/ && cp tools/web/systemd/metr0niks-feedback-push.* ~/.config/systemd/user/ && systemctl --user daemon-reload && systemctl --user enable --now metr0niks-feedback-push.timer`. Stop: `systemctl --user disable --now metr0niks-feedback-push.timer`. Check: `journalctl --user -u metr0niks-feedback-push -n 20`. All units and how to start and stop them: [tools/SERVICES.md](../SERVICES.md).

`npm run feedback:route [-- --json]` lists reports in `feedback/human/web/<id>/` that no triage has routed yet (state in `feedback/human/web/routed.json`), each as `[game/scene, build, level] kind -> owner`. Owners come from `feedback/routes.json` (`{ "routes": [ { "game", "scene"?, "thread", "title" } ] }`, the same file the Review Desk reads): a route naming the report's game and scene wins over the game's own route, no match goes to the coordinator. Reports from the shared feedback modal (`unity/Assets/Feedback`) carry `source {game, scene, build, level, platform}`, `kind`, `marked` and `context`; `surface` is the game id. The "Metr0niks Review Desk submit" scheduled task (fired by the desk's Submit, and twice a day) triages them into `feedback/human/web/<date>-triage.md`, routes them through the coordinator, then records them with `npm run feedback:route -- --mark <date>-triage.md <id>...`.

## Exposure model (public tunnel; the tunnel is off since 2026-11-23)

`serve.mjs` is the only thing a Cloudflare tunnel (`play.kr0.space` to `127.0.0.1:8377`) may reach. It listens on 127.0.0.1 only, so every request comes through the tunnel or from this machine.

**Public:** the files of the build folder (and nothing outside it), `GET /healthz` (`200 ok`), and `POST /api/event|raid|feedback`.
**Private, never served:** every `GET /api/*` (404), anything under the data folder (even if it sits inside the build folder), and the dashboard (`dashboard.mjs`, 127.0.0.1:8378, never behind a tunnel). Nothing a client sends chooses a path.

| Limit | Value |
| --- | --- |
| Rate per client per minute (key = `CF-Connecting-IP` if present, else the socket address; the header can only come from the tunnel because the server binds loopback) | event 60, raid 20, feedback 6; over it `429`. In memory, idle clients pruned each minute, hard bound 20000 clients |
| Request body | event 4 KB, raid 1 MB, feedback 6 MB; over it `413` |
| Stored record (after cleaning) | event 4 KB, raid 1 MB, feedback `report.json` 32 KB; over it `413`. Unknown top-level keys are kept |
| Cleaning | every string cut to 500 characters, nesting depth 6 (deeper becomes null), 100 keys per object, 20000 items per array |
| Screenshot | PNG signature required (else dropped), at most 4 MB after base64 decode (else `413`) |
| Data folder size | `HL_WEB_MAX_BYTES`, default 5 GB; a running counter seeded by one walk at start; writes over it `507` |
| HTTP server | `requestTimeout` 30 s, `headersTimeout` 10 s, `keepAliveTimeout` 5 s, 50 headers, 16 KB of headers |

Static files carry `Content-Length` (the on-disk size of the `.br`/`.gz` file, on GET and HEAD) so UnityCache does not warn.

**Headers on every response:** `X-Content-Type-Options: nosniff`, `Referrer-Policy: no-referrer`. The HTML page also gets a Content-Security-Policy: same-origin scripts, styles, images, fonts, workers, media; `connect-src` is same-origin plus the Unity Services hosts the online co-op calls (`player-auth`, `lobby`, `relay-allocations`, `qos-discovery`, `cmb`, each `.services.api.unity.com`, found in the Authentication and Multiplayer package sources), the Relay region QoS probes on the one wildcard host `https://*.relay.lgp.unity3d.com` (one `qos.<region>` host per region; the only wildcard in the policy), and the `wss:` scheme, because the Relay WebSocket host comes from the allocation response and is not fixed (no other host wildcards); `'wasm-unsafe-eval'` for the WebGL player; `'unsafe-inline'` for scripts and styles because the Unity template's `index.html` has one inline `<script>` block (no nonce or hash, since the template changes per build); `data:` and `blob:` where the loader needs them; no objects, no `<base>`, no forms.

**CORS:** none by default (same-origin only). A browser POST whose `Origin` is neither the page's own host (`Host` or `X-Forwarded-Host`) nor listed gets `403`. `HL_WEB_ORIGINS` (comma separated, exact origins, default none) lets those origins use `OPTIONS` and `POST` with `Access-Control-Allow-Origin`. Desktop surfaces send no `Origin`, so they work without it.

**Env vars:** `HL_WEB_DATA` (data folder), `HL_WEB_MAX_BYTES` (cap), `HL_WEB_ORIGINS` (CORS list). The rate limits are fixed in code (`create(root, data, { rates, maxBytes, origins })` overrides them in tests).

## Minimaps under the heat maps

The Heat maps tab (and a thumbnail on each Raids row) draws the district the heat was recorded on: `tools/web/minimaps/<kind>-L<level>-S<seed>.json`, picked from the raid files' `kind`, `level` and `districtSeed` (`pickMinimap` in `tools/web/minimaps/view.mjs`). With no file, or raids of mixed kinds or levels, the frame is plain and a note says why. The Undercity does not change with the level, so an uplink level without its own file uses the seed's map.

**Orientation:** x east, z north, drawn with z up, as the game's Netsight map shows it (the old view drew z down and mirrored the district). The mech route starts at the green dot; cyan dashes are the route, the pink circle is the extraction zone, buildings are lighter with height, streets are dark, raised plaza floors a mid tone.

**Generating the files** (Unity Editor batch, closes itself; needs no scene): `unity -batchmode -nographics -quit -projectPath unity -executeMethod Hardlight.Web.Editor.MinimapExport.Run -dataDir ~/.local/share/metr0niks-web/raids -outDir tools/web/minimaps` (use the Editor binary directly if `unity run` is busy; check `pgrep -af Editor/Unity`; no Editor cap, but leave 16 GB free for the auto deploy). It builds the same `RaidLevel` the game does (`RaidGen.Generate`, or `FoundryGen.Generate` at the raid's alert for Strike and Convoy), reads the voxel grid top-down at 2 m and writes: tallest top per cell (`h`), street colour (`g`), top voxel colour (`t`), route, spawn, extraction zone, marks, and Strike sites, Convoy route and stops. A file is about 120 KB. Maps made: every kind, level and seed found in the raid files, plus the uplink raid at levels 1 to 5 of `HlTune.Seed`. Re-run it when a generator changes, or after a raid of a new kind, level or seed arrives, and commit the JSON.
