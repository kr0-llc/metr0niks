# Review: slice K, State skins (branch skins, 276c8bc0 15e21843 e52dfb44 on b839fe46)

Read cold, no Unity run. Checked: diff, plan item 9 + tech-artist notes, art/bible.md State palette, tdd.md Testing, captures. Sim untouched (no `Sim/` change, no sim reads); views only, co-op safe. Docs (hardlight.md, hardlight-tdd.md, BOARD) updated; GDD untouched, good.

## Must-fix
1. None blocking. Rule/determinism: no mismatches (view-only slice, no ported rules).

## Should-fix
1. `EnemyView.Lens.cs` `frontCache` key is `(a.Name, u, v)` and omits `yaw` (FrontOf takes yaw). Two callers with the same asset and a different yaw get the first caller's anchor. Today walker and drone use different assets so it is latent. Add yaw to the key.
2. Same cache and `a.Mesh.vertices` (a full array copy) run in view Build. Cached per mesh, so fine for allocation, but `Mesh.vertices` needs a readable mesh; add `Assume`/guard so a non-readable import falls back to `o.max.z` instead of throwing.
3. `TripoKit.GradeGov(m, role)` overwrites `roleOf[m]` while `Register` only sets it if absent. A Generic `GradeGov(m)` (showroom) on a material the pool also registered silently flips the role to Walker colours. Make both first-wins, or have Generic not overwrite.
4. `ResetGrade()` clears `tickMats` and `roleOf`. Safe today because ActorViews.Init calls ResetShared right after, but any pooled tick view that survives a reset stops regrading on `look statefleet`. Add a test: prewarmed pooled tick, ResetGrade without ResetShared is not a supported path (document), or re-register on Take.
5. Tick has the amber lamp but is not `LensBlockKind`: it never turns red on its Tell/Charge. Walker, drone, Bulwark do. Either intended (say so in the spec) or the tick loses the one tell the lens gives. Fun/readability risk for a fast unit.
6. `StatePalette.LensIsRed` is "everything except Hunt/Recover/Block". EState has no other values today, but the next appended state turns the lens red by default. Invert to an explicit red list, or add a test enumerating `Enum.GetValues(typeof(EState))`.
7. Flaky `DevConsoleTests.Look_NeonFlipsAloneAndSaysSo` (Dev/Tests/DevConsoleTests.cs:364): it asserts Night/Decals/Kinds are true on entry, so any earlier test that leaves look state non-default fails it. Recommend: add `[SetUp] LookProfile.SetAll(true);` (and the same in TearDown) to that fixture. Note `SetAll(true)` now also forces `StateFleet = 2`; that is what the new tests rely on, consistent.
8. Tests set `LookProfile.StateFleet = 1` directly (HardlightAmbienceLookTests lines 42 and 88, MobPerf 509/521/531) bypassing `Changed`. The two AmbienceLook tests have `finally` blocks that I could not see restore the fleet; confirm they call `SetAll(true)` (which resets to 2) or leak fleet 1 to later tests. Prefer `SetStateFleet(1)`.

## Shader / material checks (answers)
- Variants: no new keyword or multi_compile; `_GradeTrimAt.z` is a uniform branch. Variant count unchanged.
- SRP batcher: four new vectors appended in the one `UnityPerMaterial` CBUFFER, all declared in Properties (`_GradeTrimAt`, `_GradeHazDark/Light`, `_GradeBone`). Layout is consistent between Properties and CBUFFER. If boards adds `_BaseGlow`, merge as an append in both places; check there is no duplicate.
- Look slice lines (neon, window): untouched in the diff. The lit floor `max(c, litCol*0.5*famMetal)` runs after hatch and before additional lights; `famMetal` is 0 unless `_GradeSplitAt.w > 0.5` and `z > 0.5`, which only `SetFamily` writes (EliteSkin, crew palettes, fleets 0 and 1 write w=0). So the floor applies only to graded State units at fleet 2. Elite: ApplyGrade resets SplitAt to (…,0,0), so family block and floor are off for Elites (correct, they stay one block), but `_SkinLight` amber stays on them; fine.
- Per-role `_GradeSplitAt`: each view makes its own graded material; canon pooled materials are keyed by part name (walker-body, walker-leg, police-walker, riot-drone), so one role's threshold does not leak into another. Only risk is item 3 above.
- Fleet 0/1 exactness: `SetGovRamp` calls `ClearFamily` and restores the legacy keep (0.08/0.05/0.22); tests cover it (`FleetZeroAndOneGiveTheirOldResults`, `FlippingBackFromTheFamilyRestoresTheOldMaterialExactly`). Tick bakes straight below 2.

## Lens
- Plate built once per view (Box), swapped via `sharedMaterial` between two colour-cached materials; shows only at fleet 2; writes only on state change (test asserts zero block writes and under 2 KB allocation over 50 frames). Good. Gorilla/boss do not call `BuildLensBall`, unaffected. Both `Lit` materials are cached by colour, so no per-view material leak.
- Hues: amber and red bases are tuned against bloom (documented). Cannot verify 34-35 and 352-353 without Unity; the capture `lens-front-tell-night.png` shows the red lens plate as State red, not pink. Make sure a test pins the base+emission hue range (not hazard yellow 40-45, not crew pink 315-350); `NoStateColourIsCrewPinkOrCyan` covers palette colours, not the bloomed lens.

## Captures (art/hardlight/playtest/2026-11-16-state-skins/)
- Fleet 2 reads as red hull over gunmetal with hazard rotors on drones and an amber lens; clearly less mono than before. At night (fleet2-40m-B-night) the walker's legs and lower body sink to near black despite the floor, and the far walker is mostly a flat red box; gunmetal is the weak colour at night. Worth a second look from game-feel, not a blocker.
- Crew mech's pink and cyan stay distinct from State red and amber; tells (diamond, triangle markers) stay red and readable.

## Nits
- Several `///` comments in StatePalette are stacked and contradict each other (LensGlow docs describe three constants under one summary). Tidy.
- `GradeGov` single-arg overload keeps `Generic` role, fine; note role in the doc comment.
- Default `StateFleet = 2` changes the shipped look; the spec says so, but kr0 has not accepted it as a decision row (no GDD change, view only, so acceptable).

## Merge notes
- boards: conflicts expected in HlInkLit CBUFFER/Properties (append `_BaseGlow` after `_GradeBone`) and Runtime/Dressing (`LookProfile`: new StateFleet block). gorilla: does not touch TripoKit, no conflict.

## Verdict
Approve with should-fix items 1, 5, 6, 7 done before merge; 2-4 and 8 can follow. Round 1 of 3. I could not run `npm test` or Unity tests (read-only review).
