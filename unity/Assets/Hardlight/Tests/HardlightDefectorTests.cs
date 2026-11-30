using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D153 (8), Unknown stops slice 2: Meet the Defector; GDD-D154 (kr0 2026-11-21): its two deals work on the campaign's one Crackdown
    // meter. Expunge records (Campaign.TakeExpunge, was Wipe the file) takes 1,000 off it; Stolen plans (Campaign.TakePlans, was St0len OEM
    // Plans) expose a State unit type for good and add 1,250 to it. Their prices, one deal a visit, the Plans' draw and cap, the rules a solo
    // raid plays under (Campaign.StopRules: the exposed types, the meter as the start), the weak-point marker (RaidCombat.rollExposed) and
    // hitEnemy's x1.5 on a marked mob after Trace. GDD-D224 cut Stolen plans; GDD-D233 (kr0 2026-11-30) brought them back. EditMode, no scene, one rule per test.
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

        // op 2 (alert 2) at its first stop, a Defector, with a bank and the op's Crackdown meter (GDD-D158: set after StartOp, which zeroes it)
        static Campaign AtDefector(int bank = 500, int crack = 3000)
        {
            var c = new Campaign(CampaignSave.NewCampaign(11), P); c.Progress.Take(1);
            Assert.IsNull(c.StartOp(2, 77)); Assert.IsNull(Extract(c));
            Assert.AreEqual(StopType.Defector, c.CurrentStop); c.Save.Bank = bank; c.Progress.Crack = crack; return c;
        }

        // ---- the prices (40 and 60 x the alert's scrap scale)

        [Test] public void ExpungeRecords_Costs40xTheScrapScale_48To72()
        {
            Assert.AreEqual(new[] { 40, 48, 56, 64, 72 }, new[] { Stops.WipePrice(P, 1), Stops.WipePrice(P, 2), Stops.WipePrice(P, 3), Stops.WipePrice(P, 4), Stops.WipePrice(P, 5) });
            Assert.AreEqual(48, AtDefector().WipePrice(), "op 2 runs at alert 2");
        }

        [Test] public void StolenPlans_Cost60xTheScrapScale_72To108()
        {
            Assert.AreEqual(new[] { 60, 72, 84, 96, 108 }, new[] { Stops.PlansPrice(P, 1), Stops.PlansPrice(P, 2), Stops.PlansPrice(P, 3), Stops.PlansPrice(P, 4), Stops.PlansPrice(P, 5) });
            Assert.AreEqual(72, AtDefector().PlansPrice(), "flat: the same for every type");
        }

        // ---- the deals

        [Test] public void TakeExpunge_Pays_Takes1000OffTheMeter_AndAnswersTheStop()
        {
            var c = AtDefector();
            Assert.IsNull(c.TakeExpunge());
            Assert.AreEqual(500 - 48, c.Save.Bank); Assert.AreEqual(2000, c.Progress.Crack); Assert.IsTrue(c.Progress.StopAnswered(1));
        }

        [Test] public void TakePlans_PaysAndExposesThePickedType_ForThisOp_AndAdds1250ToItsMeter()
        {
            var c = AtDefector(); var offer = c.PlansOffer(); int unit = offer[1];
            Assert.AreEqual(2, offer.Length); Assert.AreNotEqual(offer[0], offer[1]);
            Assert.IsNull(c.TakePlans(unit));
            Assert.AreEqual(500 - 72, c.Save.Bank); Assert.AreEqual(1 << unit, c.Progress.Exposed); Assert.IsTrue(c.Progress.StopAnswered(1)); Assert.AreEqual(4250, c.Progress.Crack);
            Assert.IsTrue(Collection.HasPlansLore(c.Save.Records, unit), "the plans' lore page is the pilot's for good");
            Assert.IsNull(c.LeaveOp()); Assert.AreEqual(0, c.Progress.Exposed, "GDD-D158 (EX-5): the exposed types end with the op"); Assert.AreEqual(0, c.Progress.Crack, "and so does its meter");
            Assert.IsTrue(Collection.HasPlansLore(c.Save.Records, unit), "the lore stays");
        }

        [Test] public void ThePlansJump_AlwaysCrossesAtLeastOneTier()
        {
            Assert.AreEqual(1250, Stops.PlansCrack); Assert.AreEqual(1000, Stops.ExpungeCrack);
            for (int m = 0; m <= 20000; m += 50) Assert.GreaterOrEqual(HlTune.CrackTierOf(m + Stops.PlansCrack), HlTune.CrackTierOf(m) + 1, "from " + m);
        }

        [Test] public void APlansCardThatIsNotOnOffer_IsRefused_AndChangesNothing()
        {
            var c = AtDefector(); var offer = c.PlansOffer(); int other = -1;
            for (int u = 0; u < Stops.ExposedTypes - 1; u++) if (System.Array.IndexOf(offer, u) < 0) { other = u; break; }
            Assert.GreaterOrEqual(other, 0);
            Assert.IsNotNull(c.TakePlans(other)); Assert.IsNotNull(c.TakePlans(-1)); Assert.IsNotNull(c.TakePlans((int)Stops.Unit.Warden));
            Assert.AreEqual(500, c.Save.Bank); Assert.AreEqual(0, c.Progress.Exposed); Assert.AreEqual(3000, c.Progress.Crack); Assert.IsTrue(c.DefectorOpen);
        }

        [Test] public void OneDealAVisit_TheOtherIsRefusedAfter()
        {
            var c = AtDefector();
            Assert.IsNull(c.TakeExpunge()); int bank = c.Save.Bank;
            Assert.IsNotNull(c.TakePlans(c.PlansOffer()[0])); Assert.AreEqual(0, c.Progress.Exposed); Assert.AreEqual(2000, c.Progress.Crack); Assert.AreEqual(bank, c.Save.Bank);
        }

        [Test] public void ADealTheBankCannotPay_IsRefused_AndChangesNothing()
        {
            var c = AtDefector(47);
            Assert.AreEqual("not enough scrap", c.TakeExpunge()); Assert.AreEqual("not enough scrap", c.TakePlans(c.PlansOffer()[0]));
            Assert.AreEqual(47, c.Save.Bank); Assert.AreEqual(3000, c.Progress.Crack); Assert.IsTrue(c.DefectorOpen, "still open: walk on or come back richer");
        }

        [Test] public void ExpungeRecords_AtAMeterOf0_IsRefused_ThePlansStillOffered()
        {
            var c = AtDefector(500, 0);
            Assert.IsNotNull(c.TakeExpunge()); Assert.AreEqual(500, c.Save.Bank); Assert.IsTrue(c.DefectorOpen);
            Assert.IsNull(c.TakePlans(c.PlansOffer()[0])); Assert.AreEqual(1250, c.Progress.Crack);
        }

        [Test] public void WalkingOn_AnswersTheStop_WithNoDeal()
        {
            var c = AtDefector();
            Assert.IsNull(c.WalkOnFromDefector());
            Assert.IsFalse(c.DefectorOpen); Assert.IsNotNull(c.TakeExpunge()); Assert.AreEqual(500, c.Save.Bank); Assert.AreEqual(3000, c.Progress.Crack);
        }

        [Test] public void NoDealIsOffered_AtAChapelOrAMission()
        {
            Stops.ChapelOnly();
            var c = new Campaign(CampaignSave.NewCampaign(11), P); c.Progress.Take(1); c.Save.Bank = 500;
            Assert.IsNull(c.StartOp(2, 77)); c.Progress.Crack = 3000; Assert.IsNotNull(c.TakeExpunge(), "a mission step");
            Assert.IsNull(Extract(c)); Assert.AreEqual(StopType.Chapel, c.CurrentStop);
            Assert.IsNotNull(c.TakeExpunge()); Assert.IsNotNull(c.TakePlans(0)); Assert.AreEqual(0, c.PlansOffer().Length); Assert.AreEqual(500, c.Save.Bank); Assert.AreEqual(3000, c.Progress.Crack);
        }

        [Test] public void AQuitAtTheDefector_KeepsThePlans_ADeathAfterLosesThemWithTheOp()
        {
            var c = AtDefector(); var offer = c.PlansOffer(); int run = c.Progress.Run;
            Assert.IsNull(c.QuitAtRestStop()); Assert.IsNull(c.StartOp(2), "resume");
            CollectionAssert.AreEqual(offer, c.PlansOffer(), "a quit never rerolls the Plans");
            Assert.AreEqual(3000, c.Progress.Crack, "a quit at a stop keeps the op and its meter");
            Assert.IsNull(c.TakePlans(offer[0])); Assert.IsNull(c.LeaveRestStop()); c.BeginRaid(); c.LoseOp();
            Assert.AreEqual(0, c.Progress.Step, "GDD-D158: the death loses the op"); Assert.AreEqual(run + 1, c.Progress.Run);
            Assert.AreEqual(0, c.Progress.Exposed, "the plans go with the lost op"); Assert.AreEqual(0, c.Progress.Crack, "and the meter");
            Assert.IsTrue(Collection.HasPlansLore(c.Save.Records, offer[0]), "the lore stays");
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
            Assert.IsNull(c.TakeExpunge(), "Expunge records is still on offer");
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

        // ---- the solo raid's rules (Campaign.StopRules): the exposed types and the campaign meter as the start

        [Test] public void NoDeal_AndAMeterAt0_LeavesTheRulesAsTheyWere()
        {
            var c = AtDefector(500, 0);
            Assert.AreSame(P, c.StopRules(P)); Assert.AreSame(c.Rules, c.StopRules(null));
        }

        [Test] public void ThePlans_SetTheWeakPoints_AndTheMeterIsTheStart()
        {
            var c = AtDefector(); c.Progress.Exposed = 0b00101;
            var r = c.StopRules(P);
            Assert.AreEqual(0b00101, r.WeakPoints); Assert.AreEqual(3000, r.CrackStart);
            Assert.AreEqual(0, P.WeakPoints, "Default is never edited"); Assert.AreEqual(0, P.CrackStart);
        }

        [Test] public void OutsideAnOp_NeitherTheExposedTypesNorTheOpsMeterApply()
        {
            var c = AtDefector(); c.Progress.Exposed = 1; Assert.IsNull(c.LeaveOp());
            Assert.AreSame(P, c.StopRules(P), "GDD-D158: both belong to the op; a climb raid at level 1 starts at 0");
        }

        // ---- the sim helpers

        static Raid Quiet(RulesProfile rules)
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, rules);
            r.Dev.God = true; r.Dev.Freeze = true;
            r.Queue.Clear(); r.ClearEnemies(); r.Events.Clear();
            return r;
        }
        static void Run(Raid r, int ticks) { var inp = new PilotInput[r.Mechs.Count]; for (int t = 0; t < ticks && r.State == RaidState.Playing; t++) { r.Step(inp); r.Events.Clear(); } }

        // ---- the sim: the weak-point marker and Stolen plans (RaidCombat)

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

        // ---- the sim: the op's meter as the start (RaidCrackdown, RulesProfile.CrackStart)

        [Test] public void CrackStart_StartsAtItsTier_Silently_AndClimbsOn()
        {
            var r = Quiet(P.With(p => p.CrackStart = 4250));
            Assert.AreEqual(4250, r.CrackdownPts, "the meter starts at the op's"); Assert.AreEqual(0, r.CrackdownTier, "the first tick sets the tier");
            r.Step(new PilotInput[1]);
            int tiers = 0; foreach (var ev in r.Events) if (ev.Type == HlEv.CrackdownTier) tiers++;
            Assert.AreEqual(0, tiers, "no CrackdownTier event: the drop is not a climb (GF-5)"); Assert.AreEqual(6, r.CrackdownTier, "4,250 is tier 6 (1 + 3,950 / 750)");
            r.Events.Clear(); Run(r, 30 * Hz);
            Assert.AreEqual(4250 + 31 * HlTune.CrackPerSecond, r.CrackdownPts, 1, "it climbs on from the start");
        }

        [Test] public void CrackStart_NeverPassesTheMeterCap_AndANormalRaidStartsAtZero()
        {
            Assert.AreEqual(99999, Quiet(P.With(p => p.CrackStart = 99999)).CrackdownPts, "no top tier: a high meter starts where it is");
            Assert.AreEqual(HlTune.CrackMax, Quiet(P.With(p => p.CrackStart = int.MaxValue)).CrackdownPts);
            Assert.AreEqual(0, Quiet(P).CrackdownPts);
        }

        // ---- the hash: the defaults hash nothing (every golden stays); a set field hashes

        [Test] public void TheDefaults_HashAsBefore_AndASetFieldHashes()
        {
            ulong plain = new Raid(HlTune.Seed, 1, true, HlTune.Seed).StateHash();
            Assert.AreEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, P.With(p => { p.WeakPoints = 0; p.CrackStart = 0; })).StateHash());
            Assert.AreNotEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, P.With(p => p.WeakPoints = 1)).StateHash());
            Assert.AreNotEqual(plain, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, P.With(p => p.CrackStart = 1250)).StateHash());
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
            Assert.IsNotNull(g.TakeExpunge()); Assert.IsNotNull(g.TakePlans(0)); Assert.IsNotNull(g.WalkOnFromDefector());
            Assert.AreEqual(500, c.Save.Bank); Assert.AreEqual(0, c.Progress.Exposed); Assert.AreEqual(3000, c.Progress.Crack);
        }

        // exploit-hunter 2026-11-20 EX-1: a co-op visit closes the stop's solo choice, so a later solo return never reopens the deals
        [Test] public void ACoOpLeave_ClosesTheStopsSoloChoice()
        {
            var c = AtDefector();
            Assert.IsNull(c.LeaveRestStop(true));
            Assert.IsTrue(c.Progress.StopAnswered(1), "the co-op visit used the stop's solo choice");
            Assert.IsFalse(c.DefectorOpen); Assert.IsNotNull(c.TakeExpunge()); Assert.AreEqual(500, c.Save.Bank);
            c.BeginRaid(); c.LoseOp();
            Assert.AreEqual(0, c.Progress.Step, "GDD-D158: a death after loses the op"); Assert.AreEqual(0, c.Progress.StopDone, "a new run's stops are fresh");
            Assert.IsNull(c.Save.Validate(P));
        }

        [Test] public void ACoOpRepair_ThenQuit_LeavesNoDealForASoloResume()
        {
            var c = AtDefector(); c.Progress.CarriedArmor = 30; c.Progress.CheckpointArmor = 30;
            int add = System.Math.Min(40, c.MaxArmorNow() - 30);
            Assert.IsNull(c.SafehouseRepair(40, coop: true), "the co-op Chapel repairs");
            Assert.AreEqual(500, c.Save.Bank, "free at the Chapel");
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

        [Test] public void ACoOpVisitThroughTheGame_RepairsFreeAtTheChapel_AndClosesTheDeal()
        {
            var c = AtDefector(); c.Progress.CarriedArmor = 20; c.Progress.CheckpointArmor = 20;
            root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = c;
            g.ArriveAtStop(true);
            int want = c.MaxArmorNow() - 20;
            Assert.IsNull(g.RepairAtSafehouse());
            Assert.AreEqual(500, c.Save.Bank, "free");
            g.ArriveAtStop(false); Assert.IsFalse(c.DefectorOpen, "solo again at the same stop: nothing to take");
        }

        // ---- HlGame.SoloRaidRules (review 2026-11-20 S2): what DropIn hands the solo raid

        HlGame GameOn(Campaign c) { root = new GameObject("game"); var g = root.AddComponent<HlGame>(); g.Campaign = c; return g; }

        [Test] public void SoloRaidRules_VowsAndTheMeter_BothApply()
        {
            var c = AtDefector(); c.Save.Vows = 1 << 1;   // Still Water: the heat drains faster (Gardener is cut, GDD-D224)
            var r = GameOn(c).SoloRaidRules(null);
            Assert.IsNotNull(r); Assert.AreEqual(3000, r.CrackStart, "the campaign meter");
            Assert.AreEqual(Vows.StillWaterHeatDrain, r.HeatDrain, "the vow"); Assert.AreNotEqual(P.HeatDrain, r.HeatDrain);
            Assert.AreEqual(0, r.WeakPoints, "nothing exposed");
            Assert.AreEqual(0, c.VowedRules.CrackStart, "the campaign's own vowed rules are untouched");
        }

        [Test] public void SoloRaidRules_NoVowNoDealAMeterAt0_IsNull_SoTheRaidKeepsItsDefault()
        {
            var c = AtDefector(500, 0); Assert.AreEqual(0, c.Save.Vows);
            var g = GameOn(c);
            Assert.IsNull(g.SoloRaidRules(null), "no vow, no deal, no meter: the run's own default");
            Assert.AreSame(P, g.SoloRaidRules(P), "a dev profile with none of them comes back as itself");
        }

        [Test] public void SoloRaidRules_PlansAlone_ExposeOverTheDefault_AndStartAtTheJump()
        {
            var c = AtDefector(500, 0); int unit = c.PlansOffer()[0]; Assert.IsNull(c.TakePlans(unit));
            var r = GameOn(c).SoloRaidRules(null);
            Assert.IsNotNull(r); Assert.AreEqual(1 << unit, r.WeakPoints); Assert.AreEqual(Stops.PlansCrack, r.CrackStart, "the 1,250 jump is the next raid's start");
        }

        [Test] public void ACoOpHostStart_CarriesNoDealInItsWireRules()
        {
            var c = AtDefector(); c.Progress.Exposed = Stops.ExposedMaskAll;
            var solo = GameOn(c).SoloRaidRules(null);
            Assert.AreEqual(Stops.ExposedMaskAll, solo.WeakPoints, "the solo raid has them"); Assert.AreEqual(3000, solo.CrackStart, "and the meter");
            Assert.IsNull(Hardlight.Netplay.RaidSetup.WireRules(solo), "the room's Setup normalises them away: the meter rides as RaidSetup.CrackStart, the exposed types not at all");
            Assert.IsNull(Hardlight.Netplay.RaidSetup.WireRules(null), "the host's run keeps its own rules (null) for a co-op start");
        }

        // GDD-D153 (8), GDD-D154 (1): the exposed types and the meter are never carried to a new campaign (review 2026-11-20 S6)
        [Test] public void ANewCampaign_StartsWithNothingExposed_AndTheMeterAt0()
        {
            var c = AtDefector(); Assert.IsNull(c.TakePlans(c.PlansOffer()[0])); Assert.AreNotEqual(0, c.Progress.Exposed);
            var g = GameOn(c);
            g.NewCampaign();
            Assert.AreNotSame(c, g.Campaign); Assert.AreEqual(0, g.Campaign.Progress.Exposed); Assert.AreEqual(0, g.Campaign.Progress.Crack);
            Assert.AreEqual(0, CampaignSave.NewCampaign(11).OpState.Exposed);
        }
    }
}
