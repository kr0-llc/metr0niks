# Handoff: pick up Metr0niks in a fresh clone and session (2026-11-10)

> **Historic (2026-11-10).** This was the Windows-to-Ubuntu hand-off. For where things stand now, read [BOARD.md](BOARD.md); setup steps below still hold.

kr0 is moving from Windows to Ubuntu and will start from a fresh clone and a new Claude session. This page is the one place to start. Everything below is on `main`.

## 1. Set up the machine

Follow [research/2026-11-10-machine-migration.md](research/2026-11-10-machine-migration.md):

1. `git clone https://github.com/kr0-llc/metr0niks && cd metr0niks`
2. `git config core.hooksPath .githooks && git config core.autocrlf input`
3. `npm ci && npm test` (must print all checks ok)
4. Install the Unity version in `unity/ProjectSettings/ProjectVersion.txt`, sign in, open `unity/`.
5. Re-enter secrets by hand: `GEMINI_API_KEY`, `butler login`, SSH keys.

Work that existed only on the Windows PC is on GitHub as `backup/windows-2026-11-10/*` branches. Never delete them without kr0.

## 2. Start the new session

Paste this as the first message:

> Read HANDOFF.md, CLAUDE.md and BOARD.md. Restore project memory from `archive/claude-project/memory/` if the project memory is empty. Then start the Hardlight master plan (`design/plans/2026-11-08-hardlight-plan.md`): launch up to three build threads in the order below, each through the metr0niks-crew skill. Update the device path in memory to the new Ubuntu folder.

## 3. Where things stand

- **Game:** Hardlight Raid plays end to end (title, garage, briefing, raid, Netsight, extract or Overtime, report). Playtester verdict on 2026-11-08: GO for an itch prototype build.
- **Plan:** [design/plans/2026-11-08-hardlight-plan.md](design/plans/2026-11-08-hardlight-plan.md), **approved by kr0 on 2026-11-10 with changes**. Every workstream A to J is cleared. K runs last.
- **Decisions settled on 2026-11-10** ([decisions/gdd-decisions.md](decisions/gdd-decisions.md)):
  - GDD-D101 Accepted: after wave 4 a beacon lights the far extraction point. Holding E there for 2 s drops the wave-5 boss on it. When the boss dies, the team holds the zone for 60 s, then picks Extract or Overtime. Replaces D94 (rejected) and D96.
  - GDD-D100 Accepted: the middle-click crew marker is **Ping** and the R ability is **Trace**.
  - GDD-D99: Bandwidth gains rise by half. The Netsight cast meter is **dropped** for now and parked in `design/proposals.md`.
  - GDD-D97 Accepted as changed: standing still drains the combo faster, with **no Bandwidth penalty**.
  - D90 (first-raid opener and tips with a Show tips setting) and D98 (Tandem, +50% damage plus juice) Accepted. D95 (uplink hack) Rejected.
  - **None of these are built yet.**
- **Review Desk:** the service on kr0-linux, https://kr0-home.tail0245a1.ts.net:4317 (Tailscale), is the one page for kr0's marks (`review/README.md`). It pulls main every minute; there is nothing to rebuild or publish. The claude.ai artifact is retired.

## 4. Order to start (at most 3 build threads at once, never two on the same files)

| First wave | Workstream | Owns |
| --- | --- | --- |
| 1 | A fix pass (HUD footer, sniper timing, drone colour, HUD overlaps, pod heal 40%, .meta files) | `HlHud.cs`, `RulesProfile.cs` |
| 2 | B readable threats (walker ram wind-up, sniper tell) | enemy views |
| 3 | I lore and text, or H art (no code) | `lore/_proposed`, `content/text/_proposed`, `art/` |

Then C (first raid, garage clarity, tips) after A; D (extraction zone GDD-D101, plus D97's standing-still combo drain) owning `Raid.cs` and `HlGame.cs`; E (Bandwidth x1.5, Ping and Trace renames); F (verify the salvage crate in play); G (co-op revive, then Tandem); J (doc hygiene). **K last:** one exploit-hunter pass over the new rules, then workspace cleanup (branches, worktrees, QA run folders), deleting only what kr0 approves.

## 5. Still open for kr0

- K: which old branches may be deleted once the verifier lists them.
- Older desk items kr0 left for later (art questions `q-art-*`, sounds, kit cuts). See the Review Desk.

## 6. Where memory and project files live

- `archive/claude-project/memory/`: copies of the project memory files as of 2026-11-10 (MEMORY.md is the index).
- `archive/claude-project/project-files/`: project files that were not already in the repo.
- The rules file is `CLAUDE.md`; the crew runbook is `.claude/skills/metr0niks-crew/SKILL.md`.
