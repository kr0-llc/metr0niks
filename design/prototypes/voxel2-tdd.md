# Voxel2 technical design

Archived to `unity/Archive/Voxel2/` on 2026-12-02 (outside Assets, not imported, kept in git); the `METR0NIKS_LABS` switch and the legacy define script are gone.

Updated Nov 6, 2026 · @kr0 · The technical design of the Voxel2 exploration scene as it is in the code today. Spec (what it does, controls): `design/prototypes/voxel2.md`. Pack sources, licences, clip tables: `unity/Archive/Voxel2/Packs/SOURCES.md`.

## 1 Purpose and relation

| Item | Fact |
| --- | --- |
| Purpose | Look at and drive the bought voxel packs; no rules. No sim, no combat, no netplay; the code references no other prototype's assemblies |
| General TDD | `design/tdd.md` holds the project-wide technical rules (units, test policy, repo layout); this file only adds what is Voxel2-specific |
| GDD | Not a build of the GDD's rules. The only GDD number used is the 6.5 m mech height (GDD-D72) |
| Root | `unity/Archive/Voxel2/` (Unity 6000.6.5f1, URP, Input System) |

## 2 Assemblies

| asmdef | Covers | References | Notes |
| --- | --- | --- | --- |
| `Voxel2` (`Voxel2.asmdef`) | everything under `Voxel2/` outside `Editor/` and `Tests/`: `Runtime/`, `Drive/`, `City/`, `Parts/` (and the pack folders' `ToggleLights.cs`) | `Unity.InputSystem` | namespace `Voxel2`; engine-free files: `Drive/DriveMath.cs`, `Drive/DriveControls.cs`, `City/CityPlan.cs`, `Parts/ThumbFraming.cs`, most of `Parts/PartBuild.cs`; not autoReferenced |
| `Voxel2.Editor` | `Editor/Voxel2Import.cs`, `Editor/Voxel2SceneBuilder.cs` | `Voxel2` | Editor platform only; namespace `Voxel2.EditorTools` |
| `Voxel2.Tests` | `Tests/Voxel2Tests.cs` | `Voxel2`, `Voxel2.Editor`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll` | Editor only; `UNITY_INCLUDE_TESTS` |

## 3 Scene construction

| Piece | Where | What |
| --- | --- | --- |
| App object | `Runtime/Voxel2App.cs` | One `Voxel2App` component builds floor, plinths, characters, robots, Deluxe mech, city, UI and the cursor lock on Play; modes `Viewer`, `Drive`, `Catalogue` |
| Menu builder | `Editor/Voxel2SceneBuilder.cs` | `Metr0niks > Voxel2 > Build Scene` (idempotent) rewrites the catalogue, the base material and the scene; refuses if an open scene is dirty. `Reimport Packs` reimports the pack folder |
| Scene | `Scenes/Voxel2.unity` | Camera (`ViewerCamera`, `ChaseCamera` disabled), one directional light (soft shadows), flat ambient, `Voxel2App` configured with catalogue, material, camera |
| Catalogue | `Catalogue.asset` (`PackCatalogue` ScriptableObject) | Serialised refs to people parts, extras, 14 Mecha01 OBJ parts, the FBX, textures, 9 robots (prefab, controller, clips), 98 modules, city prefabs |
| Shared material | `Materials/Voxel2Lit.mat` | URP Lit, metallic 0, smoothness 0.15; the base all runtime copies derive from |
| Views | `Runtime/` | `ViewerCamera` (orbit), `ChaseCamera` (drive), `MechRig` (drivable unit), `RobotBuilder` (parts on a robot), `Voxel2Ui` (IMGUI panels) |

## 4 Asset import

| Topic | Fact |
| --- | --- |
| Postprocessor | `Voxel2Import` (`Editor/Voxel2Import.cs`) applies to `Assets/Voxel2/Packs/` except `/UnityPackages/` (those keep shipped settings). Settings only; no file is edited |
| Textures | Point filter, no mipmaps, uncompressed, clamp, NPOT none; sRGB off only for names containing `Roughness` |
| Models | Not readable, materials not imported (views assign the pack texture), no cameras or lights. `.fbx`: scale 1.48 x 100 (file carries 0.01), Generic rig, animation on. `.obj`: scale 1.48 inside `/Mecha01_Deluxe/`, else 0.43 (people and Extra Content); animation off |
| Orientation | The FBX is Z-up: `Voxel2App.fbxEuler = (-90, 0, 0)` stands the instance up (OBJ has `objEuler`, `objYaw`, `fbxYaw` to face +Z). Fixes live on the instance, never in the file |
| Byte-exact | `Packs/.gitattributes` sets `* -text`: no line-ending conversion of shipped files (CC BY-ND). No model, texture, prefab or `.mat` is edited; 107 fbx/obj `.meta` differ from the packages only by Unity's re-serialisation (SOURCES.md) |
| unitypackages | Imported with `AssetDatabase.ImportPackage`, moved to `Packs/UnityPackages/` with `AssetDatabase.MoveAsset` so GUIDs hold. The `.unitypackage` files themselves are not in the repo (unverified) |
| Deleted on import | `FollowPlayer.cs`, `ThirdPerson.cs` (legacy `UnityEngine.Input` throws in an Input-System-only project); `PostProcess_monogon.asset`, `LightingSetting_monogon.lighting`; 3 demo scenes; 9 `Player_*` prefabs (demo only). Kept: `Monogon_Common` grid material and texture and the inert `ToggleLights.cs` (robot prefabs reference it) |

## 5 Materials

| Topic | Fact |
| --- | --- |
| Problem | All 30 pack materials use Built-in `Standard` (pink in URP) |
| Fix | `Voxel2App.UrpFor(src)` caches one URP Lit copy per source material (main texture, `_Color`, emission map/colour when `_EMISSION` is on); `Restyle(root)` swaps every renderer's materials and destroys the prefab point lights on the instance. Copies are owned and destroyed in `OnDestroy` |
| Emissive | Mecha01 Deluxe FBX material gets `_EmissionMap`, colour black by default; `SetEmission(bool)` toggles white (UI checkbox). The shipped map lights most of the body, so it is off |
| Roughness | Imported as data, not wired: URP Lit has a smoothness input, not roughness; inverting it needs a custom shader. Flat smoothness 0.15 instead |

## 6 Robots and animation

| Topic | Fact |
| --- | --- |
| `RobotActor` | One per robot instance. `Init(RobotEntry)` finds or adds the `Animator`, root motion off, assigns `Entry.controller` at runtime (the prefabs ship with none) |
| Parameters | `Walk` (bool), `WalkSpeed` (float), `Attack` (trigger); read once from the controller; unknown ones are skipped. Set through `SetLocomotion(walk, speed)` and `Attack()` |
| Clip player | `PlayClip(i)` clears the controller and plays the FBX clip through a `PlayableGraph` + `AnimationClipPlayable` (loops at end); `PlayController()` returns to the controller; the graph is destroyed on disable, release and destroy |
| One-shots | `PlayOneShot(i, locks)` plays a clip once, then back to the controller. State is the pure `OneShot` (`Drive/DriveControls.cs`): `Free`, `Locked`, `Dead`. Death holds its last frame (time set to clip length, paused) and ignores input until `ResetActor` (R). `FireAttack` uses the controller trigger and a timer, else the clip |
| Torso twist | `MechRig.ApplyAnimatedTwist` runs in `LateUpdate` after the Animator: it twists the `Spine` bone on top of the animated pose. The base rotation is the one captured last frame when the Animator left the bone alone, so the twist never compounds |
| Deluxe FBX | Has no clips: slides with a footfall bob |

## 7 Drive

| Topic | Fact |
| --- | --- |
| Intent mapping | `DriveMapper.Map(DriveInput, grounded, ActionState, clipOrder)` turns raw input into `DriveIntent` (pure, no engine types). Dead answers only to Reset; Locked answers only to clip keys and Esc |
| Maths | `DriveMath` (heading step, torso clamp, speed ramp, camera-relative direction, `TurnToward`); `JumpBody` is a flat-floor vertical integrator (no Rigidbody, no collider) |
| Tuning | `DriveTuning`: move 4, run bonus 8, rotation 10, jump velocity 5, gravity 9.81, sprint `WalkSpeed` 1.5, mouse 0.15 deg/px, pitch -45..89, damping 10. `Scale(height) = clamp(height / 1.8, 0.6, 2)` scales speed, jump velocity and gravity |
| Schemes | `DriveScheme.ThirdPerson` (default; body turns toward movement, mouse orbits `ChaseCamera`) and `TwinStick` (T; legs follow input, mouse X twists the Spine; needs a Spine bone) |
| Clip keys | `ClipLayout.Order`: Idle, Walk, Run, Attack, Hit, Death, Jump, then others by name, at most 9 |
| Cursor | Locked in Drive, toggled by Esc (`DriveMapper.NextCursorLocked`); `Voxel2App.OnDisable` releases it. Input is read in `Voxel2App` from `UnityEngine.InputSystem` keyboard and mouse |

## 8 City

`City/CityPlan.Build()` is pure (no UnityEngine): a 20 x 3 road grid (2 m chunks), 20 sidewalk tiles, 4 blocks, 3 buildings, 1 full building, 4 billboards, 6 props = 98 `CityPlacement`s (piece, variant, X, Z, yaw). `Voxel2App` instantiates the catalogue prefabs (`roads`, `sidewalks`, `blocks`, `buildings`, `fullBuildings`, `billboards`, `props`) under `CityRoot`, grounds each by renderer bounds, and `C` toggles it. Prefabs are used as shipped; materials restyled at runtime.

## 9 Part kit

| Piece | Fact |
| --- | --- |
| `PackCatalogue` | Lists 98 modules (Arm 18, Bag 10, Body 14, Head 8, Leg 34, Other 14) from the Dev Pack, plus the secondary zip list (162 OBJ parts), kept apart |
| `PartSockets` (`Parts/PartBuild.cs`) | Category and side to ordered bone-name candidates (Head, Arm, Leg, Body/Bag, Other), a fallback chain per category, offsets as fractions of robot height, renderer-name tokens for swap, `FitScale = 0.0125 * height / 1.87` |
| `PartBuild` | Pure model of placed parts: `Place`, `IsSwapped`, `Remove`, `Clear`, `Reset`. `Runtime/RobotBuilder.cs` is the view: parents the module to the bone (follows animation), hides matching `SkinnedMeshRenderer`s on Swap, restores them |
| Reset rule | Changing robot destroys the placed parts and restores renderers; Tab to Drive and Esc back, and opening the catalogue, keep them. No save or load |
| `PartThumbnails` | Lazy: cache by key, queue, `Pump` at most 3 per frame within 4 ms, 128 px `RenderTexture`. A throwaway orthographic camera sees only layer 31 and is destroyed after each render; the scene camera's culling mask excludes layer 31 (`Voxel2App`). Textures freed on leaving the catalogue and in `Dispose` |
| `ThumbFraming` | Pure: same 3/4 view for every part, scale-invariant fit of the bounds |

## 10 Testing

| Topic | Fact |
| --- | --- |
| Tests | `Voxel2/Tests/Voxel2Tests.cs`, 56 EditMode `[Test]`s in 10 classes: `Voxel2CatalogueTests`, `Voxel2SceneTests`, `Voxel2UnityPackageTests`, `Voxel2PartsTests`, `Voxel2ThumbnailTests`, `Voxel2PartsFlowTests`, `DriveControlsTests`, `Voxel2DriveFlowTests`, `MechRigTests`, `DriveMathTests`. Cover pack counts, scene and catalogue wiring, SOURCES rows, point filter, scales, 9 controllers and parameters, no legacy input scripts, city plan and prefabs, URP copies, socket resolution on all 9 robots, part model, thumbnails, drive math and flows |
| Run | `unity command test run --mode EditMode --filter Voxel2` (recipes: `.claude/skills/metr0niks-unity/SKILL.md`); an app-builds test runs in a preview scene |
| Not covered | Real key and mouse input (the CLI cannot press keys): drive and part flows are tested through scripted calls; cursor lock, camera feel, IMGUI layout and real frame-time have no automated test |

## 11 Performance and size

| Item | Fact |
| --- | --- |
| Pack size | Not measured in this pass (unverified); the packs are checked in as shipped, so the repo grows with them (see risks) |
| Caps | Thumbnails: 3 per frame, 4 ms, 128 px, rows in view only. Drive scale clamped 0.6 to 2. Number keys limited to 9 clips |
| Pooling | None, except the thumbnail cache and the URP material cache (one copy per source material); no per-frame allocation work was profiled (unverified) |
| Lights | Pack point lights removed on instances (URP per-object light limit) |

## 12 Technical risks and open questions

| Risk | State |
| --- | --- |
| Licences | All packs are CC BY-ND 4.0 per their itch.io pages (Voxel Robots scripts MPL 2.0): credit required, no derivatives. Files stay byte-exact; URP Lit copies, scaling and orientation are applied to instances only. Place and Swap build recombined robots, an adapted work that must not be shared publicly. The packs are sold: keep the repo private. Details in `Packs/SOURCES.md` |
| Deluxe FBX has no clips | Rig is Mixamo-style Generic; Humanoid retargeting was not tried |
| Scale by eye | Part `FitScale` and the 3.4x mech-to-person voxel ratio were fitted by eye (kr0 may want them equal) |
| Roughness | Not wired (custom shader needed) |
| Input | Real key and mouse behaviour is untested by the CLI |
| Repo size | Large binary packs in git; a move to cloud storage is the project rule when size becomes a problem |
