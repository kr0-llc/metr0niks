# Reviewer: District ambience and State skins (round 1)

Diff `origin/main...ambience` minus playtest captures; commits 0a378482 787f7b4d 1fbeaada 412906b3 ac688826 e819a22c. `npm test` passes. Sim/Core diff is empty (no Sim leak). Placement is hash-seeded (`Hash(x,y,z,dir,seed)`), no clock or unseeded Random in dressing, lamps, roofs or decals; lists are built by fixed loops, no hash-set iteration order reaches output. Co-op: dressing and look are the same on two machines from one seed; the only local divergence is a dev `look` flip (view only).

**Verdict: pass with fixes.**

## Must-fix
1. **Branch carries an unrelated, failing slice.** The diff includes the Ubuntu playtest scripts (`tools/playtest/*.sh`, `AudioGate.Automated`, `HardlightBuild.Linux`, `feedback/.../ubuntu-playtest-scripts-review.md`), whose own review (6e5355ff) is FAIL ("build.sh gutted"). Do not push these with the ambience slice: rebase them out or land them separately after their fixes.
2. **The root-cause fix is untested.** The "pale sheets" were a colour-space bug (vertex colours raw, `_BaseColor` linear). `HardlightDressingRuleTests` assert `dc.Colour` in sRGB (rule: 6 value steps) but nothing asserts the emitted mesh colour (`MeshB.Linear`, `b.Flat(..., .linear)` at Ground.cs:156, trim `.linear` at HlDressing.cs:565). Add one test: build a `MeshB{Linear=true}` and check `C[0] == src.linear`; and one that a decal on the road reads within 6 steps *after* conversion. Today a revert of the fix keeps the suite green.
3. **`.linear` handling is inconsistent across four switches.** Decals convert under `Decals`; lit, shutter, roof meshes under `Kinds`; State trim only when `!lit.Linear`; `HlWeather.Mini` always; neon/halo/crates/graffiti/cables never. So `look kinds off` also changes AC units and pipes from the old look, and `look decals off` alone leaves sign backs raw. Pick one owner (a `LookProfile.LinearVertex` derived from `Kinds`, or a constant) and list in the TDD which meshes are linear. The TDD line "`MeshB.Linear` ... under `Kinds`" is incomplete (decals are under `Decals`).
4. **Static state leaks.** `TripoKit.govMats` (List, `Contains` is O(n)) gets one entry per enemy spawn (`EnemyView.Tripo.cs:40,58` make a material per view) and is pruned only on a `look` flip; `eliteMats` (HashSet) is never pruned; neither is cleared between raids or tests. Use a `ConditionalWeakTable`/prune in `GradeGov` when `Count` passes a bound, and clear both on raid start. Same for `HlWeather.Build`: `Destroy(root)` leaves its two `Mesh` objects (and `OnDestroy` leaves them): destroy `MeshFilter.sharedMesh` on rebuild and destroy.
5. **A false spec claim.** `hardlight.md` District look says every issued body "(walker, Bulwark, boss body, drone)" wears State red. `BossView.cs:102` has "no GradeGov" and `TickView` likewise, so the boss is untouched; the Bulwark waits on CR-2. Correct the sentence to walker and drone, with Bulwark pending CR-2.
6. **`look` rebuild resurrects fallen dressing.** `Rebuild()` clears `gone`, so signs on already-fallen chunks reappear on a mid-raid flip (the console text admits it). Not a Sim risk, but a co-op player who flips `look` sees different geometry from the room. Rebuild only for `decals`, `signrule`, `kinds` (not `night`, `stateskin`), and keep `gone`.

## Should-fix
- `LookProfile.Changed` makes `HlLook.OnLookChanged` call `runner.InkGrade()` then `ApplyProfile()`; `ApplyProfile` writes `vol.sharedProfile` saturation, which in the Editor dirties the shared Volume asset. Write to a runtime copy or restore on exit.
- `Place_IsDeterministicSameSeedSameList` runs twice on one machine. Add a pinned count and a sum over `Pos` for seeds 1 and 4 (like `RaidGenTests.MatchesTheRecordedHash`), so a platform float drift in `Shift`/HSV shows up. The plan's "three value peaks" check has no test or script; the 1 ms GPU budget is unmeasured (acceptable only if the verifier owns it).
- `LookProfile.Set` raises `Changed` even when the value did not change; `look` with a repeated value rebuilds everything.
- `ApplyProfile` test does not cover "re-applied after `InkGrade`" (plan test list); it checks only the event. Note it as a gap until CR-1.
- `IsLegMaterial` matches the material name suffix `walker-leg`; a rename silently turns the legs red-hulled. Test it against the real `EnemyView.Tripo` name constant.
- Sign tests prove a 3 m separation as "no stacking"; a fascia is 7 to 10 m wide and `Fascias` allows 4 m, so a blade can overlap it in plan. Assert on width, or widen to half-width sums.

