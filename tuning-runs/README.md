# Metr0niks tuning history

Trimmed 2026-11-21 (sprint start). Everything before is verbatim in [archive/tuning-history-2026-11-21.md](../archive/tuning-history-2026-11-21.md) (the reference-sim sweeps, tuning pass 1, the old targets and the 11-11 to 11-13 notes) and, before that, [archive/tuning-history-2026-10-29.md](../archive/tuning-history-2026-10-29.md). The raw records are the files in this folder; the numbers that hold are the GDD's.

## kr0's lab presets

Saving a preset in the Hardlight Lab (Tuning mode, Save) writes `feedback/human/lab/presets/<name>.json` and appends one line to [lab-presets.jsonl](lab-presets.jsonl): kr0's hand-tuned numbers as a sweep row (TDD-D48). Fields: `date`, `label` (the preset name), `persona` "kr0-hand", `source` "lab", `build`, `profile` (arena or undercity), `level`, `waves`, `rulesHash`, `tune` {slider: value} (only the sliders that differ), `defaults` {slider: default}, `note`. The slider keys are the `RulesProfile` and `HlMoveTune` field names (`Wave2.Walkers` for a wave cell, `AirDash` for the flag), so a sweep loads `tune` as its overrides. `npm test` runs `tests/tuning/lab-presets-check.mjs` over the file. Sliders tagged LIVE act in the running raid; the rest apply on Restart, so a row is what the raid felt like after Restart.

## Runs

One line per run, newest first; the record holds the detail.

| Date | Run | Record |
| --- | --- | --- |
| 2026-11-22 | Uplink zone growth ([GDD-D173](../decisions/gdd-decisions.md) Proposed, cause: kr0 web feedback F2 "the bubble" too slow): `HlTune.ZoneGrowTime` 11 to 8 s (rim 5 to 6.9 m/s), so the 55 m zone is full on the Juggernaut's landing tick (`BossLandDelay` 8 s; it was 40 m then). A clock, not per pilot: solo and pair alike (`HardlightExtractTests.ZoneIsFullWhenTheJuggernautLands_SoloAndPair`). No sweep: the charge, its share and wave 5 are unchanged | [../feedback/human/web/2026-11-22-triage.md](../feedback/human/web/2026-11-22-triage.md) |
| 2026-11-21 | Mag-winch reel ([GDD-D168](../decisions/gdd-decisions.md), D170 values: latch 3 s, 3 pulses of 8 m at 30 m/s, home to 7 m on the 3rd, stun 1.5 s paused in a yank, lockout 1.5 s): scripted play in the raid scene, drone Perfect 39/36 m, drone Good 31 m, walker, wall, perched sniper; release times per pulse and stun left at each yank end. No autopilot sweep: no sweep persona fits the winch (not in the starter loadout), and no extract-rate number moves | [../art/hardlight/playtest/2026-11-21-mag-winch/pulse-log.txt](../art/hardlight/playtest/2026-11-21-mag-winch/pulse-log.txt) |
| 2026-11-21 | Convoy furnace gate, solo, re-plan Step A: the probe pilot now shoots the enemy on the truck first (`QaOpPilot.TruckThreat`); R0 and R1 x solo/duo x ace/kiter x seeds 1-40 x staged/natural (640 rows): staged solo ace 95%, kiter 82% (R1), natural solo ace 65%; R5 not built; co-op identical run for run | [2026-11-21-convoy-gate-solo.md](2026-11-21-convoy-gate-solo.md), [2026-11-21-convoy-gate-solo.jsonl](2026-11-21-convoy-gate-solo.jsonl) |
| 2026-11-21 | Convoy furnace gate, solo ([GDD-D169](../decisions/gdd-decisions.md) tuning): R0 to R3 x solo/duo x ace/kiter x seeds 1-40 x staged/natural (Unity EditMode batch, `QaGateProbe`); R1 shipped (solo staged ace 68 to 70%, kiter 48 to 70%), co-op unchanged | [2026-11-21-convoy-gate-solo.md](2026-11-21-convoy-gate-solo.md), [2026-11-21-convoy-gate-solo.jsonl](2026-11-21-convoy-gate-solo.jsonl) |
| 2026-11-21 | Op 2 fixes ([GDD-D156](../decisions/gdd-decisions.md), D157): camp share by CampBox 8 to 12 with a dash shuttle, the Convoy act-2 leg solo with no resume, QA-1 to 3 reruns (.NET harness) | [2026-11-21-op2-fixes.md](2026-11-21-op2-fixes.md), [2026-11-21-op2-fixes.jsonl](2026-11-21-op2-fixes.jsonl) |
| 2026-11-19 | Smarter mobs ([GDD-D145](../decisions/gdd-decisions.md) to D147): camper and ace against main, still-pilot probes, boss phase reach | [2026-11-19-smarter-mobs.md](2026-11-19-smarter-mobs.md) |
| 2026-11-18 | Monsters harder ([GDD-D138](../decisions/gdd-decisions.md)) | [2026-11-18-monsters-harder.md](2026-11-18-monsters-harder.md) |
| 2026-11-16 | Foundry nav measure; board counts | [2026-11-16-foundry-nav-measure.md](2026-11-16-foundry-nav-measure.md), [2026-11-16-boards/](2026-11-16-boards) |
| 2026-11-14 | Juggernaut extract rate; day and night; lights review | [2026-11-14-juggernaut-extract-rate.md](2026-11-14-juggernaut-extract-rate.md), [2026-11-14-daynight/](2026-11-14-daynight), [2026-11-14-lights-review/](2026-11-14-lights-review) |
| 2026-11-13 | Many mobs (views), neon and ambience GPU gates | [2026-11-13-mob-perf/](2026-11-13-mob-perf), [2026-11-13-neon-gpu/](2026-11-13-neon-gpu), [2026-11-13-ambience-gpu/](2026-11-13-ambience-gpu) |
| 2026-11-12 | G loopback co-op, two autopilots | [2026-11-12-g-loopback.jsonl](2026-11-12-g-loopback.jsonl) |
| 2026-11-11 | D extract rate, autopilot level 1 solo | [2026-11-11-d-extract-rate.jsonl](2026-11-11-d-extract-rate.jsonl) |
| 2026-11-06 | Nav sizing; Elite fit | [2026-11-06-nav-sizing.md](2026-11-06-nav-sizing.md), `2026-11-06-fitelite-*.jsonl` |
| 2026-10-28 to 10-29 | Reference-sim sweeps and tuning pass 1 (legacy) | `2026-10-2*.jsonl`, archive above |

- **Pilot change, 2026-11-21 (Convoy gate tuning):** `QaOpPilot` is truck-first on Convoy (it closes to 10 m and kills a walker or Bulwark ramming the truck before its objective). Every `QaOpProbe` and `QaGateProbe` Convoy run from then on uses it, so compare older Convoy rows only with `PT_NOTRUCKFIRST=1`, which gives the old pilot.
