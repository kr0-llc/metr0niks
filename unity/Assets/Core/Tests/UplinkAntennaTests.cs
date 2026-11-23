using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // The Uplink antenna (GDD Parts list, Netsight): the part row, the cost rule and the stat flag. The Bandwidth gain is in Hardlight.Tests.
    public class UplinkAntennaTests
    {
        static readonly RulesProfile P = RulesProfile.Default;

        [Test]
        public void TheRow_IsAShoulderRare55_Weight6_NoActive_NetsightLane()
        {
            var a = Parts.Get("uplink");
            Assert.AreEqual((Slot.Shoulder, Rarity.Rare, 55, 6f), (a.Slot, a.Rarity, a.Cost, a.Weight));
            Assert.IsTrue(a.Uplink); Assert.AreEqual(ActiveKind.None, a.Active); Assert.IsFalse(a.IsWeapon); Assert.AreEqual(Lanes.Netsight, a.Lanes);
            Assert.AreEqual(Parts.All.Length - 1, Parts.IndexOf("uplink"), "appended last: every older part index keeps its place");
        }

        [Test]
        public void Cost_WithoutTheAntenna_IsUnchanged()
        {
            CollectionAssert.AreEqual(new[] { 40, 34, 28 }, new[] { NetsightRules.Cost(40, 1), NetsightRules.Cost(40, 2), NetsightRules.Cost(40, 3) });
            Assert.AreEqual(NetsightRules.Cost(25, 2), NetsightRules.Cost(25, 2, false));
        }

        [Test]
        public void Cost_WithTheAntenna_IsTwentyPercentLessAfterTheUpgrade_HalfUp()
        {
            foreach (var (b, want) in new[] { (40, new[] { 32, 27, 22 }), (25, new[] { 20, 17, 14 }), (50, new[] { 40, 34, 28 }), (20, new[] { 16, 14, 11 }) })
                for (int mk = 1; mk <= 3; mk++) Assert.AreEqual(want[mk - 1], NetsightRules.Cost(b, mk, true), $"base {b} Mk {mk}");
        }

        [Test]
        public void TheShoulderSlot_IsSingle_FittingTheAntennaDropsTheMortar()
        {
            var s = CampaignSave.NewCampaign(7); s.Bank = 1000; var c = new Campaign(s, P);
            Assert.IsNull(c.Buy("mortar")); Assert.IsNull(c.Fit(Slot.Shoulder, "mortar")); Assert.AreEqual("mortar", c.FittedIn(Slot.Shoulder));
            Assert.IsNull(c.Buy("uplink")); Assert.IsNull(c.Fit(Slot.Shoulder, "uplink")); Assert.AreEqual("uplink", c.FittedIn(Slot.Shoulder));
            Assert.IsTrue(c.ToLoadout().Derive(P).Uplink); Assert.AreEqual(ActiveKind.None, c.ToLoadout().Derive(P).Active);
            Assert.IsNull(c.Fit(Slot.Shoulder, "mortar")); Assert.IsFalse(c.ToLoadout().Derive(P).Uplink);
        }

        [Test]
        public void TheAntenna_AddsSixWeight()
        {
            var a = Loadout.Starter(); var b = Loadout.Starter(); b.Fitted[(int)Slot.Shoulder] = "uplink";
            Assert.AreEqual(a.Derive(P).Weight + 6f, b.Derive(P).Weight, 1e-4f);
        }

        [Test]
        public void TheAntenna_IsForSaleFromLevelOne()
        {
            var s = CampaignSave.NewCampaign(7); s.Bank = Parts.Price(Parts.Get("uplink"), P); var c = new Campaign(s, P);
            Assert.AreEqual(1, s.Highest); Assert.IsTrue(c.CanBuy("uplink"));
        }
    }
}
