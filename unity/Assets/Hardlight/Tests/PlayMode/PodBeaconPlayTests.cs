using System.Collections;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // Pod markers (kr0, 2026-11-02) in the real scene: a beacon for each pod on the floor, the warning from two enemies
    // left on the final wave, and a fizzle plus "n pods lost" when the prompt despawns them.
    public class PodBeaconPlayTests
    {
        [UnityTest]
        public IEnumerator PodsGetBeacons_TheWarningStartsAtTwoLeft_AndALostPodFizzles()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-pod-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 3; i++) yield return null;
            var game = HlGame.Instance; var run = Object.FindFirstObjectByType<HlRunner>();
            game.NewCampaign(); game.ShowGarage(); game.DropIn();
            yield return null;
            var fx = run.FeelLayer.Pods;
            var raid = run.Raid;
            run.Paused = true;                                   // the test sets the scene by hand; the sim stands still
            raid.DevSetStage(RulesProfile.Default.Waves.Length); raid.Breather = 0;   // GDD-D228: the boss stage raid.Queue.Clear(); raid.Enemies.Clear(); raid.Pods.Clear();
            var m = raid.Mechs[0];
            for (int i = 0; i < 4; i++) raid.Spawn(0);
            raid.Pods.Add(new Pod { Id = 1, Type = PodType.Repair, X = m.X + 30, Y = m.Y, Z = m.Z, Landed = true });
            raid.Pods.Add(new Pod { Id = 2, Type = PodType.Overclock, X = m.X - 30, Y = m.Y, Z = m.Z + 10, Landed = true });
            run.Paused = false; run.ScriptedInput = PilotInput.Make(0, 0, m.X, m.Y, m.Z + 20, 0);
            yield return null; yield return null;
            Assert.AreEqual(2, fx.Live, "one beacon for each pod on the floor");
            Assert.IsFalse(fx.Warning, "four enemies left: no warning yet");
            Assert.AreEqual("", fx.Hud.LineText, "no bottom-centre pod status chip (desk aa9659f4)");

            raid.Enemies[0].Alive = false; raid.Enemies[1].Alive = false;
            yield return null; yield return null;
            Assert.IsTrue(fx.Warning, "two enemies left: the warning starts");

            // the prompt opens: pods are cleared by the sim, each beacon fizzles, the line says how many were lost
            foreach (var en in raid.Enemies) en.Alive = false;
            for (int i = 0; i < 30 && fx.Hud.LostShown == false; i++) yield return null;
            Assert.IsTrue(fx.Hud.LostShown, "the HUD says the pods were lost");
            Assert.AreEqual(0, raid.Pods.Count);
            Assert.AreEqual(2, fx.Live, "the beacons are still on screen, fizzling");
            float until = Time.realtimeSinceStartup + 3f;                // frames can be fast in a test: wait in real time
            while (fx.Live > 0 && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(0, fx.Live, "the fizzle ends and the beacons are pooled");
            run.ScriptedInput = null;
            HlGame.SaveDirOverride = null;
        }
    }
}
