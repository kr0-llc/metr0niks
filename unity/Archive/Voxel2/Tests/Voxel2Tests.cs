using Object = UnityEngine.Object;
using Array = System.Array;
using System.Collections.Generic;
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
                Assert.IsFalse(app.DeluxeShown); Assert.IsFalse(app.Mech.gameObject.activeSelf, "the Deluxe mech starts hidden");
                Assert.AreEqual("Robot Mecha01", app.Targets[app.FocusIndex].Name, "starts on the animated Mecha01 robot");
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

    public class Voxel2PartsTests
    {
        static PackCatalogue cat;
        [OneTimeSetUp] public void Load() { cat = AssetDatabase.LoadAssetAtPath<PackCatalogue>(Voxel2SceneBuilder.CataloguePath); Assert.NotNull(cat); }

        [Test] public void CategoryCountsAndEveryModuleResolves()
        {
            Assert.AreEqual(98, cat.modules.Length);
            var counts = PartSockets.Categories.ToDictionary(c => c, c => cat.modules.Count(m => m.category == c));
            Assert.AreEqual(18, counts[PartCategory.Arm]); Assert.AreEqual(10, counts[PartCategory.Bag]);
            Assert.AreEqual(14, counts[PartCategory.Body]); Assert.AreEqual(8, counts[PartCategory.Head]);
            Assert.AreEqual(34, counts[PartCategory.Leg]); Assert.AreEqual(14, counts[PartCategory.Other]);
            foreach (var m in cat.modules)
            {
                Assert.NotNull(m.prefab, m.name); Assert.Greater(m.vertices, 0, m.name);
                Assert.IsTrue(PartSockets.TryParseCategory(m.name, out var c) && c == m.category, m.name);
                Assert.NotNull(m.prefab.GetComponentInChildren<MeshFilter>(), m.name);
            }
        }

        [Test] public void EveryRobotResolvesASocketForEveryCategoryAndSide()
        {
            foreach (var r in cat.robots)
            {
                var names = new HashSet<string>();
                foreach (var t in r.prefab.GetComponentsInChildren<Transform>(true)) names.Add(t.name);
                foreach (var c in PartSockets.Categories)
                    foreach (var side in new[] { PartSide.Left, PartSide.Right })
                        Assert.IsNotNull(PartSockets.Resolve(names, c, side), r.name + " " + c + " " + side);
            }
            var mixamo = new HashSet<string> { "Head", "Spine2", "LeftArm", "RightArm", "LeftUpLeg", "RightUpLeg", "Hips" };
            Assert.AreEqual("Head", PartSockets.Resolve(mixamo, PartCategory.Head, PartSide.None));
            Assert.AreEqual("LeftArm", PartSockets.Resolve(mixamo, PartCategory.Arm, PartSide.Left));
            Assert.AreEqual("RightUpLeg", PartSockets.Resolve(mixamo, PartCategory.Leg, PartSide.Right));
            Assert.AreEqual("Spine2", PartSockets.Resolve(mixamo, PartCategory.Bag, PartSide.None));
        }

        [Test] public void EveryRobotHasSeparableRenderers()
        {
            foreach (var r in cat.robots)
            {
                var names = r.prefab.GetComponentsInChildren<Renderer>(true).Select(x => x.name).ToArray();
                Assert.Greater(names.Length, 5, r.name);
                Assert.IsTrue(names.Any(n => PartSockets.MatchesCategory(n, PartCategory.Head)) || r.name == "QuadrupedTank", r.name + " head renderer");
            }
        }

        [Test] public void BuildModelPlaceClearResetAndSwapKeys()
        {
            var b = new PartBuild();
            b.Place("Head1", PartCategory.Head, PartSide.Left, true, "Head");
            Assert.AreEqual(PartSide.None, b.Placed[0].Side, "Head has no side");
            var arm = b.Place("Arm1", PartCategory.Arm, PartSide.Left, false, "LeftArm");
            Assert.AreEqual(2, b.Count);
            Assert.IsTrue(b.IsSwapped(PartCategory.Head, PartSide.None)); Assert.IsFalse(b.IsSwapped(PartCategory.Arm, PartSide.Left));
            Assert.IsTrue(b.Remove(arm)); Assert.AreEqual(1, b.Count);
            b.Reset(); Assert.AreEqual(0, b.Count);
            Assert.IsTrue(PartSockets.MatchesSide("L_Arm_Mesh", PartSide.Left)); Assert.IsFalse(PartSockets.MatchesSide("L_Arm_Mesh", PartSide.Right));
            Assert.IsTrue(PartSockets.MatchesSide("Arm1_R_Mesh", PartSide.Right)); Assert.IsTrue(PartSockets.MatchesSide("RF_Leg_1_Mesh", PartSide.Right));
            Assert.AreEqual(0, PartSockets.RendererTokens(PartCategory.Other).Length, "Other is Place only");
            Assert.Greater(PartSockets.FitScale(3.74f), PartSockets.FitScale(1.87f));
        }
    }

    public class Voxel2ThumbnailTests
    {
        static int Count<T>() where T : Object { return Resources.FindObjectsOfTypeAll<T>().Length; }
        static long Hash(Texture t)
        {
            var rt = (RenderTexture)t; var prev = RenderTexture.active;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            try
            {
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                long h = 17; foreach (var c in tex.GetPixels32()) h = h * 31 + c.r * 7 + c.g * 13 + c.b * 29;
                return h;
            }
            finally { RenderTexture.active = prev; Object.DestroyImmediate(tex); }
        }

        [Test] public void FramingIsScaleInvariantAndFitsTheBounds()
        {
            var a = ThumbFraming.Compute(30f, 90f, 45f); var b = ThumbFraming.Compute(300f, 900f, 450f);
            Assert.AreEqual(a.OrthoSize / 30f, b.OrthoSize / 300f, 1e-4f);
            Assert.AreEqual(a.Distance / 30f, b.Distance / 300f, 1e-4f);
            float radius = 0.5f * Mathf.Sqrt(30f * 30f + 90f * 90f + 45f * 45f);
            Assert.Greater(a.OrthoSize, radius, "the bounding sphere fits"); Assert.Greater(a.Distance, radius);
            Assert.Less(a.Near, a.Distance); Assert.Greater(a.Far, a.Distance); Assert.Greater(a.Near, 0f);
            Assert.AreEqual(1f, Mathf.Sqrt(a.DirX * a.DirX + a.DirY * a.DirY + a.DirZ * a.DirZ), 1e-4f);
            var z = ThumbFraming.Compute(0f, 0f, 0f);
            Assert.Greater(z.OrthoSize, 0f); Assert.IsFalse(float.IsNaN(z.Distance));
        }

        [Test] public void NinetyEightModulesGiveNinetyEightDistinctEntriesAndDisposeFreesThem()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Voxel2DriveFlowTests.Make(scene);
                var thumbs = app.Thumbs;
                int cams = Count<Camera>(), lights = Count<Light>(), rts = Count<RenderTexture>();
                Assert.AreEqual(0, app.Viewer.GetComponent<Camera>().cullingMask & (1 << PartThumbnails.ThumbLayer), "the scene camera ignores the thumbnail layer");
                foreach (var m in app.Catalogue.modules) Assert.IsNull(thumbs.Get(m.name, PartThumbnails.ForModule(app, m)), "queued, not rendered yet");
                Assert.AreEqual(98, thumbs.Pending);
                int pumped = thumbs.Pump(5);
                Assert.That(pumped, Is.InRange(1, 5), "a few per frame, inside the time budget");
                Assert.AreEqual(cams, Count<Camera>(), "no thumbnail camera is left behind");
                Assert.AreEqual(lights, Count<Light>(), "no thumbnail light is left behind");
                while (thumbs.Pending > 0) thumbs.Pump(20, 1e9);
                Assert.AreEqual(98, thumbs.CacheCount);
                var seen = new HashSet<Texture>();
                foreach (var m in app.Catalogue.modules)
                {
                    var t = thumbs.Get(m.name, PartThumbnails.ForModule(app, m));
                    Assert.NotNull(t, m.name); Assert.IsTrue(seen.Add(t), "distinct texture for " + m.name);
                }
                Assert.AreEqual(98, seen.Count);
                Assert.AreEqual(rts + 98, Count<RenderTexture>());
                Assert.AreNotEqual(Hash(thumbs.Get("Head1", null)), Hash(thumbs.Get("Head3", null)), "different parts look different");
                Assert.AreEqual(cams, Count<Camera>()); Assert.AreEqual(lights, Count<Light>());
                thumbs.Dispose();
                Assert.AreEqual(0, thumbs.CacheCount);
                Assert.AreEqual(rts, Count<RenderTexture>(), "Dispose frees every RenderTexture");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test] public void LeavingTheCatalogueFreesThumbnailsAndZipPartsRender()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Voxel2DriveFlowTests.Make(scene);
                var p = app.Catalogue.extras.parts.First(x => x.mesh != null);
                app.Thumbs.Get("zip:" + p.name, PartThumbnails.ForPart(app, p));
                app.SetCatalogue(true);
                app.Thumbs.Get("Arm1", PartThumbnails.ForModule(app, app.Catalogue.modules[0]));
                app.Thumbs.Pump(10, 1e9);
                Assert.AreEqual(2, app.Thumbs.CacheCount);
                app.SetCatalogue(false);
                Assert.AreEqual(0, app.Thumbs.CacheCount, "freed on leaving the catalogue");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }

    public class Voxel2PartsFlowTests
    {
        static ModuleEntry Mod(Voxel2App app, string name) { return app.Catalogue.modules.First(m => m.name == name); }
        static int Enabled(RobotBuilder b) { return b.GetComponentsInChildren<Renderer>(true).Count(r => r.enabled); }

        [Test] public void PlaceSwapRestoreRemoveAndClearOnMecha01()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Voxel2DriveFlowTests.Make(scene);
                var b = app.FocusedBuilder;
                Assert.NotNull(b); Assert.AreEqual("Robot Mecha01", app.Targets[app.FocusIndex].Name);
                int rendererCount = b.GetComponentsInChildren<Renderer>(true).Length;
                int enabled0 = Enabled(b);
                app.SelectModule(Mod(app, "Head2"));
                var head = app.PlaceSelected(true);
                Assert.NotNull(head); Assert.AreEqual("Head", head.Entry.Bone);
                Assert.IsFalse(b.GetComponentsInChildren<Renderer>(true).First(r => r.name == "Head_Mesh").enabled, "Swap hides the robot's own head");
                Assert.IsTrue(head.Go.GetComponentInChildren<Renderer>().enabled, "the module itself stays visible");
                Assert.IsTrue(head.Go.transform.IsChildOf(head.Bone), "parented to the bone");
                app.SelectModule(Mod(app, "Bag3"));
                var bag = app.PlaceSelected(false);
                Assert.AreEqual("Spine2", bag.Entry.Bone);
                app.SelectModule(Mod(app, "Arm4")); app.CatSide = PartSide.Right;
                var arm = app.PlaceSelected(true);
                Assert.AreEqual("RightArm", arm.Entry.Bone);
                var hiddenArms = b.GetComponentsInChildren<Renderer>(true).Where(r => !r.enabled).Select(r => r.name).ToArray();
                CollectionAssert.Contains(hiddenArms, "Arm1_R_Mesh"); CollectionAssert.DoesNotContain(hiddenArms, "Arm1_L_Mesh");
                app.SelectModule(Mod(app, "Other1"));
                Assert.IsFalse(b.CanSwap(PartCategory.Other));
                var other = app.PlaceSelected(true);
                Assert.IsFalse(other.Entry.Swapped, "Other is Place only");
                Assert.AreEqual(4, b.Parts.Count);
                Assert.IsTrue(b.Restore(PartCategory.Arm, PartSide.Right));
                Assert.AreEqual(3, b.Parts.Count);
                Assert.IsTrue(b.GetComponentsInChildren<Renderer>(true).First(r => r.name == "Arm1_R_Mesh").enabled, "Restore brings the original back");
                Assert.IsTrue(b.Remove(bag)); Assert.AreEqual(2, b.Parts.Count);
                b.Nudge(head, new Vector3(0f, 0.05f, 0f), 15f, 1.1f);
                b.Clear();
                Assert.AreEqual(0, b.Parts.Count); Assert.AreEqual(0, b.Model.Count);
                Assert.AreEqual(rendererCount, b.GetComponentsInChildren<Renderer>(true).Length, "no leftover modules");
                Assert.AreEqual(enabled0, Enabled(b), "every original renderer is back");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test] public void ChangingRobotResetsTheBuildOnTheOneYouLeave()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Voxel2DriveFlowTests.Make(scene);
                var b = app.FocusedBuilder;
                int rendererCount = b.GetComponentsInChildren<Renderer>(true).Length, enabled0 = Enabled(b);
                foreach (var n in new[] { "Head1", "Bag1", "Body2", "Other3" }) { app.SelectModule(Mod(app, n)); app.PlaceSelected(true); }
                app.SelectModule(Mod(app, "Leg5")); app.CatSide = PartSide.Left; app.PlaceSelected(true);
                app.SelectModule(Mod(app, "Arm2")); app.CatSide = PartSide.Right; app.PlaceSelected(true);
                Assert.AreEqual(6, b.Parts.Count);
                app.Step(1);   // [ ] to another robot
                Assert.AreNotSame(b, app.FocusedBuilder);
                Assert.AreEqual(0, b.Parts.Count, "the robot we left was reset");
                Assert.AreEqual(rendererCount, b.GetComponentsInChildren<Renderer>(true).Length, "Mecha01 renderer count is right after Reset");
                Assert.AreEqual(enabled0, Enabled(b), "and every swapped renderer is back");
                Assert.AreEqual(0, app.FocusedBuilder.Parts.Count);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test] public void CatalogueModeKeepsTheFocusAndBuildAndShowsTheModuleAlone()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Voxel2DriveFlowTests.Make(scene);
                var b = app.FocusedBuilder; int focus = app.FocusIndex;
                app.SelectModule(Mod(app, "Head3")); app.PlaceSelected(true);
                app.SetCatalogue(true);
                Assert.AreEqual(Voxel2Mode.Catalogue, app.Mode);
                Assert.IsNull(app.PlaceSelected(false), "placing needs the robot in view");
                app.SelectModule(Mod(app, "Arm5"));
                StringAssert.Contains("Arm5", app.CatInfo); StringAssert.Contains("vertices", app.CatInfo);
                app.SetMode(Voxel2Mode.Drive);
                Assert.AreEqual(Voxel2Mode.Catalogue, app.Mode, "Tab does nothing in the catalogue");
                app.SetCatalogue(false);
                Assert.AreEqual(Voxel2Mode.Viewer, app.Mode); Assert.AreEqual(focus, app.FocusIndex);
                Assert.AreEqual(1, b.Parts.Count, "the build is untouched");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test] public void DrivingARobotWithPartsKeepsThemOnTheDriveCopy()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Voxel2DriveFlowTests.Make(scene);
                var b = app.FocusedBuilder;
                app.SelectModule(Mod(app, "Head2")); app.PlaceSelected(true);
                app.SelectModule(Mod(app, "Bag3")); app.PlaceSelected(false);
                app.SetMode(Voxel2Mode.Drive);
                var copy = app.Driven.Builder;
                Assert.AreEqual(2, copy.Parts.Count, "parts come along");
                Assert.IsTrue(copy.Parts[0].Go.transform.IsChildOf(copy.Parts[0].Bone));
                Assert.IsFalse(copy.GetComponentsInChildren<Renderer>(true).First(r => r.name == "Head_Mesh").enabled);
                for (int i = 0; i < 20; i++) app.StepDrive(new DriveInput { MoveY = 1f }, 0f, 0f, 0.016f);
                app.SetMode(Voxel2Mode.Viewer);
                Assert.AreEqual(2, b.Parts.Count, "leaving Drive keeps the build on the robot");
                Assert.AreEqual(0, copy.Parts.Count, "the drive copy is cleared");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); Cursor.lockState = CursorLockMode.None; }
        }
    }

    public class DriveControlsTests
    {
        [Test] public void MovementIsRelativeToTheCamera()
        {
            DriveMath.CameraRelative(0f, 0f, 1f, out var x, out var z);
            Assert.AreEqual(0f, x, 1e-4f); Assert.AreEqual(1f, z, 1e-4f);
            DriveMath.CameraRelative(90f, 0f, 1f, out x, out z);   // camera looks along +X: W goes +X
            Assert.AreEqual(1f, x, 1e-4f); Assert.AreEqual(0f, z, 1e-4f);
            DriveMath.CameraRelative(90f, 1f, 0f, out x, out z);   // D is the camera's right, -Z
            Assert.AreEqual(0f, x, 1e-4f); Assert.AreEqual(-1f, z, 1e-4f);
            DriveMath.CameraRelative(30f, 1f, 1f, out x, out z);
            Assert.AreEqual(1f, Mathf.Sqrt(x * x + z * z), 1e-4f, "diagonals are not faster");
            DriveMath.CameraRelative(0f, 0f, 0f, out x, out z);
            Assert.AreEqual(0f, x); Assert.AreEqual(0f, z);
        }

        [Test] public void SprintAddsTheRunBonusScaledByHeight()
        {
            Assert.AreEqual(4f, DriveTuning.WalkSpeed(1.8f, false), 1e-4f);
            Assert.AreEqual(12f, DriveTuning.WalkSpeed(1.8f, true), 1e-4f);
            Assert.AreEqual(8f, DriveTuning.WalkSpeed(6.5f, false), 1e-4f, "tall units cap at 2x");
            Assert.AreEqual(4f * 0.65f, DriveTuning.WalkSpeed(1.17f, false), 1e-3f);
            Assert.AreEqual(1.5f, DriveTuning.SprintWalkSpeed); Assert.AreEqual(1f, DriveTuning.RestWalkSpeed);
        }

        [Test] public void JumpOnlyWhenGroundedAndReachesTheApex()
        {
            var b = new JumpBody();
            float v = DriveTuning.JumpVelocity, g = DriveTuning.Gravity;
            Assert.IsTrue(b.Jump(v));
            Assert.IsFalse(b.Jump(v), "no double jump in the air");
            float apex = 0f;
            for (int i = 0; i < 1000 && !b.Grounded; i++) { b.Step(0.002f, g); apex = Mathf.Max(apex, b.Y); }
            Assert.AreEqual(v * v / (2f * g), apex, 0.02f);
            Assert.IsTrue(b.Grounded); Assert.AreEqual(0f, b.Y);
            Assert.IsTrue(b.Jump(v), "can jump again after landing");
            Assert.AreEqual(1.27f, DriveTuning.JumpApex(1.8f), 0.01f);
        }

        [Test] public void MapperBlocksJumpInTheAirAndWhileLocked()
        {
            var inp = new DriveInput { MoveY = 1f, JumpPressed = true, AttackPressed = true, Sprint = true };
            Assert.IsTrue(DriveMapper.Map(inp, true, ActionState.Free, new int[0]).Jump);
            Assert.IsFalse(DriveMapper.Map(inp, false, ActionState.Free, new int[0]).Jump);
            var locked = DriveMapper.Map(inp, true, ActionState.Locked, new int[0]);
            Assert.IsFalse(locked.Moving); Assert.IsFalse(locked.Jump); Assert.IsFalse(locked.Attack);
            var free = DriveMapper.Map(inp, true, ActionState.Free, new int[0]);
            Assert.IsTrue(free.Moving); Assert.IsTrue(free.Sprint); Assert.IsTrue(free.Attack);
            Assert.IsFalse(DriveMapper.Map(new DriveInput { Sprint = true }, true, ActionState.Free, new int[0]).Sprint, "sprint needs movement");
        }

        [Test] public void TurnTowardMovementConverges()
        {
            float yaw = 0f;
            for (int i = 0; i < 120; i++) yaw = DriveMath.TurnToward(yaw, 170f, DriveTuning.RotationSpeed, 0.016f);
            Assert.AreEqual(170f, yaw, 0.5f);
            yaw = 170f;
            for (int i = 0; i < 120; i++) yaw = DriveMath.TurnToward(yaw, -170f, DriveTuning.RotationSpeed, 0.016f);
            Assert.AreEqual(190f, yaw < 0f ? yaw + 360f : yaw, 0.5f, "turns across the 180 line the short way");
            Assert.AreEqual(5f, DriveMath.TurnToward(5f, float.NaN, 10f, 0.016f));
        }

        [Test] public void ClipKeysFollowTheCanonicalOrderForRobotsWithAndWithoutWalkRunJump()
        {
            var tank = new[] { "Attack", "Death", "Hit", "Idle", "Jump", "Walk" };           // QuadrupedTank
            CollectionAssert.AreEqual(new[] { "Idle", "Walk", "Attack", "Hit", "Death", "Jump" },
                ClipLayout.Order(tank).Select(i => tank[i]).ToArray());
            var mecha = new[] { "Attack", "Death", "Hit", "Idle", "Run" };                   // Mecha01 robot: Run, no Walk, no Jump
            CollectionAssert.AreEqual(new[] { "Idle", "Run", "Attack", "Hit", "Death" }, ClipLayout.Order(mecha).Select(i => mecha[i]).ToArray());
            Assert.AreEqual(4, ClipLayout.Find(tank, "Jump")); Assert.AreEqual(-1, ClipLayout.Find(mecha, "Jump"));
            var order = ClipLayout.Order(mecha);
            Assert.AreEqual(Array.IndexOf(mecha, "Idle"), DriveMapper.Map(new DriveInput { ClipKey = 1 }, true, ActionState.Free, order).ClipIndex);
            Assert.AreEqual(-1, DriveMapper.Map(new DriveInput { ClipKey = 6 }, true, ActionState.Free, order).ClipIndex, "key past the list");
            Assert.AreEqual(0, ClipLayout.Order(new string[0]).Length);
        }

        [Test] public void DeathHoldsUntilReset()
        {
            var s = new OneShot();
            s.Start(2, 1f, false, true);
            Assert.AreEqual(ActionState.Dead, s.State);
            for (int i = 0; i < 30; i++) s.Tick(0.1f);
            Assert.IsTrue(s.Held); Assert.AreEqual(1f, s.Time); Assert.AreEqual(ActionState.Dead, s.State);
            var dead = DriveMapper.Map(new DriveInput { MoveY = 1f, ClipKey = 1, ResetPressed = true }, true, ActionState.Dead, new[] { 0 });
            Assert.IsFalse(dead.Moving); Assert.AreEqual(-1, dead.ClipIndex); Assert.IsTrue(dead.Reset, "only R works while dead");
            s.Reset();
            Assert.AreEqual(ActionState.Free, s.State); Assert.IsFalse(s.Held);
        }

        [Test] public void AttackLocksMovementForTheClipThenFrees()
        {
            var s = new OneShot();
            s.Start(1, 0.5f, true, false);
            Assert.AreEqual(ActionState.Locked, s.State);
            s.Tick(0.3f); Assert.AreEqual(ActionState.Locked, s.State);
            s.Tick(0.3f); Assert.AreEqual(ActionState.Free, s.State);
            s.Start(0, 1f, false, false);
            Assert.AreEqual(ActionState.Free, s.State, "Idle, Walk, Run and Jump do not lock");
        }

        [Test] public void EscReleasesAndRegrabsTheCursor()
        {
            var esc = DriveMapper.Map(new DriveInput { EscPressed = true }, true, ActionState.Free, new int[0]);
            Assert.IsFalse(DriveMapper.NextCursorLocked(true, esc));
            Assert.IsTrue(DriveMapper.NextCursorLocked(false, esc));
            Assert.IsTrue(DriveMapper.NextCursorLocked(true, default(DriveIntent)));
        }

        [Test] public void HelpPanelMentionsTheJumpFallbackAndNoClips()
        {
            StringAssert.Contains("no Jump clip", string.Join("\n", ControlsHelp.Lines(DriveScheme.ThirdPerson, true, false)));
            StringAssert.Contains("Jump clip", string.Join("\n", ControlsHelp.Lines(DriveScheme.TwinStick, true, true)));
            StringAssert.Contains("no animation clips", string.Join("\n", ControlsHelp.Lines(DriveScheme.ThirdPerson, false, false)));
        }
    }

    public class Voxel2DriveFlowTests
    {
        internal static Voxel2App Make(UnityEngine.SceneManagement.Scene scene)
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

        [Test] public void TabFromAPlinthDrivesTheNearestRobotAndSaysSo()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Make(scene);
                app.Focus(1);   // Dictators, far left
                app.SetMode(Voxel2Mode.Drive);
                Assert.AreNotSame(app.Mech, app.Driven);
                Assert.NotNull(app.Driven.Actor);
                Assert.AreEqual("Robot Arachnodroid", app.Targets[app.FocusIndex].Name);
                StringAssert.Contains("no rig", app.Note);
                Assert.IsFalse(app.Mech.gameObject.activeSelf, "never the Deluxe");
                app.SetMode(Voxel2Mode.Viewer);
                Assert.AreEqual("", app.Note);
                Assert.IsTrue(app.Targets[app.FocusIndex].Actor.gameObject.activeSelf, "viewer copy is back");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); Cursor.lockState = CursorLockMode.None; }
        }

        [Test] public void DeluxeToggleFocusAndStepping()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Make(scene);
                int start = app.FocusIndex;
                for (int i = 0; i < app.Targets.Count * 2; i++) { app.Step(1); Assert.AreNotEqual(0, app.FocusIndex, "[ ] skips the hidden Deluxe"); }
                app.SetDeluxe(true);
                Assert.AreEqual(0, app.FocusIndex);
                Assert.IsTrue(app.Mech.gameObject.activeSelf);
                app.SetMode(Voxel2Mode.Drive);
                Assert.AreSame(app.Mech, app.Driven, "a shown and focused Deluxe can be driven");
                StringAssert.Contains("no animation clips", app.Note);
                app.SetMode(Voxel2Mode.Viewer);
                app.SetDeluxe(false);
                Assert.IsFalse(app.Mech.gameObject.activeSelf);
                Assert.AreNotEqual(0, app.FocusIndex, "hiding it moves the focus to a robot");
                Assert.IsFalse(Voxel2Ui.DeluxePanelVisible(false, 0), "parts and M need the Deluxe shown");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); Cursor.lockState = CursorLockMode.None; }
        }

        [Test] public void MIsIgnoredWhileDrivingAndEscResetsTheMech()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Make(scene);
                app.SetDeluxe(true);
                app.SetMode(Voxel2Mode.Drive);
                Assert.AreSame(app.Mech, app.Driven);
                var before = app.Mech.Active;
                app.SwapBuild();
                Assert.AreEqual(before, app.Mech.Active, "M does nothing in Drive");
                for (int i = 0; i < 30; i++) app.Driven.Drive(new Vector2(0f, 1f), 20f, 0.016f);
                Assert.Greater((app.Mech.transform.position - Voxel2App.DeluxeHome).magnitude, 0.5f);
                app.SetMode(Voxel2Mode.Viewer);
                Assert.AreEqual(Voxel2App.DeluxeHome, app.Mech.transform.position);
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

        [Test] public void ThirdPersonMovesRelativeToTheCameraSprintsAndJumps()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Make(scene);
                app.Focus(app.Targets.FindIndex(t => t.RobotIndex >= 0));
                app.SetMode(Voxel2Mode.Drive);
                Assert.AreEqual(DriveScheme.ThirdPerson, app.Scheme, "default scheme");
                var rig = app.Driven;
                app.Chase.Yaw = 90f;   // camera looks along +X
                for (int i = 0; i < 60; i++) app.StepDrive(new DriveInput { MoveY = 1f, Sprint = true }, 0f, 0f, 0.016f);
                Assert.Greater(rig.transform.position.x - rig.Home.x, 2f);
                Assert.AreEqual(rig.Home.z, rig.transform.position.z, 0.01f);
                Assert.AreEqual(DriveTuning.SprintWalkSpeed, rig.Actor.SpeedRequested, "WalkSpeed while sprinting");
                Assert.IsTrue(rig.Actor.WalkRequested);
                app.StepDrive(new DriveInput { JumpPressed = true }, 0f, 0f, 0.016f);
                Assert.Greater(rig.Body.Y, 0f);
                app.StepDrive(new DriveInput { JumpPressed = true }, 0f, 0f, 0.016f);   // in the air: ignored
                float apex = 0f;
                for (int i = 0; i < 300 && !rig.Body.Grounded; i++) { app.StepDrive(default(DriveInput), 0f, 0f, 0.01f); apex = Mathf.Max(apex, rig.Body.Y); }
                Assert.AreEqual(DriveTuning.JumpApex(rig.Height), apex, 0.1f);
                Assert.IsTrue(rig.Body.Grounded);
                app.StepDrive(new DriveInput { MoveY = 0f }, 0f, 0f, 0.016f);
                app.SetScheme(DriveScheme.TwinStick);
                Assert.IsFalse(app.Chase.Orbit);
                app.SetMode(Voxel2Mode.Viewer);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); Cursor.lockState = CursorLockMode.None; }
        }

        [Test] public void NumberKeysPlayClipsDeathHoldsAndRResets()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Make(scene);
                app.Focus(app.Targets.FindIndex(t => t.RobotIndex >= 0));
                app.SetMode(Voxel2Mode.Drive);
                var actor = app.Driven.Actor;
                var names = actor.ClipNames;
                int deathKey = Array.IndexOf(actor.ClipOrder, Array.IndexOf(names, "Death")) + 1;
                Assert.Greater(deathKey, 0);
                app.StepDrive(new DriveInput { ClipKey = deathKey }, 0f, 0f, 0.016f);
                Assert.AreEqual(ActionState.Dead, actor.State);
                var p = app.Driven.transform.position;
                app.StepDrive(new DriveInput { MoveY = 1f, ClipKey = 1, JumpPressed = true, AttackPressed = true }, 0f, 0f, 0.016f);
                Assert.AreEqual(p.x, app.Driven.transform.position.x, 0.2f, "a dead unit stays put");
                Assert.AreEqual(ActionState.Dead, actor.State, "other keys do nothing");
                for (int i = 0; i < 200; i++) actor.Tick(0.1f);
                Assert.IsTrue(actor.Shot.Held, "Death holds its last frame");
                app.StepDrive(new DriveInput { ResetPressed = true }, 0f, 0f, 0.016f);
                Assert.AreEqual(ActionState.Free, actor.State);
                Assert.IsFalse(actor.ClipMode);
                // Attack pauses movement for its clip.
                app.StepDrive(new DriveInput { AttackPressed = true }, 0f, 0f, 0.016f);
                Assert.AreEqual(ActionState.Locked, actor.State);
                for (int i = 0; i < 100; i++) actor.Tick(0.1f);
                Assert.AreEqual(ActionState.Free, actor.State);
                app.SetMode(Voxel2Mode.Viewer);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); Cursor.lockState = CursorLockMode.None; }
        }

        [Test] public void EscTogglesTheCursorWithoutLeavingDrive()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var app = Make(scene);
                app.SetMode(Voxel2Mode.Drive);
                Assert.IsTrue(app.CursorLocked);
                app.StepDrive(new DriveInput { EscPressed = true }, 0f, 0f, 0.016f);
                Assert.IsFalse(app.CursorLocked); Assert.AreEqual(Voxel2Mode.Drive, app.Mode);
                app.StepDrive(new DriveInput { EscPressed = true }, 0f, 0f, 0.016f);
                Assert.IsTrue(app.CursorLocked);
                app.SetMode(Voxel2Mode.Viewer);
                Assert.IsFalse(app.CursorLocked);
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
                app.SwapBuild();
                Assert.AreEqual(MechRig.Build.Obj, m.Active, "M does nothing while the Deluxe is hidden");
                app.SetDeluxe(true);
                Assert.IsTrue(m.gameObject.activeSelf); Assert.AreEqual(0, app.FocusIndex);
                Assert.IsTrue(Voxel2Ui.DeluxePanelVisible(true, 0));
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
