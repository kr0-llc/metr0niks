# Foundry kit slice 1: reviewer report (round 1)

Reviewer, 2026-11-20. Diff `f03f52c9..HEAD` on `claude/project-thread-udktbq` (commits `dbd585a8`, `e5ce9ac4`). Read cold against the BOARD plan and build note, `design/plans/2026-11-20-foundry-city-kit.md` sections 1, 2 and the slice 1 row, `design/city-planning.md` sections 12 and 13 (K1, K3, K4, K10, K15), TDD-D52, `hardlight-tdd.md` section 9 and the `metr0niks-unity` skill.

**Nothing was compiled or run** (no Unity in the cloud). Every finding is from reading. `npm test` passes on the branch (layering: Sim and Gen clean).

**Verdict: changes requested.** Two must-fix items, both small. No compile error found. No Sim, Gen or Core file is touched, no golden moves, and nothing in the kit writes a voxel, a collider or a hash input.

Paths below are under `unity/Assets/Hardlight/` unless they start elsewhere.

## Must-fix

1. **Skin colours skip the colour-space rule, so a skin will not match the voxel face behind it.** `Runtime/DistrictView.Kit.cs:161-170` (`KitColour`) writes `BoardPalette.District(...)` straight into a `Color32` vertex colour. `hardlight-tdd.md` section 9 ("One colour-space rule") and `Runtime/Dressing/HlDressing.cs:864-868` say vertex colours reach `HlInkLit` raw while `_BaseColor` is converted, so every dressing mesh converts with `.linear` on the way in. The columns use `_BaseColor` (`Runtime/DistrictView.cs:66`), the kit uses vertex colour with `_BaseColor` white, so Slate and Rust skins will draw visibly lighter than the wall, and the swap at the LOD1 ring (the voxel face as impostor) will pop. The build note's claim "a skin matches the voxel face behind it" is false as built. Do: convert rgb to linear in `KitColour` (apply the tone step after or before, but say which), and add a test in the style of `HardlightDressingRuleTests` that walks a merged kit mesh and compares a mass vertex colour with the linear value of the column material's colour.

