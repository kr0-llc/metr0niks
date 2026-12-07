# Thread collisions: merge help, reservations and the marker check

Threads land on main all day; these are the files they collided on (2026-12-01 to 12-07: BOARD.md 196 commits,
`decisions/gdd-decisions.md` 52, `HlBuild.cs` 23) and what keeps them apart.

**Setup once per clone** (worktrees share it): `npm run git:setup` (the pre-push hook and the `hlprotocol` merge driver).

| Collision | Help |
| --- | --- |
| Two threads take the same decision id or protocol number | `npm run reserve -- gdd` (or `tdd`, `lore`, `protocol`) prints the next free one: 1 + the highest of origin/main, the checkout and the machine ledger (`~/.local/share/metr0niks-reserve/ledger.json`, under a lock, shared by every checkout on kr0-linux). Take the number at the moment you write the row or bump the line. A cloud thread has no ledger and gets a note |
| Two threads add rows at the top of a decision log | `.gitattributes` merges `decisions/*-decisions.md` with `union`: both rows stay, no markers. npm test fails on an id two rows share |
| Two threads bump `Protocol` in `HlBuild.cs` | The `hlprotocol` driver (`merge-protocol.mjs`) keeps the higher number when that line is the only conflict; anything else conflicts as usual. Without `git:setup` git merges as usual |
| Conflict markers committed | `tests/tools/conflict-check.mjs` in npm test (so the pre-push hook) fails on any `<<<<<<<`/`>>>>>>>` line in a tracked file |
| Golden hashes re-recorded on two branches | Take main's values in the conflict, run `npm run simtest -- --class HardlightGoldenHashTests` (or the class named), and paste the actual values it prints; never merge two sets of numbers |

**inotify** (kr0-linux, needs sudo; 10 utest runs failed on it on 2026-12-07 at the default 128 instances):

    printf 'fs.inotify.max_user_instances=1024\nfs.inotify.max_user_watches=524288\n' | sudo tee /etc/sysctl.d/60-metr0niks-inotify.conf && sudo sysctl --system
