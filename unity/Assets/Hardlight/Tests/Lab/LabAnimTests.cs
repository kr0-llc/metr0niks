using Hardlight.Lab;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.LabTests
{
    // The animation viewer's rigs (Review tab, plan 2026-12-09 slice 3): every Lab unit has a rig, every rig has named clips with a length and a pose.
    public class LabAnimTests
    {
        [Test]
        public void EveryRigKindHasClipsWithANameALengthAndAPose()
        {
            foreach (LabAnim.RigKind k in System.Enum.GetValues(typeof(LabAnim.RigKind)))
            {
                var clips = LabAnim.ClipsOf(k);
                Assert.That(clips, Is.Not.Null.And.Not.Empty, k.ToString());
                var names = new System.Collections.Generic.HashSet<string>();
                foreach (var c in clips) { Assert.That(c.Name, Is.Not.Empty, k.ToString()); Assert.That(names.Add(c.Name), Is.True, k + " repeats " + c.Name); Assert.That(c.Length, Is.GreaterThan(0f), k + " " + c.Name); Assert.That(c.Pose, Is.Not.Null, k + " " + c.Name); }
                Assert.That(LabAnim.SourceOf(k), Is.Not.Empty);
            }
        }

        [Test]
        public void TheRosterRigsExistAndKeepTheirSimBodies()
        {
            var sniper = LabAnim.NewEnemy(LabAnim.RigKind.Sniper, false, Vector3.zero);
            Assert.That(sniper.Kind, Is.EqualTo(EnemyKind.Sniper)); Assert.That(sniper.R, Is.EqualTo(HlRoster.SniperRadius)); Assert.That(sniper.H, Is.EqualTo(HlRoster.SniperHeight));
            Assert.That(LabAnim.NewEnemy(LabAnim.RigKind.Tick, false, Vector3.zero).Kind, Is.EqualTo(EnemyKind.Tick));
            Assert.That(LabAnim.NewEnemy(LabAnim.RigKind.Bulwark, false, Vector3.zero).R, Is.EqualTo(HlRoster.BulwarkRadius));
            var boss = LabAnim.NewEnemy(LabAnim.RigKind.Juggernaut, false, Vector3.zero);
            Assert.That(boss.Kind, Is.EqualTo(EnemyKind.Boss)); Assert.That(boss.W, Is.Null, "a Juggernaut, not the Warden"); Assert.That(boss.H, Is.EqualTo(HlRoster.BossHeight));
            Assert.That(LabAnim.NewEnemy(LabAnim.RigKind.Walker, true, Vector3.zero).Elite, Is.True);
            Assert.That(LabAnim.NewEnemy(LabAnim.RigKind.Drone, true, Vector3.zero).Elite, Is.False, "only walkers come elite");
        }

        [Test]
        public void JuggernautClipsRunForTheStatesOwnTime()
        {
            var by = new System.Collections.Generic.Dictionary<string, float>();
            foreach (var c in LabAnim.JuggernautClips) by[c.Name] = c.Length;
            Assert.That(by["Charge: tell"], Is.EqualTo(HlRoster.BossTell));
            Assert.That(by["Pillar slam"], Is.EqualTo(HlRoster.BossSlamTell));
            Assert.That(by["Block: fold, hold"], Is.EqualTo(HlRoster.BlockTell + HlRoster.BlockHold).Within(1e-4f));
        }

        [Test]
        public void OnlyTheJuggernautIsSaidToHaveRealClips()
        {
            Assert.That(LabAnim.SourceOf(LabAnim.RigKind.Juggernaut), Does.Contain("Skinned animation clips"));
            foreach (var k in new[] { LabAnim.RigKind.Sniper, LabAnim.RigKind.Tick, LabAnim.RigKind.Bulwark, LabAnim.RigKind.Walker, LabAnim.RigKind.Drone, LabAnim.RigKind.Mech })
                Assert.That(LabAnim.SourceOf(k), Does.Contain("Procedural"), k.ToString());
        }
    }
}
