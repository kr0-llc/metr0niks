using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D153 (8), Unknown stops slice 2: Meet the Defector. The deals (Campaign.TakeWipe, TakePlans, WalkOnFromDefector), their prices, the
    // Wipe's life (a death keeps it, an extract or leaving the op drops it), the Plans' draw and cap, the rules a solo raid plays under
    // (Campaign.StopRules), and the sim rules they switch on: RaidCrackdown's half-speed clock and its start points (the Plans' Heat), the weak-point marker (RaidCombat.rollExposed) and hitEnemy's x1.5 on a marked mob after Trace.
    // EditMode, no scene, one rule per test.
    public sealed class HardlightDefectorTests
    {
        const int Hz = FixedClock.Hz;
        static readonly RulesProfile P = RulesProfile.Default;
        GameObject root;

        [SetUp] public void EveryStopADefector() { Ops.ResetBuilt(); Stops.SetBuilt(StopType.Chapel, false); Stops.SetBuilt(StopType.Bazaar, false); Stops.SetBuilt(StopType.Defector, true); }
        [TearDown] public void Ship() { Ops.ResetBuilt(); Stops.ResetBuilt(); OpFlow.ResetViewsBuilt(); if (root != null) Object.DestroyImmediate(root); root = null; }

        static string Extract(Campaign c, float armourEnd = 60f)
        {
            var op = c.CurrentOp;
            return c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = armourEnd, Present = true, OpId = op.Id, OpStep = c.Progress.Step, Kind = op.Route[c.Progress.Step] });
        }

        // op 2 (alert 2) at its first stop, a Defector, with a bank
        static Campaign AtDefector(int bank = 500)
        {
            var c = new Campaign(CampaignSave.NewCampaign(11), P); c.Progress.Take(1);
            Assert.IsNull(c.StartOp(2, 77)); Assert.IsNull(Extract(c));
            Assert.AreEqual(StopType.Defector, c.CurrentStop); c.Save.Bank = bank; return c;
        }

        // ---- the prices (40 and 60 x the alert's scrap scale)

        [Test] public void WipeTheFile_Costs40xTheScrapScale_48To72()
        {
            Assert.AreEqual(new[] { 40, 48, 56, 64, 72 }, new[] { Stops.WipePrice(P, 1), Stops.WipePrice(P, 2), Stops.WipePrice(P, 3), Stops.WipePrice(P, 4), Stops.WipePrice(P, 5) });
            Assert.AreEqual(48, AtDefector().WipePrice(), "op 2 runs at alert 2");
        }

        [Test] public void StolenOemPlans_Cost60xTheScrapScale_72To108()
        {
            Assert.AreEqual(new[] { 60, 72, 84, 96, 108 }, new[] { Stops.PlansPrice(P, 1), Stops.PlansPrice(P, 2), Stops.PlansPrice(P, 3), Stops.PlansPrice(P, 4), Stops.PlansPrice(P, 5) });
            Assert.AreEqual(72, AtDefector().PlansPrice(), "flat: the same for every type");
        }

        // ---- the deals

        [Test] public void TakeWipe_PaysAndHoldsTheWipe_AndAnswersTheStop()
        {
            var c = AtDefector();
            Assert.IsNull(c.TakeWipe());
            Assert.AreEqual(500 - 48, c.Save.Bank); Assert.IsTrue(c.Progress.Wipe); Assert.IsTrue(c.Progress.StopAnswered(1));
        }

        [Test] public void TakePlans_PaysAndExposesThePickedType_ForGood_AndHoldsTheHeat()
        {
            var c = AtDefector(); var offer = c.PlansOffer(); int unit = offer[1];
            Assert.AreEqual(2, offer.Length); Assert.AreNotEqual(offer[0], offer[1]);
            Assert.IsNull(c.TakePlans(unit));
            Assert.AreEqual(500 - 72, c.Save.Bank); Assert.AreEqual(1 << unit, c.Progress.Exposed); Assert.IsTrue(c.Progress.StopAnswered(1)); Assert.IsTrue(c.Progress.Heat);
            Assert.IsNull(c.LeaveOp()); Assert.AreEqual(1 << unit, c.Progress.Exposed, "the exposed types outlive the op");
        }

        [Test] public void APlansCardThatIsNotOnOffer_IsRefused_AndChangesNothing()
        {
            var c = AtDefector(); var offer = c.PlansOffer(); int other = -1;
            for (int u = 0; u < Stops.ExposedTypes - 1; u++) if (System.Array.IndexOf(offer, u) < 0) { other = u; break; }
            Assert.GreaterOrEqual(other, 0);
            Assert.IsNotNull(c.TakePlans(other)); Assert.IsNotNull(c.TakePlans(-1)); Assert.IsNotNull(c.TakePlans((int)Stops.Unit.Warden));
            Assert.AreEqual(500, c.Save.Bank); Assert.AreEqual(0, c.Progress.Exposed); Assert.IsFalse(c.Progress.Heat); Assert.IsTrue(c.DefectorOpen);
        }

        [Test] public void OneDealAVisit_TheOtherIsRefusedAfter()
        {
            var c = AtDefector();
            Assert.IsNull(c.TakeWipe()); int bank = c.Save.Bank;
            Assert.IsNotNull(c.TakePlans(c.PlansOffer()[0])); Assert.AreEqual(0, c.Progress.Exposed); Assert.IsFalse(c.Progress.Heat); Assert.AreEqual(bank, c.Save.Bank);
        }

        [Test] public void ADealTheBankCannotPay_IsRefused_AndChangesNothing()
        {
            var c = AtDefector(47);
            Assert.AreEqual("not enough scrap", c.TakeWipe()); Assert.AreEqual("not enough scrap", c.TakePlans(c.PlansOffer()[0]));
            Assert.AreEqual(47, c.Save.Bank); Assert.IsFalse(c.Progress.Wipe); Assert.IsFalse(c.Progress.Heat); Assert.IsTrue(c.DefectorOpen, "still open: walk on or come back richer");
        }

        [Test] public void WalkingOn_AnswersTheStop_WithNoDeal()
        {
            var c = AtDefector();
            Assert.IsNull(c.WalkOnFromDefector());
            Assert.IsFalse(c.DefectorOpen); Assert.IsNotNull(c.TakeWipe()); Assert.AreEqual(500, c.Save.Bank);
        }

        [Test] public void NoDealIsOffered_AtAChapelOrAMission()
        {
            Stops.ChapelOnly();
            var c = new Campaign(CampaignSave.NewCampaign(11), P); c.Progress.Take(1); c.Save.Bank = 500;
            Assert.IsNull(c.StartOp(2, 77)); Assert.IsNotNull(c.TakeWipe(), "a mission step");
            Assert.IsNull(Extract(c)); Assert.AreEqual(StopType.Chapel, c.CurrentStop);
            Assert.IsNotNull(c.TakeWipe()); Assert.IsNotNull(c.TakePlans(0)); Assert.AreEqual(0, c.PlansOffer().Length); Assert.AreEqual(500, c.Save.Bank);
        }

        [Test] public void ADeathBackToTheDefector_ShowsTheSamePlans_AndRepeatsNoChoice()
        {
            var c = AtDefector(); var offer = c.PlansOffer();
            Assert.IsNull(c.QuitAtRestStop()); Assert.IsNull(c.StartOp(2), "resume");
            CollectionAssert.AreEqual(offer, c.PlansOffer(), "a quit never rerolls the Plans");
            Assert.IsNull(c.TakePlans(offer[0])); Assert.IsNull(c.LeaveRestStop()); c.BeginRaid(); c.LoseRaid();
            Assert.AreEqual(1, c.Progress.Step); Assert.IsFalse(c.DefectorOpen); Assert.IsNotNull(c.TakeWipe());
        }

        // ---- the Wipe's life (GDD-D153 (8)): until the next mission is extracted; a death keeps it, leaving the op drops it

        [Test] public void TheWipe_SurvivesADeathInTheNextMission()
        {
            var c = AtDefector(); Assert.IsNull(c.TakeWipe()); Assert.IsNull(c.LeaveRestStop());
            c.BeginRaid(); c.LoseRaid();
            Assert.IsTrue(c.Progress.Wipe); Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void TheWipe_DropsWhenTheNextMissionIsExtracted()
        {
            var c = AtDefector(); Assert.IsNull(c.TakeWipe()); Assert.IsNull(c.LeaveRestStop());
            Assert.IsNull(Extract(c)); Assert.IsFalse(c.Progress.Wipe);
        }

        [Test] public void TheWipe_DropsWhenTheOpIsLeft()
        {
            var c = AtDefector(); Assert.IsNull(c.TakeWipe());
            Assert.IsNull(c.LeaveOp()); Assert.IsFalse(c.Progress.Wipe);
        }

        [Test] public void AWipeWithNoStopReached_IsRefusedByValidate()
        {
            var c = new Campaign(CampaignSave.NewCampaign(11), P); c.Progress.Take(1); Assert.IsNull(c.StartOp(2, 77));
            c.Progress.Wipe = true; Assert.IsNotNull(c.Save.Validate(P));
        }

        // ---- the Plans' offer and cap (at most 8 a campaign, 7 while the rules field no Warden)

        [Test] public void ThePlansOffer_TwoDistinctUnexposedTypes_FixedByTheDraw()
        {
            var c = AtDefector();
            for (int run = 1; run <= 100; run++)
                for (int exposed = 0; exposed < 0b01111111; exposed += 5)
                {
                    var o = Stops.PlansOffer(4242, run, 1, exposed, false);
                    Assert.LessOrEqual(o.Length, Stops.PlansCards);
                    foreach (int u in o) Assert.AreEqual(0, exposed >> u & 1, $"run {run} exposed {exposed}: {u} is exposed already");
                    CollectionAssert.AreEqual(o, Stops.PlansOffer(4242, run, 1, exposed, false));
                }
            Assert.AreEqual(2, c.PlansOffer().Length);
        }

        [Test] public void OnceEverySevenAreExposed_ThePlansAreNotOffered_NoWardenInTheRules()
        {
            var c = AtDefector(); c.Progress.Exposed = 0b01111111;
            Assert.AreEqual(0, c.PlansOffer().Length); Assert.AreEqual(0, Stops.PlansOffer(1, 1, 1, 0b01111111, false).Length);
            Assert.IsNotNull(c.TakePlans(0)); Assert.AreEqual(500, c.Save.Bank);
            Assert.IsNull(c.TakeWipe(), "the Wipe is still on offer");
        }

        [Test] public void WithAWardenInTheRules_TheEighthTypeIsOffered()
        {
            var c = AtDefector(); c.Progress.Exposed = 0b01111111;
            var rules = P.With(p => p.Bosses = new[] { new[] { 3, 1, (int)BossKind.Juggernaut }, new[] { 5, 1, (int)BossKind.Warden } });
            var w = new Campaign(c.Save, rules);
            CollectionAssert.AreEqual(new[] { (int)Stops.Unit.Warden }, w.PlansOffer());
            Assert.IsNull(w.TakePlans((int)Stops.Unit.Warden)); Assert.AreEqual(255, w.Progress.Exposed);
        }

        [Test] public void TheUnitNames_AreTheEightStateTypes_InSaveOrder()
        {
            Assert.AreEqual(new[] { "Police walker", "Bulwark", "Rooftop sniper", "Riot Captain", "Juggernaut", "Riot drone", "Tick drone", "Warden" },
                new[] { Stops.UnitName(0), Stops.UnitName(1), Stops.UnitName(2), Stops.UnitName(3), Stops.UnitName(4), Stops.UnitName(5), Stops.UnitName(6), Stops.UnitName(7) });
        }

        // ---- the Plans' Heat (the cost): the next solo raid starts at Crackdown tier 2, until a solo extract

        [Test] public void TheHeat_IsTier2OfTheCrackdown()
        {
            Assert.AreEqual(HlTune.CrackTiers[1], Stops.PlansHeat);
        }

        [Test] public void TheHeat_SurvivesADeath_AndLeavingTheOp()
        {
            var c = AtDefector(); Assert.IsNull(c.TakePlans(c.PlansOffer()[0])); Assert.IsNull(c.LeaveRestStop());
            c.BeginRaid(); c.LoseRaid();
            Assert.IsTrue(c.Progress.Heat, "a death keeps it"); Assert.IsNull(c.Save.Validate(P));
            Assert.IsNull(c.LeaveOp()); Assert.IsTrue(c.Progress.Heat, "leaving the op is no exit"); Assert.IsNull(c.Save.Validate(P));
            Assert.AreEqual(Stops.PlansHeat, c.StopRules(P).CrackStart, "outside an op too: any solo raid");
        }

        [Test] public void TheHeat_ClearsOnASoloExtract_ButNotACoOpOne()
        {
            var c = AtDefector(); Assert.IsNull(c.TakePlans(c.PlansOffer()[0])); Assert.IsNull(c.LeaveRestStop());
            var op = c.CurrentOp;
            Assert.IsNull(c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = 60f, Present = true, OpId = op.Id, OpStep = c.Progress.Step, Kind = op.Route[c.Progress.Step], Coop = true }));
            Assert.IsTrue(c.Progress.Heat, "a co-op raid never played under it");
            Assert.IsNull(c.LeaveRestStop());
            Assert.IsNull(Extract(c)); Assert.IsFalse(c.Progress.Heat, "the next solo extract spends it");
        }

        [Test] public void TheHeat_ClearsOnASoloExtractThatIsNotTheOpsOwnStep()
        {
            var c = AtDefector(); Assert.IsNull(c.TakePlans(c.PlansOffer()[0]));
            StringAssert.Contains("Sweep pay", c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = 60f, Present = true, OpId = 3, OpStep = 0, Kind = StepKind.Convoy }));
            Assert.IsFalse(c.Progress.Heat);
        }

        [Test] public void TheHeat_DoesNotStack_AndRidesWithAWipe()
        {
            var c = AtDefector(); c.Progress.Heat = true;
            Assert.IsNull(c.TakePlans(c.PlansOffer()[0])); Assert.IsTrue(c.Progress.Heat);
            var r = c.StopRules(P); Assert.AreEqual(Stops.PlansHeat, r.CrackStart, "one 300, never 600");
            c.Progress.Wipe = true; r = c.StopRules(P);
            Assert.AreEqual(2, r.CrackTimeEvery); Assert.AreEqual(Stops.PlansHeat, r.CrackStart); Assert.AreEqual(0, P.CrackStart, "Default is never edited");
        }

        // ---- the solo raid's rules (Campaign.StopRules)

        [Test] public void NoDeal_LeavesTheRulesAsTheyWere()
        {
            var c = AtDefector();
            Assert.AreSame(P, c.StopRules(P)); Assert.AreSame(c.Rules, c.StopRules(null));
        }

        [Test] public void AWipe_SlowsTheCrackdownClock_AndThePlans_SetTheWeakPoints()
        {
            var c = AtDefector(); Assert.IsNull(c.TakeWipe()); c.Progress.Exposed = 0b00101; c.Progress.Heat = true;
            var r = c.StopRules(P);
            Assert.AreEqual(2, r.CrackTimeEvery); Assert.AreEqual(0b00101, r.WeakPoints); Assert.AreEqual(Stops.PlansHeat, r.CrackStart);
            Assert.AreEqual(1, P.CrackTimeEvery, "Default is never edited"); Assert.AreEqual(0, P.WeakPoints); Assert.AreEqual(0, P.CrackStart);
        }

        [Test] public void OutsideAnOp_OnlyTheExposedTypesApply()
        {
            var c = AtDefector(); c.Progress.Exposed = 1; Assert.IsNull(c.LeaveOp());
            var r = c.StopRules(P); Assert.AreEqual(1, r.CrackTimeEvery); Assert.AreEqual(1, r.WeakPoints); Assert.AreEqual(0, r.CrackStart, "no Plans taken: no Heat");
        }

        // ---- the sim: Wipe the file (RaidCrackdown)

        static Raid Quiet(RulesProfile rules)
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, rules);
            r.Dev.God = true; r.Dev.Freeze = true;
            r.Queue.Clear(); r.ClearEnemies(); r.Events.Clear();
            return r;
        }
        static void Run(Raid r, int ticks) { var inp = new PilotInput[r.Mechs.Count]; for (int t = 0; t < ticks && r.State == RaidState.Playing; t++) { r.Step(inp); r.Events.Clear(); } }
        static RulesProfile Wiped => P.With(p => p.CrackTimeEvery = 2);

        [Test] public void UnderAWipe_TimeAloneReachesTier1At10Minutes_Not5()
        {
            // GDD-D171 (D158 (2)): tier 1 at 300 points, so the plain clock reaches it at 5:00 and the Wipe at 10:00
            var plain = Quiet(P); var wiped = Quiet(Wiped);
            Run(plain, 300 * Hz); Run(wiped, 300 * Hz);
            Assert.AreEqual(1, plain.CrackdownTier, "5:00 reaches tier 1 on the plain clock");
            Assert.AreEqual(0, wiped.CrackdownTier); Assert.AreEqual(plain.CrackdownPts - 150, wiped.CrackdownPts, "150 time points, not 300 (any noise is the same in both)");
            Assert.AreEqual(HlTune.CrackTiers[0], 600 / Wiped.CrackTimeEvery * HlTune.CrackPerSecond, "so tier 1 waits for 10:00 (600 s at a point every 2 s)");
        }

        [Test] public void UnderAWipe_OnceWave4IsClear_ThePointComesEverySecond()
        {
            var r = Quiet(Wiped);
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies(); r.Events.Clear();
            Run(r, 2); Assert.IsTrue(r.CrackdownLate);
            int before = r.CrackdownPts;
            Run(r, 10 * Hz);
            Assert.AreEqual(before + 10 * HlTune.CrackPerSecond, r.CrackdownPts, "half the plain late rate (2 a second)");
        }

        [Test] public void AWipe_LeavesNoiseUnchanged()
        {
            var r = Quiet(Wiped); int before = r.CrackdownPts;
            r.CrackdownNoise(HlTune.CrackSpan); Assert.AreEqual(before + HlTune.CrackSpan, r.CrackdownPts);
        }

        // ---- the sim: the weak-point marker and St0len OEM Plans (RaidCombat)

        static Enemy Walker(Raid r) { var m = r.Mechs[0]; var e = r.SpawnAt(EnemyKind.Walker, false, m.X + 12f, m.Z); e.Hp = e.MaxHp = 100000f; return e; }
        static RulesProfile Walkers => P.With(p => p.WeakPoints = 1 << (int)Stops.Unit.Walker);
        static int Marked(Raid r) { int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Exposed && e.Kind != EnemyKind.Boss) n++; return n; }
        static int Smalls(Raid r) { int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Exposed && (e.Kind == EnemyKind.Drone || e.Kind == EnemyKind.Tick)) n++; return n; }

        [Test] public void AMarkedMob_TakesX15FromEveryHit_AnUnmarkedOneOfTheSameTypeTakesNone()
        {
            var r = Quiet(Walkers);
            var marked = Walker(r); marked.Exposed = true; var plain = Walker(r); plain.Exposed = false;
            Assert.AreEqual(100f, r.hitEnemy(plain, 100f, -1, HitKind.Impact, Grade.None), "same type, no marker");
            Assert.AreEqual(150f, r.hitEnemy(marked, 100f, -1, HitKind.Impact, Grade.None), "x1.5");
        }

        [Test] public void TheMarker_AloneDoesTheDamage_NotTheRulesBit()
        {
            var r = Quiet(P); var e = Walker(r); Assert.IsFalse(e.Exposed, "no Plans, no marker");
            e.Exposed = true; Assert.AreEqual(150f, r.hitEnemy(e, 100f, -1, HitKind.Impact, Grade.None));
        }

        [Test] public void AMarkedMob_AfterTrace_TakesX19()
        {
            var r = Quiet(Walkers); var e = Walker(r); e.Exposed = true; e.Ping = 5f;
            Assert.AreEqual((float)System.Math.Round(100f * HlTune.PingDmg * Stops.PlansDamage), r.hitEnemy(e, 100f, -1, HitKind.Impact, Grade.None));
            Assert.AreEqual(1.5f, Stops.PlansDamage);
        }

        [Test] public void AMarkedBoss_TakesX15_OnlyWhileItsWeakPointIsOpen()
        {
            var rules = P.With(p => p.WeakPoints = 1 << (int)Stops.Unit.Juggernaut);
            var on = Quiet(rules); var off = Quiet(P);
            var m = on.Mechs[0]; var b = on.SpawnAt(EnemyKind.Boss, false, m.X + 12f, m.Z); b.Hp = b.MaxHp = 1e6f;
            var m2 = off.Mechs[0]; var u = off.SpawnAt(EnemyKind.Boss, false, m2.X + 12f, m2.Z); u.Hp = u.MaxHp = 1e6f;
            Assert.IsTrue(b.Exposed, "a boss of an exposed type is always marked"); Assert.IsFalse(u.Exposed);
            Assert.AreEqual(off.hitEnemy(u, 100f, -1, HitKind.Impact, Grade.None), on.hitEnemy(b, 100f, -1, HitKind.Impact, Grade.None), "armoured outside: untouched");
            b.Weak = u.Weak = 2f;
            float plain = off.hitEnemy(u, 100f, -1, HitKind.Impact, Grade.None), hit = on.hitEnemy(b, 100f, -1, HitKind.Impact, Grade.None);
            Assert.AreEqual(plain * 1.5f, hit, 1f, "the core x2 becomes x3 (rounded once)"); Assert.Greater(hit, plain);
        }

        [Test] public void ABossMarker_UsesNoCap_AndTheWardenHasItsOwnBit()
        {
            var jug = Quiet(P.With(p => p.WeakPoints = 1 << (int)Stops.Unit.Juggernaut));
            var wd = jug.SpawnWardenAt(jug.Mechs[0].X + 12f, jug.Mechs[0].Z);
            Assert.IsFalse(wd.Exposed, "a Juggernaut-only plan does not mark the Warden");
            var both = Quiet(P.With(p => p.WeakPoints = 1 << (int)Stops.Unit.Warden));
            var w2 = both.SpawnWardenAt(both.Mechs[0].X + 12f, both.Mechs[0].Z);
            Assert.IsTrue(w2.Exposed, "the Warden bit marks the Warden"); Assert.AreEqual(1 << (int)Stops.Unit.Warden, Raid.ExposedBit(w2));
            var big = Quiet(P.With(p => p.WeakPoints = Stops.ExposedMaskAll));
            for (int i = 0; i < 400 && Marked(big) < Stops.PlansCap; i++) big.SpawnAt(EnemyKind.Walker, false, big.Mechs[0].X + 12f, big.Mechs[0].Z);
            Assert.AreEqual(Stops.PlansCap, Marked(big)); var boss = big.SpawnAt(EnemyKind.Boss, false, big.Mechs[0].X + 12f, big.Mechs[0].Z);
            Assert.IsTrue(boss.Exposed, "the cap is full and the boss is marked anyway"); Assert.AreEqual(Stops.PlansCap, Marked(big));
        }

        [Test] public void TheRoll_FollowsTheHashOfTheRaidSeedAndTheMobId()
        {
            var r = Quiet(Walkers); int marked = 0, rolled = 0;
            for (int i = 0; i < 24; i++)
            {
                var e = r.SpawnAt(EnemyKind.Walker, false, r.Mechs[0].X + 12f, r.Mechs[0].Z);
                bool want = Stops.PlansRoll(r.Seed, e.Id) && marked < Stops.PlansCap;
                Assert.AreEqual(want, e.Exposed, $"mob {e.Id}");
                if (e.Exposed) marked++; if (Stops.PlansRoll(r.Seed, e.Id)) rolled++;
            }
            Assert.Greater(rolled, 0); Assert.Greater(marked, 0, "some of 24 carry it");
        }

        [Test] public void OnlyAnExposedTypeRolls()
        {
            var r = Quiet(Walkers);
            for (int i = 0; i < 30; i++) { Assert.IsFalse(r.SpawnAt(EnemyKind.Bulwark, false, r.Mechs[0].X + 12f, r.Mechs[0].Z).Exposed); Assert.IsFalse(r.SpawnAt(EnemyKind.Walker, true, r.Mechs[0].X + 12f, r.Mechs[0].Z).Exposed, "the Riot Captain is its own type"); }
            Assert.AreEqual(0, Marked(r));
        }

        [Test] public void NoPlans_NoMobIsEverMarked()
        {
            var r = Quiet(P);
            for (int i = 0; i < 30; i++) Assert.IsFalse(r.SpawnAt(EnemyKind.Walker, false, r.Mechs[0].X + 12f, r.Mechs[0].Z).Exposed);
        }

        [Test] public void AtMostSixAreMarkedAlive_ASeventhMarksNothing_AndADeathFreesASlot()
        {
            var r = Quiet(P.With(p => p.WeakPoints = Stops.ExposedMaskAll));
            for (int i = 0; i < 400; i++) r.SpawnAt(EnemyKind.Walker, false, r.Mechs[0].X + 12f, r.Mechs[0].Z);
            Assert.AreEqual(6, Marked(r), "the cap, reached by 400 walkers at 1 in 10");
            foreach (var e in r.Enemies) if (e.Exposed) { e.Alive = false; break; }
            Assert.AreEqual(5, Marked(r));
            for (int i = 0; i < 400; i++) r.SpawnAt(EnemyKind.Walker, false, r.Mechs[0].X + 12f, r.Mechs[0].Z);
            Assert.AreEqual(6, Marked(r), "the freed slot filled, never a seventh");
        }

        [Test] public void AtMostTwoDronesAndTicksTogetherAreMarked_WalkersStillRoll()
        {
            var r = Quiet(P.With(p => p.WeakPoints = Stops.ExposedMaskAll));
            for (int i = 0; i < 400; i++) r.SpawnAt(i % 2 == 0 ? EnemyKind.Drone : EnemyKind.Tick, false, r.Mechs[0].X + 12f, r.Mechs[0].Z);
            Assert.AreEqual(Stops.PlansSmallCap, Smalls(r), "two small marks, drones and ticks sharing them");
            for (int i = 0; i < 400; i++) r.SpawnAt(EnemyKind.Walker, false, r.Mechs[0].X + 12f, r.Mechs[0].Z);
            Assert.AreEqual(Stops.PlansCap, Marked(r), "the walkers fill the rest"); Assert.AreEqual(2, Smalls(r));
        }

        [Test] public void TheRoll_NeverTouchesTheRaidRng()
        {
            var plain = Quiet(P); var plans = Quiet(P.With(p => p.WeakPoints = Stops.ExposedMaskAll));
            for (int i = 0; i < 20; i++) { plain.SpawnAt(EnemyKind.Walker, false, plain.Mechs[0].X + 12f, plain.Mechs[0].Z); plans.SpawnAt(EnemyKind.Walker, false, plans.Mechs[0].X + 12f, plans.Mechs[0].Z); }
            Assert.Greater(Marked(plans), 0);
            Assert.AreEqual(plain.Rng.S, plans.Rng.S, "no other draw moved");
            for (int i = 0; i < plain.Enemies.Count; i++) Assert.AreEqual(plain.Enemies[i].Cd, plans.Enemies[i].Cd, "the mobs themselves drew the same");
        }

        [Test] public void TheExposedBits_AreTheEightTypes_AndNothingElse()
        {
            Assert.AreEqual(1, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Walker }));
            Assert.AreEqual(2, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Bulwark }));
            Assert.AreEqual(4, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Sniper }));
            Assert.AreEqual(8, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Walker, Elite = true }), "the Riot Captain is the Elite walker");
            Assert.AreEqual(16, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Boss }), "the Juggernaut");
            Assert.AreEqual(32, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Drone })); Assert.AreEqual(64, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Tick }));
            Assert.AreEqual(128, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Boss, W = new WardenState() }), "the Warden");
            Assert.AreEqual(0, Raid.ExposedBit(new Enemy { Kind = EnemyKind.Part }));
        }

        // ---- the sim: the Plans' Heat (RaidCrackdown, RulesProfile.CrackStart)

        [Test] public void CrackStart300_StartsTier2_WithOneTierEvent_AndClimbsOn()
        {
            var r = Quiet(P.With(p => p.CrackStart = Stops.PlansHeat));
            Assert.AreEqual(Stops.PlansHeat, r.CrackdownPts, "the meter starts at 300"); Assert.AreEqual(0, r.CrackdownTier, "the first tick raises the tier");
            r.Step(new PilotInput[1]);
            int tiers = 0, at = 0; foreach (var ev in r.Events) if (ev.Type == HlEv.CrackdownTier) { tiers++; at = ev.A; }
            Assert.AreEqual(1, tiers, "one CrackdownTier event, as a climb emits it"); Assert.AreEqual(2, at); Assert.AreEqual(2, r.CrackdownTier);
            r.Events.Clear(); Run(r, 30 * Hz);
            Assert.AreEqual(Stops.PlansHeat + 30 * HlTune.CrackPerSecond, r.CrackdownPts, "it climbs on from 300");
        }

        [Test] public void CrackStart_UnderAWipe_ClimbsAtHalfSpeedFrom300()
        {
            var r = Quiet(P.With(p => { p.CrackStart = Stops.PlansHeat; p.CrackTimeEvery = 2; }));
            Run(r, 10 * Hz);
            Assert.AreEqual(Stops.PlansHeat + 5 * HlTune.CrackPerSecond, r.CrackdownPts);
        }

        [Test] public void CrackStart_NeverPassesTheMeterCap_AndANormalRaidStartsAtZero()
        {
            Assert.AreEqual(HlTune.CrackMax, Quiet(P.With(p => p.CrackStart = 99999)).CrackdownPts);
            Assert.AreEqual(0, Quiet(P).CrackdownPts);
        }

        // ---- the hash: the defaults hash nothing (every golden stays); a deal hashes its field

        [Test] public void TheDefaults_HashAsBefore_AndADealHashesItsField()
        {
            ulong plain = new Raid(HlTune.Seed, 1, true, HlTune.Seed).StateHash();
            Assert.AreEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, P.With(p => { p.CrackTimeEvery = 1; p.WeakPoints = 0; p.CrackStart = 0; })).StateHash());
            Assert.AreNotEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, Wiped).StateHash());
            Assert.AreNotEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, P.With(p => p.WeakPoints = 1)).StateHash());
            Assert.AreNotEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, P.With(p => p.CrackStart = Stops.PlansHeat)).StateHash());
        }

        [Test] public void AMarkedMob_HashesItsMarker_AnUnmarkedOneHashesAsBefore()
        {
            var r = Quiet(P); var e = Walker(r); ulong before = r.StateHash();
            e.Exposed = true; Assert.AreNotEqual(before, r.StateHash()); e.Exposed = false; Assert.AreEqual(before, r.StateHash());
        }

        // ---- co-op (GDD-D153 (10)): solo raids only

        [Test] public void ACoOpVisit_OffersNoDeal()
        {
            var c = AtDefector(); root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = c;
            g.ArriveAtStop(true);
            Assert.AreEqual(StopType.Chapel, g.CurrentStop);
            Assert.IsNotNull(g.TakeWipe()); Assert.IsNotNull(g.TakePlans(0)); Assert.IsNotNull(g.WalkOnFromDefector());
            Assert.AreEqual(500, c.Save.Bank); Assert.IsFalse(c.Progress.Wipe); Assert.IsFalse(c.Progress.Heat);
        }

        // exploit-hunter 2026-11-20 EX-1: a co-op visit closes the stop's solo choice, so a later solo return never reopens the deals
        [Test] public void ACoOpLeave_ClosesTheStopsSoloChoice()
        {
            var c = AtDefector();
            Assert.IsNull(c.LeaveRestStop(true)); c.BeginRaid(); c.LoseRaid();
            Assert.AreEqual(1, c.Progress.Step, "back at the stop");
            Assert.IsFalse(c.DefectorOpen, "the co-op visit used the stop: back solo, no deal"); Assert.IsNotNull(c.TakeWipe()); Assert.AreEqual(500, c.Save.Bank);
            Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void ACoOpRepair_ThenQuit_LeavesNoDealForASoloResume()
        {
            var c = AtDefector(); c.Progress.CarriedArmor = 30; c.Progress.CheckpointArmor = 30;
            int add = System.Math.Min(40, c.MaxArmorNow() - 30);
            Assert.IsNull(c.SafehouseRepair(40, coop: true), "the co-op Chapel repairs");
            Assert.AreEqual(500 - c.SafehouseRepairPrice(add), c.Save.Bank, "at the Chapel's rate");
            Assert.IsNull(c.QuitAtRestStop(true)); Assert.IsNull(c.StartOp(2), "resume solo");
            Assert.AreEqual(StopType.Defector, c.CurrentStop, "the same stop, its own type");
            Assert.IsFalse(c.DefectorOpen); Assert.IsNotNull(c.TakePlans(0));
        }

        [Test] public void ACoOpQuit_ClosesTheChoice_ASoloQuitDoesNot()
        {
            var solo = AtDefector(); Assert.IsNull(solo.QuitAtRestStop()); Assert.IsNull(solo.StartOp(2));
            Assert.IsTrue(solo.DefectorOpen, "a solo quit keeps the choice open");
            var coop = AtDefector(); Assert.IsNull(coop.QuitAtRestStop(true)); Assert.IsNull(coop.StartOp(2));
            Assert.IsFalse(coop.DefectorOpen);
        }

        [Test] public void ACoOpVisitThroughTheGame_RepairsAtTheChapelRate_AndClosesTheDeal()
        {
            var c = AtDefector(); c.Progress.CarriedArmor = 20; c.Progress.CheckpointArmor = 20;
            root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = c;
            g.ArriveAtStop(true);
            int want = c.MaxArmorNow() - 20;
            Assert.IsNull(g.RepairAtSafehouse());
            Assert.AreEqual(500 - c.SafehouseRepairPrice(want), c.Save.Bank);
            g.ArriveAtStop(false); Assert.IsFalse(c.DefectorOpen, "solo again at the same stop: nothing to take");
        }

        // exploit-hunter 2026-11-20 EX-6: only a solo extract spends the Wipe (a co-op raid never played under it)
        [Test] public void ACoOpExtract_KeepsTheWipe_ASoloExtractSpendsIt()
        {
            var c = AtDefector(); Assert.IsNull(c.TakeWipe()); Assert.IsNull(c.LeaveRestStop());
            var op = c.CurrentOp;
            Assert.IsNull(c.CompleteRaid(new RaidResult { MaxArmor = 100f, ArmorEnd = 60f, Present = true, OpId = op.Id, OpStep = c.Progress.Step, Kind = op.Route[c.Progress.Step], Coop = true }));
            Assert.IsTrue(c.Progress.Wipe, "the co-op extract kept it"); Assert.IsNull(c.Save.Validate(P));
            Assert.IsNull(c.LeaveRestStop());
            Assert.IsNull(Extract(c)); Assert.IsFalse(c.Progress.Wipe, "the next solo extract spends it");
        }

        // ---- HlGame.SoloRaidRules (review 2026-11-20 S2): what DropIn hands the solo raid

        HlGame GameOn(Campaign c) { root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = c; return g; }

        [Test] public void SoloRaidRules_VowsAndAWipe_BothApply()
        {
            var c = AtDefector(); c.Save.Vows = 1 << 0; Assert.IsNull(c.TakeWipe());   // Gardener: the pod heals more
            var r = GameOn(c).SoloRaidRules(null);
            Assert.IsNotNull(r); Assert.AreEqual((int)System.Math.Round(Stops.WipeTimeEvery), r.CrackTimeEvery, "the Wipe");
            Assert.AreEqual(Vows.GardenerPodHeal, r.PodHeal, "the vow"); Assert.AreNotEqual(P.PodHeal, r.PodHeal);
            Assert.AreEqual(0, r.WeakPoints, "nothing exposed");
            Assert.AreEqual(1, c.VowedRules.CrackTimeEvery, "the campaign's own vowed rules are untouched");
        }

        [Test] public void SoloRaidRules_NoVowNoDeal_IsNull_SoTheRaidKeepsItsDefault()
        {
            var c = AtDefector(); Assert.AreEqual(0, c.Save.Vows);
            var g = GameOn(c);
            Assert.IsNull(g.SoloRaidRules(null), "no vow, no deal: the run's own default");
            Assert.AreSame(P, g.SoloRaidRules(P), "a dev profile with no vow or deal comes back as itself");
        }

        [Test] public void SoloRaidRules_PlansAlone_ExposeOverTheDefault()
        {
            var c = AtDefector(); int unit = c.PlansOffer()[0]; Assert.IsNull(c.TakePlans(unit));
            var r = GameOn(c).SoloRaidRules(null);
            Assert.IsNotNull(r); Assert.AreEqual(1 << unit, r.WeakPoints); Assert.AreEqual(1, r.CrackTimeEvery, "no Wipe"); Assert.AreEqual(Stops.PlansHeat, r.CrackStart, "the Heat");
        }

        [Test] public void ACoOpHostStart_CarriesNoDeal_OnTheWire()
        {
            var c = AtDefector(); Assert.IsNull(c.TakeWipe()); c.Progress.Exposed = Stops.ExposedMaskAll; c.Progress.Heat = true;
            var solo = GameOn(c).SoloRaidRules(null);
            Assert.AreEqual(Stops.ExposedMaskAll, solo.WeakPoints, "the solo raid has them"); Assert.AreEqual(Stops.PlansHeat, solo.CrackStart, "and the Heat");
            Assert.IsNull(Hardlight.Netplay.RaidSetup.WireRules(solo), "the room's Setup normalises them away (WeakPoints and CrackStart): a co-op raid plays the default");
            Assert.IsNull(Hardlight.Netplay.RaidSetup.WireRules(null), "the host's run keeps its own rules (null) for a co-op start");
        }

        // GDD-D153 (8): the exposed types are never carried to a new campaign (review 2026-11-20 S6)
        [Test] public void ANewCampaign_StartsWithNothingExposed()
        {
            var c = AtDefector(); Assert.IsNull(c.TakePlans(c.PlansOffer()[0])); Assert.AreNotEqual(0, c.Progress.Exposed);
            var g = GameOn(c);
            g.NewCampaign();
            Assert.AreNotSame(c, g.Campaign); Assert.AreEqual(0, g.Campaign.Progress.Exposed); Assert.IsFalse(g.Campaign.Progress.Wipe); Assert.IsFalse(g.Campaign.Progress.Heat);
            Assert.AreEqual(0, CampaignSave.NewCampaign(11).OpState.Exposed);
        }
    }
}
