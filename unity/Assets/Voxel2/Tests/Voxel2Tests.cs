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
        [OneTimeSetUp] public void Build() { cat = Voxel2SceneBuilder.BuildCatalogue(); }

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
        [Test] public void BuildSceneWritesTheSceneWithoutLoggedErrors()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) Assert.Inconclusive("An open scene has unsaved changes; save it and rerun.");
            var path = Voxel2SceneBuilder.Build();
            Assert.AreEqual(Voxel2SceneBuilder.ScenePath, path);
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(path));
            Assert.AreEqual(path, Voxel2SceneBuilder.Build(), "idempotent");
        }

        [Test] public void AppBuildsMechaAndSevenPlinthsOnAFreshScene()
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
                app.Configure(Voxel2SceneBuilder.BuildCatalogue(),
                    AssetDatabase.LoadAssetAtPath<Material>(Voxel2SceneBuilder.MaterialPath), cam);
                app.BuildWorld();
                Assert.IsTrue(app.Built);
                Assert.AreEqual(8, app.Targets.Count);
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
