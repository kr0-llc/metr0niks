---
name: metr0niks-crew
description: How Claude runs the Metr0niks agent crew by default - which agents a request needs, in what order, how to launch each one locally and in cloud threads, what each hands to the next, and when a slice is Done. Load at the start of any Metr0niks task that changes the repo.
---

# Metr0niks crew

Claude is the orchestrator. It does not build, review or audit a slice itself: it picks the route below, launches each agent in `.claude/agents/` with its own context, passes the hand-off, and reports to kr0. kr0 owns every decision (rules, canon, kept art, anything outward-facing).

## 1. Pick the track, then the route

Two tracks. Decide first, and write one line on `BOARD.md` saying which track and why when it is not obvious.

**Full crew** (architect, implementer, juicer if there is a Player moment, reviewer, verifier, plus the specialists the plan names) when ANY of these holds:
- It touches `Sim/` (rules, determinism), `Net/` or the network protocol (a `HlBuild.Protocol` bump), the save format, or economy and progression numbers.
- It spans more than one system (for example sim, UI and net) or more than about 3 files of game logic.
- It is a new feature or mechanic, a GDD rule change, or a new playable slice.
- It carries co-op or desync risk.

**Quick fix** for everything else: a bug fix, a UI, text or layout tweak, tuning a view-only value, a dev tool or build script change, docs. Hand it straight to ONE coder agent (the implementer on a smaller model, for example Sonnet) with a tight brief: the files, the fix, the scoped test to run. No architect, no juicer, no reviewer. Claude checks the diff, runs compile and the scoped tests, then pushes. If the fix turns out to touch a full-crew trigger above, stop and escalate to the full crew. When unsure, take the full crew and say so.

The table below picks the route inside the full-crew track and covers the non-code requests.

| Request | Route | Notes |
| --- | --- | --- |
| Playable slice (anything with a Player moment) | architect, specialists in `plan` mode, implementer, juicer, reviewer, verifier, game-feel in `build` mode | The full pipeline. Done needs tests and a game-feel verdict that is not `block` |
| Feature or tool with no Player moment | architect, implementer, reviewer, verifier | Skip the juicer and the fun gate |
| Quick fix (no full-crew trigger, see above) | one implementer on a smaller model, no other agent | Claude checks the diff, runs compile and scoped tests, pushes |
| Rule, number or name change | architect only, then stop | A Proposed decision row; nothing is built until kr0 accepts |
| Audit of a doc, concept or direction | exploit-hunter, narrative-consistency and game-feel, whichever the question touches, in `audit` mode, in parallel | Briefs per `tools/schemas/README.md`; you summarise their verdicts |
| Dialogue, quest, item or codex text, or NPCs (voice profile, backstory, relationship flags) | **Generate 5, keep 3:** lore-writer in `generate` mode, critic, `npm run lore:critic` keeps 3 per slot; narrative-consistency on the kept batch when it adds or changes lore | Everything stays `proposed` until kr0 accepts; kr0 picks from the 3 in-page |
| Lore question from an agent, or lore and RAG curation | lore-writer in `answer` or `curate` mode | Curate runs `npm run rag:eval` (skill `rag-eval`) |
| New art | art-director (its full per-run image cap as variations of one view, where credits allow), critic on the drafts against canon sheets and the style guide, review page with the 3 kept | Spec, drafts, review page; kr0 marks keep, fix or drop |
| Level layout (networks, districts, building types), worked out in Metro Lab and graduated to a hand-built Hardlight map | city-planner (the level-design specialist) before the architect, then the usual route; city-planner again in review mode on the verifier's captures | It owns `design/city-planning.md` and contributes to `design/level-design.md`. Generated output is a draft only: Hardlight ships a few hand-designed maps from the kr0 kit and the Foundry kits, no generated maps (kr0 2026-11-23). Its checks become EditMode tests |
| Look of the game (shaders, outlines, hatching, materials, animation feel) | tech-artist in `review` mode; then the usual route with tech-artist as the builder of claimed look files, art-director checks captures against canon | Reviews are read-only; edits only in files the plan claims |
| Play test a Hardlight build (difficulty, feel, UI/UX), after a verified push and before kr0 plays | playtester (kiter, ace and hands-on passes, dev console scenarios); findings go to the implementer and juicer | Read-only on code; reports in `feedback/synthetic/qa/` |
| Look for broken visuals in a level or scene (see-through walls, floating or sunk props, seams, pink shaders), after a level or material change and on kr0's feedback screenshots | visual-critic (capture and probe sweep, both looks) | Read-only; report in `feedback/synthetic/visual-critic/`, fixes go to the implementer or tech-artist |
| Break a Hardlight build, only when kr0 asks (in no default route; a thread may recommend a run) (SEE: crashes, softlocks, NaN, sequence breaks, exploits, desyncs) | anomaly-hunter in `plan` or `audit` mode (scenarios, `setup` lines and `check` from the QA runbook, `design/prototypes/hardlight.md` Dev tools), run on main; bugs go to the implementer with a repro scenario, exploits to exploit-hunter as a brief | Read-only on code; reports in `feedback/synthetic/qa/`, repros of bugs in `feedback/synthetic/qa/repro/`, break-plan scenarios in `feedback/synthetic/qa/plans/`. `play` mode only on kr0's go (no autopilot runs until kr0 lifts the rule) |
| What to build next, or "build something from the backlog" | `npm run gap` picks the top gap (section 3a), then the route above that fits it, with the gap brief as the architect's input | `--build claude` lets the gap agent write a small, view-only gap itself (Sonnet, Read/Edit/Write only, its own Unity test loop); the reviewer and verifier still run after it |
| GDD update: kr0 accepted a decision, a push landed a rule, a backlog row got built, a milestone trim, or an agent finds the GDD wrong | gdd-keeper in `fold`, `land`, `trim`, `lint` or `docs` mode; reviewer on its diff for a fold or trim | Agents never edit `design/gdd.md` or `backlog.md` themselves; they hand the keeper the decision id or finding. Unaccepted rule changes go to the architect for a Proposed row |
| Question, research note, board or doc tidy | none | Answer or edit directly. The crew is for changes to the game |

