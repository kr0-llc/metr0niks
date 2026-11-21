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

## Round 2 (2026-11-21)

Reviewer, read cold. Diff `3058790d..cf8a4fef`: the architect's ruling dd5b3bde (BOARD "Budget ruling", plan s2 rows and ruling paragraph), the tech-artist's shader 2b19bb38 (`_EmissionFromVertex`), and the implementer's fix round b917e714 and cf8a4fef. Unity was not run here. The counts are the implementer's: web 81 draw calls (target 90, row 120), desktop 150 (target 150, row 200), renderers 13 / 24, resident mesh 9.88 MB, atlases 10.67 / 1.33 MB.

**Verdict: not review-clean. 2 must-fix, both in docs and wording; the code passes. 6 should-fix.**

### Round 1 items

- **Must-fix 1 (lattice and slack): resolved, not weakened.** `TheKitHoldsTheDesktopAndWebCounts` puts the eye on an 8 m lattice. It counts renderers and draw calls with `LodFor(d, web, 1)` and memory with `LodFor(d, false, 0)` (the desktop LOD0 ring plus slack, also used for web, which is conservative). It asserts both the targets (90 / 150) and the rows (120 / 200), and logs the worst renderers and draw calls per build with their seeds.
- **Must-fix 2 (H atlas memory): resolved.** `TheKitAtlasesHoldTheTextureMemoryRow` reads the importer's size, its WebGL override and the automatic format per platform, adds the mip chain, and asserts against 24 / 6 MB. It also asserts mipmaps on, not readable, and the 1024 override.
- **Must-fix 3 (K5 bound): resolved as an interim.** `genSame <= 51` and `toned <= 86` are now regression ceilings (`HardlightFoundryKitTests.cs:2040-2041`). Ruling item 4, the Gen colour pass with `genSame == 0` and a pin re-record, is **not built**. It belongs to 4a (`Gen/`). It stays open until that lands, so the ceiling is not the end state.
- **Should-fix 1 (canopy): done** (`CanopyY` 3). The rule 2 question for the city-planner is carried in the TDD.
- **Should-fix 2 (accretion): recorded** as not built in the TDD round 2 bullet.

### The ruling, built as written

- **3 materials, with the makeup asserted.** `AssertKitMaterialMakeup` checks:
  - F, H and the glow are distinct;
  - exactly one material has `_EmissionFromVertex`, with `_KitWin` 1, a raw grey gain of 3.4 and a white base;
  - the glow binds F's atlas;
  - the set materials have no emission-from-vertex and no schedule;
  - H is on its own atlas;
  - `MaxMaterials - 3 >= 3` (slots left for St, I and the tag decal).
- **Neon is back on every housing base.** `NeonOffMixedChunks` and the chessboard are gone. The hue comes from the shopfront's own `LitRoll`. A test asserts that both hues share a chunk. Measured: 445 neon shopfronts in mixed chunks.
- **Fallback (c) was applied as the ruling allows.** It came after (a)+(b) counted 93 web draw calls, which is over 90. Now 81 of 90.
- **Shader.** The vertex-hue branch is a material float in UnityPerMaterial: no keyword, no variant. Off, the albedo and emission are exactly as before (`emis = _EmissionColor` when off). GLES3 and Vulkan compiles of every pass are pinned. The 8-bit encode is checked: amber (75, 36, 2) over 3.4 is within one step, and the neon peak 1.7^2.2 ≈ 3.2 is under the 3.4 gain, so it does not clip.

### Determinism and WebGL

- **Determinism: clean.** `git diff --stat 3058790d..cf8a4fef` on `Sim/`, `Gen/` and `Net/` is empty. The neon hue is `LitRoll(seed, index, f, i, -7)`, a pure hash. `GlowInit` caches constants only. No clock, `Random` or Unity time is read in the plan. `KitPlan` is not in the sim hash, any golden or the wire. `Free` and `DesktopOnly` hash as 0 when the frontage is off, and the plan hash has no pinned value, only self-consistency. GoldenHash 2/5 is this branch's old base, as stated.
- **WebGL: clean in code.** `Lod1Web` 96 is used only through `LodFor`. The atlas WebGL override is tested. `FrontageWeb` is a `const`.
- **Dev toggles: cannot reach a shipping build or the plan hash while off.**
  - `FrontageOn`, `FrontageFull`, `FrontageRingM` and `FrontageOverlay` are plain statics. No console command or setting writes them.
  - `Frontage()` runs only under `FrontageOn`. `FrontageFull` and `FrontageRingM` are read only inside it.
  - The overlay returns early unless its flag is set.
  - `TheH1Frontage_IsOffByDefault` pins the default, and the on-test resets in `finally`.

### Budget verdicts

- **Desktop at exactly 150 of its 150 target: acceptable.** The ruling's target is "at most", and the 200 row still keeps 24 for slice 3 and 26 for slice 5. Two notes:
  - A draw call here is a chunk-slot (3 slots at most a chunk). Further 4b pieces on the existing materials (the accretion set) add no draw calls unless a chunk gains a slot, so the 150 is less fragile than it looks.
  - Any later slice 1, 2 or 4 change that adds a slot to a chunk goes to the architect. It must not raise the target.
