# Game-feel plan review: Convoy fun round 1b (2026-11-23)

Verdict: **concerns** (basis on paper, so no better than concerns). No block: nothing on the page scores 0 on readable, responsive or fair, but several 1s depend on captures.

Graded against: the Round 1b "Player moment" and "Fun criteria" in `design/plans/2026-11-23-convoy-fun-rounds.md` lines 165 to 234.

## Clock maths (GF-1)

I redid the chain: 3:00, 3:57, 4:12, 4:00, 2:59 after each clear; act 3 3:28 + 0:32 = 4:00; dock 0:59 solo, 0:39 pair. All follow from the stated leg times. Peak 4:12, so `RaceCap` 300 never binds now. Weak points: the 0:32 is round 1's number, the low point is 1:29, and a slower human has only about 0:29 of slack. Length is about 10:01 to the dock, 11:10 to 12:20 with the unload, at the top of "10 to 12".

## Findings

- GF-2 (high): checkpoint 2 is the rail ring without the train. Only the bail makes it a beat, and bail at 3:30 from the dock is a weaker offer than at the old fork.
- GF-6 (high): 1b adds a roof, cover and a fort to round 1's armour 1.5, with round 1 unmeasured. Baseline sweep first; give a 1b tuning order.
- GF-3 (medium): cover is excluded from plazas, the places where the fights are, and does little against drones.
- GF-4 (medium): solo dock behind 6 m walls: spawns out of sight, two gates, drones fly over. Gate beacons and Dz33's gate call are required.
- GF-5 (medium): the perch (14 m) may be a safe camp; make "not safe" a number. Same worry for the bay roof.
- GF-1 (medium): clock carried values; add a weak-bot dock floor of 0:15.
- GF-7 (low): act 3 gaps probably pass the 90 s rule; add a call at the quay approach.
- GF-8 (low): console at 30 m sits on the F4 floor; check dash time.

## What holds

The fun criteria still hold with one gap: criterion 9 and the ceilings need 1b's own numbers. The covered bay and dock fort match the Player moment well, and the pair's "a gate each" is a good cooperative beat.

Report JSON: `feedback/synthetic/game-feel/2026-11-23-convoy-fun-r1b-plan.json`.
