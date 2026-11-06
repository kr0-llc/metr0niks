using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Voxel2.EditorTools;

namespace Voxel2.Tests
{
    public class Voxel2CatalogueTests
    {
        static PackCatalogue cat;
        [OneTimeSetUp] public void Load()
        {
            cat = AssetDatabase.LoadAssetAtPath<PackCatalogue>(Voxel2SceneBuilder.CataloguePath);
            Assert.NotNull(cat, "Catalogue.asset missing: run Metr0niks > Voxel2 > Build Scene");
        }

        [Test] public void EveryPeoplePartResolvesToMeshAndTexture()
        {
            Assert.AreEqual(7, cat.people.Length);
            foreach (var g in cat.people)
            {
                Assert.Greater(g.parts.Length, 0, g.name);
                foreach (var p in g.parts)
                {
                    Assert.NotNull(p.mesh, g.name + "/" + p.name);
                    Assert.Greater(p.mesh.vertexCount, 0, g.name + "/" + p.name);
                    Assert.NotNull(p.texture, g.name + "/" + p.name);
                }
            }
        }

        [Test] public void ExtraContentIsListedWithMeshes()
        {
            Assert.AreEqual(162, cat.extras.parts.Length);
            Assert.IsTrue(cat.extras.parts.All(p => p.mesh != null && p.mesh.vertexCount > 0));
        }

        [Test] public void MechaObjSetIsFourteenPartsInOrder()
        {
            CollectionAssert.AreEqual(PackCatalogue.MechPartNames, cat.mechParts.parts.Select(p => p.name).ToArray());
            Assert.IsTrue(cat.mechParts.parts.All(p => p.mesh != null && p.mesh.vertexCount > 0));
        }

        [Test] public void MechaFbxHasASkinnedRenderer()
        {
            Assert.NotNull(cat.mechFbx);
            var smr = cat.mechFbx.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.NotNull(smr);
            Assert.Greater(smr.bones.Length, 0);
            Assert.NotNull(cat.mechColor);
        }

        [Test] public void EveryPackFolderHasASourcesRow()
        {
            var sources = File.ReadAllText(Voxel2SceneBuilder.PacksRoot + "/SOURCES.md");
            foreach (var dir in Directory.GetDirectories(Voxel2SceneBuilder.PacksRoot))
                StringAssert.Contains("| " + Path.GetFileName(dir) + " |", sources, "SOURCES.md has no row for " + dir);
        }

        [Test] public void PackTexturesStaySharp()
        {
            var path = Voxel2SceneBuilder.PacksRoot + "/Dictators/Package/Dictators-0.png";
            var t = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(FilterMode.Point, t.filterMode);
            Assert.IsFalse(t.mipmapEnabled);
        }

        [Test] public void ScaleSettingsGiveHumanAndMechHeights()
        {
            var dictator = cat.people[0].parts[0].mesh.bounds.size.y;
            Assert.That(dictator, Is.InRange(1.7f, 1.95f));
            var mech = cat.mechParts.parts.Select(p => p.mesh.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            Assert.That(mech.size.y, Is.InRange(6.3f, 6.7f));
        }
    }

