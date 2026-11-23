# Convoy furnace gate, solo (GDD-D169 tuning), 2026-11-21

Implementer, branch `claude/foundry-convoy-gate-tune` from `088024da` (protocol 32 on main). Plan: BOARD.md, "Convoy furnace gate solo tuning plan (architect, 2026-11-21)". Probe: `unity/Assets/Hardlight/Tests/QA/QaGateProbe.cs` (`[Explicit]` `Sweep`, Unity 6000.6.5f1 EditMode batch, Mono, threaded; `ThreadedMatchesSerial` checks that a threaded run hashes the same as a serial one). Every run is a row in [2026-11-21-convoy-gate-solo.jsonl](2026-11-21-convoy-gate-solo.jsonl) (1,920 rows, `probe` "convoy-gate": 1,280 from the first sweep, build `088024da+wip`, and 640 from the re-plan's Step A, build `b7b5c69b+truckfirst`, below).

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

## Re-plan, Step A: the pilot shoots what is hitting the truck (2026-11-21, 640 rows, build `b7b5c69b+truckfirst`)

**Trace** (`QaGateProbe.TraceGate`, staged solo ace R1, seeds 2, 10, 26): in all three the ace *did* aim at the guard walker ramming the truck and fired for 60 s, but its feet held the crane console 37 m off and its gun did no damage there (walker hp 63 from 14 s to the truck's death at 75 s; 998 to 1,045 melee on the truck a run). The 11 lost seeds were the probe's, not a balance finding.
**Fix (harness only, no game change):** `QaOpPilot.TruckThreat` (the landed walker or Bulwark nearest the truck within `TruckR` + 6 m); while one is there, `QaOpPilot` goes inside 10 m of it, aims and fires before its objective, and `QaGate.Run` keeps that aim instead of the autopilot's. `PT_NOTRUCKFIRST=1` restores the old pilot. After it the three seeds clear the gate with the truck at 100%.

Staged (the gate), success:

| Rung | solo ace | solo kiter | duo ace | duo kiter |
| --- | --- | --- | --- | --- |
| R0 | 95% (38/40) | 60% (24/40) | 100% (40/40) | 42% (17/40) |
| **R1 (shipped)** | **95% (38/40)** | **82% (33/40)** | 100% (40/40) | 42% (17/40) |

Natural (of gate arrivals), success and gate cleared:

| Rung | solo ace | solo kiter | duo ace | duo kiter |
| --- | --- | --- | --- | --- |
| R0 | 58% (23/40), gate 34 | 0% (0/40), gate 0 | 95% (38/40), gate 39 | 0% (0/40), gate 1 |
| **R1** | **65% (26/40), gate 37** | 0% (0/39), gate 2 | 95% (38/40), gate 39 | 0% (0/40), gate 1 |

- **Step B (R5, `SoloTruckMeleeMul`) not built:** staged solo ace is 38/40 at R1 (bar 30/40), kiter 33/40 (bar 24/40), natural solo ace 65% (bar 65%). The ace sits above the 37/40 ceiling at R0 too, so no truck lever can step it back (R1 does not move the ace); the kiter is the binding cell. Shipped values unchanged: R1 (`SoloStopRespMul` 0.5), R2 and R3 off.
- **Co-op:** every duo cell equals R0 run for run (160 pairs: outcome, ticks, truck armour, damage split, pilot fields).
- **Natural solo ace losses, R1 (14):** 11 pilot deaths on the stop 2 to 3 leg (killer by nearest enemy: carry walker 6, carry drone 4, unknown 1; truck 22 to 108 m past the gate, median 73; pilot armour leaving stop 2: 0.06, 0.29, 0.40, 0.46, 0.47, 0.47, 0.53, 0.70, 0.85, 0.85, 0.85, so 2 of 11 under 30%), 1 death at the gate (carry walker), 2 truck losses. R0: 17 (11 leg, 3 gate, 3 truck). The leg deaths are mostly not low-armour pilots: a solo refit at a cleared stop would save at most 2; the rail crossing plan owns the rest. Solo kiter natural: dies at the gate (guard or carry walker) or loses the truck, at R0 and R1 and in duo alike (an autopilot weakness).
- New jsonl fields on these rows: `pilotOut` (pilot armour share at stop 2 done), `deathAt` (pre, gate, leg), `deathLegM` (truck metres past stop 2 at the death), `killer` (class-kind of the enemy nearest the pilot's last hit).
