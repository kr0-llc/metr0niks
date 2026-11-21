# Project status data

Feeds the **Project status** dashboard (https://claude.ai/artifact/Bq3TTQsLwz2TBrdWG4kL6k), kr0's at-a-glance page for the Claude desktop Custom view: threads and what each waits on, what waits on kr0, parked branches, builds, Review Desk counts.

- `threads.json`: a snapshot of the project's threads (the repo cannot read the project's thread list). A thread rewrites it from `list_threads` and each thread's last message: `state` working | needs_you | review_ready | done, one `waits_on` line, `asks` for kr0, plus `parked` branches, `builds` and `extra_asks` from BOARD's Open for kr0.
- `node tools/status/build.mjs [--ref origin/main]` writes `.cache/status/{threads,asks,branches,builds,desk}.json` (`{rows, meta}`): desk questions from `review/questions.json`, Proposed rows from the decision logs, ahead/behind of each parked branch and main's head from git.

Refresh: update `threads.json`, run the build, then upload each file to the artifact (Artifact publish, `url`, `asset: true`) and point its dataset (`datasets/<id>` `source.url`, `updated`) at the new `/_blob/<id>` with ArtifactData. Nothing on the page is live: every figure is as of the last refresh, shown on the page.
