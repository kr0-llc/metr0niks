# Game feel: Convoy revision, GDD-D169 (plan)

**Verdict: concerns** (plan mode, on paper only; no rubric 0, so no block). Request `2026-11-22-convoy-revision-d169`, plan `design/plans/2026-11-21-convoy-race.md` "Revision 2026-11-22", rows GDD-D169 on GDD-D161.

**Short answer.** Yes, it is more fun than the bare race, solo and duo. Cells give the escort a reason to leave the 12 m ring, turrets give each leg a small choice, and Netsight finally has a Convoy job. The fetch loop does fight the stay-near rule, but only solo. A solo pilot who leaves parks the truck, so each cell run costs 35 to 50 s of IMPOUND clock. A duo ferries cells while the partner keeps rolling, and pays nothing. Three numbers need changing: the solo burn, the act 3 pace, and the red turret's damage.

## High
1. **GF-1 The fetch loop taxes solo only.** A solo run is about 9 s out, 10 to 20 s for guards, 12 to 16 s back at 80%, plus the holds: 35 to 50 s parked, for a net +25 to +32 energy. At 0.5 a second, solo needs 2 to 3 runs (act 2: 1, act 3: 2). Try a new **`EnergyBurnSolo` 0.4** (duo stays 0.5): solo needs 1 to 2 runs.
2. **GF-2 Act 3 is not 4:30.** 715 m at 3 m/s plus the 90 s unload is a **5:28 floor** (branch B 6:15) before any fight, clamp or cell. With two solo runs the dock goes to overtime in most runs, and a run takes 13 to 14 min, against the verifier's 10 to 13. Fix GF-1 first. Then, only if needed, `RaceMarkAddSolo` 60 to 75.
3. **GF-3 Red turrets are too hot.** 8 a second with no tell is about two riot drones. The 30 m reach covers the 12 m ring from 10 to 25 m off the route, so the escort cannot avoid any of them. Walking in to hack costs about 54 of 100 armour, and two turrets sit on the act 2 wall leg. Try `TurretRedDmg` 6, `TurretRedEvery` 1.5 (4 a second), a 0.5 s laser tell, and wake on the first mech within 30 m rather than at the alarm.

## Medium
4. **GF-4 The hack resets on let-go.** A walker shove (4 to 15 m) loses it. Keep progress, as the relays do (GDD-D167, accepted).
5. **GF-5 Turret value depends on where it stands.** On a leg the truck leaves its 35 m in about 20 s (about 300 damage dealt). At a stop it covers the whole hold, and that is where the solo gate sweep lost trucks: about 1,000 walker melee while the pilot stood at the console. Put one turret per act within 35 m of the major stop's control.
6. **GF-6 The first cell run lands on the hardest leg.** Act 1 needs no cell (150 s x 0.5 = 75). Make act 1's first cell unguarded at 40 m, and have Dz33 point at it at 50 energy.
7. **GF-7 Shield down is a 2.5x cliff.** Effective truck armour falls from 2,700 to 1,080, and it happens while the pilot is away. Try a brownout: `ShieldTakeEmpty` 0.7, not 1.0. Make the drop loud (the bubble pops, a red-edged bar, Dz33's line).
8. **GF-8 A 3 s drop warning is too short for a runner** 60 to 90 m out, who needs 11 to 16 s to get back. Try `DropWarn` 5. The free layer itself is the right answer to kr0's "where enemies are coming".
9. **GF-9 Radio density.** About 25 Dz33 lines plus 9 to 10 from Dao a run, on a first-in-first-out 3 s queue, so lines play late. Play "cell loaded" and "pink turret lost" once an act, and "cell spotted" only under 60 energy. Dao's act lines go first, and any other line older than 4 s is dropped.

## Low
10. **GF-10 "CHECKPOINT" promises a respawn.** The banner should say what it gives: CHECKPOINT 2 OF 3 · +2:00 · SHIELD FULL. kr0's word to keep.
11. **GF-11 Energy in overtime is undefined** ("while the clock runs"). It should burn in overtime too.

## The architect's four questions (my answers for kr0)
1. **At 0 energy: roll, don't stall.** A stall punishes a solo pilot twice and takes the race out of the clock's hands. Soften the cliff with the 0.7 brownout (GF-7).
2. **Turrets: hostile until hacked**, but drone-sized (GF-3) and asleep until a mech comes within 30 m. Dormant turrets remove the hack-or-shoot choice and make a hack free.
3. **Cells: energy only.** Clock time on a cell is farmable in a duo (one ferries on the 20 s respawn while the other rolls) and makes the solo choice automatic. Fix the solo cost with `EnergyBurnSolo` 0.4 instead.
4. **Checkpoints: chapter ends, no resume.** Resume points would undo D156 and D158's stakes, make the Relink spike pointless and drain the clock's tension. Make the banner say it is not a save (GF-10).

## Grades against the R.9 fun criteria
- Cell run a choice, under 40 s solo: **at risk** (35 to 50 s; GF-1, GF-6).
- Shield down readable and survivable for 30 s: **half** (on a leg, yes; at a stop, no; GF-7).
- A hacked turret pays back its 3 s: **half** (at a stop, yes; on a leg, barely; GF-5).
- Checkpoints feel like chapter ends: **met** on paper (radio, refill, +2:00), with the word risk in GF-10.
- The radio never talks over itself: **at risk** (GF-9).

## Curve: solo energy and clock per act (branch A, alert 2)
| Act | Length | Energy needed at 0.5 / 0.4 | Cell runs at 0.5 / 0.4 | Clock parked |
| --- | --- | --- | --- | --- |
| 1 | ~2:30 | 75 / 60 | 0 / 0 | 0 |
| 2 | ~4:00 | 120 / 96 | 1 / 0 to 1 | 0:40 / 0 to 0:40 |
| 3 | 5:28+ | 165+ / 130+ | 2 / 1 | 1:20 / 0:40 |

## Not checked
No play, capture or sweep. Branch B in detail. Exploits (cell hoarding, a duo ferrying in overtime, turret farming, generator stalling) are the exploit-hunter's. Fiction and voices are narrative-consistency's. The 25 Bandwidth map hack looks right, but I did not model it. Juice is the juicer's. The fun gate is build mode, after the verifier's pace runs.

Report: `feedback/synthetic/game-feel/2026-11-22-convoy-revision-d169.json`
