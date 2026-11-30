using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // GDD-D158 (Accepted, kr0 2026-11-21: "it's like risk of rain. during the op. the op ends and we're done"): one Crackdown clock per op
    // (OpProgress.Crack). Every op run starts it at 0 and it is gone when the op ends, taken or lost; a lost mission loses the op (LoseOp);
    // Stolen plans add 1,250 to this op and their weak points end with it, the lore stays (Records.PlansLore, EX-5); Expunge records takes
    // 1,000 off; the climb has its own clock (CampaignSave.ClimbCrack), fresh at level 1. Engine-free, one rule per test.
    public class CampaignCrackdownTests
    {
        static readonly RulesProfile P = RulesProfile.Default;

        [SetUp] public void BuildEveryKind() { Ops.BuildEverything(); Stops.ChapelOnly(); }
        [TearDown] public void ShipTheTables() { Ops.ResetBuilt(); Stops.ResetBuilt(); }

        static Campaign Fresh() => new Campaign(CampaignSave.NewCampaign(7), P);
        static RaidResult Out(Campaign c)
        {
            var op = c.CurrentOp;
            return new RaidResult { MaxArmor = 100f, ArmorEnd = 60f, Present = true, OpId = op?.Id ?? 0, OpStep = c.Progress.Step, Kind = op != null ? op.Route[c.Progress.Step] : StepKind.Uplink };
        }
        static string Extract(Campaign c) => c.CompleteRaid(Out(c));
        // op 2 started (op 1 taken): Convoy, ?, Strike, ?, Uplink
        static Campaign InOp2() { var c = Fresh(); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 77)); return c; }
        // op 2 at its first stop, a Defector, with a bank and this meter
        static Campaign AtDefector(int crack, int bank = 500)
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var c = InOp2(); Assert.IsNull(Extract(c)); c.Progress.Crack = crack;
            Assert.AreEqual(StopType.Defector, c.CurrentStop); c.Save.Bank = bank; return c;
        }
        // op 1 (GDD-D210: Liberation, ?, Uplink) moved on to its Uplink step: First Light extracted, the stop left
        static void ToOp1Uplink(Campaign c) { Assert.IsNull(Extract(c)); Assert.IsNull(c.LeaveRestStop()); Assert.AreEqual(StepKind.Uplink, c.CurrentStep); }
        // a mission of op 2 played to the end at this meter (the Runtime's BankCrackdown: EndCrack before the extract or the loss)
        static void Played(Campaign c, int end) => Assert.IsTrue(c.EndCrack(c.Progress.Op, end));

        // ---- one clock per op

        [Test] public void EveryOpRun_StartsTheMeterAtZero()
        {
            var c = InOp2(); Assert.AreEqual(0, c.Progress.Crack, "a first run");
            Played(c, 900); Assert.IsNull(Extract(c)); Assert.AreEqual(900, c.Progress.Crack);
            Assert.IsNull(c.LeaveOp()); Assert.IsNull(c.StartOp(2)); Assert.AreEqual(0, c.Progress.Crack, "a start over");
            c.Progress.Take(2); c.Progress.Clear(); Assert.IsNull(c.StartOp(2)); Assert.IsTrue(c.Progress.Sweep); Assert.AreEqual(0, c.Progress.Crack, "a Sweep");
        }

        [Test] public void TheMeter_CarriesFromMissionToMission_InsideTheOp()
        {
            var c = InOp2(); Played(c, 700); Assert.IsNull(Extract(c));
            Assert.IsNull(c.LeaveRestStop()); Assert.AreEqual(700, c.CrackNow, "the Strike starts where the Convoy ended");
            Assert.AreEqual(700, c.StopRules(P).CrackStart);
        }

        [Test] public void TheMeter_IsGone_WhenTheOpIsTakenOrLeft()
        {
            var c = InOp2(); Played(c, 400);
            Assert.IsNull(c.LeaveOp()); Assert.AreEqual(0, c.Progress.Crack, "left");
            c = Fresh(); Assert.IsNull(c.StartOp(1)); ToOp1Uplink(c); Played(c, 500); Assert.IsNull(Extract(c));   // the Undercity's Uplink raid takes the op
            Assert.IsFalse(c.Progress.InOp); Assert.AreEqual(0, c.Progress.Crack, "taken"); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void NothingBetweenMissions_MovesTheMeter()
        {
            var c = InOp2(); Played(c, 1000); Assert.IsNull(Extract(c));
            c.Save.Bank = 500; c.Progress.CarriedArmor = 10;
            c.SafehouseRepair(20); c.SkipVow(); Assert.IsNull(c.QuitAtRestStop()); Assert.IsNull(c.StartOp(2)); Assert.IsNull(c.LeaveRestStop());
            Assert.AreEqual(1000, c.Progress.Crack, "repair, vows, a quit, a resume and Continue move nothing");
        }

        // ---- a lost mission loses the op (GDD-D158 (4))

        [Test] public void AWipe_StartsTheOpOver_AtFullArmour_AsANewRun_PaidKept()
        {
            var c = InOp2(); Played(c, 600); Assert.IsNull(Extract(c)); Assert.IsNull(c.LeaveRestStop());
            int run = c.Progress.Run, bank = c.Save.Bank;
            c.BeginRaid(9, 2, c.Progress.Step); Played(c, 1400); c.LoseOp();
            Assert.AreEqual(0, c.Progress.Step); Assert.AreEqual(0, c.Progress.Checkpoint); Assert.AreEqual(c.MaxArmorNow(), c.ArmorNow());
            Assert.AreEqual(run + 1, c.Progress.Run); Assert.AreEqual(0, c.Progress.Crack, "a fresh meter");
            Assert.IsTrue(c.Progress.StepPaid(2, 0), "the paid Convoy stays paid"); Assert.AreEqual(bank, c.Save.Bank);
            Assert.IsTrue(c.Progress.InOp); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void ACrash_LosesTheOpLikeAWipe()
        {
            var c = InOp2(); Played(c, 600); Assert.IsNull(Extract(c)); Assert.IsNull(c.LeaveRestStop());
            int run = c.Progress.Run;
            c.BeginRaid(9, 2, c.Progress.Step);
            var after = new Campaign(c.Save, P);   // the game died here
            Assert.IsTrue(after.ResolveInterrupted());
            Assert.AreEqual(0, after.Progress.Step); Assert.AreEqual(run + 1, after.Progress.Run); Assert.AreEqual(0, after.Progress.Crack);
            Assert.AreEqual(after.MaxArmorNow(), after.ArmorNow());
        }

        [Test] public void ADeathInSomeoneElsesOp_MovesNothing()
        {
            var c = InOp2(); Played(c, 600); Assert.IsNull(Extract(c));
            c.BeginRaid(9, 3, 0); c.LoseOp(false);
            Assert.AreEqual(1, c.Progress.Step); Assert.AreEqual(600, c.Progress.Crack);
            c.BeginRaid(9, 3, 0); Assert.IsTrue(c.ResolveInterrupted()); Assert.AreEqual(1, c.Progress.Step, "nor does a crash in it");
        }

        [Test] public void AClimbRaidLost_NeverLosesTheOp()   // a free raid (a climb room) never loses the guest's op
        {
            var c = InOp2(); Played(c, 600); Assert.IsNull(Extract(c));
            c.BeginRaid(9, -1, 0); Assert.IsTrue(c.ResolveInterrupted());
            Assert.IsTrue(c.Progress.InOp); Assert.AreEqual(1, c.Progress.Step); Assert.AreEqual(600, c.Progress.Crack);
        }

        [Test] public void AQuitAtAStopOrTheCityMap_KeepsTheOp()
        {
            var c = InOp2(); Played(c, 600); Assert.IsNull(Extract(c));
            Assert.IsNull(c.QuitAtRestStop()); Assert.IsNull(c.StartOp(2)); Assert.AreEqual(1, c.Progress.Step, "a quit at the stop");
            Assert.IsNull(c.LeaveRestStop()); Assert.IsNull(c.StartOp(2));
            Assert.AreEqual(2, c.Progress.Step, "a quit at the city map before the Strike"); Assert.AreEqual(600, c.Progress.Crack);
        }

        // ---- the end meter (EndCrack, CrackFor)

        [Test] public void EndCrack_SetsThisOpsMeter_OnlyForThisPilotsOwnOp()
        {
            var c = InOp2();
            Assert.IsTrue(c.EndCrack(2, 1500)); Assert.AreEqual(1500, c.Progress.Crack);
            Assert.IsFalse(c.EndCrack(3, 9000), "another op's room"); Assert.AreEqual(1500, c.Progress.Crack);
            Assert.IsFalse(c.EndCrack(0, 9000), "unstamped"); Assert.AreEqual(1500, c.Progress.Crack);
            Assert.IsTrue(c.EndCrack(2, -5)); Assert.AreEqual(1500, c.Progress.Crack, "a negative end never lowers it");
        }

        [Test] public void EndCrack_NeverLowersThisOpsMeter()   // exploit-hunter EX-3: a stale PilotSet could start the room below this pilot's meter
        {
            var c = InOp2(); c.Progress.Crack = 2400;
            Assert.IsTrue(c.EndCrack(2, 1800)); Assert.AreEqual(2400, c.Progress.Crack, "a lower room end keeps the pilot's own");
            Assert.IsTrue(c.EndCrack(2, 2600)); Assert.AreEqual(2600, c.Progress.Crack);
            c.LoseOp(); Assert.AreEqual(0, c.Progress.Crack, "only a lost op starts it over");
        }

        // ---- a co-op raid's mark held for the host's result (round 4: EX-1, EX-2)

        [Test] public void ACoOpMark_IsHeldOnLoad_AndASoloMarkIsNot()
        {
            var c = InOp2(); c.BeginRaid(9, 2, 0); c.MarkCoopRaid(); int deaths = c.Save.Records.Deaths;
            Assert.IsTrue(c.CoopEndPending);
            Assert.IsFalse(c.ResolveInterrupted(true), "held for the host's result"); Assert.IsTrue(c.Save.InRaid); Assert.AreEqual(deaths, c.Save.Records.Deaths);
            Assert.IsTrue(c.ResolveInterrupted(), "unheld, it is the crash rule"); Assert.AreEqual(0, c.Progress.Step); Assert.AreEqual(deaths + 1, c.Save.Records.Deaths);
            Assert.IsFalse(c.Save.InRaidCoop);
            var solo = InOp2(); solo.BeginRaid(9, 2, 0);
            Assert.IsFalse(solo.CoopEndPending); Assert.IsTrue(solo.ResolveInterrupted(true), "a solo crash is never held");
        }

        [Test] public void AHeldCoOpMark_IsLost_WhenThePilotStartsAnotherRaid()   // never rejoined: kr0, a quit or a crash is a wipe
        {
            var c = InOp2(); Played(c, 600); Assert.IsNull(Extract(c)); Assert.IsNull(c.LeaveRestStop());
            c.BeginRaid(9, 2, 2); c.MarkCoopRaid(); int run = c.Progress.Run;
            Assert.IsFalse(c.ResolveInterrupted(true));
            c.BeginRaid(9, 2, 0);
            Assert.AreEqual(run + 1, c.Progress.Run, "the held mark was lost first"); Assert.AreEqual(0, c.Progress.Step);
            Assert.IsTrue(c.Save.InRaid); Assert.IsFalse(c.Save.InRaidCoop, "the new mark is a solo one until marked");
        }

        [Test] public void AMarkOutsideARaid_IsNeverMadeCoOp()
        {
            var c = InOp2(); c.MarkCoopRaid(); Assert.IsFalse(c.Save.InRaidCoop); Assert.IsFalse(c.CoopEndPending);
        }

        [Test] public void CrackFor_CountsOnlyThisOp_OrTheClimb()   // exploit-hunter EX-2
        {
            var c = InOp2(); c.Progress.Crack = 800;
            Assert.AreEqual(800, c.CrackFor(2)); Assert.AreEqual(-1, c.CrackFor(3), "an off-op pilot does not count"); Assert.AreEqual(-1, c.CrackFor(0));
            c.Save.Level = 2; c.Save.Highest = 2; c.Save.ClimbCrack = 450;
            Assert.AreEqual(450, c.CrackFor(-1), "a climb room counts the climb's clock");
        }

        // ---- the climb's own clock (GDD-D158 (7))

        [Test] public void TheClimb_HasItsOwnClock_FreshAtLevel1()
        {
            var c = Fresh(); Assert.AreEqual(1, c.Save.Level);
            c.Save.ClimbCrack = 900; Assert.AreEqual(0, c.ClimbCrackNow, "level 1 starts the climb over");
            c.BeginRaid(9, -1, 0); Assert.AreEqual(0, c.Save.ClimbCrack);
            Assert.IsTrue(c.EndCrack(-1, 420)); c.Advance(new RaidResult { MaxArmor = 100f });
            Assert.AreEqual(2, c.Save.Level); Assert.AreEqual(420, c.ClimbCrackNow); Assert.AreEqual(420, c.CrackNow);
            Assert.AreEqual(420, c.StopRules(P).CrackStart, "a climb raid starts at the climb's clock");
            Assert.AreEqual(0, c.Progress.Crack, "the climb never touches an op's meter");
        }

        [Test] public void AClimbInAnOp_LeavesTheOpsMeter()
        {
            var c = InOp2(); c.Progress.Crack = 300;
            Assert.IsTrue(c.EndCrack(-1, 2000)); Assert.AreEqual(300, c.Progress.Crack); Assert.AreEqual(2000, c.Save.ClimbCrack);
        }

        // ---- Stolen plans and Expunge records

        // GDD-D233 (2): Stolen plans are back (GDD-D224 had cut them), with their Crackdown cost
        [Test] public void StolenPlans_AddTwelveFifty_ToThisOp()
        {
            var c = AtDefector(1500);
            Assert.IsNull(c.TakePlans(c.PlansOffer()[0]));
            Assert.AreEqual(2750, c.Progress.Crack); Assert.AreEqual(2750, c.StopRules(P).CrackStart);
        }

        [Test] public void StolenPlans_ExposeTheChosenType_ForThisOp()
        {
            var c = AtDefector(1500); int unit = c.PlansOffer()[0];
            Assert.IsNull(c.TakePlans(unit));
            Assert.AreEqual(1 << unit, c.Progress.Exposed); Assert.AreEqual(1 << unit, c.StopRules(P).WeakPoints);
        }

        [Test] public void StolenPlans_JoinTheMonsterCollection_TheFirstTime()
        {
            var c = AtDefector(0); int unit = c.PlansOffer()[0];
            Assert.IsFalse(Collection.HasPlansLore(c.Save.Records, unit));
            Assert.IsNull(c.TakePlans(unit)); Assert.IsTrue(Collection.HasPlansLore(c.Save.Records, unit));
            Assert.AreEqual("lore.plans." + Collection.PlansLoreIds[unit], Collection.PlansLoreKey(unit));
        }

        // GDD-D233 (2): one deal a visit: after Stolen plans, Expunge records is closed
        [Test] public void StolenPlans_CloseTheDefector_ExpungeIsRefused()
        {
            var c = AtDefector(1500); Assert.IsNull(c.TakePlans(c.PlansOffer()[0]));
            Assert.IsFalse(c.DefectorOpen); Assert.IsNotNull(c.TakeExpunge()); Assert.AreEqual(2750, c.Progress.Crack);
        }

        [Test] public void ALostOp_DropsItsStolenPlans_TheLoreStays()   // exploit-hunter EX-5
        {
            var c = AtDefector(0); var offer = c.PlansOffer(); int unit = offer[0];
            Assert.IsNull(c.TakePlans(unit)); Assert.IsNull(c.LeaveRestStop());
            c.BeginRaid(9, 2, c.Progress.Step); c.LoseOp();
            Assert.AreEqual(0, c.Progress.Exposed, "the markers are gone"); Assert.AreEqual(0, c.StopRules(P).WeakPoints);
            Assert.IsTrue(Collection.HasPlansLore(c.Save.Records, unit), "the lore stays");
        }

        [Test] public void ATakenOp_DropsItsStolenPlans()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(1)); ToOp1Uplink(c); c.Progress.Exposed = 0b1;
            Assert.IsNull(Extract(c)); Assert.AreEqual(0, c.Progress.Exposed); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void ADevCampaign_CollectsNoPlansLore()
        {
            var c = AtDefector(0); c.MarkDev(); int unit = c.PlansOffer()[0];
            Assert.IsNull(c.TakePlans(unit)); Assert.AreEqual(0, c.Save.Records.PlansLore);
        }

        [Test] public void ExpungeRecords_TakesOneThousandOffThisOp_NeverBelowZero()
        {
            var c = AtDefector(2500); Assert.IsNull(c.TakeExpunge()); Assert.AreEqual(1500, c.Progress.Crack);
            c = AtDefector(400); Assert.IsNull(c.TakeExpunge()); Assert.AreEqual(0, c.Progress.Crack);
        }

        [Test] public void ExpungeRecords_IsRefusedAtZero_AndWhenTheBankIsShort()
        {
            var c = AtDefector(0); Assert.AreEqual("no records to expunge", c.TakeExpunge()); Assert.IsTrue(c.DefectorOpen);
            c = AtDefector(2000, 0); Assert.AreEqual("not enough scrap", c.TakeExpunge()); Assert.AreEqual(2000, c.Progress.Crack);
        }

        [Test] public void OneDealAVisit()
        {
            var c = AtDefector(2500); Assert.IsNull(c.TakeExpunge());
            Assert.IsNotNull(c.TakeExpunge()); Assert.IsNotNull(c.TakePlans(0)); Assert.AreEqual(1500, c.Progress.Crack);
        }

        // ---- ranges

        [Test] public void TheMeters_AreRangeChecked()
        {
            var c = InOp2();
            c.Progress.Crack = -1; Assert.IsNotNull(c.Save.Validate(P)); c.Progress.Crack = CampaignSave.MaxCrack; Assert.IsNull(c.Save.Validate(P));
            c.Progress.Crack = 0; c.Save.ClimbCrack = -1; Assert.IsNotNull(c.Save.Validate(P)); c.Save.ClimbCrack = 0;
            c.Save.Records.PlansLore = Stops.ExposedMaskAll; Assert.IsNull(c.Save.Validate(P));
            c.Save.Records.PlansLore = 1 << 8; Assert.IsNotNull(c.Save.Validate(P));
            Assert.AreEqual(Stops.ExposedTypes, Collection.PlansLoreTypes); Assert.AreEqual(Stops.ExposedMaskAll, Collection.PlansLoreMaskAll);
        }

        // ---- GDD-D208 (EX-5/GF-5) and GDD-D210: a LIBERATED extract resets the op's meter; a lost op 1 Uplink loses the op with a fresh one

        [Test] public void ALiberationExtract_ResetsTheOpsMeterToZero()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(1)); c.Progress.Crack = 300;
            Assert.IsTrue(c.EndCrack(1, 1200, reset: true)); Assert.IsNull(Extract(c));
            Assert.AreEqual(0, c.Progress.Crack); Assert.AreEqual(0, c.CrackNow, "the stop and the Uplink raid start from 0");
        }

        [Test] public void WithoutTheReset_TheEndMeterStillNeverLowersTheOps()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(1)); c.Progress.Crack = 300;
            Assert.IsTrue(c.EndCrack(1, 100)); Assert.AreEqual(300, c.Progress.Crack, "EX-3 kept for every other end");
        }

        [Test] public void ALostOp1Uplink_LosesTheOpWithAFreshMeter()   // kr0 2026-11-30
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(1)); ToOp1Uplink(c);
            c.BeginRaid(9, 1, c.Progress.Step); Played(c, 1400); c.LoseOp();
            Assert.AreEqual(0, c.Progress.Step); Assert.AreEqual(0, c.Progress.Crack); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void StolenPlans_Clamp_AtTheGuard()
        {
            var c = AtDefector(CampaignSave.MaxCrack - 10); Assert.IsNull(c.TakePlans(c.PlansOffer()[0]));
            Assert.AreEqual(CampaignSave.MaxCrack, c.Progress.Crack);
        }
    }
}
