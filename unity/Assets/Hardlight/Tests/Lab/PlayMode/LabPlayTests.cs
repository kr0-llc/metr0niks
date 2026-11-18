using System.Collections;
using Hardlight.Lab;
using Hardlight.Runtime;
using Hardlight.Runtime.Diag;
using Hardlight.Sim;
using Hardlight.Web;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.LabTests
{
    // The lab scene as kr0 meets it: it opens in the arena, a slider and Apply reach the live raid, every unit button spawns.
    public class LabPlayTests
    {
        HlRunner runner; LabPanel panel;

        IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/HardlightLab.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
            runner = Object.FindFirstObjectByType<HlRunner>(); panel = Object.FindFirstObjectByType<LabPanel>();
            Assert.NotNull(runner, "HardlightLab.unity has no HlRunner"); Assert.NotNull(panel, "HardlightLab.unity has no LabPanel");
        }

        [UnityTest]
        public IEnumerator ApplyRebuildsTheLiveRaidWithTheSlidersAndWavesOff()
        {
            yield return Load();
            Assert.That(runner.LoopMode, Is.False); Assert.That(runner.Paused, Is.False, "SkipTitle starts straight in the raid");
            var before = runner.Raid;
            panel.Session.Set(LabKnobs.Find("RingGood"), 0.5f); panel.Session.Set(LabKnobs.Find("DashCooldown"), 0.1f);
            panel.Session.WavesOn = false; panel.Session.Level = 3;
            panel.Apply();
            yield return null;
            Assert.That(runner.Raid, Is.Not.SameAs(before));
            Assert.That(runner.Raid.Rules.RingGood, Is.EqualTo(0.5f)); Assert.That(runner.Raid.Rules.DashCooldown, Is.EqualTo(0.1f));
            Assert.That(runner.Raid.WavesOn, Is.False); Assert.That(runner.Raid.LevelNo, Is.EqualTo(3));
            Assert.That(runner.Actors.Mechs.Count, Is.EqualTo(1));
            for (int i = 0; i < 30; i++) yield return null;            // the views and feel layer run on the swapped raid
            Assert.That(runner.Raid.Tick, Is.GreaterThan(0));
            Assert.That(Hardlight.Sim.HlTune.MechSpeed, Is.EqualTo(8f));
            Assert.That(Metr0niks.Core.RulesProfile.Default.RingGood, Is.EqualTo(0.31f));
        }


        [UnityTest]
        public IEnumerator ARunnerRestartKeepsTheLabRulesWavesAndLevel()
        {
            yield return Load();
            panel.Session.Set(LabKnobs.Find("RingGood"), 0.5f); panel.Session.WavesOn = false; panel.Session.Level = 2;
            panel.Apply();
            yield return null;
            runner.Restart();                                  // what HlRunner does on R after a win or a loss
            Assert.That(runner.Raid.Rules.RingGood, Is.Not.EqualTo(0.5f));
            yield return null; yield return null;
            Assert.That(runner.Raid.Rules.RingGood, Is.EqualTo(0.5f)); Assert.That(runner.Raid.WavesOn, Is.False); Assert.That(runner.Raid.LevelNo, Is.EqualTo(2));
            Assert.That(panel.AppliedKey, Does.EndWith("|2"));
        }

        [UnityTest]
        public IEnumerator ATuneAndASpawnReachTheLiveRaidAndItsViews()
        {
            yield return Load();
            panel.Session.Set(LabKnobs.Find("DashSpeed"), 40f); panel.Session.Set(LabKnobs.Find("WalkerHp"), 321f); panel.Session.WavesOn = false;
            panel.Apply();
            yield return null;
            Assert.That(runner.Raid.Move.DashSpeed, Is.EqualTo(40f)); Assert.That(Hardlight.Sim.HlMoveTune.Default.DashSpeed, Is.EqualTo(Hardlight.Sim.HlTune.DashSpeed));
            panel.Spawner.Unit = LabUnit.EliteWalker; panel.Spawner.Count = 2;
            int made = panel.Spawner.Spawn(runner.Raid);
            Assert.That(made, Is.GreaterThan(0));
            Assert.That(runner.Raid.Enemies.Count, Is.EqualTo(made));
            Assert.That(runner.Raid.Enemies[0].Hp, Is.EqualTo(321f * Hardlight.Sim.HlTune.EliteHp * Metr0niks.Core.LevelScale.WalkerHp(runner.Raid.Rules, 1)).Within(0.01f));
            for (int i = 0; i < 20; i++) yield return null;                    // the views pick the enemies up from the sim
            Assert.That(new System.Collections.Generic.List<Hardlight.Runtime.EnemyView>(runner.Actors.EnemyViews).Count, Is.EqualTo(made));
            panel.Spawner.Clear(runner.Raid);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(runner.Raid.Enemies.Count, Is.EqualTo(0));
            Assert.That(panel.Spawner.Total, Is.EqualTo(made));
            panel.Apply(); Assert.That(panel.Spawner.Total, Is.EqualTo(0), "the spawn count is per raid");
        }
        [UnityTest]
        public IEnumerator Lab_OpensInTheArena()
        {
            yield return Load();
            yield return null;
            Assert.That(runner.Raid.Spec.Profile, Is.EqualTo(Hardlight.Gen.ProfileId.Arena));
            Assert.That(runner.Raid.WavesOn, Is.False, "no waves");
            Assert.That(runner.Raid.Dev.God, Is.True, "god on");
            Assert.That(runner.Raid.Dev.Freeze, Is.False, "combat running");
            Assert.That(runner.Paused, Is.False);
            int t0 = runner.Raid.Tick;
            for (int i = 0; i < 30; i++) yield return null;
            Assert.That(runner.Raid.Tick, Is.GreaterThan(t0), "the arena runs");
            Assert.That(runner.Raid.Enemies.Count, Is.EqualTo(0), "no wave dropped in");
        }

        [UnityTest]
        public IEnumerator GodModeIsTheSimsDevGod()
        {
            yield return Load();
            panel.Session.God = true; yield return null;
            Assert.That(runner.Raid.Dev.God, Is.True);
            panel.Session.God = false; yield return null;
            Assert.That(runner.Raid.Dev.God, Is.False);
            Assert.That(runner.Raid.Mechs[0].MaxArmor, Is.EqualTo(runner.Raid.Mechs[0].Stats.MaxArmor), "no armour top-up");
        }

        [UnityTest]
        public IEnumerator EveryUnitButtonSpawnsAndTheViewsFollow()
        {
            yield return Load();
            panel.Spawner.Count = 1;
            foreach (var u in LabSpawner.Units)
            {
                panel.DoClear();
                Assert.That(panel.DoSpawn(u, LabSpawner.Where.Ahead), Is.EqualTo(1), u.ToString());
                for (int i = 0; i < 10; i++) yield return null;
            }
            Assert.That(panel.Spawner.Total, Is.EqualTo(LabSpawner.Units.Length));
        }

        [UnityTest]
        public IEnumerator PossessDrivesTheEnemyAndTheMechRunsOnAutopilot()
        {
            yield return Load();
            var m = runner.Raid.Mechs[0];
            var e = runner.Raid.SpawnAt(EnemyKind.Walker, false, m.X + 30f, m.Z);
            for (int i = 0; i < 120 && e.Dropping; i++) yield return null;
            Assert.That(panel.Possess, Is.Not.Null, "the panel adds LabPossess");
            Assert.That(panel.Possess.Begin(e), Is.True);
            yield return null; yield return null;
            Assert.That(runner.Raid.Puppet, Is.EqualTo(e.Id));
            Assert.That(runner.Autopilot, Is.True, "the mech fights on autopilot");
            Assert.That(runner.CameraFree, Is.True, "the Lab's camera follows the puppet");
            Assert.That(panel.State.Puppet, Is.Not.Null, "the strip lists the puppet's controls");
            var piv = runner.Chase.Pivot;
            Assert.That(new Vector2(piv.x - e.X, piv.z - e.Z).magnitude, Is.LessThan(2f), "the camera pivots on the puppet");
            e.Hp = 0; e.Alive = false;                              // its death hands the mech back
            yield return null; yield return null;
            Assert.That(runner.Raid.Puppet, Is.EqualTo(0), "released");
            Assert.That(panel.Possess.Active, Is.False);
            Assert.That(runner.CameraFree, Is.False);
            Assert.That(runner.Autopilot, Is.False, "the autopilot back to what it was");
        }

        [UnityTest]
        public IEnumerator Possess_WithCombatStopped_TurnsCombatOn()
        {
            yield return Load();
            panel.SetCombat(false); yield return null;
            Assert.That(runner.Raid.Dev.Freeze, Is.True);
            var m = runner.Raid.Mechs[0];
            var e = runner.Raid.SpawnAt(EnemyKind.Walker, false, m.X + 30f, m.Z);
            for (int i = 0; i < 120 && e.Dropping; i++) yield return null;
            Assert.That(panel.Possess.Begin(e), Is.True);
            yield return null;
            Assert.That(panel.CombatOn, Is.True); Assert.That(runner.Raid.Dev.Freeze, Is.False, "combat is on");
            StringAssert.Contains("combat was stopped", panel.Possess.Status);
            for (int i = 0; i < 10; i++) yield return null;
            Assert.That(runner.Raid.Dev.Freeze, Is.False, "it stays on while possessing"); Assert.That(runner.Raid.Puppet, Is.EqualTo(e.Id));
        }

        [UnityTest]
        public IEnumerator Possess_GodOff_MechDown_ReleasesAndSaysWhy_AndTheSessionRestoresTheAutopilot()
        {
            yield return Load();
            panel.Session.God = false; yield return null;
            var m = runner.Raid.Mechs[0];
            var e = runner.Raid.SpawnAt(EnemyKind.Walker, false, m.X + 30f, m.Z);
            for (int i = 0; i < 120 && e.Dropping; i++) yield return null;
            Assert.That(panel.Possess.Begin(e), Is.True); StringAssert.Contains("God is off", panel.Possess.Status);
            m.Armor = 0; m.Dead = true;
            for (int i = 0; i < 30 && panel.Possess.Active; i++) yield return null;
            Assert.That(panel.Possess.Active, Is.False); StringAssert.Contains("God is off", panel.Possess.Status); StringAssert.Contains("released", panel.Possess.Status);
            Assert.That(runner.CameraFree, Is.False);
        }

        sealed class Sink : IWebSink
        {
            public readonly System.Collections.Generic.List<(string route, string json)> Posts = new System.Collections.Generic.List<(string, string)>();
            public int Post(string route, string json, bool keepalive) { Posts.Add((route, json)); return Posts.Count; }
            public int Status(int id) => 1;
            public int TakeEscLike() => 0;
            public void GameReleased() { }
        }

        [UnityTest]
        public IEnumerator F2FeedbackForm_PausesTheRaid_SaysWhereTheAddressGoes_AndPostsWithTheLabContext()
        {
            yield return Load();
            var old = HlWeb.Sink; var sink = new Sink(); HlWeb.Sink = sink; HlWeb.BaseUrl = "";
            try
            {
                Assert.That(HlWeb.Surface, Is.EqualTo("lab"), "the Lab posts as its own surface");
                Assert.That(panel.Feedback, Is.Not.Null); var report = panel.Feedback.Report;
                Assert.That(report, Is.Not.Null, "a BugReportPanel on the Lab object"); Assert.That(BugReportPanel.OwnForm, Is.True);
                Assert.That(HlWeb.Enabled, Is.False, "no address yet: nothing is sent, and the form says where to set one");
                StringAssert.Contains("HL_FEEDBACK_URL", LabFeedback.NoUrlLine);
                report.Begin();
                for (int i = 0; i < 60 && !report.Open; i++) yield return null;
                Assert.That(report.Open, Is.True); yield return null; yield return null;
                Assert.That(panel.Modal, Is.True); Assert.That(runner.Paused, Is.True, "the raid stands still under the form"); Assert.That(runner.InputMuted, Is.True);
                Assert.That(report.HasShot, Is.True, "a screenshot was taken");
                // an address is set: the same form now posts to it, with the lab context
                HlWeb.BaseUrl = "http://127.0.0.1:9"; Assert.That(HlWeb.Enabled, Is.True);
                panel.Session.Set(LabKnobs.Find("GunDmg"), 9f); panel.Session.PresetName = "feel one";
                report.Description = "the gun feels weak"; report.Save();
                Assert.That(sink.Posts.Count, Is.EqualTo(1)); Assert.That(sink.Posts[0].route, Is.EqualTo("http://127.0.0.1:9/api/feedback"));
                var j = sink.Posts[0].json;
                StringAssert.Contains("\"surface\":\"lab\"", j); StringAssert.Contains("\"lab\":{", j); StringAssert.Contains("\"preset\":\"feel one\"", j);
                StringAssert.Contains("\"key\":\"GunDmg\"", j); StringAssert.Contains("\"text\":\"the gun feels weak\"", j);
                for (int i = 0; i < 30 && report.Open; i++) { report.Poll(); yield return null; }
                float t0 = Time.realtimeSinceStartup; while (report.Holding && Time.realtimeSinceStartup - t0 < 4f) yield return null;   // "Sent" shows for BugReportPanel.SentHold
                yield return null; yield return null;
                Assert.That(panel.Modal, Is.False); Assert.That(runner.Paused, Is.False, "the raid runs again"); Assert.That(runner.InputMuted, Is.False);
            }
            finally { HlWeb.Sink = old; HlWeb.BaseUrl = ""; }
        }
    }
}
