# Convoy furnace gate, solo (GDD-D169 tuning), 2026-11-21

Implementer, branch `claude/foundry-convoy-gate-tune` from `088024da` (protocol 32 on main). Plan: BOARD.md, "Convoy furnace gate solo tuning plan (architect, 2026-11-21)". Probe: `unity/Assets/Hardlight/Tests/QA/QaGateProbe.cs` (`[Explicit]` `Sweep`, Unity 6000.6.5f1 EditMode batch, Mono, threaded; `ThreadedMatchesSerial` checks that a threaded run hashes the same as a serial one). Every run is a row in [2026-11-21-convoy-gate-solo.jsonl](2026-11-21-convoy-gate-solo.jsonl) (1,280 rows, `probe` "convoy-gate").

## Setup

- Convoy at alert 2 (op 2's), the Foundry seed `HlTune.Seed`, raid seeds 1 to 40. Pilots: `QaOpPilot` ace (optimizer garage at level 2) and kiter (starter kit), 1 or 2 of one style. Music off (batchmode).
- Rungs are cumulative and set by `MissionTune.With`: **R0** today (`SoloStopRespMul` 1, `SoloTruckArmor` 1.25, `SoloGateRespEnd` 0); **R1** `SoloStopRespMul` 0.5; **R2** R1 + `SoloTruckArmor` 1.5; **R3** R2 + `SoloGateRespEnd` 1. R4 (GDD-D169's shield) not built.
- **Natural:** from the depot, cap 900 s. **Staged:** `DevConvoyTo(2)`, the pilots full and stood by the truck, the truck at R0's median arrival share (solo 0.972, duo 0.944, from the natural R0 runs), cap 240 s.
- **Success:** the truck alive when stop 2 is done and the truck reaches stop 3 (`StopStart` A=3). A crew wipe is a loss.
- **Probe fix (harness, not the game):** `QaObjective` aims a pilot within 30 m of a crane gate console at the hook, so a pilot that walks in fresh never shoots the guards (the first staged pass: 0 of 40 solo clears, the pilot shot the hook while drones killed it). `QaGate.Run` gives the pilot the autopilot's aim and trigger while a gate guard lives (feet unchanged). That pass is discarded; every row here is after the fix.
- **Damage by source** (truck damage from `StopStart` 2 to `StopStart` 3, by the source's class when first seen): guard (the gate's garrison), response (its response drones), carry (everything else: leg drops, ambushes, the weigh-gate's guards and responses), crack (Crackdown). A melee hit on the truck as a hunt target names no enemy; it goes to the nearest enemy within 10 m (`meleeDmg` is the total of those).

## Step 0: what hurts the truck at the gate (R0, solo)

| Start, pilot | Truck damage a run | guard | response | carry | crack | of it melee |
| --- | --- | --- | --- | --- | --- | --- |
| staged, ace | 410 | 310 (76%) | 61 (15%) | 39 (10%) | 0 | 323 |
| staged, kiter | 371 | 157 (42%) | 34 (9%) | 180 (49%) | 0 | 260 |
| natural, ace | 178 | 17 (10%) | 11 (6%) | 150 (84%) | 0 | 87 |
| natural, kiter | 262 | 64 (24%) | 1 (0%) | 197 (75%) | 0 | 89 |

**The response drones are not the biggest source** (6 to 15%, 0.3 drops a gate natural, 2.5 staged). The guards' walker ramming the truck (staged) and the carry-over from the leg (natural) are. The plan said the architect reorders the rungs in that case; the rungs were still swept as written. Staged ace: 11 of 40 seeds (2, 3, 10, 11, 18, 19, 26, 27, 34, 35, 40: a period of 8, so one optimizer garage) lose the truck to a guard the ace never kills, 800 to 1,300 armour over 60 to 90 s, at every rung (more armour only delays it). Natural: the ace clears the gate itself 35 of 39 (R0) and 37 of 40 (R1); most natural losses are the pilot dying on the leg after the gate, before stop 3 (the rail crossing, the next plan). The kiter never clears the gate from the depot (it dies there, 36 to 38 of 40).

## Sweep: success (truck alive at stop 3), per rung

Staged (the gate):

| Rung | solo ace | solo kiter | duo ace | duo kiter |
| --- | --- | --- | --- | --- |
| R0 | 68% (27/40) | 48% (19/40) | 100% (40/40) | 40% (16/40) |
| **R1 (shipped)** | **70% (28/40)** | **70% (28/40)** | 100% (40/40) | 40% (16/40) |
| R2 | 70% (28/40) | 70% (28/40) | 100% (40/40) | 40% (16/40) |
| R3 | 72% (29/40) | 78% (31/40) | 100% (40/40) | 40% (16/40) |

Natural (of the runs that reach the gate):

| Rung | solo ace | solo kiter | duo ace | duo kiter |
| --- | --- | --- | --- | --- |
| R0 | 44% (17/39) | 0% (0/40) | 95% (38/40) | 0% (0/36) |
| R1 | 52% (21/40) | 0% (0/40) | 95% (38/40) | 0% (0/36) |
| R2 | 52% (21/40) | 0% (0/40) | 95% (38/40) | 0% (0/36) |
| R3 | 52% (21/40) | 0% (0/40) | 95% (38/40) | 0% (0/36) |

- **Co-op:** every duo cell is the same at every rung, run for run (ticks, outcome, truck armour out, damage split); the state hash differs only because a non-default tune is hashed. `HardlightConvoyGateSoloTests.Coop_MatchesTheOldValuesTickForTick` asserts it at the gate.
- **Shipped: R1** (`SoloStopRespMul` 0.5), the lowest rung at the staged target (ace 70%, kiter 70% against 70 to 92% and 60%). It meets the ace bar at its floor (28 of 40). R2 adds nothing here (the truck is not what dies). R3 adds one ace and three kiter seeds; it is built and off (`SoloGateRespEnd` 0).
- **Natural target missed** (ace at least 70% of gate arrivals: 52% at R1). The gate itself is cleared 37 of 40 at R1; the losses are pilot deaths on the stop 2 to 3 leg. Not a gate lever.

## Owed

- The architect: the cause split says responses are a minor source; the staged ace's 11 lost seeds are one garage that never kills a guard walker on the truck (a pilot or a `TruckAggro` question, out of this plan's scope), and the natural losses are on the leg to the rail crossing.
- A rerun after the Convoy race lands (plan: the IMPOUND clock).
