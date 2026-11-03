using System.Collections;
using Hardlight.Lab;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.LabTests
{
    // The lab scene as kr0 meets it: a slider and Apply reach the live raid, the animation viewer draws every clip.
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
            panel.Spawner.Kind = Hardlight.Sim.EnemyKind.Walker; panel.Spawner.Elite = true; panel.Spawner.Count = 2;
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
        public IEnumerator GodModeKeepsTheArmourUp()
        {
            yield return Load();
            panel.Session.God = true;
            yield return null;
            runner.Raid.Mechs[0].Armor = 1f;
            yield return null;
            Assert.That(runner.Raid.Mechs[0].Armor, Is.GreaterThan(1000f));
            panel.Session.God = false; yield return null;
            Assert.That(runner.Raid.Mechs[0].MaxArmor, Is.EqualTo(runner.Raid.Mechs[0].Stats.MaxArmor));
        }

        [UnityTest]
        public IEnumerator TheAnimationViewerDrawsEveryClipOfEveryRig()
        {
            yield return Load();
            var a = panel.Anim; var m = runner.Raid.Mechs[0];
            foreach (LabAnim.RigKind kind in System.Enum.GetValues(typeof(LabAnim.RigKind)))
            {
                a.Kind = kind;
                a.Spawn(runner.Raid, new Vector3(m.X + 20, m.Y, m.Z), runner.Cam);
                Assert.That(a.Spawned, Is.True, kind.ToString());
                for (int c = 0; c < a.Clips.Length; c++)
                {
                    a.ClipIndex = c; a.ClipTime = 0.5f;
                    for (int i = 0; i < 3; i++) { a.Tick(0.016f); yield return null; }
                    a.Playing = false; a.ClipTime = 0.2f; a.Tick(0.016f); yield return null; a.Playing = true;   // a scrub while paused
                }
                a.Despawn();
                Assert.That(a.Spawned, Is.False);
            }
        }
    }
}
