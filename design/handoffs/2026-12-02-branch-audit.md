# Remote branch audit (2026-12-02)

Board cleanup, main `3f28f9d57` (protocol 130). `origin` holds 68 branches besides `main`. Threads cannot delete remote branches (`git push origin --delete` is blocked on kr0-linux), so kr0 runs the command below. Earlier audit: [2026-11-29-branch-audit.md](2026-11-29-branch-audit.md).

Method: `git branch -r --merged origin/main` for group A; `git cherry origin/main <branch>` (same patch already on main) for group B; a read of each remaining branch for C and D. Deleting a remote branch leaves any local worktree on kr0-linux as it is (7 of these still have one: d1-boss, d1-uclook, d1-garage, d1-stops, qa-fixes-1, claude/project-thread-r2ryve, claude/project-thread-bky8fw).

## Safe to delete (38)

**A. Fully merged into main (26):** `claude/project-thread-f0bntj`, `claude/project-thread-w1katq`, `d1-boss`, `d1-uclook`, `alert-level`, `alert-strip`, `claude/magical-cray-hgjzh7`, `claude/project-thread-0j98sz`, `claude/project-thread-i969d7`, `claude/project-thread-rp1bbr`, `claude/project-thread-sny9k4`, `claude/wip-alert-strip`, `claude/wip-qa-fixes-2`, `d1-garage`, `op-timer`, `qa-fixes-1`, `qa-fixes-2`, `uplink-director`, `wip/uplink-director-juice`, `claude/project-thread-103j1m`, `claude/project-thread-ou8wnq`, `claude/project-thread-r2ryve`, `claude/wizardly-wozniak-m0jp74`, `claude/wizardly-wozniak-swrc5x`, `garage-wide-crop`, `claude/project-thread-ee4plq`.

**B. Every commit already on main as the same patch (5):** `d1-stops`, `claude/project-thread-bky8fw`, `kr0-tuning-1201`, `wip/coop-fixes`, `claude/project-thread-qj8sz2`.

**C. Superseded snapshots and desk receipts (7):** `wip/uplink-director` (crash snapshot; `uplink-director` is merged), `claude/wip-kr0-tuning-1201` (pre-rebase copy of `kr0-tuning-1201`, which landed), five `claude/magical-cray-*` desk receipt commits (each submission file is on main; the desk rewrites receipts on its own).

One command (run on kr0-linux, from any clone):

```bash
git push origin --delete claude/project-thread-f0bntj claude/project-thread-w1katq d1-boss d1-uclook alert-level alert-strip claude/magical-cray-hgjzh7 claude/project-thread-0j98sz claude/project-thread-i969d7 claude/project-thread-rp1bbr claude/project-thread-sny9k4 claude/wip-alert-strip claude/wip-qa-fixes-2 d1-garage op-timer qa-fixes-1 qa-fixes-2 uplink-director wip/uplink-director-juice claude/project-thread-103j1m claude/project-thread-ou8wnq claude/project-thread-r2ryve claude/wizardly-wozniak-m0jp74 claude/wizardly-wozniak-swrc5x garage-wide-crop claude/project-thread-ee4plq d1-stops claude/project-thread-bky8fw kr0-tuning-1201 wip/coop-fixes claude/project-thread-qj8sz2 wip/uplink-director claude/wip-kr0-tuning-1201 claude/magical-cray-g0z6y0 claude/magical-cray-h4v19f claude/magical-cray-pk3b43 claude/magical-cray-tujpye claude/magical-cray-wohy0w
```

## Keep, or kr0 decides (30)

**Never delete without kr0 (backups, 8):** `backup/windows-2026-11-10/*` (6: stash-blackout-feel, claude/gracious-wu-96cb51, claude/peaceful-einstein-5951e7, claude/project-thread-zqvn6w, hold/contracts-3b, metrolab-pre-sync-2026-11-07) and `backup/2026-11-29/{juice,main-checkout-2026-11-13}`.

**Parked work kr0 put on hold (keep until kr0 drops the stream):** `hazards-b` (Foundry hazards slice B, on hold 2026-11-28), `claude/foundry-megafactory-wip` (mega factory stream, on hold 2026-11-28, handoff `design/handoffs/2026-11-29-foundry-megafactory.md`), `claude/project-thread-0yc0kk` (SailOut P-1/B-1 WIP; P-1 and B-1 later landed on main, so probably droppable: the SailOut thread confirms).

**Not on main, probably superseded (kr0: drop or keep?):**

| Branch | Last commit | What it holds |
| --- | --- | --- |
| `hazards-c` | 2026-11-29 | WIP of Undercity hazards U1-U6 (GDD-D206 slice C); slice C landed on main 2026-12-01 (protocol 118), so this copy looks superseded |
| `claude/project-thread-fcqk92` | 2026-12-01 | Stop panel: Repair as an option, Save & Quit CTA, no Quit or save-code buttons; Esc abandons to the title; tit |
| `netcore-split` | 2026-12-01 | Split NetCoreTests into four topic classes (Lobby, Sync, Rejoin, Pause) over a shared NetCoreTestBase so utest |
| `claude/project-thread-u0zl01` | 2026-11-23 | Op Crackdown: fix the 5 Crackdown test failures from the first Unity EditMode run |
| `claude/relay-review-fixes` | 2026-11-23 | GDD-D180 review fixes (untested, parked): exact integer angle test, podium-walk test, Street re-seat and tier- |
| `uclook-s3` | 2026-11-23 | Undercity night round 11: frames, notes, diagnosis |
| `uclook-drop` | 2026-11-24 | Enemy drop edges (proposal, NOT recorded, protocol untouched): a stranded enemy asks the pilot's drop-edge fie |
| `claude/jugg-anim-capture` | 2026-11-30 | Juggernaut animation capture for an artist brief: 17 clips, combined video, captions |
| `claude/warden-anim-capture` | 2026-11-30 | Warden animation capture for an artist brief: 13 clips, combined video, captions |
| `claude/project-thread-4n5lbm` | 2026-11-23 | Merge branch 'claude/project-thread-4n5lbm' of https://github.com/kr0-llc/metr0niks into claude/project-thread |
| `claude/project-thread-nd0qt7` | 2026-11-22 | Merge the branch's earlier docs commit; keep main's README (tools/SERVICES.md covers it) and point the TDD row |
| `claude/project-thread-55x1et` | 2026-11-22 | Drop the Salvage magnet; ASSET-087 r2 redo of nanite and mortar |
| `claude/project-thread-udktbq` | 2026-11-22 | Foundry industrial refs 5-8 from kr0 (floor modules, giant pipe, conveyor gallery, slewing crane), reference o |
| `claude/project-thread-jyzoub` | 2026-11-20 | Review Desk: one op at a time answered (kr0) |
| `claude/project-thread-tjmn4r` | 2026-11-10 | Assignment #4: content pipeline answer page (RAG, lore, critic catches) and INDEX row |
| `claude/project-thread-7p9bh1` | 2026-11-06 | Scratch: first live Gemini co-write, 8 Spooky J catchphrase drafts (proposed) |
| `claude/project-thread-zqvn6w` | 2026-11-06 | FrameMechPrototype: showcase scene for the FRAME Project pack |
| `claude/project-thread-l2nx3r` | 2026-11-02 | Add Hardlight unit models kit (paused mid review round 1) |
| `claude/project-thread-l7ahwz` | 2026-10-31 | City Lab: Unity captures from the verifier |
