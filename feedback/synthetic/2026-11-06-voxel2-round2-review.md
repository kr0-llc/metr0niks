# Voxel2 round 2 review (commit 81600f7), round 1 of 3

Scope: `unity/Assets/Voxel2/{Runtime,City,Editor,Tests}`, `Packs/UnityPackages`, SOURCES.md, INDEX.md. No code edited. No sim rules involved (Voxel2 is a toy outside `Sim/`), so there is no reference-sim comparison.

## Blockers
None found. No legacy `UnityEngine.Input` is reachable, no pack asset was modified, no Hardlight/Core/Legacy reference in code.

## Findings, newest problem first

1. MAJOR (unverified in Play) - torso twist can compound. `Runtime/MechRig.cs:96`
   `SpineBone.localRotation = Quaternion.AngleAxis(TorsoRelative, spineAxisInParent) * SpineBone.localRotation;`
   LateUpdate multiplies the bone's current local rotation. That is correct only if the Animator rewrites `Spine` every frame. A Generic Animator writes only bones that have curves in the active state. If any state (Idle, Walk, Run) has no Spine curve, the twist is applied again each frame and the torso spins. Fix: store the animated pose is not possible, so compose from a cached base (read the pose before the Animator, or add an offset child under Spine), or have a Play-mode test assert `localRotation` stays stable across 60 frames per state. Only Mecha01 has a Spine in its prefab (`Mecha01/Mecha_01.prefab:45`), so the other eight never twist; the HUD says so (`Voxel2Ui.cs:99`).

2. MEDIUM - Tab drives the wrong thing from non-robot focus. `Voxel2App.cs:383`
   `Driven = t.RobotIndex >= 0 ? RobotRig(t.RobotIndex) : Mech;`
   Focus on a person plinth (Dictators etc.) and Tab silently drives the Mecha01 from the origin while the camera framed something else. Fix: either refuse (stay Viewer) or always drive the Mecha unless a robot is focused, and say so in the viewer label. The viewer label (`Voxel2Ui.cs:27`) does not mention R or C either.

3. MEDIUM - M leaks across modes. `Voxel2App.cs:419`
   `if (kb.mKey.wasPressedThisFrame) SwapBuild();` runs in Drive too. While driving a robot the Mecha01 is inactive, so M changes a hidden rig. Also C works in Drive (fine, but the drive camera sees pieces with no collision, expected for a toy). Fix: gate M on `Mode == Viewer` or on `Driven == Mech`.

4. MEDIUM - Animator parameter writes on inactive rigs. `Voxel2App.cs:391`
   `foreach (var kv in robotRigs) { kv.Value.gameObject.SetActive(false); kv.Value.ResetPose(); }`
   `ResetPose` -> `Apply` -> `RobotActor.SetLocomotion` -> `Animator.SetBool/SetFloat` on a deactivated object (Unity logs "Animator is not playing an AnimatorController" style warnings and ignores the write, and the old Walk=true survives into the next activation, so a re-driven robot may start in its Walk state). Also `RobotRig` calls `root.SetActive(false)` right after `Init`, which reads `Animator.parameters` while inactive (`RobotActor.cs:37`). Fix: reset before `SetActive(false)`, and set Walk false there explicitly; log-check in a Play test.

5. LOW - `RobotPanel` null ref if a controller is missing. `Voxel2Ui.cs:84`
   `"Controller (" + a.Entry.controller.name + ")"` throws when `controller` is null. `RobotActor.PlayController` guards null; the UI does not. Fix: `Entry.controller != null ? ... : "none"`. Clips: `Entry.clips[i]` from the editor filter is never null, fine; `PlayClip` has an index guard but not a null-clip guard.

6. LOW - Clip loop is a hitch. `RobotActor.cs:62`
   `cp.GetTime() >= Entry.clips[ClipIndex].length) cp.SetTime(0)` holds the last frame for one Update and relies on frame order. Fix: `cp.SetDuration` plus loop, or set `isLooping` via a `AnimationClipPlayable.SetApplyFootIK`-free path, or just leave and note. Also `PlayClip` does not reset `Animator` controller parameters, and `OnDisable` clears ClipMode so a disabled robot comes back in controller mode (consistent, but the panel toggle state then differs from the playing graph for one frame).

7. LOW - City is hidden, not destroyed, on toggle off. `Voxel2App.cs:227`
   `CityRoot.gameObject.SetActive(!CityRoot.gameObject.activeSelf);` Your point (4) "destroyed on toggle off": it is not, it is deactivated and kept (98 instances, ~their materials stay in `owned`). That is fine and allocation-free, but state the intent in SOURCES.md. `CityPieceCount` is never reset, so building twice is guarded only by `CityRoot == null`. CityPlan: pure, no clock, no RNG, same output every call; 60 roads + 20 sidewalks + 4 + 3 + 1 + 4 + 6 = 98 confirmed by hand. Update path has no allocation (`Keyboard.current` reads only); `Restyle` allocates `sharedMaterials` arrays during the one-off build only.

