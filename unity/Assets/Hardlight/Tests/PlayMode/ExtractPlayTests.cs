using System.Collections;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // GDD-D101 through real device input: E held for 2 s inside the extraction zone starts wave 5 (the Player moment hangs on that hold).
    public class ExtractPlayTests : InputTestFixture
    {
        Keyboard kb; HlGame game; HlRunner run;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Mouse>();
            kb = InputSystem.AddDevice<Keyboard>();
        }

        IEnumerator Load()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-extract-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/HardlightRaid.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 3; i++) yield return null;
            game = HlGame.Instance; run = Object.FindFirstObjectByType<HlRunner>();
            game.NewCampaign(); game.ShowGarage(); game.DropIn();
            for (int i = 0; i < 3; i++) yield return null;
        }

        static IEnumerator Ticks(Raid raid, int n)
        {
            int t0 = raid.Tick, guard = 0;
            while (raid.Tick < t0 + n && guard++ < 4000) yield return null;
        }

        [UnityTest]
        public IEnumerator HoldingE_InTheZone_StartsWave5()
        {
            yield return Load();
            var raid = run.Raid; raid.Dev.God = true; raid.Dev.Freeze = true;
            raid.DevJumpWave(4); raid.Queue.Clear(); raid.ClearEnemies();
            yield return Ticks(raid, 2);
            Assert.AreEqual(ExtractPhase.Approach, raid.Phase, "wave 4 is clear");
            raid.DevTeleport(raid.Mechs[0], raid.ExtractX, raid.ExtractZ);
            yield return Ticks(raid, 2);
            Assert.IsTrue(raid.InZone(raid.Mechs[0]));
            Press(kb.eKey);
            yield return Ticks(raid, 60);
            Assert.AreEqual(ExtractPhase.Approach, raid.Phase, "one second is not enough");
            Assert.Greater(raid.Mechs[0].ActivateT, 0.5f, "the hold is counting");
            yield return Ticks(raid, 70);
            Release(kb.eKey);
            Assert.AreEqual(ExtractPhase.Boss, raid.Phase, "two seconds of E started the boss");
            Assert.AreEqual(5, raid.Wave);
            HlGame.SaveDirOverride = null;
        }
    }
}
