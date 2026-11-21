# Review Desk

kr0's one page for everything that needs a mark or an answer: https://claude.ai/artifact/6S6MyiRjLNSRHEcPCYNx9i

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

## Sync (how an item reaches kr0)

The desk is a snapshot of `main`, published as an artifact. A thread that only edits the repo has not put anything on the desk: until 2026-11-20 threads did that and stopped, so the desk sat days behind. Now:

- **One step: sync.** After pushing a desk item, fire the scheduled task "Metr0niks Review Desk sync" (`review/desk.json` `sync`: `fire_trigger` with its `trigger_id`, no text). It also runs at 06:47 and 18:47 New York time, and kr0 can press **Sync now** in the desk header. The run pulls main, runs `npm run review:sync`, uploads new images, publishes, and commits `review/assets.json` and `review/published.json`. A thread may run the same steps itself instead.
- **`npm run review:sync`** = build, then print the plan: image upload batches (`.cache/review/upload.json`), the page, and the files to send (`.cache/review/publish-files.json`: new or changed models and audio files, `rag/chunks.json`, the newest capture set).
- **The header shows the commit the desk was built from** and says "may be behind main" after 12 hours.

**Images.** Every review image (art drafts, canon, sheets, boards; everything but the browse-only gallery) is served full size (long side 2400 px, JPEG q88) from the desk's asset store, not squeezed into the page. The build prepares each one once as `.cache/review/up/rd-<sha1 of the file>.jpg`; `review/assets.json` maps that key to the url the upload returned, so an unchanged image is never uploaded twice. After uploading a batch (Artifact publish with `url`, `asset: true`, `file_paths`), record the urls with `npm run review:assets-from-log -- <session transcript .jsonl> > up.json` (or write the `{file, url}` list by hand) and `npm run review:assets -- up.json`, then build again. Images not uploaded yet show as small inline thumbnails. The gallery (about 1,500 images) stays inline at the largest size that fits the 16 MB page. Click any image to open it; click again to zoom to full size; "Open full size" opens the file.

**Audio.** The Listen tab's tracks are served from the same asset store as Opus `.webm` (the store refuses `.mp3`, and assets do not count against the version): the build converts each unique audio file once to `.cache/review/aud-up/aud-<sha1 16>.webm` (ffmpeg), `plan` lists them in `.cache/review/audio-upload.json`, and `review:assets` records them in `review/assets.json` like images. A track not uploaded yet falls back to `audio/<id>.mp3` published with the page, if the version has room.

**Video.** A question may list `videos` (repo paths to `.mp4`, `.webm` or `.gif`; clips listed in `images` are moved there too). The build converts each unique clip once to `.cache/review/vid-up/vid-<sha1 16>.webm` (VP9, Opus when it has sound, at most 1280 px wide, GIFs become silent loops), `plan` lists them in `.cache/review/video-upload.json`, and `review:assets` records them in `review/assets.json` like audio. The card shows a `<video controls loop muted>` above the images; until uploaded it says "Video not on the desk yet". Videos are never inlined.

**Limits.** One artifact version holds at most 256 MiB of files and 16 MiB a file, and one publish sends at most 64 MB. The desk serves smaller copies of the 3D models (repo files untouched): `shrinkGlb` in `build.mjs` re-encodes every texture to at most 1024 px (JPEG q85, PNG when it has alpha), cached in `.cache/review/mesh-shrunk/`; that cuts the served models to about a quarter (297 MB to 72 MB on 2026-11-20). Superseded models are listed in `review/desk.json` `models_retired`: the desk stops showing them and the next sync removes them from the version (`null` in `files`). If `plan` still lists models it cannot serve ("Not served"), retire more there. When the files to send pass 64 MB, `plan` splits them into `publish-files.json` (sent with the page) and `publish-files-2.json`, ... (publish the page again with each); run `published` after the last one. `review/published.json` records which models and audio files the desk serves. Audio is never inlined (the page stays under 16 MB): the build lists each unique file in `.cache/review/audio.json` and `plan` adds it to `publish-files.json` as `audio/<item id>.mp3` (about 13 MB), counted against the version before the models; if it would not fit, `plan` prints "Not served (audio ...)".

## Commands

