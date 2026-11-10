---
name: metr0niks-hardlight-plan-2026-11-08
description: Hardlight master plan A-J (2026-11-08) waits on kr0's approval (desk q-plan-hardlight-2026-11-08); kr0 said don't start work without plan approval
metadata:
  type: project
  modified: 2026-11-08T15:53:23.542Z
---

kr0, 2026-11-08 09:18Z: "consolidate artifacts and docs. make sure we have consistency. break down the work well to handoff to different agents in parallel. don't start work without plan approval."

Plan: `design/plans/2026-11-08-hardlight-plan.md` (on main d1b4a29+). BOARD.md cut to one page (68 lines); full old board in `archive/board-2026-11-08.md`. Workstreams: A fix pass (owns HlHud.cs, RulesProfile.cs), B readable threats (views), C first raid/garage (owns GarageScreen.cs; C2 waits GDD-D90), D extraction after the boss (owns Raid.cs, HlGame.cs; waits GDD-D94 State freight lift, D96, D97), E Trace + Bandwidth x1.5 + uplink hack (D99, D95), F crate verify (crate built on main, GDD-D88/D92), G co-op revive then Tandem (D98), H art (~565 CU), I lore/text marks, J doc hygiene.

Decision ids: D89 helipad Rejected; D93 tuned level numbers Accepted; D94-D99 Proposed (drafted as D92-D98, renumbered because the crate's D92 landed first).

**How to apply:** do not launch build threads until kr0 marks `q-plan-hardlight-2026-11-08` or says yes in a thread; at most 3 build threads at once. Related: [[metr0niks-hardlight-direction-2026-11-08]], [[metr0niks-review-desk]].