## Nits
- `PlaceRoofs`: `h >> (t * 3 + 11)` shifts 38 at t=9 (masked to 6 in C#); deterministic but unintended.
- Rain `ParticleSystem` uses an auto random seed: set `useAutoRandomSeed = false` so captures repeat.
- HlWeather Time use (`unscaledTime`) is view-only and fine, but light picks differ per camera by design; say so in the TDD.
- Long one-line TDD paragraph (Look profile) is hard to review; split into bullets. GDD is untouched (GDD-D82 ok).

## Plan Fun criteria against captures 01 to 05
- **Name 3 building kinds in 07 and exactly one red building: partial.** 01-new shows brick-red, cream and blue blocks with an AC bank and a tank, but the old 01 already had those three colours; the block change is subtle and the roof props are plain boxes. 05-new shows the annex stripe and a State banner; the red is a banner on a blue wall, not a recognisable annex.
- **Zero pale rectangles on the open lane in 07 and 11: pass.** The lane in 01-new is dark with cracks and a few dark shadow quads.
- **Every lit sign has a door, corner or pillar under it, no stacked sizes: pass as built, fun risk.** 01-new shows 2 signs where 01-old shows about 10; 05-new almost none. The cut (600 to about 40) matches the plan but the undercity now reads quiet against the neon pillar of the bible; kr0 to confirm.
- **Sky, fog, facade as three values: partial.** 03-new has a navy sky, hazed lilac skyline, light facades (three bands, not measured). But the near facades stay as bright as day, so "night" is a dark sky over a daylit street; rain reads as black hairlines, heavier than "ink strokes" in 03 and 05.
- **Walker, drone, Bulwark, boss red-dominant, rubble grey: partial.** 04-new: walker red (salmon highlights, tech-artist finding 1), Bulwark shield red, drone small; boss not captured and not graded (item 5). No Elite is in frame, so the Elite-vs-walker criterion is unverified by capture.
- **Under 1 ms: unmeasured** (draw calls +9, triangles +1.3% only).
- **Outline and HUD legible on dark sky: pass** (04 and 05: gold triangles, pink distance).
- Missing: the plan asked for 07, 11 and 20 cameras at seeds 4 and 42; captures are one seed, three spots.

## Rules (no port from `tests/reference-sim`)
No rule or number is ported; no Sim, Gen, ProjectSettings or hash pin changed. Tests assert rules (one rule per test) rather than echo code, apart from items 2 and the 3 m proxy above.

# Round 2

Read `git diff 99e4e32e..ambience` (slice files only; the rest is main), the implementer and tech-artist round 2 notes, and the r2-* captures (s4 and s42 at 07, 11, 20, civic). `npm test` passes. Unity tests not run by me (notes claim EditMode 1570 / 1555 passed, 0 failed). Sim/Core diff still empty; placement still hash-seeded, no clock or unseeded Random; rain seed now fixed.

**Verdict: pass with fixes** (no must-fix left; two should-fix, one of them a spec-claim wording, one a rain value).

## Round 1 must-fix, rechecked
1. Unrelated playtest slice: gone (rebased on main; none of `tools/playtest` or `AudioGate` in `origin/main...ambience`). Closed.
2. Colour-space fix untested: closed. `Colours_EveryDressingMeshIsEmittedLinearWhateverTheSwitchesAre` and `Colours_ADecalOnTheRoadReadsWithinSixValueStepsAfterTheConversion` assert on the emitted mesh, so a revert fails them.
3. Inconsistent `.linear`: closed. `MeshB.Lin` converts rgb on every box, quad and glow (alpha kept as the hum phase), cables convert `LineRenderer` colours, no switch picks the colour space. Check in 06-linear-new: neon still reads.
4. Static leaks: closed. `govMats/eliteMats/legMats` are sets, pruned at 128, emptied by `TripoKit.ResetGrade()` from `HlFeel` on a raid change; `HlWeather` frees its meshes on rebuild and destroy, with tests. One note: `ResetGrade` must run before the new raid's first enemy view grades a material, else a leg flag is lost; the HlFeel hook is on raid change, which precedes spawns, fine.
5. Spec claims the boss and Bulwark wear State red: **not fixed**, left "as the target" by the implementer. `BossView` still skips `GradeGov`. The 11 captures show a red boss, but that is its baked ink, not the grade. Downgraded to should-fix below.
6. `Rebuild` resurrects fallen dressing: closed. It keeps `gone` and re-hides those chunks (test `Rebuild_KeepsFallenChunksBare`); `look night` and `look stateskin` no longer rebuild.

## Round 1 should-fix, rechecked
Closed: Volume saturation restored on destroy; `Place` pinned for seeds 4 and 42 (count plus position and colour sum, tolerance 0.5); `Changed` only on a change; leg flag instead of a name suffix; width-aware sign spacing (`Spaced(..., half, gap)` with half-width sums, test asserts the sum); `ApplyProfile` after `InkGrade` proven through `InkGradeHook`; roof shift masked. Nit: the pin sum tolerance 0.5 on a float sum is loose enough to hide a one-sign shift at small scale; fine for count.

## New findings
- **Should-fix: rain value.** r2-s42-07-new and r2-s4-20-new show the pale rain as chunky white bars up to about 4% of the frame height, many crossing the mech and the HUD arrows, opaque and hard-edged. It reads as paper strips, not hairline ink, and covers the walkers in 20. Cut width or length near the lens (`maxParticleSize`), or fade by distance; 500 strokes is also a lot for the 07 frame. kr0 to look; this is a view-only dial.
- **Should-fix: spec claim.** `hardlight.md` District look still names boss body (and Bulwark body) as State red. Reword to walker, drone and the Elite now; boss and Bulwark "when the Juggernaut slice and CR-2 land". A spec that says the build does something it does not is the review's standing rule.
- Nit: day-block writes (shadow tint, paper tint, `_HlGrade` gain, key x0.55) are now night-only inside `HlLook`; the tech-artist did not add a test that `look night off` restores them. Add one assertion on the InkLook shadow tint after a night-off flip.
- Nit: the 07, 11 and 20 cameras are defined in the note, not in `art/hardlight/playtest/2026-11-08/`; keep that definition in the playtester script so the next pass uses the same frames.

## Fun criteria, re-graded on r2 captures
- **Name 3 building kinds in 07, exactly one red building: pass (20 and civic), weak (07).** r2-s4-20 shows terracotta noodle row, teal-slate transit block on the right, cream clinic left, plus the State banner; civic shows the annex wall as dark grey-violet with a red banner and stripe. The two avenue-deck 07 frames show mostly one blue wall; the kinds are named in 20 and civic, not in 07 (it is a deck view). Roof props are still plain boxes. Red: annex stripe, banner and a red lane strip on the left wall in 07: still one red building, but the strip in 07 (red band on the blue wall) is a State plate on a non-annex wall; check it is the civic band.
- **No pale rectangles on the open lane in 07 and 11: pass.** Lane and deck show dark grime quads only, no pale sheets, at both seeds.
- **Every lit sign has a door, corner or pillar; no stacked sizes: pass.** s4-20 shows fascia over shutter and a blade at a corner; none stacked. Fun risk from round 1 stands: the avenue and civic frames show almost no neon (07 has one small teal sign), so the "neon city" identity is carried by the sky lobes and a few undercity signs. Not a defect against the plan; kr0 to confirm on the next play.
- **Three readable values (sky, fog, facade): pass.** The note measures sky 13, facades 42 to 61, skyline 91 to 125 (every old frame 1 to 9 apart). The captures agree: navy sky, lilac skyline, blue facades a clear step apart. Region medians are the right test (k-means is not); the histogram check is closed by that measure, not by a script, so a future look change can regress it unnoticed: put `values.py` under `tests/tools` or keep it with the captures.
- **Walker, drone, Bulwark, boss red-dominant, rubble grey: pass for walker, Elite, drone, Bulwark shield; boss unverified as graded.** r2-s4-20: walkers and the Elite read deep State red on slate legs, no salmon; r2-s4-11: the boss is red (baked). Rubble not in frame, covered by test.
- **Frame cost under 1 ms: still unmeasured** (draw calls +9, triangles +1.3% from round 1). Verifier owns it; the 4 point lights go first if over.
- **Outline and HUD legible on the dark sky: pass,** with the rain exception above where bars cross arrows and the "POD" HUD.
- **Captures at 07, 11, 20, seeds 4 and 42, old and new: delivered.**

Open for kr0 (not blockers): rain weight, how much neon the street should carry now that lit signs are about 40 a map, and whether the red band on the 07 wall is intended.
