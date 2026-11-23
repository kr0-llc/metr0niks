using Hardlight.Runtime;
using NUnit.Framework;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // GDD-D185 (2) with this build's districts (OpFlow.Facts measures them): what the op missions roll. One rule per test.
    public class HardlightMissionModsTests
    {
        static readonly RulesProfile P = RulesProfile.Default;

        static Campaign Op2(int seed)
        {
            var c = new Campaign(CampaignSave.NewCampaign(seed), P);
            c.Save.OpState.Take(Ops.FirstLight);
            return c;
        }

        [Test]
        public void TheUndercity_HasSpansAndABandThreeDeck()
        {
            var f = OpFlow.Facts(DistrictId.Undercity, StepKind.Uplink, 1);
            Assert.GreaterOrEqual(f.Spans, P.ContractSpans); Assert.IsTrue(f.Deck); Assert.IsFalse(f.FurnaceDraft);
        }

        [Test]
        public void TheFoundry_RunsTheFurnaceDraft_ExceptOnItsConvoy()
        {
            Assert.IsTrue(OpFlow.Facts(DistrictId.FoundryBelt, StepKind.Uplink, 2).FurnaceDraft);
            Assert.IsTrue(OpFlow.Facts(DistrictId.FoundryBelt, StepKind.Strike, 2).FurnaceDraft);
            Assert.IsFalse(OpFlow.Facts(DistrictId.FoundryBelt, StepKind.Convoy, 2).FurnaceDraft);
        }

        [Test]
        public void OpTwo_NeverRollsAModifierThatDoesNothing_InThisBuildsFoundry()
        {
            var op = Ops.Get(2);
            for (int seed = 1; seed <= 40; seed++)
                for (int step = 0; step < op.Route.Length; step++)
                {
                    var k = op.Route[step]; if (!Ops.IsRaid(k)) continue;
                    var f = OpFlow.Facts(op.District, k, op.Alert);
                    var p = MissionMods.ForStep(seed * 31, 1, 0, op, step, OpFlow.Facts, P);
                    Assert.IsTrue(MissionMods.Fits(p.Contract, k, f, P), $"seed {seed} step {step} {p.Contract}");
                    Assert.IsTrue(MissionMods.Fits(p.Condition, k, f), $"seed {seed} step {step} {p.Condition}");
                    if (k != StepKind.Convoy) Assert.AreNotEqual(Condition.HeatWave, p.Condition, "Heat wave only on the Foundry's Convoy");
                    Assert.AreEqual(k == StepKind.Uplink, p.Twist != Twist.None, $"seed {seed} step {step} twist");
                }
        }

        [Test]
        public void ThePlan_LeavesTheRaidSeedWhereItWas()
        {
            var c = Op2(17); Assert.IsNull(c.StartOp(2, 17));
            var s = OpFlow.Current(c);
            int before = OpFlow.SeedFor(c, s, 17, null);
            Assert.IsNotNull(OpFlow.PlanFor(c, s, 17));
            Assert.AreEqual(before, OpFlow.SeedFor(c, s, 17, null));
            Assert.AreEqual(OpFlow.RaidSeed(c.Save.OpState.OpSeed, s.Step), before, "the raid seed is still the op seed and step's");
        }

        [Test]
        public void TheClimb_HasNoOpPlan()
        {
            Assert.IsNull(OpFlow.PlanFor(Op2(3), OpStamp.None, 3), "outside an op the climb keeps LevelPlan.For");
        }
    }
}