2. **Kit meshes, materials and the atlas are never released when the view is destroyed.** `Runtime/DistrictView.Field.cs:68-74` holds the class's only `OnDestroy` and frees the field material and dome only. `UnmountFoundryKit` (`DistrictView.Kit.cs:74-79`) is reached only from `MountFoundryKit`. Destroying the view destroys the kit GameObjects but leaves every merged `Mesh` (LOD1 for all chunks, LOD0 in the ring; the plan budgets up to 12 MB), `fkMats` (2 materials) and `fkAtlas`. Each of the 7 view tests leaks a full set too. The columns have the same old leak, but the kit's memory row is one of the things this slice exists to hold. Do: call `UnmountFoundryKit()` from `OnDestroy` and destroy `fkMats`, `fkAtlas` there (one added line in `Field.cs`, or move the kit's part to a method the `OnDestroy` calls; claim the file on BOARD).

## Notes (no block; each says who acts)

3. **Damage cracks disappear under a skin.** `Runtime/DistrictView.cs:240-247`: a crack is a 0.1 m cube centred 0.02 m off the chunk's box, so it reaches 0.07 m. A bevelled bay sits at 0.12 to 0.5 m (`Dressing/Kit/KitCatalog.cs:62-73`), so with the kit on a hall wall inside the LOD0 ring shows no cracks before it falls. That removes a damage tell (plan fun criterion "cover that looks solid is solid"). Fine while the switch is off by default; it must be solved before slice 2 turns the kit on. Implementer or tech-artist: lift cracks by the owning piece's relief, or drop a damaged chunk's skins to flat.

4. **No test proves triangle winding, and the build note lists winding as unseen.** `Tests/HardlightFoundryKitTests.cs:304-330` checks the stored normal only, and the stored normal comes from the same cross product as the flip (`Dressing/Kit/KitMeshes.cs:190-199`), so the test cannot fail on a back-facing quad. By reading, winding is right: the four face frames in `KitPlan.cs:65` are all proper rotations and `Cross(b - a, d - a)` along the hint gives Unity's clockwise front face. Implementer: add one assert per triangle, `Dot(Cross(v1 - v0, v2 - v0), N) > 0`, in that test.

5. **The live switch path is untested.** `OnKitLook` (`DistrictView.Kit.cs:64-72`) mounts, unmounts and re-merges on a `look kinds` flip, but `OnEnable` does not run on an EditMode `AddComponent`, and every view test sets `LookProfile.Kit` before `Init`. `LookKit_IsASwitch...` (`Tests/HardlightFoundryKitTests.cs:394`) proves the profile only. Verifier: cover `look kit on`, `off`, and `look kinds off` in a PlayMode or play pass. Small related fault: the glow material's `_BaseColor` (`:153-155`) is read once and not refreshed on a kinds flip.

6. **The hologram probe is fragile.** `ColumnsSwapped` (`DistrictView.Kit.cs:226-231`) reads one column's first material. (a) The kit hides one frame after Netsight opens (the swap happens outside `DistrictView.Update`), so opaque skins can flash over the hologram. (b) If the probe column is remeshed while the map is open, `Remesh` puts street materials back before `ColumnSwap.Sync` runs in `LateUpdate`, so the kit shows for a frame. Implementer: let `NetsightView` tell the view (a `SetKitHidden(bool)` next to `swap.Begin` and `End`) instead of probing. No test covers the `ColumnSwap` path; only `Override` is tested (test line 506).

7. **A multi-chunk collapse leaves skins hanging for several frames.** `KitChunkGone` only marks kit chunks dirty; `KitTick` re-merges one a frame (`:244-250`, both LODs in that one step). A chimney fall that dirties N kit chunks shows skins over holes for up to N frames. The plan asks for one a frame, so this is as planned; the verifier should look at it in a capture and time the double merge against the 4 ms row.

8. **K10 is read loosely, and the test is named for the loose reading.** Section 13: "no piece ... stands in or hangs under 12 m over a street, apron, plaza, lane, rail band, pad or compound support cell". The build keeps the piece and draws it flat, 0.02 to 0.03 m proud (`KitPlan.cs:274-278`; test `K10_NoPieceWithRelief...`, test line 188). That is the sensible reading (the recipes put doors on bases), but it is a reading. City-planner: confirm, and word section 13 to match. The test also re-derives the cells with the plan's own `Cell` and `Guarded`, so it guards against drift, not against a wrong guard set; `K10_AFacesFrontCell...` covers the cell maths independently.

9. **The mesh memory count is low by about 1.6 times.** `KitCatalog.VertexBytes = 24` (`KitCatalog.cs:37`, from plan section 2) but a kit vertex is position 12 + normal 12 + colour 4 + uv 8 = 36 bytes, plus 6 indices a quad. `TheKitHoldsTheDesktopAndWebCounts` (test line 354) therefore passes at up to about 19 MB real. Architect: fix the plan's number; implementer: follow.

10. **The alert is not passed to the second generate.** Plan section 1 says `FoundryGen.Generate(seed, 1, DistrictProfile.Foundry, alert)`; `DistrictView.FoundryLayout` (`DistrictView.Kit.cs:29`) uses the default alert 2, while `District` passes the raid's (`Sim/District.cs:75`). Voxels do not depend on the alert, so skins still land; only the Strike supports in `GuardCells` can differ at alert 4 and 5. Not in the build note's "not as the plan says" list. Slice 2 removes the second generate; add it to the list until then.

11. **Kit material lacks the wall's `_Grime` and facade values.** `BuildKitMaterials` (`:145-158`) sets neither `_Grime` (columns: 7) nor `_FacadeKind` / `_FacadeParams`, and `HlInkLit` skips its window cells when `_UseVertexColor` is on. A skinned hall loses foot grime, sodium spill and lit rooms at night. Materials are the tech-artist's claim; flag for that pass.

12. **Data-dependent asserts no run has seen** (the build note is honest about these): K4 `Height >= 24` and "every hall has a furnace band and tooth caps" (test lines 176-180; a base piece is skipped if any voxel stands at row 1 in front of the wall, `KitPlan.cs:270`), all chunks `<= RenderersWeb` 32 and `x 6 <= 200` draw calls (test lines 351-352), `FoundryKitPlaced == FoundryKitLive` (test line 425). The test file runs 120 full `FoundryGen.Generate` calls for its cache plus four districts; verifier should report its wall time.

13. **LOD0 churn.** Leaving the ring destroys the LOD0 GameObject and mesh (`:257-262`); re-entering allocates both again, with a string for the name. Only on merge frames, 4 m of slack, no per-frame garbage otherwise (`KitTick` allocates nothing on a quiet frame). Keep the GameObject and swap the mesh if the profiler shows it.

14. **Scope.** `Dev/DevConsole.cs`, `Tests/InkLookTests.cs`, `Tests/HardlightDayNightLookTests.cs` and the two prototype docs are outside the plan's claims. All are pins or help text that had to follow the new switch; the build note lists them. Add them to the claim line. `hardlight-tdd.md` section 9 and `hardlight.md` were updated; the GDD is untouched and no build wording crept into it.

## Checked and found sound

- **Partial class:** `OnEnable` and `OnDisable` exist only in `DistrictView.Kit.cs`; `OnDestroy` only in `Field.cs`; `Gone`, `Raw`, `BandAt`, `Bands`, `inkMats`, `columns`, `Override` resolve; no duplicate member names.
- **Signatures:** `Raid(RaidSpec, int, int, bool, int)`, `RaidSpec.Strike(int)`, `HlAutopilot(int).Next(Raid)`, `OnEvent(in HlEvent)`, `HlEvent.A`, `District.ChunkOf` (`ushort[]`), `Chunk.State`, `RaidLevel.Profile` (`ProfileId`), `RaidLevel.Seed` (set by `FoundryGen`), `VoxelGrid.Get/Index`, `FoundryGen.RailBand`, `Site.Support` (`int[]`), `BoardPalette.District/Glow`, `HlPalette.Lit` (a `Shader`), `HlLook.SpillLayer` (`uint`), `LookProfile.Set` (returns early on no change).
- **Usings and asmdefs:** all kit types are in `Hardlight.Runtime.Dressing` inside `Hardlight.Runtime`, which references `Hardlight.Gen` and `Hardlight.Sim`; the test asmdef references all three. `Ink` resolves to `Hardlight.Gen.Ink` (the other one is `Hardlight.InkKit`). No `System` using in `DistrictView.Kit.cs`, so `Object` is Unity's. Six new `.meta` GUIDs are unique.
- **Static init order** in `KitCatalog` (`All`, `Pieces`, then the index fields) is textual and correct.
- **Geometry:** piece origin, wall planes and `Cell` agree with the half-open `Rect2` and with voxel row y spanning world y to y + 1; nothing behind the wall plane.
- **Ownership sampling:** cells sampled every 4 m and at piece ends cannot miss a sim block (`StreetChunk` 12, `UpperChunk` 8).
- **View only:** no collider, no shadow caster, `ColumnSwap` ignores the kit objects (it matches names starting "column "), `Stopwatch` and `Debug.Log` are view side.
- **K3 test** does what it says: two raids, same inputs, view with and without the kit, three hashes equal; the extra `FoundryGen.Generate` runs before the first tick, so a static leak from Gen would show.

## Hand-off

Implementer: items 1 and 2, then 4 (cheap) and the BOARD lines in 10 and 14. Verifier first job: compile, then item 12. Tech-artist: 3, 11. City-planner: 8. Architect: 9. Round 1 of 3. This report needs an `INDEX.md` row (not added: reviewer writes only under `feedback/synthetic/`).
