using System.Collections;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // P2 HUD and onboarding (polish round 2026-11-30, GF-1, GF-3): First Light's HEAVY beat in the real scene. The line waits for the walker,
    // a pilot who holds RMB to the ring passes on the first press, and the handoff to HOLD E is one thing at a time: PERFECT holds the centre
    // lane, the strip is quiet for ObjectiveStrip.BoxDelay, then SPLICE THE BOX.
    public class TutorialPlayTests
    {
        HlRunner runner;

        IEnumerator Load()
        {
            HlGame.SaveDirOverride = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));   // never kr0's save
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null;
            runner = Object.FindFirstObjectByType<HlRunner>();
            Assert.NotNull(runner, "Metr0niks - Latest Game.unity has no HlRunner");
            runner.Spec = RaidSpec.FirstLightTraining(1);
            runner.Restart(); runner.Spec = null;
            runner.Paused = true;                             // the test steps the sim itself
            yield return null;
        }

        static Enemy Walker(Raid r) { foreach (var e in r.Enemies) if (e.Alive && e.Id == r.TutWalkerId) return e; return null; }

        PilotInput At(Enemy w, bool heavy)
        {
            return PilotInput.Make(0, 0, w.X, w.Y + HlTune.EyeHeight, w.Z, heavy ? PilotInput.Heavy : (byte)0);
        }

        [UnityTest]
        public IEnumerator Heavy_PassesOnTheFirstPress_ThenTheHandoffIsOneThingAtATime()
        {
            yield return Load();
            var r = runner.Raid;
            Assert.IsTrue(r.TutOn, "a training raid");
            r.Dev.God = true;
            runner.StepTicks(1); r.DevTutorialBeat((int)TutStep.Heavy);
            Assert.AreEqual(ObjectiveStrip.WalkerIncoming, ObjectiveStrip.Line(r), "the walker is still dropping");
            for (int i = 0; i < 600 && ObjectiveStrip.WalkerDropping(r); i++) runner.StepTicks(1);
            yield return null;
            Assert.AreEqual(ObjectiveStrip.TutHeavy, ObjectiveStrip.Line(r));
            Assert.IsTrue(ObjectiveStrip.RingCue(r), "the timing ring pulses on the line");

            var w = Walker(r); Assert.NotNull(w);
            var m = r.Mechs[0];
            r.DevTeleport(m, w.X - 5.5f, w.Z);
            int presses = 0;
            while (!r.TutHeavyLanded && presses < 2)
            {
                presses++;
                w = Walker(r); if (w == null) { runner.StepTicks(30); continue; }
                runner.ScriptedInput = At(w, true); runner.StepTicks(Mathf.RoundToInt(r.Rules.RingTarget * 60f));
                runner.ScriptedInput = At(w, false); runner.StepTicks(1);
                if (!r.TutHeavyLanded) { runner.ScriptedInput = null; runner.StepTicks(150); }   // the bar refills in 2 s
            }
            Assert.IsTrue(r.TutHeavyLanded, "HEAVY passed");
            Assert.AreEqual(1, presses, "on the first press");
            Assert.AreEqual(LaneKind.Grade, runner.Hud.Lane.Current, "the grade holds the centre");

            runner.ScriptedInput = null; runner.StepTicks(1);
            Assert.AreEqual(TutStep.Box, r.TutStage);
            Assert.IsNull(ObjectiveStrip.Line(r), "the strip is quiet for PERFECT's read");
            runner.StepTicks(Mathf.CeilToInt(ObjectiveStrip.BoxDelay * 60f) + 2);
            Assert.AreEqual(ObjectiveStrip.TutBox, ObjectiveStrip.Line(r));
            yield return null;
        }
    }
}
