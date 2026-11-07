using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Metr0niks.MetroLab.PlayTests
{
    // The scene starts in Play with a live plan and streaming chunks, and logs no error (TDD-D32).
    [UnityPlatform(RuntimePlatform.WindowsEditor, RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor)]   // the scene is never in a build
    public class MetroLabStartPlayTests
    {
        [UnitySetUp] public IEnumerator Load()
        {
            // The scene is never in Build Settings (TDD-D32), so the Editor loads it by path.
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/MetroLab/Scenes/MetroLab.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield break;
#endif
        }

        [UnityTearDown] public IEnumerator Unload()
        {
            // Destroy the runner so its chunks and worker are gone before the next fixture.
            var runner = Object.FindFirstObjectByType<Metr0niks.MetroLab.MetroLabRunner>();
            if (runner != null) Object.Destroy(runner.gameObject);
            yield return null;
        }

        [UnityTest] public IEnumerator Scene_Starts_PlanBuilt_ChunksLive()
        {
            var runner = Object.FindFirstObjectByType<Metr0niks.MetroLab.MetroLabRunner>();
            Assert.IsNotNull(runner);
            runner.Shot(4);   // the opening shot is a skyline view from 760 m, where no street chunk is within the load radius
            float t0 = Time.realtimeSinceStartup;   // chunks are cut on worker tasks and uploaded on the main thread
            while (runner.LiveChunks == 0 && Time.realtimeSinceStartup - t0 < 20f) yield return null;
            Assert.IsNotNull(runner.Plan, "plan built");
            Assert.Greater(runner.LiveChunks, 0, "live chunks");
            // No error or exception was logged: the test runner fails a test on any unexpected Error, Assert or Exception log.
        }
    }
}
