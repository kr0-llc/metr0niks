using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // The op table and its unlock graph (campaign spec section 4, GDD-D123/D124; Foundry Belt build plan slice 1).
    public class OpsTests
    {
        static uint Bits(params int[] ids) { uint b = 0; foreach (int id in ids) b |= Ops.Bit(id); return b; }

        [Test] public void TheTable_HasFourOpsInStoryOrder_EachOnItsOwnDistrict_EachEndingInAnUplinkRaid()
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
            Assert.IsNull(Ops.Get(0)); Assert.IsNull(Ops.Get(5));
            Assert.AreEqual(4, Ops.Count, "GDD-D172: Undercity, Foundry Belt, Ministry Core, Glass Quarter");
        }

        [Test] public void Op1_IsTheUndercity_LiberationThenAStopThenTheUplinkRaid()   // GDD-D210
        {
            var op = Ops.Get(Ops.FirstLight);
            Assert.AreEqual(DistrictId.Undercity, op.District); Assert.AreEqual(1, op.Alert);
            CollectionAssert.AreEqual(new[] { StepKind.Liberation, StepKind.Unknown, StepKind.Uplink }, op.Route); Assert.IsEmpty(op.Requires);
            Assert.AreEqual(OpBoss.Juggernaut, op.Boss);
        }

        [Test] public void Op2_IsTheFoundryBelt_AsTheTable()
        {
            var op = Ops.Get(2);
            Assert.AreEqual(DistrictId.FoundryBelt, op.District); Assert.AreEqual(2, op.Alert);
            CollectionAssert.AreEqual(new[] { StepKind.Convoy, StepKind.Unknown, StepKind.Strike, StepKind.Unknown, StepKind.Uplink }, op.Route);
            Assert.AreEqual(OpBoss.Warden, op.Boss); Assert.AreEqual(DistrictRule.FurnaceDraft, op.Rule);   // GDD-D187
        }

        // GDD-D153 (1): routes are data; every step that is not a mission is an Unknown stop ("?"). S = Sabotage (StepKind.Strike), ? = Unknown.
        [Test] public void TheRoutes_AreGddD153s()
        {
            const StepKind S = StepKind.Strike, C = StepKind.Convoy, Q = StepKind.Unknown, U = StepKind.Uplink, L = StepKind.Liberation;
            CollectionAssert.AreEqual(new[] { L, Q, U }, Ops.Get(1).Route, "op 1 Undercity: Liberation, ?, Uplink (GDD-D210)");
            CollectionAssert.AreEqual(new[] { C, Q, S, Q, U }, Ops.Get(2).Route, "op 2 Foundry Belt: Convoy, ?, Sabotage, ?, Uplink");
            CollectionAssert.AreEqual(new[] { S, Q, C, Q, S, U }, Ops.Get(3).Route, "op 3 Ministry Core: Sabotage, ?, Convoy, ?, Sabotage, Uplink");
            CollectionAssert.AreEqual(new[] { S, Q, C, Q, U }, Ops.Get(4).Route, "op 4 Glass Quarter: Sabotage, ?, Convoy, ?, Uplink");
        }

        [Test] public void NoKnownStopsRemain_TheStepKindsAreFiveMissionsAndTheUnknownStop()
        {
            CollectionAssert.AreEqual(new[] { StepKind.Uplink, StepKind.Strike, StepKind.Convoy, StepKind.Unknown, StepKind.Hold, StepKind.Liberation }, (StepKind[])System.Enum.GetValues(typeof(StepKind)));
            Assert.AreEqual(3, (int)StepKind.Unknown); Assert.AreEqual(4, (int)StepKind.Hold);   // the co-op op kind byte (HlBuild.Protocol 28)
            Assert.AreEqual(5, (int)StepKind.Liberation);   // appended (GDD-D210, HlBuild.Protocol 110)
        }

        [Test] public void Liberation_IsABuiltRaidKind() { Assert.IsTrue(Ops.KindBuilt(StepKind.Liberation)); Assert.IsTrue(Ops.IsRaid(StepKind.Liberation)); Assert.IsTrue(Ops.Startable(Ops.FirstLight)); }

        [Test] public void OnlyALostOp1Uplink_RestartsAtItsStep()   // GDD-D210 (GF-3 default)
        {
            Assert.AreEqual(2, Ops.LossRestartStep(1, 2), "op 1's Uplink raid");
            Assert.AreEqual(0, Ops.LossRestartStep(1, 0), "op 1's Liberation: the op starts over");
            Assert.AreEqual(0, Ops.LossRestartStep(2, 4), "op 2's Uplink: the op starts over (GDD-D158 (4))");
        }

        [Test] public void TheAlerts_Are1_2_4_5_AndTheDistrictsRunInStoryOrder_GddD172()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 4, 5 }, System.Array.ConvertAll(Ops.All, o => o.Alert));
            CollectionAssert.AreEqual(new[] { DistrictId.Undercity, DistrictId.FoundryBelt, DistrictId.MinistryCore, DistrictId.GlassQuarter }, System.Array.ConvertAll(Ops.All, o => o.District));
            Assert.AreEqual(4, System.Enum.GetValues(typeof(DistrictId)).Length, "no Night Bazaar or Stacks district");
        }

        [Test] public void TheUnlockGraph_IsALine_1_Then2_Then3_Then4()
        {
            Assert.AreEqual(Bits(1), Ops.UnlockedBy(0));
            Assert.AreEqual(Bits(1, 2), Ops.UnlockedBy(Bits(1)));
            Assert.AreEqual(Bits(1, 2, 3), Ops.UnlockedBy(Bits(1, 2)));
            Assert.AreEqual(Bits(1, 2, 4), Ops.UnlockedBy(Bits(1, 3)), "each op needs only the one before it");
            Assert.AreEqual(Ops.AllBits, Ops.UnlockedBy(Bits(1, 2, 3)));
            Assert.IsFalse(Ops.Unlockable(0, Ops.AllBits)); Assert.IsFalse(Ops.Unlockable(5, Ops.AllBits));
        }

        [Test] public void Bits_AreOpNAtBitNMinus1_AndNothingPastOp4()
        {
            Assert.AreEqual(1u, Ops.Bit(1)); Assert.AreEqual(8u, Ops.Bit(4));
            Assert.AreEqual(0u, Ops.Bit(0)); Assert.AreEqual(0u, Ops.Bit(5)); Assert.AreEqual(15u, Ops.AllBits);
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

        [Test] public void UplinkStrikeConvoyAndTheUnknownStop_AreBuiltToday_HoldIsNot()
        {
            Ops.ResetBuilt();
            foreach (StepKind k in System.Enum.GetValues(typeof(StepKind))) Assert.AreEqual(k != StepKind.Hold, Ops.KindBuilt(k), k.ToString());
            for (int id = 1; id <= Ops.Count; id++) Assert.IsNull(Ops.FirstUnbuilt(id), "op " + id + ": every kind on its route is built");
            Assert.IsNull(Ops.FirstUnbuilt(99)); Assert.IsNull(Ops.UnbuiltKinds(2));
            Ops.SetBuilt(StepKind.Strike, false);
            try { Assert.AreEqual(StepKind.Strike, Ops.FirstUnbuilt(2)); Assert.AreEqual("Sabotage", Ops.UnbuiltKinds(2)); Assert.IsFalse(Ops.Startable(2)); }
            finally { Ops.ResetBuilt(); }
        }

        // GDD-D153 (1): only two districts are built; an op whose district is not built reads NOT BUILT YET and cannot start.
        [Test] public void TheDistrictGate_OnlyTheUndercityAndTheFoundryBeltAreBuilt()
        {
            Ops.ResetBuilt();
            foreach (DistrictId d in System.Enum.GetValues(typeof(DistrictId))) Assert.AreEqual(d == DistrictId.Undercity || d == DistrictId.FoundryBelt, Ops.DistrictBuilt(d), d.ToString());
            Assert.IsTrue(Ops.Startable(1)); Assert.IsTrue(Ops.Startable(2));
            for (int id = 3; id <= Ops.Count; id++) Assert.IsFalse(Ops.Startable(id), "op " + id + "'s district is not built");
            Assert.IsFalse(Ops.DistrictBuilt((DistrictId)0)); Assert.IsFalse(Ops.DistrictBuilt((DistrictId)5));
        }

        [Test] public void StartOp_RefusesAnOpWhoseDistrictIsNotBuilt_AndStartsItOnceItIs()
        {
            Ops.ResetBuilt();
            try
            {
                var c = new Campaign(CampaignSave.NewCampaign(7)); c.Progress.Take(1);
                c.Progress.Take(2);
                var err = c.StartOp(3); StringAssert.Contains("not built yet", err); StringAssert.Contains("district", err);
                Assert.IsFalse(c.Progress.InOp); Assert.AreEqual(0, c.Progress.Run, "a refused start is no run"); Assert.IsNull(c.Save.Validate(RulesProfile.Default));
                Ops.SetDistrictBuilt(DistrictId.MinistryCore, true);
                Assert.IsNull(c.StartOp(3)); Assert.IsTrue(c.Progress.InOp);
            }
            finally { Ops.ResetBuilt(); }
        }

        [Test] public void BuildEverything_OpensEveryOp_AndResetBuilt_PutsBothTablesBack()
        {
            try
            {
                Ops.BuildEverything();
                for (int id = 1; id <= Ops.Count; id++) Assert.IsTrue(Ops.Startable(id), "op " + id);
                Assert.IsTrue(Ops.KindBuilt(StepKind.Hold));
            }
            finally { Ops.ResetBuilt(); }
            Assert.IsFalse(Ops.KindBuilt(StepKind.Hold)); Assert.IsFalse(Ops.DistrictBuilt(DistrictId.GlassQuarter));
        }

        [Test] public void AnOpsSeed_IsFixedByTheBaseAndTheOp_AndInRange()
        {
            for (int id = 1; id <= Ops.Count; id++)
            {
                int s = Ops.SeedFor(4242, id);
                Assert.AreEqual(s, Ops.SeedFor(4242, id)); Assert.That(s, Is.InRange(1, CampaignSave.MaxSeed));
            }
        }

        [Test] public void TheOnlyStop_IsTheUnknownStop_TheRestAreMissions()
        {
            Assert.IsTrue(Ops.IsRestStop(StepKind.Unknown)); Assert.IsFalse(Ops.IsRaid(StepKind.Unknown));
            Assert.IsTrue(Ops.IsRaid(StepKind.Uplink)); Assert.IsTrue(Ops.IsRaid(StepKind.Strike)); Assert.IsTrue(Ops.IsRaid(StepKind.Convoy)); Assert.IsTrue(Ops.IsRaid(StepKind.Hold));
        }
    }
}
