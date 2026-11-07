using System.Collections;
using Metr0niks.MetroLab.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Metr0niks.MetroLab.PlayTests
{
    // The city level starts in Play with a live plan and streaming chunks, and logs no error (TDD-D32, D33). Since Slice 2 the
    // scene lands in Hardlight's level, so this picks the city first, as the plan says; the level loads are in Levels/.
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
            // Destroy the host (and with it the level, its runner, chunks and worker) before the next fixture.
            var host = Object.FindFirstObjectByType<MetroLevelHost>();
            if (host != null) Object.Destroy(host.gameObject);
            yield return null;
            yield return null;
        }

        [UnityTest] public IEnumerator Scene_Starts_PlanBuilt_ChunksLive()
        {
            var host = Object.FindFirstObjectByType<MetroLevelHost>();
            Assert.IsNotNull(host);
            host.Load(MetroLevelHost.City);   // the plan picks the city first
            float t0 = Time.realtimeSinceStartup;
            while (!host.Ready && Time.realtimeSinceStartup - t0 < 30f) yield return null;
            Assert.IsTrue(host.Ready, "the city level is built");
            var runner = ((CityLevel)host.Levels[MetroLevelHost.City]).Runner;
            Assert.IsNotNull(runner);
            runner.Shot(4);   // the opening shot is a skyline view from 760 m, where no street chunk is within the load radius
            t0 = Time.realtimeSinceStartup;   // chunks are cut on worker tasks and uploaded on the main thread
            while (runner.LiveChunks == 0 && Time.realtimeSinceStartup - t0 < 20f) yield return null;
            Assert.IsNotNull(runner.Plan, "plan built");
            Assert.Greater(runner.LiveChunks, 0, "live chunks");
            // No error or exception was logged: the test runner fails a test on any unexpected Error, Assert or Exception log.
        }
    }
}
