# Specialist briefs and reports

The three auditors (`exploit-hunter`, `narrative-consistency`, `game-feel` in `.claude/agents/`) share one contract. `npm test` checks every report against it (`tests/crew/report-check.mjs`).

## Brief (input)

Paste into the agent's prompt, or save as `feedback/synthetic/<agent>/briefs/<request_id>.yaml`:

```yaml
request_id: 2026-11-02-bandwidth-economy   # date + slug; also the report's filename
mode: plan                                  # plan (a BOARD plan) | build (a built slice) | audit (a whole-doc sweep)
question: "Can Bandwidth be farmed between waves?"
scope:                                      # at most 8 paths or path#heading anchors
  - design/gdd.md#economy
  - design/concepts/hardlight-netsight.md
change_ref: BOARD.md#netsight-powers-plan   # optional: plan heading or commit sha
evidence: [art/unity-proto/]                # optional: captures, play logs, sweeps (game-feel build mode needs it)
budget: { max_findings: 12 }                # ceiling 20
```

## Report (output)

Two files per run in `feedback/synthetic/<agent>/`: `<request_id>.json` (the record, schema in `specialist-report.schema.json`) and `<request_id>.md` (verdict first, findings by severity, at most 80 lines). `x-details` in the schema lists each agent's required `details` fields. Verdicts: `pass`, `concerns`, `block` (the slice should not be marked Done; kr0 can override).

## Shared hard limits

1. Write only inside your own `feedback/synthetic/<agent>/`; never commit, push or delete.
2. One run, one report pair; at most `budget.max_findings` findings (ceiling 20), Markdown at most 80 lines, JSON at most 50 KB; overflow goes in `not_checked`.
3. Every finding cites path, line and a verbatim quote of at most 200 characters. No evidence, no finding.
4. Read the scope plus `lore/` and the RAG index (`npm run lore:ask`), not the whole repo or `archive/`.
5. Never spawn agents or workflows, never call the web.
6. Never change a number, a name, a rule or canon. Recommend; the architect plans, kr0 decides.

## QA reports (`qa-report.schema.json`)

The QA readers (`rookie`, `optimizer`, `coop`, `feel`), the `playtester` and the anomaly hunter (persona `anomaly`, `.claude/agents/anomaly-hunter.md`, EA SEE-style break-it QA) write `feedback/synthetic/qa/<date>-<persona>.json` plus a Markdown twin; `npm test` checks them with `tests/qa/qa-report-check.mjs` (only `*.json` is a report, so an anomaly plan-mode `.md` stands alone). A bug may carry:

- `oracle`: `crash`, `softlock`, `nan`, `sequence`, `exploit` or `desync` (defined in `design/prototypes/hardlight.md`, Dev tools). Required on every bug of an `anomaly` report.
- `repro_scenario`: `feedback/synthetic/qa/repro/<date>-QA-n.json`, a dev console scenario that reaches the bug (`scenario PATH` replays it; `scenario dump PATH` writes one). It must exist.
- `routes_to`: `architect`, `implementer`, `juicer`, `kr0` or `exploit-hunter`.

`repro_scenario` belongs to a bug a scene reached (a play-mode bug); an audit finding read from code has none. Break-plan scenarios (anomaly-hunter plan mode) go to `feedback/synthetic/qa/plans/<date>-<slug>.json`.

Every built-in scenario (`unity/Assets/Hardlight/Dev/Scenarios/*.json`), every repro file and every plan scenario uses only the known scenario fields and real console commands: `tests/qa/scenario-check.mjs`, run from `qa-report-check.mjs`.
