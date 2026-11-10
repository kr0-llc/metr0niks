---
name: metr0niks-unity-worktrees
description: kr0 enabled git worktrees (2026-11-02); each Unity thread uses its own worktree + Editor, handled autonomously
metadata:
  type: feedback
  modified: 2026-11-02T01:40:26.638Z
---

On 2026-11-02 kr0 enabled git worktrees for Metr0niks and said multi-Editor work must be "handled autonomously".

**Why:** one shared Unity Editor on kr0's PC blocked parallel threads; kr0 doesn't want to set it up by hand.

**How to apply:** a thread that needs Unity creates its own worktree on kr0's PC (`git worktree add ../Metr0niks-<thread> -b <branch>` from F:\Developer\Metr0niks), opens `<worktree>/unity` in its own Editor, points its Remote Control session and `unity` CLI at that path, merges back to main in small commits, then removes the worktree. Don't ask kr0 to do these steps. Claim scenes/ProjectSettings on BOARD.md; they merge badly. kr0 (2026-11-02 06:29Z): use multiple Editors in parallel when possible, at most 3 at once across all threads, one per worktree. See [[metr0niks-six-concepts]].
