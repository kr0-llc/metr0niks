# Project Desk M1 review (2026-11-20)

Reviewer: Metr0niks reviewer. Scope: uncommitted tree vs `research/2026-11-16-project-desk-plan.md` M1 and section 8.
Ran: `node tests/tools/desk-check.mjs` (63 checks ok), `node tools/review/build.mjs check` (639 items ok), plus probes of `resolveMedia` on a scratch tree with symlinks and a live server on a random port.

Verdict: do not put this behind the tunnel yet. Fix F1 to F4 first; the rest can follow. Path traversal, symlink escape, the allowlist, the Host check, the JWT core, the artifact build and read-only mode are sound.

## Ranked findings

### F1 High (confirmed): file descriptors leak on every aborted media response
`tools/desk/media.mjs` `sendFile` ends with `fs.createReadStream(...).pipe(res)`. `pipe` does not destroy the source when the client goes away.
Scenario: audio or video seeking, a closed lightbox or a navigation cancels a large file. I fired 100 requests for `art/raid-lab/unity-seed4-street.png` and destroyed each after the first chunk. Fds went from 23 to 123 and stayed there 1.5 s later. With `ulimit -n` at 1024 (systemd default for many setups) about 1000 cancelled loads give EMFILE and the server can no longer open files or listen. Anyone who can reach the tunnel can do this on purpose, and an Access-authenticated page does it by itself over time.
Fix: `stream.pipeline(fs.createReadStream(...), res, () => {})`, or `res.on('close', () => rs.destroy())`. Add a test that aborts N requests and checks `/proc/self/fd`.

### F2 High (config, fail-open): Access is optional and silent
`accessFromEnv` returns null when both vars are unset, and `main()` accepts `DESK_HOSTS` (the public tunnel hostname) with no Access. A missing or misnamed `secrets.env` line, or the `EnvironmentFile=-` in the unit (the leading `-` ignores a missing file), leaves a public hostname serving the whole repo with no token. The Host check does not help, because the tunnel hostname is then allowed.
Fix: if `DESK_HOSTS` is non-empty or any non-loopback host is accepted, refuse to start without a verifier (exit 2). Add an explicit `DESK_ACCESS=off` for the localhost-only case. The same goes for an empty `DESK_ACCESS_EMAILS`, which already throws (good).

### F3 Medium (crash and restart loop): `fs.watch` has no `error` listener
`server.mjs` creates `fs.watch(p, { recursive: true }, ...)` for `art/`, `lore/` and others. The try/catch covers only synchronous creation. A later watcher error (inotify limit ENOSPC when `art/` grows, a directory removed during a pull) is an unhandled `'error'` event and kills the process. `Restart=always` then loops on the same fault. Also, `art/` is large, so recursive inotify may exhaust `fs.inotify.max_user_watches` on a real clone.
Fix: `w.on('error', e => { log(...); w.close(); })` and rely on the pull loop's `markDirty` as the fallback. Consider watching nothing and only polling `git rev-parse HEAD` (the clone never holds local edits, so the pull loop is the only change source).

### F4 Medium: Access certs fetch is unbounded and can lock everyone out
`access.mjs` `keyFor`:
- `fetch(certsUrl)` has no timeout. A hung certs endpoint hangs every request.
- No single flight and no failure throttle. With `cache === null` (first start, certs fetch failing) every request with a well-formed token calls `fetch` again; `lastRefetch` is only used for the unknown-kid branch. Also, once the cache is older than an hour, `!fresh` refetches on every request until a fetch succeeds.
- No stale-if-error. If the refresh fails after the hour, `getKeys()` throws, `cache` is kept but unused, and the user gets 403 although the old keys would verify. Cloudflare's certs endpoint blips, so this is a plausible lockout.
- Unauthenticated callers can only trigger a fetch with a token whose header and payload parse as JSON with `alg: RS256`; cheap to forge, so the amplification is real.
Fix: `fetch(certsUrl, { signal: AbortSignal.timeout(5000) })`, one shared in-flight promise, stamp `lastRefetch` on failure too (min 30 s), and on failure fall back to the stale cache. The signature, `alg`, `aud`, `iss`, `exp`, `nbf` and `email` logic itself is correct: HS256, `none` and a missing kid are rejected; a non-array `aud` is handled; a missing `email` is rejected (so service tokens are refused, as intended).

### F5 Medium: the page CSP does not stop injected script, and M2 will make that matter
`PAGE_CSP` allows `script-src 'unsafe-inline'`. I found no current XSS: `page.html` builds DOM with `el()`, I found no `innerHTML`, markdown links are `https?:` or prefixed with the GitHub base (so `javascript:` becomes a relative URL), and the data JSON escapes `<`. In M1 an injection could only read allowlisted GETs. But the moment M2 adds write endpoints, repo text (agent-written) plus `unsafe-inline` has no second line of defence. three.js comes from jsdelivr without SRI (version pinned at 0.160.0).
Fix: when M2 lands, hash or nonce the one inline script and style (the server already templates the page), drop `unsafe-inline`, and vendor three.js or add integrity. For now, note it in the plan's risks.