    public class Voxel2SceneTests
    {
        // Reads the committed scene and catalogue; never rewrites them (Build Scene is a menu action).
        [Test] public void SceneAndCatalogueAreCommittedAndWired()
        {
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(Voxel2SceneBuilder.ScenePath));
            var yaml = File.ReadAllText(Voxel2SceneBuilder.ScenePath);
            var go = new GameObject("t");
            string guid;
            try { guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(go.AddComponent<Voxel2App>()))); }
            finally { Object.DestroyImmediate(go); }
            StringAssert.Contains(guid, yaml, "scene holds a Voxel2App");
            var cat = AssetDatabase.LoadAssetAtPath<PackCatalogue>(Voxel2SceneBuilder.CataloguePath);
            Assert.NotNull(cat);
            Assert.AreEqual(7, cat.people.Length);
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<Material>(Voxel2SceneBuilder.MaterialPath));
        }

        [Test] public void AppBuildsMechaPlinthsAndNineRobotsOnAFreshScene()
        {
            // A preview scene: never touches the open scene, nothing is saved.
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var camGo = new GameObject("cam");
                var cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<ViewerCamera>(); camGo.AddComponent<ChaseCamera>();
                SceneManager.MoveGameObjectToScene(camGo, scene);
                var go = new GameObject("app");
                SceneManager.MoveGameObjectToScene(go, scene);
                var app = go.AddComponent<Voxel2App>();
                app.Configure(AssetDatabase.LoadAssetAtPath<PackCatalogue>(Voxel2SceneBuilder.CataloguePath),
                    AssetDatabase.LoadAssetAtPath<Material>(Voxel2SceneBuilder.MaterialPath), cam);
                app.BuildWorld();
                Assert.IsTrue(app.Built);
                Assert.AreEqual(8 + 9, app.Targets.Count);
                Assert.NotNull(app.Mech);
                Assert.That(app.Mech.Height, Is.InRange(6.3f, 6.7f));
                Assert.NotNull(app.Mech.ObjTorso);
                Assert.IsTrue(app.Mech.FbxHasTorsoBone, "FBX has a Spine bone to twist");
                app.SetMode(Voxel2Mode.Drive);
                Assert.IsTrue(app.Chase.enabled);
                app.SetMode(Voxel2Mode.Viewer);
                Assert.IsTrue(app.Viewer.enabled);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }

    public class Voxel2UnityPackageTests
    {
        static PackCatalogue cat;
        [OneTimeSetUp] public void Load() { cat = AssetDatabase.LoadAssetAtPath<PackCatalogue>(Voxel2SceneBuilder.CataloguePath); Assert.NotNull(cat); }

        [Test] public void NineRobotsEachWithPrefabControllerAndClips()
        {
            Assert.AreEqual(9, cat.robots.Length);
            foreach (var r in cat.robots)
            {
                Assert.NotNull(r.prefab, r.name + " prefab");
                Assert.NotNull(r.controller, r.name + " controller");
                Assert.Greater(r.clips.Length, 0, r.name + " clips");
                Assert.IsTrue(r.clips.All(c => c != null && c.length > 0f), r.name + " clip names resolve");
                Assert.AreEqual(r.clips.Length, r.clips.Select(c => c.name).Distinct().Count(), r.name + " clip names are unique");
                CollectionAssert.Contains(r.clips.Select(c => c.name).ToArray(), "Idle", r.name);
            }
        }

        [Test] public void EveryControllerHasTheLocomotionParameters()
        {
            foreach (var r in cat.robots)
            {
                var names = ((UnityEditor.Animations.AnimatorController)r.controller).parameters.Select(p => p.name).ToArray();
                CollectionAssert.IsSubsetOf(new[] { RobotActor.WalkParam, RobotActor.SpeedParam, RobotActor.AttackParam }, names, r.name);
            }
        }

        [Test] public void NoDemoOrLegacyInputScriptsCameIn()
        {
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<Object>(Voxel2SceneBuilder.UnityPackages + "/Monogon_Common/Scripts/ThirdPerson.cs"));
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<Object>(Voxel2SceneBuilder.UnityPackages + "/Monogon_Common/Scripts/FollowPlayer.cs"));
            Assert.IsTrue(cat.robots.All(r => !r.prefab.name.StartsWith("Player_")));
        }

        [Test] public void CityPrefabsResolveForEveryPiece()
        {
            foreach (var arr in new[] { cat.roads, cat.sidewalks, cat.buildings, cat.blocks, cat.fullBuildings, cat.billboards, cat.props })
            {
                Assert.Greater(arr.Length, 0);
                Assert.IsTrue(arr.All(g => g != null));
            }
            Assert.AreEqual(6, cat.fullBuildings.Length);
        }

        [Test] public void CityPlanCountsAndStaysOnTheStreet()
        {
            var plan = CityPlan.Build();
            Assert.AreEqual(98, plan.Count);
            Assert.AreEqual(CityPlan.RoadColumns * CityPlan.RoadRows, plan.Count(p => p.Piece == CityPiece.Road));
            Assert.AreEqual(1, plan.Count(p => p.Piece == CityPiece.Full));
            Assert.IsTrue(plan.All(p => Mathf.Abs(p.X) <= 30f));
        }

        [Test] public void PackMaterialsAreStandardAndViewsGetUrpCopies()
        {
            var packMat = AssetDatabase.LoadAssetAtPath<Material>(Voxel2SceneBuilder.UnityPackages + "/VoxelRobots/Game Ready Robots/Mecha01/M_Mecha01.mat");
            Assert.NotNull(packMat);
            Assert.AreEqual("Standard", packMat.shader.name, "pack file stays as shipped");
            var go = new GameObject("t");
            try
            {
                var app = go.AddComponent<Voxel2App>();
                app.Configure(cat, AssetDatabase.LoadAssetAtPath<Material>(Voxel2SceneBuilder.MaterialPath), null);
                var copy = app.UrpFor(packMat);
                Assert.AreEqual("Universal Render Pipeline/Lit", copy.shader.name);
                Assert.AreSame(packMat.mainTexture, copy.mainTexture);
                Assert.AreEqual("Standard", packMat.shader.name);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }

    public class Voxel2DriveFlowTests
    {
        static Voxel2App Make(UnityEngine.SceneManagement.Scene scene)
        {
            var camGo = new GameObject("cam");
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<ViewerCamera>(); camGo.AddComponent<ChaseCamera>();
            SceneManager.MoveGameObjectToScene(camGo, scene);
            var go = new GameObject("app");
            SceneManager.MoveGameObjectToScene(go, scene);
            var app = go.AddComponent<Voxel2App>();
            app.Configure(AssetDatabase.LoadAssetAtPath<PackCatalogue>(Voxel2SceneBuilder.CataloguePath),
                AssetDatabase.LoadAssetAtPath<Material>(Voxel2SceneBuilder.MaterialPath), cam);
            app.BuildWorld();
            return app;
        }

        [Test] public void TabFromAPlinthRefocusesOnTheMechAndSaysSo()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Make(scene);
                app.Focus(2);   // a person plinth
                app.SetMode(Voxel2Mode.Drive);
                Assert.AreSame(app.Mech, app.Driven);
                Assert.AreEqual(0, app.FocusIndex);
                StringAssert.Contains("Focus a robot", app.Note);
                app.SetMode(Voxel2Mode.Viewer);
                Assert.AreEqual("", app.Note);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); Cursor.lockState = CursorLockMode.None; }
        }

        [Test] public void MIsIgnoredWhileDrivingAndEscResetsTheMech()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Make(scene);
                app.SetMode(Voxel2Mode.Drive);
                var before = app.Mech.Active;
                app.SwapBuild();
                Assert.AreEqual(before, app.Mech.Active, "M does nothing in Drive");
                for (int i = 0; i < 30; i++) app.Driven.Drive(new Vector2(0f, 1f), 20f, 0.016f);
                Assert.Greater(app.Mech.transform.position.magnitude, 0.5f);
                app.SetMode(Voxel2Mode.Viewer);
                Assert.AreEqual(Vector3.zero, app.Mech.transform.position);
                Assert.AreEqual(0f, app.Mech.Heading);
                app.SwapBuild();
                Assert.AreNotEqual(before, app.Mech.Active, "M works again in the viewer");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); Cursor.lockState = CursorLockMode.None; }
        }

        [Test] public void LeavingDriveRestsTheRobotLocomotionParameters()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Make(scene);
                app.Focus(app.Targets.FindIndex(t => t.RobotIndex >= 0));
                app.SetMode(Voxel2Mode.Drive);
                var actor = app.Driven.Actor;
                for (int i = 0; i < 30; i++) app.Driven.Drive(new Vector2(0f, 1f), 0f, 0.016f);
                Assert.IsTrue(actor.WalkRequested);
                app.SetMode(Voxel2Mode.Viewer);
                Assert.IsFalse(actor.WalkRequested);
                Assert.AreEqual(1f, actor.SpeedRequested);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); Cursor.lockState = CursorLockMode.None; }
        }

        [Test] public void ReleaseDestroysTheClipGraph()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Make(scene);
                var actor = app.Targets.First(t => t.Actor != null).Actor;
                actor.PlayClip(0);
                Assert.IsTrue(actor.ClipMode);
                Assert.IsTrue(actor.GraphValid);
                actor.Release();
                Assert.IsFalse(actor.GraphValid);
                Assert.IsFalse(actor.ClipMode);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }

    public class MechRigTests
    {
        static (GameObject go, MechRig rig) NewRig()
        {
            var go = new GameObject("rig");
            return (go, go.AddComponent<MechRig>());
        }

        [Test] public void ZeroInputLeavesTheMechStill()
        {
            var (go, rig) = NewRig();
            try
            {
                for (int i = 0; i < 30; i++) rig.Drive(Vector2.zero, 0f, 0.016f);
                Assert.AreEqual(Vector3.zero, go.transform.position);
                Assert.AreEqual(0f, rig.Speed);
                Assert.AreEqual(0f, rig.Heading);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void ForwardInputMovesAlongTheLegHeading()
        {
            var (go, rig) = NewRig();
            try
            {
                for (int i = 0; i < 30; i++) rig.Drive(new Vector2(0f, 1f), 0f, 0.016f);
                Assert.Greater(go.transform.position.z, 1f);
                Assert.AreEqual(0f, go.transform.position.x, 1e-3f);
                Assert.Greater(rig.Speed, 0f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void TorsoTwistLeavesTheLegsAlone()
        {
            var (go, rig) = NewRig();
            try
            {
                rig.Drive(Vector2.zero, 50f, 0.016f);
                Assert.AreEqual(50f, rig.TorsoRelative, 1e-3f);
                Assert.AreEqual(0f, rig.Heading);
                Assert.AreEqual(Vector3.zero, go.transform.position);
                rig.Drive(Vector2.zero, 500f, 0.016f);   // far past the limit
                Assert.AreEqual(MechRig.TorsoLimit, Mathf.Abs(rig.TorsoRelative), 1e-3f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void SpineTwistNeverCompounds()
        {
            var parent = new GameObject("parent");
            var spine = new GameObject("Spine"); spine.transform.SetParent(parent.transform, false);
            var go = new GameObject("rig");
            try
            {
                var rest = Quaternion.Euler(0f, 15f, 0f);
                spine.transform.localRotation = rest;
                var rig = go.AddComponent<MechRig>();
                rig.SetFbxSpine(spine.transform);
                rig.TorsoRelative = 40f;
                var want = Quaternion.AngleAxis(40f, Vector3.up) * rest;
                for (int i = 0; i < 100; i++) rig.ApplyAnimatedTwist();   // an Animator state with no Spine curve
                Assert.Less(Quaternion.Angle(spine.transform.localRotation, want), 0.01f, "stable over 100 frames");
                var animated = Quaternion.Euler(10f, 0f, 0f);             // the Animator writes a new pose
                spine.transform.localRotation = animated;
                for (int i = 0; i < 100; i++) rig.ApplyAnimatedTwist();
                Assert.Less(Quaternion.Angle(spine.transform.localRotation, Quaternion.AngleAxis(40f, Vector3.up) * animated), 0.01f);
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(parent); }
        }

        [Test] public void SwapBuildTogglesVisualsAndThePanelParts()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var camGo = new GameObject("cam");
                var cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<ViewerCamera>(); camGo.AddComponent<ChaseCamera>();
                SceneManager.MoveGameObjectToScene(camGo, scene);
                var go = new GameObject("app");
                SceneManager.MoveGameObjectToScene(go, scene);
                var app = go.AddComponent<Voxel2App>();
                var cat = AssetDatabase.LoadAssetAtPath<PackCatalogue>(Voxel2SceneBuilder.CataloguePath);
                app.Configure(cat, AssetDatabase.LoadAssetAtPath<Material>(Voxel2SceneBuilder.MaterialPath), cam);
                app.BuildWorld();
                var m = app.Mech;
                Assert.AreEqual(MechRig.Build.Obj, m.Active);
                Assert.IsTrue(m.ObjVisual.gameObject.activeSelf);
                Assert.IsTrue(Voxel2Ui.PartTogglesVisible(m.Active));
                app.SwapBuild();
                Assert.AreEqual(MechRig.Build.Fbx, m.Active);
                Assert.IsFalse(m.ObjVisual.gameObject.activeSelf);
                Assert.IsTrue(m.FbxVisual.gameObject.activeSelf);
                Assert.IsFalse(Voxel2Ui.PartTogglesVisible(m.Active));
                Assert.AreEqual("No clips in this FBX", Voxel2Ui.PickerNote(cat.mechFbxClips));
                m.Speed = 5f; app.SetMode(Voxel2Mode.Drive); app.SetMode(Voxel2Mode.Viewer);
                Assert.AreEqual(0f, m.Speed, "leaving Drive stops the mech");
                app.SwapBuild();
                Assert.AreEqual(MechRig.Build.Obj, m.Active);

                // City: toggling builds every planned piece once.
                Assert.IsFalse(app.CityOn);
                Assert.IsTrue(app.ToggleCity());
                Assert.AreEqual(CityPlan.Build().Count, app.CityPieceCount);
                Assert.IsFalse(app.ToggleCity());

                // Robot drive rig: Animator locomotion parameters follow the speed.
                int robotTarget = app.Targets.FindIndex(t => t.RobotIndex >= 0);
                app.Focus(robotTarget);
                app.SetMode(Voxel2Mode.Drive);
                Assert.AreNotSame(m, app.Driven);
                Assert.NotNull(app.Driven.Actor);
                for (int i = 0; i < 30; i++) app.Driven.Drive(new Vector2(0f, 1f), 0f, 0.016f);
                Assert.Greater(app.Driven.Speed, 0f, "the robot walks (Animator parameters are read only in Play)");
                app.SetMode(Voxel2Mode.Viewer);
                Assert.AreSame(m, app.Driven);
                Assert.IsTrue(m.gameObject.activeSelf);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); Cursor.lockState = CursorLockMode.None; }
        }
    }

    public class DriveMathTests
    {
        [Test] public void TurnRateIsCapped() { Assert.AreEqual(30f, DriveMath.StepHeading(0f, 170f, 120f, 0.25f), 1e-4f); }
        [Test] public void TurnTakesTheShortWay()
        {
            // 170 -> -170 is 20 degrees across the 180 line, so the step goes up.
            Assert.AreEqual(180f, DriveMath.StepHeading(170f, -170f, 10f, 1f), 1e-3f);
        }
        [Test] public void TurnLandsOnTarget() { Assert.AreEqual(20f, DriveMath.StepHeading(10f, 20f, 120f, 1f), 1e-4f); }
        [Test] public void TorsoIsClamped()
        {
            Assert.AreEqual(120f, DriveMath.ClampTorso(140f, 120f), 1e-4f);
            Assert.AreEqual(-120f, DriveMath.ClampTorso(-150f, 120f), 1e-4f);
            Assert.AreEqual(45f, DriveMath.ClampTorso(45f, 120f), 1e-4f);
        }
        [Test] public void ZeroInputGivesNoNaN()
        {
            Assert.AreEqual(0f, DriveMath.TargetSpeed(7f, 0f, 0f));
            Assert.AreEqual(0f, DriveMath.RampSpeed(0f, 0f, 10f, 14f, 0.016f));
            Assert.IsFalse(float.IsNaN(DriveMath.StepHeading(0f, float.NaN, 120f, 0.016f)));
            Assert.IsFalse(float.IsNaN(DriveMath.ClampTorso(float.NaN, 120f)));
            Assert.AreEqual(0f, DriveMath.RampSpeed(float.NaN, 0f, 10f, 14f, 0.016f));
        }
        [Test] public void SpeedRampsUpAndBrakesAtDifferentRates()
        {
            Assert.AreEqual(1f, DriveMath.RampSpeed(0f, 7f, 10f, 14f, 0.1f), 1e-4f);
            Assert.AreEqual(4.6f, DriveMath.RampSpeed(6f, 0f, 10f, 14f, 0.1f), 1e-4f);
            Assert.AreEqual(7f, DriveMath.RampSpeed(6.9f, 7f, 10f, 14f, 1f), 1e-4f);
        }
        [Test] public void TurnedAwayLegsSlowTheMech()
        {
            Assert.AreEqual(7f, DriveMath.TargetSpeed(7f, 1f, 0f), 1e-4f);
            Assert.AreEqual(7f * 0.2f, DriveMath.TargetSpeed(7f, 1f, 120f), 1e-4f);
        }
    }
}
