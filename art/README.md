# Metr0niks art workflow

How a piece of art goes from "we need it" to canon. One path for concepts, characters, enemies, props, UI and textures. The `art-director` agent (`.claude/agents/art-director.md`) runs it; anyone can follow it by hand.

```
spec  ->  generate  ->  review page  ->  kr0 marks  ->  canon  or  _retired/
 (1)        (2)            (3)             (4)            (5)
```

## 1. Spec

Every new asset starts as `art/specs/ASSET-NNN-<slug>.md`, copied from `art/specs/_template.md`:

- `lore_ids`: the lore entries it shows. A new name needs a lore entry first (proposed is fine).
- `target`: `concept`, `reference`, `sprite`, `texture`, `mesh`, `ui`, `key-art`.
- `tool` and `credit_budget`: what it may spend. A run stops at the budget.
- `tags` (optional): lowercase words for the RAG, e.g. `[ink, handoff, enemies]`. `canon_tags` (optional): one `"path | tag tag tag"` line per canon file. `npm run art:find` matches and prints them, and `art/CANON.md` lists them.
- **Look:** at most 8 bullets checked against `art/bible.md` (palette, shape language, scale).

Status moves `spec` -> `drafting` -> `review` -> `canon` or `retired`. `npm test` checks every spec (`tests/art/spec-check.mjs`).

## 2. Generate

| Tool | Use for | How |
| --- | --- | --- |
| Scenario MCP (`.mcp.json`) | Characters, mechs, sprites, 3D (`.glb`), anything that must match Tim-o | Team, project and collection ids in `art/characters/tim-o/README.md`. Start with `recommend`, then `model_schema_get` -> `model_run` -> `jobs_wait` -> `asset_download`. First reference image is the canon one. |
| Gemini image models | Fast mood and concept variations, when a key is available | `npm run art:gemini -- --spec ASSET-NNN` (writes to the asset's drafts folder) |
| Unity captures | Boards and in-engine looks | `unity command game_view` (see the `metr0niks-unity` skill) |

Rules for every run:

- Save the prompt as `art/prompts/<asset-id>-r<n>.txt` before running it, and paste it under **Prompt** in the spec.
- Downloads go to `art/drafts/<asset-id>/r<n>/`. Never straight into `canon/` or a `reference.html`.
- Append a row to `art/spend.md` for every Scenario run (`npm test` checks it and the weekly cap, 2,000 CU from 2026-11-07).
- 3D: no mesh spec without kr0-approved 2D reference images (`reference_images` and `reference_approved_by: kr0`). Draft on Meshy first, Tripo only after a Keep. Default image model is Nano Banana 2.1.
- Add a row to the spec's **Runs** table: date, tool and model, Scenario asset ids, credits, one-line result.
- One run is at most 4 images (or one sheet, or one mesh). Re-run from a note, not by spraying variations.
- No words in prompts for the model to draw; signage goes in later from `content/text/`.

## 3. Review page

Each run gets a page kr0 can open on a phone:

- Characters: `art/characters/<name>/reviews/<run>/` (frame player for animation, per CLAUDE.md).
- Everything else: `art/reviews/<asset-id>-r<n>.html`, a contact sheet with the spec's Look bullets as a checklist and a findings list.

The art director self-checks the run against the bible before asking kr0: palette roles, silhouette at game zoom, scale cues, no stray text, no government orange on the crew, natural posture (on reference and turnaround sheets no limb crosses in front of the body; kr0, 2026-11-13). Publish it as an Artifact so kr0 can mark it from anywhere.

## 4. kr0's marks

kr0 marks keep, fix or drop (and stars the images to keep) on the **Review Desk** (`review/README.md`), which lists every spec in `spec`, `drafting` or `review` with its latest drafts. Marks stage on the desk service (kr0-linux) and Submit saves them to `review/marks.json` and `feedback/human/` on main; Claude reads them from the repo (`npm run review:list`). A run's own contact sheet or frame player in `art/reviews/` or `reviews/` is still fine as evidence, but marks go on the desk. No copy-paste pages (kr0, 2026-11-02). Copy the words verbatim into the spec's **kr0's marks** with the date. "Fix" means a new run with the note in the prompt.

## 5. Canon or retired

- **Keep:** move the file into the asset's home (`art/characters/<name>/canon/`, `art/<area>/canon/`), list it under `canon:` in the spec, set `status: canon`. Only now may it go on a `reference.html`.
- **Drop:** move it to `_retired/` next to where it was. Never delete art without kr0's yes.
- Into Unity: meshes via glTFast (installed), textures under `unity/Assets/<area>/Art/`, only from canon.

## Folders

| Path | What |
| --- | --- |
| `art/bible.md` | Style, palette, shape language, scale. Check every prompt against it |
| `art/specs/` | One spec per asset, `ASSET-NNN-<slug>.md` |
| `art/prompts/` | Every prompt sent, by asset and run |
| `art/drafts/<asset-id>/` | Generated, not yet reviewed |
| `art/reviews/` | Review pages for non-character assets |
| `art/characters/<name>/` | Per character: `canon/`, `reviews/`, `reference.html` (canon only) |
| `art/CANON.md` | **Start here.** Generated map of every canon file, by asset and lore id (`npm run index:build`) |
| `art/style/` | `hardlight-ink.md` (the look) and `unit-lore.md` (lore per unit); indexed by the RAG |
| `art/levels/megacity/` | Megacity level concepts: `canon/` and a reference page |
| `art/levels/foundry-belt/` | Foundry Belt district map (ASSET-067): `canon/` |
| `art/hardlight/` | Evidence from the build: captures, playtest shots, `meshes/` (Scenario/Tripo meshes and refs). Not reference art |
| `art/audits/` | Art gap audits: pipeline as it is, coverage matrix, ranked gaps, questions for kr0 (`2026-11-08-art-gap-audit.md`) |

### Older and other folders

Not canon. Use `art/CANON.md` for reference; open these only for history.

| Folder | What it is | Kind |
| --- | --- | --- |
| `ink/canon/`, `pitch/`, `screenshots/`, `ink-proto/`, `board/` | **Originals** (`ink/canon/` is canon, ASSET-040) from the studio: the six ink boards, the pitch boards, ink prototype screenshots, its sprite sheets and audio, and the first pitch art (`board/img/orig-*`) | Original reference |
| `boards-hardlight/` | Hardlight Raid mood boards in three looks (neon, ink, cel), 2026-11-01. The ink ones are the look target | Reference (mood) |
| `concepts/` | Key art for the six game concepts, 2026-11-01 | History |
| `ink-poc/` | Ink look proof of concept in Unity, captures and the Breaker mesh | History |
| `raid-lab/`, `metro-lab/` | Level lab captures (Metro Lab is the one level lab) | Evidence |
| `voxel-boards/`, `city-concepts/`, `prototype/`, `unity-proto/`, `net-poc/`, `unity-proof/` | The frozen voxel game and early Unity/netcode experiments | Legacy |
| `drafts/`, `prompts/`, `source/` | Generated drafts by asset, every prompt sent, and the Python helpers | Working files |

Archived (not deleted): [archive/art/](../archive/art/README.md).
