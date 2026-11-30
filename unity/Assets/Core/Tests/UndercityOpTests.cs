using System.Collections.Generic;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // GDD-D210 (Accepted by kr0 2026-11-29): the Undercity's op runs Liberation (the mission First Light), then an Unknown stop (the normal
    // random draw of stop types, kr0: "keep it random selection of ?"), then the Uplink raid. Only the Uplink raid takes the node and opens
    // op 2; a lost mission, the Liberation or the Uplink raid, loses the op run (kr0 2026-11-30, GDD-D158: step 0, a new run, full armour, a
    // fresh meter; the GF-3 retry at the Uplink step is gone, and a save or code still waiting for it loads as a lost op); a Sweep plays all three steps; the Liberation draws no twist (GF-6); saves and codes moved a version. Engine-free, one rule per test.
    public class UndercityOpTests
    {
        static readonly RulesProfile P = RulesProfile.Default;
        const int Liberation = 0, Stop = 1, Uplink = 2;

        [TearDown] public void ShipTheTables() { Ops.ResetBuilt(); Stops.ResetBuilt(); }

        static Campaign Fresh() => new Campaign(CampaignSave.NewCampaign(7), P);
        static Campaign Started() { var c = Fresh(); Assert.IsNull(c.StartOp(Ops.FirstLight, 4321)); return c; }
        static RaidResult Out(Campaign c, float armourEnd = 60f, int scrap = 0)
        {
            var op = c.CurrentOp;
            return new RaidResult { Scrap = scrap, MaxArmor = 100f, ArmorEnd = armourEnd, Present = true, OpId = op?.Id ?? 0, OpStep = c.Progress.Step, Kind = op != null ? op.Route[c.Progress.Step] : StepKind.Uplink };
        }
        static string Extract(Campaign c, float armourEnd = 60f, int scrap = 0) => c.CompleteRaid(Out(c, armourEnd, scrap));
        static Campaign AtUplink() { var c = Started(); Assert.IsNull(Extract(c)); Assert.IsNull(c.LeaveRestStop()); return c; }

        [Test] public void TheOp_StartsAtTheLiberation()
        {
            var c = Started();
            Assert.AreEqual(Liberation, c.Progress.Step); Assert.AreEqual(StepKind.Liberation, c.CurrentStep); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void ALiberationExtract_GoesOnToTheStop_AndSavesThere()
        {
            var c = Started(); Assert.IsNull(Extract(c));
            Assert.IsTrue(c.AtRestStop); Assert.AreEqual(Stop, c.Progress.Step); Assert.AreEqual(Stop, c.Progress.Checkpoint, "the stop is the checkpoint");
            Assert.IsTrue(c.CurrentStop.HasValue); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void TheStop_IsTheNormalRandomDraw_NotAlwaysAChapel()
        {
            var seen = new HashSet<StopType>();
            var route = Ops.Get(Ops.FirstLight).Route;
            for (int run = 1; run <= 60; run++) seen.Add(Stops.TypeAt(Ops.SeedFor(31, Ops.FirstLight), run, route, Stop).Value);
            Assert.AreEqual(Stops.TypeCount, seen.Count, "every built stop type turns up on op 1");
        }

        [Test] public void LeavingTheStop_PlaysTheUplinkRaid()
        {
            var c = AtUplink();
            Assert.AreEqual(Uplink, c.Progress.Step); Assert.AreEqual(StepKind.Uplink, c.CurrentStep); Assert.IsFalse(c.Progress.IsDone(1));
        }

        [Test] public void TheLiberation_NeitherTakesTheNode_NorOpensOp2()
        {
            var c = Started(); Assert.IsNull(Extract(c));
            Assert.IsFalse(c.Progress.IsDone(1)); Assert.IsFalse(c.Progress.IsUnlocked(2)); Assert.IsTrue(c.Progress.InOp);
        }

        [Test] public void TheUplinkRaid_TakesTheNode_AndOpensOp2()
        {
            var c = AtUplink(); Assert.IsNull(Extract(c));
            Assert.IsTrue(c.Progress.IsDone(1)); Assert.IsTrue(c.Progress.IsUnlocked(2)); Assert.IsFalse(c.Progress.InOp); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void ALostUplinkRaid_LosesTheOpRun_BackToTheLiberation_AtFullArmour()   // kr0 2026-11-30: "Losing a mission means you lose the OP run"
        {
            var c = AtUplink(); c.Progress.CarriedArmor = 10; int run = c.Progress.Run;
            c.BeginRaid(9, 1, Uplink); c.LoseOp();
            Assert.AreEqual(Liberation, c.Progress.Step); Assert.AreEqual(0, c.Progress.Checkpoint); Assert.AreEqual(run + 1, c.Progress.Run);
            Assert.AreEqual(c.MaxArmorNow(), c.ArmorNow()); Assert.IsTrue(c.Progress.InOp);
            Assert.IsTrue(c.Progress.StepPaid(1, Liberation), "First Light stays paid (a replay pays at Sweep rates, EX-1)"); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void ALostUplinkRaid_StartsAFreshMeter()
        {
            var c = AtUplink(); c.Progress.Crack = 900;
            c.BeginRaid(9, 1, Uplink); c.LoseOp();
            Assert.AreEqual(0, c.Progress.Crack);
        }

        [Test] public void ALostLiberation_StartsTheOpOver()
        {
            var c = Started(); int run = c.Progress.Run;
            c.BeginRaid(9, 1, Liberation); c.LoseOp();
            Assert.AreEqual(Liberation, c.Progress.Step); Assert.AreEqual(run + 1, c.Progress.Run); Assert.IsTrue(c.Progress.InOp);
        }

        [Test] public void ASweep_PlaysAllThreeSteps()
        {
            var c = AtUplink(); Assert.IsNull(Extract(c)); Assert.IsTrue(c.Progress.IsDone(1));
            Assert.IsNull(c.StartOp(1)); Assert.IsTrue(c.Progress.Sweep);
            var kinds = new List<StepKind>();
            while (c.Progress.InOp)
            {
                kinds.Add(c.CurrentStep.Value);
                if (c.AtRestStop) Assert.IsNull(c.LeaveRestStop()); else Assert.IsNull(Extract(c));
            }
            CollectionAssert.AreEqual(new[] { StepKind.Liberation, StepKind.Unknown, StepKind.Uplink }, kinds);
        }

        [Test] public void TheLiberation_DrawsNoTwist()
        {
            var op = Ops.Get(Ops.FirstLight);
            for (int run = 1; run <= 40; run++)
                Assert.AreEqual(Twist.None, MissionMods.ForStep(Ops.SeedFor(31, 1), run, 0, op, Liberation).Twist, "run " + run);
        }

        [Test] public void ALostUplinkRaid_RefitsOnlyAsTheRestartedOpsStep0()
        {
            var c = AtUplink(); Assert.IsFalse(c.CanRefit(), "on the way to the Uplink raid: no refit mid-op");
            c.BeginRaid(9, 1, Uplink); c.LoseOp();
            Assert.AreEqual(Liberation, c.Progress.Step); Assert.IsTrue(c.CanRefit(), "the op starts over: step 0 refits");
        }

        [Test] public void ALostUplinkRaid_OnASweep_StartsTheSweepOver_AndValidates()
        {
            var c = AtUplink(); Assert.IsNull(Extract(c)); Assert.IsNull(c.StartOp(1)); Assert.IsTrue(c.Progress.Sweep);
            Assert.IsNull(Extract(c)); Assert.IsNull(c.LeaveRestStop());
            c.BeginRaid(9, 1, Uplink); c.LoseOp();
            Assert.AreEqual(Liberation, c.Progress.Step); Assert.IsTrue(c.Progress.Sweep); Assert.IsNull(c.Save.Validate(P));
        }

        // The state the old GF-3 default left behind: op 1 at its Uplink step with no checkpoint, waiting for a retry.
        static Campaign WaitingForTheOldRetry() { var c = AtUplink(); c.Progress.Checkpoint = 0; c.Progress.CheckpointArmor = c.Progress.CarriedArmor = c.MaxArmorNow(); return c; }

        [Test] public void ASaveWaitingForTheOldUplinkRetry_LoadsAsALostOp()   // kr0 2026-11-30: no retry, so the save loses the op
        {
            var c = WaitingForTheOldRetry(); c.Save.Bank = 321;
            c.Save.Migrate();
            Assert.IsTrue(c.Progress.InOp); Assert.AreEqual(Liberation, c.Progress.Step); Assert.AreEqual(0, c.Progress.Checkpoint);
            Assert.AreEqual(321, c.Save.Bank); Assert.IsTrue(c.CanRefit()); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void ACodeWaitingForTheOldUplinkRetry_DecodesAsALostOp()
        {
            var c = WaitingForTheOldRetry();
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), P, out var b));
            Assert.IsTrue(b.OpState.InOp); Assert.AreEqual(Liberation, b.OpState.Step); Assert.AreEqual(0, b.OpState.Checkpoint);
        }

        [Test] public void AnOpOnItsWay_PastTheStop_IsNotMistakenForTheOldRetry()
        {
            var c = AtUplink(); c.Save.Migrate();
            Assert.AreEqual(Uplink, c.Progress.Step); Assert.AreEqual(Stop, c.Progress.Checkpoint);
        }

        [Test] public void TheCode_RoundTripsOp1AtItsStop()
        {
            var c = Started(); Assert.IsNull(Extract(c)); c.Progress.MarkStopDone(Stop);
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), P, out var b));
            Assert.IsTrue(b.OpState.InOp); Assert.AreEqual(Stop, b.OpState.Step); Assert.AreEqual(Stop, b.OpState.Checkpoint); Assert.IsTrue(b.OpState.StopAnswered(Stop));
        }

        [Test] public void TheCode_RoundTripsOp1AtItsUplinkStep_AndAfterALoss()
        {
            var c = AtUplink();
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), P, out var b));
            Assert.AreEqual(Uplink, b.OpState.Step); Assert.AreEqual(Stop, b.OpState.Checkpoint);
            c.BeginRaid(9, 1, Uplink); c.LoseOp();
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), P, out b));
            Assert.AreEqual(Liberation, b.OpState.Step); Assert.AreEqual(0, b.OpState.Checkpoint); Assert.IsTrue(new Campaign(b, P).CanRefit(), "a lost op's step 0 refit survives a code");
        }

        [Test] public void AnOlderSave_ClearsTheOpInProgress_KeepingBankUnlocksAndTakenOps()
        {
            var c = AtUplink(); c.Save.Bank = 321; c.Save.Version = 13;
            c.Save.Migrate();
            Assert.IsFalse(c.Progress.InOp); Assert.AreEqual(321, c.Save.Bank); Assert.IsTrue(c.Progress.IsUnlocked(1));
            Assert.AreEqual(CampaignSave.CurrentVersion, c.Save.Version); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void AnOlderSave_KeepsATakenOp1()
        {
            var c = AtUplink(); Assert.IsNull(Extract(c)); c.Save.Version = 13;
            c.Save.Migrate();
            Assert.IsTrue(c.Progress.IsDone(1)); Assert.IsTrue(c.Progress.IsUnlocked(2)); Assert.IsNull(c.Save.Validate(P));
        }
    }
}
