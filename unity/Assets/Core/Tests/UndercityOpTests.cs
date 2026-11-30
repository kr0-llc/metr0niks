using System.Collections.Generic;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // GDD-D210 (Accepted by kr0 2026-11-29): the Undercity's op runs Liberation (the mission First Light), then an Unknown stop (the normal
    // random draw of stop types, kr0: "keep it random selection of ?"), then the Uplink raid. Only the Uplink raid takes the node and opens
    // op 2; a lost Uplink raid restarts at the Uplink step with full armour and a fresh meter (GF-3 default); a lost Liberation starts the op
    // over; a Sweep plays all three steps; the Liberation draws no twist (GF-6); saves and codes moved a version. Engine-free, one rule per test.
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

        [Test] public void ALostUplinkRaid_RestartsAtTheUplinkStep_AtFullArmour()
        {
            var c = AtUplink(); c.Progress.CarriedArmor = 10;
            c.BeginRaid(9, 1, Uplink); c.LoseOp();
            Assert.AreEqual(Uplink, c.Progress.Step); Assert.AreEqual(c.MaxArmorNow(), c.ArmorNow()); Assert.IsTrue(c.Progress.InOp);
            Assert.IsTrue(c.Progress.StepPaid(1, Liberation), "First Light stays paid"); Assert.IsNull(c.Save.Validate(P));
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
