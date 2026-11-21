# Foundry kit slice 2b and step C (rain and fog): review, round 1

2026-11-20, reviewer (synthetic). Branch `claude/project-thread-udktbq`, diff `9526639e..d4323026` (e73aa23f, a23776a8, a80c5759, d86962d3, b3067cfa, ba7109c3, d4323026); read against `design/city-planning.md` section 13 as e73aa23f left it, the plan on `BOARD.md` and `design/plans/2026-11-20-foundry-city-kit.md`, the tech-artist hand-off and the s2b captures. The tech-artist look review (fde7f701) came in while I was reviewing; I do not repeat its look findings, but I flag where its ranked changes would collide with section 13. `tests/reference-sim/sim.js` is not involved: no ported rule, and no file under `Sim/`, `Gen/`, `Net/` or `Core/` changed.

**Summary.** The sim side is clean. The night window schedule is deterministic and co-op safe. Fog and rain write no sim state. The shader variant count is unchanged, and the WebGL items hold. There are two must-fix items, both of the same kind as round 2's: something now reaches past section 13's wording without a section 13 edit.

## Must-fix

1. **K15 is wider than section 13.** Section 13's K15 now says "every instance resolves to one of the 38 catalogue ids". The test instead accepts any piece marked `Pack` (`Tests/HardlightFoundryKitTests.cs:461`), and the plan places four ids that section 13 does not list:
   - `wall-ac` and `pipe-stack` (`KitCatalog.cs:125-126`). Section 13's Recipes paragraph names "AC units, pipe stacks" as wall clutter, and kr0 accepted the Quaternius pack for clutter. So these two need only a city-planner row each, with no new decision from kr0.
   - `canopy-post` (`KitCatalog.cs:127`; placed at `KitPlan.cs:645`). This is a 6 m D post standing on the ground. It is not wall clutter, and the mech passes through it.
   - `door-metal-side` (`KitCatalog.cs:128`; placed at `KitPlan.cs:473`). This is a door bay on the hall's second short face, which is outside the hall recipe ("1-2 `bay-loading-door` a long face, `bay-loading-door-4`").

   `drain` and `manhole` (`:129-130`) are not placed, but they sit in the catalogue and `HlMeshRefs`.

   **Do:** the city-planner adds section 13 rows for `wall-ac` and `pipe-stack`. Then either kr0 accepts `canopy-post` and `door-metal-side` (question 1), or the implementer stops placing them. Either way, `Tests:461` goes back to `i.Piece < KitCatalog.Section13` plus whatever ids get rows. Drop `drain` and `manhole` from `HlMeshRefs` until a ground rule exists. The roof deck borrows `cornice`/`parapet` as a roof surface (`KitPlan.cs:798`, should-fix 4); fold that into the same section 13 edit.

2. **Facade kind 6 puts a furnace strip on the shed and other non-hall Slate walls.** `KitFacade` (`DistrictView.Kit.cs:95-107`) sets kind 6 on the shared Slate column material of every band a hall touches. There are only 4 bands, so in practice that is most of the district. Kind 6 draws a glowing strip at y 9.4-10.8 m on every vertical Slate face in those bands, never faded (`HlFacade.hlsl:142-156`, `HlInkLit.shader:272-276`). Three faces get it that should not:
   - **The flank shed** (Slate voxels, `FoundryGen.cs` shed box). Past the kit ring (160 m desktop, 112 m web) it shows a furnace strip. Section 13 says "Flank shed ... no furnace band, so it never reads as a hall". K4 says "furnace bands ... only on halls". The plan's fun criterion is "a hall is told from a shed ... at 100 m".
   - **Hall short faces.** Section 13 puts the band "on the long faces".
   - **Other Slate in those bands** (scale house, tunnel roof, pipes, uplink tower). These get the bay lines and the dark base. The strip appears wherever a face spans 9.4-10.8 m.

   The implementer noted the shed case. No test covers it, because K4 and K13 only read kit instances.

   **Do:** gate kind 6 to hall rects and their long faces. For example, pass at most N hall rects as a global `float4` array, test `ws.xz` against it plus the face normal against the long axis, and fall back to the band's own kind outside. That is a plain array with no keyword. Add a test that the shed's rect and a hall's short face get no strip. Alternatively, kr0 accepts the leak (question 2).

## Should-fix

