using System.Linq;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The Lab hooks: HlMoveTune (an instance tune, hashed when changed) and Raid.SpawnAt / ClearEnemies.
    public class HardlightLabHookTests
    {
        static Raid Quiet(HlMoveTune move = null) => new Raid(HlTune.Seed, 1, waves: false, move: move);

        [Test]
        public void DefaultMoveTuneKeepsTheStateHash()
        {
            Assert.AreEqual(new Raid(77, 1).StateHash(), new Raid(77, 1, move: new HlMoveTune()).StateHash());
            Assert.IsTrue(new HlMoveTune().IsDefault);
            Assert.AreEqual(HlTune.MechSpeed, new Raid(77, 1).MechSpeed);
        }

        [Test]
        public void AChangedMoveTuneChangesTheStateHash()
        {
            ulong a = Quiet().StateHash();
            Assert.AreNotEqual(a, Quiet(new HlMoveTune().With(t => t.DashSpeed = 30f)).StateHash());
            Assert.AreNotEqual(a, Quiet(new HlMoveTune().With(t => t.PileKnockMiss = 5f)).StateHash());
            Assert.AreNotEqual(a, Quiet(new HlMoveTune().With(t => t.MechSpeed = 10f)).StateHash(), "mech speed rides the raid's own hash");
        }

        [Test]
        public void TheRaidReadsItsTuneNotTheConstant()
        {
            var r = Quiet(new HlMoveTune().With(t => t.DroneHp = 500f));
            var d = r.SpawnAt(EnemyKind.Drone, false, r.Mechs[0].X + 30, r.Mechs[0].Z);
            Assert.AreEqual(500f * HlTune.CrackHpMul(r.CrackdownScaleTier), d.Hp, 1e-3f);   // GDD-D179: low-Crackdown landing health
            Assert.AreEqual(500f, Quiet(new HlMoveTune().With(t => t.MechSpeed = 500f)).MechSpeed);
        }

        [Test]
        public void SpawnAtDropsAnEnemyInLikeAWaveSpawn()
        {
            var r = Quiet(); var m = r.Mechs[0];
            var e = r.SpawnAt(EnemyKind.Walker, true, m.X + 30, m.Z);
            Assert.AreEqual(1, e.Id); Assert.AreEqual(EnemyKind.Walker, e.Kind); Assert.IsTrue(e.Elite); Assert.IsTrue(e.Dropping);
            Assert.AreEqual(1, r.Enemies.Count);
            var spawn = r.Events.Single(x => x.Type == HlEv.EnemySpawn);
            Assert.AreEqual(e.Id, spawn.A); Assert.AreEqual((int)EnemyKind.Walker, spawn.B); Assert.AreEqual(1f, spawn.V);
            for (int i = 0; i < 400 && e.Dropping; i++) r.Step(null);
            Assert.IsFalse(e.Dropping, "it landed, standable");
            Assert.AreEqual(1, r.Events.Count(x => x.Type == HlEv.EnemyLanded && x.A == e.Id));
            var d = r.SpawnAt(EnemyKind.Drone, true, m.X + 30, m.Z + 10);
            Assert.AreEqual(2, d.Id); Assert.IsFalse(d.Elite, "only walkers come elite");
        }

        [Test]
        public void ClearEnemiesLeavesNoneAndNoScrap()
        {
            var r = Quiet(); var m = r.Mechs[0];
            r.SpawnAt(EnemyKind.Drone, false, m.X + 30, m.Z); r.SpawnAt(EnemyKind.Walker, false, m.X + 30, m.Z + 12);
            for (int i = 0; i < 100; i++) r.Step(null);
            r.Events.Clear();
            r.ClearEnemies();
            Assert.AreEqual(0, r.Enemies.Count); Assert.AreEqual(0, r.Scraps.Count); Assert.AreEqual(0, m.Scrap); Assert.AreEqual(0, m.Kills);
            Assert.AreEqual(0, r.Events.Count(x => x.Type == HlEv.EnemyKilled));
        }
    }
}
