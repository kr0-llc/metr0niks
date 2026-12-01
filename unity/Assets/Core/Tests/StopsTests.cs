using System.Collections.Generic;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // GDD-D153 slice 1: the Unknown stop's draw (Stops.TypeAt), the built types, the tunables and the campaign's run count. One rule per test.
    public class StopsTests
    {
        static readonly RulesProfile P = RulesProfile.Default;
        static StepKind[] Route(int op) => Ops.Get(op).Route;

        [SetUp] public void ShipTheTables() { Ops.ResetBuilt(); Stops.ResetBuilt(); Collection.BulwarksOn = true; }   // the plan tests below count all 8 types; the shipping state (off) has its own test
        [TearDown] public void BulwarksBackOff() { Collection.BulwarksOn = false; }
        [Test] public void GDD_D190_TheDefectorNeverOffersTheBulwark_AndSevenAreOfferable()
        {
            Collection.BulwarksOn = false;
            for (int run = 1; run <= 400; run++) CollectionAssert.DoesNotContain(Stops.PlansOffer(31, run, 1, 0, true), (int)Stops.Unit.Bulwark);
            Assert.AreEqual(6, Stops.Offerable(false)); Assert.AreEqual(7, Stops.Offerable(true));
            Assert.AreEqual(0, Stops.PlansOffer(5, 1, 1, 255 & ~(1 << (int)Stops.Unit.Bulwark), true).Length, "everything else exposed: nothing left to offer");
        }
        [TearDown] public void PutTheTablesBack() { Ops.ResetBuilt(); Stops.ResetBuilt(); }

        static void BuildAllTypes() { Stops.SetBuilt(StopType.Chapel, true); Stops.SetBuilt(StopType.Bazaar, true); Stops.SetBuilt(StopType.Defector, true); }
        // the Unknown steps of a route, in order
        static List<int> StopSteps(StepKind[] route) { var l = new List<int>(); for (int i = 0; i < route.Length; i++) if (route[i] == StepKind.Unknown) l.Add(i); return l; }

        // ---- the built types and the tunables

        [Test] public void AllThreeTypesAreBuilt_ChapelNightBazaarAndTheDefector()
        {
            Assert.IsTrue(Stops.Built(StopType.Chapel)); Assert.IsTrue(Stops.Built(StopType.Bazaar)); Assert.IsTrue(Stops.Built(StopType.Defector));
        }

        [Test] public void TheShippedTable_DrawsEveryType_AndEveryOpOffersARepair()
        {
            var seen = new HashSet<StopType>();
            for (int run = 1; run <= 300; run++)
            {
                bool repair = false;
                foreach (int step in StopSteps(Route(2))) { var t = Stops.TypeAt(Ops.SeedFor(7, 2), run, Route(2), step).Value; seen.Add(t); repair |= t != StopType.Defector; }
                Assert.IsTrue(repair, $"run {run}: a Chapel or a Night Bazaar");
            }
            Assert.AreEqual(3, seen.Count);
        }

        [Test] public void ChapelOnly_LeavesTheChapelAloneBuilt_AndResetPutsTheShippedTableBack()
        {
            Stops.ChapelOnly();
            Assert.IsTrue(Stops.Built(StopType.Chapel)); Assert.IsFalse(Stops.Built(StopType.Bazaar)); Assert.IsFalse(Stops.Built(StopType.Defector));
            Stops.ResetBuilt(); Assert.IsTrue(Stops.Built(StopType.Defector)); Assert.IsTrue(Stops.Built(StopType.Bazaar));
        }

        [Test] public void TheTunables_AreGddD153s()
        {
            Assert.AreEqual(40, Stops.WipeScale); Assert.AreEqual(60, Stops.PlansScale); Assert.AreEqual(1.5f, Stops.PlansDamage);
            Assert.AreEqual(75, Stops.BazaarPercent, "GDD-D241"); Assert.AreEqual(200, Stops.BazaarNetPrice);
            Assert.AreEqual(2, Stops.BazaarRepairPerScrap); Assert.AreEqual(1, Stops.StallGoods, "GDD-D224: one weapon a visit"); Assert.AreEqual(3, Stops.MalfunctionOneIn);
            Assert.AreEqual(0.25f, Stops.MalfunctionArmor);
            Assert.AreEqual(8, Stops.ExposedTypes); Assert.AreEqual(255, Stops.ExposedMaskAll);
            Assert.AreEqual(10, Stops.PlansOneIn); Assert.AreEqual(6, Stops.PlansCap); Assert.AreEqual(2, Stops.PlansSmallCap); Assert.AreEqual(2, Stops.PlansCards);
            Assert.AreEqual(1250, Stops.PlansCrack, "GDD-D158 (5): Stolen plans, +1,250 to this op's meter (kr0 2026-11-21; it replaces D171's tier-2 start)"); Assert.AreEqual(1000, Stops.ExpungeCrack, "GDD-D158 (6): Expunge records");
            Assert.AreEqual(5, (int)Stops.Unit.Drone); Assert.AreEqual(6, (int)Stops.Unit.Tick); Assert.AreEqual(7, (int)Stops.Unit.Warden, "the new types append: the bits of the first five never move");
            Assert.AreEqual(9, Stops.GoodCount); Assert.AreEqual(511, Stops.StallMaskAll, "a bit per Bazaar good");
        }

        // ---- the Plans' offer and the weak-point roll (GDD-D153 (8), reworked 2026-11-20)

        // GDD-D233 (2): Stolen plans are back beside Expunge records (GDD-D224 had cut them)
        [Test] public void ThePlansOffer_IsTwoDistinctUnexposedTypes_FixedBySeedRunAndStep()
        {
            for (int run = 1; run <= 40; run++)
            {
                var a = Stops.PlansOffer(777, run, 3, 0, false);
                Assert.AreEqual(2, a.Length); Assert.AreNotEqual(a[0], a[1]);
                CollectionAssert.AreEqual(a, Stops.PlansOffer(777, run, 3, 0, false), "same seed, run and step: the same two");
                foreach (int u in a) Assert.IsTrue(u >= 0 && u < Stops.ExposedTypes);
            }
        }
        [Test] public void ThePlansOffer_NeverNamesAnExposedType()
        {
            int exposed = 0b00011111;   // the original five
            for (int run = 1; run <= 40; run++) foreach (int u in Stops.PlansOffer(5, run, 1, exposed, false)) Assert.IsTrue(u == 5 || u == 6, "only the drone or the tick is left");
        }
        [Test] public void ThePlansOffer_ShrinksAsTypesRunOut()
        {
            Assert.AreEqual(1, Stops.PlansOffer(5, 1, 1, 0b01111111 & ~(1 << 6), false).Length, "one type left: one card");
            Assert.AreEqual(0, Stops.PlansOffer(5, 1, 1, 0b01111111, false).Length, "seven exposed, no Warden: none offered (the cap is 7)");
            Assert.AreEqual(0, Stops.PlansOffer(5, 1, 1, 255, true).Length);
        }
        [Test] public void ThePlansOffer_NamesTheWardenOnlyWhenTheRulesFieldIt()
        {
            CollectionAssert.AreEqual(new[] { (int)Stops.Unit.Warden }, Stops.PlansOffer(5, 1, 1, 0b01111111, true), "with the Warden fielded the eighth is offered");
            for (int run = 1; run <= 60; run++) CollectionAssert.DoesNotContain(Stops.PlansOffer(9, run, 2, 0, false), (int)Stops.Unit.Warden);
        }
        [Test] public void Offerable_CountsSevenWithoutTheWarden_EightWith()
        {
            Assert.AreEqual(7, Stops.Offerable(false)); Assert.AreEqual(8, Stops.Offerable(true));
        }
        [Test] public void ThePlansOffer_ReachesEveryOfferableType()
        {
            var seen = new HashSet<int>();
            for (int run = 1; run <= 400; run++) foreach (int u in Stops.PlansOffer(31, run, 1, 0, true)) seen.Add(u);
            Assert.AreEqual(8, seen.Count);
        }
        // GDD-D224: the stall stocks weapons only: Supply (7) and the third Netsight slot (8) never, over 200 seeds
        [Test] public void TheStall_NeverStocksTheNetsightGoods()
        {
            var save = CampaignSave.NewCampaign(7); bool any = false;
            for (int seed = 1; seed <= 200; seed++)
                foreach (int g in Stops.StallStock(save, seed * 131, 1 + seed % 3, 1, 0)) { Assert.Less(g, Stops.SupplyGood, Stops.GoodName(g)); any = true; }
            Assert.IsTrue(any, "a fresh pilot lacks some weapon");
        }
        // GDD-D224: the Malfunction rule is cut: no good ever malfunctions
        [Test] public void NoGoodEverMalfunctions()
        {
            for (int run = 1; run <= 200; run++) for (int g = 0; g < Stops.GoodCount; g++) Assert.IsFalse(Stops.Malfunctions(4242, run, 1, g));
        }
        [Test] public void ThePlansRoll_HitsAboutOneInTen_Over3000Ids()
        {
            int hits = 0; for (int id = 1; id <= 3000; id++) if (Stops.PlansRoll(1234, id)) hits++;
            Assert.AreEqual(300, hits, 50, "1 in 10 within about 1.7% of 3,000");
            hits = 0; for (int id = 1; id <= 3000; id++) if (Stops.PlansRoll(98765, id)) hits++;
            Assert.AreEqual(300, hits, 50);
        }
        [Test] public void ThePlansRoll_IsStateless_SameInputsSameRoll()
        {
            for (int id = 1; id <= 200; id++) Assert.AreEqual(Stops.PlansRoll(42, id), Stops.PlansRoll(42, id));
            int diff = 0; for (int id = 1; id <= 200; id++) if (Stops.PlansRoll(42, id) != Stops.PlansRoll(43, id)) diff++;
            Assert.Greater(diff, 0, "another raid seed rolls other mobs");
        }

        [Test] public void TheArrivalTitles_AreChapelNightBazaarAndTheDefector()
        {
            Assert.AreEqual("CHAPEL", Stops.Title(StopType.Chapel)); Assert.AreEqual("NIGHT BAZAAR", Stops.Title(StopType.Bazaar)); Assert.AreEqual("THE DEFECTOR", Stops.Title(StopType.Defector));
        }

        // ---- the draw

        [Test] public void TheSameSeedRunAndStep_DrawTheSameType()
        {
            BuildAllTypes();
            for (int run = 1; run <= 50; run++)
                foreach (int step in StopSteps(Route(2)))
                    Assert.AreEqual(Stops.TypeAt(Ops.SeedFor(4242, 2), run, Route(2), step), Stops.TypeAt(Ops.SeedFor(4242, 2), run, Route(2), step), $"run {run} step {step}");
        }

        [Test] public void AMissionStep_HasNoStopType()
        {
            BuildAllTypes();
            Assert.IsNull(Stops.TypeAt(77, 1, Route(2), 0)); Assert.IsNull(Stops.TypeAt(77, 1, Route(2), 4));
            Assert.IsNull(Stops.TypeAt(77, 1, Route(2), -1)); Assert.IsNull(Stops.TypeAt(77, 1, Route(2), 5)); Assert.IsNull(Stops.TypeAt(77, 1, null, 0));
            Assert.IsNotNull(Stops.TypeAt(77, 1, Route(2), 1));
        }

        [Test] public void EveryBuiltType_IsEquallyLikely_Over3000Draws_Within3Percent()
        {
            BuildAllTypes();
            int opSeed = Ops.SeedFor(4242, 2);
            foreach (int step in StopSteps(Route(2)))
            {
                var n = new int[Stops.TypeCount];
                for (int run = 1; run <= 3000; run++) n[(int)Stops.TypeAt(opSeed, run, Route(2), step).Value]++;
                for (int t = 0; t < Stops.TypeCount; t++) Assert.That(n[t], Is.InRange(1000 - 90, 1000 + 90), $"step {step}: {(StopType)t} drawn {n[t]} times");
            }
        }

        [Test] public void ARun_DrawsAtMostOneOfEachType()
        {
            BuildAllTypes();
            for (int op = 1; op <= Ops.Count; op++)
                for (int run = 1; run <= 300; run++)
                {
                    var seen = new HashSet<StopType>();
                    foreach (int step in StopSteps(Route(op))) Assert.IsTrue(seen.Add(Stops.TypeAt(Ops.SeedFor(99, op), run, Route(op), step).Value), $"op {op} run {run}: a type twice");
                }
        }

        [Test] public void ARouteWithMoreStopsThanTypes_DrawsEachOnce_ThenItsExtrasFromEveryType()
        {
            BuildAllTypes();
            var route = new[] { StepKind.Unknown, StepKind.Unknown, StepKind.Unknown, StepKind.Unknown, StepKind.Uplink };
            var fourth = new HashSet<StopType>();
            for (int run = 1; run <= 200; run++)
            {
                var first3 = new HashSet<StopType>();
                for (int step = 0; step < 3; step++) first3.Add(Stops.TypeAt(5, run, route, step).Value);
                Assert.AreEqual(3, first3.Count, "the first three stops are the three types");
                fourth.Add(Stops.TypeAt(5, run, route, 3).Value);
            }
            Assert.AreEqual(3, fourth.Count, "the extra stop draws from every type");
        }

        [Test] public void OnlyBuiltTypes_AreDrawn()
        {
            Stops.ChapelOnly();
            for (int run = 1; run <= 300; run++)
                foreach (int step in StopSteps(Route(2))) Assert.AreEqual(StopType.Chapel, Stops.TypeAt(Ops.SeedFor(7, 2), run, Route(2), step), "until a second type is built every stop is a Chapel");
            Stops.SetBuilt(StopType.Defector, true);
            var seen = new HashSet<StopType>();
            for (int run = 1; run <= 300; run++)
                foreach (int step in StopSteps(Route(2))) seen.Add(Stops.TypeAt(Ops.SeedFor(7, 2), run, Route(2), step).Value);
            Assert.IsFalse(seen.Contains(StopType.Bazaar), "the Bazaar is not built");
            Assert.IsTrue(seen.Contains(StopType.Chapel) && seen.Contains(StopType.Defector));
        }

        // GDD-D153 (5): two different types always include a repairer (the Chapel or the Night Bazaar)
        [Test] public void EveryTwoStopOp_HasAChapelOrABazaar()
        {
            BuildAllTypes();
            for (int op = 1; op <= Ops.Count; op++)
            {
                var steps = StopSteps(Route(op)); if (steps.Count != 2) continue;
                for (int run = 1; run <= 500; run++)
                {
                    bool repair = false;
                    foreach (int step in steps) { var t = Stops.TypeAt(Ops.SeedFor(31, op), run, Route(op), step).Value; repair |= t == StopType.Chapel || t == StopType.Bazaar; }
                    Assert.IsTrue(repair, $"op {op} run {run}");
                }
            }
            Assert.AreEqual(2, StopSteps(Route(2)).Count); Assert.AreEqual(1, StopSteps(Route(1)).Count, "GDD-D210: op 1 has one stop, the normal random draw");
            for (int op = 2; op <= Ops.Count; op++) Assert.AreEqual(2, Stops.CountOn(Route(op)), "every op past First Light has two stops today");
        }

        [Test] public void ANewRun_DrawsItsStopsAnew()
        {
            BuildAllTypes();
            var seen = new HashSet<StopType>();
            for (int run = 1; run <= 30; run++) seen.Add(Stops.TypeAt(Ops.SeedFor(4242, 2), run, Route(2), 1).Value);
            Assert.AreEqual(3, seen.Count, "runs of one op meet different types at the same stop");
        }

        // ---- the run count (GDD-D153 (3)): +1 on a fresh start, a Sweep and a restart; never on a death, a quit, a resume or a code load

        static Campaign Fresh() => new Campaign(CampaignSave.NewCampaign(7), P);
        static string Extract(Campaign c, float armourEnd = 60f)
        {
            var op = c.CurrentOp;
            return c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = armourEnd, Present = true, OpId = op.Id, OpStep = c.Progress.Step, Kind = op.Route[c.Progress.Step] });
        }

        [Test] public void ANewCampaign_HasRunCountZero() => Assert.AreEqual(0, Fresh().Progress.Run);

        [Test] public void StartOp_CountsARun()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(1, 5)); Assert.AreEqual(1, c.Progress.Run);
        }

        [Test] public void ASweep_CountsARun()
        {
            var c = Fresh(); Assert.IsNull(c.StartOp(1, 5)); Assert.IsNull(Extract(c)); Assert.IsNull(c.LeaveRestStop()); Assert.IsNull(Extract(c)); Assert.IsTrue(c.Progress.IsDone(1));   // GDD-D210: Liberation, ?, Uplink
            Assert.IsNull(c.StartOp(1)); Assert.IsTrue(c.Progress.Sweep); Assert.AreEqual(2, c.Progress.Run);
        }

        [Test] public void LeavingAndStartingAgain_CountsARun()
        {
            var c = Fresh(); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 5)); Assert.IsNull(Extract(c));
            Assert.IsNull(c.LeaveOp()); Assert.AreEqual(1, c.Progress.Run, "leaving is no run");
            Assert.IsNull(c.StartOp(2)); Assert.AreEqual(2, c.Progress.Run);
        }

        [Test] public void ARefusedStart_CountsNoRun()
        {
            var c = Fresh(); Assert.IsNotNull(c.StartOp(2)); Assert.AreEqual(0, c.Progress.Run, "locked");
            c.Progress.Take(1); c.Progress.Take(2); Assert.IsNotNull(c.StartOp(3)); Assert.AreEqual(0, c.Progress.Run, "its district is not built");
        }

        // GDD-D158 (4): a lost mission loses the op, and the restarted op is a new run whose stops draw anew
        [Test] public void ALostOp_IsANewRun()
        {
            BuildAllTypes();
            var c = Fresh(); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 5)); Assert.IsNull(Extract(c));
            int run = c.Progress.Run;
            Assert.IsNull(c.LeaveRestStop()); c.BeginRaid(); c.LoseOp();
            Assert.AreEqual(run + 1, c.Progress.Run); Assert.AreEqual(0, c.Progress.Step); Assert.AreEqual(0, c.Progress.StopDone);
        }

        [Test] public void ACrash_LosesTheOp_AsANewRun()   // GDD-D158 (4): a crash is a wipe
        {
            var c = Fresh(); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 5)); Assert.IsNull(Extract(c)); Assert.IsNull(c.LeaveRestStop());
            int run = c.Progress.Run; c.BeginRaid(5, 2, 2);
            Assert.IsTrue(c.ResolveInterrupted()); Assert.AreEqual(run + 1, c.Progress.Run); Assert.AreEqual(0, c.Progress.Step);
        }

        [Test] public void AQuitAndResume_NeverMovesTheRunCount_NorTheStopsType()
        {
            BuildAllTypes();
            var c = Fresh(); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 5)); Assert.IsNull(Extract(c));
            int run = c.Progress.Run; var type = c.CurrentStop;
            Assert.IsNull(c.QuitAtRestStop()); Assert.IsNull(c.StartOp(2), "resume");
            Assert.AreEqual(run, c.Progress.Run); Assert.AreEqual(1, c.Progress.Step); Assert.AreEqual(type, c.CurrentStop);
        }

        [Test] public void ACodeLoad_NeverMovesTheRunCount_NorTheStopsType()
        {
            BuildAllTypes();
            var c = Fresh(); c.Progress.Take(1); Assert.IsNull(c.StartOp(1, 5)); Assert.IsNull(c.LeaveOp()); Assert.IsNull(c.StartOp(2)); Assert.IsNull(Extract(c));
            Assert.AreEqual(2, c.Progress.Run); var type = c.CurrentStop;
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), P, out var s));
            var d = new Campaign(s, P);
            Assert.AreEqual(2, d.Progress.Run); Assert.AreEqual(type, d.CurrentStop);
            Assert.IsNull(d.StartOp(2), "resume"); Assert.AreEqual(2, d.Progress.Run);
        }

        [Test] public void TheCampaignsStop_IsStopsTypeAtOfItsOpSeedRunAndStep()
        {
            BuildAllTypes();
            var c = Fresh(); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 5)); Assert.IsNull(c.CurrentStop, "a mission step has no stop type");
            Assert.IsNull(Extract(c));
            var p = c.Progress;
            Assert.AreEqual(Stops.TypeAt(p.OpSeed, p.Run, Route(2), 1), c.CurrentStop);
        }

        [Test] public void InCoOp_EveryStopIsAChapel()
        {
            Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true);
            var c = Fresh(); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 5)); Assert.IsNull(Extract(c));
            Assert.AreEqual(StopType.Defector, c.CurrentStop, "solo reads the draw"); Assert.AreEqual(StopType.Chapel, c.CurrentStopFor(true));
        }
    }
}