### F6 Medium: served HTML and SVG get a permissive sandbox CSP
`sendFile` uses `sandbox allow-scripts; default-src * data: blob: 'unsafe-inline'`. Without `allow-same-origin` the document cannot read the desk's origin, and `Cross-Origin-Resource-Policy: same-origin` blocks cross-origin reads, so it cannot steal data from the desk. But it can run scripts and talk to any host. SVG never needs scripts here (it renders in `<img>`).
Fix: for SVG use `default-src 'none'; style-src 'unsafe-inline'; img-src data:; sandbox`; for HTML drop `connect-src *` (`connect-src 'none'`). Add `Content-Disposition: attachment` for `.html` if no flow needs it inline. PDF is served inline with no CSP; add `sandbox` or force download.

### F7 Medium: allowlist is by folder, not by file type or git tracking
The path code is right (decode first, then reject `..`, empty, `.`-prefixed segments, `\`, NUL; realpath then re-check against the allowlist and the root). I probed: `art/%2e%2e/..`, `..%2f`, symlinks to `.git/config`, `/etc/passwd`, `.env`, a symlink inside `HlAudio` to a sibling `Other/` folder and to `.env`, a symlink up to the root, and `HlAudioX/`. All gave 403 or 404 as intended; a symlink from `art/` to `lore/` or `BOARD.md` is allowed because the target is itself allowed (correct). But anything on disk under an allowed folder is served, whatever its extension, including untracked or git-ignored files and unknown extensions as `application/octet-stream`. `review/` holds `desk.json` with scheduled-task ids; `feedback/` and `art/` are free-form folders where an agent can drop a `*.key`, `*.pem`, `*.log` or `token.txt`.
Fix: serve only extensions in `TYPES` (deny the rest), and optionally only files `git ls-files` knows (cached per pull). Keep `review/desk.json` out, or strip it. This matters more once the clone is reachable from the internet.

### F8 Low-Medium: thumbnail workers: no job timeout, no respawn, unbounded queue
- `?w=` is restricted to `THUMB_WIDTHS`, so arbitrary-width spawning is not possible; workers are fixed at 2 (good). Pillow's `MAX_IMAGE_PIXELS` is 400M; a RGBA 400 MP decode is about 1.6 GB per worker.
- A worker that hangs on a corrupt image never times out; that request and the queue behind it hang forever.
- When both workers die, `fmt` becomes `'none'` permanently, and the server serves the full original as the "thumbnail" (a 4K PNG per card) until restart. No respawn.
- The queue is unbounded, though bounded in practice by distinct file times three widths.
Fix: per-job timeout (kill and respawn the worker), respawn on exit with backoff, cap the queue (reject over N with the original as fallback).

### F9 Low: pull loop
`startPullLoop` is functionally fine (single flight, 50 s timeout, errors logged, `markDirty` on HEAD change). Gaps: no `GIT_TERMINAL_PROMPT=0` or `GIT_ASKPASS=true` (a credentials prompt just waits for the timeout); a non-fast-forward or dirty clone fails every 60 s forever with one log line and no banner (the page still shows the old commit, so it silently goes stale); `git pull` runs the clone's own hooks. After a pull that changes `tools/desk/` the old code keeps running (plan section 9 self-update is not in M1, so just document it).
Fix: set the env, show "last pull failed" in `/healthz` and the page footer, and consider `git fetch` plus `git merge --ff-only` so hooks do not run.

### F10 Low: `/healthz` is outside the Access check
It returns the commit, item count, build times and thumbnail format to anyone who can reach the port. Cloudflare Access sits in front, so this only matters if a bypass policy is added for health checks. Fix: either keep it, and say so in the README, or return only `{ok:true}` unauthenticated.

### F11 Low: rebuild blocks the event loop
`buildData` is synchronous (`readFileSync`, `execFileSync git`, and a one-time `ffprobe` per new audio file in `durations`). Measured here: 9 to 111 ms warm. The first build after a fresh clone or new audio probes every file synchronously and stalls requests for seconds. `REBUILD_MIN_MS` (10 s) bounds the repeat rate. Acceptable for M1; move to a worker thread if builds exceed about 500 ms.

## Checked and fine
- Host check: exact match on lowercased host with the port stripped; empty or missing Host gives 421; runs before everything, including `/healthz`.
- Method guard: only GET and HEAD; everything else 405 before Access. Read-only holds: the server writes only `.cache/desk/thumbs` (git-ignored, unwatched); `collect()` writes only `.cache/review/audio-dur.json`. No route reaches `marks.json`, submissions or `feedback/human`.
- Range: single range only; multi-range and malformed give 416; `bytes=-0`, `5-2`, start beyond size give 416; a huge range streams (no buffering). Weak ETag and Last-Modified conditionals work; an `If-Range` date is ignored (full 200, safe).
- Artifact build: `collect()` keeps `caps = true` by default; `rev` hashes the capped list in both modes, so item ids and revs match between the desk and the artifact; the `build()` data keeps `commit`, `project`, `threads`, `board`, `kinds`, `library` through `deskMeta` and `renderPage` (same `<` escaping). The artifact data gains no `mode` or `readonly`, so `page.html` takes the artifact path (`SERVER` false, `RO` false). The `process.argv[1]` guard fix is correct.
- JWT: header and payload parse errors throw before any network call; the `kid` lookup uses a Map keyed by string, so no prototype tricks; `exp` and `nbf` have a 60 s leeway.
