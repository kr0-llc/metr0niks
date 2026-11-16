# Gap agent (`npm run gap`)

The crew's sense step: what do the [GDD](../../design/gdd.md) and the [backlog](../../design/backlog.md) promise that the Unity code does not have yet, and what should be built next. The course write-up, with a full run, is [submissions/metr0niks-gap-agent](../../submissions/metr0niks-gap-agent/README.md); how the crew uses it is section 3a of the [crew skill](../../.claude/skills/metr0niks-crew/SKILL.md).

| Command | What it does |
| --- | --- |
| `npm run gap` | Scan only: the gap table (best first, with the reason for each score), backlog rows the code already has, GDD sections with no evidence. Writes `tools/gap/runs/<stamp>/` (gitignored) |
| `npm run gap -- --avoid 'Hardlight/Sim,Hardlight/Gen'` | Treat these folders or files (under `unity/Assets`) as held by another thread |
| `npm run gap -- --check-claims 'Runtime/HlInput.cs,Ui/X.cs'` | Before a plan claims files: `free` or `HELD` (changed on another live branch), plus BOARD.md claims. Exit 1 when any is held |
| `npm run gap -- --build crew [--goal 1\|N\|all]` | Pick the top gap, write its brief, stop with exit 3 for a crew implementer |
| `npm run gap -- --resume <run dir>` | Re-scan, run the gap's Unity EditMode test headless (muted), and loop: next brief (exit 3), goal met (0) or out of tries (1, default 3) |
| `npm run gap -- --build claude` | The same loop with `claude -p` (Sonnet, Read/Grep/Glob/Edit/Write only) as the builder, when the CLI is logged in; falls back to `crew` when it is not |
| `npm run gap -- --json` | The scan as JSON for other tools |

## Files

| File | Job |
| --- | --- |
| `gap-agent.mjs` | The loop: sense, decide, act, check; the Unity test runner; the claim check |
| `lib/requirements.mjs` | GDD sections (expected present) and backlog rows (expected missing) as requirements |
| `lib/scan.mjs` | Indexes `unity/Assets/{Hardlight,Core}/**/*.cs` and runs each requirement's probes |
| `lib/claims.mjs` | BOARD.md `Claims.` lines and live work on other worktrees (`git cherry` commits from the last 3 days, uncommitted files touched in that time) |
| `lib/score.mjs` | `priority_score()` |
| `probes.json` | Hand-written evidence and plan per requirement: probes, value, effort, needs, touches, test, brief. A person edits it; the agent never does |

Tests: `tests/tools/gap-agent-check.mjs` (in `npm test`, offline).
