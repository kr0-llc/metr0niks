# Convoy round 2 review (one pass), 2026-11-23

Scope: 8e9ee9b2 (runners, tests), cfcfecf5 (garrison snap), 59d74517 (clamp reach), 485c5df0 (ConvoyBot), plus 974c2c08 and d03d3d4d (openNodeNear, read as the code the brief asked about) and the merges (no sim change). Read only: no Unity, no tests run. None of the new test classes has run yet (handoff line 27).

## Blocking

1. **Rule not in the decision log.** `decisions/gdd-decisions.md` GDD-D195 stops at (8). The runner rule is cited everywhere as "GDD-D195 (9)" (code, TDD, protocol 77), but no (9) row exists (handoff item 3 says "Proposed", not written). A new mechanic that shifts who the pilot fights needs the row, with kr0's accept, before the slice is Done. Fix: architect adds the (9) clause (share 0.5, peel 10 m, hit peels, never Elite/clamper); gdd-keeper folds it after kr0 accepts.
2. **Clamp reach is now 11.2 m from the truck's centre along its length with only a 12 m vertical check.** `Sim/RaidConvoyRace.cs:293`: `TruckGap(c.X, c.Z) <= ClampReach` is a plan distance to the box, and `|c.Y - Truck.Y| <= PayDy` (12 m, a pay rule, `MissionTune.cs:76`) is the only height test. Before, the old centre test was about 1 m of real reach beyond the box; now it is a full 5 m ring round it. A clamper on a catwalk, the furnace bay roof (y 15, 12 m inside the band's edge) or the M4 pinch's far side of a wall (10 m avenue, 3.6 + 5 = 8.6 m lateral) can bolt. No LOS or floor check, and no negative test. Fix: use the box height (`Truck.Y - 1 .. Truck.Y + BoxH + 1`) for the bolt, or `Los` from the clamper to the truck's `TruckNearest` point; add tests: a clamper on a roof 8 m above in reach does not tell, and a clamper 4 m from the box through a wall does not tell. The pay band's 12 m is the wrong constant for this.
3. **Sim goldens will move and are not re-recorded.** Handoff 31: FoundryConvoyPair and Convoy pair replays move with runners and snaps. Protocols 77 to 79 are all sim changes with no run. Per the one-round rule this must land in the verify pass; listing so it is not lost.

## Co-op and determinism (check 1, 4)

