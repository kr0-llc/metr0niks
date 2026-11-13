# Review: Juggernaut v2 + tick drone meshes in game (branch worktree-agent-a5943ea6072fd1b9a)

Verdict: PASS (no must-fix). Judged on correctness and safety, not art quality (kr0: iterate later). Static read only; no Unity run.

## Checks
- Sim/Core/Gen/Net: untouched. Diff is Hardlight Art, Resources/HlMeshRefs.asset, Runtime/EnemyViews, TripoKit.cs, Tests, hardlight.md, 3 capture PNGs.
- Views read the sim only: BossView/TickView take dt and time as arguments to a new Animate(dt, t); they read Enemy fields and write nothing back. Boss fist position comes from the view rig, not the sim.
- Per-frame allocation: PoseTripo and tick leg loop use only structs and cached arrays. `new[] {-1,1}` and the Material arrays are build-time only. Test Views_AllocateNothingPerFrame asserts 0 bytes over 200 frames (HardlightJuggernautViewTests.cs:202).
- Outline layer: JuggernautRig.cs:125 sets Actor|Enemy. Tick uses TripoKit.Mount, which sets ActorLayer only (TripoKit.cs, Mount), and the enemy-root pass at ActorViews.cs:305 should add EnemyLayer. Not asserted for the tick (see should-fix 1).
- Dropped GradeGov: the boss and tick materials skip it deliberately (BossView.cs:102, TickView.cs:69). GradeGov is per-material, so the old Tripo enemies, rubble and showroom (EnemyView.Tripo.cs, HlDressing.Ground.cs, ShowroomCatalogue.cs) keep it. Materials are tracked with host.Track so hit flashes still work. Canon is red on gunmetal and baked into the ink, so nothing breaks. Palette risk: these two enemies are the only government ones off the grade, so if kr0 later retunes the grade they will not follow. Worth one line in the TDD.
- Assets: 8 GLB at 1.7-3.0 MB (about 21 MB), 8 JPG at 0.5-0.95 MB (about 6 MB), 3 PNG captures about 2.7 MB. About 30 MB in the branch, all intentional. The GLB meta has mipmaps on and is not readable. The JPG meta has maxTextureSize 2048 and isReadable 0. Nothing is accidentally huge. Binaries are permanent in git history; fine for now.
- Tests assert the parent chain (torso/upper arm/small arm under Body, forearm under upper arm, thighs under Root, shins under thighs), the ball-in-cup seats at the elbow and both knees, soles on the floor at sim height, block/slam/core hooks, the F1 flip, tick hull and six legs, climbing, and the node yaw/scale against the import.
- F1 toggle is NOT dev-only: ActorViews.cs:138 reads F1 in every build. That is pre-existing (the toggle exists on main), and the new views only register with ITripoView. Leave as is, or gate with a dev flag when shipping.

## Should-fix (non-blocking)
1. Add a test that the tick hull and legs carry EnemyLayer, like the boss test at HardlightJuggernautViewTests.cs:67-85. TripoKit.Mount only ORs ActorLayer; if the ActorViews.cs:305 pass runs before BuildTripo mounts them (or skips inactive children), ticks get a thicker outline than other enemies.
2. TripoKit.Register/Unregister use a List.Contains; OnDestroy unregisters, fine. Wave 3 spawns many ticks: Set() is O(n) on F1 only, no concern.
3. Update design/prototypes/hardlight-tdd.md for the view split (JuggernautBody, ITripoView, F1, no GradeGov). Only the spec table changed, not the TDD.
4. TripoKit.cs:29 Yaw values (88.78f etc.) and NodeScale constants are hard-coded from the GLBs; the test NodeYawAndScale_MatchTheImportedGlb guards re-exports. Good, keep.

## Determinism
No Sim change, no clock in Sim. Views use Time.deltaTime / Time.time only at LateUpdate, then pass them into Animate. No sim state waits on or changes from these effects.
