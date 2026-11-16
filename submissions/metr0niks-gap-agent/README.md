# Metr0niks gap agent: a goal-oriented coding agent

**Game:** Metr0niks, a co-op mech extraction game by kr0, built in Unity 6 (the playable build is called Hardlight). Renegade hackers rebuild war mechs, raid State districts and get out with the scrap.

**What the agent does:** it reads the game's design docs, scans the Unity code, finds what the design promises that the code does not have, scores those gaps with `priority_score()`, has the top one written, then re-scans and runs the Unity tests until the goal is met. It is now a standing part of the project's agent crew (`npm run gap`).

**What it built:** remappable keys. Every keyboard key the raid reads now goes through a key map that is saved to disk, and the arrow keys now move the legs as the design always said they should. It runs in the game: `HlInput` is the live raid input.

## 1. Source code

| File | What it does |
| --- | --- |
| [`tools/gap/gap-agent.mjs`](../../tools/gap/gap-agent.mjs) | The loop (sense, decide, act, check), the builder hand-off, the headless Unity test runner, the claim check |
| [`tools/gap/lib/requirements.mjs`](../../tools/gap/lib/requirements.mjs) | Reads `design/gdd.md` (every section is something the game should already do) and `design/backlog.md` (every row is designed but not built) into requirements |
| [`tools/gap/lib/scan.mjs`](../../tools/gap/lib/scan.mjs) | Indexes `unity/Assets/{Hardlight,Core}/**/*.cs` (360 files) and runs each requirement's probes |
| [`tools/gap/lib/claims.mjs`](../../tools/gap/lib/claims.mjs) | Finds which files other work holds: `BOARD.md` claim lines, and live branches in the other git worktrees |
| [`tools/gap/lib/score.mjs`](../../tools/gap/lib/score.mjs) | `priority_score()` |
| [`tools/gap/probes.json`](../../tools/gap/probes.json) | Hand-written evidence and a build plan per requirement |
| [`tests/tools/gap-agent-check.mjs`](../../tests/tools/gap-agent-check.mjs) | Offline tests, part of `npm test` |

Node 20, no packages. From the repo root:

```bash
npm run gap                                            # scan: the ranked gap table, nothing changes
npm run gap -- --build crew --avoid 'Hardlight/Sim,Hardlight/Gen,Core/Det'
npm run gap -- --resume <run dir>                      # after the builder: check and loop
npm run gap -- --check-claims 'Runtime/HlInput.cs'     # is anyone else changing these files right now?
```

### How the agent reasons

```mermaid
flowchart LR
    gdd[(design/gdd.md<br/>should be built)] --> R[Requirements]
    bl[(design/backlog.md<br/>designed, not built)] --> R
    R --> S[Gap detection<br/>probes over 360 C# files]
    code[(unity/Assets)] --> S
    S --> P["priority_score()"]
    board[(BOARD.md claims)] --> P
    wt[(other worktrees:<br/>live branches)] --> P
    P --> B[Brief for the top gap]
    B --> W[Builder writes code<br/>crew implementer or claude -p]
    W --> C{Re-scan + Unity<br/>EditMode tests}
    C -->|probes or tests fail:<br/>failures go in the next brief| B
    C -->|met| G{Goal reached?}
    G -->|no: next gap| P
    G -->|yes| done([Stop])
```

**Gap detection.** A requirement is "present" when every one of its probes (regular expressions a built feature leaves in the code) matches somewhere in `unity/Assets/Hardlight` or `Core`. Test folders don't count, unless a probe asks for a test. Curated probes live in `probes.json`. A requirement with none gets a weak guess from its title (`The Warden` becomes `\bWarden\b`) and is marked "guessed". The scan reports three lists:

- **Gaps**: backlog rows that are missing or partial.
- **Stale backlog**: rows the code already has. This run found "Saving to disk" (`HlSaveStore`) and "Reduced effects" (F8).
- **Regressions**: GDD sections with no evidence.

**`priority_score()`** (`lib/score.mjs`):

```
score = value x 10 / effort  x readiness x partial x deps x sim x inFlight x claimed x known
```

