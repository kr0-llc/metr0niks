# QA pass

A fast, repeatable play-through of Hardlight by four personas. One command makes the data, four reader agents turn it into reports, the verifier copies blockers to `BOARD.md`. Autopilot is not a human: every verdict rests on `numbers` (or `numbers_and_captures`), and kr0's play still decides.

## 1. Make the data

```
npm run qa
```

1. **Headless runner** (needs the Unity Editor open on `unity/` and the shared-Editor lock, see below): the EditMode tests in `unity/Assets/Hardlight/Tests/QA/` play every persona over seeds 4, 5, 6 at levels 1 and 3, from a new campaign through garage choices (`Campaign.Buy/Fit/Upgrade`) to extract or death (`Campaign.Advance/Lose`). No rendering. One JSON per run goes to `feedback/synthetic/qa/runs/<persona>-<seed>-L<level>.json`. About 5 minutes in all (24 runs, 3 to 30 s each).
2. **Schema check**: `node tests/qa/qa-report-check.mjs` (also part of `npm test`).

Change what runs with env vars: `HLQA_SEEDS=4,5,6,7,8`, `HLQA_LEVELS=1,3`, `HLQA_OUT=<folder>`. The Editor is already running, so `tools/qa/qa.mjs` hands these to it through `tools/qa/.qa-config.json` (written and removed per run). To run by hand: `unity command test run --mode EditMode --filter HardlightQA --timeout 1800` (the default 30 s timeout is too short; the tests keep running if the client gives up).

**Editor requirement.** `npm run qa` calls the Unity CLI (`unity command test run`), which talks to a running Editor: `unity status` must say `ready` (start it with `unity open`). The Editor and its play/test state are shared: on this PC take `F:/Developer/Metr0niks-hardlight/play.lock` (create it containing `qa`, delete it after) so two agents do not run tests at once. With the Editor closed the command fails with a clear message and does nothing else.

**Optional, the real build** (not part of `npm run qa`; takes about 2.5 minutes and opens a game window):

```
powershell -File tools/qa/run.ps1
```

Runs `F:\Developer\Metr0niks-hardlight-build\unity\Builds\Hardlight-Win64\Metr0niks-Hardlight.exe` with `-hlsolo -autopilot` for 120 s and writes `feedback/synthetic/qa/build/`: `summary.json` (error lines, sim tick rate and CPU / memory every 10 s, raid progress), `capture-1..4.png`, `native.png`, `player-trimmed.log`. The build does not expose render fps; the sim tick rate stands in for it.

## 2. Run the readers

Four general-purpose subagents (or the four `qa` threads), one per persona, in parallel. Each gets: the persona brief `tools/qa/personas/<persona>.yaml` (set `request_id` to `<today>-<persona>`), this README, and nothing else. They never change code, tuning or design.

### What a reader reads (and no more)

| Read | Why |
| --- | --- |
| `tools/qa/personas/<persona>.yaml` | who they are, the question, what to watch for, when the pass fails |
| `feedback/synthetic/qa/runs/<files the brief names>` | the numbers (field list below) |
| `feedback/synthetic/qa/build/summary.json` and the four `capture-*.png` | only if present: errors and sim rate from the real build; captures are images, look at them |
| `unity/Assets/Hardlight/Runtime/HlHud.cs` (rookie), `Feel/FeelCues.cs` and `Feel/HlAudio.cs` (feel), `Sim/HlTune.cs` and `Core/Campaign/Parts.cs` (optimizer), `Runtime/HlGame.Coop.cs` (coop) | the HUD text, cues, tuning numbers or co-op code the brief names, to quote evidence. Read only what a finding needs |
| `design/gdd.md` | only the section a finding argues from (find it with grep; do not read the file whole) |

Do not read `archive/`, `art/`, other personas' reports, or the sim sources beyond the files above. No web, no agents, no Unity.

### Run-file fields (`runs/<persona>-<seed>-L<level>.json`)

