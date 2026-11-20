using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // Co-op revive (GDD Co-op "Partner down and revive"): the price and the armour, one rule per test.
    public class ReviveRuleTests
    {
        [Test]
        public void ReviveAtClear_IsOffByDefault_GDD_D152()
        {
            Assert.IsFalse(RulesProfile.Default.ReviveAtClear, "GDD-D152: no revive at wave clears");
            Assert.IsTrue(RulesProfile.Default.With(p => p.ReviveAtClear = true).ReviveAtClear, "a rare item may turn it on");
        }

        [Test]
        public void Price_Is40AtLevel1_44AtLevel2_56AtLevel5()
        {
            var p = RulesProfile.Default;
            Assert.AreEqual(40, Revive.Price(p, 1));
            Assert.AreEqual(44, Revive.Price(p, 2));
            Assert.AreEqual(48, Revive.Price(p, 3));
            Assert.AreEqual(52, Revive.Price(p, 4));
            Assert.AreEqual(56, Revive.Price(p, 5));
        }

        [Test]
        public void Price_FollowsTheProfilesStep_NotAConstant()
        {
            var drops = RulesProfile.Default.With(p => p.RevivePriceStep = 0.2f);   // kr0's open question 1: follow the scrap drops instead
            Assert.AreEqual(72, Revive.Price(drops, 5));
            var cheap = RulesProfile.Default.With(p => p.RevivePrice = 25f);
            Assert.AreEqual(25, Revive.Price(cheap, 1)); Assert.AreEqual(28, Revive.Price(cheap, 2), "27.5 rounds half up");
        }

        [Test]
        public void Price_BelowLevel1CountsAsLevel1()
        {
            Assert.AreEqual(Revive.Price(RulesProfile.Default, 1), Revive.Price(RulesProfile.Default, 0));
        }

        [Test]
        public void Armor_Is30PercentOfMaxRounded_AtLeastOne()
        {
            var p = RulesProfile.Default;
            Assert.AreEqual(30f, Revive.Armor(p, 100f));
            Assert.AreEqual(41f, Revive.Armor(p, 137f), "41.1 rounds to 41");
            Assert.AreEqual(1f, Revive.Armor(p, 1f), "never below 1");
            var half = RulesProfile.Default.With(q => q.ReviveArmor = 0.5f);
            Assert.AreEqual(41f, Revive.Armor(half, 81f), "40.5 rounds half up, as sim.js Math.round (not half to even)");
        }
    }
}
