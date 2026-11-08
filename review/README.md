# Review Desk

kr0's one page for everything that needs a mark or an answer: https://claude.ai/artifact/6S6MyiRjLNSRHEcPCYNx9i

It replaces the separate review and marks pages (they stay as read-only history; links in `library.json`). New review pages are not made any more: put the item where the desk collects it.

## Where items come from

The desk is built from the repo, so an agent adds an item by doing its normal job:

| Tab | Source | Leaves the desk when |
| --- | --- | --- |
| Concept art | `art/specs/ASSET-NNN-*.md` with status `spec`, `drafting` or `review`; images from `art/drafts/ASSET-NNN/<round>/` (not `_retired/`) | status becomes `canon` or `retired` |
| Lore | `lore/_proposed/*.md` | the entry moves out of `_proposed/` |
| Text | `content/text/_proposed/*.yaml` (not `*.candidates.yaml`; the critic keeps 3 first) | the file moves out of `_proposed/` |
| Decisions | rows with Status `Proposed…` in `decisions/{gdd,tdd,lore}-decisions.md` | the row says Accepted or Rejected |
| Questions | `review/questions.json` (status `open`) and the bullets of `design/proposals.md` section 3, Open calls | status `answered` or `dropped`; the bullet leaves section 3 |
| Canon | art specs with status `canon` (browse, flag fix or retire) | never; it is the canon gallery |
| Reference sheets | `review/reference.json` `sheets` (the crew, enemy, level and concept sheets, ids like `012`, `c020`; images are the asset's canon files) | kr0 marks it; edit or remove the entry in `reference.json` when the sheet is retired |
| Ink and originals | `review/reference.json` `boards` (ids `h-...`; images from `art/`) | kr0 marks it; remove the entry when the board is canon or retired |
| Sounds | `review/reference.json` `sounds` (ids `s-...`, 60 cues); Play runs the synth in `tools/review/synth.js` (port of `HlSynth.cs`); each mark also saves a Source (synth, unity, file) | the cue is kept, fixed in `HlSynth` and `synth.js`, or removed; then update `reference.json` |
| All art | every folder under `art/` with images (skips `_*` and `.*`; `sprites/` folders show one image; others up to 24). Browse, flag fix or retire | never; it is the gallery |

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
