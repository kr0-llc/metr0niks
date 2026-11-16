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

        [Test] public void RestStops_AreSafehouseBazaarAndSalvage_TheRestAreRaids()
        {
            Assert.IsTrue(Ops.IsRestStop(StepKind.Safehouse)); Assert.IsTrue(Ops.IsRestStop(StepKind.Bazaar)); Assert.IsTrue(Ops.IsRestStop(StepKind.Salvage));
            Assert.IsTrue(Ops.IsRaid(StepKind.Uplink)); Assert.IsTrue(Ops.IsRaid(StepKind.Strike)); Assert.IsTrue(Ops.IsRaid(StepKind.Convoy)); Assert.IsTrue(Ops.IsRaid(StepKind.Hold));
        }
    }
}