1. **Fog and the extract field draw in an order nobody chose.** `HlLookFogPass` and `ZoneFieldPass` both sit at `BeforeRenderingPostProcessing + 1` (`HlLookFogPass.cs:21`, `ZoneFieldPass.cs:21`). Their order is the order of the `beginCameraRendering` subscriptions, so the extract field can be fogged in one raid and not in the next (`DistrictView` re-subscribes on a rebuild). **Do:** put the field at `+ 2` (fog first, so the objective is never fogged), and add a test that pins the two events.
2. **The fog falls on actors and objectives too.** Pass 0 covers every pixel with depth, including mechs, enemy lamps, pods and markers. At 100 m it covers about 0.33 of a pixel at street level, on top of the existing linear `RenderSettings` fog (`HlRunner.cs:122`, still on at high quality). No s2b capture has an enemy in frame. **Do:** game-feel or the playtester checks enemy-lamp readability at 60-150 m at night, fog on and off. Consider skipping actor pixels: the JFA actor field is already a global while ink v2 is on. Also state in the TDD that op 2 at high quality stacks both fogs.
3. **The canopy check reads "unguarded" where section 13 says "margin".** The canopy row is "only over non-street margin cells", and the Guards say "D deeper than 0.5 m only over the 8 m margin ... (`HallMargin`)". `KitPlan.cs:626-637` and K10 (`Tests:408`) check only `!Guarded`. **Do:** check `HallMargin` membership in the plan and in K10.
4. **The roof deck reuses the cap id.** The deck is `cornice`/`parapet` laid flat with `Face Roof` (`KitPlan.cs:798`). It resolves under K15, but a cornice is "4 x 1, oversized, top band". **Do:** the city-planner gives section 13 a roof-surface line, either a `roof-deck` id or "the cap id laid flat is the Rust roof texture". Fold this into must-fix 1's edit.
5. **`look fog off` is not "op 2 as before".** `HlLookFog.cs:13-14` says `look fog off` "is the district as it was". In op 2, though, rain still falls at night unless `look rain off`. The glow mesh is also built in every district, the Undercity included (`HlWeather.cs` `BuildGlow` runs in `BuildFor` without a condition). **Do:** reword the comment and `hardlight.md` to say op 2 as before is `look fog off` plus `look rain off`. Build the glow mesh only for a Foundry raid. Add a test that, with fog off, `HlLookFog.Shown` is false and nothing is enqueued.
6. **Web cost is unmeasured.** Op 2 now rains by default at night on WebGL, and the fog pass needs the depth texture and an intermediate target. The tech-artist estimates under 0.15 ms on desktop. No frame time exists for the web build or for a wave. **Do:** the verifier measures the 30 fps web floor with fog and rain on, in a wave, before `look kit` or rain ships to itch.
7. **Memory margin.** The worst seed is 8.86 MB of 12 (seed 17), up 1.21 MB this round, and slice 3 adds landmarks. **Do:** record the margin under the plan's budget and size slice 3 against about 3 MB.
8. **Nits.**
   - The glow mesh uses `IndexFormat.UInt32` (`HlWeather.cs` `BuildGlow`) for at most 1,280 vertices. UInt16 is enough.
   - `look lineweight` is not reset by `look old` or `look new` (`LookProfile.SetAll`). Fine while it is a capture knob; reset it if it becomes a default.
   - Fog over transparent signs and rain uses the depth of the opaque surface behind them, so a far sign gets the wall's fog. This is minor.

## Checked and fine

- **K-checks against section 13's new wording.** K4: the band is at `b.Base` and pinned to 8. Hall middles allow only blank, plated, window (`VWindow`/`VDeep`) and pair. Neighbours differ, with the band excepted. Every wall clutter piece has a kit wall piece behind every metre of it. K12: decks are flat, at most 5 % of a roof cell is bare, the shed has Rust and a walk ring, and the roof strip U runs along the roof. K13: glow only on bands, windows and north lights. K15: 38 ids, in section 13's order. Apart from the pack allowance (must-fix 1), none is weaker than the text. The "pending kr0" marks are gone from `KitCatalog`.
- **Night window schedule.**
  - `KitPlan.LitRoll` is a pure integer hash of seed, building, face, bay and floor. It has no `Random`, no clock, and no draw from the building's stream.
  - `Roll` is in the plan hash. The shader block reads only vertex alpha and `_HlNeon.x`, which comes from `Raid.NightBlend`, a function of the Tick. A test asserts there is no `_Time`.
  - The C# twin matches the shader. `KitRollAlpha` rounds `r x 2.54`, and the shader reads `a x 255/254`. Roll 15 is lit by day and roll 16 is not, so `Lit` agrees. North rolls 17-43 are dark at 0.16 and lit at 0.45. Both machines light the same panes.