| Factor | Meaning |
| --- | --- |
| value | 1 to 5, what a player gets |
| effort | S 1, M 2, L 3, XL 5 |
| readiness | 0.6 if kr0 has not accepted the design |
| partial | 1.25 when part of it is already built |
| deps | 0 while a needed requirement is missing (the Warden's music needs the Warden) |
| sim | 0.6 for simulation code: co-op determinism and golden hashes must be re-recorded |
| inFlight | 0.05 when another live branch is changing a planned file right now |
| claimed | down to 0.5 for files claimed on `BOARD.md` |
| known | 0.7 when there is no file plan, so conflicts could not be checked |

The factors multiply, so one hard "no" (blocked, or someone else editing the file) sinks a gap no matter how valuable it is.

**Code-writing step.** The top gap becomes a brief (`run/brief-*.md`). It covers the designed rule, the build plan, the only files the builder may touch, and the probes and test that define "done". Two builders exist:

- `--build claude` runs Claude Code headless (`claude -p`, Sonnet) with only Read, Grep, Glob, Edit and Write.
- `--build crew` stops with exit code 3 and hands the brief to the project's crew implementer.

Inside the Claude desktop app the headless CLI is not logged in. The first attempt failed exactly that way: "Not logged in · Please run /login", three times in a row, and the loop kept going with an empty Unity check each time (log in `run/first-attempt-claude-builder.md`). So the agent now detects that message and falls back to crew mode. The working run used the crew implementer (Sonnet) as the builder.

**Iteration loop.** After the builder, `--resume` re-scans the code and runs the gap's Unity EditMode tests headless:

- The Editor runs in batchmode, which mutes the game, and quits when the run ends.
- Unmet probes and failing test names go into the next brief.
- The loop stops when every probe matches and the tests pass, or after `--max-iter` tries (default 3).
- `--goal N` or `--goal all` keeps picking the next gap until N gaps, or every buildable one, are met.

## 2. The working feature: remappable keys (slice 1)

| File | Change |
| --- | --- |
| [`unity/Assets/Hardlight/Runtime/KeyMap.cs`](../../unity/Assets/Hardlight/Runtime/KeyMap.cs) (new) | 14 actions (legs, dash, jet, shoulder, Trace, use, extract, Netsight, the three map casts) with today's keys as defaults. Rebinding a key that another action holds swaps the two. Keys the game reads elsewhere are refused. Saved to `persistentDataPath/hardlight/keys.json` with the project's write-temp-then-replace pattern. A broken file falls back to the defaults, entry by entry. Short labels for UI |
| [`unity/Assets/Hardlight/Runtime/HlInput.cs`](../../unity/Assets/Hardlight/Runtime/HlInput.cs) | Every remappable key is read through `KeyMap.Current`. The arrows move the legs and pan the Netsight map, which the GDD's controls table promised ("WASD or arrows") but the code never did |
| [`unity/Assets/Hardlight/Tests/HardlightKeyMapTests.cs`](../../unity/Assets/Hardlight/Tests/HardlightKeyMapTests.cs) (new) | 15 EditMode tests (9 generated, 6 added in review) |
| `Hardlight.Tests.asmdef` | References `Unity.InputSystem` so the tests can name keys |

A player who never rebinds sees no change except that the arrow keys now work. A player can rebind today by editing `keys.json`, for example `{"map": "Jet=F;"}`. The Settings row that does this in-game is slice 2 (see section 4).

**Evidence** (headless Unity 6000.6.5f1, EditMode, audio off):

- The agent's own check of the generated code: `HardlightKeyMapTests` 9 of 9 passed, goal met on the first iteration (`run/run-log.md`, `run/unity-tests.xml`).
- After the manual changes: the key map tests plus every suite that exercises `HlInput` (`HardlightFlagTests`, `HardlightCameraViewTests`, `HardlightQARound4Tests`), 55 of 55 passed (`after-manual/unity-tests.xml`).
- `npm test` passes, including the agent's own 6 checks.
- Not done: a hands-on play capture with rebound keys.

## 3. Why the agent chose it

From the scan in `run/gaps.md` (the run passed `--avoid 'Hardlight/Sim,Hardlight/Gen,Core/Det'`, because the coordinator said the polish and code-consolidation threads hold those folders):

| Gap | Score | Why |
| --- | --- | --- |
| Settings: remappable keys | **30** | value 3, effort S, accepted, no file held |
| Netsight Mk III effects | 0.75 | `NetsightRules.cs` is changing on the consolidation branch, and it touches the sim |
| Elite pod drop | 0.6 | `RaidEnemies.cs` and `HlEvents.cs` are changing on the polish branch |
| Overdrive core | 0.45 | `RaidCombat.cs` is changing on the polish branch |

Every high-value backlog item (the Warden, the Wrecker, new parts and pods) lives in simulation files that two other threads are editing right now. The scoring is built to refuse exactly that: two writers on one file is the failure the crew's claim rules exist to prevent. Remappable keys was the only accepted, small feature with every planned file free. The trade-off is that it is player-facing but not exciting.

The live-branch check also changed the plan before any code was written. The first plan for remappable keys added a Keys row to the Settings drawer in `HlGame.cs`. The scan showed `HlGame.cs` being changed on the `ui-redesign` branch, which is replacing that IMGUI drawer with a new uGUI `SettingsScreen`. A Settings row written now would have been thrown away within days. So the plan (`probes.json`) was cut to the key map and the input, and the Settings row became slice 2 on top of the new API.

## 4. Manual changes before accepting it

The generated code compiled and passed its tests the first time. I still changed the following before accepting it.

**Feature code:**

1. **Refuse more keys.** The generated `Allowed()` refused only Esc, F1 to F12 and H. A player could therefore bind Jet to the up arrow, and one press would both move and jet, because the arrows, Right Shift and Numpad Enter are fixed second keys that the input always reads. The same went for the dev console key (`` ` ``) and the map zoom (`=`, `-`). All of these are refused now, along with anything past `Key.OEM5`: F13 to F24, and `IMESelected`, which is not a real key, and the keyboard indexer cannot read it. Two tests were added for this (refused keys; a saved swap reads back in any order).
2. **Cold review.** A separate reviewer subagent read the diff without my conclusions ([`feedback/synthetic/2026-11-16-remappable-keys-review.md`](../../feedback/synthetic/2026-11-16-remappable-keys-review.md)). Its verdict was pass with changes. It confirmed that defaults match the old keys in and out of the map, and that the sim and co-op input bits are untouched. I acted on three of its findings:
   - Also refuse the system keys: Meta, ContextMenu, PrintScreen, Pause, ScrollLock, CapsLock and NumLock.
   - Add the TDD's `keys.json` line.
   - Add four tests: setting the key an action already holds is a no-op; 2,000 random rebinds keep every key distinct and readable; a partial file swaps the same way `Set` does; a corrupt file or `{"map":null}` loads the defaults.

   I left three findings open, because they sit in files other threads hold or they are kr0's call:
   - The HUD's "legs cannot dash" toast (`HlHud.cs:615`) still reads Left Shift and Space.
   - The other prompts still name the default keys.
   - The GDD's non-goal line still says "no remappable keys yet", and changing the GDD is kr0's call.
3. **Docs.** The Hardlight spec's controls section gained a rebinding note. The backlog row now says what is built and what is not. `probes.json` gained slice 2's probes and plan, so the next scan shows remappable keys as "partial" and waits on the UI branch.

**Agent fixes, found while running it on the real repo:**

- **Stale branches.** The first scan counted an abandoned 8-day-old worktree as "in flight" on 469 files. Live work is now commits whose patch is not on main yet (`git cherry`) from the last 3 days, plus recently touched uncommitted files.
- **False positives.** Two probes matched the wrong thing: `new[] { 3,` in a wave table, and a LineRenderer named `"arc"`. Both were tightened.
- **Test results path.** Unity resolves a relative `-testResults` path from `unity/`, so results went missing. The path is absolute now.
- **No login.** The `claude -p` fallback and the resumable crew mode described in section 1.

## 5. Changes to how the project's agents work together

kr0's project already runs a crew of Claude subagents. Each slice goes architect, implementer, juicer, reviewer, verifier, with read-only specialists alongside. Coordination happens through `BOARD.md` claims, decision logs and the Review Desk. The gap agent fills three holes in that setup:

- **A sense step before planning.** Until now "what next" came from memory or kr0. `npm run gap` turns the GDD and backlog into a ranked, explained list, and the architect starts from the top row's brief. The crew skill has a new route for "build something from the backlog" (section 3a of [`.claude/skills/metr0niks-crew/SKILL.md`](../../.claude/skills/metr0niks-crew/SKILL.md)), and `CLAUDE.md` has a one-line pointer.
- **A real claim check.** `BOARD.md` claims go stale, and threads collide. `npm run gap -- --check-claims <paths>` says `HELD` when another live branch is changing a file. The orchestrator runs it before the architect's claims land, because the architect has no shell.
- **Backlog hygiene.** After each push, the verifier runs the scan and lists backlog rows the code already has, plus GDD sections with no evidence. This run found two stale rows in a backlog written one day earlier.

The agent's own builds stay inside the crew's rule that Claude never grades its own work: a gap the agent builds is a draft until the reviewer has read it cold and the verifier has run the tests. That is what happened here.

## 6. Limits

- Probes are hand-written. A requirement without one is only guessed from its title, and a probe proves a feature exists, not that it plays well.
- The weights in `priority_score()` are my judgement, written down so they can be argued with. They are not learned.
- The input prompts (HUD "HOLD E", the pause screen, crew comms) still name the default keys. They live in files the UI and polish threads hold, so they are slice 2.

## Files in this folder

| Path | What |
| --- | --- |
| `README.md` | This document |
| `run/` | The agent's run: `gaps.md` and `gaps.json` (scan 0), `brief-*.md` (what the builder got), `run-log.md` (every step), `state.json`, `unity-tests.xml` and `.log` (the agent's own test run) |
| `run/first-attempt-claude-builder.md` | The first run's log, where the headless CLI could not log in |
| `after-manual/unity-tests.xml` | The 55-test run after the manual changes |
