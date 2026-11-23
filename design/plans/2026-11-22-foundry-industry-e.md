# Foundry slice E: mid-scale industry in play (architect, 2026-11-22)

Slice E of [2026-11-22-foundry-industrial-floor.md](2026-11-22-foundry-industrial-floor.md) item 4. Branch `claude/foundry-industry-e` from main (protocol 45 in `Net/HlBuild.cs` when planned). **A world change.** It lands **after F2** ([2026-11-22-foundry-floor-f2.md](2026-11-22-foundry-floor-f2.md), branch `claude/foundry-floor-f2`): E reads F2's `FoundryLevel.Trenches` and `Docks` and runs after `FoundryGround.Build`. Paths are under `unity/Assets/Hardlight/` unless stated.

**Grounds:** `design/city-planning.md` s12 (zones, streets, the Convoy lane, stops, Strike sites, the disc, perches; F1-F16), s13 (S/D, rule 2 honest cover, rule 3 sight, K2, K3, K8, K10, K12, K14, K15; Industrial scale D6, D8, O3, Mid props, K16-K25); zones paper (FG rules; FG9 crane rails, quay row); [TDD-D52](../../decisions/tdd-decisions.md) (voxels are the truth; a mesh replaces voxels only inside their box); canon art: ASSET-095 giant pipes and racks, ASSET-096 conveyor gallery and transfer towers, ASSET-097 cranes, ASSET-099 yard props (each `art/hardlight/kit/foundry/blender/<pkg>/<pkg>-pieces.json`: voxel boxes and walkable tops; GLBs `art/drafts/ASSET-09x/meshes/`; sheets `art/levels/foundry-belt/canon/kit-*-sheet-v1.png`). Sim facts: 1 voxel a metre, `StepUp` 1.01, `Raid.FloorAt` takes the highest floor under the body's square foot (so any solid top a body's foot reaches is standable), `pickSpawn` takes nav nodes a walker can path to, `District.Carve` cuts upper voxels into 8 m cells that fall by face links. No lore entry names any of this; nothing in game is named.

## 1. The truth rule for E (city rule; the city-planner writes it into s13)