The architect's **Specialists** line overrides the defaults above for that slice. When the route is unclear, take the larger one and say which you chose on `BOARD.md`.

## 2. Launch an agent

- **Local Claude Code:** the Agent tool lists the crew by name. Use `subagent_type: "<agent>"`.
- **Cloud threads:** the Agent tool lists only built-in types, so `subagent_type: "architect"` fails with "Agent type not found" (confirmed 2026-11-02; the project's `.claude/skills/` are not listed either). Launch `general-purpose` instead and build the prompt from three parts, in this order:
  1. The agent file's body (everything after its front matter), read fresh from `.claude/agents/<agent>.md`.
  2. `Your tools are limited to: <its tools line>. Do not use any other tool, even if it is available.` The `tools` line is a hard limit locally; in the cloud only this sentence enforces it, so never leave it out. The implementer has no line and keeps every tool.
  3. The task: the thread's ask in kr0's words, the plan's `BOARD.md` heading, and the previous agent's hand-off.
- **RAG context, every launch (local and cloud).** Before launching any agent, run `npm run rag:context -- "<the task in a sentence>" --for <agent> [--ids <lore ids the task names>]` and paste its output at the top of the agent's prompt. It always loads the world rules (premise, tone, names, voice, lengths, banned; the ink pillars and palette for visual agents), then the sections that answer the task with path:line and status, the art to use (canon image paths with tags, reference page, what the image shows, drafts marked not canon) and an NPC card for every character it names (voice profile, backstory, relationship flags). For a unit, frame or place the task names, also add `npm run art:find -- "<subject>" --k 6` (for the city-planner, `npm run art:find -- "megacity district"`), and `npm run lore:ask -- "<terms>"` for anything the pack misses. Several agents (architect, city-planner, game-feel) have no Bash and cannot query the RAG themselves; this is how they see rules, lore, reference sheets and approved concept art. `art canon` hits are the only art an agent may use as reference.
- **Generate 5, keep 3.** (1) The generator (lore-writer `generate`, or art-director) writes 5 candidates per slot. (2) The critic, a separate subagent, loads the RAG context, checks each candidate against the docs and writes verdicts. (3) `npm run lore:critic -- <file>.candidates.yaml --keep 3 --verdicts feedback/synthetic/critic/<request_id>.verdicts.json` drops every fail and keeps the best 3 per slot. (4) If a slot has fewer than 3, the generator gets the critic's `avoid` list for one more round (at most 2 rounds). (5) kr0 picks from the kept ones in-page; nothing is canon until kr0 says so.
- **Skills** in `.claude/skills/` (this one, `metr0niks-unity`, `rag-eval`, `game-feel`, `game-balance`, `gdd-designer`) are loaded by name locally. In the cloud, read `.claude/skills/<name>/SKILL.md` with the Read tool, and tell subagents to do the same.
- **Unity steps** (`unity recompile`, EditMode and PlayMode tests, play checks, captures) need kr0's PC. A cloud thread runs them through a Remote Control session on kr0's device, or hands the slice to a local session; it never claims a Unity result it did not see.

## 3. Run order and hand-offs

One builder at a time; specialists may run in parallel. Each agent ends with a note under the slice's plan on `BOARD.md`, and the next one starts from it.

| Step | Hands on |
| --- | --- |
| architect | Plan (at most 15 lines), claimed files, **Player moment**, **Fun criteria**, **Specialists** line |
| specialists, `plan` | Report pairs in `feedback/synthetic/<agent>/`; the architect folds findings into the plan |
| implementer | Changed files, tests added, `Sim events for the juicer:` |
| juicer | **Feedback map** and matching `Sim/` diff hashes |
| reviewer | Findings, newest problem first; **one round per slice** (kr0 2026-11-23): must-fix items go back to the implementer once, minor items (polish, naming, small gaps) go into the next slice's plan, never a second round. Left after that: Open questions for kr0 |
| verifier | Test output, captures, play log; game-feel brief in `build` mode; push to main; then gdd-keeper in `land` mode when the push builds a GDD rule or backlog row |
| game-feel, `build` | Verdict; `block` sends the slice back to the architect |

### 3a. The gap agent (`tools/gap`, `npm run gap`)

The crew's sense step. It reads `design/gdd.md` and `design/backlog.md`, probes `unity/Assets` for each requirement (curated probes in `tools/gap/probes.json`), and scores every gap with `priority_score()`: player value over effort, down-weighted for sim files (goldens re-record), BOARD.md claims, unmet dependencies, and to almost nothing when a planned file is changed on another live branch.

- **Before planning:** run `npm run gap` and give the architect the top rows of `gaps.md` and the gap's brief. Pass `--avoid <prefixes>` for files kr0 or the coordinator says another thread holds.
- **Claims:** before the architect's Claims line lands on `BOARD.md`, run `npm run gap -- --check-claims <paths>` (the architect has no Bash; paste the result). `HELD` means another branch changes that file now: re-plan or wait.
- **After a push:** the verifier runs `npm run gap` and lists, in its BOARD note, backlog rows the code now has (move them to the GDD) and GDD sections with no evidence.
- **Building:** `--build claude` runs a builder limited to the gap's `touches` files and loops on its probes and Unity test until met (at most `--max-iter`). Its result is a draft for the reviewer, never Done on its own. Add probes and a plan to `probes.json` when the architect plans a backlog item, so the next scan knows it.

### 3b. Unity tests: fast and once (kr0 2026-11-23)

Measured 2026-11-23 on kr0-linux: each batchmode Editor start costs 22 to 46 s on a warm Library (more under load), a stale Library costs 4 to 8 minutes of import plus 90 s of script compile, a few classes run 2 to 15 minutes on their own, and one Editor per class turned a 12-class check into 8 minutes. So:
- **Only `npm run utest`** (`tools/utest/README.md`) for EditMode and PlayMode tests, never one `unity test` per class and never `unity command test run` for a whole suite. It picks the classes a diff needs (`--changed`), skips classes that already passed on the same `unity/` tree (shared cache: a docs or BOARD commit keeps the key), and runs the rest as one Editor per shard in parallel in the warm pool folders `~/Developer/Metr0niks-run-<n>` (`--no-here` keeps your own Editor out of it).
- **Scoped while building, full once.** Implementer and juicer run `--changed`; the reviewer reads the utest output in the hand-off instead of re-running it; the verifier runs `--changed` and, only at the last slice of a set that lands together, `--final` once (never `--nightly` unless kr0 asked). Never a full suite on a tree that already passed one.
- **One review round per slice.** One reviewer pass, one fix pass, one verify. Minor items fold into the next slice's plan.
- **Conserve tokens (kr0 2026-11-29).** Test per slice, then iterate on feedback. No auto-testing for every little change. No nightly tier by default: `[Category("Nightly")]` classes and PlayMode run only when kr0 asks or before a release kr0 asked for. The verifier's play check never turns on the autopilot: it plays with scripted input or dev console `setup` and scenario lines, takes one capture and reads the console errors.
- **Land related slices together**: slices that touch the same pins (protocol, goldens) land as one build bump, so main does not force re-merge and re-run for each.
- Leave interactive Editors for play checks and captures; close them when idle.

## 4. Keep the agents honest

- The reviewer and the specialists always run as separate subagents, never as the orchestrator wearing their hat: one Claude grading its own work is the failure this crew exists to stop.
- Give each subagent only what its file says to read. Do not paste your own conclusions into a reviewer's or specialist's prompt; give it the diff, the plan and the brief.
- Check what comes back: a specialist report must pass `node tests/crew/report-check.mjs`; a builder's claim of green tests needs the output.
- A thread that moves, renames or retires a folder, file, service or agent fixes every doc that names it in the same commit. `npm run docs:renames` checks it (the pre-push hook runs it). At every milestone trim, run gdd-keeper in `docs` mode for the stale facts paths cannot show.
- Stop and ask kr0 when an agent hits a "kr0 decides" line: a rule, canon, a new package, kept art, a delete, anything outward-facing.

## 5. Tell kr0

Anything that needs kr0's mark or answer goes on the **Review Desk** (`review/README.md`): set the art spec to `review`, put lore or text in `_proposed/`, a decision row as Proposed, or a question in `review/questions.json`; then push. Do not sync the desk yourself: sync only when kr0 asks, done by a thread running `npm run review:sync` and following its plan (kr0's Sync now button on the desk fires a sync task; threads never fire it). Do not tell kr0 it is on the desk until a sync has published it (the desk header shows the commit it was built from). Before planning, `npm run review:list` and read new marks: ArtifactData list `submissions` (status `new`) and `marks` on the desk, then `npm run review:apply`, then set those submissions `received` (review/README.md, Submitting and reading marks). kr0 stages marks and presses Submit, which pings a project thread; never act on the `drafts` collection, which kr0 has not sent. Never build a separate review or marks page.

