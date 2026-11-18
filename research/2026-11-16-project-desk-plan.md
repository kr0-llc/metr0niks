# Project Desk: plan to replace the Review Desk artifact (2026-11-16)

Architect plan for kr0's goal: one web app on kr0's Ubuntu PC, beside the repo, reached through Cloudflare Tunnel and Cloudflare Access with kr0's Google login. It replaces the claude.ai Review Desk artifact (16 MB page cap, 220 px thumbnails, image caps) and becomes kr0's dashboard for the whole project. Tooling only: no GDD or TDD rule change. "Critic #n" below refers to `feedback/synthetic/critic/2026-11-16-review-desk-tool-critique.md`.

## 1. Decisions

- **Folder:** `tools/desk/` (server, client, its own `package.json`); the root `npm test` stays dependency-free.
- **Stack:** Node 24 LTS, `node:http` with a small router, built-in `node:sqlite`, recursive `fs.watch`. Client: Preact and htm as vendored ES modules (no build step), three.js and markdown-it served locally. Thumbnails: `sharp` (WebP). Four runtime dependencies.
- **Git stays the source of truth for submitted marks.** Threads keep reading `review/marks.json` and `feedback/human/*-review-desk-marks.md`. SQLite holds only drafts (kr0's unsent marks), Ask history, the notify queue and caches.
- **The desk transcribes; the cloud run only routes.** Submit writes the marks, the verbatim transcript and `review/submissions/<id>.json`, pushes to main, then fires the scheduled task. Marks are safe in git even if every ping fails.
- **Its own clone.** The desk serves and commits from `/home/kr0/Developer/Metr0niks-desk`, tracking `origin/main`. It never touches kr0's working checkout (Unity Editor, worktrees, uncommitted work).

## 2. Architecture

```
browser -> Cloudflare Access (kr0's email only) -> Tunnel -> cloudflared on the PC
  -> 127.0.0.1:4317 desk server (systemd user service)
       reads:  desk clone (origin/main, pulled every 60 s) + file watcher
       writes: SQLite (~/.local/share/metr0niks-desk/desk.db)
               desk clone: review/marks.json, review/submissions/, feedback/human/ -> push main
       calls:  POST /v1/claude_code/routines/{trig}/fire ; claude -p (lore agent)
```

The server imports `collect()`, `KINDS`, `suggestTags` and `ownerOf` from `tools/review/build.mjs` (already exported), so item ids and `rev` stay identical. The logic of `apply.mjs` moves to a shared `tools/review/marks-lib.mjs`; `apply.mjs` stays as a CLI over it. Endpoints: items, rendered documents, `/media/<path>?w=` (originals, or WebP thumbnails at 320, 640 or 1280 px, with ETag and Range for audio and video), drafts (PUT, DELETE), submit, ask (streamed) and an SSE event stream.

**Mark model.** `review/marks.json` keeps today's fields (`mark`, `note`, `keep`, `tags`, `parent`, `submission`, `rev`, `at`, `done`, `done_note`) and adds `title` (stored at mark time, so no more "(item gone)"), `kind`, `round` (the newest art round kr0 saw), `keep` as full paths, `pins`, `asks` and `later_until`. Every submitted mark is also appended to `review/marks-log.jsonl`, so history is never overwritten (critic weakness 2). `review:check` validates the new fields. Drafts never enter git, which keeps "never read drafts" true by construction.

## 3. Data flow

1. **Repo to app.** Every 60 s the clone fetches and fast-forwards (it never holds local edits). The watcher invalidates the item cache and sends an SSE event; the client patches only changed cards. After each pull the server re-reads `marks.json`, so threads' `done_note`s appear.
2. **Marks to repo.** Drafts save to SQLite (700 ms debounce). Submit runs one SQLite transaction (drafts to `submitted`, a submission row), then the git step: reset the clone to `origin/main`, apply the submission, append transcript and log, write `review/submissions/<id>.json` (status `new`, each item with `thread` and `owner`), commit, push. A rejected push repeats fetch, reset and re-apply (apply is idempotent), up to 5 times. Drafts are deleted only after the push; until then the desk shows "saved, not pushed" with Retry. This removes the phantom-submission bug (critic weakness 5).
3. **Repo to threads.** The fired run reads the submission on main, messages each owner thread, sets `status: received` with `received_at`, `routed` and `next`, and pushes. `npm run review:list` also prints unrouted submissions, so the next thread that plans sees them.
4. **Threads asking for marks.** As today, a thread puts its item where the desk collects it. New: a `review/threads.json` row may carry `ask` and `since`, shown as "Asked by <thread>" at the top of To do. kr0 sees each mark's route before Submit (critic #9).

## 4. Notify chain, tested first

**T1, before any code.** From the PC, POST the fire endpoint for `trig_01FCr2gEoY3B1sKQRT5rurnS` with the token, `anthropic-version: 2023-06-01` and `{"text": "TEST: reply 'fire ok' and change nothing."}`. Pass if the session is a Metr0niks project thread with the thread tools. Record the result here.

1. **Primary: HTTP fire** after the push, text: "Review Desk submission <id>, commit <sha>, <n> marks. Read review/submissions/<id>.json on main." The rewritten stored prompt treats the payload as an untrusted pointer, reads every submission with status `new` on main, and stops if one is already `received`, so duplicate runs are harmless (the API has no idempotency). The server never retries after a timeout (the fire may have landed), retries a refused connection or 5xx at most 3 times, and merges submissions within 2 minutes into one fire to stay under 30 an hour.
2. **Fallback A** if T1 starts a session outside the project: the server opens a GitHub issue labelled `review-desk-submit` (fine-grained token, issues write on this repo only) and a project task with that GitHub trigger runs the same prompt. Tested the same way (T2).
3. **Fallback B, one tap:** the frozen artifact desk keeps its Ping Claude button (`fire_trigger` through the connector, which works today); the run finds the submission in git.
4. **Always:** marks are in git and `review:list` shows unrouted submissions.

Rejected: an hourly scheduled scan (a new thread every hour). Deferred: `claude -p --cloud <session>` to message owner threads from the PC (only if T1 and T2 both fail).

## 5. Feature parity checklist (all rows pass at the end of M2)

| Current desk | Project Desk |
| --- | --- |
| Items from the repo: art in review, canon, sheets, boards, lore and per-fact parts, text and per-line parts, decisions, questions (three sources), sounds, galleries, meshes, library | Same `collect()`, ids and `rev` |
| Home: tiles, Next for the crew, questions, art in review, quick look | Same, plus Asked by threads and Done today |
| Project page from four BOARD.md sections, decision ids link to logs | Whole BOARD.md; decision ids open the row in the desk |
| To do by group, Only unmarked | Same, plus keyboard triage (M3) |
| Concept art in review by round; Concepts; Ink and originals; Reference groups | Same groups; every image, every round, full size |
| 3D models via a glTF JSON rebuild | `.glb` served directly, same viewer |
| UI: Game UI now, UI concepts, item concepts | Same rules |
| Story: lore and text, whole and per part | Same |
| Questions (options, See note) and proposed decision rows | Same |
| Sound: synth cues and a Source select | Same, plus `.mp3` playback |
| Gallery with caps (24, 40) | No caps, lazy loading |
| Staged marks by thread, Unstage, Open, Submit, earlier submissions with status, Ping Claude | Same, plus routing and transcript preview, Retry |
| Hashtags: suggested, typed, removable, pills open search, Your tags | Same; tags in their own field |
| Search box | Server search over items, marks, notes and repo documents |
| Ask the lore agent: RAG, Markdown, Copy, source pills, Tags line | Same, run on the PC; history server-side |
| Lightbox | Pan and zoom on the original, 1:1 on click |
| Stale mark warning (`rev`) | Same, plus "you marked r3; r4 is new" |
| `review:list`, `review:apply`, `review:check` | Kept; `apply` still takes a file |
| View in URL hash and localStorage | Real paths (`/art/concepts`) |

## 6. Critic suggestions, ranked

Adopted:
1. Originals and on-demand thumbnails (#1), M1. No caps, no budget loop, no glTF conversion.
2. One mark model, transactional Submit (#2), M2. Changed: SQLite for drafts and state, git for submitted marks.
3. Complete vocabulary (#3), M2: See note and Later (an optional date brings the item back) on every kind; stars-only and tags-only marks; tags out of the Mark column.
4. Submit preview and audit trail (#9), M2.
5. Server search and server-side Ask history (#10), M2; saved searches M4.
6. Security floor (#11), M1.
7. Keyboard triage and a Done today lane with undo (#7), M3: `j/k`, `1-3`, `n`, `s`, `e`, `/`, `?`.
8. Live updates without redraw (#8), M3: SSE plus keyed Preact components, so the 3D viewer, an Ask stream, focus and scroll survive.
9. Annotations (#5), M3: numbered pins and boxes with captions, normalized coordinates and the image path, transcribed as `[1] shoulder socket (image, x 0.42, y 0.31)`; `npm run review:pins -- <id>` draws them on a copy for agents.
10. Asks checklist (#4), M3: numbered asks inside a mark; threads reply and tick each in `marks.json`.
11. Round stack and compare (#6): 2D side by side, swipe, onion skin and against the canon sheet, with the prior mark and `done_note` beside the new round (M3); 3D compare with synced orbit (M4). "Assembled" renders (`*-assembled.*`) show first.

Rejected, as the critic says: frame-accurate video comments, approval chains, roles, email notifications.

## 7. Lore agent

Picked: **`claude -p` on the PC with kr0's claude.ai login**, `--model sonnet`. No new bill and no API key on the PC; each question spends kr0's plan usage and pays 3 to 8 s of start-up. The Anthropic API (per-token bill, a key in the secrets file) stays a switch, `DESK_ASK=api`. The server runs the real `tools/rag` search, puts the top chunks and today's `ASK_RULES` in the prompt, and runs `claude -p --output-format stream-json --max-turns 6 --allowedTools Read,Grep,Glob` in the desk clone: no Bash, no writes. One question at a time, streamed over SSE.

## 8. Security

- **Two locks.** Access (Google, one Allow policy for kr0's email) in front; the server also verifies every `Cf-Access-Jwt-Assertion` with `node:crypto`: RS256 against the team's keys (cached hourly), `aud`, `iss`, expiry, and `email` equal to kr0's.
- **Localhost only.** Bind 127.0.0.1; no open port; cloudflared dials out.
- **CSRF.** Writes need JSON, a matching `Origin` and `X-Desk: 1`.
- **Read scope.** An allowlist of folders (`art/`, `lore/`, `design/`, `decisions/`, `content/`, `feedback/`, `research/`, `review/`, `tuning-runs/`, `level-concepts/`, plus `BOARD.md`, `INDEX.md`), checked after `realpath`. Never `.git/`, `.env*`, `.mcp.json`, `.claude/`.
- **Write scope.** SQLite, and in the clone only `review/marks.json`, `review/marks-log.jsonl`, `review/submissions/`, `feedback/human/*-review-desk-marks.md`. Item ids must exist and match `^[a-z0-9-]+$`. Markdown renders with HTML off under a strict Content-Security-Policy.
- **Secrets.** `~/.config/metr0niks-desk/secrets.env` (mode 600, outside the repo) via systemd `EnvironmentFile`: fire token, optional GitHub token, Access AUD and team domain. Never sent to the browser or logged. Pushes use a deploy key for this repo only. A 401 on fire shows "fire token rejected".

## 9. Operations

- **Services.** `metr0niks-desk.service` (systemd user unit, `Restart=always`, `loginctl enable-linger`); cloudflared as a system service.
- **Self-update.** When a pull changes `tools/desk/` or `tools/review/`, the server restarts only if `node --check` and its unit tests pass on the new code; otherwise it keeps the old code and shows a banner.
- **Backups.** Nightly `VACUUM INTO`, 14 kept. Submitted marks are in git.
- **Status page.** Last pull and push, the notify queue, the last 20 fires with their sessions, cache size; `/healthz`.
- **PC off.** Cloudflare shows an error; drafts wait in SQLite; the frozen artifact desk is the fallback (question 4).

## 10. Migration

1. kr0 submits or unstages every draft on the old desk before cutover (question 5).
2. A thread exports `marks` and `submissions` with ArtifactData, runs `review:apply` for anything missing from `marks.json`, and writes each old submission as `review/submissions/<id>.json`, status kept.
3. The desk seeds SQLite from `marks.json`. Browser-only Ask history is not migrated.
4. Update `review/README.md`, `review/desk.json` (new URL, `notify.method: "http"`), the crew skill's Review Desk paragraph, `art/README.md` section 5, `INDEX.md`, and the task's stored prompt (kr0 approves).

## 11. Milestones (route: architect, implementer, reviewer, verifier; no Player moment)

- **M0 spikes:** T1; tunnel and Access hello page with the JWT check; Node 24 and `node:sqlite` on the PC.
- **M1 read-only parity, full art:** server, auth, media, browse views, `.glb`, sounds, Project, marks shown from git, systemd, pull loop. Done: every non-writing parity row passes; a 4K draft opens at 1:1.
- **M2 marking, Submit, notify, Ask:** drafts, vocabulary, previews, transactional Submit, fire chain, new prompt, lore agent, migration. Done: whole parity table, one real submission routed end to end, artifact desk frozen.
- **M3 review quality:** keyboard, Done today, pins, asks, 2D compare, SSE.
- **M4 whole-project dashboard:** docs browser (GDD, TDDs, specs, decision logs by status, lore bible with relations, verdicts, reports, research, `tuning-runs/` as tables), commits on main, video, 3D compare, saved searches, phone install.
- **M5:** retire the artifact desk after two weeks with no fallback ping.

## 12. What kr0 does by hand

1. A Cloudflare account and a domain on Cloudflare DNS (question 1).
2. Zero Trust: Google as identity provider (a Google Cloud OAuth client); a self-hosted Access app for `desk.<domain>`, one Allow policy for kr0's email; team domain and AUD tag into the secrets file.
3. Create the tunnel, install cloudflared with its token, route `desk.<domain>` to `http://localhost:4317`.
4. In the task "Metr0niks Review Desk submit": Add another trigger, API, Generate token; paste it into the secrets file. Approve the rewritten prompt.
5. Install Node 24, enable linger, add the deploy key, approve the desk clone.
6. Approve the outward-facing deploy at the end of M1 (CLAUDE.md: ask kr0 first).

## 13. Test plan

- **`npm test`, dependency-free (`tests/tools/desk-check.mjs`):** apply is idempotent, appends the log, stores the title, keeps tags apart, handles See note, Later and stars-only; submission schema; path guard (`../`, symlinks, `.git`, `.env`, encoded paths); JWT with a test key pair (bad signature, wrong `aud`, expired, wrong email, missing); CSRF; route preview equals `ownerOf`.
- **`npm run desk:test`:** thumbnails, Range, SSE, the git loop on two local clones (rejected push re-applied once, no duplicates), Submit killed mid-way (no phantom, drafts kept), fire queue (timeout not retried, 5xx retried, 401 shown), Ask with a stub `claude`.
- **Verifier in a browser through the tunnel:** the parity table on phone and desktop with captures, and one real submission end to end. The reviewer reads the diff cold and checks sections 8 and 9.

## 14. Risks

Unknown fire behaviour (T1 decides; fallbacks plus git). Home upload speed on mobile data (thumbnails first). Auto-updating code on an internet-facing box (self-check, Access). `marks.json` conflicts with threads' done flags (re-apply loop). The PC as a single point of failure (accepted; drafts wait).

## 15. Open questions for kr0

1. **Which hostname?** Recommended: `desk.` on a domain you already have on Cloudflare; if none, a cheap one from Cloudflare Registrar.
2. **Serve `origin/main` or your working checkout?** Recommended: `origin/main` from its own clone, so what you mark is what threads see; local art shows once pushed.
3. **Lore agent engine?** Recommended: `claude -p` with your claude.ai login; the API key route stays a switch.
4. **The artifact desk after cutover?** Recommended: frozen read-only with its Ping Claude button for two weeks, then retired.
5. **Unsent drafts on the old desk?** Recommended: you submit or unstage them before cutover, so no agent reads them; the alternative is a script that copies them unread.
