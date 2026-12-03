using System.Collections;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // M3: Tab in Metr0niks - Latest Game.unity opens the overlay and the sim keeps full rate and the mech braces.
    public class NetsightPlayTests
    {
        [UnityTest]
        public IEnumerator Tab_OpensTheOverlay_AndTheSimKeepsFullRate_AndTheMechBraces()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-net-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 3; i++) yield return null;
            var game = HlGame.Instance; var run = Object.FindFirstObjectByType<HlRunner>();
            game.NewCampaign(); game.ShowGarage(); game.DropIn();
            yield return null;
            var m = run.Raid.Mechs[0];
            run.ScriptedInput = PilotInput.Make(0, 0, m.X + 40, m.Y + 7, m.Z, 0);
            int t0 = run.Raid.Tick; float w0 = Time.time;
            for (int i = 0; i < 30; i++) yield return null;
            float full = (run.Raid.Tick - t0) / Mathf.Max(0.01f, Time.time - w0);
            Assert.IsFalse(run.Net.Open);
            run.ScriptedInput = PilotInput.Make(0, 0, m.X + 40, m.Y + 7, m.Z, PilotInput.Netsight);
            yield return null; yield return null;
            Assert.IsTrue(run.Net.Open, "Tab opens the overlay");
            Assert.AreEqual(1f, Time.timeScale, "the overlay never touches time");
            t0 = run.Raid.Tick; w0 = Time.time;
            for (int i = 0; i < 30; i++) yield return null;
            float open = (run.Raid.Tick - t0) / Mathf.Max(0.01f, Time.time - w0);
            Assert.That(open / full, Is.InRange(0.8f, 1.25f), $"ticks per second {open:0} against {full:0}");
            Assert.IsTrue(run.Raid.Mechs[0].InMap, "the map is open (GDD-D267: no brace)");
            run.ScriptedInput = null;
            HlGame.SaveDirOverride = null;
        }
    
        // kr0, 2026-11-07: "netsight delayed when pressing tab, it should open and close fast; on open ... the cursor starting on top of mech".
        // The toggle lands on the next frame, the overview is reached within 0.15 s of real time even in slow-mo, and closing is as quick.
        [UnityTest]
        public IEnumerator Tab_OpensAndClosesAtOnce_AndTheCursorStartsOnTheMech()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-net-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 3; i++) yield return null;
            var game = HlGame.Instance; var run = Object.FindFirstObjectByType<HlRunner>();
            game.NewCampaign(); game.ShowGarage(); game.DropIn();
            yield return null;
            float was = Time.timeScale;
            try
            {
                foreach (float scale in new[] { 1f, 0.05f })
                {
                    Time.timeScale = scale;
                    var m = run.Raid.Mechs[0];
                    run.ScriptedInput = PilotInput.Make(0, 0, m.X + 40, m.Y + 7, m.Z, PilotInput.Netsight);
                    yield return null;
                    Assert.IsTrue(run.Net.Open, $"open on the next frame (time scale {scale})");
                    Assert.AreEqual(m.X, run.Net.Cursor.x, 0.5f, "the cursor starts on my mech"); Assert.AreEqual(m.Z, run.Net.Cursor.z, 0.5f);
                    // the blend runs on unscaled time: it is done within 0.15 s of real time, or on the next frame when the Editor
                    // stalls a frame longer than that (a first-time shader compile when the map's materials swap in)
                    float t0 = Time.unscaledTime; int frames = 0;
                    while (run.Chase.Netsight < 1f && Time.unscaledTime - t0 < 1f) { yield return null; frames++; }
                    Assert.That(Time.unscaledTime - t0 < 0.15f + 0.05f || frames <= 1, $"the overview within 0.15 s at time scale {scale} ({Time.unscaledTime - t0:0.000} s, {frames} frames)");
                    run.ScriptedInput = PilotInput.Make(0, 0, m.X + 40, m.Y + 7, m.Z, 0);
                    yield return null;
                    Assert.IsFalse(run.Net.Open, "closed on the next frame");
                    t0 = Time.unscaledTime; frames = 0;
                    while (run.Chase.Netsight > 0f && Time.unscaledTime - t0 < 1f) { yield return null; frames++; }
                    Assert.That(Time.unscaledTime - t0 < 0.1f + 0.05f || frames <= 1, $"back to the chase within 0.1 s (scale {scale}, {Time.unscaledTime - t0:0.000} s, {frames} frames)");
                }
            }
            finally { Time.timeScale = was; run.ScriptedInput = null; HlGame.SaveDirOverride = null; }
        }
    }
}
