using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // The op table and its unlock graph (campaign spec section 4, GDD-D123/D124; Foundry Belt build plan slice 1).
    public class OpsTests
    {
        static uint Bits(params int[] ids) { uint b = 0; foreach (int id in ids) b |= Ops.Bit(id); return b; }

        [Test] public void TheTable_HasSixOpsInIdOrder_EachOnItsOwnDistrict_EachEndingInAnUplinkRaid()
        {
            Assert.AreEqual(Ops.Count, Ops.All.Length);
            for (int i = 0; i < Ops.All.Length; i++)
            {
                var op = Ops.All[i];
                Assert.AreEqual(i + 1, op.Id); Assert.AreSame(op, Ops.Get(op.Id));
                Assert.AreEqual(op.Id, (int)op.District, "op n is district n");
                Assert.AreEqual(StepKind.Uplink, op.Route[op.Route.Length - 1], $"op {op.Id} ends in its uplink raid");
                Assert.IsTrue(Ops.IsRaid(op.Route[0]), $"op {op.Id} starts with a raid");
                Assert.That(op.Alert, Is.InRange(1, 5));
            }
            Assert.IsNull(Ops.Get(0)); Assert.IsNull(Ops.Get(7));
        }

        [Test] public void Op1_IsFirstLight_TheUndercitysUplinkRaidAsToday()
        {
            var op = Ops.Get(Ops.FirstLight);
            Assert.AreEqual(DistrictId.Undercity, op.District); Assert.AreEqual(1, op.Alert);
            CollectionAssert.AreEqual(new[] { StepKind.Uplink }, op.Route); Assert.IsEmpty(op.Requires);
            Assert.AreEqual(OpBoss.Juggernaut, op.Boss);
        }

        [Test] public void Op2_IsTheFoundryBelt_AsTheTable()
        {
            var op = Ops.Get(2);
            Assert.AreEqual(DistrictId.FoundryBelt, op.District); Assert.AreEqual(2, op.Alert);
            CollectionAssert.AreEqual(new[] { StepKind.Convoy, StepKind.Safehouse, StepKind.Strike, StepKind.Safehouse, StepKind.Uplink }, op.Route);
            Assert.AreEqual(OpBoss.SniperTeam, op.Boss); Assert.AreEqual(DistrictRule.FurnaceDraft, op.Rule);
        }

        [Test] public void TheAlerts_Are1_2_2_3_4_5()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 2, 3, 4, 5 }, System.Array.ConvertAll(Ops.All, o => o.Alert));
        }

        [Test] public void TheUnlockGraph_Is1_Then2And3_Then4NeedingBoth_Then5_Then6()
        {
            Assert.AreEqual(Bits(1), Ops.UnlockedBy(0));
            Assert.AreEqual(Bits(1, 2, 3), Ops.UnlockedBy(Bits(1)));
            Assert.AreEqual(Bits(1, 2, 3), Ops.UnlockedBy(Bits(1, 2)), "op 4 needs both 2 and 3");
            Assert.AreEqual(Bits(1, 2, 3), Ops.UnlockedBy(Bits(1, 3)), "op 4 needs both 2 and 3");
            Assert.AreEqual(Bits(1, 2, 3, 4), Ops.UnlockedBy(Bits(1, 2, 3)));
            Assert.AreEqual(Bits(1, 2, 3, 4, 5), Ops.UnlockedBy(Bits(1, 2, 3, 4)));
            Assert.AreEqual(Ops.AllBits, Ops.UnlockedBy(Bits(1, 2, 3, 4, 5)));
            Assert.IsFalse(Ops.Unlockable(0, Ops.AllBits)); Assert.IsFalse(Ops.Unlockable(7, Ops.AllBits));
        }

        [Test] public void Bits_AreOpNAtBitNMinus1_AndNothingPastOp6()
        {
            Assert.AreEqual(1u, Ops.Bit(1)); Assert.AreEqual(32u, Ops.Bit(6));
            Assert.AreEqual(0u, Ops.Bit(0)); Assert.AreEqual(0u, Ops.Bit(7)); Assert.AreEqual(63u, Ops.AllBits);
        }

        // The RulesProfile Campaign block's defaults, pinned to the Foundry Belt build plan section 13 (TDD-D41): changing one is
        // one line there plus one line here. MinStartArmorFrac is exploit-hunter EX-5; SalvageAlertUp is campaign spec section 5.
        [Test] public void Defaults_MatchThePlan()
        {
            var d = RulesProfile.Default;
            Assert.AreEqual(4, d.RepairPerScrap); Assert.AreEqual(0.60f, d.SweepPay); Assert.IsTrue(d.CratePerOp); Assert.AreEqual(5, d.MaxAlert);
            Assert.AreEqual(80, d.ConvoyDelivery); Assert.AreEqual(25, d.ChargePay); Assert.AreEqual(15, d.QuietPay);
            Assert.AreEqual(0f, d.MinStartArmorFrac, "kr0 2026-11-18: no start-armour floor"); Assert.AreEqual(1, d.SalvageAlertUp);
        }

        // ---- no stand-ins (kr0 2026-11-18, q-foundry-standin-pay): the table of built step kinds

        [Test] public void UplinkStrikeConvoyAndTheSafehouse_AreBuiltToday()
        {
            Ops.ResetBuilt();
            foreach (StepKind k in System.Enum.GetValues(typeof(StepKind))) Assert.AreEqual(k == StepKind.Uplink || k == StepKind.Strike || k == StepKind.Safehouse || k == StepKind.Convoy, Ops.KindBuilt(k), k.ToString());
            Assert.IsTrue(Ops.Startable(1)); Assert.IsTrue(Ops.Startable(2), "op 2: Convoy, Safehouse, Strike, Safehouse, Uplink are all built");
            foreach (int id in new[] { 3, 4, 5 }) Assert.IsFalse(Ops.Startable(id), "op " + id);
            Assert.AreEqual(StepKind.Bazaar, Ops.FirstUnbuilt(3)); Assert.AreEqual(StepKind.Salvage, Ops.FirstUnbuilt(4)); Assert.IsNull(Ops.FirstUnbuilt(2)); Assert.IsNull(Ops.FirstUnbuilt(99));
            Assert.AreEqual("Bazaar", Ops.UnbuiltKinds(3)); Assert.IsNull(Ops.UnbuiltKinds(2));
        }

        [Test] public void StartOp_RefusesAnUnbuiltOp_AndStartsItOnceItsKindsAreBuilt()
        {
            Ops.ResetBuilt();
            try
            {
                var c = new Campaign(CampaignSave.NewCampaign(7)); c.Progress.Take(1);
                c.Progress.Take(2);
                var err = c.StartOp(3); StringAssert.Contains("not built yet", err); StringAssert.Contains("Bazaar", err);
                Assert.IsFalse(c.Progress.InOp); Assert.IsNull(c.Save.Validate(RulesProfile.Default));
                Ops.SetBuilt(StepKind.Bazaar, true);
                Assert.IsNull(c.StartOp(3)); Assert.IsTrue(c.Progress.InOp);
            }
            finally { Ops.ResetBuilt(); }
        }

        [Test] public void AnOpsSeed_IsFixedByTheBaseAndTheOp_AndInRange()
        {
            for (int id = 1; id <= Ops.Count; id++)
            {
                int s = Ops.SeedFor(4242, id);
                Assert.AreEqual(s, Ops.SeedFor(4242, id)); Assert.That(s, Is.InRange(1, CampaignSave.MaxSeed));
            }
        }

        [Test] public void RestStops_AreSafehouseBazaarAndSalvage_TheRestAreRaids()
        {
            Assert.IsTrue(Ops.IsRestStop(StepKind.Safehouse)); Assert.IsTrue(Ops.IsRestStop(StepKind.Bazaar)); Assert.IsTrue(Ops.IsRestStop(StepKind.Salvage));
            Assert.IsTrue(Ops.IsRaid(StepKind.Uplink)); Assert.IsTrue(Ops.IsRaid(StepKind.Strike)); Assert.IsTrue(Ops.IsRaid(StepKind.Convoy)); Assert.IsTrue(Ops.IsRaid(StepKind.Hold));
        }
    }
}