`outcome` (`extracted`, `extracted-overtime`, `dead`, `timeout`, `exception`), `endWave`, `durationSec`; `timeToFirstContactSec` (first hit given or taken), `longestQuietGapSec`, `longestQuietGapWithEnemiesSec` (no hit given or taken while enemies are alive); `deaths`, `deathSecs`; `damageTakenBySource` (`shot`, `ram`, `collapse`, `dropIn`), `damageDealt`; `kills` (`total`, `drone`, `walker`, `byWeapon`, `byGrade`, `byHitKind`); `ring` (`perfect`, `good`, `miss`, `perfectRate`, `heavyDenied`, `peakCombo`); `scrap` (`dropped`, `held`, `banked`, `perMinute`, sources); `pods` (`spawned`, `taken`, `stolenByEnemies`, `despawnedUntaken`); `bandwidth` (`earned`, `spent`, `secondsAtCap`, `creditsWhileAtCap` = kills, Perfects or chunk breaks that landed while the meter was full, `final`); `powers` (casts and denials); `heatLockouts`, `chunksBroken`, `spansDropped`; `waves[]` (`wave`, `startSec`, `durationSec`; wave 6 is Overtime); `extractPrompt`; `events` (`total`, `perMinute`, `perMinuteWithoutShots`, `maxInOneTick`, `ticksWith8OrMore`, `byType`); `feelTiming.pressToCue` (ticks from a heavy, dash or jet press to its cue; `unanswered` = no cue in 30 ticks) and `fireHeldWhileHeatLockedTicks`; `campaignAfter` (bank and level after `Advance`/`Lose`); `plan` (contract, condition, twist); `garage` (what was fitted; `entryBank` is the assumed scrap carried into that level); `replayHashMatch` (co-op only); `stateHash`; `exception` (null when the sim ran clean).

### What a reader writes

Two files in `feedback/synthetic/qa/`, no other path:

- `<date>-<persona>.json`, valid against `tools/schemas/qa-report.schema.json`: `verdict` (`fun` 1 to 5, `clarity` 1 to 5, `overall` pass / concerns / block, `basis`), `summary` (400 chars), `bugs[]` (`QA-n`, severity, title, `repro` = persona + seed + level, evidence), `ux_confusions[]` (`UX-n`), one `best_moment`, one `worst_moment`, exactly three `top_fixes`, `runs_read` (every file actually read; each must exist) and `not_checked`.
- `<date>-<persona>.md`: the verdict first, then bugs by severity, UX confusions, best and worst moment, top 3 fixes; at most 80 lines.

Rules: every claim cites a path and a verbatim quote (or `field = value` from a run file, or what a capture shows) of at most 200 characters; no evidence, no finding. Never claim how it feels beyond what the numbers support (`basis` says so). Never change a number or a rule: recommend, and route each fix to `architect`, `implementer`, `juicer` or `kr0`. A fail condition in the persona brief makes `overall` `block`.

## 3. Fold it back in

The orchestrator (or the verifier) reads the four reports, de-duplicates, copies `block` items and the top fixes to `BOARD.md`, and sends rule changes to the architect. A QA pass runs after each milestone; minimal runs mid-way (`HLQA_SEEDS=4 HLQA_LEVELS=1`).

## 4. Files

| Path | What |
| --- | --- |
| `unity/Assets/Hardlight/Tests/QA/` | `QaRunner` (personas, garage, loop), `QaPolicies` (the pilots), `QaRecorder` (metrics), `QaJson`, `HardlightQAPlaythroughTests` |
| `tools/qa/personas/*.yaml` | the four reader briefs |
| `tools/qa/run.ps1` | the real-build run |
| `tools/qa/qa.mjs` | what `npm run qa` runs |
| `tools/schemas/qa-report.schema.json`, `tests/qa/qa-report-check.mjs` | the report contract and its check |
| `feedback/synthetic/qa/` | `runs/`, `build/`, and the reports |

## 5. Dev tools for scenario set-up

The playtester (and a human) can start any situation from the dev console, the Unity CLI (`Hardlight.Dev.HlDev.Run("...")`) or build flags (`-hlscenario`, `-hldev`, `-hlshots`). Commands, scenarios, the resume code and the development build (`tools/playtest/build.ps1 -Dev`) are listed in the "Dev tools" section of `.claude/agents/playtester.md`; the code is `unity/Assets/Hardlight/Dev/` and its tests are `Hardlight.Tests.Dev`. Dev switches are off by default, never hashed unless on, refused in networked sessions, and the dev assembly is compiled out of release builds. The headless QA runner does not use them (its runs stay deterministic).

