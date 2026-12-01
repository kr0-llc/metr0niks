# Project Desk

The whole Review Desk on kr0's PC at full size: every image of every round (no 10, 24 or 40 caps), originals in the lightbox (zoom and pan, 1:1 on click), `.glb` models loaded directly, every audio file, the Project page, and kr0's submitted marks from `review/marks.json`. Marking, Submit and the lore agent are built (see below). Plan: `research/2026-11-16-project-desk-plan.md` (milestone M1).

## Run

```
npm run desk            # http://127.0.0.1:4317 (bound to 127.0.0.1 only)
npm run desk:test       # thumbnails (Pillow) and the pull loop on two local clones
```

Node 22 or newer, no npm dependencies. Thumbnails need Python 3 with Pillow (`sudo apt install python3-pil`); without it the desk serves the originals. Thumbnails are cached in `.cache/desk/thumbs/` (WebP, or JPEG if Pillow has no WebP); delete the folder to clear them.

## How it works

- `server.mjs` builds the page data with `buildData()` from `tools/review/build.mjs` (same items, ids and `rev` as the artifact desk, so marks line up) and serves `tools/review/page.html` with it. The page is rebuilt when `art/`, `lore/`, `review/`, `design/`, `decisions/`, `content/` or `BOARD.md` change (file watcher) or after a pull, at most every 10 s.
- `/media/<path>` serves repo files read only: `art/`, `lore/`, `design/`, `decisions/`, `content/`, `feedback/`, `research/`, `review/`, `tuning-runs/`, `level-concepts/`, `BOARD.md`, `INDEX.md`, and the game's audio in `unity/Assets/Hardlight/Resources/HlAudio/`. The check runs again after `realpath` (symlinks cannot leave the list); nothing whose name starts with a dot (`.git`, `.env*`, `.mcp.json`, `.claude/`), never `review/desk.json`, and only the file types in `TYPES` in `media.mjs` (images, models, audio, video, text, json, html, pdf; a `.pem`, `.key`, `.log` or extensionless file is refused). Repo HTML renders sandboxed without scripts, SVG gets `default-src 'none'`, PDFs download. ETag, Last-Modified and Range (audio seeks); an aborted download closes its file. `?w=320|640|1280` returns a thumbnail: each job has a 30 s limit, a dead worker respawns with backoff, and a full queue (200) answers 503.
- `/healthz` shows the commit, item count, last build, thumbnails, watchers and the last pull. With Access on, a request without a valid token gets only `{"ok":true}`.
- File watchers that fail (for example the inotify limit, `fs.inotify.max_user_watches`) are logged and re-armed every 30 s; pulls still rebuild the page.
- The pull runs with `GIT_TERMINAL_PROMPT=0`, SSH in batch mode and hooks off. A failing pull shows in `/healthz` (`pull.ok`, `pull.error`) and as a banner on the page.
- GET and HEAD only, except `POST /api/ask` (the lore agent). Requests whose `Host` is not localhost (or listed in `DESK_HOSTS`) are refused.
- `access.mjs`: the Cloudflare Access JWT check (RS256 against the team's keys, `aud`, `iss`, `exp`, email). Off on localhost; it turns on when `DESK_ACCESS_TEAM` and `DESK_ACCESS_AUD` are set (and then needs `DESK_ACCESS_EMAILS`). Keys are fetched one at a time with a 5 s timeout, retried at most every 30 s after a failure, and the last good keys stay in use if a refresh fails. The server refuses to start when `DESK_HOSTS` is set without Access, so the tunnel hostname is never served open.

## On kr0's phone (Tailscale) and the lore agent

kr0, 2026-11-30: the desk replaces the Review Desk artifact as a service on kr0-linux (plan: [Review Desk as one service](https://claude.ai/artifact/VVgbf1gagTRsudR7wkyBdm)). It is reached only from kr0's own devices over Tailscale:

```
tailscale serve --bg --https=4317 http://127.0.0.1:4317      # tailnet only, never Funnel
```

`~/.config/metr0niks-desk/secrets.env` (mode 600) sets `DESK_HOSTS=<this PC>.<tailnet>.ts.net` and `DESK_TAILSCALE_USERS=<kr0's Tailscale login>`. A request for that host must carry an allowed `Tailscale-User-Login` (added by `tailscale serve`); localhost requests pass as before. The server refuses to start with `DESK_HOSTS` and neither Tailscale logins nor Cloudflare Access.

**Ask the lore agent** (`tools/desk/ask.mjs`): the page posts to `POST /api/ask` (same origin only: JSON plus the `X-Desk: ask` header). The server runs the RAG search (`tools/rag`, as `npm run lore:ask`) and then `claude -p --model sonnet --tools Read,Grep,Glob` in the desk's clone, one question at a time, with kr0's Claude login on this PC. If the CLI is not signed in, the page says so: run `claude setup-token` (or `claude`, then `/login`) once as kr0. `DESK_ASK=0` turns it off; `DESK_ASK_MODEL` picks another model.

## Settings (environment)

| Variable | Default | What |
| --- | --- | --- |
| `DESK_PORT` | 4317 | port |
| `DESK_HOST` | 127.0.0.1 | must be loopback; cloudflared dials out, no port is opened |
| `DESK_REPO` | the clone the server runs from | must be that clone (the server reads items from its own repo) |
| `DESK_PULL` | off | `1`: `git pull --ff-only` every 60 s |
| `DESK_HOSTS` | none | extra Host names to answer (the tunnel hostname, later) |
| `DESK_ACCESS_TEAM`, `DESK_ACCESS_AUD`, `DESK_ACCESS_EMAILS` | off | Cloudflare Access (later) |
| `DESK_TAILSCALE_USERS` | off | Tailscale logins allowed for `DESK_HOSTS` |
| `DESK_RUN_URL` | off | the manual routine's claude.ai page; after Submit the page offers a link to it (tap Run now). The routine UI has no API trigger (checked 2026-12-01), so the desk cannot fire it itself |
| `DESK_ASK`, `DESK_ASK_MODEL`, `DESK_CLAUDE_BIN` | on, `sonnet`, `claude` | the lore agent |

## kr0's PC (Ubuntu): install, run, start on boot

The plan gives the desk its own clone, so pulls never touch the working checkout (Unity, worktrees, uncommitted work):

```
cd ~/Developer
git clone git@github.com:kr0-llc/metr0niks.git Metr0niks-desk     # once
cd Metr0niks-desk && npm run desk                                  # try it: http://127.0.0.1:4317
```

To start it on boot as a user service:

```
mkdir -p ~/.config/systemd/user
cp ~/Developer/Metr0niks-desk/tools/desk/metr0niks-desk.service ~/.config/systemd/user/
systemctl --user daemon-reload
systemctl --user enable --now metr0niks-desk
loginctl enable-linger $USER          # keep it running when you are logged out (may ask for sudo)
```

Check it: `systemctl --user status metr0niks-desk`, `journalctl --user -u metr0niks-desk -n 50`, `curl -s http://127.0.0.1:4317/healthz`.

- To serve your working checkout instead (`/home/kr0/Developer/Metr0niks`), change `WorkingDirectory=` in the unit and remove `DESK_PULL=1` (never auto-pull a checkout you work in).
- The unit runs `node` from `PATH`. If Node comes from nvm, put its full path in `ExecStart=` (`which node`).
- The pull runs as you without a terminal. If `journalctl` shows `git pull failed` with a passphrase or auth error, give the clone a read-only deploy key or an HTTPS credential helper.
- Port 4317 is free next to the web server (8377) and dashboard (8378).

## Known for M2

From the M1 review (`feedback/synthetic/2026-11-20-project-desk-m1-review.md`):

- **F5, page CSP:** the page still allows `script-src 'unsafe-inline'` and loads three.js from jsdelivr without SRI. Before M2 adds write endpoints: a nonce or hash for the one inline script and style (the server already templates the page), drop `unsafe-inline`, vendor three.js (or add `integrity`).
- **F11, rebuild blocks the event loop:** `buildData` is synchronous (9 to 110 ms warm; seconds on a fresh clone while `ffprobe` measures new audio). Move it to a worker thread if builds pass about 500 ms.
- Optional from F7: serve only files `git ls-files` knows (cached per pull).
- After a pull that changes `tools/desk/` or `tools/review/`, the old code keeps running until a restart (`systemctl --user restart metr0niks-desk`); self-update is plan section 9.

## Marking and Submit (built 2026-11-30)

Done: drafts, marks and submissions in a JSON store on the PC (`store.mjs`, `/api/db`), Submit to git (`submit.mjs`), the lore agent (`ask.mjs`), Tailscale logins. See review/README.md, "The desk service". Still open: SSE updates (the page polls every 4 s), server search, a nonce CSP.

## M2 and later (plan)

Marking and Submit (drafts in SQLite, transactional Submit, the fire chain), the lore agent on the PC, SSE updates, server search, and Cloudflare Tunnel plus Access in front. See the plan, sections 4, 11 and 13.