- **No sim state.**
  - No `Sim/`, `Gen/`, `Net/` or `Core/` file changed, and the goldens are 4/4.
  - `HlLook.ApplyLights` only reads `runner.Raid.Spec.Profile`. `HlLookFog` and `HlWeather` write materials and meshes only. The rain flecks' `_Time` is cosmetic, as the rain particles already are.
- **Ordering of the ink and fog passes.** The ink pass is at `BeforeRenderingPostProcessing` and the fog at `+ 1`, so the fog comes after the ink's sky fill and before bloom. The sky (no depth) is left alone.
- **Shaders.**
  - `HlInkLit` adds one `UnityPerMaterial` float, and `HlInkOutline` adds one global float. Neither adds a keyword or a variant (tests assert both).
  - With `lineweight 0` the outline equals the old code: `silPx = silPx0`, `thrOut = thr`, and both lerps are identities. Moving the actor block earlier changes no value.
  - `HlFacade`: `o.tint *=` and `winGlow +=` are identities for kinds 0-5.
  - `Hardlight/StreetFog` has 2 passes and no keyword. It compiles for GLES3 and Vulkan in a test, and it is listed in `HlShaderRefs.Required` and the asset.
- **WebGL.**
  - The `foundry-kit-f-trim.jpg.meta` WebGL override is still 1024.
  - The glow cap is 64 on the web (`MaxHalosWeb`), evenly strided, with shorter ranges.
  - No new `Resources.Load`.

## Fun and scope

- **Section 13 conflicts in the tech-artist's ranked changes.** Change 2 (warm walls, slate roofs) reverses kr0's accepted "Rust roofs" and section 13's "Slate mass" hall palette. Change 4 ("keep the lamp glow on when `look fog off`") breaks fog off as the old district. Neither is the implementer's call. Both need a section 13 edit and kr0 (question 3).
- **Plated bays and scattered windows read as random** (mid captures). kr0's first ask was "so the buildings don't look random". The tech-artist's change 6 covers this; game-feel should grade it.
- **The fog barely shows.** `night-street-fog-off` and `kit-on-street-night` differ mainly in the halos, and kr0 asked that the fog "must look really nice". Tuning is the tech-artist's (change 3).
- **No north light shows in `kit-on-high-night`** (tech-artist). The tests say the north lights draw on the glow material with rolls 17-43, so this looks like geometry or facing, not the schedule. It needs an Editor look.

## Open questions for kr0

