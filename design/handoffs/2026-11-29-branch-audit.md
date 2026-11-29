# Branch and worktree audit, 2026-11-29

Read-only audit against origin/main 73f19c0c. Nothing was deleted, reset or merged. The per-ref detail for kr0-linux (72 local branches, 18 worktrees) is in `~/Developer/Metr0niks-parked/2026-11-29/AUDIT-worktrees.md` on that machine.

**Landable now: none.** Every branch with unique work either conflicts with main, touches `Sim/`, or is on hold by kr0.

## Keep (unique work, parked)

| Branch | Where | Holds | Note |
| --- | --- | --- | --- |
| `claude/foundry-megafactory-wip` (+ agent branches a1bf, a5c3, a7f9) | remote + kr0-linux | Casting hall map, works palette, 108 kit GLBs (12 unique commits, 338 files) | On hold; [handoff](2026-11-29-foundry-megafactory.md), backlog rows |
| `hazards-b`, `hazards-c` | remote | Shootable hazards slices B (Foundry) and C (Undercity U1-U6) | On hold; GDD-D206 |
| `juice` | **kr0-linux only** | Throw juice round 3 (view-only) | Backlog row, but the code exists only here |
| `backup/main-checkout-2026-11-13` | **kr0-linux only** | Tim-O mesh parts and the showroom lab (56 files) | Conflicts with main |
| `uclook-drop` | remote | Enemy drop edges (Sim proposal) | Backlog row |
| `claude/relay-review-fixes` (local `worktree-agent-aab06…`) | remote | GDD-D180 review fixes, untested | Backlog row |
| `claude/project-thread-u0zl01` | remote | Campaign-wide Crackdown (GDD-D154), superseded by the per-op clock GDD-D158 | Drop once kr0 confirms D154 is dead |
| `uclook-s3` | remote | Undercity night rounds 10-11 | Main's 0000fbb3 and 4d1e28b6 probably replace it |
| `backup/windows-2026-11-10/hold/contracts-3b` | remote | The GDD's other seven contracts, unfinished | Old base |
| `claude/project-thread-l2nx3r` | remote | Hardlight unit models kit, paused mid review (2026-11-02) | Old base |
| `claude/project-thread-l7ahwz` | remote | City Lab POC (2026-10-31) | Old base; the generator lives on in Gen |
| `claude/project-thread-7p9bh1`, `-tjmn4r`, `-jyzoub`, `-nd0qt7`, `-udktbq`, `backup/.../metrolab-pre-sync-2026-11-07` | remote | One or two small doc/scratch commits each (Spooky J drafts, assignment page, a desk answer, web README, Foundry refs 5-8) | Stale; safe to drop unless kr0 wants a doc back |
| `wip/foundry-dirty-2026-11-17` | kr0-linux only | 26 QA run JSONs | Probably safe to drop |

## Safe to delete (content already on main)

31 remote branches are fully merged into origin/main (kr0-linux blocks remote deletes, so kr0 runs these):

```
git push origin --delete claude/convoy-ghost-path claude/fix-foundry-lane-dash-test claude/foundry-convoy-gate-tune claude/foundry-fixed-map-shots claude/foundry-floor-f1b claude/foundry-floor-f2 claude/foundry-heroes-b claude/foundry-heroes-c claude/foundry-heroes-d claude/foundry-industrial-floor claude/foundry-industrial-huge claude/foundry-k25-bay claude/foundry-map-m0 claude/foundry-map-m1 claude/foundry-map-m2 claude/foundry-map-m3 claude/foundry-map-m4 claude/foundry-map-m4b claude/foundry-map-m7 claude/foundry-map-m7b claude/foundry-op2-quickfix claude/foundry-reds claude/foundry-smoke claude/foundry-walkthrough-fixes claude/foundry-war-works claude/project-thread-6jrx0u claude/project-thread-7ju5tc claude/project-thread-abi8lg uclook-s7 uclook-s8
```

11 more are ahead of main only by commits whose changes or subjects are already on main (squashed or rebased): `claude/playtest-2026-11-08`, `claude/project-thread-hprfnm`, `-2r7ij8`, `-zqvn6w`, `-55x1et`, `-4n5lbm`, `claude/foundry-industry-e`, and `backup/windows-2026-11-10/{claude/gracious-wu-96cb51, claude/peaceful-einstein-5951e7, claude/project-thread-zqvn6w, stash-blackout-feel}`.

On kr0-linux every other local branch is merged, including `backup-slice-c-3commits` (Dao shop landed squashed as 2cfcef47), `project-thread-6jrx0u` and the detached `build-linux`, `build-win` and `lookqa` worktrees (lookqa holds only temporary test files).

## Housekeeping found on kr0-linux

- Local `main` is 7 commits behind origin/main and has 19 untracked paths (`feedback/human/web/2026112803…`, `feedback/human/lab/shots`, `art/characters/tim-o/hardlight`, `release-pass/`).
- The `build-linux` and `build-win` worktrees carry modified URP and ProjectSettings files left by builds.
- `~/Developer/Metr0niks-parked/2026-11-29/` holds patches only for branches already merged; no branch with unique work has its diff saved there.