- Runner flag: set only in `DoorSpawn` (`RaidConvoyDoors.cs:176`), which runs on the host's and the client's sim from the same ordered spawn list, so both set it identically. `runAcc` advances only for non-Elite walkers in spawn order (short-circuit order is deterministic), reset in `SetConvoyMap`. Hashed in `HashDoors` (`:214`) with `runAcc`. `HashDoors` returns early when `Doors.Count == 0`, but `Runner` can only be set when doors exist, so there is no path with a flag and no hash. Fine.
- No flip-flop: the flag is never re-set after spawn, only cleared (`peelRunners`, `hitEnemy`). A peeled runner stays peeled. This is the intent, but note it is one way: a pilot who passes within 10 m once, on any floor, ends it. `peelRunners` (`:206`) is a plan distance with no Y test, so a pilot on a roof 20 m above a runner peels it. Low: add `|m.Y - e.Y| <= ~6`.
- Stale flag: enemies are never pooled (`new Enemy` in `Raid.cs:960`), and `peelRunners` clears dead ones. A recalled clamper is excluded (`runners: false`). A recalled or re-dropped clamper gets a new Enemy. Fine.
- Hazard hit clears the flag: `hitEnemy` clears on any `by` that is a mech, so the pool tick (`RaidHazards.cs:218`, `by = e.LastBy` or the pool's `By`), the land damage (`RaidWorld.cs:240`, `LastBy`) and the sweep and drop (`hz.By`) all peel. For a drop or sweep the target usually dies, so it does not matter. For a slag pool the runner is peeled by standing in a pool the pilot lit, though the pilot never shot it. The handoff says "hazard credit included", so it is intended. Medium: it means a trip that merely lights a pool turns every runner crossing it on the pilot; confirm that is the fun intent. Test missing: no test covers a hazard hit clearing it (only gun hit and enemy hit).
- `hitEnemy` clears the flag before the Bulwark shield test and before the `d` damage: a blocked or 0-damage pilot hit still peels. Fine and matches "hits".
- Sweep (`RaidConvoyHazards.cs:207`): trig is `DetMath.Cos/Sin`; the only non-DetMath expression is the constant `(float)(Math.PI / 180.0)`, deterministic. `t / (float)SweepTicks` and `DetMath.ToInt(secs*Hz + 0.5f)` are fine. `SweepHit` is a `List<int>` iterated in insertion order for the hash, and `Mechs` is iterated by index, so order is stable. Hashed under `hazTripped` only; Angle, SweepTicks and SweepHit are in. No determinism finding. One nit: `SweepHit` as a List makes `Contains` O(n) per body per tick; trivial at these counts.
- Wire: `TruckRunShare` and `TruckRunPeel` appended; `NetCoreTests` and `HlBuild` updated in the same commit. OK.

## Snaps (check 2)

- `openNodeNear` (`RaidConvoy.cs:545`): searches 12 m round the group's centre, not round the node; Y within 3 m of the first node. It cannot cross a level (3 m), but it can cross a wall in plan: the nearest live fitting node may lie in the next street or pocket (lane streets are 24 m, pockets sit off them). No reachability test. Medium: use `Nav` connectivity to the original node, or at least require `Los` from the candidate to the original node.
- Door rule: a snap can move a spawn up to 12 m toward or past the truck. `spawnAhead` with `doorsOn` only reaches it when `doorOne` fails (no door in the band), so the "never behind the truck before the dock" rule can be broken by up to 12 m on the ring fallback with small `ahead`. Low: reject a candidate whose route arc is behind `Truck.Arc` while `doorsOn`.
- If no fitting node is found it silently returns the blocked `n`: a body stands in a wall, which is what the helper exists to prevent. Low: log or skip the spawn.
- Cost: the early return makes the common case one `Blocked` test per body. The scan is O(Nav.Count) with `Blocked` only for nodes that improve the best, so about 100 to 300 `Blocked` calls worst case, only for blocked spawns. Acceptable, but it is on the sim tick path of a wave drop; a spatial lookup would be the cure if it ever shows. No change needed.
- Garrison snap (`RaidConvoyStops.cs:60`, cfcfecf5): `nearestNode(px, pz)` has no Y filter and no distance cap, and the node it returns is not tested with `Blocked` at the 2.6 / 7 m size that triggered the snap (`openNodeNear` uses `WalkerRadius` instead; the two disagree). On M4's stacked bay (floor, roof y 15, crane deck 14) the nearest node in plan can be on another level. Medium: filter `|NY - y| <= 3`, cap at about 12 m, and re-test with the same `Blocked`. `placeGarrison` also still falls through to the blocked spot when `n < 0`.
- `HardlightConvoyLaneTests` checks spawns, posts and consoles are open floor. Good, but the commit message says "Lane snap helper still to do" and the TDD says "snapped to open floor"; confirm the Lane test passes on all three snaps once run.

## Tests (check 5)

- `RaidFixtures.WithBulwarks` (`Tests/RaidFixtures.cs:14`) sets and restores a static in try/finally: safe in the face of failures. It is not safe if tests ever run in parallel; none do today (no `Parallelizable` or `LevelOfParallelism` in `Tests/`). Low: add a comment that the Hardlight tests assume serial order, or mark a `[NonParallelizable]` on the callers. `HardlightBulwarkOffTests` asserts the default false and would fail under parallel runs.
- Re-pinned, not weakened: T14b moves the clamper along the truck heading (the old +x stood it in a wall); the gate-solo fixture now searches for floor a guard sees. Both are fixture fixes. Medium: T14b and T14d were red because of the clamp-reach bug, and the fix has no direct unit test of its own. Add one: a clamper 4 m from the box side tells and bolts; at 6 m it does not (the existing T14b only proves some bolt eventually).
- `HardlightConvoyTruckRiskTests`: good coverage of the flag, peel, hash, wire. Missing: hazard credit peel; runner spawns from `dropAtPocket` and the rear chase (the plan says half of every leg's walkers); that peeling does not apply once `Doors.Count == 0`; one test that `Elite` is skipped. The "40 m idle solo pilot sees armour loss within 60 s" test is wall-clock fun at risk: depends on runners reaching a solid-box truck; it has not run.
- `HardlightConvoyHazardMapTests`: the H8 test holds its walkers inside the arm band by hand (974c2c08); fine for the sim rule, but it does not show a pilot can trip and use H8 in play.

## Fun risks

- Runners 50% of every door walker, hunting the truck until a pilot is within 10 m: a solo pilot idling at 40 m now loses armour (the stated goal), but a kiting pilot who stays 11 to 20 m off can never peel them except by shooting, and a hit peels with any damage, including 1 hp. Tune risk: check `TruckRunPeel` against a 10 m weapon range in the playtest. Truck armour loss rate is untested at two players.
- A runner peeled by a distant pool (above) turns hazards into aggro magnets.

## Docs

- `design/prototypes/hardlight-tdd.md` has one bullet for runners (good), but nothing for `openNodeNear`, the garrison snap, the sweep's tick rule, or the clamp's box reach (protocol 79 changed a sim rule: "a sim change, no message change" appears only in `HlBuild.cs`). Add lines. The GDD text on the clamp (if it states "within 5 m of the truck") now reads as the old centre measure; check.
- `HlBuild.cs` Protocol comment is one 8 KB line; unrelated, but the 77 to 80 text keeps growing. Consider moving the history to the TDD.

## Scope creep

None blocking. 485c5df0 (ConvoyBot steps round the box) is a test helper. The merges brought in unrelated art, Loc, Undercity and utest changes (no sim impact).

## Open questions for kr0 (if round 3 is not run)

1. Accept GDD-D195 (9) as written, including that a hazard's credit peels runners?
2. Should a clamper bolt from a different height or through a wall? (finding 2)
