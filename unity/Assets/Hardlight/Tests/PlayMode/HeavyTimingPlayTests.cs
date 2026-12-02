using System.Collections;
using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The Player moment's input timing in the real scene: hold the heavy, release on the ring.
    public class HeavyTimingPlayTests
    {
        HlRunner runner;
        readonly List<HlEvent> seen = new List<HlEvent>();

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
            runner.Paused = true;                             // the test steps the sim itself
            runner.Raid.WavesOn = false;
            seen.Clear();
            runner.SimEvent += e => seen.Add(e);
        }

        Enemy WalkerAhead(float metres)
        {
            var r = runner.Raid; var m = r.Mechs[0];
            var w = new Enemy { Id = 500, Kind = EnemyKind.Walker, X = m.X + metres, Z = m.Z, Hp = 1000, MaxHp = 1000, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, Cd = 99, Head = -Mathf.PI / 2 };
            w.Y = r.FloorAt(w.X, w.Z, w.R, m.Y + 2);
            r.Enemies.Add(w);
            m.Atb = RulesProfile.Default.AtbFill;
            return w;
        }

        PilotInput East(bool heavy)
        {
            var m = runner.Raid.Mechs[0];
            return PilotInput.Make(0, 0, m.X + 40, m.Y + HlTune.EyeHeight, m.Z, heavy ? PilotInput.Heavy : (byte)0);
        }

        Grade Release(int heldTicks)
        {
            runner.ScriptedInput = East(true);
            runner.StepTicks(heldTicks);
            runner.ScriptedInput = East(false);
            runner.StepTicks(1);
            foreach (var e in seen) if (e.Type == HlEv.Heavy) return e.G;
            return Grade.None;
        }

        [UnityTest]
        public IEnumerator HoldSixtyTicksAndRelease_IsAPerfectThatKnocksTheWalkerBack()
        {
            yield return Load();
            var w = WalkerAhead(9f);
            float x0 = w.X;
            Assert.AreEqual(Grade.Perfect, Release(60));
            runner.ScriptedInput = East(false);
            for (int i = 0; i < 30; i++) { runner.StepTicks(1); yield return null; }
            Assert.That(w.X - x0, Is.GreaterThan(8f), "the walker should fly back along the aim");
            runner.ScriptedInput = null;
        }

        [UnityTest]
        public IEnumerator ReleaseAfterFortyTicks_IsAMiss()
        {
            yield return Load();
            WalkerAhead(9f);
            Assert.AreEqual(Grade.Miss, Release(40));
            yield return null;
            runner.ScriptedInput = null;
        }
    }
}
