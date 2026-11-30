using System.Collections.Generic;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // Ops in the campaign and the save (TDD-D40; Foundry Belt build plan slice 1): starting, progress, checkpoints, armour carry,
    // Chapel repair, Sweeps, unlocks that never relock, the save and the resume code; GDD-D153: every Unknown stop is the checkpoint and
    // this run's stop choices (StopDone) survive a death and clear on a new start. Once per profile.
    [TestFixtureSource(typeof(TestProfiles), nameof(TestProfiles.All))]
    public class CampaignOpSaveTests
    {
        readonly RulesProfile P;
        public CampaignOpSaveTests(RulesProfile profile) { P = profile; }

        // Ops 2 to 4 start only once their step kinds and districts are built (kr0 2026-11-18, GDD-D153 (1)); these tests are about the
        // route rules, so build them all. The stop types stay as shipped (the Chapel only), so every stop is a Chapel.
        [SetUp] public void BuildEveryKind() { Ops.BuildEverything(); Stops.ChapelOnly(); }   // the Chapel's rules: every stop a Chapel
        [TearDown] public void ShipTheTable() { Ops.ResetBuilt(); Stops.ResetBuilt(); }

        Campaign Fresh(int bank = 0) { var s = CampaignSave.NewCampaign(7); s.Bank = bank; return new Campaign(s, P); }
        // A campaign with these ops' nodes taken (each one through the real rules: start, then extract every raid and leave every stop).
        Campaign WithTaken(params int[] ids) { var c = Fresh(); foreach (int id in ids) Finish(c, id); return c; }
        void Finish(Campaign c, int id)
        {
            Assert.IsNull(c.StartOp(id), $"start op {id}");
            while (c.Progress.InOp)
            {
                if (c.AtRestStop) Assert.IsNull(c.LeaveRestStop());
                else Assert.IsNull(Extract(c, 0, c.MaxArmorNow()));
            }
        }
        // An extract of the pilot's own current step (the result a matching raid hands back).
        static string Extract(Campaign c, int scrap, float armourEnd, int crate = 0) => c.CompleteRaid(Out(c, scrap, armourEnd, crate));
        static RaidResult Out(Campaign c, int scrap, float armourEnd, int crate = 0)
        {
            var op = c.CurrentOp;
            return new RaidResult { Scrap = scrap, MaxArmor = 100f, ArmorEnd = armourEnd, CrateItem = crate, Present = true,
                OpId = op?.Id ?? 0, OpStep = c.Progress.Step, Kind = op != null ? op.Route[c.Progress.Step] : StepKind.Uplink };
        }
        static uint Bits(params int[] ids) { uint b = 0; foreach (int id in ids) b |= Ops.Bit(id); return b; }
        int Full => (int)System.Math.Floor(P.MechArmor + 0.5f);

        // ---- unlocks

        [Test] public void ANewCampaign_HasOnlyOp1Unlocked_NothingDone_AndValidates()
        {
            var c = Fresh();
            Assert.AreEqual(Bits(1), c.Progress.Unlocked); Assert.AreEqual(0u, c.Progress.Done); Assert.IsFalse(c.Progress.InOp);
            Assert.IsNull(c.Save.Validate(P)); Assert.AreEqual(0, c.AlertNow); Assert.IsNull(c.CurrentStep);
        }

        [Test] public void EachOp_TakesItsNode_AndUnlocksTheNextInStoryOrder_GddD172()
        {
            var c = WithTaken(1);
            Assert.AreEqual(Bits(1), c.Progress.Done); Assert.AreEqual(Bits(1, 2), c.Progress.Unlocked);
            Finish(c, 2); Assert.IsTrue(c.Progress.IsUnlocked(3)); Assert.IsFalse(c.Progress.IsUnlocked(4), "op 4 needs op 3");
            Finish(c, 3); Assert.IsTrue(c.Progress.IsUnlocked(4));
            Finish(c, 4);
            Assert.AreEqual(Ops.AllBits, c.Progress.Done); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void Unlocks_NeverRelock_AfterADeathALeftOpOrAReplay()
        {
            var c = WithTaken(1);
            Assert.IsNull(c.StartOp(2)); c.BeginRaid(); c.LoseOp();
            Assert.AreEqual(Bits(1, 2), c.Progress.Unlocked);
            Assert.IsNull(c.LeaveOp()); Assert.AreEqual(Bits(1, 2), c.Progress.Unlocked); Assert.AreEqual(Bits(1), c.Progress.Done);
            Assert.IsNull(c.StartOp(1)); Assert.IsTrue(c.Progress.Sweep); c.BeginRaid(); c.LoseOp();   // a Sweep of op 1, lost
            Assert.AreEqual(Bits(1, 2), c.Progress.Unlocked); Assert.AreEqual(Bits(1), c.Progress.Done);
            c.BeginRaid(); Assert.IsNull(Extract(c, 10, 50));   // the Sweep extracted
            Assert.AreEqual(Bits(1, 2), c.Progress.Unlocked); Assert.AreEqual(Bits(1), c.Progress.Done);
        }

        [Test] public void StartOp_RefusesALockedOrUnknownOpAndASecondOp_AndSweepFollowsTheDoneBit()
        {
            var c = Fresh();
            Assert.AreEqual("locked", c.StartOp(2));
            Assert.IsNotNull(c.StartOp(0)); Assert.IsNotNull(c.StartOp(7));
            Assert.IsNull(c.StartOp(1)); Assert.IsFalse(c.Progress.Sweep, "a first run"); Assert.IsNull(c.LeaveOp()); Finish(c, 1);
            Assert.IsNull(c.StartOp(1)); Assert.IsTrue(c.Progress.Sweep, "a taken op only runs as a Sweep"); Assert.IsNull(c.LeaveOp());
            Assert.IsNull(c.StartOp(2));
            Assert.IsNotNull(c.StartOp(3), "op 2 is in progress");
            Assert.AreEqual(2, c.Progress.Op);
        }

        [Test] public void StartOp_OnTheOpInProgress_ResumesItNeverRestarts_AndKeepsTheOpSeed()
        {
            var c = WithTaken(1); Assert.IsNull(c.StartOp(2, 4321));
            int seed = c.Progress.OpSeed; Assert.AreEqual(Ops.SeedFor(c.Progress.SeedBase, 2), seed);
            Extract(c, 0, 40); c.LeaveRestStop(); Extract(c, 0, 30);   // at the second Unknown stop
            Assert.IsNull(c.StartOp(2, 999)); Assert.AreEqual(3, c.Progress.Step); Assert.AreEqual(3, c.Progress.Checkpoint);
            Assert.AreEqual(seed, c.Progress.OpSeed, "quit and relaunch never rerolls the op");
            Assert.AreEqual(30, c.ArmorNow(), "no free garage refill inside an op");
            Assert.IsNull(c.LeaveOp()); Assert.IsNull(c.StartOp(2, 5555)); Assert.AreEqual(seed, c.Progress.OpSeed, "nor does leaving and starting again");
            Assert.AreEqual(0, c.Progress.Step, "a left op starts over"); Assert.AreEqual(Full, c.ArmorNow(), "a new start is at full armour");
        }

        [Test] public void EachOpHasItsOwnSeed_FromTheSavesSeedBase()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(1, 1234)); Assert.AreEqual(1234, c.Progress.SeedBase);
            Assert.AreEqual(Ops.SeedFor(1234, 1), c.Progress.OpSeed); Assert.IsNull(c.LeaveOp()); Finish(c, 1);   // GDD-D210: op 1 played through
            Assert.AreEqual(1234, c.Progress.SeedBase, "the base outlives the op"); Assert.IsNull(c.StartOp(2, 77));
            Assert.AreEqual(1234, c.Progress.SeedBase); Assert.AreEqual(Ops.SeedFor(1234, 2), c.Progress.OpSeed);
            Assert.AreNotEqual(Ops.SeedFor(1234, 1), Ops.SeedFor(1234, 2));
        }

        [Test] public void LeaveOp_IsRefusedMidRaid_AndKeepsThePaidSteps()
        {
            var c = WithTaken(1); c.StartOp(2); c.BeginRaid();
            Assert.IsNotNull(c.LeaveOp()); Assert.IsTrue(c.Progress.InOp); Assert.IsTrue(c.Save.InRaid);
            Assert.AreEqual("in a raid", c.StartOp(2), "no resume mid-raid"); Assert.AreEqual(0, c.Progress.Step);
            Extract(c, 50, Full); c.LeaveRestStop();
            Assert.IsNull(c.LeaveOp()); Assert.IsFalse(c.Progress.InOp); Assert.IsTrue(c.Progress.StepPaid(2, 0));
            int bank = c.Save.Bank;
            Assert.IsNull(c.StartOp(2)); Assert.AreEqual(0, c.Progress.Step, "a left op starts over");
            Assert.IsNull(Extract(c, 50, Full)); Assert.AreEqual(bank + (int)System.Math.Floor(50 * P.SweepPay + 0.5f), c.Save.Bank, "the Convoy already paid");
        }

        // ---- route, alert and checkpoints

        [Test] public void Op2_RunsConvoyUnknownSabotageUnknownUplink_AtAlert2()
        {
            var c = WithTaken(1); Assert.IsNull(c.StartOp(2));
            int alert = System.Math.Min(2, P.MaxAlert);
            var seen = new List<StepKind>();
            while (c.Progress.InOp)
            {
                seen.Add(c.CurrentStep.Value); Assert.AreEqual(alert, c.AlertNow);
                if (c.AtRestStop) c.LeaveRestStop(); else Extract(c, 0, Full);
            }
            CollectionAssert.AreEqual(Ops.Get(2).Route, seen);
            Assert.IsTrue(c.Progress.IsDone(2));
        }

        [Test] public void ADeathInTheConvoy_LosesTheOp_BackToItsStartAtFullArmour()
        {
            var c = WithTaken(1); c.StartOp(2); int run = c.Progress.Run; c.BeginRaid(); c.LoseOp();
            Assert.AreEqual(0, c.Progress.Step); Assert.AreEqual(0, c.Progress.Checkpoint); Assert.AreEqual(StepKind.Convoy, c.CurrentStep);
            Assert.AreEqual(Full, c.ArmorNow()); Assert.AreEqual(run + 1, c.Progress.Run, "a new run: the stops draw anew"); Assert.IsNull(c.Save.Validate(P));
        }

        // GDD-D158 (4): a stop is no longer a death checkpoint; a lost mission loses the op, the bank stays
        [Test] public void ADeathInTheStrike_LosesTheOp_TheBankStays()
        {
            var c = WithTaken(1); c.Save.Bank = 30; c.StartOp(2);
            c.BeginRaid(); Assert.IsNull(Extract(c, 20, 37.2f));   // the Convoy, out with 37.2 armour
            Assert.AreEqual(StepKind.Unknown, c.CurrentStep); Assert.AreEqual(38, c.ArmorNow());
            int bank = c.Save.Bank; Assert.AreEqual(50, bank);
            Assert.IsNull(c.LeaveRestStop()); Assert.AreEqual(StepKind.Strike, c.CurrentStep);
            c.BeginRaid(); c.LoseOp();
            Assert.AreEqual(0, c.Progress.Step); Assert.AreEqual(StepKind.Convoy, c.CurrentStep); Assert.AreEqual(Full, c.ArmorNow());
            Assert.AreEqual(bank, c.Save.Bank, "what was banked before the death stays"); Assert.IsTrue(c.Progress.InOp);
            Assert.IsTrue(c.Progress.StepPaid(2, 0), "the paid Convoy stays paid: its replay pays at Sweep rates");
            Assert.IsNull(c.StartOp(2), "relaunching resumes the op at its start"); Assert.AreEqual(0, c.Progress.Step);
        }

        [Test] public void AStepReplayedAfterAResume_PaysSweepPayAndNoCrate()
        {
            var c = WithTaken(1, 2); c.StartOp(3);   // Sabotage, ?, Convoy, ?, Sabotage, Uplink
            int bank = c.Save.Bank;
            Assert.IsNull(Extract(c, 100, Full)); Assert.AreEqual(bank + 100, c.Save.Bank, "the Strike pays in full once");
            Assert.IsNull(c.LeaveOp()); Assert.IsNull(c.StartOp(3)); Assert.AreEqual(0, c.Progress.Step, "a left op starts again at step 1, its paid steps kept");
            Assert.IsFalse(c.StepPaysFull()); Assert.AreEqual(0UL, c.ToLoadout().CratePool);
            Assert.IsNull(Extract(c, 100, Full, SalvageRules.PartItem("rail")));
            Assert.AreEqual(bank + 100 + (int)System.Math.Floor(100 * P.SweepPay + 0.5f), c.Save.Bank, "the replayed Strike pays at Sweep rates");
            Assert.IsFalse(c.Owns("rail"));
            Assert.IsNull(c.LeaveRestStop());
            Assert.IsTrue(c.StepPaysFull(), "the Convoy has not paid yet"); Assert.IsNull(Extract(c, 10, Full));
            Assert.AreEqual(bank + 110 + (int)System.Math.Floor(100 * P.SweepPay + 0.5f), c.Save.Bank);
        }

        [Test] public void ARaidLeftMidWayInAnOp_IsACrash_AndLosesTheOp()
        {
            var c = WithTaken(1); c.StartOp(2);
            Extract(c, 0, 40); c.LeaveRestStop(); c.BeginRaid(2, 2, c.Progress.Step);
            int levelBefore = c.Save.Level;
            Assert.IsTrue(c.ResolveInterrupted());
            Assert.IsFalse(c.Save.InRaid); Assert.AreEqual(0, c.Progress.Step); Assert.AreEqual(Full, c.ArmorNow());
            Assert.AreEqual(levelBefore, c.Save.Level, "no climb level reset inside an op");
        }

        [Test] public void QuittingAtAnUnknownStop_KeepsTheOpThere()
        {
            var c = WithTaken(1); c.StartOp(2); Extract(c, 0, 40);
            Assert.IsNull(c.QuitAtRestStop()); Assert.AreEqual(1, c.Progress.Checkpoint);
            var back = UnityEngine.JsonUtility.FromJson<CampaignSave>(UnityEngine.JsonUtility.ToJson(c.Save)); back.Migrate();
            var d = new Campaign(back, P); Assert.IsNull(d.StartOp(2));
            Assert.AreEqual(StepKind.Unknown, d.CurrentStep); Assert.AreEqual(40, d.ArmorNow());
            Assert.IsNotNull(Fresh().QuitAtRestStop(), "no op, no rest stop");
        }

        // GDD-D153: the Salvage yard is dropped, so no stop raises the alert: every step of an op runs at the op's own.
        [Test] public void EveryStepOfAnOp_RunsAtTheOpsOwnAlert_NeverAboveMaxAlert()
        {
            var c = WithTaken(1, 2); c.StartOp(3);   // Sabotage, ?, Convoy, ?, Sabotage, Uplink
            int own = System.Math.Min(4, P.MaxAlert);
            while (c.Progress.InOp) { Assert.AreEqual(own, c.AlertNow, "step " + c.Progress.Step); if (c.AtRestStop) c.LeaveRestStop(); else Extract(c, 0, Full); }
        }

        // ---- GDD-D153: the Unknown stop is the checkpoint, and its one choice a run survives a death

        [Test] public void AnUnknownStop_IsNoDeathCheckpoint_ButAQuitThereKeepsTheOp()
        {
            var c = WithTaken(1, 2); c.StartOp(3);   // Sabotage, ?, Convoy, ?, Sabotage, Uplink
            Extract(c, 0, 44);
            Assert.AreEqual(StepKind.Unknown, c.CurrentStep); Assert.AreEqual(1, c.Progress.Checkpoint);
            Assert.IsNull(c.QuitAtRestStop()); Assert.IsNull(c.StartOp(3)); Assert.AreEqual(1, c.Progress.Step, "a quit at the stop keeps the op there"); Assert.AreEqual(44, c.ArmorNow());
            c.LeaveRestStop(); Extract(c, 0, 30);
            Assert.IsNull(c.StartOp(3)); Assert.AreEqual(3, c.Progress.Step); Assert.AreEqual(30, c.ArmorNow());
            c.LeaveRestStop(); c.BeginRaid(); c.LoseOp();
            Assert.AreEqual(0, c.Progress.Step, "a death at step 5 starts the op over (GDD-D158)"); Assert.AreEqual(Full, c.ArmorNow());
            Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void StopDone_SurvivesAResume_AndClearsOnALostOpOrANewStart()
        {
            var c = WithTaken(1); c.StartOp(2); Extract(c, 0, 40);
            Assert.AreEqual(StopType.Chapel, c.CurrentStop); Assert.IsFalse(c.Progress.StopAnswered(1));
            Assert.IsNotNull(c.VowOffer()); Assert.IsNull(c.SkipVow());
            Assert.IsTrue(c.Progress.StopAnswered(1)); Assert.IsNull(c.VowOffer(), "one choice a visit");
            var back = UnityEngine.JsonUtility.FromJson<CampaignSave>(UnityEngine.JsonUtility.ToJson(c.Save)); back.Migrate();
            var d = new Campaign(back, P); Assert.IsNull(d.StartOp(2), "relaunch resumes");
            Assert.IsTrue(d.Progress.StopAnswered(1), "a quit and resume keeps it"); Assert.IsNull(d.VowOffer());
            d.LeaveRestStop(); d.BeginRaid(); d.LoseOp();
            Assert.AreEqual(0, d.Progress.StopDone, "GDD-D158 (4): a lost op drops its stop choices");
            Assert.IsNull(d.LeaveOp()); Assert.AreEqual(0, d.Progress.StopDone, "leaving the op drops the run's choices");
            Assert.IsNull(d.StartOp(2)); Extract(d, 0, 40);
            Assert.IsFalse(d.Progress.StopAnswered(1), "starting the op again resets its stops"); Assert.IsNull(d.Save.Validate(P));
        }

        // GDD-D153 (10): a co-op stop is a Chapel with repair and no vows (review 2026-11-20 item 1)
        [Test] public void ACoOpChapel_OffersNoVows_ButRepairs()
        {
            var c = WithTaken(1); c.StartOp(2); Extract(c, 0, 20); c.Save.Bank = 100;
            Assert.AreEqual(StopType.Chapel, c.CurrentStopFor(true));
            Assert.IsNull(c.VowOffer(coop: true), "no vows in co-op");
            Assert.IsNotNull(c.TakeVow(c.VowOffer()[0].Id, coop: true), "a co-op stop takes no vow"); Assert.AreEqual(0, c.Save.Vows);
            Assert.IsNotNull(c.SkipVow(coop: true)); Assert.AreEqual(0, c.Progress.StopDone, "nothing answered");
            Assert.IsTrue(c.SeeSafehouse(coop: true), "the chapel art is seen"); Assert.AreEqual(0, c.Save.Records.VowsSeen, "but no vow was shown");
            Assert.IsNull(c.SafehouseRepair(4, coop: true), "repair is open");
        }

        // GDD-D153 (1): no op in progress in a district this build lacks (a hand-made code; review 2026-11-20 item 4)
        [Test] public void AnOpInProgressInAnUnbuiltDistrict_FailsValidate_AndItsCodeIsRefused()
        {
            var c = WithTaken(1, 2); Assert.IsNull(c.StartOp(3)); Assert.IsNull(c.Save.Validate(P));
            Ops.SetDistrictBuilt(DistrictId.MinistryCore, false);
            StringAssert.Contains("district", c.Save.Validate(P));
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(CampaignCode.Encode(c.Save), P, out var back)); Assert.IsNull(back);
            Assert.IsNull(c.LeaveOp()); Assert.IsNull(c.Save.Validate(P), "out of the op, the save is fine");
        }

        [Test] public void RepairStaysOpen_AfterTheStopsChoice()
        {
            var c = WithTaken(1); c.StartOp(2); Extract(c, 0, 20); c.Save.Bank = 100;
            Assert.IsNull(c.SkipVow()); Assert.IsNull(c.SafehouseRepair(4), "GDD-D153 (4): repair stays open");
        }

        [Test] public void ARestStopOrNoOp_NeverMovesTheRoute_AndOnlyBanksAtSweepPay()
        {
            var c = WithTaken(1); c.StartOp(2); Extract(c, 0, Full);   // at the first stop (a Chapel)
            int bank = c.Save.Bank;
            var r = Out(c, 10, Full); r.Kind = StepKind.Strike;
            Assert.IsNotNull(c.CompleteRaid(r)); Assert.AreEqual(1, c.Progress.Step);
            Assert.AreEqual(bank + (int)System.Math.Floor(10 * P.SweepPay + 0.5f), c.Save.Bank);
            var f = Fresh();
            Assert.IsNotNull(f.CompleteRaid(Out(f, 10, Full))); Assert.IsFalse(f.Progress.InOp);
            Assert.AreEqual((int)System.Math.Floor(10 * P.SweepPay + 0.5f), f.Save.Bank);
            Assert.IsNotNull(f.LeaveRestStop()); Assert.IsNotNull(f.SafehouseRepair(10));
        }

        [Test] public void AGuestsRaidInSomeoneElsesOp_NeverAdvancesItsRouteOrTakesANode()
        {
            // a veteran on op 3's uplink step plays in a host's op 1 Sweep: the result names op 1 step 0, not op 3 step 5
            var c = WithTaken(1, 2); c.StartOp(3);
            for (int i = 0; i < 5; i++) { if (c.AtRestStop) c.LeaveRestStop(); else Extract(c, 0, Full); }
            Assert.AreEqual(StepKind.Uplink, c.CurrentStep);
            int bank = c.Save.Bank;
            var host = new RaidResult { Scrap = 100, MaxArmor = 100f, ArmorEnd = 5, Present = true, OpId = 1, OpStep = 0, Kind = StepKind.Uplink, CrateItem = SalvageRules.PartItem("rail") };
            Assert.IsNotNull(c.CompleteRaid(host));
            Assert.AreEqual(5, c.Progress.Step); Assert.IsFalse(c.Progress.IsDone(3)); Assert.IsFalse(c.Owns("rail"));
            Assert.AreEqual(bank + (int)System.Math.Floor(100 * P.SweepPay + 0.5f), c.Save.Bank);
            var gone = Out(c, 100, Full); gone.Present = false;
            Assert.IsNotNull(c.CompleteRaid(gone)); Assert.AreEqual(5, c.Progress.Step); Assert.AreEqual(bank + (int)System.Math.Floor(100 * P.SweepPay + 0.5f), c.Save.Bank, "not there, nothing banked");
            c.BeginRaid(); c.LoseOp(false); Assert.AreEqual(5, c.Progress.Step, "a death in someone else's op moves nothing");
        }

        // ---- armour

        [Test] public void Armour_CarriesAsAWholeNumber_ClampedToTheMax_AnOpStartsFull()
        {
            var c = WithTaken(1); c.StartOp(2);
            Assert.AreEqual(Full, c.ArmorNow());
            Extract(c, 0, 0.3f); Assert.AreEqual(1, c.Progress.CarriedArmor, "any armour left rounds up to 1");
            Assert.AreEqual(1, c.ArmorNow(), "default: no start-armour floor (kr0 2026-11-18), the raid starts at the carried armour");
            c.LeaveRestStop(); Extract(c, 0, Full + 500f); Assert.AreEqual(Full, c.ArmorNow(), "clamped to the max");
            Assert.IsNull(c.Save.Validate(P));
        }

        // ---- refits only before an op (kr0 2026-11-18, q-foundry-refit: "Only before the op")

        [Test] public void NoRefit_OnceAnOpHasMovedOn_ButBeforeAndAtItsStartYes()
        {
            var c = WithTaken(1); c.Save.Bank = P.MaxBank; Assert.IsTrue(c.CanRefit(), "between ops");
            Assert.IsNull(c.Buy("slag")); Assert.IsNull(c.Fit(Slot.Core, Parts.Starter[(int)Slot.Core])); Assert.IsNull(c.Fit(Slot.Core, "slag"));
            Assert.IsNull(c.StartOp(2)); Assert.IsTrue(c.CanRefit(), "started, nothing extracted: the op has not begun (a death at step 0 retries here)");
            c.BeginRaid(); c.LoseOp(); Assert.IsTrue(c.CanRefit(), "a death at the start retries from the garage");
            Extract(c, 0, Full - 20); Assert.IsFalse(c.CanRefit());          // op 2's first raid paid: now at its first stop (a Chapel)
            int bank = c.Save.Bank; string fitted = c.FittedIn(Slot.Core);
            Assert.AreEqual(Campaign.RefitRefused, c.Fit(Slot.Core, Parts.Starter[(int)Slot.Core]), "fit");   // GDD-D184: buying from Dao stays open mid-op (it fits nothing; CampaignTests)
            Assert.AreEqual(Campaign.RefitRefused, c.Upgrade("slag"), "weapon upgrade"); Assert.AreEqual(Campaign.RefitRefused, c.UpgradeNet(1), "Netsight upgrade");
            Assert.AreEqual(Campaign.RefitRefused, c.SetHand(0, 1), "loadout hand");
            StringAssert.Contains("Chapel", Campaign.RefitRefused); StringAssert.DoesNotContain("Safehouse", Campaign.RefitRefused);
            Assert.AreEqual(bank, c.Save.Bank); Assert.AreEqual(fitted, c.FittedIn(Slot.Core), "nothing changed");
            Assert.IsNull(c.SafehouseRepair(4), "the rest stop repairs");
            c.LeaveRestStop(); Assert.IsFalse(c.CanRefit(), "still mid-op after the stop");
            c.BeginRaid(); c.LoseOp(); Assert.IsTrue(c.CanRefit(), "GDD-D158: a lost op starts over, so the garage refits again");
            c.LeaveOp(); Assert.IsTrue(c.CanRefit(), "leaving the op opens the garage again");
        }

        // GDD-D184 (2), exploit-hunter EX-1/EX-2: Dao trades under the refit rule: between ops and at an op's start, never once it has moved on.
        [Test] public void Dao_BuysAndSells_BetweenOpsAndAtAnOpsStart_NeverMidOp()
        {
            var c = WithTaken(1); c.Save.Bank = P.MaxBank / 2;
            Assert.IsNull(c.Buy("slag"), "between ops"); Assert.IsNull(c.Buy("cryo"));
            Assert.IsNull(c.StartOp(2)); Assert.IsTrue(c.CanRefit()); Assert.IsNull(c.Sell("cryo"), "at the op's start");
            Extract(c, 0, Full - 20); Assert.IsFalse(c.CanRefit());
            int bank = c.Save.Bank;
            Assert.AreEqual(Campaign.DaoClosed, c.Buy("mortar"), "no buy mid-op"); Assert.IsFalse(c.Owns("mortar"));
            Assert.AreEqual(Campaign.DaoClosed, c.Sell("slag"), "no sale mid-op"); Assert.IsTrue(c.Owns("slag"));
            Assert.AreEqual(bank, c.Save.Bank, "nothing changed");
            c.LeaveOp(); Assert.IsNull(c.Sell("slag"), "open again once the op is left");
        }

        [Test] public void ARefit_AfterAnOpIsTaken_IsOpenAgain()
        {
            var c = WithTaken(1, 2); Assert.IsTrue(c.CanRefit()); c.Save.Bank = P.MaxBank; Assert.IsNull(c.Buy("slag"));
        }

        [Test] public void MinStartArmorFrac_DefaultsToNoFloor_AndAProfileValueRaisesTheStart()
        {
            Assert.AreEqual(0f, RulesProfile.Default.MinStartArmorFrac);
            var floored = P.With(p => p.MinStartArmorFrac = 0.25f);
            var c = new Campaign(CampaignSave.NewCampaign(7), floored);
            Finish(c, 1); Assert.IsNull(c.StartOp(2));
            int floor = (int)System.Math.Ceiling(c.MaxArmorNow() * 0.25f);
            Extract(c, 0, 0.3f); Assert.AreEqual(1, c.Progress.CarriedArmor);
            Assert.AreEqual(floor, c.ArmorNow(), "a profile floor lifts a low carried armour to MinStartArmorFrac of max");
            Assert.AreEqual(floor, c.MinStartArmor());
        }

        [Test] public void ARefitToALowerMax_ClampsTheCarriedArmour_AndTheSaveStillValidates()
        {
            var c = WithTaken(1); c.Save.Bank = P.MaxBank; Assert.IsNull(c.Buy("slag")); Assert.IsNull(c.Fit(Slot.Core, "slag"));   // +60 armour
            Assert.IsNull(c.StartOp(2)); int big = c.MaxArmorNow(); Assert.Greater(big, Full);
            Extract(c, 0, big);
            Assert.IsNotNull(c.Fit(Slot.Core, Parts.Starter[(int)Slot.Core]), "no refits once the op has moved on (kr0 2026-11-18); a hand-edited save is the way to a lower max");
            c.Save.Fitted[(int)Slot.Core] = Parts.Starter[(int)Slot.Core]; c.LeaveRestStop();
            Assert.AreEqual(c.MaxArmorNow(), c.Progress.CarriedArmor); Assert.IsNull(c.Save.Validate(P));
            c.Progress.CarriedArmor = c.MaxArmorNow() + 1; Assert.IsNotNull(c.Save.Validate(P), "above the fitted mech's max");
        }

        [Test] public void SafehouseRepair_IsFree_AndCapsAtTheMax()   // kr0 2026-11-23: no paying to repair at a Chapel
        {
            var c = WithTaken(1); c.StartOp(2); Extract(c, 0, 20);
            c.Save.Bank = 100;
            Assert.AreEqual(0, c.SafehouseRepairPrice(1)); Assert.AreEqual(0, c.SafehouseRepairPrice(1000));
            Assert.IsNull(c.SafehouseRepair(8)); Assert.AreEqual(100, c.Save.Bank); Assert.AreEqual(28, c.ArmorNow());
            Assert.IsNull(c.SafehouseRepair(1000)); Assert.AreEqual(Full, c.ArmorNow());
            Assert.AreEqual(100, c.Save.Bank, "free");
            Assert.IsNotNull(c.SafehouseRepair(5), "armour is full");
            c.LeaveRestStop(); c.BeginRaid(); c.LoseOp();
            Assert.AreEqual(Full, c.ArmorNow(), "a lost op starts over at full armour");
        }

        [Test] public void ThirtyFourOnePointRepairs_StillCostNothing_AtTheChapel()
        {
            var c = WithTaken(1); c.StartOp(2); Extract(c, 0, Full - 34); c.Save.Bank = 100;
            for (int i = 0; i < 34; i++) Assert.IsNull(c.SafehouseRepair(1));
            Assert.AreEqual(Full, c.ArmorNow()); Assert.AreEqual(100, c.Save.Bank);
        }

        [Test] public void ChapelRepair_NeedsNoScrap_ButIsRefusedAwayFromAChapel()
        {
            var c = WithTaken(1); c.StartOp(2);
            Assert.IsNotNull(c.SafehouseRepair(4), "the Convoy is not a Chapel");
            Extract(c, 0, Full / 2); c.Save.Bank = 0;
            // cause: the Chapel repairs free (kr0 2026-11-23), so an empty bank no longer refuses it
            Assert.IsNull(c.SafehouseRepair(4)); Assert.AreEqual(Full / 2 + 4, c.ArmorNow()); Assert.AreEqual(0, c.Save.Bank);
            // a stop that draws the Defector (slice 2's type, built here for the test) is no Chapel: no repair, no vows
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var d = WithTaken(1); d.StartOp(2); Extract(d, 0, 10); d.Save.Bank = 100;
            Assert.AreEqual(StopType.Defector, d.CurrentStop); Assert.IsNotNull(d.SafehouseRepair(4), "the Defector does not repair"); Assert.IsNull(d.VowOffer());
            Assert.AreEqual(StopType.Chapel, d.CurrentStopFor(true), "GDD-D153 (10): a co-op stop is a Chapel"); Assert.IsNull(d.SafehouseRepair(4, coop: true));
        }

        // ---- Sweeps and the crate

        [Test] public void ASweep_PaysSweepPayOfTheScrap_AndCarriesNoCrate()
        {
            var c = WithTaken(1); int bank = c.Save.Bank;
            Assert.IsNull(c.StartOp(1)); Assert.IsTrue(c.Progress.Sweep);
            Assert.AreEqual(0UL, c.ToLoadout().CratePool, "a Sweep's raids carry no crate");
            c.BeginRaid(); Assert.IsNull(Extract(c, 101, Full, SalvageRules.PartItem("rail")));
            Assert.AreEqual(bank + (int)System.Math.Floor(101 * P.SweepPay + 0.5f), c.Save.Bank);
            Assert.IsFalse(c.Owns("rail"), "a Sweep pays no crate item"); Assert.AreEqual(1, c.Progress.Step, "GDD-D210: on to op 1's stop");
        }

        [Test] public void TheOpsCrate_IsOnItsUplinkRaidOnly_KeptPerOp_AndApartFromTheClimbsFlag()
        {
            var c = WithTaken(1); c.Save.CrateTaken = true; int bank = c.Save.Bank;
            Assert.IsNull(c.StartOp(2));
            Assert.AreEqual(0UL, c.ToLoadout().CratePool, "the Convoy carries no crate");
            Assert.IsNull(Extract(c, 33, Full, SalvageRules.PartItem("rail"))); Assert.AreEqual(bank + 33, c.Save.Bank);
            Assert.IsFalse(c.Owns("rail"), "a crate item from a Convoy is stripped");
            c.LeaveRestStop(); Assert.AreEqual(StepKind.Strike, c.CurrentStep); Assert.AreEqual(0UL, c.ToLoadout().CratePool);
            Assert.IsNull(Extract(c, 0, Full, SalvageRules.PartItem("rail"))); Assert.IsFalse(c.Owns("rail"), "nor from a Strike");
            c.LeaveRestStop(); Assert.AreEqual(StepKind.Uplink, c.CurrentStep);
            Assert.AreNotEqual(0UL, c.ToLoadout().CratePool, "the uplink raid carries the op's crate; the climb's mark does not reach ops");
            Assert.IsNull(Extract(c, 0, Full, SalvageRules.PartItem("rail")));
            Assert.IsTrue(c.Owns("rail")); Assert.IsTrue(c.Progress.CrateBanked(2)); Assert.IsTrue(c.Progress.IsDone(2));
        }

        [Test] public void AnOpsCrate_LeavesTheClimbsCrateMarkAlone()
        {
            var c = WithTaken(1); Assert.IsFalse(c.Save.CrateTaken);
            Assert.IsNull(c.StartOp(2));
            for (int i = 0; i < 4; i++) { if (c.AtRestStop) c.LeaveRestStop(); else Extract(c, 0, Full); }
            Assert.IsNull(Extract(c, 0, Full, SalvageRules.PartItem("rail")));
            Assert.IsTrue(c.Owns("rail")); Assert.IsFalse(c.Save.CrateTaken);
        }

        // ---- the save and the code

        [Test] public void Validate_RejectsAStepPastTheRouteAnOpNotUnlockedNegativeArmourAndBadBits()
        {
            var c = WithTaken(1); c.StartOp(2); Assert.IsNull(c.Save.Validate(P));
            var q = c.Progress;
            q.Step = Ops.Get(2).Route.Length; Assert.IsNotNull(c.Save.Validate(P), "step past the route"); q.Step = 0;
            q.CarriedArmor = -1; Assert.IsNotNull(c.Save.Validate(P), "negative armour"); q.CarriedArmor = Full;
            q.CheckpointArmor = OpProgress.ArmorCap(P) + 1; Assert.IsNotNull(c.Save.Validate(P), "armour above the cap"); q.CheckpointArmor = Full;
            q.Checkpoint = 2; q.Step = 2; Assert.IsNotNull(c.Save.Validate(P), "the Strike is no rest stop"); q.Checkpoint = 0; q.Step = 0;
            q.Checkpoint = 1; Assert.IsNotNull(c.Save.Validate(P), "checkpoint past the step"); q.Checkpoint = 0;
            q.Op = 4; Assert.IsNotNull(c.Save.Validate(P), "op 4 not unlocked"); q.Op = 2;
            q.Sweep = true; Assert.IsNotNull(c.Save.Validate(P), "a Sweep of an op not taken"); q.Sweep = false;
            int seed = q.OpSeed;
            q.OpSeed = 0; Assert.IsNotNull(c.Save.Validate(P), "an op without a seed"); q.OpSeed = seed + 1; Assert.IsNotNull(c.Save.Validate(P), "a seed that is not the op's"); q.OpSeed = seed;
            int run = q.Run;
            q.Run = 0; Assert.IsNotNull(c.Save.Validate(P), "an op in progress with no run"); q.Run = -1; Assert.IsNotNull(c.Save.Validate(P), "a negative run count"); q.Run = run;
            q.StopDone = 1 << 1; Assert.IsNotNull(c.Save.Validate(P), "a stop choice at a stop not reached yet"); q.StopDone = 1; Assert.IsNotNull(c.Save.Validate(P), "a stop choice at a mission"); q.StopDone = 0;
            q.Exposed = 1 << Stops.ExposedTypes; Assert.IsNotNull(c.Save.Validate(P), "an unknown exposed type"); q.Exposed = Stops.ExposedMaskAll; Assert.IsNull(c.Save.Validate(P)); q.Exposed = 0;
            q.StallBought = 1; Assert.IsNotNull(c.Save.Validate(P), "stall goods with no stop reached"); q.StallBought = 0;
            Assert.IsNull(c.Save.Validate(P));
            q.Unlocked |= 1u << Ops.Count; Assert.IsNotNull(c.Save.Validate(P), "a bit past op 4"); q.Unlocked &= Ops.AllBits;
            q.Unlocked |= Ops.Bit(4); Assert.IsNotNull(c.Save.Validate(P), "op 4 unlocked before 3 is done"); q.Unlocked &= ~Ops.Bit(4);
            q.Unlocked &= ~Ops.Bit(2); Assert.IsNotNull(c.Save.Validate(P), "op 2 follows from op 1 done"); q.Unlocked |= Ops.Bit(2);
            q.Done |= Ops.Bit(2); q.Unlocked = Ops.UnlockedBy(q.Done); Assert.IsNotNull(c.Save.Validate(P), "op 2 is done but runs as a first run"); q.Done &= ~Ops.Bit(2); q.Unlocked = Ops.UnlockedBy(q.Done);
            q.Paid[0] = 0x80; Assert.IsNotNull(c.Save.Validate(P), "a paid step past op 1's route"); q.Paid[0] = 1;
            q.Done = Ops.Bit(1) | Ops.Bit(4); q.Unlocked = Ops.UnlockedBy(q.Done); Assert.IsNotNull(c.Save.Validate(P), "op 4 done before ops 2 and 3"); q.Done = Ops.Bit(1); q.Unlocked = Ops.UnlockedBy(q.Done);
            q.Step = 4; Assert.IsNotNull(c.Save.Validate(P), "a first run past raid steps that never paid"); q.Step = 0;
            Assert.IsNull(c.Save.Validate(P));
            c.LeaveOp(); q.Step = 1; Assert.IsNotNull(c.Save.Validate(P), "a step outside an op"); q.Step = 0;
            q.Crack = 300; Assert.IsNotNull(c.Save.Validate(P), "an op meter outside an op"); q.Crack = 0;
            q.StopDone = 2; Assert.IsNotNull(c.Save.Validate(P), "a stop choice outside an op"); q.StopDone = 0;
            q.Exposed = 3; Assert.IsNotNull(c.Save.Validate(P), "GDD-D158 (5), EX-5: the Stolen plans end with the op"); q.Exposed = 0;
            c.Save.ClimbCrack = 5000; Assert.IsNull(c.Save.Validate(P), "the climb's clock lives outside any op"); c.Save.ClimbCrack = 0;
            c.Save.OpState = null; Assert.IsNotNull(c.Save.Validate(P));
        }

        [Test] public void TheSave_RoundTripsThroughJsonUtility_MidOp()
        {
            var c = WithTaken(1); c.StartOp(2, 777); Extract(c, 12, 41); c.Progress.CrateOps = Ops.Bit(1);
            c.Progress.StopDone = 1 << 1; c.Progress.Crack = 1234; c.Progress.Exposed = 0b11110110; c.Progress.StallBought = 0b011;
            c.Save.ClimbCrack = 2345; c.Save.Records.PlansLore = 0b101;
            var json = UnityEngine.JsonUtility.ToJson(c.Save);
            StringAssert.Contains(Cur, json); StringAssert.Contains("\"OpState\":", json);
            var back = UnityEngine.JsonUtility.FromJson<CampaignSave>(json); back.Migrate();
            Assert.IsNull(back.Validate(P));
            AssertSame(c.Progress, back.OpState);
            Assert.AreEqual(2345, back.ClimbCrack); Assert.AreEqual(0b101, back.Records.PlansLore);
        }

        static void AssertSame(OpProgress q, OpProgress p)
        {
            Assert.AreEqual((q.Done, q.Unlocked, q.Op, q.Step, q.Checkpoint, q.CarriedArmor, q.CheckpointArmor, q.Sweep, q.InOp),
                            (p.Done, p.Unlocked, p.Op, p.Step, p.Checkpoint, p.CarriedArmor, p.CheckpointArmor, p.Sweep, p.InOp));
            Assert.AreEqual((q.CrateOps, q.OpSeed, q.SeedBase, q.Run), (p.CrateOps, p.OpSeed, p.SeedBase, p.Run));
            Assert.AreEqual((q.StopDone, q.Crack, q.Exposed, q.StallBought), (p.StopDone, p.Crack, p.Exposed, p.StallBought));
            CollectionAssert.AreEqual(q.Paid, p.Paid);
        }

        static readonly string Cur = "\"Version\":" + CampaignSave.CurrentVersion;   // the version JsonUtility writes today (12 since GDD-D158)
        static string WithoutOps(string json) => System.Text.RegularExpressions.Regex.Replace(json, ",?\"OpState\":\\{[^}]*\\}", "");

        [Test] public void AVersion3File_Loads_WithOp1Unlocked_AndDoneWhenThePilotHasExtracted()
        {
            var s = CampaignSave.NewCampaign(7);
            var json = WithoutOps(UnityEngine.JsonUtility.ToJson(s)).Replace(Cur, "\"Version\":3");
            StringAssert.DoesNotContain("\"OpState\"", json);
            var old = UnityEngine.JsonUtility.FromJson<CampaignSave>(json); Assert.AreEqual(3, old.Version); old.Migrate();
            Assert.AreEqual(CampaignSave.CurrentVersion, old.Version); Assert.IsNull(old.Validate(P));
            Assert.AreEqual(Bits(1), old.OpState.Unlocked); Assert.AreEqual(0u, old.OpState.Done);

            s.Records.Extracts = 3; s.Level = 2; s.Highest = 2;
            json = WithoutOps(UnityEngine.JsonUtility.ToJson(s)).Replace(Cur, "\"Version\":3");
            old = UnityEngine.JsonUtility.FromJson<CampaignSave>(json); old.Migrate();
            Assert.IsNull(old.Validate(P));
            Assert.AreEqual(Bits(1), old.OpState.Done, "a pilot with an extract is not sent back through First Light"); Assert.AreEqual(Bits(1, 2), old.OpState.Unlocked);
            Assert.IsFalse(old.OpState.InOp);
        }

        [Test] public void AVersion3FileThatStillHoldsAnOpsBlock_IsMigratedFromItsRecords()
        {
            var c = WithTaken(1, 2); c.Save.Records.Extracts = 0;
            var json = UnityEngine.JsonUtility.ToJson(c.Save).Replace(Cur, "\"Version\":3");
            var old = UnityEngine.JsonUtility.FromJson<CampaignSave>(json); old.Migrate();
            Assert.AreEqual(Bits(1), old.OpState.Unlocked, "a version 3 file never carried ops: they come from the records");
        }

        static string Code(List<byte> body)
        {
            uint h = 2166136261u; foreach (var x in body) { h ^= x; h *= 16777619u; }
            var full = new List<byte>(body); for (int i = 0; i < 4; i++) full.Add((byte)(h >> (8 * i)));
            return "HL1-" + System.Convert.ToBase64String(full.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
        static List<byte> Body(string code)
        {
            var t = code.Substring(4).Replace('-', '+').Replace('_', '/'); t = t.PadRight((t.Length + 3) / 4 * 4, '=');
            var b = new List<byte>(System.Convert.FromBase64String(t)); b.RemoveRange(b.Count - 4, 4); return b;
        }

        [Test] public void ACode_RoundTripsTheOpBlock()
        {
            var c = WithTaken(1); c.StartOp(2, 777); Extract(c, 12, 41); c.Progress.CrateOps = Ops.Bit(1); c.SkipVow(); c.LeaveRestStop();
            c.Progress.Crack = 2800; c.Progress.Exposed = 0b11001; c.Progress.StallBought = 0b101;
            Assert.AreEqual(1 << 1, c.Progress.StopDone); Assert.Greater(c.Progress.Run, 1, "WithTaken ran op 1 first");
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), P, out var b));
            AssertSame(c.Progress, b.OpState);
            var s = WithTaken(1); s.StartOp(1);
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(s.Save), P, out b)); Assert.IsTrue(b.OpState.Sweep && b.OpState.InOp);
        }

        [Test] public void ACodeWithABadOpBlock_IsRefused()
        {
            var c = WithTaken(1); c.StartOp(2);
            var body = Body(CampaignCode.Encode(c.Save));
            int at = body.Count - CampaignCode.OpBlockBytes;
            body[at + 3] = 9;   // step 9 of a five-step route
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(Code(body), P, out _));
            body[at + 3] = 0; body[at + 1] = 0x7F;   // an op past op 4 unlocked
            StringAssert.Contains("not a valid campaign", CampaignCode.Decode(Code(body), P, out _));
        }
    }
}