- **S (voxels, collide, block sight, break, fall):** everything at or under 14 m that is over 1.5 m tall and over 1 m wide (rule 2), and every off-street top. Cradles, the giant pipe body, end housings, rack legs and decks off the street, bridge towers, trestle legs and heads, transfer-tower legs and house, hopper, crane plinths, portal legs and deck, tanks, bund walls, transformers, fan units.
- **D (view only, no voxel):** every part **above 14 m over a street, plaza, lane, rail or pad cell**, every gallery body, every jib, lifting frame and crane bridge, height gates (posts 1 x 1, thin under rule 2), bottle racks, valve clusters, yard masts. D overhead never hangs under 12 m over a street, plaza, lane, rail or pad cell (K10), and never crosses a line from a Perch, SniperSpot or Turret mark to the lane or the disc (rule 3).
- So **nothing a body can stand on lies over the Convoy lane**, and the lane's columns are identical with E on and off.
- **Falls:** S voxels fall as other structure. A D part is tied to its holder chunks (a span to both towers, a gallery to both ends, a jib to its plinth's top cell): when one falls, the part hides. No new sim rule.

## 2. Where each piece goes (s12 layout; x east, z north; every number a T in `DistrictProfile`)

| # | Piece (ASSET) | Where | S / D |
| --- | --- | --- | --- |
| R1 | **Gas main:** `giant-pipe` modules on a `pipe-cradle` every 8 m, a `giant-pipe-bellows` every 64 m, a `pipe-end-housing` at each end (095) | North map edge, axis z 477 (cradles z 474-480, pipe z 475-479, so no strip is left behind it), x 100 to 344 (244 m, K19 80-260): from the furnace side (north of the smelter yard wall) past the cooling zone to an end housing 4 m off H5. The pipe runs on saddles along the yard edges | Cradles, pipe, housings S; pipe top walkable at 6, housing roofs at 10. Side lines D |
| C1 | **Pipe bridge over the north street:** a feeder of `pipe-rack-3` bays (deck 12) from a north-row hall's north wall (K19 end) to a south tower; a span over the street; a north tower landing on s12's south pipe-farm pipe (z 326-330) | One corridor, x 300-320 on the 4 m lattice, between the Stop 5 and Stop 6 plazas (4 m off each), 8 m off the roof lift pocket (306, 284) and the ground pocket (300, 348); towers at z 287 or less and 321 or more (4 m off the street edges); the span underside **14 m or more** over the street and its pavements. A seed with no legal x gets no C1 and the test lists it (target: built on 60 of 60 plus 4242) | Rack legs and decks S (off street); towers S to the deck top (15); **span D** |
| G1, G2 | Two `height-gate`s for C1 (099) | On the north street, 16-32 m east and west of C1, posts on the margin, beam underside 14 | D |
| T1, T2 | **Ore line:** a `hopper` and transfer tower T1 in a stock corner, a `conveyor-gallery` east on one `conveyor-trestle` to T2, a gallery south from T2 on one trestle into the smelter's north wall at 16-20 m (096) | Smelter yard: hopper x 48-54, z 432-438; T1 x 56-66, z 430-440 (20 m off the planned D2 chimney centre (36, 436)); gallery z 433-437, underside 16, x 66-106; trestle x 85-87; T2 x 106-116, z 430-440; gallery x 109-113, z 392-430, underside 16, trestle z 412-414 (10 m north of Strike site 2's compound) | Hopper, trestles, T1 and T2 legs and house S (house roof at 24); **both galleries D**, including the 10 m that passes over site 2's compound at 16 m |
| K1 | **Plate store yard gantry** skin `yard-gantry` + `yard-gantry-bridge` (097) | Stop 5: over s12's existing legs and deck. **No Gen change**: a replace-mode skin over the voxels Gen already writes; the bridge parked over the north end girder, hook held at 12 m or more | Voxels as today; bridge D |
| K2 | **Scrap-yard slewing crane** `slewing-crane` plinth + jib + frame (097) | Scrap yard, one 10 x 10 plinth on the first free 4 m lattice cell the stream draws from a fixed candidate list: 8 m off container lanes and stacks, 16 m off the insertion pad and depot, 10 m off the rail band; jib parked on one of 4 headings whose swept 45 m never puts the frame over the pad, depot, lane or a street | Plinth S (ledges at 2 and 4, pedestal top 12); jib, frame D |
| K3 | **Quay slewing crane** (097) | Plinth x 588-598, z 40-50 (60 m from Pickup's pad edge, 16 m+ off the dock plaza); jib parked east over the water | Plinth S; jib, frame D |
| K4 | **Quay portal crane** `portal-crane` + jib (097) | On quay crane rails at x 583 and 599 (16 m gauge: the zones paper's 12 m inland becomes 16, city-planner), centre (591, 150), footprint x 582-600, z 143-157: 18 m off the dock road, clear of the rail apron and the Stop 8 plaza; the 12 m lane under the portal stays open | Legs and deck (14) S; jib D, no `voxels_rest` |
| F1 | **Tank farm:** two `tank-farm-tank-12` and one `fan-unit` in a ring of `bund-wall`s with an 8 m opening west, a `transformer` row of 3, 4 `bottle-rack`s, one `yard-mast-20` (099) | Quay strip east of the second east hall: x 578-600, z 208-246 (41 m from the perch at (545, 262), 129 m from T: outside the perch band) | Tanks (deck 13), bund (2), fan, transformers S; racks, mast D |
| P | Yard dressing: a transformer row of 3 and 2 bottle racks at T1's foot; one `yard-mast-16` in the smelter yard; `valve-cluster`s at R1's end housings (095, 099) | As named, never in a lane or plaza (s13 rule 1) | Transformers S; rest D |

**Recorded, not built in E:** s13 D8's P2 run main does not fit its strips (z 35-39 and 93-99 are 5 and 7 m wide; a rack is 6 m, a housing 8 m, Strike site 1 reaches z 38, and the run's 32 m street plus aprons needs a 58 m span) and P1's bridge over the gate road waits on D7: both go back to the city-planner for a re-route. **O3:** the 64 m machine crane moves wholly onto the far quay plinth (x 650-700, z 60-110), off the water; it carries the finished machine, so it is built in G (view only). K23's full counts (6 gates, tank and flat cars on D9) wait on G and D7; E's test checks E's share. D4-D7 and D9 are out of scope.

## 3. Gen pass

- New `Gen/FoundryIndustry.cs`, called in `FoundryGen.Generate` **after `FoundryGround.Build`** and before `MarkAllDirty`, on its own `Rng` (`FoundryIndustry.StreamFor(seed)`, constants distinct from the layout's, `MissionSites`', the structure's and the ground's). Integer maths only (sight lines in `FoundryStructure.Fx` fixed point, `ISqrt`), no float, no clock. Draws counted in `FoundryLevel.IndustryDraws`; facts out in `FoundryLevel.Industry` (kind, id, rect, yaw in quarter turns, y0, voxel boxes, holder cells; unhashed, the grid is what the sim hashes). `DistrictProfile.Industry` switch (on for the Foundry) for tests.
- **Voxel boxes and walk tops are the pieces jsons' own**, mirrored as constants in an `IndustryShapes` table in the same file (rotated by quarter turns only); a test compares the table with the four jsons. Inks: Rust pipes and legs, Stone cradles and plinths, Ochre crane decks, Slate housings (existing inks).
- **Keep-outs (every piece, S and D footprints):** `FoundryStructure.HousingKeep` (streets, plazas, both lane bands, rail band, Strike compounds, pads, depot, dock, Pickup + 16, cache, pod pads, scale house, gallery, spire, s12 pipe rack, freight car, tunnel and approach, perch decks + `CoverMarkM`, the chimney fall), plus: `FoundryStructure.LaneBand` + `LaneMargin` 4; every Level mark (mission marks at alerts 1-3 included) + 8 m; S tops 24 m or more off every Perch and SniperSpot mark (K12); the 63 m disc and the 63-90 m band (`InBand`); housing H1-H6 + 6 m; fillers + 2 m; F2 cuts and docks + 2 m; the conveyor bridge and lip + 4 m. **Exceptions, by name only:** C1's D span over the north street; T2's D gallery over site 2's compound above 16 m; K1 over Stop 5 (skin, no voxel). A piece that fails a keep-out on a seed is dropped (logged), never moved into another zone.
- **Nothing is enclosed:** after E, every nav node reachable before stays reachable (K14 widened), and no new ground pocket a mech fits is out of a walker's reach within 4 m.

## 4. Protocol, pins, docs

- **Protocol main + 1, after F2's** (re-read `Net/HlBuild.cs` on main before landing; Convoy round 1 and the Undercity pass take numbers too). Cause line: "Foundry slice E: pipes, ore line, cranes and tank farm are voxels, a world change with no message change". kr0 may fold F2 and E into one bump (open call).
- **Moves, re-recorded once with a dated cause line:** `FoundryConvoyPair` and every Foundry replay or golden that hashes the grid (structure seeds 1 and 4242, `FoundryGenTests` seeds 4 and 42 if they pin the grid); protocol pin lines in `HardlightFlagTests`, `HardlightSalvageTests`, `HardlightTuneDataTests`, `HardlightUnknownStopTests`, `NetCoreTests` (two), `hardlight-tdd.md` s7. The Convoy goldens are the Convoy thread's files: E re-records them only after Convoy round 1 lands, with the cause line, and tells that thread.
- **Must not move:** `Draws`, `StructureDraws`, `GroundDraws`, `AlikePinned`, the hero mesh pins (`SliceAPin`, `SliceABPin`, `SliceABCPin`), Level1Solo, Level1SoloWithElite, Level3Pair, DeckJuggernaut, TandemRevivePair. If one moves, stop and report.
- **Docs the build updates:** `design/prototypes/hardlight-tdd.md` s4 (the industry pass and its stream), s9 (the S/D rule, skins replace inside their box, the far mesh), s10 (tests), s11 (budget row); `design/prototypes/hardlight.md` Foundry line. s13 rows (truth rule, new ids, D8 re-route, O3, quay gauge) are the city-planner's.

## 5. Views and budget

- **Pure placement** `Runtime/Dressing/Kit/IndustryPlan.cs` (implementer): `f.Industry` to instances (id, LOD meshes, pivot, yaw, chunk key, holder cells), its own id table so K15's 40 ids stay as they are (the city-planner adds the rows).
- **Mount** `Runtime/DistrictView.Industry.cs` (tech-artist): S pieces replace their voxels inside their box (TDD-D52); every piece merges into the kit's existing 64 m chunk meshes on the set-F material and the shared glow; D parts hide when a holder chunk falls; the GLBs copied to `Art/Meshes/FoundryKit/{Pipes,Conveyor,Cranes,Props}/`. Shadow of replaced voxels: the tech-artist's ruling (main plan item 2), default the hidden voxels keep their shadow pass. **0 new casters.**
- **LODs:** the authored lod0/1/2 GLBs. LOD0 inside the kit ring (48 m web, 64 desktop), LOD1 to 96 / 160; past it the S voxel faces are the impostor. D overhead parts (galleries, jibs, C1 span, gates) would vanish past the ring, so their LOD2 goes into one merged **industry far mesh** (one renderer, set-F only, rebuilt inside the 2.5 ms remesh budget when a holder chunk falls).
- **Budget:** **0 new materials** (the plan's one new material stays reserved for smoke), 0 new shaders, keywords or textures. Draw calls: E adds at most **+9 web, +12 desktop** over all passes (the far mesh's 3, plus a set-F submesh in a chunk that had none), and the totals stay **inside 90 web and 150 desktop** at seed 4242 (verifier measures on and off). Web fallback if over: the far mesh off on WebGL (fog hides it at night). Triangles: E LOD0 at most 40,000 (R1 about 14,000; a chunk at most +8,000), LOD1 at most 12,000, far mesh at most 3,000; UInt16 per chunk unless the merge already switches.
- **Plain view first:** the voxels draw as blocks; ASSET r2 pieces draw as code boxes until they land (art never blocks). **Art-director r2 asks (own files only):** ASSET-095 `pipe-bridge` as a long span (8 m truss modules plus towers, underside 14, 32-40 m); ASSET-096 transfer tower that docks on all four faces (T2 turns the line); ASSET-099 `height-gate` with 1 x 1 posts and beam modules for 24 and 32 m streets; ASSET-097 yard-gantry bridge parked, hook at 12 m or more, fitted to s12's gantry boxes.
- **Switch:** `IndustryView.On` (static, tests and captures). A `look industry` word waits until the Undercity pass releases `LookProfile.cs` and `DevConsole.cs`.

## 6. Tests (EditMode; seeds 1-60 plus 4242, alerts 1-3)

`Gen/Tests/FoundryIndustryTests.cs` (new):
1. **Determinism and isolation:** one seed, one grid and one `IndustryDraws`; with `Industry` on vs off the grid differs only inside the listed boxes; the other draw counts unchanged; Undercity and Arena grids unchanged.
2. **Shapes:** `IndustryShapes` equals the voxel boxes and walk tops in the four `<pkg>-pieces.json`; every S box is solid in the grid; every walk top is standable (`FloorAt`) for the mech.
3. **Placement:** every piece in its zone row and out of every keep-out of s3 but the named exceptions; R1 ends at its two housings (K19); C1 perpendicular within 10 degrees, span underside 14 m or more over the street and pavements at every 4 m sample, towers 4 m or more off the street and lane band, its two gates 16-32 m off (K20); C1 found on every seed (else listed with its first failing gate); no S cell under 12 m and no D part under 12 m over a street, plaza, lane, rail or pad cell (K10); rule 3 lines clear of every D part; S tops 24 m off Perch and SniperSpot marks (K12).
4. **Non-regression:** F1-F16 and K1-K25 pass with E rows applied (K2); K8 lines to the stack, tower and uplink tops clear; K21 (a)-(d) hold and seeing samples drop by at most 5 percent; F10 perches and their disc lines unchanged; F6 and K18 (no roof-hop cell above 45 m that s12 did not reach); F13 (no fall footprint in the lane + 4).
5. **Convoy untouched:** every column within `TruckLaneW / 2 + LaneMargin` of routes A and B is identical on and off, all heights; truck `FloorAt` unchanged along both; plazas, truck spots, control spots identical.
6. **Strike and Uplink untouched:** each compound's cells identical but T2's D gallery (no voxel); chimney fall, tunnel and roof route (F6, F11) as before; disc, band, pits, terminal unchanged.
7. **Nothing enclosed (K14):** the walker nav nodes reachable before E are reachable after.

`Tests/HardlightFoundryIndustryTests.cs` (new, solo Raid, seed 4242 and five more):
8. **No stuck spots:** the mech, teleported (`RaidDev`) beside every S piece and under R1 and K4, walks out in 2 s under held input in 8 directions; a tick in the 2 m gap under R1 between cradles is out within 1 s; scrap dropped there is picked up from beside the pipe.
9. **Destructible:** a blast on a cradle drops the pipe cell above by today's rules; T2's chunk falling hides both galleries; K2's plinth top falling hides its jib; C1's tower falling hides the span.
10. **Hash:** with `IndustryView.On` on vs off, `StateHash`, grid and chunk hashes equal over 240 Strike ticks (K3); a 240-tick Convoy pair runs and its new pin is recorded once.

`Runtime/Feel/Tests/HardlightFoundryIndustryViewTests.cs` (new, tech-artist): every mesh inside its piece's voxel box (TDD-D52, 0.5 m); 0 new materials, casters and shaders; draws and triangles on vs off within section 5; the far mesh has only D parts; nothing mounts on the Undercity; photo mode keeps it; `GroundPlan` draws no floor piece under an E footprint.

No PlayMode test: standing, jetting and cover are sim movement, covered in EditMode with held input.

## 7. Specialists, feel, captures

- **Exploit-hunter** (plan mode now, build mode on the branch):
```yaml
request_id: 2026-11-22-foundry-industry-e
mode: plan
question: "Do slice E's pipes, ore line, cranes and tank farm add perches, sniper lines, stuck spots, farm spots or Convoy and Strike skips?"
scope:
  - design/plans/2026-11-22-foundry-industry-e.md
  - design/city-planning.md#12
  - design/city-planning.md#13
  - art/hardlight/kit/foundry/blender/pipes/pipes-pieces.json
  - art/hardlight/kit/foundry/blender/conveyor/conveyor-pieces.json
  - art/hardlight/kit/foundry/blender/cranes/cranes-pieces.json
  - art/hardlight/kit/foundry/blender/props/props-pieces.json
  - unity/Assets/Hardlight/Sim/RaidSniper.cs
  - unity/Assets/Hardlight/Sim/Nav.cs
  - unity/Assets/Hardlight/Sim/Raid.cs
change_ref: BOARD.md#foundry-slice-e-mid-scale-industry-plan-architect-2026-11-22
budget: { max_findings: 12 }
```
  Look at: new standable tops (R1's 6 m walk and 10 m housing roofs, T1 and T2 roofs at 24, C1 towers at 15 beside Stops 5 and 6, K4's 14 m deck over the dock road's last leg, tank decks at 13 beside a 24-32 m hall roof, plinth ledges) as `RaidSniper` flat-top picks and player camps a walker cannot ram (GDD-D157); sight lines from them to the lane, truck spots, control rings and Stop 8; cover lines (R1 is a 244 m wall at the map edge); the 2 m gap under R1 (ticks, scrap); stuck corners between cradles, bund walls and the tank farm opening; T2's gallery over site 2 as a visual screen; walker paths round K2 and the portal; anything a Strike collapse drops into.
- **Game-feel** (build mode, the gate): grade that the works feel huge round you and are usable: you hide behind a cradle and step up onto the pipe, the ore line crosses the smelter yard's sky, the pipe bridge passes over the truck at the plate store, the cranes stand over the quay; nothing slows the Convoy or hides a threat; readable day and night.
- **City-planner:** review the placements and write the s13 rows (truth rule, ids, D8 re-route, O3, the quay gauge in the zones paper). **Tech-artist:** look review, the shadow ruling, the far mesh. **Narrative-consistency:** none (no text, names or State marks; Rust, Ochre, Stone, Slate only, K24).
- **Captures (verifier):** `art/hardlight/playtest/2026-11-2x-foundry-industry-e/`, gameplay camera with the HUD on, shader pinned `look shader flat` (FLAT), muted: (1) north street at C1 heading east, Stop 5 behind; (2) the Convoy truck at Stop 5 under the gantry; (3) the smelter yard from its gate (z 324) looking north-west at the ore line; (4) the mech on R1's top at x 270 looking south over the cooling zone; (5) the dock road heading south with K4, K3 and the tank farm; (6) the mech behind a cradle under fire; (7) the insertion pad looking north at K2. Day and night; **photo mode** and the high orbit on the same spots; on vs off pairs; beside F2's after set; frame stats (web draws, ms) on and off.

## 8. Calls and scope

- **kr0:** F2 and E one bump or two; the truth rule (D over 14 m above streets) as an s13 city rule; the new standable tops if the exploit-hunter flags them. **No GDD rule change, no decision row.**
- **Out of scope:** Sim, Net messages, Core, saves; the Convoy route, stops and files; D4-D7, D9 and the works story (G); P1 over the gate road and P2 run main (re-route first); smoke and plumes; audio; signs and names; the Undercity.
- **Juicer:** skipped (no sim event; the feel is placement and look, graded by game-feel).
- **RAG queries not run (no Bash):** `art:find "pipe bridge"`, `art:find "transfer tower"`, `art:find "portal crane"`, `lore:ask "who runs the Foundry works"`.
