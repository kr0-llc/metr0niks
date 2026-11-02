using System.Collections;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // M3: Tab in HardlightRaid.unity opens the overlay and the solo sim steps at a fifth.
    public class NetsightPlayTests
    {
        [UnityTest]
        public IEnumerator Tab_OpensTheOverlay_AndTheSimStepsAtAFifth()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-net-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/HardlightRaid.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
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
            Assert.AreEqual(HlTune.NetsightStep, run.StepRate, 1e-4f);
            t0 = run.Raid.Tick; w0 = Time.time;
            for (int i = 0; i < 30; i++) yield return null;
            float slow = (run.Raid.Tick - t0) / Mathf.Max(0.01f, Time.time - w0);
            Assert.That(slow / full, Is.InRange(0.1f, 0.35f), $"ticks per second {slow:0} against {full:0}");
            run.ScriptedInput = null;
            HlGame.SaveDirOverride = null;
        }
    }
}
