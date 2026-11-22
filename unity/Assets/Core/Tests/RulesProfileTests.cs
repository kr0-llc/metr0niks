using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    public class RulesProfileTests
    {
        [Test]
        public void With_ChangesTheCopyAndLeavesTheDefault()
        {
            var v = RulesProfile.Default.With(p => { p.RingGood = 0.4f; p.Waves[0][0] = 9; });
            Assert.AreEqual(0.4f, v.RingGood);
            Assert.AreEqual(0.31f, RulesProfile.Default.RingGood);
            Assert.AreEqual(2, RulesProfile.Default.Waves[0][0], "the wave table is copied, not shared");   // GDD-D171: wave 1 has two drones
        }

        [Test]
        public void With_CopiesTheRosterAndBossTablesToo()
        {
            int snipers = RulesProfile.Default.Roster[1][0], bossWave = RulesProfile.Default.Bosses[0][0];
            var v = RulesProfile.Default.With(p => { p.Roster[1][0] = 9; p.Bosses[0][0] = 9; });
            Assert.AreEqual(9, v.Roster[1][0]); Assert.AreEqual(9, v.Bosses[0][0]);
            Assert.AreEqual(snipers, RulesProfile.Default.Roster[1][0], "the roster is copied, not shared");
            Assert.AreEqual(bossWave, RulesProfile.Default.Bosses[0][0], "so are the boss rows");
        }

        [Test]
        public void Features_AreOffUntilSetAndWithCanSwitchThem()
        {
            var off = RulesProfile.Default.With(p => p.Features = Features.None);
            Assert.IsTrue(RulesProfile.Default.Has(Features.AirDash));
            Assert.IsFalse(off.Has(Features.AirDash));
        }
    }
}
