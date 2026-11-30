using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // Chapel vows (GDD-D144, TDD-D49; the Safehouse's before GDD-D153): the table, Apply, the offer, the save and the code. One rule per test.
    public class VowsTests
    {
        static readonly RulesProfile P = RulesProfile.Default;

        [SetUp] public void BuildEveryKind() { Ops.BuildEverything(); Stops.ChapelOnly(); }   // every stop is a Chapel
        [TearDown] public void ShipTheTable() { Ops.ResetBuilt(); Stops.ResetBuilt(); }

        // every public numeric field of the profile, by name, flattened (arrays element by element)
        static Dictionary<string, string> Numbers(RulesProfile r)
        {
            var d = new Dictionary<string, string>();
            foreach (var f in typeof(RulesProfile).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var v = f.GetValue(r);
                if (v is int[][] rows) { for (int i = 0; i < rows.Length; i++) for (int j = 0; j < rows[i].Length; j++) d[$"{f.Name}[{i}][{j}]"] = rows[i][j].ToString(); }
                else d[f.Name] = Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture);
            }
            return d;
        }
        static SortedSet<string> Changed(RulesProfile a, RulesProfile b)
        {
            var x = Numbers(a); var y = Numbers(b); var set = new SortedSet<string>();
            foreach (var k in x.Keys) if (x[k] != y[k]) set.Add(k);
            return set;
        }
        static SortedSet<string> Set(params string[] s) => new SortedSet<string>(s);

        [Test] public void TheTable_HasTenVowsWithIdsInOrder_AndTheMaskCoversThemAll()
        {
            Assert.AreEqual(10, Vows.All.Length);
            for (int i = 0; i < Vows.All.Length; i++) Assert.AreEqual(i, Vows.All[i].Id);
            Assert.AreEqual((1 << 10) - 1, Vows.AllMask);
        }

        [Test] public void MaskZero_ReturnsTheSameInstance() => Assert.AreSame(P, Vows.Apply(P, 0));

        [Test] public void Apply_NeverEditsItsInput()
        {
            var before = Numbers(P); Vows.Apply(P, Vows.AllMask);
            CollectionAssert.AreEqual(before, Numbers(P));
        }

        [Test] public void Gardener_ChangesOnlyThePodHeal() { var r = Vows.Apply(P, 1 << 0); Assert.AreEqual(Set("PodHeal"), Changed(P, r)); Assert.AreEqual(0.55f, r.PodHeal); }
        [Test] public void StillWater_ChangesOnlyHeatDrainAndLockout() { var r = Vows.Apply(P, 1 << 1); Assert.AreEqual(Set("HeatDrain", "HeatLockout"), Changed(P, r)); Assert.AreEqual(25f, r.HeatDrain); Assert.AreEqual(2.5f, r.HeatLockout); }
        [Test] public void Tithe_ChangesOnlyTheRepairRate() { var r = Vows.Apply(P, 1 << 2); Assert.AreEqual(Set("RepairPerScrap"), Changed(P, r)); Assert.AreEqual(2, r.RepairPerScrap); }
        [Test] public void Glass_ChangesOnlyArmourAndAtbFill() { var r = Vows.Apply(P, 1 << 3); Assert.AreEqual(Set("MechArmor", "AtbFill"), Changed(P, r)); Assert.AreEqual(75f, r.MechArmor, 1e-4f); Assert.AreEqual(4.5f, r.AtbFill); }
        [Test] public void Bell_ChangesOnlyTheRingWindows() { var r = Vows.Apply(P, 1 << 4); Assert.AreEqual(Set("RingPerfect", "RingGood"), Changed(P, r)); Assert.AreEqual(0.120f, r.RingPerfect); Assert.AreEqual(0.22f, r.RingGood); }
        [Test] public void Swarm_AddsTwoDronesToEveryWave_RaisesTheCap_AndPaysMoreForANormalKill()
        {
            var r = Vows.Apply(P, 1 << 5);
            var want = Set("DroneCap", "NormalKillScrap"); for (int i = 0; i < P.Waves.Length; i++) want.Add($"Waves[{i}][0]");
            Assert.AreEqual(want, Changed(P, r));
            for (int i = 0; i < P.Waves.Length; i++) Assert.AreEqual(P.Waves[i][0] + 2, r.Waves[i][0]);
            Assert.AreEqual(8, r.DroneCap); Assert.AreEqual(0.7f, r.NormalKillScrap);
        }
        [Test] public void Hunted_ChangesOnlyTheTrickles() { var r = Vows.Apply(P, 1 << 6); Assert.AreEqual(Set("ApproachCap", "TrickleCap", "TrickleScrap"), Changed(P, r)); Assert.AreEqual(4, r.ApproachCap); Assert.AreEqual(6, r.TrickleCap); Assert.AreEqual(1f, r.TrickleScrap); }
        [Test] public void Overdrive_ChangesOnlyTheOverclock() { var r = Vows.Apply(P, 1 << 7); Assert.AreEqual(Set("OverclockTime", "OverclockEndLockMul"), Changed(P, r)); Assert.AreEqual(22f, r.OverclockTime); Assert.AreEqual(2f, r.OverclockEndLockMul); }
        [Test] public void Iron_ChangesOnlyEnemyDamageGrowthAndThePerfectPay() { var r = Vows.Apply(P, 1 << 8); Assert.AreEqual(Set("LvDmg", "PerfectKillScrap"), Changed(P, r)); Assert.AreEqual(0.12f, r.LvDmg); Assert.AreEqual(2.6f, r.PerfectKillScrap); }
        [Test] public void QuickFeet_ChangesOnlyTheDashAndArmour() { var r = Vows.Apply(P, 1 << 9); Assert.AreEqual(Set("DashCooldown", "MechArmor"), Changed(P, r)); Assert.AreEqual(1.0f, r.DashCooldown); Assert.AreEqual(90f, r.MechArmor, 1e-4f); }

        [Test] public void GlassAndQuickFeet_StackTheirArmour_To0675() => Assert.AreEqual(67.5f, Vows.Apply(P, (1 << 3) | (1 << 9)).MechArmor, 1e-3f);

        [Test] public void AJunkBit_ChangesNothing() => Assert.AreSame(P, Vows.Apply(P, 1 << 20));

        [Test] public void TitheBanksOneHundred_NothingElseDoes()
        {
            Assert.AreEqual(100, Vows.BankNow(2));
            foreach (var v in Vows.All) if (v.Id != 2) Assert.AreEqual(0, Vows.BankNow(v.Id), v.Name);
        }

        // ---- the offer

        [Test] public void TheOffer_IsTheSameForTheSameSeedRunAndStep()
        {
            var a = Vows.Offer(1234, 1, 1, 0); var b = Vows.Offer(1234, 1, 1, 0);
            Assert.AreEqual(3, a.Length); for (int i = 0; i < 3; i++) Assert.AreSame(a[i], b[i]);
        }
        [Test] public void TheOffer_HoldsThreeDifferentVows()
        {
            for (int seed = 1; seed < 60; seed++)
            {
                var o = Vows.Offer(seed, 1, 3, 0); var ids = new HashSet<int>(); foreach (var v in o) ids.Add(v.Id);
                Assert.AreEqual(3, ids.Count, "seed " + seed);
            }
        }
        [Test] public void TheOffer_NeverIncludesAHeldVow()
        {
            int held = (1 << 0) | (1 << 3) | (1 << 9);
            for (int seed = 1; seed < 60; seed++) foreach (var v in Vows.Offer(seed, 1, 1, held)) Assert.IsFalse(Vows.Holds(held, v.Id), "seed " + seed);
        }
        [Test] public void TheOffer_ShrinksWhenFewerAreLeft()
        {
            int all = Vows.AllMask;
            Assert.AreEqual(2, Vows.Offer(5, 1, 1, all & ~((1 << 4) | (1 << 8))).Length);
            Assert.AreEqual(1, Vows.Offer(5, 1, 1, all & ~(1 << 6)).Length);
            Assert.AreEqual(0, Vows.Offer(5, 1, 1, all).Length);
        }
        [Test] public void TheOffer_DiffersAcrossStepsAndSeeds()
        {
            bool differs = false;
            for (int seed = 1; seed < 30 && !differs; seed++) differs = Vows.Offer(seed, 1, 1, 0)[0].Id != Vows.Offer(seed, 1, 3, 0)[0].Id;
            Assert.IsTrue(differs);
        }
        // GDD-D153 (6): a new run of the op draws its Chapel's vows again
        [Test] public void TheOffer_DiffersAcrossRuns()
        {
            bool differs = false;
            for (int seed = 1; seed < 30 && !differs; seed++) differs = Vows.Offer(seed, 1, 1, 0)[0].Id != Vows.Offer(seed, 2, 1, 0)[0].Id;
            Assert.IsTrue(differs);
        }

        // ---- the save and the code

        static Campaign Fresh() => new Campaign(CampaignSave.NewCampaign(7), P);
        static Campaign WithOp1Done() { var c = Fresh(); c.Progress.Take(1); return c; }
        static string Extract(Campaign c, int scrap = 0, float armourEnd = 100f)
        {
            var op = c.CurrentOp;
            return c.CompleteRaid(new RaidResult { Scrap = scrap, MaxArmor = 100f, ArmorEnd = armourEnd, Present = true, OpId = op.Id, OpStep = c.Progress.Step, Kind = op.Route[c.Progress.Step] });
        }
        // op 2 at its first Safehouse (route step 1)
        static Campaign AtSafehouse(float armourEnd = 60f)
        {
            var c = WithOp1Done(); Assert.IsNull(c.StartOp(2)); Assert.IsNull(Extract(c, 0, armourEnd));
            Assert.AreEqual(StepKind.Unknown, c.CurrentStep); Assert.AreEqual(StopType.Chapel, c.CurrentStop); return c;
        }

        [Test] public void ANewCampaign_HoldsNoVowsAndHasAnsweredNothing()
        {
            var s = CampaignSave.NewCampaign(7);
            Assert.AreEqual(0, s.Vows); Assert.AreEqual(0, s.OpState.StopDone); Assert.AreEqual(0, s.OpState.Run); Assert.IsNull(s.Validate(P));
        }
        [Test] public void TheSaveVersion_IsFourteen() => Assert.AreEqual(14, CampaignSave.CurrentVersion);   // 14: the Undercity's op is Liberation, ?, Uplink (GDD-D210); 13: the op Crackdown (GDD-D158); 12: the parts sold to Dao (GDD-D184)

        // review 2026-11-20 S1: a version 7 save (Chapels only, StallBought by slot) carries no stop choice into version 8
        [Test] public void AVersion7Save_MigratesWithNoStopChoiceOrStallBuy()
        {
            var s = CampaignSave.NewCampaign(7); s.Version = 7; s.OpState.StopDone = 0b10; s.OpState.StallBought = 0b101; s.OpState.Exposed = 0b11;
            s.Migrate();
            Assert.AreEqual(CampaignSave.CurrentVersion, s.Version); Assert.AreEqual(0, s.OpState.StopDone); Assert.AreEqual(0, s.OpState.StallBought);
            Assert.AreEqual(0, s.OpState.Exposed, "GDD-D158 (5): outside an op no Stolen plans are kept");
        }

        // GDD-D158 (5): a version 8 save outside an op drops its exposed types (they belong to an op now)
        [Test] public void AVersion8Save_OutsideAnOp_DropsExposed()
        {
            var s = CampaignSave.NewCampaign(7); s.Version = 8; s.OpState.Exposed = 0b10101;
            s.Migrate();
            Assert.AreEqual(CampaignSave.CurrentVersion, s.Version); Assert.AreEqual(0, s.OpState.Exposed); Assert.IsNull(s.Validate(P));
        }

        // GDD-D172: a version 9 save had six ops; ops 1 and 2 keep their districts, the rest are dropped and an op past 2 in progress is left
        [Test] public void AVersion9Save_KeepsOps1And2_AndDropsTheOldOps3To6()
        {
            var s = CampaignSave.NewCampaign(7); s.Version = 9;
            var p = s.OpState; p.Done = 0b1101; p.Unlocked = 0b111111; p.CrateOps = 0b1001; p.InOp = true; p.Op = 4; p.Step = 2; p.Run = 1;
            p.Paid = new byte[] { 1, 3, 7, 7, 7, 7 };
            s.Migrate();
            Assert.AreEqual(CampaignSave.CurrentVersion, s.Version);
            Assert.AreEqual(Ops.Bit(1), p.Done, "op 1 kept, the old ops 3 and 4 dropped"); Assert.AreEqual(Ops.Bit(1) | Ops.Bit(2), p.Unlocked);
            Assert.AreEqual(Ops.Bit(1), p.CrateOps); Assert.IsFalse(p.InOp, "the old op 4 is left");
            CollectionAssert.AreEqual(new byte[] { 1, 3, 0, 0 }, p.Paid);
            Assert.IsNull(s.Validate(P));
        }

        // GDD-D158: save version 13 holds the op and climb meters and the Stolen plans lore; a version 12 save starts them at 0 (no shim)
        [Test] public void AVersion12Save_StartsTheMetersAtZero_AndDropsStolenPlansOutsideAnOp()
        {
            var s = CampaignSave.NewCampaign(7); s.Version = 12; s.ClimbCrack = 999; s.OpState.Crack = 400; s.OpState.Exposed = 0b11; s.Records.PlansLore = 1;
            s.Migrate();
            Assert.AreEqual(CampaignSave.CurrentVersion, s.Version); Assert.AreEqual(0, s.ClimbCrack); Assert.AreEqual(0, s.OpState.Crack); Assert.AreEqual(0, s.OpState.Exposed); Assert.AreEqual(0, s.Records.PlansLore); Assert.IsNull(s.Validate(P));
        }

        [Test] public void AVersion4Save_MigratesWithNoVowsAndNoAnsweredStops()
        {
            var s = CampaignSave.NewCampaign(7); s.Version = 4; s.Vows = 0b1011; s.OpState.StopDone = 0b10;
            s.Migrate();
            Assert.AreEqual(CampaignSave.CurrentVersion, s.Version); Assert.AreEqual(0, s.Vows); Assert.AreEqual(0, s.OpState.StopDone); Assert.IsNull(s.Validate(P));
        }

        [Test] public void Validate_RefusesAVowPastTheTable()
        {
            var s = CampaignSave.NewCampaign(7); s.Vows = 1 << 10;
            StringAssert.Contains("vow", s.Validate(P));
        }
        [Test] public void Validate_RefusesAnAnsweredStopOutsideAnOp()
        {
            var s = CampaignSave.NewCampaign(7); s.OpState.StopDone = 1 << 1;
            StringAssert.Contains("stop choice", s.Validate(P));
        }

        [Test] public void TheCode_RoundTripsTheVowsAndTheAnsweredStops()
        {
            var c = AtSafehouse(); var offer = c.VowOffer(); Assert.IsNull(c.TakeVow(offer[1].Id));
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), P, out var back));
            Assert.AreEqual(c.Save.Vows, back.Vows); Assert.AreEqual(c.Save.OpState.StopDone, back.OpState.StopDone); Assert.AreEqual(1 << 1, back.OpState.StopDone);
        }
        [Test] public void TheCodeVersion_IsNineteen_AndAVersion10CodeIsRefusedAsOlder()
        {
            Assert.AreEqual(19, CampaignCode.Version);
            var code = CampaignCode.Encode(CampaignSave.NewCampaign(7));
            var body = new List<byte>(Convert.FromBase64String(Pad(code.Substring(4)))); body.RemoveRange(body.Count - 4, 4); body[0] = 10;
            uint h = 2166136261u; foreach (var x in body) { h ^= x; h *= 16777619u; }
            for (int i = 0; i < 4; i++) body.Add((byte)(h >> (8 * i)));
            var old = "HL1-" + Convert.ToBase64String(body.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            Assert.AreEqual(CampaignCode.OlderBuild, CampaignCode.Decode(old, P, out _));
        }
        static string Pad(string b) { b = b.Replace('-', '+').Replace('_', '/'); return b.PadRight((b.Length + 3) / 4 * 4, '='); }

        // ---- the campaign

        [Test] public void AtAnOps_FirstSafehouse_ThreeVowsAreOffered()
        {
            var c = AtSafehouse(); var o = c.VowOffer();
            Assert.AreEqual(3, o.Length);
        }
        [Test] public void NoOfferOutsideAChapel()
        {
            var c = WithOp1Done(); Assert.IsNull(c.VowOffer());
            Assert.IsNull(c.StartOp(2)); Assert.IsNull(c.VowOffer(), "at the Convoy");
        }
        [Test] public void TakeVow_OnlyTakesAnOfferedVow()
        {
            var c = AtSafehouse(); var o = c.VowOffer();
            int notOffered = -1; foreach (var v in Vows.All) { bool in3 = false; foreach (var x in o) in3 |= x.Id == v.Id; if (!in3) { notOffered = v.Id; break; } }
            Assert.IsNotNull(c.TakeVow(notOffered)); Assert.AreEqual(0, c.Save.Vows); Assert.IsNotNull(c.VowOffer(), "still open");
            Assert.IsNull(c.TakeVow(o[0].Id)); Assert.AreEqual(1 << o[0].Id, c.Save.Vows);
        }
        [Test] public void AnOffer_IsAnsweredOnceAVisit()
        {
            var c = AtSafehouse(); var o = c.VowOffer(); Assert.IsNull(c.TakeVow(o[0].Id));
            Assert.IsNull(c.VowOffer()); Assert.IsNotNull(c.TakeVow(o[1].Id)); Assert.AreEqual(1 << o[0].Id, c.Save.Vows);
        }
        [Test] public void SkipVow_AnswersTheOfferWithNoVow_AndItDoesNotComeBack()
        {
            var c = AtSafehouse(); Assert.IsNull(c.SkipVow());
            Assert.AreEqual(0, c.Save.Vows); Assert.IsNull(c.VowOffer()); Assert.IsNotNull(c.SkipVow());
        }
        [Test] public void LeavingAndComingBack_ShowsTheSameThree()
        {
            var c = AtSafehouse(); var a = c.VowOffer();
            Assert.IsNull(c.QuitAtRestStop()); Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), P, out var s));
            var d = new Campaign(s, P); Assert.IsNull(d.StartOp(2));
            var b = d.VowOffer(); Assert.AreEqual(a.Length, b.Length);
            for (int i = 0; i < a.Length; i++) Assert.AreEqual(a[i].Id, b[i].Id);
        }
        [Test] public void AnAnsweredOffer_StaysAnswered_AfterAResume()
        {
            var c = AtSafehouse(); Assert.IsNull(c.SkipVow());
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), P, out var s));
            var d = new Campaign(s, P); Assert.IsNull(d.StartOp(2)); Assert.IsNull(d.VowOffer());
        }
        // GDD-D153 (6): the vows are offered once a visit; the same Chapel in a later run of the op offers again, drawn for that run.
        [Test] public void TheSameChapelInANewRun_OffersAgain()
        {
            var c = AtSafehouse(); Assert.IsNull(c.SkipVow()); Assert.IsNull(c.VowOffer());
            int run = c.Progress.Run;
            Assert.IsNull(c.LeaveOp()); Assert.IsNull(c.StartOp(2)); Assert.AreEqual(run + 1, c.Progress.Run);
            Assert.IsNull(Extract(c, 0, 60f)); Assert.AreEqual(StopType.Chapel, c.CurrentStop);
            var o = c.VowOffer(); Assert.IsNotNull(o, "a new run, a new visit");
            var want = Vows.Offer(c.Progress.OpSeed, run + 1, 1, c.Save.Vows);
            for (int i = 0; i < want.Length; i++) Assert.AreEqual(want[i].Id, o[i].Id);
        }
        // Makes this Chapel offer vow id by moving the op seed (tests only: the saved seed no longer matches Validate afterwards).
        static void OfferWith(Campaign c, int id)
        {
            for (int k = 0; k < 500; k++)
            {
                foreach (var v in c.VowOffer()) if (v.Id == id) return;
                c.Progress.OpSeed++;
            }
            Assert.Fail("no seed offers vow " + id);
        }

        [Test] public void Tithe_BanksOneHundredOnce_AndDoublesTheStallsRepairPrice()
        {
            var c = AtSafehouse(); c.Save.Bank = 7; OfferWith(c, 2);
            Assert.AreEqual(10, c.StallRepairPrice(20), "1 scrap per 2 armour before"); Assert.AreEqual(0, c.SafehouseRepairPrice(20), "the Chapel is free");
            Assert.IsNull(c.TakeVow(2)); Assert.AreEqual(107, c.Save.Bank);
            Assert.IsNotNull(c.TakeVow(2)); Assert.AreEqual(107, c.Save.Bank, "not twice");
            Assert.AreEqual(2, c.VowedRules.RepairPerScrap); Assert.AreEqual(20, c.StallRepairPrice(20), "1 scrap per armour after"); Assert.AreEqual(0, c.SafehouseRepairPrice(20));
            Assert.AreEqual(4, c.Rules.RepairPerScrap, "the base rules are untouched");
        }
        [Test] public void Glass_LowersTheMaxArmour_AndClampsTheCarriedArmour()
        {
            var c = AtSafehouse(armourEnd: 100f); int before = c.MaxArmorNow();
            Assert.AreEqual(before, c.Progress.CarriedArmor);
            OfferWith(c, 3); Assert.IsNull(c.TakeVow(3));
            Assert.AreEqual((int)System.Math.Floor(P.MechArmor * 0.75f + 0.5f), c.MaxArmorNow()); Assert.Less(c.MaxArmorNow(), before);
            Assert.AreEqual(c.MaxArmorNow(), c.Progress.CarriedArmor); Assert.AreEqual(c.MaxArmorNow(), c.Progress.CheckpointArmor);
        }
        [Test] public void AVowIsKept_AcrossOpsALostRaidAndTheRestOfTheCampaign()
        {
            var c = AtSafehouse(); var o = c.VowOffer(); Assert.IsNull(c.TakeVow(o[0].Id)); int mask = c.Save.Vows;
            Assert.IsNull(c.LeaveRestStop()); c.LoseOp(); Assert.AreEqual(mask, c.Save.Vows, "a lost op keeps the vow");
            Assert.IsNull(c.LeaveOp()); Assert.AreEqual(mask, c.Save.Vows, "leaving the op keeps it");
        }
        [Test] public void ANewCampaign_ClearsTheVows()
        {
            var c = AtSafehouse(); c.TakeVow(c.VowOffer()[0].Id); Assert.AreNotEqual(0, c.Save.Vows);
            var fresh = CampaignSave.NewCampaign(9); Assert.AreEqual(0, fresh.Vows);
            Assert.AreEqual(0, fresh.OpState.StopDone); Assert.AreEqual(0, fresh.OpState.Run);
        }
        [Test] public void ANoVowCampaign_UsesTheBaseRulesItself() => Assert.AreSame(P, Fresh().VowedRules);
        // ---- GDD-D144 revised (kr0 2026-11-20): random offers that come back, fresh per campaign, held vows never carried over

        // op 2 started on this seed base, at its first Safehouse (step 1)
        static Campaign AtSafehouseOn(int seed)
        {
            var c = WithOp1Done(); Assert.IsNull(c.StartOp(2, seed)); Assert.IsNull(Extract(c, 0, 60f));
            Assert.AreEqual(StepKind.Unknown, c.CurrentStep); Assert.AreEqual(StopType.Chapel, c.CurrentStop); return c;
        }
        // from the first Safehouse on to the second (step 3), through the Strike
        static void OnToTheSecondSafehouse(Campaign c)
        {
            Assert.IsNull(c.LeaveRestStop()); Assert.IsNull(Extract(c, 0, 60f));
            Assert.AreEqual(StepKind.Unknown, c.CurrentStep); Assert.AreEqual(3, c.Progress.Step);
        }
        static HashSet<int> Ids(VowDef[] o) { var h = new HashSet<int>(); foreach (var v in o) h.Add(v.Id); return h; }

        [Test] public void APassedOverVow_StaysInThePool_AndCanBeOfferedAgainLaterInTheCampaign()
        {
            bool cameBack = false;
            for (int seed = 1; seed <= 40; seed++)
            {
                var c = AtSafehouseOn(seed); var first = Ids(c.VowOffer());
                Assert.IsNull(c.SkipVow());
                OnToTheSecondSafehouse(c);
                var second = c.VowOffer();
                var want = Vows.Offer(c.Progress.OpSeed, c.Progress.Run, 3, 0);   // drawn from every vow: nothing passed over was used up
                Assert.AreEqual(want.Length, second.Length);
                for (int i = 0; i < want.Length; i++) Assert.AreEqual(want[i].Id, second[i].Id, "seed " + seed);
                foreach (var v in second) cameBack |= first.Contains(v.Id);
            }
            Assert.IsTrue(cameBack, "some campaign is offered a vow it passed over");
        }

        [Test] public void AHeldVow_IsNeverOfferedAgain_LaterInTheCampaign()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var c = AtSafehouseOn(seed); int took = c.VowOffer()[0].Id;
                Assert.IsNull(c.TakeVow(took));
                OnToTheSecondSafehouse(c);
                Assert.IsFalse(Ids(c.VowOffer()).Contains(took), "seed " + seed);
            }
        }

        [Test] public void TwoNewCampaigns_OnDifferentSeeds_GetDifferentOffers()
        {
            var seen = new HashSet<string>();
            for (int seed = 1; seed <= 12; seed++)
            {
                var c = AtSafehouseOn(seed * 7919);
                Assert.AreEqual(seed * 7919, c.Progress.SeedBase, "the campaign's own seed base");
                var ids = new List<int>(Ids(c.VowOffer())); ids.Sort(); seen.Add(string.Join(",", ids));
            }
            Assert.Greater(seen.Count, 6, "offers vary with the campaign's seed");
        }

        [Test] public void ANewCampaign_HasNoSeedBaseYet_SoItsFirstOpDrawsAFreshOne()
        {
            var old = AtSafehouseOn(1234); Assert.AreEqual(1234, old.Progress.SeedBase);
            var fresh = new Campaign(CampaignSave.NewCampaign(9), P);
            Assert.AreEqual(0, fresh.Progress.SeedBase, "nothing carried from the last campaign");
            fresh.Progress.Take(1); Assert.IsNull(fresh.StartOp(2, 5678)); Assert.AreEqual(5678, fresh.Progress.SeedBase);
        }

        [Test] public void HeldVows_NeverSurviveANewCampaign()
        {
            var c = AtSafehouse(); Assert.IsNull(c.TakeVow(c.VowOffer()[0].Id)); Assert.AreNotEqual(0, c.Save.Vows);
            var next = new Campaign(CampaignSave.NewCampaign(c.Save.ClimbSeed), P);
            Assert.AreEqual(0, next.Save.Vows); Assert.AreSame(P, next.VowedRules, "the new campaign plays the base rules");
        }
    }
}
