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
    // The crew Flag through the real middle mouse button (GDD-D91; not the Ping ability): in solo the flag shows on the frame of the click
    // (the local echo), and the sim's step then confirms it as the same flag.
    public class FlagPlayTests : InputTestFixture
    {
        Mouse mouse; HlGame game; HlRunner run;

        public override void Setup()
        {
            base.Setup();
            mouse = InputSystem.AddDevice<Mouse>();
            InputSystem.AddDevice<Keyboard>();
        }

        IEnumerator Load()
        {
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-flag-" + System.Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 3; i++) yield return null;
            game = HlGame.Instance; run = Object.FindFirstObjectByType<HlRunner>();
            game.NewCampaign(); game.ShowGarage(); game.DropIn();
            int t0 = run.Raid.Tick, guard = 0;
            while (run.Raid.Tick < t0 + 5 && guard++ < 2000) yield return null;   // a Read has run, so the input knows the raid
        }

        [UnityTest]
        public IEnumerator MiddleClick_ShowsAFlagTheSameFrame_ThenTheStepConfirmsIt()
        {
            yield return Load();
            Cursor.lockState = CursorLockMode.Locked;
            Assert.AreEqual(0, run.Flags.Count);
            Press(mouse.middleButton);
            yield return null;
            Assert.AreEqual(1, run.Flags.Count, "the flag is up on the frame of the click");
            var f = run.Flags.Live[0];
            Assert.AreEqual(0, f.Slot); Assert.AreNotEqual(FlagKind.None, f.Kind);
            int serial = f.Serial;
            Release(mouse.middleButton);
            int t0 = run.Raid.Tick, guard = 0;
            while (run.Raid.Tick < t0 + 3 && guard++ < 2000) yield return null;
            Assert.AreEqual(1, run.Flags.Count);
            Assert.IsFalse(run.Flags.Live[0].Echo, "the step's frame copy replaced the echo");
            Assert.AreEqual(serial, run.Flags.Live[0].Serial, "as the same flag");
            HlGame.SaveDirOverride = null;
        }

        // Review R1-1: a press the echo refuses (here, under the F9 autopilot) is never sent later, when the devices drive again.
        [UnityTest]
        public IEnumerator MiddleClick_UnderTheAutopilot_IsNeverSentLater()
        {
            yield return Load();
            Cursor.lockState = CursorLockMode.Locked;
            run.Autopilot = true;
            Press(mouse.middleButton);
            yield return null;
            Release(mouse.middleButton);
            Assert.AreEqual(0, run.Flags.Count, "no echo under the autopilot");
            Assert.AreEqual(0, run.Input.PendingFlag.Flag, "and nothing left to send");
            run.Autopilot = false;
            int t0 = run.Raid.Tick, guard = 0;
            while (run.Raid.Tick < t0 + 20 && guard++ < 2000) yield return null;
            Assert.AreEqual(0, run.Flags.Count, "no stale flag once the devices drive again");
            HlGame.SaveDirOverride = null;
        }
    }
}
