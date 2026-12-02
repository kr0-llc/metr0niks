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
    // GDD-D101, D103 through real device input: E held for 2 s at the uplink terminal starts wave 5 and grows the zone out of it (the Player
    // moment hangs on that hold); E held in the zone's footprint away from the terminal does nothing.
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
                "Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 3; i++) yield return null;
            game = HlGame.Instance; run = Object.FindFirstObjectByType<HlRunner>();
            game.NewCampaign(); game.ShowGarage(); game.DropIn();
            for (int i = 0; i < 3; i++) yield return null;
        }

        // Waits n sim ticks. This test drives the real keyboard (no ScriptedInput), so HlGame pauses a solo raid when the Editor window loses
        // focus (another Editor or app in front during a run): the sim then stops while frames go on, and the guard ran out with too few ticks
        // (a 3 s wait measured 2.1 s of zone growth). Keep the raid unpaused while waiting, and fail loudly if the ticks still do not come.
        static IEnumerator Ticks(Raid raid, int n)
        {
            int t0 = raid.Tick, guard = 0;
            while (raid.Tick < t0 + n && guard++ < 4000)
            {
                if (HlGame.Instance != null && HlGame.Instance.IsPaused) HlGame.Instance.SetPaused(false);
                yield return null;
            }
            Assert.That(raid.Tick, Is.GreaterThanOrEqualTo(t0 + n), "the sim ran the ticks asked for");
        }

        [UnityTest]
        public IEnumerator HoldingE_AtTheTerminal_StartsWave5_AndGrowsTheZone()
        {
            yield return Load();
            var raid = run.Raid; raid.Dev.God = true; raid.Dev.Freeze = true;
            raid.DevSpliceRelays(); raid.DevJumpWave(4); raid.Queue.Clear(); raid.Held.Clear(); raid.ClearEnemies();
            yield return Ticks(raid, 2);
            Assert.AreEqual(ExtractPhase.Approach, raid.Phase, "wave 4 is clear");
            raid.DevTeleport(raid.Mechs[0], raid.ExtractX + 1.5f, raid.ExtractZ);
            yield return Ticks(raid, 2);
            yield return null;   // the view ticks in LateUpdate
            Assert.IsTrue(raid.InReach(raid.Mechs[0]), "at the terminal");
            Assert.IsFalse(raid.InZone(raid.Mechs[0]), "no zone yet");
            Assert.IsTrue(run.DistrictView.TerminalShown, "the terminal stands on the point");
            Assert.IsFalse(run.DistrictView.ZoneShown, "no ring before the activation");
            Press(kb.eKey);
            yield return Ticks(raid, 60);
            Assert.AreEqual(ExtractPhase.Approach, raid.Phase, "one second is not enough");
            Assert.Greater(raid.Mechs[0].ActivateT, 0.5f, "the hold is counting");
            yield return Ticks(raid, 70);
            Release(kb.eKey);
            Assert.AreEqual(ExtractPhase.Boss, raid.Phase, "two seconds of E started the boss");
            Assert.AreEqual(5, raid.Wave);
            yield return Ticks(raid, 3 * 60);
            yield return null;   // the view ticks in LateUpdate
            Assert.That(raid.ZoneR, Is.InRange(HlTune.ZoneRadius * 0.2f, HlTune.ZoneRadius * 0.4f), "about a quarter grown at 3 s of 11 (GDD-D122)");
            Assert.AreEqual(raid.ZoneR, run.DistrictView.WallRadiusShown, 1f, "the wall follows the sim's growing radius");
            yield return Ticks(raid, 9 * 60);
            Assert.AreEqual(HlTune.ZoneRadius, raid.ZoneR, "grown");
            HlGame.SaveDirOverride = null;
        }

        [UnityTest]
        public IEnumerator HoldingE_InTheFootprint_AwayFromTheTerminal_DoesNothing()
        {
            yield return Load();
            var raid = run.Raid; raid.Dev.God = true; raid.Dev.Freeze = true;
            raid.DevSpliceRelays(); raid.DevJumpWave(4); raid.Queue.Clear(); raid.Held.Clear(); raid.ClearEnemies();
            yield return Ticks(raid, 2);
            raid.DevTeleport(raid.Mechs[0], raid.ExtractX + 12f, raid.ExtractZ);
            yield return Ticks(raid, 2);
            Assert.IsFalse(raid.InReach(raid.Mechs[0]));
            Press(kb.eKey);
            yield return Ticks(raid, 150);
            Release(kb.eKey);
            Assert.AreEqual(ExtractPhase.Approach, raid.Phase, "E 12 m from the terminal does nothing");
            Assert.AreEqual(0f, raid.Mechs[0].ActivateT);
            HlGame.SaveDirOverride = null;
        }
    }
}
