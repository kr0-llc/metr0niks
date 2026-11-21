using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // GDD-D154 (Accepted, kr0 2026-11-21: "The crackdown meter is for the whole campaign ... like risk of rain 2"): one Crackdown meter a campaign
    // (CampaignSave.Crackdown). NEW CAMPAIGN starts it at 0; missions add to it (Campaign.AddCrackdown); nothing between missions moves it; a
    // crash banks the in-raid writes (EX-5); Stolen plans add 1,250 and Expunge records takes 1,000 off. The retry hold (OpProgress.StepCrack,
    // q-crack-retry) records the meter at a step's first try. Engine-free, one rule per test.
    public class CampaignCrackdownTests
    {
        static readonly RulesProfile P = RulesProfile.Default;

        [SetUp] public void BuildEveryKind() { Ops.BuildEverything(); Stops.ChapelOnly(); }
        [TearDown] public void ShipTheTables() { Ops.ResetBuilt(); Stops.ResetBuilt(); }

        static Campaign Fresh(int crack = 0) { var s = CampaignSave.NewCampaign(7); s.Crackdown = crack; return new Campaign(s, P); }
        static RaidResult Out(Campaign c)
        {
            var op = c.CurrentOp;
            return new RaidResult { MaxArmor = 100f, ArmorEnd = 60f, Present = true, OpId = op?.Id ?? 0, OpStep = c.Progress.Step, Kind = op != null ? op.Route[c.Progress.Step] : StepKind.Uplink };
        }
        static string Extract(Campaign c) => c.CompleteRaid(Out(c));
        // op 2 started (op 1 taken): Convoy, ?, Strike, ?, Uplink
        static Campaign InOp2(int crack = 0) { var c = Fresh(crack); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 77)); return c; }
        // op 2 at its first stop, a Defector, with a bank
        static Campaign AtDefector(int crack, int bank = 500)
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var c = InOp2(crack); Assert.IsNull(Extract(c));
            Assert.AreEqual(StopType.Defector, c.CurrentStop); c.Save.Bank = bank; return c;
        }

        // ---- the meter

        [Test] public void ANewCampaign_StartsTheMeterAtZero()
        {
            Assert.AreEqual(0, CampaignSave.NewCampaign(11).Crackdown);
            Assert.AreEqual(0, CampaignSave.NewCampaign(11).InRaidCrack);
            Assert.AreEqual(-1, CampaignSave.NewCampaign(11).OpState.StepCrack);
        }

        [Test] public void AddCrackdown_Adds_AndClampsAtTheMax()
        {
            var c = Fresh(100);
            c.AddCrackdown(250); Assert.AreEqual(350, c.Save.Crackdown);
            c.AddCrackdown(CampaignSave.MaxCrackdown); Assert.AreEqual(CampaignSave.MaxCrackdown, c.Save.Crackdown);
            Assert.AreEqual(30000, CampaignSave.MaxCrackdown);
        }

        [Test] public void AddCrackdown_IgnoresZeroAndNegatives()
        {
            var c = Fresh(500);
            c.AddCrackdown(0); c.AddCrackdown(-300); c.AddCrackdown(int.MinValue);
            Assert.AreEqual(500, c.Save.Crackdown, "only Expunge records lowers the meter");
        }

        [Test] public void TheMeter_IsKeptByLeaveOpAndStartOp()
        {
            var c = InOp2(1234);
            Assert.IsNull(c.LeaveOp()); Assert.AreEqual(1234, c.Save.Crackdown);
            Assert.IsNull(c.StartOp(3, 77)); Assert.AreEqual(1234, c.Save.Crackdown);
        }

        [Test] public void TheMeter_IsKeptByASweep()
        {
            var c = Fresh(2000); Assert.IsNull(c.StartOp(1, 5)); Assert.IsNull(Extract(c));
            Assert.IsTrue(c.Progress.IsDone(1)); Assert.AreEqual(2000, c.Save.Crackdown, "the extract itself moves nothing: HlGame banks the gain");
            Assert.IsNull(c.StartOp(1, 5)); Assert.IsTrue(c.Progress.Sweep); Assert.AreEqual(2000, c.Save.Crackdown);
        }

        [Test] public void TheMeter_IsKeptByADeath()
        {
            var c = InOp2(2000); c.BeginRaid(9, 2, 0); c.LoseRaid();
            Assert.AreEqual(2000, c.Save.Crackdown);
        }

        [Test] public void TheMeter_IsKeptByAQuitAtAStop()
        {
            var c = InOp2(700); Assert.IsNull(Extract(c));
            Assert.IsNull(c.QuitAtRestStop()); Assert.AreEqual(700, c.Save.Crackdown);
            Assert.IsNull(c.StartOp(2)); Assert.AreEqual(700, c.Save.Crackdown, "the resume");
        }

        [Test] public void AClimbExtractAndDeath_BankToTheOneMeter()   // q-crack-climb: no climb meter
        {
            var c = Fresh(100);
            c.BeginRaid(5, -1, 0); c.AddCrackdown(240); c.Advance(new RaidResult { MaxArmor = 100f });
            Assert.AreEqual(340, c.Save.Crackdown);
            c.BeginRaid(6, -1, 0); c.AddCrackdown(60); c.Lose();
            Assert.AreEqual(400, c.Save.Crackdown, "the death kept the mission's points");
        }

        [Test] public void ACrash_BanksTheInRaidWrites()   // exploit-hunter EX-5
        {
            var c = InOp2(1000); c.BeginRaid(9, 2, 0);
            Assert.AreEqual(0, c.Save.InRaidCrack, "BeginRaid starts the write at 0");
            c.Save.InRaidCrack = 500;   // the 60 s write, no tier crossed
            Assert.IsTrue(c.ResolveInterrupted());
            Assert.AreEqual(1500, c.Save.Crackdown); Assert.AreEqual(0, c.Save.InRaidCrack); Assert.IsFalse(c.Save.InRaid);
        }

        [Test] public void TheMeterAndTheInRaidWrite_AreValidatedInRange()
        {
            var c = Fresh();
            c.Save.Crackdown = -1; Assert.IsNotNull(c.Save.Validate(P));
            c.Save.Crackdown = CampaignSave.MaxCrackdown + 1; Assert.IsNotNull(c.Save.Validate(P));
            c.Save.Crackdown = CampaignSave.MaxCrackdown; Assert.IsNull(c.Save.Validate(P));
            c.Save.InRaidCrack = -5; Assert.IsNotNull(c.Save.Validate(P)); c.Save.InRaidCrack = 0;
        }

        // ---- the retry hold (q-crack-retry: OpProgress.StepCrack)

        [Test] public void TheHold_IsRecordedOnAStepsFirstTry_Only()
        {
            var c = InOp2(1000);
            Assert.AreEqual(-1, c.CrackHoldFor(2, 0), "the first try has no hold");
            c.BeginRaid(9, 2, 0); Assert.AreEqual(1000, c.Progress.StepCrack);
            c.LoseRaid(); c.Save.Crackdown = 1400;
            Assert.AreEqual(1000, c.CrackHoldFor(2, 0), "the retry is held at the first try's start");
            c.BeginRaid(9, 2, 0); Assert.AreEqual(1000, c.Progress.StepCrack, "a retry never overwrites it");
        }

        [Test] public void TheHold_TakesTheRoomsStart_WhenGiven()
        {
            var c = InOp2(1000); c.BeginRaid(9, 2, 0, 3000);
            Assert.AreEqual(3000, c.Progress.StepCrack, "co-op: the room's start meter");
        }

        [Test] public void TheHold_IsKeptByADeath_AndResetWhenTheStepMoves()
        {
            var c = InOp2(800); c.BeginRaid(9, 2, 0); c.LoseRaid();
            Assert.AreEqual(800, c.Progress.StepCrack, "kept by the death");
            Assert.IsNull(Extract(c)); Assert.AreEqual(-1, c.Progress.StepCrack, "the extract moved the step");
            Assert.AreEqual(-1, c.CrackHoldFor(2, 2), "a new step has none");
        }

        [Test] public void TheHold_IsKeptAcrossTheStopBeforeTheStep()
        {
            var c = InOp2(800); Assert.IsNull(Extract(c)); Assert.IsNull(c.LeaveRestStop());   // step 2, the Strike, after the stop at 1
            c.BeginRaid(9, 2, 2); c.LoseRaid();
            Assert.AreEqual(1, c.Progress.Step, "back at the stop"); Assert.IsNull(c.LeaveRestStop());
            Assert.AreEqual(800, c.CrackHoldFor(2, 2));
        }

        [Test] public void TheHold_GoesWhenAnEarlierMissionMustBeReplayedFirst()
        {
            var c = Fresh(500); c.Progress.Take(1); c.Progress.Take(2); c.Progress.Take(3);
            Assert.IsNull(c.StartOp(4, 77)); Assert.IsNull(Extract(c));   // op 4: Strike, Convoy, ... ; now at step 1
            c.BeginRaid(9, 4, 1); c.LoseRaid();
            Assert.AreEqual(0, c.Progress.Step, "no stop yet: back to the start");
            Assert.AreEqual(-1, c.Progress.StepCrack, "step 0 replays first: the hold belonged to step 1");
        }

        [Test] public void TheHold_IsResetWhenTheOpClears_AndRefusedOutsideAnOp()
        {
            var c = InOp2(800); c.BeginRaid(9, 2, 0); c.LoseRaid();
            Assert.IsNull(c.LeaveOp()); Assert.AreEqual(-1, c.Progress.StepCrack);
            c.Progress.StepCrack = 5; Assert.IsNotNull(c.Save.Validate(P), "a hold outside an op");
        }

        [Test] public void AClimbOrAnotherPilotsOp_RecordsNoHold()
        {
            var c = InOp2(800);
            c.BeginRaid(9, -1, 0); Assert.AreEqual(-1, c.Progress.StepCrack, "a climb raid");
            c.BeginRaid(9, 3, 0); Assert.AreEqual(-1, c.Progress.StepCrack, "the room's op is not mine");
            Assert.AreEqual(-1, c.CrackHoldFor(3, 0));
        }

        // ---- the solo raid's rules (Campaign.StopRules): the meter is the start, the hold rides with it

        [Test] public void StopRules_StartAtTheMeter_AndCarryTheHold()
        {
            var c = InOp2(4000);
            var r = c.StopRules(P, 2800);
            Assert.AreEqual(4000, r.CrackStart); Assert.AreEqual(2800, r.CrackHold);
            Assert.AreEqual(-1, c.StopRules(P).CrackHold, "no hold by default");
            Assert.AreEqual(0, P.CrackStart, "Default is never edited"); Assert.AreEqual(-1, P.CrackHold);
        }

        [Test] public void StopRules_AtZeroWithNoHoldAndNothingExposed_AreTheRulesAsTheyWere()
        {
            var c = InOp2(0);
            Assert.AreSame(P, c.StopRules(P));
        }

        // ---- the Defector's deals (GDD-D154 (5), (6))

        [Test] public void StolenPlans_Add1250_ForGood()
        {
            var c = AtDefector(1000);
            Assert.IsNull(c.TakePlans(c.PlansOffer()[0]));
            Assert.AreEqual(2250, c.Save.Crackdown);
            Assert.IsNull(c.LeaveOp()); Assert.AreEqual(2250, c.Save.Crackdown, "for good");
        }

        [Test] public void StolenPlans_ClampAtTheMax()
        {
            var c = AtDefector(CampaignSave.MaxCrackdown - 100);
            Assert.IsNull(c.TakePlans(c.PlansOffer()[0])); Assert.AreEqual(CampaignSave.MaxCrackdown, c.Save.Crackdown);
        }

        [Test] public void ExpungeRecords_Takes1000Off_AtTheWipePrice()
        {
            var c = AtDefector(3000);
            Assert.IsNull(c.TakeExpunge());
            Assert.AreEqual(2000, c.Save.Crackdown); Assert.AreEqual(500 - c.WipePrice(), c.Save.Bank); Assert.IsTrue(c.Progress.StopAnswered(1));
        }

        [Test] public void ExpungeRecords_NeverGoesBelowZero()
        {
            var c = AtDefector(400);
            Assert.IsNull(c.TakeExpunge()); Assert.AreEqual(0, c.Save.Crackdown);
        }

        [Test] public void ExpungeRecords_IsRefusedAtZero_AndWhenTheBankIsShort()
        {
            var c = AtDefector(0);
            Assert.IsNotNull(c.TakeExpunge()); Assert.AreEqual(500, c.Save.Bank); Assert.IsTrue(c.DefectorOpen, "greyed, not spent");
            var d = AtDefector(2000, 10);
            Assert.AreEqual("not enough scrap", d.TakeExpunge()); Assert.AreEqual(2000, d.Save.Crackdown); Assert.AreEqual(10, d.Save.Bank);
        }

        [Test] public void OneDealAVisit()
        {
            var c = AtDefector(3000);
            Assert.IsNull(c.TakeExpunge());
            Assert.IsNotNull(c.TakePlans(c.PlansOffer()[0])); Assert.AreEqual(2000, c.Save.Crackdown);
            var d = AtDefector(3000);
            Assert.IsNull(d.TakePlans(d.PlansOffer()[0]));
            Assert.IsNotNull(d.TakeExpunge()); Assert.AreEqual(4250, d.Save.Crackdown);
        }
    }
}
