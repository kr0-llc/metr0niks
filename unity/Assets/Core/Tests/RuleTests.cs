using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // The shared combat and wave rules, once per profile (TestProfiles). Expected numbers come from the profile.
    [TestFixtureSource(typeof(TestProfiles), nameof(TestProfiles.All))]
    public class RuleTests
    {
        readonly RulesProfile P;
        public RuleTests(RulesProfile profile) { P = profile; }

        // ---- timing ring

        [Test]
        public void Ring_GradesByDistanceFromTheTarget()
        {
            Assert.AreEqual(Grade.Perfect, TimingRing.Judge(P, P.RingTarget));
            Assert.AreEqual(Grade.Perfect, TimingRing.Judge(P, P.RingTarget + P.RingPerfect));
            Assert.AreEqual(Grade.Perfect, TimingRing.Judge(P, P.RingTarget - P.RingPerfect));
            Assert.AreEqual(Grade.Good, TimingRing.Judge(P, P.RingTarget + (P.RingPerfect + P.RingGood) / 2));
            Assert.AreEqual(Grade.Good, TimingRing.Judge(P, P.RingTarget - P.RingGood));
            Assert.AreEqual(Grade.Miss, TimingRing.Judge(P, P.RingTarget + P.RingGood + 0.05f));
            Assert.AreEqual(Grade.Miss, TimingRing.Judge(P, 0f));
        }

        [Test]
        public void Ring_ClosesWhenItReachesTheTargetPlusTheGoodWindow()
        {
            Assert.IsFalse(TimingRing.Closed(P, P.RingTarget));
            Assert.IsTrue(TimingRing.Closed(P, P.RingAutoMiss));
        }

        // ---- ATB

        [Test]
        public void Atb_FillsAtTheMechsRateAndStopsAtFull()
        {
            Assert.AreEqual(Math.Min(P.AtbFill, 1f), Atb.Fill(P, 0f, 1f, 1f, false, false, 1), 1e-5f);
            Assert.AreEqual(P.AtbFill, Atb.Fill(P, P.AtbFill - 0.01f, 5f, 1f, false, false, 1));
            Assert.IsTrue(Atb.Ready(P, P.AtbFill));
            Assert.IsFalse(Atb.Ready(P, P.AtbFill - 0.1f));
        }

        [Test]
        public void Atb_FillsFasterUnderOverclockHeatWaveAndAFullCombo()
        {
            float basic = Atb.Fill(P, 0f, 0.1f, 1f, false, false, 1);
            Assert.AreEqual(basic * P.OverclockMul, Atb.Fill(P, 0f, 0.1f, 1f, true, false, 1), 1e-5f);
            Assert.AreEqual(basic * P.HeatWaveAtb, Atb.Fill(P, 0f, 0.1f, 1f, false, true, 1), 1e-5f);
            Assert.AreEqual(basic * (1 + P.ComboAtbAt4), Atb.Fill(P, 0f, 0.1f, 1f, false, false, P.ComboMax), 1e-5f);
            Assert.AreEqual(basic, Atb.Fill(P, 0f, 0.1f, 1f, false, false, P.ComboMax - 1), 1e-6f, "below the top combo there is no bonus");
        }

        // ---- heat

        [Test]
        public void Heat_DrainsAtTheMechsRateAndNeverBelowZero()
        {
            Assert.AreEqual(50f - P.HeatDrain, Heat.Drained(P, 50f, P.HeatDrain, false, 1f), 1e-4f);
            Assert.AreEqual(0f, Heat.Drained(P, 5f, P.HeatDrain, false, 10f));
            Assert.AreEqual(50f - P.HeatDrain * P.HeatWaveDrain, Heat.Drained(P, 50f, P.HeatDrain, true, 1f), 1e-4f);
        }

        [Test]
        public void Heat_AnOverheatEmptiesTheBarInTheLockoutTime()
        {
            Assert.AreEqual(100f - 100f * 0.5f, Heat.DrainedWhileLocked(P, 100f, P.HeatLockout * 0.5f), 1e-3f);
            Assert.AreEqual(0f, Heat.DrainedWhileLocked(P, 100f, P.HeatLockout));
        }

        // ---- combo

        [Test]
        public void Combo_RisesToTheMaxAndNoFurther()
        {
            int c = 1;
            for (int i = 0; i < P.ComboMax + 3; i++) c = Combo.AfterPerfect(P, c);
            Assert.AreEqual(P.ComboMax, c);
            Assert.AreEqual(2, Combo.AfterPerfect(P, 1));
        }

        [Test]
        public void Combo_ExpiresAfterTheDecayTime_AndEachStepAddsScrap()
        {
            Assert.IsFalse(Combo.Expired(P, P.ComboDecay - 0.01f));
            Assert.IsTrue(Combo.Expired(P, P.ComboDecay));
            Assert.AreEqual(0f, Combo.ScrapBonus(P, 1));
            Assert.AreEqual(P.ComboStep * (P.ComboMax - 1), Combo.ScrapBonus(P, P.ComboMax), 1e-6f);
        }

        // ---- scrap

        static ScrapPayout.Kill Plain(int level = 1) => new ScrapPayout.Kill { Rolled = 10, EliteMul = 1f, Level = level, Combo = 1 };

        [Test]
        public void Scrap_ANormalKillPaysItsShare_APerfectHeavyKillPaysTheFullRate()
        {
            Assert.AreEqual((int)Math.Round(10 * P.NormalKillScrap), ScrapPayout.Cubes(P, Plain()));
            var perfect = Plain(); perfect.PerfectHeavy = true;
            Assert.AreEqual((int)Math.Round(10 * P.PerfectKillScrap), ScrapPayout.Cubes(P, perfect));
        }

        [Test]
        public void Scrap_ElitesLevelsStormOvertimeComboAndCollapseAllAddUp()
        {
            var k = Plain(2); k.EliteMul = 1.5f; k.ScrapStorm = true; k.Overtime = true; k.Combo = P.ComboMax; k.CollapseKill = true;
            float mul = P.NormalKillScrap * 1.5f * LevelScale.Scrap(P, 2) * P.ScrapStormMul * P.OvertimeScrap;
            float pct = P.ComboStep * (P.ComboMax - 1) + P.CollapseKillBonus;
            Assert.AreEqual((int)Math.Round(10 * mul * (1 + pct)), ScrapPayout.Cubes(P, k));
        }

        [Test]
        public void Scrap_ATrickleKillPaysHalf_RoundedOnce()
        {
            var k = Plain(); k.Trickle = true;   // 10 rolled x 0.5 normal x 0.5 trickle = 2.5, rounded once (rounding the half pay again would give 3)
            Assert.AreEqual((int)Math.Round(10 * P.NormalKillScrap * P.TrickleScrap), ScrapPayout.Cubes(P, k));
            var perfect = Plain(); perfect.Rolled = 5; perfect.PerfectHeavy = true; perfect.Trickle = true;
            Assert.AreEqual((int)Math.Round(5 * P.PerfectKillScrap * P.TrickleScrap), ScrapPayout.Cubes(P, perfect));
        }

        // ---- waves

        [Test]
        public void Waves_LevelOneIsTheTable_AndLevelsScaleByRole()
        {
            WaveTable.Counts(P, 1, 1, null, out int d, out int w, out int e);
            Assert.AreEqual(Math.Min(P.DroneCap, P.Waves[0][0]), d); Assert.AreEqual(P.Waves[0][1], w); Assert.AreEqual(P.Waves[0][2], e);
            int last = P.Waves.Length;
            WaveTable.Counts(P, last, 3, null, out d, out w, out _);
            Assert.AreEqual((int)Math.Round(P.Waves[last - 1][1] * LevelScale.WalkerCount(P, 3)), w);
            Assert.LessOrEqual(d, P.DroneCap, "drones are capped");
        }

        [Test]
        public void Waves_OvertimeIsWaveFourPlusOneWalkerAndNoElite()
        {
            Assert.IsFalse(WaveTable.IsOvertime(P, P.Waves.Length));
            Assert.IsTrue(WaveTable.IsOvertime(P, P.Waves.Length + 1));
            WaveTable.Counts(P, P.Waves.Length + 1, 1, null, out int d, out int w, out int e);
            Assert.AreEqual(Math.Min(P.DroneCap, P.Waves[3][0]), d);
            Assert.AreEqual(P.Waves[3][1] + 1, w);
            Assert.AreEqual(0, e);
        }

        [Test]
        public void Waves_ScrapStormAddsADroneUnderTheCap_AndTheEliteTwistOnlyOnWaveFour()
        {
            var storm = new LevelPlan { Condition = Condition.ScrapStorm, Twist = Twist.DeeperInsertion };
            WaveTable.Counts(P, 1, 1, null, out int plain, out _, out _);
            WaveTable.Counts(P, 1, 1, storm, out int stormed, out _, out _);
            Assert.AreEqual(Math.Min(P.DroneCap, plain + 1), stormed);
            var twist = new LevelPlan { Condition = Condition.HeatWave, Twist = Twist.Wave4Elite };
            WaveTable.Counts(P, 4, 1, null, out _, out _, out int e0); WaveTable.Counts(P, 4, 1, twist, out _, out _, out int e1);
            Assert.AreEqual(e0 + 1, e1);
            WaveTable.Counts(P, 3, 1, null, out _, out _, out e0); WaveTable.Counts(P, 3, 1, twist, out _, out _, out e1);
            Assert.AreEqual(e0, e1);
        }

        // ---- pods

        [Test]
        public void Pods_AreSortedInsideTheWindow_OneOrTwoAWave_AlwaysTwoFromTheSetLevel()
        {
            var rng = new SplitMix(5); var times = new List<float>();
            for (int i = 0; i < 50; i++)
            {
                PodRules.PlanTimes(P, 1, ref rng, times);
                Assert.That(times.Count, Is.InRange(1, 2));
                foreach (var t in times) Assert.That(t, Is.InRange(P.PodWindowLo, P.PodWindowHi));
                for (int k = 1; k < times.Count; k++) Assert.GreaterOrEqual(times[k], times[k - 1]);
                PodRules.PlanTimes(P, P.PodTwoFrom, ref rng, times);
                Assert.AreEqual(2, times.Count);
            }
        }

        [Test]
        public void Pods_TheSameSeedPlansTheSamePods_AndTheTypeFollowsTheOdds()
        {
            var a = new SplitMix(9); var b = new SplitMix(9); var ta = new List<float>(); var tb = new List<float>();
            PodRules.PlanTimes(P, 1, ref a, ta); PodRules.PlanTimes(P, 1, ref b, tb);
            CollectionAssert.AreEqual(ta, tb);
            var rng = new SplitMix(3); int repairs = 0;
            for (int i = 0; i < 2000; i++) if (PodRules.RollType(P, ref rng) == PodType.Repair) repairs++;
            Assert.AreEqual(P.PodRepairOdds, repairs / 2000f, 0.05f);
        }
    }
}
