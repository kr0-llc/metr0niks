---
name: metr0niks-hardlight-plan-2026-11-08
description: Hardlight master plan A-K approved by kr0 2026-11-10; ALL of A-J cleared, K (exploit-hunter + cleanup) last; start at HANDOFF.md
metadata:
  type: project
  modified: 2026-11-10T02:42:43.209Z
---

Plan: `design/plans/2026-11-08-hardlight-plan.md` (main 54f5c74). BOARD.md is a one-pager; old board in `archive/board-2026-11-08.md`.

kr0 marks 2026-11-10: plan approved with changes. D90 (onboarding + tips, "Show tips" setting), D92, D98 (Tandem, +50% dmg + juice), D99 accepted. D94 (freight lift) and D95 (uplink hack) rejected. D96 replaced by **GDD-D101** (Proposed): RoR2-style, after wave 4 a beacon lights the far extraction point, hold E 2 s to drop wave 5 + boss on it, then hold the zone 60 s to charge, then Extract/Overtime. **GDD-D100** (Proposed): middle-click marker = Ping, R ability renamed Trace, so D99's meter needs a new name (proposed Exposure). D97 marked "change" with no note: ask kr0.

Workstreams: A fix pass (HlHud.cs, RulesProfile.cs), B readable threats, C first raid/garage (C1 with tips), D extraction (Raid.cs, HlGame.cs; waits D101), E Netsight pressure (waits D100 name), F crate verify, G revive then Tandem, H art, I lore/text, J doc hygiene, **K exploit-hunter pass + workspace cleanup (branches, 24 worktrees, qa runs), last, after everything** (kr0 2026-11-10).

kr0 final answers 2026-11-10 02:47Z: D101 Accepted (yes); D99's Netsight cast meter DROPPED entirely for now (parked in proposals), Bandwidth x1.5 kept; D100 Accepted as Ping (marker) + Trace (R ability) only; D97 Accepted as changed: standing still drains combo faster, NO Bandwidth penalty. All folded into the GDD, none built. D97 is built in workstream D. Fresh-session entry point: HANDOFF.md on main.

**How to apply:** build threads may start for cleared workstreams, at most 3 at once, after the machine move (kr0 switching Windows -> Ubuntu, see [[metr0niks-machine-move-2026-11-10]]). Related: [[metr0niks-hardlight-direction-2026-11-08]], [[metr0niks-review-desk]].
