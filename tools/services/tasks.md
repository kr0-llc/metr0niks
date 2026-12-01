## On claude.ai (scheduled tasks)

Each run starts a new thread in the Metr0niks project. kr0 can switch them on or off, run or change them on claude.ai (a thread cannot edit a project task's prompt). Ids are in `review/desk.json`.

| Task | What it does | When | Instructions it follows |
| --- | --- | --- | --- |
| Metr0niks Review Desk submit (`notify`; retired artifact desk; deleted by kr0 2026-11-30. The desk service saves Submit to git itself and its routine "Review Desk submit" (API trigger) only notifies kr0) | Transcribes kr0's submitted desk marks and routes them to their threads; also triages new web feedback pushed by `metr0niks-feedback-push` and routes it through the coordinator | when kr0 presses Submit on the desk (or Ping Claude) | [review/README.md](../review/README.md), Submitting and reading marks |
| Metr0niks Review Desk sync - KEEP (`sync`; retired artifact desk only; the desk service pulls main every minute) | Rebuilds and republishes the Review Desk from main | only when kr0 presses Sync now in the desk header (no schedule; threads never fire it; kr0 2026-11-30, replacing the twice-daily task deleted 2026-11-23) | [review/README.md](../review/README.md), Sync |
