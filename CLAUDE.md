# Metr0niks

A co-op mech extraction game by kr0. kr0 owns every decision. This is the only rules file: keep it under 100 lines.

## Brand

Write kr0 and Metr0niks with a zero. Wherever the name is styled, the 0 is pink (`#ff4f9a`).

## Every session

1. Read `BOARD.md`: the goal, who owns which files, what is open.
2. Read only the sections of `design/gdd.md` (the game as it plays: Hardlight is the game; no decision logs or tech details) and `design/tdd.md` (general) your task needs, plus the spec and TDD of the prototype you work on in `design/prototypes/`.
3. Load the `metr0niks-crew` skill (in a cloud thread, Read `.claude/skills/metr0niks-crew/SKILL.md`) and pick a track. **Full crew** when the change is large: it touches `Sim/`, `Net/`, the save format or economy numbers, spans more than one system or about 3 files of game logic, is a new mechanic or slice, a GDD rule change, or carries co-op risk. **Quick fix** for the rest (bug, UI or text tweak, view-only tuning, tools, docs): one coder agent on a smaller model, no architect, juicer or reviewer; Claude checks the diff and runs compile and scoped tests. Escalate to the full crew if a quick fix hits a full-crew trigger. kr0 does not need to ask for the crew. **One review round per slice** (kr0 2026-11-23): one reviewer pass, one fix pass, one verify; minor items fold into the next slice. **Tests are a pyramid** (kr0 2026-11-23, `tests/sim/README.md`): (0) `npm test`, node, every push (the pre-push hook also runs the sim classes the pushed commits pick; after the push the main-tip gate, `tools/maintip/README.md`, runs the tip's scoped sim and Unity classes and writes BOARD.md); (1) sim tier, `npm run simtest`: every engine-free EditMode test (Core, Gen, Sim rules, maps, relays, hazards, economy) under plain `dotnet test`, no Editor, run on every rules change; (2) fast Unity tier, `npm run utest` (`tools/utest/README.md`; batch runs and builds go through the Unity CLI: `unity test`, `unity build`, `unity run`), views, HUD, kit, Net, which leaves tiers 1 and 3 out: `--changed` while building, `--final` once at a slice set's last check, never a full suite twice on one tree; (3) nightly, `[Category("Nightly")]` classes (autopilot, seed sweeps, long raids) and PlayMode: `simtest -- --nightly`, `utest -- --final --nightly`, only when kr0 asks or before a release kr0 asked for (kr0 2026-11-29: conserve tokens, test per slice then iterate on feedback, no auto-testing for every little change, no nightly runs by default). Keep rules tests free of view types so they stay in tier 1. **Editor cap (kr0 2026-11-23): at most 6 Unity Editors on kr0-linux, batch runs and builds included, at most 3 of them utest runners.** Run `npm run editor:slot -- --project <unity dir>` before `unity open` or any other Unity start and wait for it; utest and the web deploy wait on their own; the sentinel closes orphaned, hung, extra and dialog-stuck ones and moves leftover scene backups aside (`tools/editors/README.md`).
4. Finish by updating `BOARD.md`. When kr0 asks for a status check, also check the Review Desk (`npm run review:list`: unmarked items, open questions; `npm run feedback:pending`: marks and priorities waiting to be routed) and report them.

## The team

Five core agents run in order: architect, implementer, juicer, reviewer, verifier (slices with no Player moment skip the juicer; a quick fix is one implementer alone, step 3). Twelve specialists run when the plan's **Specialists** line names them. All live in `.claude/agents/`. Claude orchestrates them and never grades its own work: the reviewer and specialists are always separate subagents. No CrewAI. Cloud threads cannot call the agents by name; launch `general-purpose` with the agent file and its tool limit as the prompt (crew skill, section 2). Any Unity work loads the `metr0niks-unity` skill.

| Agent | Job | Writes |
| --- | --- | --- |
| architect | Plans the change against the GDD and TDD | A plan on `BOARD.md`; a decision row if a rule changes |
| implementer | Builds the plan, with a test per rule it touches | `unity/Assets/Hardlight/{Sim,Gen,Net,Runtime,Shaders,Tests}`, `unity/Assets/Core/{Campaign,Det,Profile,Rules,Tests}`, `tests/` |
| juicer | Feel layer in views only: hit-stop, camera, particles, audio; never `Sim/` | `unity/Assets/Hardlight/{Runtime,Shaders}` |
| reviewer | Synthetic feedback against the GDD and the plan, one round per slice | `feedback/synthetic/` |
| verifier | `npm test`, Unity tests, plays it, captures, hands evidence to game-feel | Pushes to main, updates `BOARD.md` |
| exploit-hunter | Finds farms, skips and stacks that break progression (read-only) | `feedback/synthetic/exploit-hunter/` |
| narrative-consistency | Flags lore vs motive vs rule contradictions (read-only) | `feedback/synthetic/narrative-consistency/` |
| game-feel | Pacing, rewards, agency; the fun gate for gameplay slices (read-only) | `feedback/synthetic/game-feel/` |
| lore-writer | The lore agent: drafts text and NPCs (voice, backstory, relationship flags) from the lore bible, answers lore questions, curates the bible and the RAG (`npm run rag:eval`); may co-write with Gemini | `lore/_proposed/`, `content/text/_proposed/` |
| critic | Adversarial check of generated text and art against the game docs; generate 5, keep 3 (`npm run lore:critic`) (read-only) | `feedback/synthetic/critic/` |
| art-director | Art specs, drafts (Scenario, Gemini) inside a credit budget, review pages; never makes art canon | `art/` |
| city-planner | Level-design specialist: Metro Lab layouts (connected road and rail networks, districts, building types) that graduate to hand-built Hardlight maps via `design/level-design.md`; generated output is a draft only | `design/city-planning.md`, city sections of `design/level-design.md`, `feedback/synthetic/city-planner/` |
| tech-artist | Unity visuals: URP shaders, renderer features, outlines, hatching, materials, animation playback; reviews the look against canon art, builds only claimed files, never `Sim/` | `feedback/synthetic/tech-artist/`; claimed `unity/Assets/*/{Shaders,Ink,Runtime}` |
| visual-critic | Read-only sweep for broken visuals (see-through walls, floating props, seams, pink shaders) by capture and probe, also on kr0's feedback screenshots | `feedback/synthetic/visual-critic/` |
| playtester | Plays single player like a skilled human (kiter, ace, hands-on screenshot passes, dev console scenarios); difficulty and UI/UX report, read-only on code | `feedback/synthetic/qa/`, `art/hardlight/playtest/` |
| gdd-keeper | Owns the GDD text: folds accepted decisions, drops In progress and Planned tags when a rule lands, moves built backlog rows in, trims the decision log, lints for build detail, ids, duplicates and contradictions, and (`docs` mode) the rules docs for stale facts; never changes a rule kr0 has not accepted. Other agents delegate GDD edits to it | `design/gdd.md`, `design/backlog.md`, decision Status and trims, `feedback/synthetic/gdd-keeper/` |
| anomaly-hunter | Break-it QA (EA's SEE): plays to break, not to win; crash, softlock, NaN, sequence, exploit and desync oracles, a repro scenario for each bug a scene reaches; in no default route: runs on main only when kr0 asks (a thread may recommend a run); plan and audit, play only on kr0's go; read-only on code | `feedback/synthetic/qa/` (`repro/`, `plans/`) |

The gap agent (`npm run gap`, `tools/gap/`) is the crew's sense step: it finds what the GDD and backlog promise that the code lacks, scores it, and checks claims against live branches (`--check-claims`); crew skill, section 3a.

The three read-only specialists take a YAML brief and write a JSON report checked by `npm test` (`tools/schemas/README.md`). A gameplay slice is Done when tests pass and game-feel is not `block`.

## Folders

| Folder | What lives there | Who writes |
| --- | --- | --- |
| `design/` | `gdd.md` (the game's design, in game metres), `backlog.md` (designed, not built), `prototypes/` (a spec and a TDD per build: Hardlight, the game; Voxel2 and Metro Lab labs), `tdd.md` (general), `proposals.md`, `level-design.md`, `gdd-template.md` | architect, with kr0; `gdd.md` and `backlog.md` edits by gdd-keeper |
| `decisions/` | `gdd-decisions.md`, `tdd-decisions.md`, `lore-decisions.md`, and option papers | architect |
| `lore/` | The lore bible: the one source of truth for the fiction. Canon only by kr0 | kr0, architect; lore-writer in `_proposed/` |
| `content/text/` | Dialogue, quest, item and codex text, each line grounded in lore ids | lore-writer drafts, kr0 accepts |
| `tools/` | `rag/` (`npm run lore:ask`, `lore:get`, `lore:check`, `art:find` for reference sheets and approved concept art) and `schemas/` | implementer |
| `feedback/human/` | kr0's verdicts | kr0 (agents transcribe) |
| `feedback/synthetic/` | Reviewer and specialist reports | reviewer, specialists |
| `research/` | Research notes; map, district, kit and camera work reads `2026-11-21-mech-map-camera-guide.md` | anyone |
| `level-concepts/` | Level concepts (sibling of research/) | architect |
| `tuning-runs/` | Sweep records (`*.jsonl`) and `README.md`, the tuning history | verifier |
| `art/` | All art, checked in. `art/characters/<name>/reference.html` is that character's one clean reference | anyone making art |
| `unity/` | The build: `Assets/Hardlight` is the game, `Assets/Core` the shared engine-free rules | implementer |
| `tests/` | What `npm test` runs. `tests/reference-sim/` is the old prototype's rules engine | implementer |
| `archive/` | Old versions, trimmed decision rows, old tuning history. Never deleted | anyone trimming |
Every new or retired document gets a row in `INDEX.md`.

## Decisions

- Rows are `GDD-Dn`, `TDD-Dn` or `LORE-Dn`, newest first. Proposed until kr0 accepts or rejects.
- Ideas kr0 hasn't adopted go in `design/proposals.md`, never in the GDD.
- **Trim at each milestone:** fold accepted rows into the GDD/TDD text, keep the 10 newest in each log, move the rest to `archive/`. Trim `tuning-runs/README.md` and `BOARD.md` the same day; run gdd-keeper in `docs` mode.

## Pushing

- Trunk-based: push straight to main. No pull requests at this stage.
- `npm test` must pass (pre-push hook: `git config core.hooksPath .githooks`). CI comes later.
- Small commits that say what changed and why. A thread that moves, renames or retires a folder, file, service or agent fixes every doc that names it in the same commit (`npm run docs:renames`, run by the hook).

## Threads

- One thread per playable slice, titled by what it adds ("Metr0niks Warden fight"). Run as many threads as there are independent slices, never two on the same files. Claim files on `BOARD.md`. Consolidate and resolve finished threads promptly to save tokens.

## Art

- RAG: `tools/rag/README.md`. Every agent prompt starts with `npm run rag:context`.
- Reference art: start at `art/CANON.md`; lore: `lore/INDEX.md`. Both are generated (`npm run index:build`); rebuild when a spec or lore entry changes.
- Follow `art/README.md`: spec in `art/specs/`, drafts in `art/drafts/`, kr0's marks on the Review Desk, then canon. `art/bible.md` is the style.
- **Review Desk** (`review/README.md`): since kr0 2026-12-07 the desk kr0 uses is the slim artifact (`review/desk.json` `artifact`): open player feedback and decisions only, kr0 makes each call there and it saves in the page. When kr0 says "process the Review Desk calls", a thread runs `review/README.md`, Calls (export, `npm run desk:calls -- apply`, push, set the calls done), then rebuilds and republishes it. Never make a separate review or marks page. Ask kr0 something new in `review/questions.json`. The desk service (`tools/desk/`) still holds art, lore and text marks.
- Art is open: try new workflows and different models. Scenario MCP and the Gemini MCP (`@rlabs-inc/gemini-mcp`, needs `GEMINI_API_KEY`) are in `.mcp.json`; also `npm run art:gemini`.
- Check every asset into `art/`. Move to cloud storage only when the repo size becomes a problem.
- A character's `reference.html` shows only canon images. Never add drafts to it.
- Every animation run gets a review page in `art/characters/<name>/reviews/` (frame player, findings, kr0's marks).
- Rejected art moves to a `_retired/` folder next to it. Ask kr0 before deleting anything.

## Ask kr0 first

- Anything outward-facing: messages outside the project, new repos. Deploy a release build only when kr0 asks (no auto deploy). Deleting art or kr0's files. Changing a GDD rule kr0 has not called. Making lore canon. sudo, kr0's own Editor, the Editor cap.
- **Pre-authorised, no typed OK needed** (kr0 2026-12-07): starting or closing crew Editors and Remote Control sessions within the cap; pushing to main after tests; protocol bumps (`npm run reserve`), golden re-records and rebases; deleting runner-pool Library folders and worktrees the crew made; restarting crew services.

## Elsewhere

- kr0-llc/kr0-game-studio: the studio site (every old prototype and lab is playable there) and this project's full history.