When kr0 asks for a status check, also check the Review Desk for open items (`npm run review:list`, unmarked items, open questions) and report them with the status.

Mirror the route as the thread's checklist (one line per agent) so kr0 sees which step is running. Reply when a slice is Done, blocked, or needs a decision, with the captures attached as images kr0 can open on a phone.

## 6. Where specs live (GDD-D82)

- `design/gdd.md` is the game as it plays (Hardlight is the game, 2026-11-15, GDD-D113): rules, controls, UI, art direction and lore in game metres, with no decision ids, dates, file names, code names or dev tools. Designed but unbuilt content lives in `design/backlog.md` until it is built.
- `design/prototypes/<name>.md` holds everything specific to one build (Hardlight, Voxel2): stack, look, scale, controls, settings, dev tools, tests and known gaps. Index: `design/prototypes/README.md`. A new prototype gets a spec, a README row and an `INDEX.md` row.
- `design/tdd.md` is the general technical design; each build's technical design is `design/prototypes/<name>-tdd.md` (TDD-D31). The old voxel browser TDD is frozen in `design/legacy/`.
- Give every agent the spec and the TDD of the prototype it works on along with the GDD and general TDD sections it needs. The RAG context carries both (`rule` and `prototype` hits).
- A rule that changes is a GDD decision for kr0; a build fact that changes is an edit to the spec. Reviewers flag build or aesthetic wording found in the GDD.
