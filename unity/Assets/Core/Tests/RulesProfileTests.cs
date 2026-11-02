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
            Assert.AreEqual(3, RulesProfile.Default.Waves[0][0], "the wave table is copied, not shared");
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
