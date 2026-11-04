# Review: RAG eval, context pack, NPC profiles, critic (8602fd3, 1927043)

Reviewer, round 1, 2026-11-04. Route: feature/tool, no Player moment. Read cold against kr0's ask (summarised in the thread) and the crew skill; there is no plan on `BOARD.md` for this slice.

**Runs.** `npm test`: green (rag-eval-check 8, critic-check 21, everything else passes). `npm run rag:eval`: 36 queries, hit@1 0.81, recall@5 0.88, MRR 0.88, nDCG@10 0.82; 8 queries miss the top 5 (`process` tag MRR 0.20, `style` 0.70, `npc` hit@1 0.33). Windows: every reader strips CRLF and BOM (`lib.mjs:110`, `critic.mjs:13`, `context.mjs:16`) and `walk` uses `path.posix` (`lib.mjs:117`), so ids and paths are stable on kr0's PC. No CRLF or path issue found.

Probes were run from a scratch script against `check()`, `select()`, `toYaml()` and `queryTerms()`; results are quoted below.

## Findings, most serious first

1. **The RAG doc kr0 asked for does not exist.** `CLAUDE.md:78`, `.claude/skills/rag-eval/SKILL.md:8`, `lore/README.md:43` all point at `tools/rag/README.md`; there is no such file. kr0's first ask was "describe how our rag is working, show doc". Implementer: write it (corpus and kinds, chunking, BM25 + boosts, stemmer, synonyms, perPath cap, context pack layout, NPC cards, critic, eval loop) and add `INDEX.md` rows for it, `.claude/agents/critic.md`, `.claude/skills/rag-eval/SKILL.md` and `tools/rag/eval/golden.json` (CLAUDE.md: every new document gets a row). `BOARD.md` was not updated either.

2. **The eval is a training-set score, not a benchmark.** Nearly every synonym group in `tools/rag/synonyms.json` maps one-to-one to a golden query written in the same commit: ration/nutrient -> "ration food paste", pirate+broadcast/uplink -> "pirate broadcast towers", latch/tick, energy/bandwidth, map+hologram/netsight, dog/canine, heal/tender, currency/scrap, boss/warden, black market/bazaar, tall/scale, never/banned. The before/after in the 8602fd3 message measures tuning on the test set. The skill's own rule ("a synonym group must be true in the fiction, not a patch for a test", SKILL.md:21) is broken by `pirate = uplink` and `map = netsight` (a level map is not Netsight). Implementer: split golden into a dev set and a held-out set written from real agent asks (lore-writer, art-director prompts in recent threads) before any further tuning; report both; gate only on held-out.

3. **Multi-word synonyms are split into mutual synonyms.** `lib.mjs:303-306` tokenises each group, so `["black market", "bazaar"]` makes `market -> black, bazaar` and `black -> market, bazaar`. Probe: `queryTerms('shanty market')` adds `black 0.5, bazaar 0.5`; `queryTerms('black ops')` adds `market`. Every "market" query (level 1 is the Shanty Market) is pulled toward the Night Bazaar. Treat a multi-word entry as a phrase (or drop it) and add a test.

4. **Baseline is stale, so the gate has about 0.05 of slack.** `tools/rag/eval/baseline.json` records hit@1 0.778 / MRR 0.857, but the tree scores 0.806 / 0.88 (the second commit improved it and did not re-record). With the 0.02 tolerance (`rag-eval-check.mjs:43`), MRR can fall to 0.837 and `npm test` still passes. Re-record with `--write`. The skill's "no tag drops more than 0.05" rule (SKILL.md:13) is not enforced anywhere; add a per-tag check or drop the claim.

