using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D120 (Proposed): wave 5 never piles up. One rule per test. Scripted PilotInput only: the mech stands in the zone and does not shoot (the worst case).
    public class HardlightWave5CapTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        const int Hz = BossStage.Hz;

        static int Minors(Raid r, int bossId)
        {
            int n = 0;
            foreach (var e in r.Enemies) if (e.Alive && e.Id != bossId && e.Kind != EnemyKind.Boss && e.Owner == 0) n++;
            return n;
        }

        // Runs `seconds` from the activation with the mech standing still (god on, no freeze); returns the peak of living wave-5 minors. mow: the team kills each wave
        // minor (not the trickle, not the boss) as it lands, so wave 5's list gets spent.
        static int Peak(int level, int seed, float seconds, out Raid r, bool mow = false)
        {
            r = BossStage.Activate(BossStage.AtApproach(1, level, seed, freeze: false));
            int peak = 0;
            for (int t = 0; t < (int)(seconds * Hz); t++)
            {
                r.Step(BossStage.Frame(r)); r.Events.Clear();
                if (mow) foreach (var e in r.Enemies) if (e.Alive && !e.Dropping && !e.Trickle && e.Id != r.ChargeBossId && e.Kind != EnemyKind.Boss) e.Alive = false;
                peak = Math.Max(peak, Minors(r, r.ChargeBossId));
                Assert.LessOrEqual(Minors(r, r.ChargeBossId), HlTune.Wave5Cap, $"level {level} seed {seed} tick {r.Tick}");
            }
            return peak;
        }

        [Test]
        public void LivingWave5Minors_NeverPassTheCap([Values(1, 3, 5)] int level, [Range(1, 8)] int seed)
        {
            Assert.AreEqual(6, HlTune.Wave5Cap);
            Peak(level, seed, 90f, out _);
        }

        [Test]
        public void TheCap_IsReached_SoTheWaveStillComes()
        {
            Assert.AreEqual(HlTune.Wave5Cap, Peak(3, HlTune.Seed, 30f, out _));
        }

        [Test]
        public void ANewGroup_ComesWhenTwoOrFewerAreLeft()
        {
            var r = BossStage.Activate(BossStage.AtApproach(1, 3, freeze: true));
            while (r.Tick < r.BossLandAt + (int)((HlTune.Wave5First + 10f) * Hz)) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            Assert.AreEqual(HlTune.Wave5Cap, Minors(r, r.ChargeBossId), "the first group filled the cap");
            Assert.Greater(r.Queue.Count, 0, "more of the wave waits");
            int killed = 0;
            foreach (var e in r.Enemies) if (e.Alive && e.Id != r.ChargeBossId && killed < HlTune.Wave5Cap - HlTune.Wave5Refill) { e.Alive = false; killed++; }
            int q = r.Queue.Count;
            for (int t = 0; t < 3 * Hz; t++) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            Assert.Less(r.Queue.Count, q, "a group came at 2 left, well before 20 s");
        }

        [Test]
        public void ANewGroup_ComesAfter20sEvenWithMoreThanTwoLeft()
        {
            var r = BossStage.Activate(BossStage.AtApproach(1, 3, freeze: true));
            while (r.Tick < r.BossLandAt + (int)((HlTune.Wave5First + 10f) * Hz)) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            Assert.AreEqual(HlTune.Wave5Cap, Minors(r, r.ChargeBossId), "the first group is all down");
            int killed = 0;   // leave 3: no refill on the count
            foreach (var e in r.Enemies) if (e.Alive && e.Id != r.ChargeBossId && killed < HlTune.Wave5Cap - 3) { e.Alive = false; killed++; }
            int q = r.Queue.Count;
            for (int t = 0; t < 5 * Hz; t++) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            Assert.AreEqual(q, r.Queue.Count, "3 left: nothing new yet");
            for (int t = 0; t < 10 * Hz; t++) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            Assert.Less(r.Queue.Count, q, "20 s after the last group: the next");
            Assert.LessOrEqual(Minors(r, r.ChargeBossId), HlTune.Wave5Cap, "and it only fills up to the cap");
        }

        [Test]
        public void ApproachLeftovers_AreRecalledAtTheActivation_WithNoPay()
        {
            var r = BossStage.AtApproach(); var m = r.Mechs[0]; r.BwFlat = true;   // GDD-D267: no refill over time
            var d = r.SpawnAt(EnemyKind.Drone, false, r.ExtractX + 80, r.ExtractZ); d.Trickle = true;
            float bw = m.Bw.Value; int scrap = r.Scraps.Count, kills = m.Kills;
            var ev = new List<HlEvent>();
            BossStage.Activate(r, ev);
            Assert.IsFalse(d.Alive);
            var rc = ev.Find(e => e.Type == HlEv.TrickleRecalled);
            Assert.AreEqual(d.Id, rc.A); Assert.AreEqual((int)EnemyKind.Drone, rc.B);
            Assert.IsFalse(ev.Exists(e => e.Type == HlEv.EnemyKilled && e.A == d.Id));
            Assert.AreEqual(bw, m.Bw.Value, 1e-4f); Assert.AreEqual(scrap, r.Scraps.Count); Assert.AreEqual(kills, m.Kills);
        }

        [Test]
        public void TheChargeTrickle_RunsDuringTheFight_AndCountsAgainstTheCap()
        {
            bool was = HlTune.TrickleDuringCharge;
            try
            {
                HlTune.TrickleDuringCharge = true;
                int peak = Peak(1, HlTune.Seed, 150f, out var r, mow: true);
                Assert.AreEqual(ExtractPhase.Boss, r.Phase, "the boss still lives");
                Assert.GreaterOrEqual(r.TrickleFrom, 0, "the trickle started with the boss alive");
                Assert.IsTrue(r.Enemies.Exists(e => e.Alive && e.Trickle), "trickle enemies are down while the boss lives");
                Assert.LessOrEqual(peak, HlTune.Wave5Cap);
            }
            finally { HlTune.TrickleDuringCharge = was; }
        }

        [Test]
        public void TheSwitchOff_ReproducesD112_NoTrickleWhileTheBossLives()
        {
            bool was = HlTune.TrickleDuringCharge;
            try
            {
                HlTune.TrickleDuringCharge = false;
                Peak(1, HlTune.Seed, 150f, out var r, mow: true);
                Assert.AreEqual(0, r.Queue.Count, "the list is spent");
                Assert.AreEqual(ExtractPhase.Boss, r.Phase);
                Assert.AreEqual(-1, r.TrickleFrom);
                Assert.IsFalse(r.Enemies.Exists(e => e.Alive && e.Trickle && !e.Crack));   // GDD-D137: a Crackdown patrol is not the charge trickle
            }
            finally { HlTune.TrickleDuringCharge = was; }
        }

        [Test]
        public void TheWave_StillClears()
        {
            var r = BossStage.Activate(BossStage.AtApproach(1, 3, freeze: false));
            for (int t = 0; t < 120 * Hz && !r.FinalClear && r.Phase == ExtractPhase.Boss; t++)
            {
                r.Step(BossStage.Frame(r)); r.Events.Clear();
                foreach (var e in r.Enemies) if (e.Alive && !e.Dropping && e.Id != r.ChargeBossId && e.Kind != EnemyKind.Boss) { e.Alive = false; }   // the team mows every minor down as it lands
                if (r.BossLanded && r.Queue.Count == 0) { var b = BossStage.Boss(r); if (b != null && !b.Dropping) r.hitEnemy(b, 1e7f, 0, HitKind.Light, Grade.None, true); }
            }
            Assert.AreEqual(0, r.Queue.Count, "the whole list landed");
            Assert.AreNotEqual(ExtractPhase.Boss, r.Phase, "the boss fell, the charge goes on");
        }

        [Test]
        public void TheEnragedSwarm_IsOutsideTheCap()
        {
            var r = BossStage.Activate(BossStage.AtApproach(1, 3, freeze: false));
            while (r.Tick < r.BossLandAt + 10 * Hz) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            var b = BossStage.Boss(r); int before = Minors(r, b.Id);
            var t = r.SpawnAt(EnemyKind.Tick, false, b.X + 5, b.Z); t.Owner = b.Id;
            Assert.AreEqual(before, Minors(r, b.Id)); Assert.AreEqual(before, r.Wave5Minors());
        }

        // A stall the cap could make: the queue waits for kills, and the straggler rule only ran once the queue was empty, so a wave-5 minor out of every mech's reach
        // held the whole wave for ever. A mech that stands still in the zone (scripted input, no autopilot): after the cap has held CloseInAfter seconds every living minor is marked.
        [Test]
        public void ACapHeldQueue_MarksTheLivingMinorsAfterCloseInAfter_SoNothingCanHoldTheWaveForEver()
        {
            var r = BossStage.Activate(BossStage.AtApproach(1, 3, freeze: true));
            while (r.Tick < r.BossLandAt + (int)((HlTune.Wave5First + 8f) * Hz)) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            Assert.AreEqual(HlTune.Wave5Cap, Minors(r, r.ChargeBossId), "the first group filled the cap");
            Assert.Greater(r.Queue.Count, 0, "the rest waits");
            Assert.IsFalse(r.Enemies.Exists(e => e.Alive && e.Marked && e.Id != r.ChargeBossId), "none marked while the wait is young");
            for (int t = 0; t < (int)((HlTune.CloseInAfter + 2f) * Hz); t++) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            foreach (var e in r.Enemies) if (e.Alive && !e.Trickle && e.Id != r.ChargeBossId && e.Kind != EnemyKind.Boss) Assert.IsTrue(e.Marked, $"{e.Kind} {e.Id} is marked and closes in");
        }

        // Review finding 5: a lander killed in its fall (before touch-down) must not park the queue: the groups count from its death.
        [Test]
        public void ALanderKilledBeforeTouchDown_DoesNotParkTheWave()
        {
            var r = BossStage.Activate(BossStage.AtApproach(1, 3, freeze: true));
            Enemy b = null;
            while (b == null || !b.Dropping) { r.Step(BossStage.Frame(r)); r.Events.Clear(); b = BossStage.Boss(r); Assert.Less(r.Tick, r.BossLandAt + 5, "the boss never started to fall"); }
            r.hitEnemy(b, 1e7f, 0, HitKind.Light, Grade.None, true);
            Assert.IsFalse(b.Alive);
            int q = r.Queue.Count;
            for (int t = 0; t < (int)((HlTune.Wave5First + 3f) * Hz); t++) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            Assert.Less(r.Queue.Count, q, "the rest of wave 5 still lands");
        }
    }
}
