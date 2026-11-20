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
