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
    // Co-op dev console, review R1-2 and R2-2: a raid where a host dev input landed (Raid.Dev.Used) banks nothing and never writes
    // its result to the save it started on.
    // The real scene and HlGame's own end path; the "real" save here is a temp folder, never kr0's file.
    public class DevRaidSavePlayTests
    {
        bool persistWas;
        [SetUp] public void Before() { persistWas = HlGame.PersistCampaign; }
        [TearDown] public void After() { HlGame.SaveDirOverride = null; HlGame.PersistCampaign = persistWas; }   // the previous value (6a review M10), never a hard-coded default

        [UnityTest]
        public IEnumerator ADevRaid_ExtractsIntoASandboxAndLeavesTheSaveItStartedOn()
        {
            var real = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
            HlGame.SaveDirOverride = real; HlGame.PersistCampaign = true;    // this rule is about the opt-in disk save (off by default)
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            Assert.NotNull(game);
            game.NewCampaign(); game.Campaign.Save.Bank = 10; game.ShowGarage(); game.DropIn();
            yield return null;
            var r = run.Raid; r.Dev.Used = true;                          // what a host's dev input does on every machine
            r.Mechs[0].Scrap = 30; r.Enemies.Clear(); r.Queue.Clear(); r.DevSetStage(RulesProfile.Default.Waves.Length); r.Breather = 0;   // GDD-D228: the boss stage
            run.StepTicks(1);
            var m = r.Mechs[0];
            run.ScriptedInput = PilotInput.Make(0, 0, m.X + 40, m.Y + 7, m.Z, PilotInput.Extract);
            run.StepTicks(1); run.ScriptedInput = null;
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.AreEqual(1, game.Campaign.Save.Level, "a dev raid banks no climb (R2-2)");
            Assert.AreEqual(10, game.Campaign.Save.Bank, "nor its scrap, so the resume code never carries it");
            Assert.IsFalse(game.Campaign.Save.InRaid);
            Assert.IsTrue(game.DevSandboxed);
            Assert.AreNotEqual(real, HlGame.SaveDirOverride, "later writes go to a temp folder");
            Assert.AreEqual(HlGame.DevRaidNote, game.Toast);
            var start = new HlSaveStore(real).Load();
            Assert.NotNull(start);
            Assert.AreEqual(1, start.Level); Assert.AreEqual(10, start.Bank);
            Assert.IsFalse(start.InRaid, "the save it started on does not read as a death next launch");
        }

        [UnityTest]
        public IEnumerator ADevRaid_DeathIsNoDeath()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign(); game.Campaign.Save.Level = 3; game.Campaign.Save.Highest = 3; game.ShowGarage(); game.DropIn();
            yield return null;
            run.Raid.Dev.Used = true;
            game.SetPaused(true); game.Abandon();
            Assert.AreEqual(3, game.Campaign.Save.Level, "no death reset after a dev raid");
            Assert.IsFalse(game.LastWasDeath); Assert.IsFalse(game.Campaign.Save.InRaid);
        }
    }
}