- `npm run review:list`: the open items with their ids, and any transcribed mark. Read this before planning work that kr0 may have marked.
- `npm run review:build`: writes `.cache/review/items.json` and `.cache/review/dashboard.html` (thumbnails via Pillow, cached).
- `npm run review:apply -- <file or dir>`: transcribes kr0's marks into `review/marks.json` and, word for word, into `feedback/human/<date>-review-desk-marks.md`, and prints the next step per mark.
- `npm run desk`: the Project Desk on kr0's PC (M1, read only): this page served from the repo at http://127.0.0.1:4317 with every image at full size, `.glb` models and the marks in `review/marks.json`; see `tools/desk/README.md`. Same `page.html` and item ids; the artifact desk stays the place to mark until M2.
- `npm run review:check`: schema check (also validates the `aud-*` items: id shape, unique served path, files exist, under 16 MiB).

## Hashtags

Every item shows suggested hashtags (dashed, from `suggestTags` in `build.mjs`: kind, group, lore ids, asset or decision id, title words, and `hardlight` for Hardlight items). kr0 clicks one to add it, types their own, and removes any with ×. Tags travel with the mark as `tags` (lowercase words, `a-z 0-9 -`). Clicking a tag, or searching `#tag`, lists everything tagged with it; Home shows "Your tags". Agents may filter on tags in `review/marks.json`; a tag is kr0's label, not an instruction.

## Submitting and reading marks (Claude, in any thread)

kr0's marks, notes, stars and tags are **staged** first (db collection `drafts`): the item stays on screen with a Staged chip, and the sidebar's Staged marks counts them. The Staged marks page lists them (unstage or open each one, grouped by owner thread); its Submit button moves every draft into `marks` (adding `submission` and `submitted_at`), writes a doc in `submissions` (`at`, `status: new`, `count`, `ids`, `items`, each item with `thread` and `owner`), deletes the drafts and pings Claude.

- **The ping.** The page calls kr0's Claude Code Remote connector (`fire_trigger`, set in `review/desk.json`) to fire the scheduled task "Metr0niks Review Desk submit". The page fires it without text (routines take none); the run reads `submissions` with status `new` itself, transcribes them (steps 2 and 3 below), pushes to main, passes each mark to the thread that asked for it (the item's `thread`, from `review/threads.json`; the coordinator when none matches), and sets the submission `status: received` with `received_at`, `commit`, `routed` and `next` (shown on the Staged marks page). Limits: it works only where the page is open in claude.ai with that connector allowed for the page (claude.ai asks the first time); the result goes in `submissions/<id>.notified` (`sent` or the reason). If it was not sent, the Staged marks page offers "Ping Claude", and any thread that reads the desk picks the submission up anyway. The run transcribes only; acting on marks is the crew's job.
- **Routing.** `review/threads.json` maps item id patterns to the thread that owns them; the build puts `owner` on each item (parts inherit it) and cards say where the mark goes. A thread that starts asking kr0 for marks adds its row. `npm run review:check` validates it.
- **Never read `drafts`.** They are kr0's unsent thoughts. Only `marks` counts, as before, so threads that read `marks` keep working unchanged.

1. After changing a source above, sync (section Sync). Omit `capabilities` when publishing to keep what the desk declares; if they were lost, the full set is: `{"db": {}, "mcp": {"servers": [{"server": "Claude Code Remote", "tools": ["fire_trigger"]}]}, "sample": {}, "assets": {}}`. Same URL every time; marks survive republishes. **3D models:** artifacts do not serve `.glb`, so the build writes each model as the same glTF in JSON form (buffers embedded) to `.cache/review/files/<path>.gltf.json`, and the page loads it from `<path>.gltf.json` next to the page. `.cache/review/models.json` lists `served`, `source` and the model's hash; pass new or changed ones in `files` as `{"<served>": "<source>"}`, at most 64 MB per publish (split across publishes). Also publish `rag/chunks.json` and the `shots/` images from `.cache/review/files/` whenever the corpus or the newest capture set changes. Files left out are kept.
2. Read kr0's marks: ArtifactData `list`, collection `submissions` (status `new` are unhandled), and collection `marks` with `out_dir` set; then `npm run review:apply -- <out_dir>`. Doc id = item id. Fields: `mark` (keep|fix|drop, accept|change|reject, ok|fix|retire, the question's option, or `see-note` when kr0 answered a call or question in the note instead), `note`, `keep` (starred image paths, art only), `tags`, `parent` (for a lore fact or text line), `submission`, `rev` (item version kr0 saw), `at`.
3. Set each handled submission `status: received` (ArtifactData update with `if_version`), so kr0 sees it was read. Act on each mark (the apply output names the agent), then set `done: true` and `done_note` in `review/marks.json`. A mark whose `rev` no longer matches the item is stale: kr0 saw an older version. For a lore entry, combine the fact marks: accepted facts go canon, changed or rejected ones go back to the lore-writer.

Marks are kr0's words: never invent or paraphrase one, and canon still follows `art/README.md` section 5.
