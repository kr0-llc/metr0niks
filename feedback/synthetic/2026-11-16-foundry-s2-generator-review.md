# Review: Foundry slice 2, generator profile and mission sites (round 1)

Reviewer, 2026-11-16. Branch `foundry-s2`, diff `4bf61cb..HEAD` (4 commits: `DistrictProfile`, `FoundryGen`, `MissionSites`, `FoundryGenTests`, hardlight-tdd section 4, BOARD hand-off). Read against build plan sections 0, 3, 13, TDD-D38/D39 and design/city-planning.md section 12 (F1 to F14).

**Verdict: changes needed.** One must-fix (the service tunnel is invisible to the nav, and the street-reach test hides it), two should-fix test issues, the Editor-suite cost, and smaller items. The generator itself is clean: integer only, deterministic, Undercity untouched.

## What I ran

- Own scaffold under `/tmp/claude-0/rev-s2/` (.NET 8, Release). The test file **compiles against NUnit 3.5.0** (Unity's version). Under .NET 8 the 3.5 runtime will not load, so I ran with 3.14.
- `FoundryGenTests` with `Seeds = 10`: **29/29 pass in 28 s** (Release). The implementer's 10 minutes was a Debug build with 60 seeds.
- Pins reproduce: seed 4 `10c3c1b3557bdb76`, seed 42 `6e32c89902320f3e`. `Generate(4, 2)` (2 voxels per metre) builds 1200 x 193 x 960 with 8 pits and 8 halls.
- A probe: one `Generate` allocates 28.0 MB, and each `Walk` allocates 27.9 MB and takes about 0.7 s in Release.
- `npm test` passes (detmath ban ok: `System.Math` trig appears only in `Tests/`, which the ban allows).
- `Gen/RaidGen.cs` is not in the diff. The four new `.meta` guids are unique.

## Findings, worst first

### 1. MUST FIX: the service tunnel (10 m clear) is under `NavClear` 11, so no enemy can path into site 3, and F5 does not notice
- `DistrictProfile.cs:203` `TunnelClear = 10`; `FoundryGen.cs:307` puts the roof slab at `TunnelClear`, so voxel rows 1 to 10 are clear and row 11 is solid.
- **Would mechs fit?** Yes. The mech moves by its own body test (3x3, 7 cells); walkers (7) and Bulwarks (8) would also fit physically.
- **Would nav use it?** No. `Nav` bakes nodes only where `HlTune.NavClear` (11) cells are clear (`Sim/Nav.cs:34,46`). Probe, seeds 1 to 5, walk from the insertion:

  | clear, half-foot | site 1 inside | site 2 inside | site 3 inside (`a3.Grow(-WallT)`) |
  | --- | --- | --- | --- |
  | 10, 3 (`WalkClear`) | yes | yes | yes |
  | 11, 3 | yes | yes | **no** |
  | 11, 2 (nav-like) | yes | yes | **no** |

  Nothing else in the district changes between 10 and 11: the depot, dock, Pickup and T are reachable at 11.
- **Consequence for slice 5:** site 3's garrison is nav-sealed in the compound, responders cannot reach a mech inside it, and an enemy loses its flow target while a mech is in the tunnel.
- **Why the tests miss it:** `WalkClear = 10` (`DistrictProfile.cs:230`), but `RaidGen.Clear` and `NavClear` are 11. F5 (`FoundryGenTests.cs:237`) and F11 (`:532`) therefore test a body the nav never bakes for.
- **Fix:**
  - Set `TunnelClear` to 12, the same as `Headroom`, so the tunnel matches every street.
  - Add a `TunnelRoofT` field (2) and raise the tunnel walls to `TunnelClear + TunnelRoofT`. Today the roof is `wh - TunnelClear` thick, and that becomes 0 at 12.
  - Set `WalkClear = 11` (or mirror `RaidGen.Clear`).
  - Add `Assert.GreaterOrEqual(p.WalkClear, RaidGen.Clear)` and `Assert.GreaterOrEqual(p.TunnelClear, p.WalkClear)` to `Defaults_MatchThePlan`.
  - Section 12 says "10 m clear"; it is a T, so the city-planner should update the section to 12. Also update the hardlight-tdd line ("the service tunnel is 10 m clear", `hardlight-tdd.md:65`).

### 2. SHOULD FIX: F5 and F11 pass site 3 without the tunnel
- `ReachesRect(g, seen, m.Strike[i].Area)` (`FoundryGenTests.cs:243, 247-253, 533`) tests the mission rect, and that rect is jittered ±`SiteJitter` off the walls, which never move. The rect then holds a strip of up to 4 m **outside** the compound wall.
- Probe: with the tunnel sealed, F5's site 3 check still passes on **10 of 20 seeds**.
- `F6_Site3ByStreetIsTheTunnelOnly` (`:257-269`) is negative only: it shows nothing else gets in, but never shows that the open tunnel does.
- **Fix:** test site 3 (and site 2) against the walled interior, `SiteAnchors[2].Grow(-WallT)` and `Zones[3].Area.Grow(-WallT)`. Add a positive case to the tunnel test: tunnel open → interior reached with `WalkClear`. With finding 1 fixed, that is the check that would have caught it.

### 3. SHOULD FIX: Editor suite cost (60 seeds, about 28 MB per generate and per walk)
- Roughly 13 tests each regenerate 60 districts: about 780 x 28 MB, which is about 22 GB of allocation churn, plus about 130 walks of 28 MB each.
- On .NET 8 Release, 60 seeds would take about 3 minutes. The Editor runs Mono, normally in Debug code optimisation, with a non-moving GC that handles 28 MB arrays badly, so expect 15 to 30+ minutes and a large memory peak. The verifier runs this suite every slice, so that is too much.
- **Fix:**
  - (a) By default, use RaidGenTests' set (`{1..8, 42, 1234}`, 10 seeds; 28 s in Release here).
  - (b) Move the full 1 to 60 sweep into a separate `[Explicit("60 seeds: run by name")]` fixture, or tag it `[Category("FoundrySweep")]` and have the verifier run it once per generator change. This follows the existing "300 seeds, Explicit" precedent.
  - (c) Generate each seed once per fixture (`[OneTimeSetUp]` cache) for the read-only tests (F2, F3 lane, F4, F7, F8, F9, F10, F13, F14, halls, layout). Regenerate fresh only for the tests that mutate the grid (F6 tunnel-only, F11).
  - (d) `FoundryGen.Walk` (`FoundryGen.cs:116`) can take a reusable `bool[]`, or use a `BitArray` (3.5 MB).
  - Section 12 says "seeds 1 to 60": note on BOARD that 60 is the sweep and 10 the default.
- `[Timeout]` on `[Test]` already appears elsewhere in the repo, so I do not flag it. Do not rely on it to stop a slow Editor run.

### 4. SHOULD FIX (budget): `FoundryGenMeasure` does not measure what TDD-D38 asks
- TDD-D38 and plan section 3 ask for generate, mesh and **nav bake** time, nav node count and `RefreshFlow` against the Undercity. The probe (`FoundryGenTests.cs:674-691`) substitutes a Gen walk, because Gen cannot see `Sim/Nav`. The recorded numbers are also from a Debug build (mesh 11.8 s for both districts' ratio).
- **Fix:** move or duplicate the probe into `Hardlight/Tests`, which references Sim. Bake `new Nav(grid)`, record the node count and one `Nav.Field` refresh, and record both in `tuning-runs/` from the Editor. Until then the "540 x 432 fallback" decision has no data. This can be the verifier's step, but the test has to exist.

### 5. Deviations from section 12 (implementer's list), judged

| Deviation | Verdict |
| --- | --- |
| Canyons start at z 92 | Accept (the table overlapped the run by 1 m). City-planner: fix section 12. |
| Run to x 600; west road and spine from z 82; east lane to z 480 | Accept for F12. City-planner: decide whether a street running into the north map edge needs a built end (section 6, H1). |
| Scale house, gate posts, barrier as marks only | Accept for slice 2. The scale house (16 x 12 x 8) is cover on the G1 apron; it must land in slice 4 (Convoy), so carry it into that plan. |
| Ladle pits as floor glow, no depth | Accept (hazard slice 8). F9 is partial until the pits are 4 m deep; say so in the F9 comment. |
| 8 m pipe rack, because the stack tip (x 196) is 44 m short of the pump house (x 240) | Accept. Section 12 contradicts itself (136 + 60 = 196). But the F6 assertion `Math.Abs(cf.X1 - PipeRack.X0) <= 10` (`FoundryGenTests.cs:299`) is trivially 0 and its message claims the section 12 rule. Reword it, and add the negative: with the chimney standing, site 3 is **not** reachable by roof (the "opens the roof route" rule). City-planner: rewrite the section 12 line. |
| Towers at x 218/322, z 350/440 (not 56 m centres) | Accept as a T. It changes the 2 x 2 cluster silhouette of canon map ASSET-067, so flag it for the city-planner and kr0's look pass. |
| Halls 40-43 x 48-56, 8 on every seed | Accept the size (the spec's range rotated, at its narrow end). **Fun risk:** the probe saw 8 halls on all 20 seeds, so the 7-9 range is never used and the canyons barely change between raids. Widen `HallWHi` or the canyon draw so 7 and 9 occur. |
| Site jitter ±4 m | **Question it.** The walls and set pieces are fixed, so jitter moves only a logical rect off its own walls (that is the cause of finding 2). Redraws never fail (0 anchored, 3-4 tries on 20 seeds), so TDD-D39's redraw and anchor contract is vestigial here. Set `SiteJitter = 0` for walled sites, or define `Area` as the anchor and draw only posts and guards. Architect: note it under TDD-D39. |
| AwnRed stands for GovRed | Accept until the look slice; F14 reads `StateRects`, so the swap is one line. |
| No uplink plinth | Accept: the uplink rides the spire, off the disc; F8 holds. |

### 6. Duplicate Support marks after the hookup
`FoundryGen.cs:269, 292, 303` adds Support marks for the gallery legs, the stack and the pump house, and `MissionSites.cs:132` adds one per site again. Hookup step (2) copies both lists into `Level.Marks`, so the stack and pump house get two Support marks each, and gallery leg 0 gets two. **Fix:** keep the site's Support in `MissionSites` only, and keep the extra gallery legs in `FoundryGen` with a distinct `Ref`. Or have the hookup skip `FoundryGen`'s Support marks.

### 7. Ladle pits reuse `Vat` marks
Pits use `FoundryMarkKind.Vat` at y 0 with Ref -1 (`FoundryGen.cs:425`), and gallery vats use `Vat` at `DeckY` with Ref 0. The hazard slice would have to tell them apart by y. Use Ref -2 for pits, or ask the architect to add a `Pit` kind before `MarkKind` is appended (appending later would cost another enum edit).

### 8. "Every number a DistrictProfile field": mostly met, a few gameplay literals left
Drawing details are acceptable as code: paint offsets, container seams, window rows, the buffer stop. These literals shape play and should be fields:

| Literal | Where | Why it matters |
| --- | --- | --- |
| Bollard rows at `run.Z0 - 9` / `run.Z1 + 8` | `FoundryGen.cs:255` | Cover on the aprons |
| Hall sawtooth 3 m tall, 4 m deep, 8 m pitch | `:396` | Roof height for perches and roof hops |
| Tower taper `h * 3 / 5`, `r - 2` | `:312-313` | Tower shape |
| Perch deck thickness and legs 2 m | `:335-338` | Perch structure |
| Vent offset `Range(0, 7)` and pit offset `Range(0, 2)` | `:344, :407` | Where vents and pits fall |
| Pit margins `Grow(1)`, `Spire.Grow(4)` | `:412` | Where pits may sit |
| Keep margins `Grow(2)` | `:209, 212` | What fill must stay off |
| Crane 3 m | `:213, 249-250` | Crane footprint |
| Post tries `8 * SitePosts`, scan step 4 | `MissionSites.cs:171, 176` | Guard post placement |
| `RubbleH = 4` | `FoundryGenTests.cs:521` | Collapse rubble height |

`RubbleH` will need a home when slice 5 draws real collapse rubble (`MissionTune` or the profile).

### 9. Small
- `FoundryLevel.Draws` (`FoundryGen.cs:32`) is described as "a cheap check that the stream did not change", but nothing asserts it. Pin it for seed 4 next to the hash.
- The mission layout has no pin. `MissionSitesEditNoVoxelAndRepeat` checks repeatability, not stability. Add a digest of seed 4's site rects and posts so a draw-order change in `MissionSites` (TDD-D39's fixed order) shows up.
- `RaidLevel` fields that the Foundry fills with zeros or stand-ins: `StairSt`, `RampX/Z`, `StairTop = StairFoot` = the yard apron, `DeckW` 0 (`FoundryGen.cs:376-380`). Slice 3 must audit every `Raid*` reader of these before `District` calls `FoundryGen`. Add that line to the BOARD open item that already names the band test.
- `MissionSites.Place(..., int alert = 2)` departs from the plan's signature. It is fine, but the hookup's `District` has no alert, so `Level.Mission` is always the alert-2 layout. Say so in the TDD line.

## Checked and fine
- **Determinism:** integer maths, a SplitMix `Rng` struct with separate layout and mission streams (TDD-D39 seeds as written), no `Dictionary`/`HashSet`, fixed loop orders, no clock or Unity. `System.Math` is used only for `Min/Max/Abs`. The cos and sin table is integer.
- **Undercity untouched:** `RaidGen.cs` unchanged. `DistrictProfile.Undercity` only reads `RaidGen` consts and is tested.
- **Test realism (Unity NUnit 3.5):** compiles against 3.5.0. Tuple `AreEqual`, `Is.InRange` with mixed int and double, `TestContext.WriteLine`, `Explicit` and `Timeout` are all 3.5 API. `Math.Atan2/Tan` in the tests is allowed by the detmath ban.
- **Plan coverage:** F1, F2, F3 (lane 16 m by 6 m and fillets), F4, F7, F8, F9 (count, gaps, 15% band), F10 (sectors and sight lines), F12, F13 and F14 match section 12. The gallery underside is at 12 m, the legs sit outside x 188-212, and `Defaults_MatchThePlan` pins the section 13 table.

## Hand-off
Back to the implementer for findings 1 to 3 (and 6 and 9 if cheap), then round 2. The city-planner gets the section 12 edits from findings 1 and 5. The architect gets the note on jitter and anchors under TDD-D39. The verifier owns finding 4's Editor numbers once the probe lives in `Hardlight/Tests`.

## Round 2 (2026-11-16, `23cb382..HEAD`: 1fe4599, dd7951d, fa3dde6, e256ee7)

**Verdict: pass.** Every round 1 finding is fixed or answered. Four low items are left; none blocks the verifier.

### What I ran
- My own scaffold, `/tmp/claude-0/rev-s2/t2/`: Gen + Sim + Core (non-test) + `FoundryGenTests.cs` + `FoundryNavMeasure.cs`, .NET 8 Release, NUnit 3.14.
  - Default fixture (ten seeds, cached): **32/32 pass in 34 s**. The 60-seed sweep is `[Explicit]` and was not run.
  - The new pins pass: grid, `Draws` 103/101, mission digest.
  - `FoundryNavMeasure` compiles against the real `Nav` API and runs.
- My own probe, `/tmp/claude-0/rev-s2/p2/`, with the real `Nav` bake on seeds 4 and 42:
  - 682 nav nodes inside site 3's walls, **562 of them reached by a flow field from the terminal**. Round 1 had none.
  - 132 of the 308 nodes in the tunnel rectangle are reached; the rest stand on its roof slab.
  - Hall counts over seeds 1 to 60: 7 halls on 20 seeds, 8 on 25, 9 on 15.
- Measure, .NET Release (the BOARD's figures are Debug):

  | District | Nodes | Bake | Full flow | 32 m rebake + flow |
  | --- | --- | --- | --- | --- |
  | Foundry | 65-66k | 43-48 ms | 17-20 ms | 6 ms |
  | Undercity (400 m) | 33-34k | 31-84 ms | 7-27 ms | 2-9 ms |

  The node ratio is 1.95x, inside TDD-D38's 2.2x. Against `plaza`'s 480 m Undercity it will be lower.

### Round 1 findings
| # | Status |
| --- | --- |
| 1 Tunnel under NavClear | **Fixed.** `TunnelClear` 12 with `TunnelRoofT` 2, and the walls carry the slab (`FoundryGen.cs` tunnel block). `WalkClear = RaidGen.Clear`. `Defaults_MatchThePlan` asserts `WalkClear >= RaidGen.Clear`, `TunnelClear >= WalkClear` and `TunnelClear == Headroom`. City-planning section 12 and hardlight-tdd are updated. The real nav now reaches the compound (probe above). |
| 2 False-green site 3 reach | **Fixed.** F5 and F11 test `Interior()`, the walled inside for site 3. The tunnel test now asserts the open tunnel leads in, then that the sealed tunnel does not. Walled sites have jitter 0 (asserted). |
| 3 Editor cost | **Fixed.** The default is RaidGenTests' ten seeds, generated once in `[OneTimeSetUp]`. `Fresh()` regenerates for the grid-mutating tests (F6 tunnel, F11). The walk buffer is reused. The 60-seed `FoundryGenSweep` is `[Explicit]` with `[Category("FoundrySweep")]`. The cache holds about 280 MB for the fixture's life and is dropped in `[OneTimeTearDown]`, which is acceptable. |
| 4 Budget probe | **Fixed.** `Hardlight/Tests/FoundryNavMeasure.cs` measures the real bake, node count, flow and a rebake-plus-flow. Its meta guid is unique. |
| 5 Deviations | Answered. The pipe-rack assertion now states its reason and adds the negative (no roof route to site 3 while the chimney stands). Hall variety is real. Jitter is per site, `{4,0,0}`. |
| 6 Duplicate Support marks | **Fixed.** `MissionSites` owns them: one per gallery leg, the stack and the pump house. A test asserts that `FoundryGen` adds none. |
| 7 Pits as Vat | **Fixed.** New `Pit` kind, appended last. F13 and the layout test count it. The BOARD hookup lists it. |
| 8 Literals | **Fixed** for everything listed: bollards, sawtooth, tower waist, perch deck and legs, pit stride and margins, keep margin, crane, post tries and scan step, `RubbleH`, and the `Slots` const. The remaining literals are drawing detail: seams, window rows, the buffer stop, the pipe-rack legs and the chimney rings. |
| 9 Small | **Fixed.** `Draws` and a mission digest are pinned. The alert-2 default is documented on `Place` and in the BOARD. The slice 3 `RaidLevel` audit is on the BOARD. |

### Remaining (low, no new round needed)
- **R2-1.** The re-record comment above the grid pins (`FoundryGenTests.cs`, `MatchesTheRecordedHash`) blames "the Pit mark, the vent offset and the pit second pass". Marks never touch voxels, and the vent and pit draws keep their old ranges. The grid moved because of the optional halls: the new `Pct(HallExtraPct)` draws, the 4th north-row hall and the second east hall. Correct the cause line so it states the actual cause.
- **R2-2.** For the verifier and architect: TDD-D38's "flow refresh under 2 ms" is missed by **both** districts in this measure on .NET Release (Undercity 2-9 ms, Foundry 6 ms). So the absolute 2 ms target cannot be judged from this probe; judge the ratio, and record the Editor run in `tuning-runs/` as planned. The Foundry's ratio to the Undercity is fine.
- **R2-3.** For the city-planner: the second east hall (520-576, 184-232) stands outside every zone in section 12's table. It lies between the quay (z <= 180) and the control spire (z >= 272). Section 12 also still describes the chimney tip "on the pump-house roof", and the pipe rack is not written into it. Both are already in the BOARD's city-planner list.
- **R2-4.** The new ten-seed default departs from section 12's "seeds 1 to 60" for the default run. It is noted on the BOARD; the verifier should run `FoundrySweep` once before the slice is called Done.
