# Assignment 6: the Metr0niks Style Guide Agent

An automated **Generator → Evaluator → Refiner** loop that holds any piece of Metr0niks text (a Krew comms line, a bark, an item, a briefing, a codex entry, or an art prompt) to the game's own rules, scores it with numbers and reasons, and rewrites it until it passes. No human steps in once it starts. The one-page write-up is [SUMMARY.md](SUMMARY.md).

## Files

| File | What it is |
| --- | --- |
| [`tools/style/guide.md`](../../tools/style/guide.md) | The style guide: 18 checkable rules (SG-01 to SG-18), each cited to the GDD, a GDD / lore decision or the lore and art bibles. Nothing in it is invented. |
| [`tools/style/rules.mjs`](../../tools/style/rules.mjs) | The rule table, the code checks (regex and counts, no model) and the score merge. |
| [`tools/style/loop.mjs`](../../tools/style/loop.mjs) | The runner: generator, evaluator, refiner, the stop rules, the transcript. |
| [`tests/tools/style-check.mjs`](../../tests/tools/style-check.mjs) | Part of `npm test`: known-bad text scores low with reasons, known-good text passes, every rule is in the guide. |
| [`runs/`](runs/) | Logged runs: `transcript.md` (readable, per-rule scores each round), `transcript.jsonl` (machine log), `state.json`, and `exchange/` (every prompt each model role saw and what it returned). |

## How to run

```bash
npm run style:loop -- --kind comms --brief "Dz33 when the Uplink hack starts"
```

Kinds: `bark`, `comms`, `item`, `quest`, `codex`, `art`. Add `--run DIR` to choose the run folder and `--warm` to give the generator the guide too (by default it gets only the brief, like an off-the-shelf writer, so the loop has something to fix).

The model roles go through one of three backends (`--backend`):

- `api`: picked automatically when `ANTHROPIC_API_KEY` is set (in the shell, or in a `.env` in the repo root: copy `.env.example`; git ignores `.env`). Calls the Claude Messages API (`STYLE_MODEL`, default `claude-sonnet-5-5`).
- `cli`: `claude -p` (Claude Code headless), when the CLI on the machine is logged in.
- `agent`: file exchange for Claude Code subagents. The runner writes `exchange/<step>.prompt.md` and exits with code 3; a subagent answers into `<step>.out`; the same command resumes. **Runs 1 and 2 used this backend** (run 3 used `api` once kr0 added a key): at the time kr0-linux had no API key and the `claude` CLI was not logged in, so each role was played by a fresh Claude Code subagent (Sonnet) that saw only its prompt file. The orchestrating Claude only relayed files; every score, stop decision and transcript line came from `loop.mjs`.

Exit codes: 0 passed, 1 stopped without a pass, 3 waiting on a subagent.

## The loop

1. **Generator** writes the first draft from the brief.
2. **Evaluator** scores every rule that applies, 0 to 10, each with a reason: code checks for the hard rules (names, retired words, districts, lengths, colour misuse, real brands), the model for the judgement rules (voice, the cast's lanes, the ink look, shape language, story fit), and the lower of the two where a rule has both. Overall = weighted mean × 10 (0 to 100). It never returns a bare pass/fail.
3. **Refiner** rewrites the draft from the evaluator's reasons, worst first.
4. **Stop rules:** pass at overall ≥ 90 with every rule ≥ 7; stop after 4 refine rounds; stop if two rounds in a row gain under 2 points.

## Notes

- **A GDD line breaks SG-05.** The GDD's Charge rule still has the HUD say "CHARGED · KILL THE BOSS" (design/gdd.md, The mission, Extraction). The rule comes from the Interface section (the banner and bar read JUGGERNAUT) and the terminology audit (`PlayerWords.BossName`); that HUD string is a candidate for the next terminology quick fix.
- **SG-15 follows kr0's latest word.** The invented 24-glyph sign script in the Undercity plan was reversed by kr0 on 2026-11-22 (ASSET-101: real English and Chinese words), so the guide enforces the reversal, not the glyph script.
- The code checks are deliberately simple regexes; the model score catches what they miss, and a mixed rule keeps the lower of the two.
