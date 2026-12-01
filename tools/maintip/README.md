# Main-tip gate

One automatic scoped test run on each new main tip that changes `unity/` (kr0 2026-12-01, "more testing on main"). Result: one
line in BOARD.md's **Main-tip gate** section, newest first, the last 6 kept.

What runs, in the gate's own worktree `~/Developer/Metr0niks-tip` (reset to the tip each run):

- `npm run simtest -- --changed --since <last gated tip>`: the sim classes the new commits pick, plain .NET, no Editor.
- `npm run utest -- --changed --since <last gated tip> --no-here --jobs 1`: the Unity classes they pick, in one pool folder
  (the gate's own, by folder affinity), so threads keep the other two runners. Cached passes count: when a thread already ran
  `--changed` on the same tree, the gate finishes in seconds.

Pushes that land while a run goes are gated together on the next tick (scope: everything since the last gated tip). Tips with no
`unity/` change (docs, BOARD, tools) are passed over without a line, which also keeps the gate's own BOARD commit from triggering it.
A run that could not get a runner in 60 minutes, or whose runner folder was rewritten (VOID), is not recorded and tries again.

Who runs what: a thread runs `npm run utest` (= `--changed`) while building and `--final` only at a slice set's last check; the
pre-push hook runs `npm test` and the sim classes the pushed commits pick; this gate runs after the push; the whole Unity suite is
the Stabilize run (once per main tip it picks); Nightly classes run only when kr0 asks (`tests/sim/README.md`).

Logs: `~/.local/share/metr0niks-maintip/runs/<time>-<tip>.log` (full simtest and utest output), state in `state.json` there
(`last`, the last gated tip, and a history). By hand: `npm run maintip` (one tick), `npm run maintip -- --dry` (say what it would gate).

**Install** (once): `git -C ~/Developer/Metr0niks worktree add --detach ~/Developer/Metr0niks-tip origin/main && cp tools/maintip/systemd/* ~/.config/systemd/user/ && systemctl --user daemon-reload && systemctl --user enable --now metr0niks-maintip.timer`.
The first tick only records the current tip; gating starts with the next push. Stop it: `systemctl --user disable --now metr0niks-maintip.timer`.
The sentinel never prunes the gate's worktree (`Metr0niks-tip`).
