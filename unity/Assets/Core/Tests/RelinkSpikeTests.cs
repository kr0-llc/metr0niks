using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // GDD-D162, GDD-D240 (kr0 2026-12-01: Relink is Bazaar only): the Relink spike bought at the Night Bazaar stall, carried, armed in the solo raid and
    // spent when it fires. Engine-free, one rule per test.
    public class RelinkSpikeTests
    {
        static readonly RulesProfile P = RulesProfile.Default;

        [SetUp] public void EveryStopABazaar() { Ops.ResetBuilt(); Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Defector, false); Stops.SetBuilt(StopType.Bazaar, true); }
        [TearDown] public void Ship() { Ops.ResetBuilt(); Stops.ResetBuilt(); }

        static Campaign AtBazaar(int bank = 2000)
        {
            var c = new Campaign(CampaignSave.NewCampaign(11), P); c.Progress.Take(1);
            Assert.IsNull(c.StartOp(2, 77));
            var op = c.CurrentOp;
            Assert.IsNull(c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = 60f, Present = true, OpId = op.Id, OpStep = c.Progress.Step, Kind = op.Route[c.Progress.Step] }));
            Assert.AreEqual(StopType.Bazaar, c.CurrentStop); c.Save.Bank = bank; return c;
        }

        [Test] public void ItIsCheap_AFlatPrice() => Assert.AreEqual(50, new Campaign(CampaignSave.NewCampaign(1), P).RelinkPrice);

        [Test] public void Buying_PaysAndCarriesOne()
        {
            var c = AtBazaar(); Assert.IsFalse(c.CarriesRelink); Assert.IsTrue(c.RelinkOnSale);
            Assert.IsNull(c.BuyRelink());
            Assert.IsTrue(c.CarriesRelink); Assert.AreEqual(2000 - c.RelinkPrice, c.Save.Bank);
        }

        [Test] public void OneCarriedAtMost() { var c = AtBazaar(); c.BuyRelink(); Assert.IsNotNull(c.BuyRelink()); Assert.AreEqual(2000 - c.RelinkPrice, c.Save.Bank); }
        [Test] public void AShortBank_CannotBuy() { var c = AtBazaar(10); Assert.IsNotNull(c.BuyRelink()); Assert.IsFalse(c.CarriesRelink); Assert.AreEqual(10, c.Save.Bank); }

        [Test] public void ItTakesNoGoodsSlot_TheWeaponStillSells()
        {
            var c = AtBazaar(); Assert.IsNull(c.BuyRelink());
            Assert.IsTrue(c.StallOpen); Assert.IsNull(c.BuyAtStall(0));
        }

        [Test] public void NotAfterWalkingOn_AndNeverAwayFromABazaar()
        {
            var c = AtBazaar(); Assert.IsNull(c.WalkOnFromStall());
            Assert.IsFalse(c.RelinkOnSale); Assert.IsNotNull(c.BuyRelink());
            Assert.IsNotNull(new Campaign(CampaignSave.NewCampaign(1), P).BuyRelink());
        }

        [Test] public void NeverAVow_AndNeverInAChapel()
        {
            foreach (var v in Vows.All) StringAssert.DoesNotContain("relink", v.Name.ToLowerInvariant());
            Assert.AreEqual(0, Vows.KeptMask & CampaignSave.RelinkSpikeBit);
        }

        [Test] public void TheSoloRaid_GetsOneCharge_OnlyWhileCarried()
        {
            var c = AtBazaar(); Assert.AreEqual(0, c.StopRules(null).Relinks);
            c.BuyRelink(); Assert.AreEqual(1, c.StopRules(null).Relinks);
            Assert.IsTrue(c.SpendRelink()); Assert.AreEqual(0, c.StopRules(null).Relinks); Assert.IsFalse(c.SpendRelink(), "spent once");
        }

        [Test] public void Spending_KeepsTheVows()
        {
            var c = AtBazaar(); c.Save.Vows = 1 << 3; c.BuyRelink();
            c.SpendRelink(); Assert.AreEqual(1 << 3, c.Save.Vows);
        }

        [Test] public void ItLastsThroughALoad_AndTheCode_AndValidates()
        {
            var c = AtBazaar(); c.BuyRelink();
            Assert.IsNull(c.Save.Validate(P));
            var again = new Campaign(c.Save, P); Assert.IsTrue(again.CarriesRelink, "the load's vow mask keeps it");
            var code = CampaignCode.Encode(c.Save);
            Assert.IsNull(CampaignCode.Decode(code, P, out var back));
            Assert.IsTrue(new Campaign(back, P).CarriesRelink);
        }

        [Test] public void ANewCampaign_StartsWithout() => Assert.IsFalse(new Campaign(CampaignSave.NewCampaign(5), P).CarriesRelink);
    }
}
