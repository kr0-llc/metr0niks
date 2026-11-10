---
name: metr0niks-hardlight-review-2026-11-08
description: Hardlight state review + playtest 2026-11-08: GO for itch prototype; proposed next-steps order waiting on kr0's Review Desk marks
metadata:
  type: project
  modified: 2026-11-08T07:34:04.434Z
---

kr0 asked 2026-11-08 "review the current game and suggest next steps". Reviewer (cloud) + playtester (Remote Control on kr0's PC, worktree F:\Developer\Metr0niks-playtest) ran on main de87e10. On main 7fd9533: `research/2026-11-08-hardlight-next-steps.md` (ranked table), `feedback/synthetic/2026-11-08-hardlight-state-review.md`, `feedback/synthetic/qa/2026-11-08-playtester.md`, captures `art/hardlight/playtest/2026-11-08/`.

Findings: playtester GO for itch prototype, no blockers; L1 about right, L3/L5 hard (ace 1 of 6). Top fixes: HUD footer hard-coded MINIGUN/SHIFT DASH, snipers fire on the same tick, drone orbs read pink not State red, walker ram = every L1 death, shotgun 0 dmg at 40 m (trap buy). Reviewer: no co-op revive/spectate (GDD rule), salvage crate still gives a part (Supply/slot 3 never unlock), level growth in RulesProfile differs from GDD with no decision row, PodHeal 0.5 vs GDD 40%, `hold/contracts-3b` not on origin, 3 missing .meta files.

Desk questions open: `q-next-hardlight-2026-11-08` (order; recommended fix pass, readable threats, first raid/garage clarity, then crate + revive), `q-hardlight-level-scaling`, `q-hardlight-repair-pod`.

**How to apply:** read kr0's marks on those ids before planning Hardlight work. Related: [[metr0niks-review-desk]].
