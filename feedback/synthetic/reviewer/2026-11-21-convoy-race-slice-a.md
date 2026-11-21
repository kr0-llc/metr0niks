# Review: Convoy race Slice A (GDD-D161), round 1

Reviewer, 2026-11-21. Diff `origin/main...HEAD` on `claude/project-thread-6b4tfn` (1cb103c7, ac11a4ae, a80110b9) against GDD-D161, plan `design/plans/2026-11-21-convoy-race.md` Slice A, the GDD Convoy text (Planned) and the `metr0niks-unity` rules. Read cold; no Unity compile or test run by the reviewer.

**Verdict: concerns.** The rules match the row closely and the sim side is clean. Two must-fix items before this reaches main.

## What matches the row

- Clock: shows 180 from load, starts as the truck leaves the depot (`RaidConvoyStops.cs:176`), +105 per cleared stop and on reaching the dock, markers +60 or +45 read from the pilots alive at that moment, a 240 cap with the lost seconds in the event, stops at the delivery, pays floor(left/10) x 1 x the scrap scale through `payAll` (only pilots with the truck), 0 in overtime. It never touches Crackdown (T11).
- Overtime: a pilot holds within 12 m of the truck (with the PayDy height check) or inside the current stop's control; a downed pilot never holds; the fuse is 5 s solo and 3 s with two, counted by pilots in the mission, so a duo with one down keeps 3 s (plan section 5); the budget is 60 s; an add ends overtime, and the next overtime starts with a full fuse and budget.
- Clamps: from act 2, at most one clamper still carrying its clamp and one clamp on (EX-10); 2 s within 5 m bolts it; why code 6; the truck never rolls back; 150 x walker health scale x 0.7 solo; the clamp pauses the dock unloading; the dock's last load has a clamper; none after the delivery.
- Five stops through `ConvoySkip`, the quay garrison is not placed, act 3 starts at the fork, ticks come in act 3, the solo barricade is 350 (700 with two), and there is no solo Bulwark on the stop 3 to 4 leg (the newcomer and the ambush recipe both).
- Bail: lights at the fork's clear for 30 s; every living pilot must be in the 6 m ring holding E 2 s; pays 50% of delivery to living pilots and then `extract()`, so a downed pilot banks nothing (GDD-D136); goes dark at the delivery; offered once.
- A wipe after the delivery loses (`RaidConvoy.cs:316`).
- Determinism: no UnityEngine, clock, Random or transcendental math in `Sim/`. `Math.Round` and `Floor` on floats are exact. `HashRace` covers every race field, the private ones too. The `MissionTune` fields ride the reflected wire (ints as floats are exact: the masks are 480 and 160). `HlEv` adds are appended. Protocol is 31 to 32, with every pin updated.

## Must fix

1. **EX-1 is open on main: every Sweep and paid replay of op 2 lights the pickup.** `RaidConvoyRace.cs:241` gates the pickup on `Tune.BailWindow <= 0`, but nothing sets it: `OpFlow.cs:44` builds `RaidSpec.Convoy(s.Alert)` for every step, Sweeps included, and Convoys are reachable in ops today. The farm the plan closes ("bail, leave the op, restart", about 22 scrap a minute) is live as soon as this lands. Fix: one line in `OpFlow.SpecFor` that sets `BailWindow = 0` when the step pays the Sweep share. The Crackdown thread holds that file, so ask it to add the line, or hold the push until the line lands. Then add a test through `OpFlow` (T22 only pokes the tune by hand).
2. **The pair scripted run no longer pins anything** (`HardlightConvoyTests.cs`, the run with the R3 comment). It now passes if the run extracts or if the truck dies, so a change that kills the truck on every seed still passes. Pin seed 4's known outcome (truck lost at about 10:16, 18 m short of the dock) with an explicit assert and a `BOARD.md` open item for R3, or apply the R3 remedy (below) and assert `Extracted` again.

## Should fix

3. **R3, the duo's truck sustain.** The loss happens on armour, not on the clock (the pair is never impounded). The pair draws more enemies per drop, and the refuel's +30% is gone. The scripted bot never screens the truck, so one seed is not proof, but it is the risk the plan named. The verifier's pace runs (seeds 4 to 9, pair) should decide: if more than one or two pair runs lose the truck after the fork, raise `StopRepair` from 0.15 to 0.25, or put the repair pod on the fork calm, as the plan says. Do not lengthen the clock for it.
4. **The clamper recall and the lane drop are rules that no row or plan states** (a80110b9: `ClampAhead` 40, `ClampLeash` 45 m for 4 s, the despawn and re-drop at `RaidConvoyRace.cs:202-208`). The row says the clamper is "the lead walker of" the drop. Here it is a separate walker dropped 40 m ahead in the lane. The re-drop also means a clamper is never simply lost. `segmentDrop` removes `kinds[0]`, which is a drone in act 2 and later (`RaidConvoy.cs:429`), so each clamper drop trades a drone for a walker. Ask the architect to add both to the plan and the spec (they are tunables, and the recall is a feel call for game-feel), and note the drone trade.
5. **The rule that the drop before each marker has a clamper can silently fail** (`RaidConvoyRace.cs:151-163`). It fires only if a segment drop happens while the marker is within `TruckSpeed x interval` ahead. Calm (the fork calm, branch A's 25 s lull) suppresses drops, so a marker close to the fork may pass with no clamper. T13b covers branch A only. Add branch B, or force the marker's clamper when the truck comes within `ClampAhead` of an unclamped marker.
6. **No test that the dock's last load leads with a clamper** (`RaidConvoyStops.cs:392`, `clampFrom`).
7. **Small holes:** `InBail` has no height check (the pickup node can sit on another level). `Holds` checks the ring's height for the truck only, not for a stop control.
8. **`MissionHud.cs` is not compiled.** Reading it, it should compile: `Brand.Pink`, `StatePalette.Bone`, `HlUi.Label` and `Top` all exist with those signatures, and its strings are rebuilt only when a shown number changes. The verifier must still compile it and run `HardlightConvoyViewTests` on kr0-linux before pushing.
9. **Rebase on `5073600d`** (main has the rows Accepted and the GDD fold). The branch's `gdd-decisions.md` still says Proposed, and `BOARD.md` will conflict. When it lands, take the next free protocol number if another thread has taken 32 (R5).

## Out of scope, noted

- The Relink fuse freeze and `Relinked` are reserved for Slice B, which is correct.
- The GDD's Convoy text stays Planned until the verifier passes. The gdd-keeper drops the tag.
