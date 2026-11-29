# Doc guards

Two checks that keep the rules docs true. Both are node, no dependencies.

- `tests/tools/doc-paths-check.mjs` (in `npm test`): every backtick repo path in CLAUDE.md, the agents, the repo skills, `tools/SERVICES.md`, `INDEX.md` and three `BOARD.md` sections must exist. Every `.claude/agents/<name>.md` has a row in the CLAUDE.md team table and every row has a file.
- `renames.mjs` (`npm run docs:renames -- [<base ref>]`, also in `.githooks/pre-push`): lists the paths the branch deleted or renamed away since the base (default `origin/main`; when HEAD is the base, the last commit), plus folders that no longer exist, and greps the rules docs for them. It prints `doc:line  old-path  (now: new-path)` and exits 1 on a hit.

Docs scanned: CLAUDE.md, agents, repo skills, `tools/**/README.md`, `tools/SERVICES.md`, `INDEX.md`, `BOARD.md` (Goal, Next for the crew, Open for kr0), `design/prototypes/*.md`, `review/README.md`. Not scanned: `archive/`, `feedback/`, decision logs, dated plans and handoffs, because history may name old paths.

The rule: a thread that moves, renames or retires a folder, file, service or agent fixes every doc that names it in the same commit. `tests/tools/doc-renames-check.mjs` tests the parsing with fake `--name-status` text.

For stale facts a path check cannot see (a status, a count, a retired agent), run `gdd-keeper` in `docs` mode at each milestone trim.