- **The plan file still says 112 m: yes, flag it** (must-fix 1).

### Must-fix

1. **The 96 m web ring made three doc claims false (architect).**
   - `design/plans/2026-11-20-foundry-city-kit.md:37-38`: the LOD1 ring row and the impostor row still read "48 to 112 m" and "past 112 m". The ruling calls (c) "a plan tunable", so update both rows to 96 with a dated "(c) applied 2026-11-21, 93 > 90" note.
   - `design/prototypes/hardlight-tdd.md:277`: the Foundry kit rule bullet says "LOD rings ... 48 and 112 m". Add "web LOD1 96 m since the 2026-11-21 budget ruling (c)". TDD-D52 calls these tunables, so this needs no new decision row.
   - `unity/Assets/Hardlight/Runtime/Feel/HlFacadeHalls.cs:42` (a comment, "112 m on the web") is stale too. That one goes to the implementer and is trivial.
   - Say on BOARD that the web kit now pops to the voxel face 16 m nearer, so kr0 sees the trade.
2. **The H1 frontage breaks section 13 rule 2 (honest cover) when on, and nothing kr0 reads says so (implementer, wording only).** A free-standing 8 m x 4 m set H front on the ground, with no voxel and no collider ("Mechs can walk through it", `hardlight-tdd.md:286`), is not "flat on a face, thin or overhead". Rule 2 requires such a piece to be S. Shots and mechs pass through what reads as a wall. The frontage test checks only rule 3 (K11 lines) and the mark rings.
   - Today `FrontageOn = false` (`KitPlan.cs:255`), so nothing ships broken.
   - Do: add "breaks rule 2 (honest cover): turning it on needs a collider or voxel (a Gen slice and a pin re-record) or a section 13 rule change by kr0" to the `KitPlan.cs:255` comment, the TDD round 2 bullet, and the kr0 question for the frontage.
   - The coordinator's decision was a view-only experiment. Keep it as one; flipping the toggle is not the whole decision.

### Should-fix

1. **The overlay finds its shader the wrong way.** `Runtime/DistrictView.FrontageOverlay.cs:14` calls `Shader.Find("Sprites/Default")`. Do:
   - Use `HlShaderRefs.Find`, which `hardlight-tdd.md` s9 says is the only way Runtime gets a shader.
   - Null-guard it: `new Material(null)` throws.
   - Destroy the material when the kit unmounts. Today it leaks on each remount.
2. **The overlay draws a different ring from the one that gates the fronts.** `KitPlan.Frontage.cs:63` (`Res.FrontageRing = P.HousingMarkM`) and `:87` (`NoteCrossings` grows by `P.HousingMarkM`) use the profile's 10 m, but the gate (`:71`) uses `FrontageRingM`. Both are 10 now. Once kr0 tunes `FrontageRingM`, the overlay shows the wrong ring. Use `FrontageRingM` in both places.
3. **"The web count holds" for the frontage is untested.** The claim is at `hardlight-tdd.md:286`. `TheKitHoldsTheDesktopAndWebCounts` runs with the frontage off, and desktop sits exactly on its 150 target, so one strip in a chunk with no set H slot would break it. Either run the counts once with `FrontageOn = true` and log them (not asserted against the targets until kr0 turns it on), or drop the claim.
4. **The fixture teardown does not reset the dev toggles.** `Tests/HardlightFoundryKitTests.cs:48` `Forget()` should also reset `FrontageOn`, `FrontageFull`, `FrontageRingM` and `FrontageOverlay`, so a dev who sets one in the Editor cannot leak it into the cached plans of a later run.
5. **The neon look review is still owed.** It covers ruling item 3's "tech-artist look review judges the neon share" and the H glazing remap. `GlowV` shows slices of F's 4 m window patterns in H's 1 m windows. No tech-artist file dated 2026-11-21 exists.
   - In `r2-h2-street-night.png` the bright pink and cyan at street level are the dressing signs. The kit's own neon displays are hard to find among the shutters.
   - Neon now also gets the night gain (1.2) and the fog keep, a look change the TDD records.
   - Tech-artist: judge these; art-director: decide on moving H glazing into F's spare rows.
   - Verifier: capture a web build at the new 96 m pop, and measure SRP batches (round 1 should-fix 4, still unmeasured).
6. **Scope.** The H1 frontage (`KitPlan.Frontage.cs`, `DistrictView.FrontageOverlay.cs`, a new `KitBuilding` member, two hashed instance fields) is outside the 4b plan and the ruling. It is acceptable because it is off and pending kr0, but it needs a BOARD line and a Review Desk question that includes must-fix 2. Otherwise it is dead code with no owner.

### Open for kr0 (orchestrator to BOARD; the reviewer does not edit BOARD)

- K5 Gen colour rule (ruling item 4) not built; 4b's ceiling of 51 is interim.
- The H1 frontage: on or off, and the rule 2 cost if on.
- Web kit ring at 96 m: a visible pop 16 m nearer on the web.
