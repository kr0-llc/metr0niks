using System;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // The roster beyond drones, walkers and Elites (GDD-D66, GDD-D71) in the wave table, once per profile (TestProfiles):
    // snipers, tick packs and Bulwarks per wave and level, and where a boss takes an Elite's slot. Expected numbers come from the profile.
    [TestFixtureSource(typeof(TestProfiles), nameof(TestProfiles.All))]
    public class RosterTests
    {
        readonly RulesProfile P;
        public RosterTests(RulesProfile profile) { P = profile; }

        static int FirstWave(RulesProfile p, int column)
        {
            for (int w = 1; w <= p.Waves.Length; w++)
            {
                WaveTable.Roster(p, w, 1, out int s, out int t, out int b);
                if ((column == 0 ? s : column == 1 ? t : b) > 0) return w;
            }
            return int.MaxValue;
        }

        [Test]
        public void Roster_LevelOneWaveOneIsOnlyDrones_ForANewPlayer()
        {
            WaveTable.Roster(P, 1, 1, out int s, out int t, out int b);
            Assert.AreEqual(0, s + t + b);
        }

        [Test]
        public void Roster_LevelOneIsTheTableRow()
        {
            for (int w = 1; w <= P.Waves.Length; w++)
            {
                WaveTable.Roster(P, w, 1, out int s, out int t, out int b);
                Assert.AreEqual(P.Roster[w - 1][0], s, "snipers, wave " + w);
                Assert.AreEqual(Math.Min(P.TickCap, P.Roster[w - 1][1]), t, "ticks, wave " + w);
                Assert.AreEqual(P.Roster[w - 1][2], b, "Bulwarks, wave " + w);
            }
        }

        [Test]
        public void Roster_IsIntroducedInOrder_SniperThenTicksThenBulwark()
        {
            int sniper = FirstWave(P, 0), tick = FirstWave(P, 1), bulwark = FirstWave(P, 2);
            Assert.Less(sniper, int.MaxValue); Assert.Less(tick, int.MaxValue); Assert.Less(bulwark, int.MaxValue);
            Assert.LessOrEqual(sniper, tick, "the sniper is met no later than the ticks");
            Assert.Less(tick, bulwark, "ticks before the Bulwark");
        }

        [Test]
        public void Roster_SnipersAndBulwarksFollowTheWalkerCount_TicksTheDroneCount_UnderTheCap()
        {
            int last = P.Waves.Length;
            WaveTable.Roster(P, last, 1, out int s1, out int t1, out int b1);
            WaveTable.Roster(P, last, P.MaxLevel, out int s, out int t, out int b);
            Assert.AreEqual((int)Math.Round(P.Roster[last - 1][0] * LevelScale.WalkerCount(P, P.MaxLevel)), s);
            Assert.AreEqual((int)Math.Round(P.Roster[last - 1][2] * LevelScale.WalkerCount(P, P.MaxLevel)), b);
            Assert.AreEqual(Math.Min(P.TickCap, (int)Math.Round(P.Roster[last - 1][1] * LevelScale.DroneCount(P, P.MaxLevel))), t);
            Assert.GreaterOrEqual(s, s1); Assert.GreaterOrEqual(t, t1); Assert.GreaterOrEqual(b, b1);
            for (int w = 1; w <= last; w++) { WaveTable.Roster(P, w, P.MaxLevel, out _, out int tw, out _); Assert.LessOrEqual(tw, P.TickCap, "ticks are capped"); }
        }

        [Test]
        public void Roster_OvertimeIsWaveFoursRow()
        {
            WaveTable.Roster(P, P.Waves.Length + 1, 1, out int s, out int t, out int b);
            WaveTable.Roster(P, 4, 1, out int s4, out int t4, out int b4);
            Assert.AreEqual(s4, s); Assert.AreEqual(t4, t); Assert.AreEqual(b4, b);
        }

        [Test]
        public void Boss_TakesAnEliteSlot_OnlyOnItsWaveAndFromItsLevel()
        {
            Assert.Greater(P.Bosses.Length, 0, "every profile has at least one boss row");
            foreach (var row in P.Bosses)
            {
                int wave = row[0], from = row[1];
                Assert.IsFalse(WaveTable.HasBoss(P, wave, from - 1), "the level before keeps the Elite");
                Assert.IsTrue(WaveTable.HasBoss(P, wave, from));
                Assert.IsTrue(WaveTable.HasBoss(P, wave, P.MaxLevel));
                Assert.IsFalse(WaveTable.HasBoss(P, P.Waves.Length + 1, P.MaxLevel), "none in Overtime");
            }
            Assert.IsFalse(WaveTable.HasBoss(P, 1, P.MaxLevel), "wave 1 never holds one");
        }

        [Test]
        public void Boss_TheBossWaveHasAnEliteSlotToTake()
        {
            foreach (var row in P.Bosses)
            {
                WaveTable.Counts(P, row[0], row[1], null, out _, out _, out int elites);
                Assert.GreaterOrEqual(elites, 1, "wave " + row[0] + " holds an Elite for the boss to replace");
            }
        }
    }
}
