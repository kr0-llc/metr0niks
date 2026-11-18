# Game feel: Foundry Convoy build (slice 4, branch foundry-s4)

**Verdict: concerns** (read from code and the scripted bot only, so never `pass`; no rubric 0, so no block). Nobody has played it: the first real test is kr0's hand play.
Basis: build plan section 5 and district section 4 fun criteria, GF-1..GF-12 of 2026-11-16, kr0's asks (15-20 min, 12 m, a lost truck loses the raid).

## What holds
- Stop kinds never repeat back to back (Capture, CraneGate, Rail, Fork, PlateStore, Refuel, Spill, QuayGate, Dock). Drive time 424 s (7:04); the bot run is asserted at 15-20 min.
- Stay-near is one number (`ConvoyNearR` 12) and the leash is also a pause button: park the truck and no drop lands (drops count only while it rolls).
- Rings never drain, solo scale 0.67, 8 s half-wave stagger, 10 s shield, wave-gated lifts, 25 s crust: all built as planned. A destroyed truck loses at once (`hitTruck`), `TruckResumes` 0.

## Fix before kr0's hand test
1. **GF-1 high, truck fairness.** With a 12 m leash and `TruckAggro` 2, any enemy more than 24 m (12k/(k-1)) from the truck hunts the truck whatever the mechs do. Drones fire from 40.6 m, so every drone hunts it and the anchor never soaks. The truck cannot dodge and takes orbs aimed at mechs that cross its 4 m cylinder. 600 armour is 86 orbs, about 190 drone-seconds of fire. A 4-drone group killed one per 10 s costs about 20% of the truck; the 307 m leg (stop 3 to 4, 102 s, 2 ambushes, barricade, Bulwark, 2-3 drops) has only the stop-3 +10% repair. The implementer's loss at the fork fits. Try `TruckAggro` 1.25 (the anchor draws fire only below 60 m), `TruckArmor` 800, `StopRepair` 0.15.
2. **GF-2 high, stakes.** A downed mech is revived free at the next checkpoint (`makeCheckpoint`), so mech death costs almost nothing; the truck costs the whole 17 minutes, at the finale too. The 50% dock checkpoint saves only a mech wipe. kr0's rule stands; make the truck legible (edge bar, under-fire bark, shield lamp) before the first hand test.
3. **GF-3 high, rests are drop-free, not enemy-free.** Lift 3 ends with `stopDone` while its wave and its sniper are alive (lifts 1-2 wait, lift 3 does not), and the refuel clock runs with enemies present. The shunt and fork calms stop new drops only. The "no enemy alive for 25 s" criterion is not met by rule. Code change: lift 3 waits for its wave; refuel/shunt calm start when the field is clear (or after 15 s).
4. **GF-4 medium, held-reason chip.** `moveTruck` returns `StopWhy` (1, "stop work") once the truck sits at its limit, so with every mech beyond 12 m the lifts, the refuel and the dock bar stop while the chip says 1, not 0 "no pilot". Contested (3), blocked (2), spill (4), gate (5) are right. Fix: in a stop that needs a mech near, report 0 when `!anyNearTruck()`. This is GF-2's "I cannot see why" from 2026-11-16, reopened.

## Concerns
5. **GF-5 pacing, leg 1.** `StopLull` 15 s is 45 m; the 70 m leg 1 clears it at 0.64, so both ambushes (0.30, 0.65) fire 0.2 s apart, 8 s before the furnace gate's garrison. Other legs spread fine. Calm 15 s is a quarter of the plain legs; the fork's 20 s runs out while you are parked choosing. Try `AmbushAt1` 0.45, `AmbushAt2` 0.85, or one ambush on legs under 100 m.
6. **GF-6 finale size.** Dock surge (wave-3 at alert 2) is the Elite and 3 drones (+1 a pilot), then 3 drones and 3 ticks every 20 s. The quay gate is also 5 bodies, a lift 5. It is the peak by duration (31 s uncontested), not by count. Raise `LastLoadSize` only after finding 1 lands, or the truck dies at minute 17.
7. **GF-7 solo.** The ferry is not tedious: stops 1, 2, 3, 4, 8 put the control 34-40 m out, about 9 s a round trip at 8 m/s, under a minute of 17. The cost is risk and sameness: stops 1-4 are four times "walk out, hold, walk back". Garrisons (stops 1, 2, 8) ignore pilot count while drops, lifts and the surge add a drone per extra pilot, so solo meets the duo garrison. The 10 s shield covers half the 20 s solo rail hold, and the half-waves head for the truck 38 m away. Try `TruckShield` 20.
8. **GF-8 branch.** B (392 m, 131 s) now meets about 30 bodies and pays +10% truck; A (252 m, 84 s) about 23, +30 scrap and a 25 s lull. B is dominated. Try `BranchBPodRepair` 0.25, `BranchBDropEvery` 40.
9. **GF-9 criteria not tested.** `TheRunHasFiveSegmentRestsAndCheckpointsAtEveryStopAndLift` asserts only 11 checkpoints; nothing measures the 6:45, 90 s, 25 s or last-surge criteria. By plan arithmetic: stretch A 5:35, B 6:30 (inside 6:45, plan's own target 5:30 missed), no stretch without a decision over about 35 s. Derive the gaps from `runEvents` in a test.
10. **GF-10 low.** `StopPay` 6 is less than two drone kills (3-5 each): stamps will not read as rewards. Try 10. **GF-11 low.** Leash edge has no hysteresis, so a mech at 12 m flickers Rolling and floods `TruckMove` events; decide after hand play.

## Pacing card (scripted good team, branch A, from plan and code)
| Span | Value | Target |
| --- | --- | --- |
| Drive legs (s) | 20, 23, 41, 102, 84, 32, 31, 44, 47 | decision under 90 s: yes |
| Longest stretch, A / B | 5:35 / 6:30 | 6:45, aim 5:30 |
| Rests with a clear field | none enforced | 25 s |
| Dock surge | 5 then 7 bodies, 31 s | peak: marginal |

## Only a human playtest can answer
Whether 12 m feels tight or fussy; whether drones at 40 m are findable and killable from beside the truck in 16 m lanes; whether the truck dying feels fair or cheap; if four near-identical walk-hold-walk stops bore; if the signal box and barricade read; branch choice; solo vs duo difficulty; ring and chip legibility; 17 minutes as a sitting.

Report: `feedback/synthetic/game-feel/2026-11-18-foundry-convoy-build.json`