5. **Unreviewed candidates outrank reviewed ones in keep-3.** `critic.mjs:108-109`: the agent score is averaged in only when a verdict exists. Probe: candidate `a` with a critic pass at 0.2 scores 0.6; candidate `b` with no verdict scores 1.1 and wins. A critic that skips a candidate (or a verdicts file with a typo'd id) silently promotes it. When `--verdicts` is given, a candidate with no verdict should fail or rank last; add a test.

6. **Distances fail as size contradictions (false positive).** `critic.mjs:43` treats any "N m" as a size. Probes: "Contact, 50 m north." and "Hostiles at 30 m." grounded in `enemy.riot-drone` both fail with "states 50 m; the facts say 5.3 / 8 / 9 m"; a codex "range 200 m" fails the same way. Barks and codex text quote distances constantly. Limit the check to sizes next to a size word (tall, high, wide, long, hull, frame) and test a distance line.

7. **Possessives hide new names (false negative).** `critic.mjs:66-67`: `Zorbax's` keeps its `'s`, fails the proper-noun regex and is skipped. Probe: "Tell Zorbax crew." fails, "Tell Zorbax's crew." passes (straight and curly apostrophe). Strip a trailing `'s`/`’s` before the test.

8. **Kept lines with quotes are corrupted on write.** `critic.mjs:122` writes values with `JSON.stringify`; `parseYamlList` does not unescape. Probe: `He said "go" now` round-trips as `He said \"go\" now`. Dialogue often quotes. The round-trip test (`critic-check.mjs:56`) uses a line with no quote. Fix the writer or the parser and extend the test with quotes and an apostrophe.

9. **Round 2 can overwrite round 1's kept lines.** `lore-writer.md` (generate mode) says round 2 writes fresh candidates "only for the slots that came up short"; `critic.mjs:140-143` then rewrites `<request_id>.yaml` and `<request_id>.json` from that file alone, so slots that were full in round 1 vanish. Say in the crew skill that round 2 appends to the same candidates file, or have the CLI merge by slot; record `round` in the JSON.

10. **Relationship-flag rules disagree with each other.** `lore/README.md:36` says "a flag says how this entry sees the other one; the other entry can see it differently", yet `check()` fails a candidate whose own flag is `ally` when the other entry flags it `distrusts` (`critic.mjs:91` reads inbound rows), and `checkLore` warns on ally/distrusts too (`lib.mjs:439`). The two CLASH tables also differ (`critic.mjs:85` adds enemy/family). Pick one table in `lib.mjs`, decide whether asymmetric distrust is allowed, and make README, lint and critic match. Note there are no flags anywhere in the lore today (`npm run lore:npc -- --all`: every relation "no flag"; Dz33, Spooky J and the crew hacker have no voice profile; nobody has a backstory), so the flag feature is untested on real data. That gap is lore-writer work for kr0 to accept, not a code bug.

11. **The eval does not measure what agents receive.** `eval.mjs:32` scores plain `search()`; agents get `contextPack()`, which filters kinds, splits art into its own k=3/5 list, repeats world-rule sections (`lore/style.md` Lengths shows up both as an always-loaded rule and as a hit), and under `--max` cuts from the end, which drops the NPC cards first (`context.mjs:65-67`). Add a few golden cases on the pack (expected section, canon image path, NPC card present at the default `--max`) and drop hits whose chunk is already in World rules.

12. **Smaller items.** `npc_profile` is capped at 150 words in total (`critic.mjs:23`) while its backstory alone may be 150 (`lore-writer.md` step 5). `check()` requires `Behavior:` but `npcProfile` accepts `Behaviour` (`critic.mjs:93` vs `lib.mjs:371`). The retired-name check ignores aliases and does not escape the name (`critic.mjs:76`). The lore-writer may edit `golden.json` and `synonyms.json` in curate mode and then reports the score it tuned; let it propose and have kr0 or the implementer apply. The Dao edit puts "(existing voice notes, 2026-11-02)" inside the Personality field, so that note goes into every prompt (`lore/_proposed/char.dao-mandela.md:29`). `critic-check.mjs:58` writes a temp file into the real `content/text/_proposed/` during `npm test`.

## Wiring

`critic.md` front matter, write path and hard limits are right, and the crew route "Generate 5, keep 3" matches kr0's flow (load docs, compare, regenerate on fail, at most two rounds, kr0 picks). The `CLAUDE.md` table and the "Eight specialists" count match `.claude/agents/`; CLAUDE.md is 94 lines. The art critique is agent-only (no deterministic check), which is fine for now. kr0's smoke-test ask (load times, shaders, pre-itch pass) is not in these commits.

## Hand-off

To the implementer: items 1 to 9 (1 and 3 to 8 are small; 2 needs a held-out set written before any further tuning). Items 10 and 12 need one decision from kr0 (can flags be asymmetric?). Round 1 of 3.
