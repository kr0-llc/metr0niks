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
    // Co-op dev console, review R1-2: a raid where a host dev input landed (Raid.Dev.Used) never writes the save it started on.
    // The real scene and HlGame's own end path; the "real" save here is a temp folder, never kr0's file.
    public class DevRaidSavePlayTests
    {
        [TearDown] public void After() { HlGame.SaveDirOverride = null; HlGame.PersistCampaign = false; }

        [UnityTest]
        public IEnumerator ADevRaid_ExtractsIntoASandboxAndLeavesTheSaveItStartedOn()
        {
            var real = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
            HlGame.SaveDirOverride = real; HlGame.PersistCampaign = true;    // saving is off by default; this rule is about the disk save
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/HardlightRaid.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            Assert.NotNull(game);
            game.NewCampaign(); game.Campaign.Save.Bank = 10; game.ShowGarage(); game.DropIn();
            yield return null;
            var r = run.Raid; r.Dev.Used = true;                          // what a host's dev input does on every machine
            r.Mechs[0].Scrap = 30; r.Enemies.Clear(); r.Queue.Clear(); r.Wave = RulesProfile.Default.Waves.Length; r.Breather = 0;
            run.StepTicks(1);
            var m = r.Mechs[0];
            run.ScriptedInput = PilotInput.Make(0, 0, m.X + 40, m.Y + 7, m.Z, PilotInput.Extract);
            run.StepTicks(1); run.ScriptedInput = null;
            Assert.AreEqual(RaidState.Extracted, r.State);
            Assert.IsTrue(game.DevSandboxed);
            Assert.AreNotEqual(real, HlGame.SaveDirOverride, "the save moved");
            Assert.AreEqual(HlGame.DevRaidNote, game.Toast);
            var before = new HlSaveStore(real).Load();
            Assert.NotNull(before, "the drop-in wrote the starting save");
            Assert.AreEqual(1, before.Level, "the real save never got the dev raid's climb");
            Assert.AreEqual(10, before.Bank, "nor its scrap");
            var sandboxed = new HlSaveStore(HlGame.SaveDirOverride).Load();
            Assert.AreEqual(2, sandboxed.Level); Assert.AreEqual(40, sandboxed.Bank);
        }
    }
}
