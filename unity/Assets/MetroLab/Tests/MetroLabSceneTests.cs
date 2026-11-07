using Metr0niks.MetroLab.Levels;
using Metr0niks.MetroLab.Rendering;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Metr0niks.MetroLab.Tests
{
    // The scene opens and its wiring holds after the move out of Legacy (TDD-D32). One rule per test.
    public class MetroLabSceneTests
    {
        const string ScenePath = "Assets/MetroLab/Scenes/MetroLab.unity";
        Scene scene;
        bool openedHere;

        [OneTimeSetUp] public void Open()
        {
            var already = SceneManager.GetSceneByPath(ScenePath);
            openedHere = !already.isLoaded;   // close it afterwards only if this fixture opened it
            scene = already.isLoaded ? already : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        }
        [OneTimeTearDown] public void Close() { if (openedHere && scene.IsValid()) EditorSceneManager.CloseScene(scene, true); }

        // Slice 2: the scene's one object is the level host; the city's runner is made under it when the city loads.
        MetroLevelHost Host()
        {
            foreach (var go in scene.GetRootGameObjects())
            {
                var h = go.GetComponentInChildren<MetroLevelHost>(true);
                if (h != null) return h;
            }
            return null;
        }

        [Test] public void Scene_Opens() => Assert.IsTrue(scene.isLoaded);

        [Test] public void Scene_HasOneLevelHost() => Assert.IsNotNull(Host());

        [Test] public void Scene_HasNoRunnerOfItsOwn_TheCityLevelMakesIt()
        {
            foreach (var go in scene.GetRootGameObjects())
                Assert.IsNull(go.GetComponentInChildren<MetroLabRunner>(true), "a runner in the scene would plan a city before a level is picked");
        }

        [Test] public void Host_HasTheSandboxPrefab()
        {
            var host = Host();
            Assert.IsNotNull(host, "the scene has no MetroLevelHost");
            var prefab = new SerializedObject(host).FindProperty("SandboxPrefab").objectReferenceValue;
            Assert.IsNotNull(prefab);
            Assert.AreEqual("Assets/MetroLab/Levels/FrameSandbox.prefab", AssetDatabase.GetAssetPath(prefab));
        }

        [Test] public void Host_HasItsInkVolume()
        {
            var host = Host();
            Assert.IsNotNull(host, "the scene has no MetroLevelHost");
            var vol = new SerializedObject(host).FindProperty("InkVolume").objectReferenceValue;
            Assert.IsNotNull(vol);
            Assert.IsTrue(AssetDatabase.GetAssetPath(vol).StartsWith("Assets/MetroLab/"), "InkVolume must be Metro Lab's own copy");
        }

        [Test] public void Scene_HasNoMissingScripts()
        {
            foreach (var go in scene.GetRootGameObjects())
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject), $"missing script on {t.name}");
        }
    }
}
