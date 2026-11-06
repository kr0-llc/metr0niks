# Metr0niks RAG and lore system

How every agent gets the world, the rules and the look before it writes, draws or builds anything, and how generated content is checked before kr0 sees it. Everything is local files plus small Node scripts with no dependencies, no database, no embeddings and no network. The same repo always gives the same answer.

## 1. The corpus: one source of truth, read in place

The lore database is the files themselves. Nothing is copied into a separate folder, so nothing can go stale. `tools/rag/lib.mjs` (`DOC_SOURCES`, `loadLore`, `loadArt`, `loadContent`) is the one list of what the RAG reads:

| Kind | Source | Status it carries |
| --- | --- | --- |
| `lore` | `lore/**/<id>.md`: one entry per faction, character, place, frame, enemy, item, power, event, term | `canon`, `proposed` (also everything in `_proposed/`); `_retired/` is never returned |
| `lore-doc` | `lore/bible.md` (premise, tone, sides, city), `lore/style.md` (names, voice, lengths, banned), `lore/README.md` | kr0's rules for the fiction |
| `rule` | `design/gdd.md`, `design/tdd.md`, `design/level-design.md` | the game's rules |
| `prototype` | `design/prototypes/*.md`: a spec and a TDD per build (Hardlight, Voxel2) | the build's look, scale, controls, dev tools and status, and its technical design; the GDD and `design/tdd.md` stay general |
| `decision` | `decisions/{gdd,tdd,lore}-decisions.md` | proposed until kr0 accepts the row |
| `verdict` | `feedback/human/*.md`: kr0's marks and answers | kr0's words |
| `proposal`, `concept` | `design/proposals.md`, `design/city-planning.md`, `design/open-questions.md`, `design/concepts/` | ideas, not rules |
| `style` | `art/bible.md`, `art/style/` (ink guide, unit lore) | the look |
| `art` | `art/specs/ASSET-NNN-*.md` (one record per asset: canon image paths with tags, reference page, drafts, the Look section, kr0's marks), `art/characters/`, `art/levels/` | `canon` only when kr0 kept it |
| `content` | `content/text/**/*.yaml` (dialogue, barks, codex), each line with `grounded_in` lore ids | `proposed` until kr0 accepts |

Generated front doors, rebuilt by `npm run index:build` and checked by `npm test`: `lore/INDEX.md` (every entry, one line) and `art/CANON.md` (every canon image by asset and lore id). `lore/INDEX.md` is not indexed itself, because it repeats every summary.

To add a source, add a row to `DOC_SOURCES`, then run `npm run rag:eval`. Keep it only if the scores hold.

## 2. Retrieval

1. **Chunking.** Markdown is split at its `#`, `##` and `###` headings. Chunks over 1,600 characters are split at paragraph breaks. A lore entry also gets a summary chunk (name, aliases, type, id words, summary). An art spec becomes one chunk carrying its paths.
2. **Scoring** is BM25 over the heading and text, with a few additions, each measured with the eval:
   - a heading-match bonus, so a section called "Scale" wins for "how tall";
   - a light stemmer (walkers to walker, healing to heal);
   - query expansion from `tools/rag/synonyms.json` at half weight ("boss" also searches "warden", "currency" also searches "scrap");
   - kind and status boosts: rules ×1.2, style and art ×1.1, canon ×1.5;
   - at most two chunks per file, so one long spec cannot fill the list.
3. **Filters.** `--canon` keeps only canon and rules, `--kind` or `--only` limits the kinds, and retired material never comes back.

## 3. Commands

| Command | Use |
| --- | --- |
| `npm run rag:context -- "<task>" [--for <agent>] [--ids a,b]` | **The prompt preloader.** Prints the block that goes at the top of an agent's prompt, before the task (section 4) |
| `npm run lore:ask -- "<query>" [--k 8] [--canon] [--kind lore,rule]` | Ranked chunks with path:line, status and score |
| `npm run art:find -- "<subject>"` | Art only: asset id, status, canon image paths with tags, reference page, drafts |
| `npm run lore:get -- <id>` | One entry, plus every entry and line that links to it |
| `npm run lore:npc -- <char id>` or `--all` | NPC card: voice profile, backstory, relationship flags both ways |
| `npm run lore:check` | Lint the bible: front matter, ids, relations, flags, names, spelling, content grounding. Warnings cover incomplete NPCs and clashing flags |
| `npm run lore:critic -- <file>.candidates.yaml [--keep 3] [--verdicts v.json]` | The deterministic critic for "generate 5, keep 3" (section 6) |
| `npm run rag:eval [-- --verbose \| --write \| --check]` | Retrieval benchmark (section 7) |
| `npm run index:build` | Rebuild `lore/INDEX.md` and `art/CANON.md` |
| `npm run lore:cowrite -- --brief <file>` | Gemini co-writing from the same grounding (`tools/gemini/`) |

## 4. Loading context into every prompt

kr0's rule is that before an agent generates anything, the relevant doc sections, image paths and image notes go into its prompt first. `rag:context` builds that block deterministically, in this order:

1. **World rules, always loaded:** the bible's premise and tone; the style guide's names, voice, lengths and banned list. For visual agents (art-director, juicer, city-planner, critic, playtester), or a task that mentions art, it also adds the ink guide's pillars and palette.
2. **Sections that answer the task:** lore, rules, decisions, kr0's verdicts and content, at full text up to 700 characters each, with path:line and `canon` or `proposed`.
3. **Art to load as reference:** for each matching asset, its canon image paths with tags, its reference page, what the image shows (the spec's Look section) and kr0's marks. Drafts are labelled "NOT canon".
4. **NPC cards:** for every character the task or the hits name, the voice profile, backstory and every relationship flag.

The block opens by saying what is binding: canon lore, rules and art canon. Proposed material can be used, but the agent must say it is proposed. The crew skill (`.claude/skills/metr0niks-crew/SKILL.md`, section 2) pastes this block under `RAG context:` for every agent it launches, including agents that have no Bash.

## 5. Lore records and NPCs

Each entry is YAML front matter followed by `## Facts`, one checkable claim per bullet (`lore/_templates/entry.md`). Characters also carry what writers need to voice them:

- **Voice profile** (`## Voice`): `- Personality:`, `- Speech:` (pattern), `- Behavior:` (traits), then three quoted sample lines.
- **Backstory** (`## Backstory`): at most 150 words, each fact grounded in another entry.
- **Relationship flags** on each relation: `{ rel: knows, id: char.dz33, flag: distrusts, note: "..." }`. The flags are ally, friend, family, mentor, protege, rival, distrusts, owes, fears, employer, employee, enemy, neutral and unknown. A flag says how this entry sees the other one, and `lore:npc` shows both directions.
- A dialogue line between two characters names its `listener`, so the critic can test the line against the flag between them.

Only kr0 makes lore canon. An agent drafts in `_proposed/`, kr0 says yes, and the architect flips the status and logs a `LORE-Dn` row.

## 6. Generate, evaluate, refine: generate 5, keep 3

```
brief ─► lore-writer (generate mode): 5 candidates per slot ─► <req>.candidates.yaml
           ▲                                                   │
           │ avoid list (round 2 only)                         ▼
           └──── critic agent: loads rag:context, checks each candidate against the docs,
                 writes verdicts (pass + score, or fail + the contradiction with path:line)
                                                               │
                                                               ▼
           npm run lore:critic: deterministic check + verdicts, drops fails,
           keeps the best 3 per slot ─► <req>.yaml (proposed) + feedback/synthetic/critic/<req>.json
                                                               │
                                                               ▼
                                         kr0 picks from the 3, in-page
```

`check(candidate)` in `tools/rag/critic.mjs` has the shape kr0 asked for: `{ status: 'pass' }` or `{ status: 'fail', reason: [conflicts] }`. It fails a candidate that:

- cites no lore id, an unknown id or a retired id;
- runs over the word limit for its kind (read from the Lengths table in `lore/style.md`);
- uses a banned phrase, or spells Metr0niks or kr0 without the zero;
- uses a new proper noun that appears nowhere in the bible, the rules or the existing content (the style rule that a new name needs an entry first);
- states a size that contradicts the facts of what it cites (a "6.6 m" riot drone fails, because the facts say 5.3 m and 6.6 m was the old value);
- declares a relationship flag that clashes with the bible's (ally against enemy), or is an NPC profile missing Personality, Speech, Behavior or Backstory.

Candidates whose text opens the same way as a stronger one in the same slot lose points. The critic agent (`.claude/agents/critic.md`) supplies the judgement a script cannot: a contradiction in meaning, an out-of-voice line, or art that is off-model against the canon sheets. Every fail it gives must cite the doc it contradicts. If fewer than 3 candidates pass, the generator gets one more round (2 at most). Art follows the same loop: the art-director fills its per-run image cap (4 today; 5 if kr0 raises it) with variations of one view where the credits allow, the critic compares them against the canon sheets and the ink guide, and only the 3 kept drafts go on the review page.

`*.candidates.yaml` files are not content: the lint and the RAG skip them.

## 7. Evaluation

`npm run rag:eval` scores retrieval against `tools/rag/eval/golden.json` (44 queries; 8 tagged `heldout` were never used to tune; tags lore, rule, art, style, npc, paraphrase, alias, name and process). It reports hit@1, recall@5, MRR and nDCG@10, overall and per tag, and lists every miss. `npm test` fails if any metric drops more than 0.02 below `tools/rag/eval/baseline.json`. The loop and the golden-set rules are in `.claude/skills/rag-eval/SKILL.md`.

| | hit@1 | recall@5 | MRR | nDCG@10 |
| --- | --- | --- | --- | --- |
| Before (2026-11-04) | 0.64 | 0.82 | 0.76 | 0.72 |
| After heading bonus, stemmer, synonyms, per-file cap, INDEX.md out | 0.78 | 0.88 | 0.86 | 0.81 |
| Same, 44 queries incl. 8 held out (written after tuning, never tuned on) | 0.80 | 0.90 | 0.88 | 0.83 |
| Held-out queries only | 0.75 | 1.00 | 0.88 | 0.89 |

Known limits: the eval scores `search()`, not the full `rag:context` pack. `style` queries are the weakest tag, and "words we must never use" still misses because keyword search can't infer "banned" from "never use". If paraphrase misses keep appearing after synonyms are added, the next step is a local embedding rerank of the top 30, but only with kr0's yes to a new package.

## 8. Who does what

| Agent | Role in this system |
| --- | --- |
| lore-writer (the lore agent) | `write`: text and NPCs from a brief. `answer`: lore questions from other agents, with cited sources. `curate`: lint, eval, gaps, stale facts, duplicate names; owns the golden set and synonyms. `generate`: 5 candidates per slot |
| critic | Adversarial pass or fail on every generated candidate, text or art, against the docs; read-only |
| narrative-consistency | The formal audit across lore, motives and rules (report pairs); read-only |
| art-director | Art specs and drafts; review pages show only critic-kept drafts |
| everyone else | Starts from the `rag:context` block |
