# Branch cleanup list (2026-11-21)

Sprint item 6 (housekeeping). The remote has 62 branches besides `main`. Nothing is deleted without kr0's OK, and `backup/*` branches (6) are never deleted.

## A. Fully merged into main (15): safe to delete

Every commit on these is already on `main` (`git branch -r --merged origin/main`).

`claude/project-thread-0j98sz`, `-6n8wub`, `-8wvrvk`, `-bnt2de`, `-cuovwd`, `-hc3r4r`, `-hf0a5j`, `-i969d7`, `-j9w4xb`, `-mxio1n`, `-qoa8jh`, `-tlc89t`, `-u3pfit`, `-w48w20`, `-x4bcpe`

(This thread's own `claude/project-thread-7ju5tc` is also merged; it goes when this thread closes.)

## B. Live threads: keep

`claude/project-thread-udktbq` (Foundry city kit, 37 commits not on main), `-2r7ij8`, `-jyzoub` (0 and 1 commits not on main, 2026-11-20).

## C. Not merged by commit (36): check before deleting

Count = commits whose change is not on main (`git cherry`). Most of the large counts come from branches cut from older history (before the 2026-11-10 machine move or the 11-18 merges), where main took the same work through other commits, so the count overstates what is really missing. Each needs a quick diff against main before it goes.

| Last commit | Branches |
| --- | --- |
| 2026-10-31 to 11-04 | `claude/project-thread-l7ahwz` (11), `-wt9nsk` (69), `-2yexp3` (176), `-6w1ilj` (57), `-l2nx3r` (92), `-r6y9ox` (353), `-0kqr0f` (368), `-w4zras` (377), `-yw0evi` (372) |
| 2026-11-06 to 11-10 | `claude/project-thread-7aumm7` (392), `-7p9bh1` (432), `-ef2wwl` (397), `-l1g06s` (449), `-zqvn6w` (416), `claude/playtest-2026-11-08` (578), `claude/project-thread-591typ` (577), `-qs6tfh` (521), `-8zsoav` (642), `-tjmn4r` (639) |
| 2026-11-16 to 11-18 | `detmath` (21), `grid` (37), `helpers` (15), `claude/project-thread-5ou2qh` (26), `-q794th` (26), `-hprfnm` (976), `-gw919e` (282), `-89k1ie` (227), `-9qmlq2` (230), `-3fmmwj` (1427), `-ojj4xn` (1381), `jugg-dread` (1421), `warden-sim` (1334), `warden-w1` (1368), `warden-tune` (1369), `warden-tune2` (1371), `warden-juice` (1375) |

The 11-16 to 11-18 group (DetMath, grid, helpers, consolidation, Warden, Juggernaut dread) is all reported on main in the archived board; their leftover commits are likely merge or doc commits.

## Proposed

Delete A now. For C, a small-model pass diffs each branch's tree against main and deletes those with no unique code, listing the rest for kr0. Desk question `q-branch-cleanup`.
