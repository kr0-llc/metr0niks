using System.Collections;
using System.IO;
using Hardlight.Dev;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Hardlight.Tests.Dev
{
    // The dev tools in the real scene. The save goes to a temp folder, never kr0's file.
    public class DevPlayTests : InputTestFixture
    {
        HlRunner run; HlGame game; string tmp;

        public override void Setup()
        {
            base.Setup();
            tmp = Path.Combine(Path.GetTempPath(), "hardlight-devplay-" + System.Guid.NewGuid().ToString("N"));
            HlGame.SaveDirOverride = tmp;
            HlDev.Session.Flags = default; HlDev.Session.Sandboxed = false;
        }

        public override void TearDown()
        {
            HlGame.SaveDirOverride = null; HlDev.Session.Flags = default; DevHost.NetForTests = false;
            if (Directory.Exists(tmp)) try { Directory.Delete(tmp, true); } catch (System.Exception) { }
            base.TearDown();
        }

        IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
            run = Object.FindFirstObjectByType<HlRunner>(); game = HlGame.Instance;
            Assert.NotNull(game, "the scene runs the loop");
        }

        [UnityTest]
        public IEnumerator Wave3BossScenario_PutsTheBossOnTheField()
        {
            yield return Load();
            var res = HlDev.Run("scenario wave3-boss");
            StringAssert.DoesNotContain("error", res);
            Assert.AreEqual(Phase.Raid, game.Phase);
            Assert.AreEqual(3, run.Raid.LevelNo); Assert.AreEqual(3, run.Raid.Row);
            Assert.AreEqual(50f, run.Raid.Mechs[0].Bw.Value, 0.01f);
            Assert.AreEqual("slag", run.Raid.Mechs[0].Loadout.Fitted[(int)Metr0niks.Core.Slot.Core], "the tank build");
            run.StepTicks(30);
            Assert.IsTrue(run.Raid.Enemies.Exists(e => e.Kind == EnemyKind.Boss), "the boss dropped in");
        }

        [UnityTest]
        public IEnumerator ConsoleCommands_RunBetweenTicksAndStickAcrossARestart()
        {
            yield return Load();
            HlDev.Run("restart");
            HlDev.Run("god on; wave 2; spawn walker 2 ahead 30");
            Assert.IsTrue(run.Raid.Dev.God); Assert.AreEqual(2, run.Raid.Row);
            yield return null;
            HlDev.Run("restart");
            yield return null;
            Assert.IsTrue(run.Raid.Dev.God, "the session's god mode carries to the new raid");
            HlDev.Run("god off");
            Assert.IsFalse(run.Raid.Dev.Any);
        }

        [UnityTest]
        public IEnumerator DevSession_NeverWritesTheDefaultSave()
        {
            yield return Load();
            var real = Path.Combine(Application.persistentDataPath, "hardlight", "player-0.json");
            var before = File.Exists(real) ? File.GetLastWriteTimeUtc(real) : System.DateTime.MinValue;
            HlGame.SaveDirOverride = null;                                  // as in a build: the console must move the save itself
            HlDev.Session.Sandboxed = false;
            var oldStore = game.Store;
            HlDev.Run("scrap 321; level 2");
            Assert.AreNotEqual(oldStore, game.Store, "the session switched to a temp save");
            StringAssert.StartsWith(Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar, '/'), game.Store.Dir.Replace('\\', '/').Replace('/', Path.DirectorySeparatorChar));
            Assert.AreEqual(321, game.Campaign.Save.Bank);
            var after = File.Exists(real) ? File.GetLastWriteTimeUtc(real) : System.DateTime.MinValue;
            Assert.AreEqual(before, after, "kr0's save is untouched");
            HlGame.SaveDirOverride = tmp;
        }

        [UnityTest]
        public IEnumerator Backquote_OpensTheConsoleAndHoldsTheSim()
        {
            yield return Load();
            HlDev.Run("restart");
            var kb = InputSystem.AddDevice<Keyboard>();
            yield return null;
            int tick = run.Raid.Tick;
            Press(kb.backquoteKey); yield return null; Release(kb.backquoteKey); yield return null;
            var host = Object.FindFirstObjectByType<DevHost>();
            Assert.NotNull(host); Assert.IsTrue(host.IsOpen); Assert.IsTrue(run.Held);
            int held = run.Raid.Tick;
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(held, run.Raid.Tick, "the raid stands still while the console is open");
            Press(kb.backquoteKey); yield return null; Release(kb.backquoteKey); yield return null;
            Assert.IsFalse(host.IsOpen); Assert.IsFalse(run.Held);
            Assert.GreaterOrEqual(held, tick);
        }

        // R2-1: in a co-op raid the console mutes my mech; what I type must not fire when it closes, nor a press left pending from before.
        [UnityTest]
        public IEnumerator CoopConsole_KeysTypedIntoItDoNotFireWhenItCloses()
        {
            yield return Load();
            HlDev.Run("restart");
            DevHost.NetForTests = true;                                      // the console mutes instead of holding, as in a co-op raid
            var m = run.Raid.Mechs[0];
            run.ScriptedInput = PilotInput.Make(0, 0, m.X + 40, m.Y + 7, m.Z, 0);   // the ticks do not read the devices, so presses would stay pending
            var kb = InputSystem.AddDevice<Keyboard>();
            yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey); yield return null;   // a press pending from before the console opened
            Assert.AreNotEqual(0, run.Input.Pending & PilotInput.Extract, "the setup: Enter is pending");
            Press(kb.backquoteKey); yield return null; Release(kb.backquoteKey); yield return null;
            var host = Object.FindFirstObjectByType<DevHost>();
            Assert.IsTrue(host.IsOpen); Assert.IsTrue(run.DevMuted); Assert.IsFalse(run.Held, "a co-op raid is never held");
            foreach (var key in new[] { kb.fKey, kb.spaceKey, kb.rKey, kb.qKey, kb.tabKey }) { Press(key); yield return null; Release(key); yield return null; }
            Assert.AreEqual(PilotInput.Extract, run.Input.Pending, "nothing typed into the console was polled");
            Assert.IsFalse(run.Input.NetsightOpen);
            Press(kb.backquoteKey); yield return null; Release(kb.backquoteKey); yield return null;
            Assert.IsFalse(host.IsOpen); Assert.IsFalse(run.DevMuted);
            run.ScriptedInput = null;
            var sample = (PilotInput)typeof(HlRunner).GetMethod("SampleLocal", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(run, null);
            Assert.AreEqual(0, sample.Buttons & (PilotInput.Extract | PilotInput.Jet | PilotInput.Ability | PilotInput.Netsight), "the first sample after closing");
            Assert.AreEqual(0, sample.Power, "no armed hand slot");
        }

        [UnityTest]
        public IEnumerator Timescale_ChangesTheStepRateNotTheTick()
        {
            yield return Load();
            HlDev.Run("restart; timescale 4");
            int t0 = run.Raid.Tick;
            for (int i = 0; i < 20; i++) yield return null;
            int fast = run.Raid.Tick - t0;
            HlDev.Run("timescale 1");
            int t1 = run.Raid.Tick;
            for (int i = 0; i < 20; i++) yield return null;
            int normal = run.Raid.Tick - t1;
            Assert.Greater(fast, normal * 2, "four times the step rate");
            Assert.AreEqual(1f / 60f, Metr0niks.Core.FixedClock.Dt, 1e-6f, "the sim tick itself is unchanged");
        }

        // Foundry 6a review H2: dev raids keep playing the climb at the dev level, outside the op flow, even once First Light is taken.
        [UnityTest]
        public IEnumerator LevelAndRestart_PlayTheClimbLevel_OutsideTheOpFlow()
        {
            yield return Load();
            game.NewCampaign(); game.Campaign.Progress.Take(Metr0niks.Core.Ops.FirstLight); game.ShowGarage();   // a solo Drop in would open the city map
            StringAssert.DoesNotContain("error", HlDev.Run("level 3; restart"));
            Assert.AreEqual(Phase.Raid, game.Phase); Assert.AreEqual(3, run.Raid.LevelNo);
            Assert.IsFalse(game.RaidOp.IsOp, "a dev raid moves no op");
            var first = run.Raid;
            StringAssert.DoesNotContain("error", HlDev.Run("restart"));
            Assert.AreNotSame(first, run.Raid, "restart builds a new raid"); Assert.AreEqual(3, run.Raid.LevelNo);
        }

        [UnityTest]
        public IEnumerator ScrapCommand_ShowsInTheGarageAtOnce()
        {
            yield return Load();
            game.NewCampaign(); game.ShowGarage();
            HlDev.Run("scrap 500");
            bool shown = false;
            foreach (var t in Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (t.text == Hardlight.Runtime.Ui.PlayerWords.ScrapChip(500)) shown = true;
            Assert.IsTrue(shown, "the garage bank reads 500 with no restart");
            StringAssert.StartsWith("HL1-", game.ResumeCode());
        }

        [UnityTest]
        public IEnumerator FitCommand_RebuildsTheMechViewInARaid()
        {
            yield return Load();
            HlDev.Run("restart");
            var before = run.Actors.Mechs[0].Breaker;
            HlDev.Run("give rail");
            Assert.AreNotSame(before, run.Actors.Mechs[0].Breaker, "the mech view was rebuilt with the new part");
            Assert.AreEqual("rail", run.Raid.Mechs[0].Loadout.Fitted[(int)Metr0niks.Core.Slot.ArmR]);
        }

        [UnityTest]
        public IEnumerator ResumeCommand_LoadsACampaignFromACode()
        {
            yield return Load();
            game.NewCampaign(); game.Campaign.Save.Bank = 90; game.ShowGarage();
            var code = HlDev.Run("code");
            game.Campaign.Save.Bank = 1;
            StringAssert.DoesNotContain("error", HlDev.Run("resume " + code));
            Assert.AreEqual(90, game.Campaign.Save.Bank);
            StringAssert.StartsWith("error", HlDev.Run("resume HL1-bad"));
        }
    }
}
