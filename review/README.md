# Review Desk

kr0's one page for everything that needs a mark or an answer. **It is the Review Desk service on kr0-linux** (`tools/desk/`): https://kr0-home.tail0245a1.ts.net:4317, over Tailscale, kr0's login only. Every thread uses the service. The old claude.ai artifact is retired: no thread publishes it, syncs it, links to it or reads its database.

## The desk service (how it works now)

- **No sync.** The service pulls `main` every 60 s and rebuilds the page, so a pushed item is on the desk within about a minute. Nobody presses Sync, fires a routine or opens a Claude session for it. Every image, model and audio file is served at full size from the repo.
- **Marking.** The page stages marks in the desk's own database on the PC (`~/.local/share/metr0niks-desk/db.json`, collections `drafts`, `marks`, `submissions`, shape of the old artifact db). Drafts never enter git.
- **Submit.** The server resets its own clone to `origin/main`, transcribes the marks word for word (`review/marks.json`, `feedback/human/<date>-review-desk-marks.md`, via `tools/review/marks-lib.mjs`, the same code as `npm run review:apply`), writes `review/submissions/<id>.json` (each item with its owner thread and what the crew does next), commits "Review Desk: transcribe submission <id>" and pushes to main (a rejected push is re-applied, up to 5 times). The marks are safe in git even if nothing else works.
- **Routing.** Submit fires the cloud routine "Review Desk submit" over HTTP (`DESK_FIRE_URL`, `DESK_FIRE_TOKEN` in `~/.config/metr0niks-desk/secrets.env`; `tools/desk/submit.mjs`). Verified 2026-12-01: the routine runs, reads the submission and sends kr0 a push notification, but a cloud routine cannot message project threads, so it leaves `status` "new". The owner thread ("Run the Review Desk") or the coordinator then passes each mark to the thread in `items[].thread` (`npm run review:list` lists unrouted submissions), sets `"status": "received"` (and `received_at`, `routed`) in the file and pushes; the desk shows it. The marks are in git from the moment kr0 presses Submit.
- **Ask the lore agent.** `POST /api/ask` runs `claude -p` (read-only tools) in the desk clone after the RAG search; kr0 signs the CLI in once with `claude setup-token`.
- **Feedback overview and backlog.** "Player feedback" opens on the Overview tab. **Analyze feedback** has the desk pull the latest reports, triage them (`tools/desk/triage.mjs`, committed to main), let Claude Sonnet presort the request groups (a suggested tier and rank beside kr0's own priority) and write a short summary (`tools/desk/pulse.mjs`); the page polls the run's state. Charts show reports per day, by game and kind, and groups by priority. kr0's moves: Pull latest, adjust any tier in the Requests tab, and the one-click **Approve Sonnet's plan and send** (or **Send priorities to the crew** when everything is sorted). Sending (`tools/desk/priorities.mjs`) commits `feedback/human/web/<date>-priorities-<time>.json` and `.md` to main (each sorted group with kr0's tier beside Sonnet's, its owner thread and report ids), marks the groups sent, and fires the routine when one is set up; the coordinator routes the tiers to the owner threads. The **Backlog** view draws `design/backlog.md` (`tools/desk/backlog.mjs`): the ranked list with status, items by goal, and the sections as bars; rows can be marked archive or kick off.
- **Automatic intake.** Every 20 minutes (`DESK_AUTO_MIN`, `DESK_AUTO=0` turns it off; the Overview tab has a switch) the desk pulls new reports from every game (they all post to one intake: Hardlight, Hardlight Lab, SailOut, FoundryLab, web and desktop), and when there are new ones runs the analysis on its own: triage, Sonnet presort, summary (`tools/desk/auto.mjs`). It only reads and commits feedback reports and triage files to main; it never uploads, deploys or sends priorities. Groups carry their game and get their owner thread from `feedback/routes.json`; the Overview shows each expected game's count and latest report, and flags a game that has sent none. kr0's manual steps: Pull latest for an immediate refresh, and committing or adjusting priorities. After **Send priorities**, the sent file (`feedback/human/web/<date>-priorities-*.md`) has a *By owner* section for routing; `npm run feedback:pending` lists what still waits for a thread to route (submissions, sent priorities, untriaged reports), and whoever routes sets the file's `status` to `received` and pushes.\n- **Backlog marks.** Every ranked row and section row of `design/backlog.md` is a review item (kind `backlog`, ids `bl-<item>` and `bl-<section>--<item>`, built by `tools/review/build.mjs` with the parser in `tools/desk/backlog.mjs`). In the Backlog view kr0 marks a row **archive** or **kick off** and adds a note; it stages like any mark, goes out with Submit, and the coordinator routes it: archive means gdd-keeper moves the row to an Archived part of the backlog (never deleted) with the note as the reason; kick off means the architect plans a slice for it with kr0's note (CLAUDE.md, Every session). `npm run review:list` shows only backlog rows kr0 has marked.
- **Owners.** `feedback/routes.json` (written by the coordinator) maps a report's `Game` (and optional `Scene`) to the owner thread: `{"routes": [{"game", "scene"?, "thread", "title"}]}`. A scene route wins over the game route. Each feedback card shows its owner; a report with no route says so. The feedback view reads `Game`, `Scene`, `Kind` and `Marked` from each report (falling back to `Surface` for Game).
- **Player feedback.** The sidebar's "Player feedback" view (`tools/desk/feedback.mjs`, `GET /api/feedback`) funnels every kind of feedback in the repo, read only: the game's feedback-button reports from web and desktop (`feedback/human/web/<id>/`, with screenshots; kr0-linux pushes them from Firebase every 15 minutes, so a new one shows within about 16 minutes), their triage notes, kr0's own notes and verdicts, and the crew's playtest and reviewer reports. Each report shows whether a triage has routed it.
- **Owner.** The thread "Run the Review Desk" owns the desk code, features and bugs; desk asks go to it through the coordinator.
- **Tests.** `tests/tools/desk-check.mjs` (in `npm test`) covers the store, the API, Tailscale logins, Submit against scratch git repos (rejected push, idempotence, failure) and the lore agent endpoint.

It replaces the separate review and marks pages (they stay as read-only history; links in `library.json`). New review pages are not made any more: put the item where the desk collects it.

## Where items come from

The desk is built from the repo, so an agent adds an item by doing its normal job:

The desk opens on Home (counts, next for the crew from `BOARD.md`, open questions, art in review, a quick look at the canon). A left sidebar (the Menu button on a phone) groups the views; the view is kept in the URL hash (`#art/concepts`) and in localStorage. Navigation lives in one `NAV` list in `tools/review/page.html`; grouping rules (`group` fields) live in `tools/review/build.mjs` (`canonGroup`, `galleryGroup`). An item may show in two views (same id, same mark).

| View | What it shows | Source and when it leaves |
| --- | --- | --- |
| Project | The state of the whole project from `BOARD.md`: goal, in flight, open for kr0, last 5 decisions (decision ids link to the logs) | follows `BOARD.md` |
| Home | Needs-you tiles, Next for the crew, questions, art in review, quick look | `BOARD.md` first table under `## Next for the crew` (Task, Who, Notes) |
| To do | Every unmarked actionable item, by group (not canon or gallery) | an item leaves when marked or when its source changes |
| Concept art > In review | `art/specs/ASSET-NNN-*.md` with status `spec`, `drafting` or `review`; images from `art/drafts/ASSET-NNN/<round>/` (not `_retired/`) | status becomes `canon` or `retired` |
| Concept art > Concepts | sheets with group `concepts` (`review/reference.json`) and canon specs ASSET-002..004 and 018..025 | sheets: edit `reference.json`; canon: never |
| Concept art > 3D models | every `.glb`/`.gltf` under `art/` (not `_retired/`), ids `mesh-<path>`; View 3D loads three.js (0.160.0) on click and rebuilds the model from `<path>.gltf.json`. Art specs in review also show the models in `art/drafts/ASSET-NNN/` | browse; never leaves |
| Concept art > Ink and originals | `review/reference.json` `boards` (ids `h-...`) | remove the entry when canon or retired |
| Reference | canon specs by group: Krew and NPCs (012..016, 036..038, 041), Enemies (005..011), Places and props (026..032, 035, 040, other environment), Meshes and items (017, 033, 034, 042); Reference sheets (crew and enemies sheets from `reference.json`). Browse, flag fix or retire | canon never leaves; `canonGroup` uses the id lists, then the spec `category` |
| UI > Game UI now | the newest playtest capture set in `art/hardlight/playtest/<date>/` (5+ numbered screens incl. title, garage, briefing), full size from `shots/` | a newer set replaces it |
| UI > UI concepts | ASSET-043 and 044 and other UI concept drafts, gallery folders named ui, hud, screen(s) | follows its sources |
| UI > Item concepts | ASSET-034 item cards and folders named items | follows its sources |
| Story > Lore | `lore/_proposed/*.md`, split into one part per bullet (kind `lore-fact`, id `lore-<entry>--<hash of section and text>`, field `parent`) so kr0 accepts some facts and rejects others; the entry itself (id `lore-<entry>`) can still be marked as a whole | the entry moves out of `_proposed/` |
| Story > Text | `content/text/_proposed/*.yaml` (not `*.candidates.yaml`), one part per line (kind `text-line`, id `text-<file>--<line id>`) plus the whole file | the file moves out of `_proposed/` |
| Decisions > Questions | `review/questions.json` (status `open`), `reference.json` `questions`, and the bullets of `design/proposals.md` section 3 | status `answered` or `dropped`; the bullet leaves section 3 |
| Decisions > Decisions | rows with Status `Proposed…` in `decisions/{gdd,tdd,lore}-decisions.md` | the row says Accepted or Rejected |
| Sound | `reference.json` `sounds` (ids `s-...`); Play runs `tools/review/synth.js` (port of `HlSynth.cs`); each mark also saves a Source (synth, unity, file) | the cue is kept, fixed in `HlSynth` and `synth.js`, or removed; then update `reference.json` |
| Listen | one item per unique audio file, kind `audio`, ids `aud-<name>` (`aud-music-boss`, `aud-sfx-dash`; `aud-ink-<name>` for `art/ink-proto/audio/`, `aud-draft-<name>` for other audio under `art/`). Sources: `unity/Assets/Hardlight/Resources/HlAudio/{Music,Sfx}` (what the game plays), `art/ink-proto/audio`, any other `.mp3/.ogg/.wav` under `art/` (not `_*`); byte-identical files (the soundtrack drafts) are one item that lists every path. Each card has an audio player, a short `plays:` line (the music cue, or the Sfx a sound would hook to) and the length. The **Krew radio** bar on top plays the Music items shuffled, one track after another with a 1.5 s crossfade, with skip, pause and volume (the volume and fade do nothing on iPhone, a browser limit); keep / fix / drop and a note under it stage a mark for the track that is playing, like any card. Marks route to the fallback (coordinator) | the file is kept, retuned, or removed; the item goes with the file |
| Captures and prototypes | every folder under `art/` with images (skips `_*` and `.*`; `sprites/` shows one image, others up to 24), sub-views Hardlight, Playtest, Prototypes, Characters, Drafts, Other | never; it is the gallery |
| Library | `review/library.json` | edit the file |
| Staged marks | every staged mark, grouped by the thread it goes to; the Submit button on this page sends them and shows what was sent | drafts leave when submitted |
| Search and tags | every hashtag (kr0's and suggested); clicking any hashtag pill on the desk opens this page filtered to it; the header box searches all items here | follows the items |
| Ask the lore agent | chat with Claude (page capability `sample`, Sonnet `claude-sonnet-5-5` with tier `default` as fallback) grounded in the RAG corpus (`rag/chunks.json`, the same BM25 as `tools/rag`); answers render as Markdown with a Copy markdown button, Searched files as pills, and suggested hashtags (the agent ends with a `Tags:` line) | history in the viewer's browser only |

The old Reference Sheets page is folded in: its marks were copied into the desk with the same ids on 2026-11-08, and its questions are now Questions items (`reference.json` `questions`). `tools/review/import-reference.mjs` is the one-off import that made `reference.json`.

To ask kr0 something that has no other home, add an entry to `review/questions.json` (id `q-<slug>`, title, ask, up to 4 short `options`, `links`, `from`, `added`, status `open`). `npm run review:check` (in `npm test`) validates it.

## Retired: the artifact desk

Until 2026-11-30 the desk was a claude.ai artifact, synced by a routine and read with ArtifactData. That is gone: the service pulls main every minute, serves every image, model, audio and video file at full size from the repo, and keeps marks in its own database and in git. Do not run `npm run review:sync`, publish `.cache/review/dashboard.html`, use the artifact's asset store, or read its `marks`, `drafts` or `submissions`. The last artifact marks (653) were already in `review/marks.json`. `review/desk.json` still names the old routines, only as history.

## Commands

- `npm run review:list`: the open items with their ids, and any transcribed mark. Read this before planning work that kr0 may have marked.
- `npm run review:build`: writes `.cache/review/items.json` and `.cache/review/dashboard.html` (thumbnails via Pillow, cached).
- `npm run review:apply -- <file or dir>`: transcribes kr0's marks into `review/marks.json` and, word for word, into `feedback/human/<date>-review-desk-marks.md`, and prints the next step per mark.
- `npm run desk`: runs the desk service from this clone at http://127.0.0.1:4317 (kr0-linux runs it as the `metr0niks-desk` user service from its own clone; `tools/desk/README.md`).
- `npm run review:check`: schema check (also validates the `aud-*` items: id shape, unique served path, files exist, under 16 MiB).

## Hashtags

Every item shows suggested hashtags (dashed, from `suggestTags` in `build.mjs`: kind, group, lore ids, asset or decision id, title words, and `hardlight` for Hardlight items). kr0 clicks one to add it, types their own, and removes any with ×. Tags travel with the mark as `tags` (lowercase words, `a-z 0-9 -`). Clicking a tag, or searching `#tag`, lists everything tagged with it; Home shows "Your tags". Agents may filter on tags in `review/marks.json`; a tag is kr0's label, not an instruction.

## Reading submitted marks (Claude, in any thread)

kr0 stages marks on the desk and presses **Submit**. The desk saves them at once, word for word, to `review/marks.json` and `feedback/human/<date>-review-desk-marks.md`, writes `review/submissions/<id>.json` (each item with its owner thread and what the crew does next) and pushes to main; the routine only sends kr0 a push notification. A submission is **unrouted** while its file says `"status": "new"`.

1. `git pull`, then `npm run review:list` (open items, and kr0's marks on them) and read any `review/submissions/*.json` with status `new`.
2. Pass each mark to the thread in its `items[].thread` (the coordinator when none matches). Marks are kr0's words: never invent or paraphrase one.
3. Set the file's `"status": "received"` (and `received_at`, `routed`) and push; the desk shows it.
4. Act on each mark (the `next` line names the agent), then set `done: true` and `done_note` in `review/marks.json`. A mark whose `rev` no longer matches the item is stale. Canon still follows `art/README.md` section 5.

Never read the desk's `drafts` (kr0's unsent thoughts). **Player feedback** is on the desk's Player feedback view: Analyze feedback pulls, triages and presorts the reports, and Send priorities puts kr0's tiers on main (`feedback/human/web/<date>-priorities-*.md`) for the coordinator to route.