1. Should `canopy-post` (a thin 6 m post on the ground; the mech walks through it) and `door-metal-side` (a side door on the hall's second short face) become section 13 ids? Or does the kit place neither?
2. Facade kind 6 past the kit ring: is a furnace strip on the shed's far face and on hall short faces acceptable, or must it be halls' long faces only (must-fix 2)?
3. The tech-artist proposes warm hall walls with slate roofs, which reverses your "Rust roofs" answer of today. Keep Rust roofs, or reopen the hall palette?
4. Should the lamp halos and cones stay tied to `look fog`, or show whenever the quality is high?

## Round 2

2026-11-20, reviewer (synthetic). Diff `5113b111..bfbd0c36` without `art/hardlight/playtest` (6af1ff71, 7a1e8dcd section 13; 873b9661 art r4; cfe28e47 tech-artist; fc08c6af implementer; f2e93a53, 8e2690d9 landmarks; f2044750 test fix), read against section 13 as 6af1ff71 and 7a1e8dcd left it, the tech-artist and implementer notes on `BOARD.md`, and the tech-artist's s2c verdict (bfbd0c36). `tests/reference-sim/sim.js` is still not involved: no file under `Sim/`, `Gen/`, `Net/` or `Core/` changed, so no ported rule and no golden can move.

**Summary.** Both round 1 must-fixes are resolved, and no K-check or hash test got weaker. K15 is now tighter than before. **No must-fix this round.** What is left is should-fix work and three questions for kr0.

### Must-fix

None.

### Round 1 must-fixes: resolved

1. **K15 (resolved, stricter than before).**
   - Section 13 now has rows for `wall-ac` and `pipe-stack` (6af1ff71) and says "40 pieces". `KitCatalog.Section13` is 40, and those two ids sit in table order.
   - `canopy-post` and `door-metal-side` are no longer placed. The canopy is cantilevered, and the second short face has no side door (`KitPlan.cs:461-466`, `:676`).
   - The test now asserts `KitCatalog.InSection13(i.Piece)` for every instance. It also names the post and the side door, and pins the roof deck to its cap id (`cornice` on halls, `parapet` on the shed). Only the two clutter rows may be `Pack`.
   - The roof deck line folds round 1 should-fix 4 into section 13.
2. **Far strip (resolved).**
   - `HlHallFace` (`HlFacade.hlsl:27-44`) gates kind 6 to the hall rects. A long face gets the strip. A short face gets kind 6 with `fo.glow *= 0`. Any other Slate face falls back to `_FacadeParams.w`, the band's own kind (`HlInkLit.shader:265-272`).
   - The feed is a plain global `float4[16]`. There is no keyword or variant, and the loop runs only on kind 6 pixels.
   - `Recolour` writes `w = 0` through `Facade()`, then calls `KitFacade()`, which writes it back (`DistrictView.cs:103-105`), so a `look facadefade` change cannot leave the shed on kind 0.
   - The test pins the shader text against the C# twin. On seed 4242 it feeds every hall and checks that no shed face is a hall, that the fallback is the band's kind, and that unmount clears the feed.

### Checked as asked

- **f2044750, the pieces.json reader: sound, and it does not weaken the wall-piece check.** I re-ran the regex and block split in Python against the committed `pieces.json`. Every wall row reads the same tri0, tri1, relief and bounds0 as before, because those keys still come first in each row. Landmark rows have no `relief`, so the old code gave `-row[2] = +1` and required low x of 0.98 or more, which a footprint pivot at 0 can never meet. The new rule for `"kind": "landmark"` is low x of -0.02 or more, which is tighter than any wall piece gets. Wall pieces keep `-relief`. The low-z check is unchanged for both. `"landmark"` appears only in the six landmark rows. LOD2 reads `tri2`, which only landmarks have.
- **Warm walls: sound as an interim A/B switch.**
  - Slate is the default. `KitWarm = false` is the stored value, and `look old` and `look new` both reset it (`LookProfile.cs:157-163`).
  - `#94775f` sits about 34 degrees of hue from GovRed `#e0283c`, and `#5e4536` about 29 degrees. Both have saturation under 0.4. A test holds 25 degrees, saturation 0.55 or less, and 0.25 or more darker.
  - It applies to halls only. The shed, smelter, scale house and spire keep their palette, and roofs stay Rust.
  - A flip re-merges the kit (`OnKitLook` compares `fkWarm`), and the test checks for new meshes.
  - This is a view setting, never hashed, so it is co-op safe: two machines with different settings only see different colours.
- **`look kit` is still off by default.** `LookProfile.Kit = false`, `SetAll` clears it, and the hardlight.md row says "off by default and left off by `look old` and `look new`".
- **K4 against plated courses alternating two sheet variants: acceptable.**
  - The K4 test has compared piece and variant since round 1 (`Tests:291`). That is the reading I accepted for `bay-blank` plain and pilastered, so `VSheetA`/`VSheetB` is not a new loosening.
  - The two variants do draw differently. The GLB path shifts the atlas U by `(Variant + Tone) % 4 x 0.25` (`KitMeshes.cs:258`), which gives a different seam and streak set.
  - Courses of 3 or more are what tech-artist change 6 and kr0's "don't look random" ask for.
  - It still leaves the meaning of "alike" in the test, not the text (should-fix 3).
- **WebGL, goldens, co-op.**
  - `MidRuns` and `MidPick` are pure integer hashes of seed, building, face, run and floor. They draw on four floor offsets (60 to 63) that never collide with the window roll's floors.
  - `HlFacadeHalls` reads plan rects and nothing from the clock. The glow mesh now uses UInt16 indices and is built for op 2 only.
  - The fog sits at `+1` and the field at `+2`, so the order is pinned (round 1 should-fix 1 done).
  - The global array always sets its full 16 entries. That is GLES3-safe: a dynamic loop bound, no keyword.
  - Goldens cannot move, since no Sim, Gen, Net or Core file changed.

### Should-fix

1. **The kit glow left the WinWarm role for a hex near Sodium.**
   - `DistrictView.Kit.cs:46,201` sets the band, window and north-light glow to `#ffa940` (hue about 34 degrees). Sodium `#ff9a2e` is about 31 degrees, and rule 5 keeps Sodium for lamps only.
   - Section 13 rule 5 and K13 still say "WinWarm", and ASSET-081 calls the amber "proposed, waits on kr0". No test holds it apart from Sodium.
   - It is harmless while `look kit` is off, and the s2c captures read peach anyway (tech-artist verdict).
   - **Do:** before `look kit` turns on, the city-planner writes the kit amber into rule 5 as the kit's WinWarm, or the glow goes back to WinWarm. Add a test that the glow and Sodium differ by more than a set hue or value step, so the band never reads as a lamp.
2. **Warm walls pop at the kit ring.** Under `look kitwalls warm`, the kit is brown out to 160 m (112 m on the web). Past that, the voxel hall face (kind 6) is still the Slate material, blue. The implementer flags this on `BOARD.md`. Mid and high captures with far halls show it, and kr0 is picking the hall palette from those captures. **Do:** tell kr0 when the question goes out. If warm wins, the tech-artist tints kind 6 inside `HlHallFace` rects. That needs no new material, since the rects are already a global.
3. **K4's "alike" lives only in the test.** **Do:** the city-planner adds a few words to K4: "alike: the same id and variant; a plated course alternates its two sheet variants". The text and the test then say the same thing.
4. **Carried from round 1: the canopy is checked as unguarded, not as margin** (`KitPlan.cs:660-669`, K10). The implementer left it untouched. With the posts gone, the canopy is purely overhead at y 6-8 and 2 m out, but K10's text is still "D deeper than 0.5 m only over margin cells". **Do:** check `HallMargin` membership in `Canopy` and in K10. This is the last K-check that is still weaker than section 13.
5. **Pieces that are never placed still ship in `HlMeshRefs`.**
   - `drain` and `manhole` (`HlMeshRefs.asset:232,244`) and the post and side door are still referenced. So are the six ASSET-085 landmark meshes, which are still under review and not wired until slice 3.
   - `HlMeshRefs` is a Resources asset and the meshes are readable, so all of them load in every build and every district, kit on or off. The landmarks are about 0.9 MB of GLB.
   - The worst seed is now 9.27 MB of 12, and that count includes these sources (`GlbSourceBytes` sums every `kit-f-` entry), so the margin is 2.7 MB before slice 3 places a single landmark.
   - **Do:** either drop the pieces that are never placed from the refs until a rule places them, or record on the plan that they are paid for now. Size slice 3 against the 2.7 MB that is left.
6. **Hall count against the shader's 16.** Only seed 4242 asserts that the hall count is 16 or less (`HardlightKitLookTests.cs:177`). More halls would log a warning and fall back safely, so the shed can never get a strip. Still, a far hall would lose its band. **Do:** add the count to the seeds 1 to 60 sweep in `HardlightFoundryKitTests` (cheap, plan only).
7. **The TDD row reads stale before its fix-round clause.** `hardlight-tdd.md:280` still starts with "38 section 13 ids", "`door-metal-side` the hall's other short face" and "a canopy ... with two posts". The "Fix round" sentence later corrects all three. **Do:** fold the fix round into the row so the TDD makes no false claim.
8. **Still unmeasured: the web frame time with fog, rain, pools and kind 6 hall tests** (round 1 should-fix 6). No change here. The verifier owes it before `look kit` or rain ships to itch.

### Fun and scope

- **The lamp glow no longer follows `look fog`** (cfe28e47). Only quality low or another district drops it now. That is the tech-artist's answer to round 1 question 4. It is view-only, and the spec and TDD both say so, but it is kr0's call (question 3 below). I do not count it as scope creep, because the spec was updated in the same commit.
- **The north-light glazed head** (1.4 m on every tooth top) fixed "no north light from above". The s2c high-night amber share went from 0.01 % to 1.18 %. Seen from above, a hall roof is now Rust with amber strips, still "the Rust roof texture" with no flat fill. game-feel should confirm the roof still reads as walkable.
- **Landmark GLBs (f2e93a53, 8e2690d9)** are slice 3 work that arrived early. They are not placed and change no rule, so the only cost is should-fix 5.

### Open questions for kr0

1. The kit glow amber `#ffa940`: keep it as the kit's warm light (close to the lamps' Sodium), or return to WinWarm cream?
2. The hall walls, slate or warm: if warm, should the far voxel halls follow, so nothing pops at the 160 m ring?
3. The lamp halos, cones and ground pools now stay on with `look fog off`. Accept this, or tie them back to the fog?
