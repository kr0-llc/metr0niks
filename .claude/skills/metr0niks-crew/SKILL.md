---
name: metr0niks-crew
description: How Claude runs the Metr0niks agent crew by default - which agents a request needs, in what order, how to launch each one locally and in cloud threads, what each hands to the next, and when a slice is Done. Load at the start of any Metr0niks task that changes the repo.
---

# Metr0niks crew

Claude is the orchestrator. It does not build, review or audit a slice itself: it picks the route below, launches each agent in `.claude/agents/` with its own context, passes the hand-off, and reports to kr0. kr0 owns every decision (rules, canon, kept art, anything outward-facing).

## 1. Pick the route

| Request | Route | Notes |
| --- | --- | --- |
| Playable slice (anything with a Player moment) | architect, specialists in `plan` mode, implementer, juicer, reviewer, verifier, game-feel in `build` mode | The full pipeline. Done needs tests and a game-feel verdict that is not `block` |
| Feature or tool with no Player moment | architect, implementer, reviewer, verifier | Skip the juicer and the fun gate |
| Small fix (one file, no rule change, under about 30 lines) | implementer, reviewer, verifier | Skip the architect; the reviewer still reads it cold |
| Rule, number or name change | architect only, then stop | A Proposed decision row; nothing is built until kr0 accepts |
| Audit of a doc, concept or direction | exploit-hunter, narrative-consistency and game-feel, whichever the question touches, in `audit` mode, in parallel | Briefs per `tools/schemas/README.md`; you summarise their verdicts |
| Dialogue, quest, item or codex text | lore-writer, then narrative-consistency | Everything stays `proposed` until kr0 accepts |
| New art | art-director | Spec, drafts, review page; kr0 marks keep, fix or drop |
| City layout in a level lab or level (networks, districts, building types) | city-planner before the architect, then the usual route; city-planner again in review mode on the verifier's captures | It owns `design/city-planning.md`; its checks become EditMode tests |
| Look of the game (shaders, outlines, hatching, materials, animation feel) | tech-artist in `review` mode; then the usual route with tech-artist as the builder of claimed look files, art-director checks captures against canon | Reviews are read-only; edits only in files the plan claims |
| Play test a Hardlight build (difficulty, feel, UI/UX), after a verified push and before kr0 plays | playtester (kiter, ace and hands-on passes, dev console scenarios); findings go to the implementer and juicer |
| Question, research note, board or doc tidy | none | Answer or edit directly. The crew is for changes to the game |

The architect's **Specialists** line overrides the defaults above for that slice. When the route is unclear, take the larger one and say which you chose.

## 2. Launch an agent

- **Local Claude Code:** the Agent tool lists the crew by name. Use `subagent_type: "<agent>"`.
- **Cloud threads:** the Agent tool lists only built-in types, so `subagent_type: "architect"` fails with "Agent type not found" (confirmed 2026-11-02; the project's `.claude/skills/` are not listed either). Launch `general-purpose` instead and build the prompt from three parts, in this order:
  1. The agent file's body (everything after its front matter), read fresh from `.claude/agents/<agent>.md`.
  2. `Your tools are limited to: <its tools line>. Do not use any other tool, even if it is available.` The `tools` line is a hard limit locally; in the cloud only this sentence enforces it, so never leave it out. The implementer has no line and keeps every tool.
  3. The task: the thread's ask in kr0's words, the plan's `BOARD.md` heading, and the previous agent's hand-off.
- **RAG context, every launch (local and cloud).** Before launching any agent, run `npm run lore:ask -- "<the task's key terms>" --k 8` and `npm run art:find -- "<subject>" --k 6` for every unit, frame and place the task names (for the city-planner, also `npm run art:find -- "megacity district"`). Paste the hits (id, status, path, and for art the canon paths and reference page) under a `RAG context:` heading at the top of the agent's prompt. Several agents (architect, city-planner, game-feel) have no Bash and cannot query the RAG themselves; this is how they see rules, lore, reference sheets and approved concept art. `art canon` hits are the only art an agent may use as reference.
- **Skills** in `.claude/skills/` (this one, `metr0niks-unity`, `game-feel`, `game-balance`, `gdd-designer`) are loaded by name locally. In the cloud, read `.claude/skills/<name>/SKILL.md` with the Read tool, and tell subagents to do the same.
- **Unity steps** (`unity recompile`, EditMode and PlayMode tests, play checks, captures) need kr0's PC. A cloud thread runs them through a Remote Control session on kr0's device, or hands the slice to a local session; it never claims a Unity result it did not see.

## 3. Run order and hand-offs

One builder at a time; specialists may run in parallel. Each agent ends with a note under the slice's plan on `BOARD.md`, and the next one starts from it.

| Step | Hands on |
| --- | --- |
| architect | Plan (at most 15 lines), claimed files, **Player moment**, **Fun criteria**, **Specialists** line |
| specialists, `plan` | Report pairs in `feedback/synthetic/<agent>/`; the architect folds findings into the plan |
| implementer | Changed files, tests added, `Sim events for the juicer:` |
| juicer | **Feedback map** and matching `Sim/` diff hashes |
| reviewer | Findings, newest problem first; at most 3 rounds, then Open questions for kr0 |
| verifier | Test output, captures, play log; game-feel brief in `build` mode; push to main |
| game-feel, `build` | Verdict; `block` sends the slice back to the architect |

## 4. Keep the agents honest

- The reviewer and the specialists always run as separate subagents, never as the orchestrator wearing their hat: one Claude grading its own work is the failure this crew exists to stop.
- Give each subagent only what its file says to read. Do not paste your own conclusions into a reviewer's or specialist's prompt; give it the diff, the plan and the brief.
- Check what comes back: a specialist report must pass `node tests/crew/report-check.mjs`; a builder's claim of green tests needs the output.
- Stop and ask kr0 when an agent hits a "kr0 decides" line: a rule, canon, a new package, kept art, a delete, anything outward-facing.

## 5. Tell kr0

Mirror the route as the thread's checklist (one line per agent) so kr0 sees which step is running. Reply when a slice is Done, blocked, or needs a decision, with the captures attached as images kr0 can open on a phone.
