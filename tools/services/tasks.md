## On claude.ai (scheduled tasks)

Each run starts a new thread in the Metr0niks project. kr0 can switch them on or off, run or change them on claude.ai (a thread cannot edit a project task's prompt). Ids are in `review/desk.json`.

| Task | What it does | When | Instructions it follows |
| --- | --- | --- | --- |
| Metr0niks Review Desk submit (`notify`) | Transcribes kr0's submitted desk marks and routes them to their threads; also triages new web feedback pushed by `metr0niks-feedback-push` and routes it through the coordinator | when kr0 presses Submit on the desk (or Ping Claude) | [review/README.md](../review/README.md), Submitting and reading marks |

The Review Desk sync task was deleted on 2026-11-23 (kr0): the desk is synced only when kr0 asks, by a thread running `npm run review:sync` (review/README.md, Sync).
