---
name: rag-eval
description: Local, deterministic evaluation and benchmarking of the Metr0niks RAG (tools/rag). Use before and after any change to retrieval, the corpus, synonyms or chunking, when an agent reports the RAG missed something, and in the lore-writer's curate mode.
---

# RAG evaluation

The RAG is `tools/rag/` (BM25 over lore, rules, style, art specs, decisions and kr0's verdicts; see `tools/rag/README.md`). This skill measures it with no network and no model, so a score is the same on every machine.

## The loop

1. **Baseline.** `npm run rag:eval`. It prints hit@1, recall@5, MRR and nDCG@10, overall and per tag, and every query whose expected chunks are not all in the top 5, with what came back instead.
2. **Change one thing** (a weight in `tools/rag/lib.mjs`, a synonym group, a chunking rule, a new source in `DOC_SOURCES`).
3. **Measure again.** Keep the change only if overall MRR and recall@5 do not drop and no tag drops by more than 0.05. Note before and after in the commit message.
4. **Record.** `npm run rag:eval -- --write` updates `tools/rag/eval/baseline.json`. `npm test` fails if a later change drops any metric by more than 0.02.

## Golden set rules (`tools/rag/eval/golden.json`)

- One query per real need, in the words an agent would use, with every chunk that answers it in `expect` (lore id, `art:ASSET-NNN`, or `path#heading-slug`). Tag it (`lore`, `rule`, `art`, `style`, `npc`, `paraphrase`, `alias`, `name`, `process`).
- **Add a query whenever retrieval failed in real use**: the question, and what should have come back.
- Never change an expectation to make a score go up. If the docs changed and the old answer is wrong, fix the expectation and say why in the commit.
- Do not tune weights to one query. A synonym group must be true in the fiction ("boss" = Warden), not a patch for a test.
- Known hard cases stay in the set as misses (for example "words and names we must never use"): they show where keyword search ends.

## Metrics

| Metric | Meaning |
| --- | --- |
| hit@1 | The top chunk is one of the expected ones |
| recall@5 | Share of expected ids in the top 5 (what an agent prompt actually gets) |
| MRR | 1 / rank of the first expected chunk, top 10 |
| nDCG@10 | Rewards putting all expected chunks high, not just one |

## When keyword search is not enough

If misses cluster in `paraphrase` or `style` after synonyms, the next step is a local embedding rerank of the top 30 (a small model run on kr0's PC, cached vectors in `.cache/`). Propose it on `BOARD.md` with the eval numbers; do not add a package without kr0.
