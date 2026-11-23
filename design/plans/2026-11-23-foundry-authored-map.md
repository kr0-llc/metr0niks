# Foundry Belt as one authored map, and a tight Convoy lane (architect, 2026-11-23)

kr0 (2026-11-23): "for maps. we don't need to support multiple different maps or generating them we need a few solid well designed maps that use the kr0 kit and the new foundry kits"; "i think the convoy game is still very bad. the route is too open and there are no hazards to help."

Rule row: [GDD-D194](../../decisions/gdd-decisions.md) (Accepted 2026-11-23, hazards also crush drones under 20 m): op 2 is one fixed map; the Convoy lane is tight; six one-shot hazards the crew fires (amends D164 for the Convoy only, D183's dock perch). Grounds: GDD The district, The campaign (Convoy); `design/city-planning.md` s12 (zones, streets, rail, stops) and s13 (kit, scale classes, K-rules); `design/prototypes/hardlight-tdd.md` s4 (Foundry Belt technical rules) and s10 (goldens); TDD-D52 (voxels are the truth); `research/2026-11-21-mech-map-camera-guide.md` (Tactical Walker: 12 m headroom, 4 m panels, landmarks; our dash is a dodge, so gaps are sized to the jet, not the dash). Main 35a7abf8, protocol 56.

**Owned elsewhere, referenced only:** the Convoy rules, stop handlers and clock are the Convoy thread's ([2026-11-23-convoy-fun-rounds.md](2026-11-23-convoy-fun-rounds.md), round 1b on main). The shared map format and its loader are the Undercity thread's ([2026-11-23-authored-maps.md](2026-11-23-authored-maps.md), landing with stubs). This plan builds no loader of its own.

## 1. Approach: bake the best seed into the shared map file, then hand-edit

| Option | Cost | What it buys | Verdict |
| --- | --- | --- | --- |
| **A. Pin one seed** (`District` passes a constant to `FoundryGen`) | One line, a protocol bump | Every player sees the same Foundry today | Do it first as slice M0; not the end state: every edit is still a generator edit with seed fallout |
| **B. A new hand-authored format from scratch** | Re-placing about 400 halls, housing blocks, fillers, roof pieces, docks and trenches by hand; new tests for all of it | Full freedom | No: weeks of layout work to reach today's floor |
| **C. Bake A's seed into `foundry.json` (shared format), then hand-edit** | An exporter and the Foundry half of the loader (`FoundryKitShapes`); a golden that the baked map rebuilds the same grid | A data file a designer (or an agent) edits; the gen rules become map lint | **Recommended** |

The street skeleton, zones, rail, stops and route are already fixed numbers in `DistrictProfile.Foundry`; the seed only draws hall sizes, roofs, stacks, perches, pits, housing, fillers and the mission spots. So C loses nothing and the bake is exact: the golden is "same grid hash, same marks, same mission layout". After the bake, `FoundryGen`, `FoundryStructure`, `FoundryGround`, `ConvoyLevel` and the Foundry half of `MissionSites`, `VaultSites`, `RelaySites` leave the play path; they stay as the bake tool until M3 is green, then move to `archive/` (never deleted). Their rule tests (F3 stop gaps, F4 control distance, F6 roof hops, F12 street ends, K-rules, lane clear, walk from insertion to terminal) become **map lint** on the file.

**The shared format (reconcile when the Undercity plan lands).** One JSON per map at `unity/Assets/Hardlight/Resources/Maps/foundry.json`, read by the engine-free `Gen/Maps/AuthoredMap.cs`: `Parse(json)` returns a `MapSpec`; `Build(spec, IKitShapes, seed)` returns the `RaidLevel`. Lots carry kit-agnostic ids `kit/pack/piece` and integer transforms; plus streets, landmarks, vault, relay, spawn and extract spots. The exact schema is per the Undercity plan. The Foundry plugs in through **`FoundryKitShapes : IKitShapes`** (ours), which turns `foundry/...` ids into voxel boxes and rebuilds `RaidLevel.Foundry` (the `FoundryLevel` facts the views read: halls, housing, fillers, roof cover, bridge, trenches, docks, marks), so `KitPlan`, `GroundPlan`, `FoundryHeroes` and `ConvoyLevelDressing` keep working unchanged. Determinism: integers only (metres, rotations in 90 degree steps), no floats, invariant parsing, a fixed list order; the file's FNV hash goes into the room handshake (with the Undercity's) so a peer with another file refuses to join.

