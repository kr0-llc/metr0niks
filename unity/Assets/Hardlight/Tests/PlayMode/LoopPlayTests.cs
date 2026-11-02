using System.Collections;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The M2 loop in the real scene: title, garage, buy, drop in, a scripted extract, the report, back to the garage;
    // pause; abandon. The save goes to a temp folder, never kr0's file.
    public class LoopPlayTests
    {
        HlRunner run; HlGame game;

        IEnumerator Load()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/HardlightRaid.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
            run = Object.FindFirstObjectByType<HlRunner>();
            game = HlGame.Instance;
            Assert.NotNull(game, "the scene runs the loop");
        }

        [TearDown] public void After() { HlGame.SaveDirOverride = null; }

        [UnityTest]
        public IEnumerator TitleGarageBuyDropInExtractReport_BankAndLevel2Show()
        {
            yield return Load();
            Assert.AreEqual(Phase.Title, game.Phase);
            game.NewCampaign(); game.Campaign.Save.Bank = 60; game.ShowGarage();
            Assert.AreEqual(Phase.Garage, game.Phase);
            Assert.IsNull(game.Campaign.Buy("magnet"));
            int bankAfterBuy = game.Campaign.Save.Bank;
            game.DropIn();
            Assert.AreEqual(Phase.Raid, game.Phase);
            Assert.IsTrue(game.Campaign.Save.InRaid);
            yield return null;
            var r = run.Raid; r.Mechs[0].Scrap = 30; r.Enemies.Clear(); r.Queue.Clear(); r.Wave = RulesProfile.Default.Waves.Length; r.Breather = 0;
            run.StepTicks(1);
            Assert.IsTrue(r.Choosing);
            var m = r.Mechs[0];
            run.ScriptedInput = PilotInput.Make(0, 0, m.X + 40, m.Y + 7, m.Z, PilotInput.Extract);
            run.StepTicks(1); run.ScriptedInput = null;
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.AreEqual(bankAfterBuy + 30, game.Campaign.Save.Bank);
            Assert.AreEqual(2, game.Campaign.Save.Level);
            float t = 0; while (game.Phase != Phase.Report && t < 5) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(Phase.Report, game.Phase);
            game.ShowGarage();
            Assert.AreEqual(Phase.Garage, game.Phase);
            Assert.AreEqual(2, game.Campaign.Save.Level);
        }

        [UnityTest]
        public IEnumerator Pause_StopsTheSimTicks()
        {
            yield return Load();
            game.NewCampaign(); game.ShowGarage(); game.DropIn();
            for (int i = 0; i < 10; i++) yield return null;
            game.SetPaused(true);
            int tick = run.Raid.Tick;
            for (int i = 0; i < 20; i++) yield return null;
            Assert.AreEqual(tick, run.Raid.Tick);
            game.SetPaused(false);
        }

        [UnityTest]
        public IEnumerator Abandon_MidRaid_IsADeath()
        {
            yield return Load();
            game.NewCampaign(); game.Campaign.Save.Level = 3; game.Campaign.Save.Highest = 3; game.ShowGarage(); game.DropIn();
            for (int i = 0; i < 5; i++) yield return null;
            game.SetPaused(true);
            game.Abandon();
            Assert.IsTrue(game.LastWasDeath);
            Assert.AreEqual(RulesProfile.Default.DeathResetLevel, game.Campaign.Save.Level);
            Assert.IsFalse(game.Campaign.Save.InRaid);
            float t = 0; while (game.Phase != Phase.Report && t < 5) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(Phase.Report, game.Phase);
        }
    }
}
