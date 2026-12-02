using System.Collections;
using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // GDD-D142, the Player moment's input timing in the real scene: the Riot Captain's spear tell, a dash pressed at the lock dodges it,
    // and a mech that stands still is hit. The views (EliteKitView: aim line, spear) run alongside.
    public class EliteKitPlayTests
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
            runner.Raid.Enemies.Clear();
            seen.Clear();
            runner.SimEvent += e => seen.Add(e);
        }

        Enemy EliteAhead(float metres)
        {
            var r = runner.Raid; var m = r.Mechs[0];
            var e = r.SpawnAt(EnemyKind.Walker, true, m.X + metres, m.Z);
            e.Dropping = false; e.Y = r.FloorAt(e.X, e.Z, e.R, m.Y + 2); e.Vy = 0; e.Head = -Mathf.PI / 2;
            e.Cd = 999; e.K.SpearCd = 0; e.K.GunCd = 999;
            return e;
        }

        PilotInput Input(bool dash)
        {
            var m = runner.Raid.Mechs[0];
            return PilotInput.Make(0, dash ? 1 : 0, m.X + 40, m.Y + HlTune.EyeHeight, m.Z, dash ? PilotInput.Dash : (byte)0);
        }

        // Steps until the spear lands or flies out; dashAtLock presses Dash on the tick after the lock. True when the spear hit the mech.
        IEnumerator Throw(bool dashAtLock, System.Action<bool> hit)
        {
            bool locked = false, dashed = false, h = false, thrown = false; int after = 0;
            for (int i = 0; i < 180 && after < 60; i++)
            {
                bool dash = dashAtLock && locked && !dashed;
                runner.ScriptedInput = Input(dash); if (dash) dashed = true;
                seen.Clear();
                runner.StepTicks(1);
                foreach (var e in seen)
                {
                    if (e.Type == HlEv.SpearTell && e.B == -2) locked = true;
                    if (e.Type == HlEv.SpearThrow) thrown = true;
                    if (e.Type == HlEv.SpearHit && e.B == 0) h = true;
                }
                if (thrown) after++;
                yield return null;
            }
            runner.ScriptedInput = null;
            Assert.IsTrue(thrown, "the spear was thrown");
            hit(h);
        }

        [UnityTest]
        public IEnumerator SpearTell_DashAtLock_Dodges()
        {
            yield return Load();
            EliteAhead(22f);
            bool hit = true;
            yield return Throw(true, h => hit = h);
            Assert.IsFalse(hit, "a dash at the lock is out of the spear's line");
        }

        [UnityTest]
        public IEnumerator SpearTell_StandingStill_IsHit()
        {
            yield return Load();
            EliteAhead(22f);
            bool hit = false;
            yield return Throw(false, h => hit = h);
            Assert.IsTrue(hit, "a still mech takes the spear");
        }
    }
}
