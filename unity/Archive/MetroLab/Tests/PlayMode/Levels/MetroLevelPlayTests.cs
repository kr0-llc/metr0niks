using System.Collections;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.MetroLab.GenBase;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Metr0niks.MetroLab.Levels.PlayTests
{
    // Slice 2 (TDD-D33): each level loads with no console error, the scene lands in Hardlight's level held still, swaps leave one
    // camera and one listener and nothing behind, the city keeps its settings. The runner fails any test that logs an error.
    [UnityPlatform(RuntimePlatform.WindowsEditor, RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor)]
    public class MetroLevelPlayTests
    {
        MetroLevelHost host;
        int errors; string firstError; bool expectFailure;

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) { errors++; if (firstError == null) firstError = msg; }
        }

        [UnitySetUp] public IEnumerator Load()
        {
            errors = 0; firstError = null; Application.logMessageReceived += OnLog;
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/MetroLab/Scenes/MetroLab.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield break;
#endif
            host = Object.FindFirstObjectByType<MetroLevelHost>();
            Assert.IsNotNull(host);
            yield return WaitReady(30f);   // Start loads Hardlight's level
        }

        [UnityTearDown] public IEnumerator Unload()
        {
            Application.logMessageReceived -= OnLog;
            if (expectFailure) { expectFailure = false; errors = 0; }   // that test provoked and expected the error
            NoErrors();   // every test of this fixture: no console error from any level
            if (host != null) Object.Destroy(host.gameObject);
            yield return null; yield return null;
        }

        IEnumerator WaitReady(float seconds)
        {
            float t0 = Time.realtimeSinceStartup;
            while (!host.Ready && Time.realtimeSinceStartup - t0 < seconds) yield return null;
            Assert.IsTrue(host.Ready, "the level is built: " + (host.Current != null ? host.Current.Name : "none"));
        }

        IEnumerator Swap(int level)
        {
            host.Load(level);
            yield return null;   // let the coroutine start
            yield return WaitReady(60f);
            Assert.AreEqual(level, host.Index);
            for (int i = 0; i < 10; i++) yield return null;
        }

        void NoErrors() => Assert.AreEqual(0, errors, "console errors: " + firstError);

        HlRunner Runner => ((HardlightLevel)host.Levels[MetroLevelHost.Hardlight]).Runner;

        [UnityTest] public IEnumerator Play_LandsInHardlightsLevel_Tick0_NoHud()
        {
            Assert.AreEqual(MetroLevelHost.Hardlight, host.Index);
            Assert.IsInstanceOf<HardlightLevel>(host.Current);
            var r = Runner;
            Assert.IsNotNull(r);
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(0, r.Raid.Tick, "the raid never steps");
            Assert.IsTrue(r.Paused); Assert.IsTrue(r.CameraFree);
            Assert.IsFalse(r.Hud.gameObject.activeInHierarchy, "no HUD");
            Assert.IsFalse(r.LoopMode, "no title, garage or save");
            Assert.AreEqual(0, r.Raid.Enemies.Count); Assert.AreEqual(0, r.Raid.Queue.Count); Assert.IsFalse(r.Raid.WavesOn);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
        }

        // Hardlight's district is one fixed layout (districtSeed HlTune.Seed in HlRunner.Restart), so this checks it on two builds:
        // the first, and a second after the level was left and loaded again.
        [UnityTest] public IEnumerator HardlightLevel_GridEqualsTheGenerators_OnTwoBuilds()
        {
            var want = Hardlight.Gen.RaidGen.Generate(HlTune.Seed).Grid;
            for (int build = 0; build < 2; build++)
            {
                if (build == 1) { yield return Swap(MetroLevelHost.Sandbox); yield return Swap(MetroLevelHost.Hardlight); }
                var got = Runner.Raid.District.Grid;
                Assert.AreEqual(want.W, got.W); Assert.AreEqual(want.D, got.D); Assert.AreEqual(want.H, got.H);
                int diff = 0; for (int i = 0; i < want.Cells.Length; i++) if (want.Cells[i] != got.Cells[i]) diff++;
                Assert.AreEqual(0, diff, $"build {build}: cells that differ from RaidGen.Generate({HlTune.Seed})");
                Assert.AreEqual(0, Runner.Raid.Tick);
            }
            NoErrors();
        }

        [UnityTest] public IEnumerator HardlightLevel_HasNoSeedKey_BecauseTheDistrictIsFixed()
        {
            var level = (HardlightLevel)host.Current;
            Assert.IsFalse(level.HasSeed);
            Assert.AreEqual(HlTune.Seed, level.Seed);
            level.SetSeed(99); yield return null;
            Assert.AreEqual(HlTune.Seed, level.Seed, "a seed key changes nothing");
        }

        [UnityTest] public IEnumerator HardlightLevel_Restart_HoldsStillAgain()
        {
            var level = (HardlightLevel)host.Current;
            level.Restart();
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(0, Runner.Raid.Tick);
            Assert.IsTrue(Runner.Paused); Assert.IsTrue(Runner.CameraFree);
            Assert.IsFalse(Runner.Hud.gameObject.activeInHierarchy);
            Assert.IsFalse(Runner.Raid.WavesOn);
            NoErrors();
        }

        [UnityTest] public IEnumerator Swap_ToEachLevel_LoadsWithNoError()
        {
            foreach (int level in new[] { MetroLevelHost.Sandbox, MetroLevelHost.City, MetroLevelHost.Hardlight })
            {
                yield return Swap(level);
                Assert.IsNotNull(host.Current.Cam, host.Current.Name);
                Assert.Greater(host.Current.Bounds.size.x, 100f, host.Current.Name + " has an extent");
            }
            NoErrors();
        }

        static List<string> RootNames()
        {
            var l = new List<string>(); foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects()) l.Add(go.name);
            l.Sort(); return l;
        }

        [UnityTest] public IEnumerator ThreeSwaps_LeaveOneCamera_OneListener_AndNoStrays()
        {
            var baseline = RootNames();
            foreach (int level in new[] { MetroLevelHost.Sandbox, MetroLevelHost.City, MetroLevelHost.Hardlight, MetroLevelHost.Sandbox })
            {
                yield return Swap(level);
                int cams = 0; foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude)) if (c.enabled) cams++;
                Assert.AreEqual(1, cams, "enabled cameras in " + host.Current.Name);
                int ears = 0; foreach (var a in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude)) if (a.enabled) ears++;
                Assert.AreEqual(1, ears, "listeners in " + host.Current.Name);
                Assert.AreEqual(level == MetroLevelHost.Hardlight ? 1 : 0, Object.FindObjectsByType<HlRunner>(FindObjectsInactive.Include).Length, "HlRunner");
                Assert.AreEqual(level == MetroLevelHost.City ? 1 : 0, Object.FindObjectsByType<MetroLabRunner>(FindObjectsInactive.Include).Length, "MetroLabRunner");
                CollectionAssert.AreEqual(baseline, RootNames(), "nothing of the level stands outside the host in " + host.Current.Name);
                int roots = 0; foreach (Transform t in host.transform) if (t.name.StartsWith("level ")) roots++;
                Assert.AreEqual(1, roots, "one level root");
            }
        }

        [UnityTest] public IEnumerator City_KeepsItsSettings_AcrossASwap()
        {
            yield return Swap(MetroLevelHost.City);
            var city = (CityLevel)host.Current;
            var s = MetroSettings.Default(9); s.Trams = 3; s.Rail = 0;
            city.Runner.Settings = s; city.Runner.Seed = 9; city.Runner.Regenerate();
            yield return Swap(MetroLevelHost.Hardlight);
            yield return Swap(MetroLevelHost.City);
            var back = ((CityLevel)host.Current).Runner;
            Assert.AreEqual(9, back.Seed); Assert.AreEqual(3, back.Settings.Trams); Assert.AreEqual(0, back.Settings.Rail);
            Assert.AreEqual(9, back.Plan.Settings.Seed, "the plan was built from them");
        }

        [UnityTest] public IEnumerator Marker_StandsOnTheGround_InEveryLevel()
        {
            foreach (int level in new[] { MetroLevelHost.Hardlight, MetroLevelHost.Sandbox, MetroLevelHost.City })
            {
                yield return Swap(level);
                var lv = host.Current; var cam = lv.Cam;
                lv.Shot(0);   // overview: every level's centre is below it
                var t = cam.transform; var b = lv.Bounds;
                cam.GetComponent<Metr0niks.MetroLab.MetroCamera>().LookFrom(new Vector3(b.center.x, 30, b.center.z - 30), new Vector3(b.center.x, 0, b.center.z + 10));   // the fly camera rewrites rotation from its own yaw and pitch
                host.DropMarker();
                yield return null; yield return null;
                Assert.IsTrue(host.Marker.activeSelf, lv.Name);
                Assert.IsTrue(lv.Ground(new Ray(t.position, t.forward), out var at), lv.Name + " ground");
                Assert.AreEqual(at.x, host.Marker.transform.position.x, .01f, lv.Name); Assert.AreEqual(at.z, host.Marker.transform.position.z, .01f, lv.Name);
                Assert.GreaterOrEqual(at.y, -1f); Assert.Less(at.y, 60f, lv.Name + " stands near the ground, not in the sky");
                host.HideMarker();
            }
        }

        [UnityTest] public IEnumerator SeedKeys_ChangeTheSeed_OnlyInTheCity()
        {
            Assert.IsFalse(host.Current.HasSeed, "Hardlight's district is fixed");
            yield return Swap(MetroLevelHost.City);
            var city = host.Current; int c0 = city.Seed;
            Assert.IsTrue(city.HasSeed);
            city.SetSeed(c0 + 1); yield return null;
            Assert.AreEqual(c0 + 1, city.Seed);
            yield return Swap(MetroLevelHost.Sandbox);
            Assert.IsFalse(host.Current.HasSeed);
            NoErrors();
        }

        // The dev console (backquote: restart, level N) calls HlRunner.Restart, which unpauses and builds a new raid with waves on.
        [UnityTest] public IEnumerator HardlightLevel_StaysStill_WhenTheRunnerIsRestartedFromOutside()
        {
            Runner.Restart();   // what the console's restart does
            Runner.Held = false;   // and what closing the console does (DevHost.Toggle)
            for (int i = 0; i < 10; i++) yield return null;
            var r = Runner;
            Assert.AreEqual(0, r.Raid.Tick, "no tick ran");
            Assert.IsTrue(r.Paused); Assert.IsTrue(r.CameraFree); Assert.IsFalse(r.Raid.WavesOn);
            Assert.AreEqual(0, r.Raid.Enemies.Count); Assert.AreEqual(0, r.Raid.Queue.Count);
            Assert.IsFalse(r.Hud.gameObject.activeInHierarchy, "HUD hidden");
            Assert.Greater(host.Current.Marks.Count, 0, "the new raid's marks were read");
        }

        static string Counts() => Resources.FindObjectsOfTypeAll<Mesh>().Length + " meshes, " + Resources.FindObjectsOfTypeAll<Material>().Length + " materials, " + Resources.FindObjectsOfTypeAll<UnityEngine.Rendering.VolumeProfile>().Length + " volume profiles";

        // Destroying a root frees GameObjects, not runtime meshes, materials or profiles: a round trip through every level must not grow them.
        [UnityTest] public IEnumerator Swaps_DoNotLeakAssets()
        {
            foreach (int level in new[] { MetroLevelHost.Sandbox, MetroLevelHost.City, MetroLevelHost.Hardlight, MetroLevelHost.Sandbox }) yield return Swap(level);   // warm-up: statics and caches fill once
            for (int i = 0; i < 20; i++) yield return null;
            string baseline = Counts();
            foreach (int level in new[] { MetroLevelHost.City, MetroLevelHost.Hardlight, MetroLevelHost.Sandbox, MetroLevelHost.City, MetroLevelHost.Sandbox })
                yield return Swap(level);
            for (int i = 0; i < 20; i++) yield return null;
            Assert.AreEqual(baseline, Counts(), "assets after the round trip, at the sandbox, equal those after the warm-up");
        }

        // A smoke test only: the race (MetroMesh.Build sharing static scratch) corrupts vertex positions, not counts. The guard against it is
        // MetroLevelTests.CityWorker_IsOneStaticTask.
        [UnityTest] public IEnumerator City_RebuiltInOneSwap_KeepsItsChunkCounts()
        {
            yield return Swap(MetroLevelHost.City);
            var run1 = ((CityLevel)host.Current).Runner; run1.Shot(4);
            yield return StableChunks(run1);
            int live1 = run1.LiveChunks, tris1 = run1.Triangles;
            Assert.Greater(live1, 0);
            host.Load(MetroLevelHost.Sandbox); host.Load(MetroLevelHost.City);   // latest wins: the city is rebuilt at once, while the old worker may still run
            yield return null;
            yield return WaitReady(60f);
            var run2 = ((CityLevel)host.Current).Runner; Assert.AreNotSame(run1, run2);
            run2.Shot(4);
            yield return StableChunks(run2);
            Assert.AreEqual(live1, run2.LiveChunks, "live chunks");
            Assert.AreEqual(tris1, run2.Triangles, "chunk triangles equal a clean build's");
        }

        IEnumerator StableChunks(Metr0niks.MetroLab.MetroLabRunner r)
        {
            int last = -1, same = 0; float t0 = Time.realtimeSinceStartup;
            while (same < 120 && Time.realtimeSinceStartup - t0 < 60f) { yield return null; same = r.LiveChunks == last && r.LiveChunks > 0 ? same + 1 : 0; last = r.LiveChunks; }
            Assert.Greater(same, 119, "the chunks settled");
        }

        // A build that throws must leave nothing of itself behind, and the next level must load normally.
        [UnityTest] public IEnumerator FailedBuild_LeavesNoRoot_AndTheNextLevelLoads()
        {
            var prefab = host.SandboxPrefab;
            host.SandboxPrefab = null;
            expectFailure = true;
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("SandboxPrefab"));
            host.Load(MetroLevelHost.Sandbox);
            yield return null;
            float t0 = Time.realtimeSinceStartup;
            while (host.Busy && Time.realtimeSinceStartup - t0 < 30f) yield return null;
            Assert.IsNull(host.Current, "the failed level is not current");
            Assert.IsTrue(host.SceneCamera.gameObject.activeSelf, "the scene camera is back on after the failure");
            for (int i = 0; i < 3; i++) yield return null;
            int roots = 0; foreach (Transform t in host.transform) if (t.name.StartsWith("level ")) roots++;
            Assert.AreEqual(0, roots, "the failed build's root is gone");
            host.SandboxPrefab = prefab;
            yield return Swap(MetroLevelHost.City);
            roots = 0; foreach (Transform t in host.transform) if (t.name.StartsWith("level ")) roots++;
            Assert.AreEqual(1, roots, "one level root");
            int cams = 0; foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude)) if (c.enabled) cams++;
            Assert.AreEqual(1, cams);
            Assert.AreEqual(0, Object.FindObjectsByType<HlRunner>(FindObjectsInactive.Include).Length, "no leftover Hardlight runner");
        }

        // GF-1, GF-6: M drops the marker where you point; it stays put while you fly, and it stays on through a swap, grounded on the new level.
        [UnityTest] public IEnumerator Marker_StaysWhereDropped_AndSurvivesASwap()
        {
            yield return Swap(MetroLevelHost.Sandbox);
            var lv = host.Current; var cam = lv.Cam; var t = cam.transform;
            var fly = cam.GetComponent<Metr0niks.MetroLab.MetroCamera>();
            fly.LookFrom(new Vector3(0, 25, -30), new Vector3(0, 0, 10));   // the ground is about 47 m along the ray: inside the 15 to 60 m window
            Assert.IsFalse(host.MarkerOn);
            host.DropMarker();
            yield return null;
            Assert.IsTrue(host.MarkerOn); Assert.IsTrue(host.Marker.activeSelf);
            var dropped = host.Marker.transform.position;
            Assert.IsTrue(lv.Ground(new Ray(t.position, t.forward), out var hit)); Assert.AreEqual(0f, Vector3.Distance(hit, dropped), .01f, "dropped at the ground hit");
            fly.LookFrom(new Vector3(120, 50, 90), new Vector3(60, 0, 20));   // fly away, look elsewhere
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(0f, Vector3.Distance(dropped, host.Marker.transform.position), 1e-4f, "it stays put while you fly");
            host.DropMarker();   // M again moves it; the ground is 100 m along this ray, past 60, so it lands 40 m ahead instead
            Assert.Greater(Vector3.Distance(dropped, host.Marker.transform.position), 1f, "M again moves it");
            var cp = t.position; var mp = host.Marker.transform.position;
            Assert.AreEqual(40f, Vector2.Distance(new Vector2(cp.x, cp.z), new Vector2(mp.x, mp.z)), 1.5f, "a hit past 60 m drops on the ground 40 m ahead");
            yield return Swap(MetroLevelHost.City);
            Assert.IsTrue(host.MarkerOn); Assert.IsTrue(host.Marker.activeSelf, "still on after the swap");
            var c = host.Marker.transform.position; var b = host.Current.Bounds;
            Assert.IsTrue(c.x >= 0 && c.x <= b.size.x && c.z >= 0 && c.z <= b.size.z, "re-grounded inside the city"); Assert.AreEqual(0f, c.y, .01f);
            yield return Swap(MetroLevelHost.Hardlight);
            Assert.IsTrue(host.Marker.activeSelf, "and on Hardlight's district");
            host.HideMarker();   // Shift+M
            yield return Swap(MetroLevelHost.Sandbox);
            Assert.IsFalse(host.MarkerOn); Assert.IsFalse(host.Marker.activeSelf, "hidden stays hidden through a swap");
        }

        // GF-4: a loading card is up for at least one rendered frame before the build starts (Hardlight's takes about 2.6 s).
        [UnityTest] public IEnumerator LoadingCard_IsRenderedBefore_TheBuild()
        {
            if (Application.isBatchMode) Assert.Ignore("a -batchmode run never sends Repaint, so no frame is rendered to count");
            yield return Swap(MetroLevelHost.Sandbox);
            host.Load(MetroLevelHost.Hardlight);
            yield return null;
            Assert.IsTrue(host.CardVisible, "the card is up as the swap starts");
            yield return WaitReady(60f);
            Assert.GreaterOrEqual(host.CardFramesAtBuild, 1, "at least one rendered frame showed the card before Hardlight built");
            Assert.IsFalse(host.CardVisible, "and it is gone when the level is ready");
        }

        [UnityTest] public IEnumerator Footer_NamesTheShots_OfEveryLevel()
        {
            foreach (int level in new[] { MetroLevelHost.Hardlight, MetroLevelHost.Sandbox, MetroLevelHost.City })
            {
                yield return Swap(level);
                StringAssert.Contains("1 overview", host.Current.Keys, host.Current.Name);
                StringAssert.Contains("5 ", host.Current.Keys, host.Current.Name);
            }
        }
    }
}
