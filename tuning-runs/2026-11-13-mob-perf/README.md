# Mob performance: before and after (2026-11-13)

Plan: `design/plans/2026-11-13-mob-performance-plan.md`. Evidence before: `research/2026-11-13-mob-performance.md` (`*.json` in this folder, commit d5153110). Method: Linux dev player (`build.sh --only linux --dev`), 1920x1080, OpenGLCore, RTX 3090, `run.sh NAME SCENARIO` (45 s probe, audio muted), seed 4242. After runs are in `after*/` (set `OUT=dir` before `run.sh`).

**Read this first: the machine was shared.** Other Unity Editors and test runs were on the same CPU (load average 4 to 10 during most runs). The `base` row is the control: it read 2.5 ms before, 2.3 in the first after set, 6.3 to 6.9 in the loaded sets and 2.4 in the last. A row is only comparable to "before" when its own `base` is near 2.4. Two sets have a clean base: `after-skinned-sniper` (the sniper as one skinned mesh, base 2.3) and `after3` (the final build, base 2.4, but the load rose during the later runs: m200 spiked to 100 ms). No set of the final build has a clean base and clean m200 / m200-late at once. Rerun on a quiet machine before trusting a fun criterion marked "unclear".

## Table (avg / p99 / max ms, frames over 50 ms, renderers, materials)

| run | before (d5153110) | first after: step 1-5 with the sniper as ONE skinned mesh (base 2.3, clean) | final build, set `after3` (base 2.4) | final build, set `after` (base 6.9, loaded) |
| --- | --- | --- | --- | --- |
| base (no extra mobs) | 2.5 / 8.7 / 24.0 / 0 / 2141 / 159 | 2.3 / 4.2 / 11.5 / 0 / 2141 / 147 | 2.4 / 5.0 / 13.0 / 0 | 6.9 / 14.0 / 21.3 / 0 / 2193 / 147 |
| m100 | 7.8 / 11.1 / 30.8 / 0 / 6835 / 960 | 4.4 / 6.6 / 10.9 / 0 / 3113 / 162 | not run | 10.4 / 16.6 / 48.6 / 0 / 3243 / 162 |
| m200 | 10.7 / 15.3 / 36.8 / 0 / 11407 / 1734 | **7.5** / 10.7 / 32.0 / 0 / 4075 / 176 | 7.3 / 21.4 / 100.7 / 4 (load spike) / 4335 / 176 | 13.0 / 17.2 / 36.8 / 0 / 4335 / 176 |
| m200-late (200 spawned at t = 10 s) | 7.1 / 11.9 / **232.7** / 2 | 4.9 / 9.1 / **78.5** / 1 | 13.1 / 26.4 / **48.5** / 0 (loaded) | 9.4 / 16.0 / 58.3 / 1 |
| k-sniper (80 snipers) | 8.2 / 15.6 / 18.3 / 0 / 9752 / 972 | 11.0 / 19.0 / 34.0 (slower: CPU skinning) | not run | 8.1 / 13.1 / 21.1 / 0 / 3496 / 235 |
| k-walker (80 walkers) | 4.1 / 6.1 / 13.1 / 0 / 6724 / 905 | 4.2 / 7.4 / 20.3 / 0 / 2640 / 173 | not run | 11.0 / 18.1 / 31.0 (loaded) |

gc0 stayed 120 to 127 in every run (baseline band 119 to 126; no steady growth). Reserved memory at 200 mobs fell from 817 MB to 551 MB. Errors and exceptions 0 in every run. The sim cost is unchanged (Sim is untouched; `git diff -- unity/Assets/Hardlight/Sim unity/Assets/Core | sha1sum` is `da39a3ee...`; `HardlightMobPerfMeasure` was not rerun because nothing it measures changed).

## Fun criteria

| criterion | result |
| --- | --- |
| m200-late worst frame under 50 ms, 0 frames over 50 | **Not reached in 3 of 4 runs**: 78.5 (1 frame), 58.3 (1), 55.5 (1, after2), 48.5 (0, after3, under load). From 232.7 ms before. The cap of 6 view builds per sim tick came after the 78.5 run; ticks (not pooled) and Bulwarks are still built from scratch |
| m200 average under 8 ms | Reached on the clean-base runs: 7.5 and 7.3 ms (from 10.7) |
| gc0 steady | Reached (120 to 127) |
| materials under 400 | Reached: 176 (from 1734) |
| renderers under 3000 at 200 mobs | **Not reached**: 4335 (from 11407). 2193 are the baseline; the rest is mostly the 40 ticks (about 30 renderers each: `TickView` keeps its primitive twin and builds Tripo parts, not an owned file) and 80 walkers |
| sniper slope at most the walker's | Unclear: loaded runs read k-sniper 8.1 against k-walker 11.0; the clean-base set had the skinned sniper (worse: 11.0). Rerun k-sniper and k-walker on a quiet machine |
| outline widths | Unchanged by design (EnemyLayer list draws once at 0.6; `AnEnemyLineStaysAtOrUnderItsCapAtChaseDistance` and `ActorLinePx_ScalesWithHeightAndClamps` pass); the 30-mob capture `art/hardlight/playtest/2026-11-13-mob-perf/after.png` is for the tech-artist (no `before.png` exists) |

## What changed between the first and the final build

- The sniper as one skinned mesh made k-sniper slower (8.2 to 11.0 ms): about 12k vertices per sniper skinned on the CPU on this player. The plan's own fallback replaced it: one static mesh per rigid pivot (14 renderers, submesh per material, shared by all snipers).
- Views built from scratch per sim tick are capped at 6 (`ActorViews.BuildsPerCapture`); a pooled view costs nothing against the cap.

## Round 2 (reviewer must-fixes; build 1d5be318, set `round2/`, base 2.5 ms = clean)

| run | avg / p95 / p99 / max ms | >50 ms | renderers | materials | gc0 |
| --- | --- | --- | --- | --- | --- |
| base | 2.5 / 3.6 / 5.8 / 11.8 | 0 | 2194 | 148 | 128 |
| m200 | 6.1 / 8.5 / 10.8 / 31.4 | 0 | 4335 | 176 | 125 |
| m200-fire (200 frozen mobs, infinite heat, the autopilot fires the minigun all 45 s: hit flashes run the whole time) | 5.5 / 8.3 / 11.6 / 41.9 | 0 | 4334 | 175 | 123 |
| m200-late (200 spawned at t = 10 s) | 4.3 / 7.5 / 10.0 / **72.3** | 2 | 2194 | 148 | 122 |

- The property block costs nothing measurable under fire: m200-fire reads at or under m200 (the autopilot hits one or two mobs at a time; a run where every enemy flashes at once is not available from the dev console).
- m200-late is still over the gate: 72.3 ms with 2 frames over 50 (from 232.7). Landed enemies are no longer capped (reviewer item 1), so the spawn's from-scratch builds (40 ticks, 2 Bulwarks, walkers and drones past the pool) land in the frame they appear when they are not dropping; the cap helps only dropping ones. A bigger prewarm or pooling the ticks (after the Juggernaut slice) is the next step.
- Renderers under 3000 is still not met (4335): the ticks. Left open on BOARD.