**Foundry-only fields** (one `foundry` block, or the shared `ext` slot if the Undercity schema has one; reconcile):

| Field | Holds | Read by |
| --- | --- | --- |
| `rail` | spur polyline, width 16, buffer height; the train's spot and length | grid paint, `RaidConvoyStops` (rail crossing) |
| `trenches`, `docks` | F2's wall trench runs (line, span, open cuts) and loading docks (rect, face, bay, height) | grid, `Nav.OverCut`, `GroundPlan` |
| `zones` | the six play zones with their ground recipe id (floor zones paper) | `GroundPlan` (view only) |
| `convoy` | route polyline (right angles, fillet R 24), lane widths (truck 8, band 16, clear 6 m), stops (kind, truck spot, control spots with ring radius, plaza pocket, posts), barricade arc, cover blocks, the furnace bay, dock walls, gates and perch, ambush pockets, lift pockets, pod pads, dock gate spawns | `MissionSites` replacement (`FoundryMapMissions`), `RaidConvoy*` |
| `strike` | the three Sabotage sites: compound rect, support (gallery leg, stack base, pump house), posts, perch, entry and roof entry, the service tunnel | `RaidHazards`, Strike |
| `uplink` | terminal, slag yard disc, yard apron, the Warden's pit ring, sniper perches (`Perch`), insertion pad | Uplink, Warden |
| `hazards` | vats (on the gallery, on wall ladles, on cranes), stacks with fall rects, plate drops, hopper dumps, valve spills: each with trigger spot and armour, pool or fall box, and which missions arm it | `RaidHazards` |
| `kitPieces` | view kit placements (E, G and the heroes), each tagged `solid` (voxels: at or under 14 m, or any top off the street) or `view` (taller and over a street; never hashed) | `FoundryKitShapes` (solid), `KitPlan` (both) |

## 2. The map (600 x 480 m, origin south-west, x east, z north; 1 column = 10 m, 1 row = 20 m)

```
 z\x  0         100       200       300       400       500     600
 460   [blast furnace, view, x<0]  CCCCCCCCCCCCCCC  |e|   uuuuuuuuuuuuu      (nuclear plant, view, z>480)
 420   yyyyyyyyyyyyyy  cooling     CCCCCCCCCCCCCCC  |a|   uuuuuu SPIRE uu
 380   yyyy SMELTER C> (stack, Sab site 2)  pump(Sab 3)|s|   uuu   U terminal
 340   yyyyyyyyyyyyyy  ======= bund wall 6 m ========|t|   uuuuuuuuuuuuu
 300           +-----########[P]#####g###########+....uuuuuuuuuuuuu
 280           |hhh  #  hhhhhhhh  hhhhhhh  hhhh  #mm  uuuuuuuuuuuuu
 260           |hhh  #  hhhhhhhh  hhhhhhh  hhhh [S]V mmmmmm   qqqqqq
 240           |hhh  #H<alley ====  hhhhhhh  hhhh  #mmmmmm    qqqqqq
 220           |hhh  #  hhhhhhhh  hhhhhhh  hhhh  #mmmmmm    qqqqqq
 200           |hhh  #  hhhhhhhh  hhhhhhh  hhhh  #mmmmm |XXXX| q   assembly bay
 180           |hhh  #  hhhhhhhh  hhhhhhh  hhhh  ####g###[X]=gate  (view, x>600)
 160           |hhh  #  hhhhhhhh  hhh=============rail===   qqqq
 140 ssssss    T T T [K] p  hhhhhhh  hhh=  hhhh  .        qqqq
 120 ssssss    +-----#####v#########v#####[B]##g#          qqqq
 100 ssssss          L ^gallery            =    #           qqqq
  80 ssssss  ======== container wall =====|=| ==#== hall fronts
  60 sssIssD####[W]g#####[F]bay######v######[R]#####+          quay
  40 ssssss  ======== rail embankment ====|=|=============
  20 =================================rail=+
   0 ssssss
```

