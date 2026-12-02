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

        // GDD-D210: op 1 is Liberation (First Light), ?, Uplink. These tests read UPLINK READY, so the new campaign stands at op 1's Uplink raid:
        // First Light extracted through the real rules (no scrap, full armour) and the stop left.
        static void ToUndercityUplink(Metr0niks.Core.Campaign c)
        {
            Assert.IsNull(c.StartOp(Metr0niks.Core.Ops.FirstLight));
            Assert.IsNull(c.CompleteRaid(new Metr0niks.Core.RaidResult { MaxArmor = 100f, ArmorEnd = c.MaxArmorNow(), Present = true, OpId = Metr0niks.Core.Ops.FirstLight, OpStep = 0, Kind = Metr0niks.Core.StepKind.FirstLight }));
            Assert.IsNull(c.LeaveRestStop());
        }
        HlRunner run; HlGame game;

        IEnumerator Load()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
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
            game.NewCampaign(); ToUndercityUplink(game.Campaign); game.Campaign.Save.Bank = 60; game.ShowGarage();
            Assert.AreEqual(Phase.Garage, game.Phase);
            Assert.IsNull(game.Campaign.Buy("composite")); Assert.IsNull(game.Campaign.Fit(Slot.Core, "composite"));   // GDD-D184: bought from Dao, fitted by Spooky J
            int bankAfterBuy = game.Campaign.Save.Bank;
            game.DropIn();
            Assert.AreEqual(Phase.Raid, game.Phase);
            Assert.IsTrue(game.Campaign.Save.InRaid);
            yield return null;
            var r = run.Raid; r.Mechs[0].Scrap = 30; r.Enemies.Clear(); r.Queue.Clear(); r.DevSetStage(RulesProfile.Default.Waves.Length); r.Breather = 0;   // GDD-D228: the boss stage
            run.StepTicks(1);
            Assert.IsTrue(r.Choosing);
            var m = r.Mechs[0];
            run.ScriptedInput = PilotInput.Make(0, 0, m.X + 40, m.Y + 7, m.Z, PilotInput.Extract);
            run.StepTicks(1); run.ScriptedInput = null;
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.AreEqual(bankAfterBuy + 30, game.Campaign.Save.Bank);
            // Foundry slice 6a, GDD-D210: op 1's Uplink raid (after First Light and the stop) takes the Undercity's node (not a climb level)
            Assert.IsTrue(game.Campaign.Progress.IsDone(Ops.FirstLight)); Assert.AreEqual(1, game.Campaign.Save.Level);
            float t = 0; while (game.Phase != Phase.Report && t < 5) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(Phase.Report, game.Phase);
            game.ShowGarage();                                    // the report's Continue
            Assert.AreEqual(Phase.CityMap, game.Phase, "the Undercity's Uplink extract opens the city map");
            game.ShowGarage();
            Assert.AreEqual(Phase.Garage, game.Phase);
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
            int deaths = game.Campaign.Save.Records.Deaths;
            game.Abandon();
            Assert.IsTrue(game.LastWasDeath);
            // Foundry slice 6a: an op raid's death resumes the op at its checkpoint; the climb level is not touched
            Assert.AreEqual(deaths + 1, game.Campaign.Save.Records.Deaths);
            Assert.IsTrue(game.Campaign.Progress.InOp); Assert.AreEqual(Ops.FirstLight, game.Campaign.Progress.Op); Assert.AreEqual(0, game.Campaign.Progress.Step);
            Assert.AreEqual(3, game.Campaign.Save.Level);
            Assert.IsFalse(game.Campaign.Save.InRaid);
            float t = 0; while (game.Phase != Phase.Report && t < 5) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(Phase.Report, game.Phase);
        }
    }
}
