# Review Desk

kr0's one page for everything that needs a mark or an answer: https://claude.ai/artifact/6S6MyiRjLNSRHEcPCYNx9i

It replaces the separate review and marks pages (they stay as read-only history; links in `library.json`). New review pages are not made any more: put the item where the desk collects it.

## Where items come from

The desk is built from the repo, so an agent adds an item by doing its normal job:

The desk opens on Home (counts, next for the crew from `BOARD.md`, open questions, art in review, a quick look at the canon). A left sidebar (the Menu button on a phone) groups the views; the view is kept in the URL hash (`#art/concepts`) and in localStorage. Navigation lives in one `NAV` list in `tools/review/page.html`; grouping rules (`group` fields) live in `tools/review/build.mjs` (`canonGroup`, `galleryGroup`). An item may show in two views (same id, same mark).

| View | What it shows | Source and when it leaves |
| --- | --- | --- |
| Home | Needs-you tiles, Next for the crew, questions, art in review, quick look | `BOARD.md` first table under `## Next for the crew` (Task, Who, Notes) |
| To do | Every unmarked actionable item, by group (not canon or gallery) | an item leaves when marked or when its source changes |
| Concept art > In review | `art/specs/ASSET-NNN-*.md` with status `spec`, `drafting` or `review`; images from `art/drafts/ASSET-NNN/<round>/` (not `_retired/`) | status becomes `canon` or `retired` |
| Concept art > Concepts | sheets with group `concepts` (`review/reference.json`) and canon specs ASSET-002..004 and 018..025 | sheets: edit `reference.json`; canon: never |
| Concept art > Ink and originals | `review/reference.json` `boards` (ids `h-...`) | remove the entry when canon or retired |
| Reference | canon specs by group: Krew and NPCs (012..016, 036..038, 041), Enemies (005..011), Places and props (026..032, 035, 040, other environment), Meshes and items (017, 033, 034, 042); Reference sheets (crew and enemies sheets from `reference.json`). Browse, flag fix or retire | canon never leaves; `canonGroup` uses the id lists, then the spec `category` |
| UI | ASSET-034 canon item cards, ASSET-043 and 044 drafts, gallery folders named ui, garage, hud, screen(s) or items | follows its sources |
| Story > Lore | `lore/_proposed/*.md` | the entry moves out of `_proposed/` |
| Story > Text | `content/text/_proposed/*.yaml` (not `*.candidates.yaml`) | the file moves out of `_proposed/` |
| Decisions > Questions | `review/questions.json` (status `open`), `reference.json` `questions`, and the bullets of `design/proposals.md` section 3 | status `answered` or `dropped`; the bullet leaves section 3 |
| Decisions > Decisions | rows with Status `Proposed…` in `decisions/{gdd,tdd,lore}-decisions.md` | the row says Accepted or Rejected |
| Sound | `reference.json` `sounds` (ids `s-...`); Play runs `tools/review/synth.js` (port of `HlSynth.cs`); each mark also saves a Source (synth, unity, file) | the cue is kept, fixed in `HlSynth` and `synth.js`, or removed; then update `reference.json` |
| Captures and prototypes | every folder under `art/` with images (skips `_*` and `.*`; `sprites/` shows one image, others up to 24), sub-views Hardlight, Playtest, Prototypes, Characters, Drafts, Other | never; it is the gallery |
| Library | `review/library.json` | edit the file |

The old Reference Sheets page is folded in: its marks were copied into the desk with the same ids on 2026-11-08, and its questions are now Questions items (`reference.json` `questions`). `tools/review/import-reference.mjs` is the one-off import that made `reference.json`.

To ask kr0 something that has no other home, add an entry to `review/questions.json` (id `q-<slug>`, title, ask, up to 4 short `options`, `links`, `from`, `added`, status `open`). `npm run review:check` (in `npm test`) validates it.

## Commands

- `npm run review:list`: the open items with their ids, and any transcribed mark. Read this before planning work that kr0 may have marked.
- `npm run review:build`: writes `.cache/review/items.json` and `.cache/review/dashboard.html` (thumbnails via Pillow, cached).
- `npm run review:apply -- <file or dir>`: transcribes kr0's marks into `review/marks.json` and, word for word, into `feedback/human/<date>-review-desk-marks.md`, and prints the next step per mark.
- `npm run review:check`: schema check.

## Publishing and reading marks (Claude, in any thread)

1. After changing a source above, `npm run review:build`, then publish `.cache/review/dashboard.html` to the desk's URL with the Artifact tool (`url` set, keep the `db` capability). Same URL every time; marks survive republishes.
2. Read kr0's marks: ArtifactData `list`, collection `marks`, with `out_dir` set; then `npm run review:apply -- <out_dir>`. Doc id = item id. Fields: `mark` (keep|fix|drop, accept|change|reject, ok|fix|retire, or the question's option), `note`, `keep` (starred image paths, art only), `rev` (item version kr0 saw), `at`.
3. Act on each mark (the apply output names the agent), then set `done: true` and `done_note` in `review/marks.json`. A mark whose `rev` no longer matches the item is stale: kr0 saw an older version.

Marks are kr0's words: never invent or paraphrase one, and canon still follows `art/README.md` section 5.