Legend: `#` the Convoy lane (centre line; band 16 m, street 24 m wall to wall). `[D]` depot (76, 66), `[W]` weigh-gate (136, 66), `[F]` furnace gate, checkpoint 1 (206, 66), `[R]` rail crossing (330, 66; train on the spur at x 350), `[B]` barricade (388, 116), `[K]` checkpoint 2 (224, 116; ring at 200, 150), `[P]` plate store marker (260, 305), `[S]` slag spill marker (416, 262), `[X]` dock, checkpoint 3 (532, 184). `g` a 16 m choke gate; `L` ladle hooks on the furnace gallery; `v` wall ladles over an ambush pocket; `T T T` the slag-run stack's fall box (across the avenue's west stub); `H<` the canyon hopper dumping into the cross alley; `V` slag spill valves; `p` flank perch; `I` insertion; `U` Uplink terminal (512, 352). Zones: `s` scrap yard and depot, `h` furnace canyons, `y` smelter yard, `C` cooling towers, `m` east margin, `q` quay, `u` control spire (State), `e/a/s/t` the east lane.

**The Convoy route (kept from 1b, about 1,185 m, so the Convoy thread's clock stands):** (76, 66) east along the run to (416, 66), north on the spine to (416, 116), west along the avenue to (200, 116), north up the canyon street to (200, 305), east along the north street to (416, 305), south on the spine to (416, 184), east along the quay apron street to the dock (532, 184). Same stops, same order, same arcs within 2 m (lint).

**What makes it tight (the edits, slice M4):**

| Act | Leg | Today | Authored |
| --- | --- | --- | --- |
| 1, 150 m | Run, depot to the furnace gate | 32 m street open north onto the slag run's yards and south onto the rail | 24 m: a container wall 6 m tall on the south (on the rail embankment, z 40 to 42), hall fronts and yard walls on the north (z 78). Weigh-gate: the scale house plus a 16 m gate. One side opening: the connector (x 188 to 212), the act's threat lane, covered by the gallery's ladles (L) |
| 1 | Furnace gate | 1b's covered bay (roof 12 m) | Same bay, its roof toothed (3 m teeth, 8 m pitch) so no mech stands on it; a flank perch (`p`, gallery deck at 14 m) beside it, off the lane |
| 2, 330 m | Run east, the rail crossing, the spine, the barricade, the avenue west | Run and avenue 32 m; the east margin and spur yard open | Run 24 m to the crossing (the spur's 16 m gap is the choke); spine 24 m with a 16 m gate at its mouth (the barricade sits 20 m past it); avenue 24 m between hall fronts. Two openings on the avenue (8 m alleys at x 250 and x 340) with ambush pockets under wall ladles (v) |
| 2 | Checkpoint 2 | 64 x 40 m plaza at the fork corner | A 40 x 40 m walled pocket; the ring in the canyon street's mouth (200, 150); the garrison comes from the west road; the slag-run stack (T, 40 m) at the avenue's west stub falls across it (x 140 to 188, z 104 to 128): the crew can seal and crush the west approach; the sniper's perch keeps its lane onto the ring |
| 3, 625 m | Canyon street north | 24 m between halls, already tight | Kept; the conveyor gallery runs on the east hall roofs at 14 m (a flank perch beside, never over, the lane); one cross alley at z 240 with the hopper (H) over it |
| 3 | North street east | South side halls, north side the open cooling zone | A 6 m bund wall on the north side (z 317 to 319) with one 16 m gate at the east lane (x 372 to 396); the plate store pocket with the gantry crane (its plate stack drops on the lift pocket, never on the lane) |
| 3 | Spine south, apron street east | East margin open on the spine's east side | A slag-trench wall on the spine's east side (x 430) with the spill valves (V) pouring into the margin pocket; the apron street keeps the rail embankment south (z 168) as its wall |
| 3 | Dock | 1b's walled bay, crane deck at 11 m over the truck | Same walls and two 16 m gates; the crane deck stays over the truck (kr0 asked for it there; the Convoy thread's GDD-D195 relies on it): the one standable piece over the lane |

**Rules the lint checks on the file (map lint, M3):** every lane street 24 m wall to wall (20 to 24 at a pocket's mouth); every choke 16 m; nothing standable in the 16 m band above the floor (the walk test finds no cell over the band); 12 m headroom over every street; at most 3 side openings a leg, each 8 or 16 m; cover every 60 to 80 m (1b's rule) in the 4 m side strips; every hazard's pool or fall box off the band and off every ring; every pocket 40 x 40 or less; the walk reaches the terminal, every stop, every vault, relay and Strike site from the insertion; F3, F4, F12 as today.

**Districts and heroes.** In play: scrap yard and depot (west), slag run (south), furnace canyons (centre), smelter yard (north-west), cooling towers (north), quay and east margin (east), control spire (north-east, State red only here). Past the edge, view only, placed as `landmarks` in the file at today's sites: blast furnace and stoves (west, x < 0, ASSET-090), nuclear plant dome and turbine hall (north, z > 480, ASSET-088), assembly bay across the water (east, x 640 to 830, ASSET-092). **War works** (ASSET-098) is in play: the parts yard at the plate store pocket and the second east hall's apron (limb cradles and plate racks as `solid` cover, under 14 m), the finished machine on a well wagon on the rail crossing's train (view only on the sim train).

**Hazards (D194 (3)), all one-shot a mission, triggers lit Ochre on the HUD within 60 m:**

| # | Hazard | Trigger | Effect, where | Act |
| --- | --- | --- | --- | --- |
| H1 | Gallery ladles (the 4 vats of Sabotage site 1) | each vat's hook (the gallery legs stay D164: charge only) | the vat drops, a 6 m pool 8 s in the connector mouth (z 83 to 89) | 1 |
| H2 | Wall ladles, avenue | latch on the hall wall at 10 m | a pool in each ambush pocket (x 250, x 340) | 2 |
| H3 | Slag-run stack (new, 40 m, not a Sabotage support) | its base latch, 300 armour | topples west across the avenue stub at checkpoint 2: 400 to enemies, 30 to mechs, rubble wall | 2 |
| H4 | Plate store gantry | the gantry's hook | the plate stack lands on the lift pocket: the collapse rule's crush, then cover | 3 |
| H5 | Canyon hopper | the hopper's gate | a pool across the cross alley at z 240 | 3 |
| H6 | Slag spill valves (the existing three posts) | any valve | a pool across the east margin pocket for 12 s | 3 |

Hazards hurt ground enemies; drones fly over pools but H3 and H4's fall boxes crush any drone under 20 m inside them. Scrap from hazard kills follows the Demolition rule (+15%) and a hazard never re-arms, so it is not a farm (exploit-hunter checks).

## 3. Slices

Each slice pushes to main once it compiles (kr0's rule: no per-slice test rounds), with the scoped EditMode tests named; one review round for the set (reviewer after M5, fix, verify). Paths under `unity/Assets/Hardlight/`. Every world change bumps `Net/HlBuild.cs` `Protocol` (main + 1 at landing) and re-records the Foundry pins with the slice as the cause line; Undercity pins must not move.

| Slice | What | Claims | Crew | Protocol |
| --- | --- | --- | --- | --- |
| **M0 Pin** | Pick the seed: the playtester and city-planner score 10 candidates (seeds 4 to 13 plus 4242: Sabotage sites plantable from every side, Uplink sniper perches, roof hops, the bridge, captures from the chase camera) and pick one. `District` and `MinimapExport` pass `DistrictProfile.FoundrySeed` for every op-2 raid; the raid seed still rolls waves | `Sim/District.cs` (one line), `Gen/DistrictProfile.cs` (`FoundrySeed`), `Web/Editor/MinimapExport.cs`, `Net/HlBuild.cs` | quick fix: one implementer; city-planner and playtester pick (read-only) | +1 |
| **M1 Foundry shapes** | `FoundryKitShapes : IKitShapes`: every `foundry/...` id the bake writes (hall, housing, filler, roof piece, bridge, trench, dock, convoy bay, dock wall, cover, gallery, stack, tower, pipe, perch, pit) to voxel boxes and back into `FoundryLevel`; waits on `AuthoredMap.cs` stubs | new `Gen/Maps/FoundryKitShapes.cs`, new `Gen/Maps/FoundryMapMissions.cs` (stops, sites, vaults, relays, hazards from the file into `MissionLayout` and marks), new `Gen/Tests/FoundryMapTests.cs` | implementer (full crew: Sim and world) | none (not on the play path) |
| **M2 Bake and switch** | Editor exporter writes `foundry.json` from `FoundryGen` on `FoundrySeed`; golden: `AuthoredMap.Build(foundry.json)` gives the same grid hash, marks, `MissionLayout` and nav as `FoundryGen.Generate(FoundrySeed)`; `District` builds op 2 from the file | new `Web/Editor/FoundryBake.cs`, new `Resources/Maps/foundry.json`, `Sim/District.cs`, `Net/HlBuild.cs` (map hash in the handshake per the Undercity plan) | implementer; verifier runs the golden | +1 (handshake) |
| **M3 Map lint** | Port the gen rule tests to the file (section 2's list); retire the generator tests that only test drawing; move the Foundry generators to `archive/` once green | new `Gen/Tests/FoundryMapLintTests.cs`; `Gen/Tests/Foundry*Tests.cs` retired | implementer | none |
| **M4 Convoy lane** | Section 2's edits in `foundry.json` only: walls, 24 m streets, 16 m gates, pockets, side openings, bund wall, perches, the toothed bay roof, spawn-door records (id, pos, facing, mouth, hatchY, routeM) for each side opening, a 16 m choke at or just past each beat (K5) | `Resources/Maps/foundry.json` | architect draws the edit list; implementer edits; **city-planner layout review (must)**; game-feel and playtester on captures | +1 |
| **M5 Convoy hazards** (after kr0 accepts D194) | H1 to H6 in the sim: a `HazardTrigger` (spot, armour, enemy-proof, one-shot) firing the existing pool or a fall box from the file; HUD trigger mark; feel (pour, crack, crush) | `Sim/RaidHazards.cs`, `Sim/MissionTune.cs` (hazard block, appended), `Sim/HlEvents.cs` (appended), `Tests/HardlightConvoyHazardTests.cs` (new); juicer: `Runtime/Feel/HazardFx.cs`, `Runtime/MissionViews/ConvoyView.cs` (trigger marks) | full crew: implementer, juicer, reviewer, verifier; exploit-hunter (farms, a hazard on the truck, drone crush); game-feel (gate) | +1 |
| **Split with the Convoy thread (coordinator, 2026-11-23)** | This thread owns the map geometry and the hazard props and trigger spots in `foundry.json`. The "Make the Convoy fun and clear" thread owns Convoy gameplay: spawns, clock, truck and the hazard rules (`HazardTrigger` in the sim, what each hazard hits, HUD and feel). Its corridor plan with three hazards and H1 to H6 here become one list, agreed before either builds hazards. | | |
| **M6 Kit carry-over** | E (pipes, conveyors, cranes) and G (war works) placed from `kitPieces`: their placer's output is baked once into the file (rule: at or under 14 m, or any top off a street, `solid`; taller over a street, `view`). If E or G lands before M2 the bake picks it up; after, its branch writes file entries instead of placement code | `Resources/Maps/foundry.json` (`kitPieces`), `Runtime/Dressing/Kit/KitPlan.cs` (read placements from the file) | tech-artist (builds), art-director (pieces), city-planner (review) | +1 if any `solid` piece moves |
| **M7 Mission spots** | Re-seat Sabotage, Uplink, vaults and relays on the edited map by hand (Sabotage site 2 plantable from the south; vaults off the lane; relays 90 m from the terminal); a hands-on op-2 playthrough | `Resources/Maps/foundry.json` (`strike`, `uplink`, vault and relay spots) | implementer; playtester (op 2 playthrough, Convoy with the observer thread's pointers); exploit-hunter | +1 |

Order: M0 now (independent). M1 after the Undercity stubs land. M2, M3 in a row. M4 and M7 are file edits that may run in parallel only if they do not touch the same entries (claim by block: `convoy` vs `strike/uplink`). M5 after D194 is accepted and after the Convoy thread's round in flight lands (shared `Sim/RaidConvoy*` and `MissionTune`: M5 appends only). M6 when E and G are merged.

**Unity skills:** `unity:unity-cli` (compile, EditMode via `npm run utest --changed`; `--final` once after M7). No new package. TDD lines: `hardlight-tdd.md` s4 (the Foundry is a file, the bake, the lint) and s10 (goldens) in M2's commit; the spec `design/prototypes/hardlight.md` gets the map path and the dev console's `seed` note (the seed no longer changes op 2's layout).

## 4. Player moment and fun criteria (M4, M5)

**Player moment.** The truck rolls down a street you can read in one glance: walls on both sides, two or three gaps where the State comes in, and at each gap something hot hanging over it. You hold at the gap, wait for the walkers to bunch in the pocket, shoot the ladle's latch and watch them burn; at checkpoint 2 you drop the stack across the west road and the garrison's second wave is under it.

**Fun criteria (game-feel grades; verifier measures, seeds 4 to 13 on the fixed map):** the solo ace bot with the observer thread's pointers delivers in at least 4 of 10 runs (1b's probe: 0 to 1 of 10); at least 60% of enemies reach the truck through a designed opening (not across open ground); each hazard fires in at least half the hand-played runs and kills at least 3 enemies when fired on a bunched wave; no enemy ever spawns on the lane side of a wall; a capture per act shows the lane, a gap and its hazard from the chase camera; a delivered solo run stays 10 to 12 min.

## 5. Coordination and open items

- **Undercity thread (must reconcile):** schema per `2026-11-23-authored-maps.md`; we ask for (a) a per-map extension block for the Foundry fields above, (b) integer-only transforms and a fixed order, (c) the map hash in the handshake once, for both maps. If their schema lands without an extension slot, `FoundryKitShapes` reads the `foundry` block itself and the loader passes it through untouched.
- **Convoy thread:** route and stop spots are unchanged; M4 changes cover places (lint keeps 1b's 60 to 80 m rule) and keeps the dock perch over the truck (coordinator 2026-11-23, D195); their probe and clock numbers should be re-run on the fixed map after M4. M5's sim lines append to their files after their round lands.
- **Decision ids:** if the Undercity thread proposes its own fixed-map row, fold D194 (1) into it at landing and keep D194 for (2) and (3).
- **Specialists:** city-planner (M0 pick, M4 layout review: must; M6, M7 review); game-feel (M4 captures, M5 build gate); exploit-hunter (M5, M7); playtester (M0 pick, M7 playthrough); narrative-consistency: none (no lore; the war works and plant stay unnamed in game until lore is canon).
- **Open for kr0:** (1) GDD-D194: accept the fixed map, the 24 m lane and the six crew-fired hazards (recommended), and whether hazards may also crush drones under 20 m; (2) settled: the dock perch stays over the truck (kr0, D195) or kept over it as the one exception.


## Hazard kinds for the Convoy thread (K2, 2026-11-23)

H1 pour, H2 pour, H3 drop (topple; crushes drones under 20 m), H4 drop (crushes drones under 20 m), H5 pour, H6 pour (12 s). Drop and burst areas stay off the truck lane and every stop ring (K3; a map lint rule). Hazard records carry id, kind, stop, trigger, rects or disc, door (optional), blocks (optional), per the Convoy fun rounds plan.
