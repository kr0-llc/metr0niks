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