8. LOW - `ToggleLights.cs` is safe but not clean. `Packs/UnityPackages/Monogon_Common/Scripts/ToggleLights.cs:1-30`
   The `ToggleLightsEditor` is inside `#if UNITY_EDITOR` in a runtime folder, compiles into Assembly-CSharp (not Voxel2.asmdef) and is stripped from players; `Start` calls `GetComponent<Light>()` and `Voxel2App.Restyle` destroys the lights first, so a destroyed (pending) Light is null-guarded. No `Input` use. Note `OnInspectorGUI` toggles lights on any GUI change; inert. No action.

## Checks you asked for

(1) Input: `grep` over `Voxel2` for `Input.` finds only the test name `NoDemoOrLegacyInputScriptsCameIn` (`Tests/Voxel2Tests.cs:161`). Runtime uses `UnityEngine.InputSystem` only; `ProjectSettings.asset:935 activeInputHandler: 1`. Pass.

(2) Controllers: all nine `*_Animator.controller` contain `Walk` (m_Type 4, bool), `WalkSpeed` (m_Type 1, float) and `Attack` (m_Type 9, trigger). Matches SOURCES.md. Hash names are not used (strings), acceptable. Graph cleanup: `DestroyGraph` runs in `PlayController`, `PlayClip`, `OnDisable`, `OnDestroy`. Instantiated materials are destroyed in `Voxel2App.OnDestroy` (via `owned`); `RobotActor` creates none. Playable output is bound to the `Animator` with the controller nulled, which is correct.

(3) Keys: Tab / Esc / M / C global; `[ ] R` viewer only; WASD and mouse X drive only; no clash. State leaks are items 2, 3 and 4. Leaving Drive resets Speed and position of robot rigs, but the Mecha keeps its Drive position and heading after Esc (`SetMode`, `else` branch does not call `Mech.ResetPose()`), while robot rigs are reset: inconsistent. LOW.

(5) Pack integrity: 574 shipped assets in the two unitypackages were hashed against the checked-in files; 0 differ, including all 30 `.mat`. 16 package entries are absent from the repo, matching the deliberate deletions (3 scenes, 9 Player_* prefabs, FollowPlayer, ThirdPerson, post-process, lighting; the rest are folder entries). 107 `.meta` files differ from the packages (98 `.fbx.meta`, 9 `.obj.meta`; no `.mat.meta`): Unity re-serialised importer settings on import. That is Unity's own metadata, not the model, but say so in SOURCES.md. `Packs/.gitattributes` still has `* -text`. 1189 files tracked under UnityPackages (574 assets + metas + folder metas).

(6) Tests: 26 EditMode tests. Weak ones: `CityPlanCountsAndStaysOnTheStreet` asserts `98` (a constant) and `Abs(X) <= 30` (loose; actual max is 26 plus extents); `CityPieceCount == CityPlan.Build().Count` is fine because it also catches missing prefabs. `Assert.Greater(app.Driven.Speed, 0f, "the robot walks (Animator parameters are read only in Play)")` (`Tests/Voxel2Tests.cs:296`) checks `MechRig.Speed`, not the Animator: it cannot fail on the Animator wiring. `NoDemoOrLegacyInputScriptsCameIn` can only fail if someone re-adds the files. Missing: any test of `RobotActor.PlayClip` / `PlayController` / `OnDisable` (graph validity), of Tab from a person plinth, of M in Drive, of torso twist stability, and no PlayMode test at all. Add at least one PlayMode test that steps 60 frames per robot and reads `Animator.GetBool("Walk")`.

(7) Hygiene: commit has 1211 files, 27.5 MB of changed files. Five largest tracked new files: `Game Ready Robots/Mecha01/Mecha_01_Model.fbx` 1.28 MB, `Arachnodroid_Model.fbx` 1.24 MB, `MechaGolem_Anim_Model.fbx` 1.18 MB, `MechaTrooper_Anims_Model.fbx` 1.07 MB, `QuadrupedTank_Model.fbx` 1.06 MB (capture PNGs are 0.2 to 0.47 MB). Nothing large. INDEX.md rows (Voxel2 folder, SOURCES.md, captures) match files; however the new folders `unity/Assets/Voxel2/City/` and `Packs/UnityPackages/` have no own row (CLAUDE.md: every new document gets one), and the Voxel2 row still says "viewer and drive toy for the voxel packs". SOURCES.md clip table matches the `.fbx.meta` clip names for all nine robots (Run vs Walk, Jump only on QuadrupedTank, loopTime set). The claim "Robots are about 0.8 to 2.1 m tall" and "Mecha01 robot 1.87 m" I could not verify by reading. SOURCES.md says "private repo only until then" for licensing: keep, and note the repo is not yet confirmed private in the file.

## Open for round 2
Items 1 to 4 should be fixed or answered by the implementer; 5 to 8 and the test gaps are advisory.
