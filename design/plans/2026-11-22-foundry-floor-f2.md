# Foundry floor slice F2: real trenches and loading docks (architect, 2026-11-22)

Slice F2 of [2026-11-22-foundry-industrial-floor.md](2026-11-22-foundry-industrial-floor.md) item 4. Branch `claude/foundry-floor-f2` from main 44ecc013 (protocol 34 in `Net/HlBuild.cs`). **A world change.** It builds on F1's `GroundPlan` trench layout and merges **after F1b** (the view-only readability slice: trench, numeral and stain readability, placement counts) lands on main. Paths are under `unity/Assets/Hardlight/` unless stated.

**Grounds:** zones paper [FG7, FG10, s3 "Hard placement rules"](2026-11-22-foundry-industrial-floor-zones.md) and its kr0 question 3 ("May trenches and dock ramps become real geometry later?"); look paper rule "voxels the only truth"; [TDD-D52](../../decisions/tdd-decisions.md) (a kit mesh replaces voxels only inside their box); `design/city-planning.md` s12 (zones, `HallMargin`, the truck lane and stops), s13 (K2 structure last on its own stream, K3 hash, K25 sight lines); ASSET-094 `ground-pieces.json` (`loading-ramp` 8 x 8 rising 1.5 m, 11.3 degrees; `trench-end` 1.2 x 2.4 x 0.95; `trench-open` 2 x 8). Sim facts read for this plan: the sim grid is 1 voxel a metre (`FoundryGen.Generate(seed, 1)`), y = 0 is the one-voxel floor layer (`FillBox(0,0,0,W,1,D, Ink.Street)`, the street top at y = 1) with nothing under it; `HlTune.StepUp = 1.01`; `Raid.FloorAt` takes the highest floor under a square footprint of half-width `round(r - 0.5)` cells (mech r 1.56: 3 x 3; walker 2.6, Bulwark 2.7: 5 x 5; sniper 1.82: 3 x 3; boss 3.7: 7 x 7; tick 1.0: 1 x 1; scrap 0.3: 1 x 1); `Nav.Rebake` samples one cell a 2 m column at odd (x, z) and `Nav.Stand` needs a solid cell under it.

## 1. What becomes real, and why these sizes

**There are no half cells.** The sim grid is 1 m, so a slope is a stair of 1 m steps; a 1.5 m rise is not representable. So:

| Piece | Voxel truth | Why it can never trap a body |
| --- | --- | --- |
| **Trench, open length** | The floor voxel (y = 0) removed, **2 m wide, 1 m deep**, on F1's wall-trench line (4 m off a hall face: cut cells at face + 3 and face + 4), lengths of 4-8 m | 1 m deep is the most the world allows (nothing under y = 0) and is under `StepUp` 1.01: anything in it steps out. 2 m wide is narrower than every footprint but the tick's: a mech, walker, sniper, Bulwark or boss always has a rim cell under its foot, so `FloorAt` keeps it at y = 1. It **walks over the trench and never drops in**; jets are never needed |
| **Trench, grated length** | Floor voxel kept (Ink.Street, unchanged); the grate is view | Flush floor |
| **Trench end** | 2 m of kept floor at each end of a run (under the view-only `trench-end` housing, 1.2 m, no collider) | No open end in truth or view (FG7) |
| **Loading dock** (the ASSET-094 "ramp", re-skinned) | A 1 m step: voxels 8 wide x 4 deep x 1 high (y = 1) against a hall face, inside the 8 m `HallMargin`, front and sides open | 1 m is under `StepUp`: mech, walker, sniper and tick step up and down. Nav's `NavMaxUp` 2 per 2 m column takes it. Never next to a cut (trenches break 2 m either side of a dock), so no 2 m compound step |

