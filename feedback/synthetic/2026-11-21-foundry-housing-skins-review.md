# Review: Foundry kit slice 4b views, the housing set H skins (round 1)

Reviewer, 2026-11-21, read cold. Branch `claude/foundry-housing`, `git diff bd01a34b..HEAD` (code c6c9c567; the art merge fc8d6202 was reviewed as art). Read against: BOARD slice 4 plan (4b views and 4b tests bullets), `design/plans/2026-11-20-foundry-city-kit.md` sections 1, 2 and 5, `design/city-planning.md` section 13 (Pieces, Recipes, Housing, rules 1-5, K4, K5, K11, K13, K15), `art/specs/ASSET-086-foundry-housing-set.md`, the six captures in `art/hardlight/playtest/2026-11-21-foundry-housing/`. Unity was not run here: the counts quoted below are the implementer's.

**Verdict: not review-clean. 3 must-fix, 3 budget verdicts (one goes to the architect), 5 should-fix.**

## Checks that pass

- **Sim/Gen/Net/Shaders untouched:** `git diff --stat bd01a34b..HEAD` on `Sim/`, `Gen/`, `Net/`, `Shaders/` is empty (there is no `Hardlight/Core`). View-only, as the plan asks. 4b moves no pin, so `FoundryConvoyPair` and the Foundry pins cannot move from this diff. Ignore Level1Solo and the other two (the base predates main's re-record).
- **Determinism (view):** the kit plan draws from its own per-building stream; `NeonOffMixedChunks` reads a HashSet only for `Contains`; the plan hash now covers `Mass`, `House`, `HousingClash`. Nothing reads the clock, Unity time or `Random`.
- **F pieces are not weakened by the housing skips.** K4 (`House(i)` continue), K4 neighbours, K5 (the pair skip needs the same kind) and the hall-runs test skip only housing. The K1 floor-line rewrite (`(i.Y - b.Base) % fl`, `end == b.Base`) is slightly *tighter* for halls (y 4 inside the 8 m base no longer passes). The K10 hall canopy margin check, the K15 roof-deck rule (s13: `parapet` on a housing roof) and the K13 F glow rule are kept.
- **K13 neon:** `KitMeshes.NeonSlot` gives a neon slot only to `bay-workshop-front` in `KitZone.Base` (an H-only piece). The test checks base only, `Y + Hgt <= 8`, the variant's own neon, alpha always lit, and no neon, glow or GovRed mass or trim on housing. Pass.
- **HlMeshRefs:** 26 `kit-h-*` GLBs plus the H atlas entry and `foundryKitStripsH` (10 values from `trim_layout_h.json`). The builder generalises `KitAtlas(name, layout)`. The GLB names, triangles, sizes and strips are tested.
- **Atlas meta:** `foundry-kit-h-trim.jpg.meta` matches the F atlas meta apart from the guid. Desktop is 2048 CompressedHQ, mipped, not readable; the WebGL override is `maxTextureSize: 1024`, `overridden: 1`.
- **Captures:** the H2 tenements and the H4 row read as housing at a glance: the floor rhythm, the AwnTeal shutters and the fire escapes (concept C accretion on tenements only). This matches the ASSET-086 brief.

## Must-fix

1. **The ring counts undersample the eye and drop the LOD hysteresis, and the web draw calls sit exactly on the row.** `unity/Assets/Hardlight/Tests/HardlightFoundryKitTests.cs:665` and `:673` (also `:645` for memory):
   - The eye is sampled on a 32 m lattice. A real eye can be up to 22.6 m off a lattice point, so it can take in one chunk more than any lattice point does.
   - `LodFor(d, web == 1)` is called with no current LOD. `KitTick` keeps a chunk at LOD1 until `Lod1 + LodSlack` (116 m on web), so the count misses the slack band.

   At 120 of 120 either gap can hide a real overrun. **Do:** sample the eye on an 8 m lattice (or at the chunk-corner candidate points) and count with `LodFor(d, web, 1)` (that is, r1 + slack). Log the worst renderer count next to the submeshes. If web then exceeds 120, stop and hand it to the architect (see budget verdict 3). Do not cut more neon to fit.
2. **The test the plan asks for, "H atlas memory", is missing.** The BOARD 4b tests line lists "counting tests (triangles, instances, materials, mesh bytes, H atlas memory) desktop and WebGL". No test counts kit texture memory against the plan s2 row (24 MB desktop, 6 MB web). **Do:** add a counting test over the kit atlases in `HlMeshRefs`, using the importer's desktop size and format and the WebGL 1024 override, asserted against both rows. Two 2048 atlases are now resident; the verifier's s2 Editor figure was 11.2 MB for one.
3. **K5 for housing is weaker than the plan row, and nothing bounds it.** `HardlightFoundryKitTests.cs:1909-1925`. The BOARD 4b tests line says "K5 housing within 32 m differs in floors and mass colour". The test accepts:
   - pairs that differ in only one of the two, if the kit tone differs;
   - pairs alike in both (`genSame`), with `Differ >= 1`, which only needs the tone to differ.

   No assert bounds `genSame`. Floors and mass are FoundryStructure's (4a, hashed), so the kit cannot fix this. **Do:** pin `genSame` (and `toned`) to the measured worst as a regression ceiling now, print them in the hand-off, and list it for the architect. The choice is either a 4a Gen rule (neighbouring housing differs in floors or mass; a Foundry pin re-record) or a section 13 K5 wording that counts the kit tone as a housing field (city-planner).

## Budget verdicts (the three changed asserts)

1. **Mesh memory (resident peak 9.87 MB, worst seed 45, instead of every chunk at both LODs, 21.97 MB): keep, as a sound reading.** Plan s1 says "LOD1 is merged for every chunk at load; LOD0 ... merged on demand for chunks within the LOD0 ring and freed outside it". s5 says "LOD0 is resident only near the camera". `KitTick` does free LOD0 at once outside r0 + slack (`DistrictView.Kit.cs` KitTick), and an existing test proves the free (`HardlightFoundryKitTests.cs:1272-1274`). The peak also uses the desktop ring (64 + 4 m) for both builds, which is conservative for web. Two tightenings:
   - the same 32 m lattice as must-fix 1;
   - the plan names the quad estimate (`KitCatalog.MeshBytes`), which is no longer asserted. Assert it on the same peak, so the counting method the row names still runs.

   The architect should change the row's wording to "resident peak (LOD1 all + LOD0 ring + sources)". The s5 fallback (one quad a run of blank bays at LOD1) is not needed at 9.87 MB.
2. **Renderers (every chunk at once against the desktop 48; web 32 inside the web LOD1 ring): keep.** The row is "Kit renderers in view ... counting EditMode test on the ring". The old "every chunk ≤ 32" was a stronger proxy that the row never asked for. With no eye set, all 37 LOD1 chunks show for at most a frame, and only before `SetKitEye`. Tighten as must-fix 1 (lattice and slack), and log the worst ring renderer count, which the note does not print today.
3. **Draw calls 120 of 120 on web (desktop 174 of 200) and materials 6 of 6: send to the architect. Zero web headroom is not acceptable as it stands.**
   - The 120 is a proxy measured under the gaps in must-fix 1. The row is shared with slice 3 landmarks and slice 5 (St, I sets, tags), which have no room left.
   - The fit is bought by a content cut made to the test. `KitPlan.Housing.cs:42` `NeonOffMixedChunks` turns shop neon off in every chunk that also holds F pieces. kr0 asked for shop neon at street level, and the captures show almost none (h2 street night: one pink and one cyan display in the whole frame).
   - The 6 materials meet the cap's number but not its makeup. The row reads "one per set (F, H, St, I), one glow, one tag decal". The build spends the slots on a second glow and two neons, so St, I and the tag decal have no material left.

   Options for the architect: (a) one neon material, hue in vertex colour (tech-artist to confirm `HlInkLit` emission can take vertex colour); this saves a material and lets neon drop the chessboard; (b) merge F and H glow (needs a shared glazing region or a shader read of the set atlas); (c) web LOD1 ring 112 to 96 m; (d) change the row. After (a) or (b), bring neon back to mixed chunks. Until then, keep the 120 assert, not a relaxed one.

## Should-fix

1. **The housing canopy is not at the base top, and its "overhead" check is gone.** `KitPlan.Housing.cs:21` sets `CanopyY = 2` (y 2-3). The s13 `canopy` row says "at base top", and the housing base top is 4 m. `HardlightFoundryKitTests.cs:878` replaces the hall's `Y >= 4` (rule 2: D is "overhead") with `Hgt <= 1`. The cells under it are unguarded own pavement, which mechs can walk, so an 8 m mech walks through an awning at shin height. **Do:** set `CanopyY` to 3 (top at the 4 m base top), assert `Y + Hgt == HouseBase`, and ask the city-planner whether a 4 m awning over walkable own pavement meets rule 2.
2. **The tenement accretion in the plan is not built and not written down.** BOARD 4b lists `balcony-cage`, `sign-arm`, `cable-bundle`, `roof-antenna`, `roof-ac-cluster` from the 031 code. The s13 Tenement recipe and ASSET-086 "Kowloon accretion" expect them. None is placed, and K4's "cages only on tenements" passes vacuously. **Do:** either build them, or record them as not built in the TDD 4b bullet and on BOARD.
3. **No BOARD open item, though the test says there is one.** `HardlightFoundryKitTests.cs:635` reads "BOARD open item", but BOARD has none. The orchestrator or verifier must list budget verdicts 1 and 3 and must-fix 3 under Open questions. The reviewer does not edit BOARD.
4. **SRP batches row (desktop 24) is uncounted.** Housing adds up to 4 more materials a chunk. The verifier should measure it in the Frame debugger at the s2b cameras and the H2 and H4 spots.
5. **Fun check: neon density.** The h2 street night capture reads as amber windows plus sodium; the pink and cyan street-level identity kr0 asked for is nearly missing. Re-capture after budget verdict 3, and have game-feel or the tech-artist look-review judge the neon share (`ShopNeonPct` 35 % of shopfronts before the mixed-chunk cut).

## Nits

- `HardlightFoundryKitTests.cs` `TheKitHoldsTheDesktopAndWebCounts`: the note should print the worst ring renderers (web and desktop) and the seed of the desktop worst.
- TDD 4b bullet: when the rows settle, move the as-built budget numbers into `hardlight-tdd.md` section 11, as the plan header asks.
