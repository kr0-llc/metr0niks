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

        MetroLabRunner Runner()
        {
            foreach (var go in scene.GetRootGameObjects())
            {
                var r = go.GetComponentInChildren<MetroLabRunner>(true);
                if (r != null) return r;
            }
            return null;
        }

        [Test] public void Scene_Opens() => Assert.IsTrue(scene.isLoaded);

        [Test] public void Scene_HasOneRunner() => Assert.IsNotNull(Runner());

        [Test] public void Runner_HasItsInkVolume()
        {
            var runner = Runner();
            Assert.IsNotNull(runner, "the scene has no MetroLabRunner");
            var vol = new SerializedObject(runner).FindProperty("InkVolume").objectReferenceValue;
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