**Not in F2:** kerbs over 0.3 m and the quay's dock edge (water is a flush Indigo floor voxel; a real edge is a water rule: `design/proposals.md` if wanted), pipe-farm trenches under the cooling zone (slice E), bridged crossings (F2's wall trenches never leave the `HallMargin`, so no trench crosses a street, the Convoy lane or a plaza and none needs a bridge; a later crossing is a kept-floor run drawn as a plate, never a voxel deck over a hole).

## 2. Where (Gen rules, all integers, every number a T in `DistrictProfile`)

- **Docks first** (`DockPerHall` 1, `DockW` 8, `DockD` 4, `DockH` 1): one per hall at most, on the hall face with the most free margin, centred on a bay of the kit's 4 m bay lattice counted from the hall's corner (so `KitPlan` can put its 8 m `bay-loading-door` there). Every dock cell and a 3 m apron in front of it must be free floor (y = 1 empty, y = 0 Street or Pave) and outside: streets, the truck lane plus 4 m (`FoundryStructure.LaneBand`), stop plazas, pads (insert, pod pads, pickup, cache, depot, dock), the rail band, the 63 m disc, every mark reach disc (truck spots 8 m, control rings, site, support, valve, gate, pit 4 m: `GroundPlan.Reach`), perch rings, fillers, the tunnel and its approach. A seed with no fitting face gets no dock on that hall.
- **Trenches second:** F1's wall-trench walk moves into Gen. For each hall face: the line `TrenchOff` 4 m off, runs of free cells (the same exclusions as docks, plus 2 m either side of a dock and any F1 `TrenchOk` rule that reads the grid), runs under `TrenchMin` 12 m dropped. Each run: 2 m kept at both ends, then alternating grate lengths `Range(2, 6)` and open lengths `Range(4, 8)` from the stream; an open length that would end inside the end keep shrinks, and under 4 m it becomes grate. FG7's "grates at most 70 %" holds per run or the run re-rolls once, then is all grate.
- **Stream:** a new pass `Gen/FoundryGround.cs`, called in `FoundryGen.Generate` **after** `FoundryStructure.Build` and before `MarkAllDirty`, on its own `Rng` (`FoundryGround.StreamFor(seed)`, constants distinct from the layout's, `MissionSites`' and the structure's), so every s12 rect, mark, mission spot, structure piece and draw before it is unchanged (K2). Its draws count in `FoundryLevel.GroundDraws`. A `DistrictProfile.Ground` switch (on for the Foundry) turns the pass off for tests.
- **Facts out (Gen, unhashed lists; the grid is what the sim hashes):** `FoundryLevel.Trenches` (per run: AlongX, Line, A0, A1, Hall, and its open spans) and `FoundryLevel.Docks` (Rect2, Hall, Face, bay index).

## 3. Sim (one change)

**Nav over a ground cut** (`Sim/Nav.cs`): a column whose sample cell sits over a cut (y = 1, the y = 0 cell empty) stands on y = 1 when any cell of its 5 x 5 nav foot has a floor voxel at y = 0, which is exactly what `FloorAt` gives the walker. Without it every nav column along an open length dies (one cut row is always odd) and the trench becomes a nav wall the walker could physically cross. The rule only reads y = 0 holes, which no other district has: the Undercity and the Arena bake the same nodes (a test proves it), so Level1Solo, Level1SoloWithElite, Level3Pair, DeckJuggernaut and TandemRevivePair must not move. If one moves, stop: the rule leaked. No other Sim file changes; `MoveBody`, `FloorAt`, ticks and scrap already handle a 1 m step.

## 4. Views (the view draws over voxel truth)

- **`GroundPlan`** (implementer, pure): `Trenches()` reads `f.Trenches` instead of walking the grid (the F1 `TrenchOk` walk moves to Gen), so the drawn trench is the cut. Trench strips draw only over grated lengths and the end keeps; an open length gets no y = 1 strip (it would float) and lists a `TrenchOpen` piece. Docks list a `Dock` piece; the bay number and hazard sides go on the cell in front of the dock. F1 and F1b's FG checks stay green.
- **`KitPlan`** (one hook, the city-kit thread's file: ask it to release the hook): a hall bay that holds a Gen dock always gets a `bay-loading-door` (the door's sill reads at the dock's 1 m top).
- **`DistrictView.Ground.cs`** (juicer, with the tech-artist): the open lengths get a bottom at y = 0 (the cut has nothing under it) and the `trench-open` skin (pipes on the bottom, the voxel mesher already draws the 1 m walls in street ink and the rim's ink edge); the dock gets its skin inside its 8 x 4 x 1 box (TDD-D52). Merged into the kit's set-F chunk meshes: +0 materials, +0 draws.
- **Art (art-director, ASSET-094 revision, never blocks):** `loading-ramp` becomes `loading-dock` 8 x 6: a 4 m deck at 1.0 m (was a 1.5 m slope, 11.3 degrees, which the 1 m grid cannot hold) plus a 2 m nosing plate over the step, the band where a 3 x 3 foot meets it; `trench-open` gets a 1 m deep pit (was a flush fake recess). Until then the plain view ships: ink step, dark bottom quad.

## 5. Protocol and pins

- **Protocol main + 1** (35 on 44ecc013; re-read `HlBuild.cs` on main before landing: the parked hazards, Crackdown and Convoy race branches take numbers too). Cause line: "the Foundry ground pass, slice F2: wall trenches 1 m deep and loading docks are voxels, a world change with no message change (an older guest would build another Foundry grid)".
- **Moves, re-recorded once with a dated cause line:** `FoundryConvoyPair` (seed 4242's grid, its chunks and nav change).
- **Must not move:** `FoundryGen` and `FoundryStructure` draws (`Draws`, `StructureDraws`), `AlikePinned`, the hero mesh pins (`SliceAPin`, `SliceABPin`, `SliceABCPin`), and never Level1Solo, Level1SoloWithElite, Level3Pair, DeckJuggernaut or TandemRevivePair.

## 6. Tests

EditMode, seeds 1-60 plus 4242. `Gen/Tests/FoundryGroundTests.cs` (new) and `Tests/HardlightFoundryTrenchTests.cs` (new):
1. **Determinism and isolation:** one seed, one grid and one `GroundDraws`; the grid with `Ground` on differs from off only inside the listed cut and dock boxes; layout and structure draws unchanged; the Undercity and the Arena have every y = 0 cell solid and bake the same nav nodes as before.
2. **Placement (FG7, FG10 in voxels):** every cut is 2 wide, 1 deep, 3-5 m off its hall face, inside `HallMargin`, and in no street, lane plus 4, plaza, pad, rail band, disc, reach disc, perch ring, filler or tunnel approach; each run keeps 2 m at both ends; open lengths 4-8 m; grates at most 70 %; no cut within 2 m of a dock; every dock is 8 x 4 x 1 against a hall face with a free 3 m apron; at least 4 docks on every seed (T).
3. **Nobody gets stuck (solo):** for every cut cell `FloorAt` returns 1 for the mech, walker, sniper, Bulwark and boss radii. On a solo Raid (seed 4242 and five more): the mech, teleported (`RaidDev`) to the middle of every open length, walks out across and along it under held input in 2 s, its feet never below 1; it walks onto and off every dock from the front and both sides in 2 s, never blocked. A tick placed at y = 0 in an open length is out within 1 s. A walker's flow-field path from the hall-face strip crosses a trench to a mech beyond it.
4. **Truck route unaffected:** every column within `TruckLaneW / 2 + 4` of the Convoy route and branch B is identical with `Ground` on and off; the truck's `FloorAt` along the route is 1 everywhere it was.
5. **Sight lines:** the structure's K25 sight-line checks pass with `Ground` on; a chest-height line across any trench is unchanged. A measure (Assert.Pass text, for the exploit-hunter): the distance beyond which a tick in an open length hides behind the near rim from a mech's eye (about 11 m by geometry).
6. **Scrap:** scrap dropped over an open length is picked up by a mech on the rim.
7. **All F1-F16 and K1-K25 checks pass** with the pass on (a reachability helper counts a cut as floor at y = 0).
8. **View alignment** (`Tests/HardlightFoundryGroundTests.cs`): `GroundPlan` trenches equal `f.Trenches`; no y = 1 trench strip over an open cell; every open cell is under a `TrenchOpen` piece; every dock has a loading door in the kit plan and its skin inside its box; 0 new materials, draws +0.

## 7. Specialists, feel and captures

- **Exploit-hunter** (plan mode now, build mode on the branch):
```yaml
request_id: 2026-11-22-foundry-floor-f2
mode: plan
question: "Do real 1 m trenches and 1 m loading docks in the Foundry give cover, perches, enemy stuck spots, farm spots or Convoy skips?"
scope:
  - design/plans/2026-11-22-foundry-floor-f2.md
  - design/plans/2026-11-22-foundry-industrial-floor-zones.md#3-zones-and-their-ground-recipes
  - design/city-planning.md#12
  - unity/Assets/Hardlight/Sim/RaidWorld.cs
  - unity/Assets/Hardlight/Sim/Nav.cs
  - unity/Assets/Hardlight/Sim/RaidTick.cs
  - unity/Assets/Hardlight/Sim/RaidSniper.cs
change_ref: BOARD.md#foundry-floor-f2-real-trenches-and-loading-docks-plan-architect-2026-11-22
budget: { max_findings: 12 }
```
  Look at: ticks hidden in an open length from a mech's hitscan past ~11 m; scrap lost in a cut; a dock as a 1 m perch, sniper spot (`RaidSniper` flat-top search) or camp box (GDD-D157 9 m) a walker cannot ram; the 3 m strip between a hall wall and its trench; walker, Bulwark and boss corners at a dock's sides and at trench ends; nav nodes the ground-hole rule makes or loses; a Strike collapse dropping a block into a cut; anything in the truck lane plus 4.
- **Game-feel** (build mode, light): the docks and trenches are felt, not fought. Grade: the mech's step onto a dock reads as a step (no pop that looks like a bug); crossing a trench reads as walking over it, never a stumble; the floor gains depth at the hall fronts in the gameplay camera; nothing slows the Convoy.
- **City-planner:** confirm FG7 and FG10 in voxels (the 1 m rule, the dock box, `DockPerHall`) and write the s12 ground-relief rows once kr0 says yes.
- **Captures (verifier):** `art/hardlight/playtest/2026-11-2x-foundry-floor-f2/`, gameplay camera with the HUD on: pose 2 `floor-canyon-halls` (`tp 200 200`, north) and a new hall-front pose on a dock with an open length in frame, the mech mid-step onto a dock, the mech over an open length, a tick climbing out, a walker crossing; day and night; **photo mode** and the high orbit on the same spots; beside F1's after set; frame stats (web draws, ms) with `look ground on|off`.

## 8. Calls and scope

- **kr0 (before the build):** the zones paper's question 3, real trenches and docks, answered by this plan's sizes (1 m deep, 2 m wide; 1 m docks, not the 1.5 m slope); F2 and E as one protocol bump or two. **No GDD rule changes, no decision row:** the GDD has no ground-relief rule; the s12 rows are city rules (city-planner after kr0's yes). The nav ground-hole rule goes in `hardlight-tdd.md` s4 (nav) as built.
- **Docs the build updates:** `design/prototypes/hardlight-tdd.md` s4 (the ground pass and nav rule), s9 (ground rows: cuts and docks are voxels, the skins replace inside their box), s10 (the new tests); `design/prototypes/hardlight.md` Foundry ground line.
- **Out of scope:** Sim beyond `Nav.cs`; Net messages; Core; saves; the Convoy route and stops; kerbs, quay edges and water; pipe-farm trenches and every slice E piece; audio; the Undercity.
- **RAG queries not run (no Bash):** `art:find "loading dock"`, `art:find "industrial trench"`, `lore:ask "Foundry works floor"`.
