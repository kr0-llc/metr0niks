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
        int errors; string firstError;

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
                t.position = new Vector3(b.center.x, 200, b.center.z - 150); t.rotation = Quaternion.Euler(60, 0, 0);
                host.Marker.SetActive(true);
                yield return null; yield return null;
                Assert.IsTrue(host.Marker.activeSelf, lv.Name);
                Assert.IsTrue(lv.Ground(new Ray(t.position, t.forward), out var at), lv.Name + " ground");
                Assert.AreEqual(at.x, host.Marker.transform.position.x, .01f, lv.Name); Assert.AreEqual(at.z, host.Marker.transform.position.z, .01f, lv.Name);
                Assert.GreaterOrEqual(at.y, -1f); Assert.Less(at.y, 60f, lv.Name + " stands near the ground, not in the sky");
                host.Marker.SetActive(false);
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
    }
}
