# Metr0niks tuning history, archived 2026-11-21

The whole `tuning-runs/README.md` as it stood at the 2026-11-20 sprint start (CLAUDE.md milestone trim), verbatim below. Links inside are relative to `tuning-runs/`.

Trimmed 2026-10-30. The full history up to tuning pass 1 is in [archive/tuning-history-2026-10-29.md](../archive/tuning-history-2026-10-29.md), and the raw records are the `*.jsonl` files in this folder.

## How sweeps ran

- Runner: `tests/reference-sim/run.js` played whole excursions headless (about 0.3 s each) with scripted pilots from `pilot.js`. `--runs`, `--level`, `--players 2`, `--climb`, `--tune file.json`, `--pilot v2`, `--out` wrote one JSON record per run here.
- Determinism: one seeded stream, fixed 1/60 s ticks, every batch replays its first match and compares `stateHash()`.
- Pilot v2 dodges, flanks, uses Q and call-ins. Its numbers are a regression guard, not a promise about players.

## kr0's lab presets

Saving a preset in the Hardlight Lab (Tuning mode, Save) writes `feedback/human/lab/presets/<name>.json` and appends one line to [lab-presets.jsonl](lab-presets.jsonl): kr0's hand-tuned numbers as a sweep row (TDD-D48). Fields: `date`, `label` (the preset name), `persona` "kr0-hand", `source` "lab", `build`, `profile` (arena or undercity), `level`, `waves`, `rulesHash`, `tune` {slider: value} (only the sliders that differ), `defaults` {slider: default}, `note`. The slider keys are the `RulesProfile` and `HlMoveTune` field names (`Wave2.Walkers` for a wave cell, `AirDash` for the flag), so a sweep loads `tune` as its overrides. `npm test` runs `tests/tuning/lab-presets-check.mjs` over the file. Sliders tagged LIVE act in the running raid; the rest apply on Restart, so a row is what the raid felt like after Restart.

## Current values (after tuning pass 1, GDD-D57)

| T key | Value | Was |
| --- | --- | --- |
| Bulwark on the level Smelter Row opens (3) | wave 5 only | waves 4 and 5 |
| `warden.hp`, `warden.leg.hp` | 1000, 200 | 1500, 300 |
| `combo.decay` | 16 s | 12 s |

Pilot v2 after the change: level 3 solo extracts 22% (was 4%), co-op 82% (was 62%); level 1 solo reaches x4 combo in 79% of runs (was 57%); a Warden pair wins 29 of 40, median 164 s.

## Proposed targets (not yet set by kr0)

- Extract rate: solo about 90% at level 1 falling to about 30% at level 5; co-op about 95% falling to about 50%.
- Combo x4 in about 60% of matches. Warden: a pair breaks it in 90 to 120 s.
- Overtime clears about 70% for a team that reaches it. No wave kills more than 50% of those who reach it.
- Climb length 22 to 23 minutes for a co-op victory.

## Still open

Overtime at levels 1 and 2 (too safe), the spawn ring (26 to 41% idle at levels 3 to 5), the Redline armor cost, the Warden's rider damage.

## Changes

| Date | Change | Decision |
| --- | --- | --- |
| 2026-10-29 | Tuning pass 1 (table above) | GDD-D57 |
| 2026-11-06 | Nav sizing measured: `NavClear` 8 adds 0.13 % nodes, so 11 stays; QA baseline of 60 runs recorded ([nav-sizing](2026-11-06-nav-sizing.md)) | TDD-D28 |

### 2026-11-11 D extract rate (autopilot, level 1 solo, seeds 1-20; [record](2026-11-11-d-extract-rate.jsonl))

- HEAD of main: 0/20 extracted; all Lost: 6 in the boss phase at 0% charge, 12 in the charge (best 93, 92, 90, 83%), 2 in waves 3-4 (seeds 13, 17).
- Without the approach side-step: 0/20, identical seed by seed, so the side-step changes nothing here.
- Before the D review fixes (09c0acfd): 4/20 (seeds 2, 4, 7, 16); the sim commit (no Unstuck drop-in for the trickle, half pay rounded once) turned those into deaths at 93, 83, 92, 64%.
- Read: the zone holds up to 93% for an autopilot that never dodges the boss or uses pods; the loss is autopilot survival, a watch item for the sweep and game-feel, not a rule change.

### 2026-11-12 G loopback co-op (two autopilots, coop persona builds, seeds 4-7 at levels 1 and 3; [record](2026-11-12-g-loopback.jsonl))

- 8 raids: 5 extracted, 3 Lost (all level 3); 12 deaths, 2 revives (L3 seeds 5 and 7), 0 ReviveShort, 1 Tandem (L1 seed 7).
- Only L3 seed 5 has a death, a revive and an extract in one raid; no raid has death, revive and Tandem together (the scripted `TandemRevivePair` replay test covers that).
- Read: the autopilots never pair their Perfects, so Tandems are rare (1 in 8 raids, not 3 in 2); the 3-Tandem criterion needs human or paired-autopilot play. Measure: `HardlightCoopLoopMeasure` (explicit; run by reflection through `unity command script eval`).

### 2026-11-13 many mobs (views only; [table](2026-11-13-mob-perf/README.md))

- 200 mobs at 1080p: 10.7 to 7.3-7.5 ms average, materials 1734 to 176, renderers 11407 to 4335, reserved 817 to 551 MB; the 200-mob spawn hitch 232.7 to 48-78 ms. Not reached: worst frame under 50 ms in every run, renderers under 3000 (ticks), sniper slope (noisy; the machine was shared).

## 2026-11-13 neon lighting GPU gate

Neon on vs off, 1080p, 3 alternating pairs, mobperf-100: avg 4.10 vs 4.06 ms (+0.04 ms, noise). Under the 1.5 ms gate. See `tuning-runs/2026-11-13-neon-gpu/README.md`.
