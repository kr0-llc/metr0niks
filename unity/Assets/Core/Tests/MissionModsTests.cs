using System;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // GDD-D185 (2) to (5), slice B of the 2026-11-23 Dao shop and mission modifiers plan: the modifiers each op mission rolls. One rule per test.
    public class MissionModsTests
    {
        static readonly RulesProfile P = RulesProfile.Default;

        // A Foundry with no spans and no band-3 deck (the worst case the pools must survive); the Undercity as the op table gives it.
        static MissionFacts Bare(DistrictId d, StepKind k, int alert)
        {
            var f = MissionMods.DefaultFacts(d, k, alert);
            if (d == DistrictId.FoundryBelt) { f.Spans = 0; f.Deck = false; }
            return f;
        }

        static Campaign Op2(int seed)
        {
            var c = new Campaign(CampaignSave.NewCampaign(seed), P);
            c.Save.OpState.Take(Ops.FirstLight);
            return c;
        }

        // GDD-D215: conditions and twists are off, so two draws differ by their contract alone (Same still compares all, for when they return).
        static bool Same(LevelPlan a, LevelPlan b) => a.Contract == b.Contract && a.Condition == b.Condition && a.Twist == b.Twist && a.Level == b.Level;

        [Test]
        public void EveryKindAndDistrict_NeverDrawsAModifierThatDoesNothing()
        {
            foreach (var op in Ops.All)
                for (int step = 0; step < op.Route.Length; step++)
                {
                    if (!Ops.IsRaid(op.Route[step])) continue;
                    var k = op.Route[step];
                    for (int seed = 1; seed <= 60; seed++)
                        for (int run = 1; run <= 3; run++)
                        {
                            var f = Bare(op.District, k, op.Alert);
                            var p = MissionMods.ForStep(seed * 7919, run, 0, op, step, Bare, P);
                            string at = $"op {op.Id} step {step} seed {seed} run {run}";
                            Assert.IsTrue(MissionMods.Fits(p.Contract, k, f, P), at + ": contract " + p.Contract);
                            Assert.IsTrue(MissionMods.Fits(p.Condition, k, f), at + ": condition " + p.Condition);
                            if (k == StepKind.Uplink && MissionMods.TwistsOn) Assert.IsTrue(MissionMods.Fits(p.Twist, k, f), at + ": twist " + p.Twist);
                        }
                }
        }

        [Test]
        public void BringItDown_NeedsTwoSpans()
        {
            var none = new MissionFacts { Spans = 1, Deck = true };
            var two = new MissionFacts { Spans = 2, Deck = true };
            Assert.IsFalse(MissionMods.Fits(Contract.BringItDown, StepKind.Uplink, none, P));
            Assert.IsTrue(MissionMods.Fits(Contract.BringItDown, StepKind.Convoy, two, P));
        }

        [Test]
        public void HeatWave_NeverRollsWhereTheFurnaceDraftRuns()
        {
            Assert.IsTrue(MissionMods.DefaultFacts(DistrictId.FoundryBelt, StepKind.Uplink, 2).FurnaceDraft, "Foundry Uplink");
            Assert.IsTrue(MissionMods.DefaultFacts(DistrictId.FoundryBelt, StepKind.Strike, 2).FurnaceDraft, "Foundry Sabotage");
            Assert.IsFalse(MissionMods.DefaultFacts(DistrictId.FoundryBelt, StepKind.Convoy, 2).FurnaceDraft, "the Foundry Convoy runs at normal heat");
            Assert.IsFalse(MissionMods.Fits(Condition.HeatWave, StepKind.Strike, new MissionFacts { FurnaceDraft = true }));
        }

        [Test]
        public void NoPath_DrawsATwistOrACondition()   // GDD-D215 (kr0 2026-11-30): every op mission, Sweep, the climb and a co-op room
        {
            Assert.IsFalse(MissionMods.ConditionsOn); Assert.IsFalse(MissionMods.TwistsOn);
            foreach (var op in Ops.All)
                for (int seed = 1; seed <= 40; seed++)
                    for (int run = 1; run <= 3; run++)
                        for (int step = 0; step < op.Route.Length; step++)
                        {
                            var p = MissionMods.ForStep(seed * 7919, run, run - 1, op, step, Bare, P);
                            if (p == null) continue;
                            Assert.AreEqual(Condition.None, p.Condition, $"op {op.Id} seed {seed} run {run} step {step}");
                            Assert.AreEqual(Twist.None, p.Twist, $"op {op.Id} seed {seed} run {run} step {step}");
                            var r = MissionMods.Roll(seed, run, 0, step, op.Route[step], op.Alert, Bare(op.District, op.Route[step], op.Alert), null, P);
                            Assert.AreEqual(Condition.None, r.Condition); Assert.AreEqual(Twist.None, r.Twist);
                        }
            for (int seed = 1; seed <= 40; seed++)
                for (int lv = 1; lv <= 5; lv++)
                {
                    var c = LevelPlan.For(seed, lv);   // the dev climb, Campaign.PlanFor and a co-op room's fallback (NetHost)
                    Assert.AreEqual(Condition.None, c.Condition, $"climb seed {seed} level {lv}"); Assert.AreEqual(Twist.None, c.Twist, $"climb seed {seed} level {lv}");
                }
            var sw = Op2(9); Assert.IsNull(sw.StartOp(2, 9)); sw.Save.OpState.Take(2); Assert.IsNull(sw.LeaveOp()); Assert.IsNull(sw.StartOp(2, 9));
            Assert.IsTrue(sw.Save.OpState.Sweep);
            var pv = MissionMods.Preview(sw.Save, 2, 0, Bare, P).Value.Plan;
            Assert.AreEqual(Condition.None, pv.Condition, "a Sweep"); Assert.AreEqual(Twist.None, pv.Twist, "a Sweep");
        }

        [Test]
        public void TheSwitches_LeaveTheContractDraw_AsItWas()   // GDD-D215: contracts stay; the condition and twist draws still run underneath
        {
            var off = new LevelPlan { Level = 2, Contract = Contract.WreckingCrew, Condition = Condition.HeatWave, Twist = Twist.DeeperInsertion };
            var got = MissionMods.Off(off);
            Assert.AreEqual(Contract.WreckingCrew, got.Contract); Assert.AreEqual(2, got.Level);
            Assert.AreEqual(Condition.None, got.Condition); Assert.AreEqual(Twist.None, got.Twist);
        }

        [Test]
        public void AnUplinkRaid_DrawsOnlyDeeperInsertion()   // GDD-D209 (5): Wave 4 elsewhere to the backlog, Elite on wave 4 to Liberation
        {
            var f = new MissionFacts { Deck = true, Spans = 99 };
            Assert.IsTrue(MissionMods.Fits(Twist.DeeperInsertion, StepKind.Uplink, f));
            Assert.IsFalse(MissionMods.Fits(Twist.Wave5Elsewhere, StepKind.Uplink, f));
            Assert.IsFalse(MissionMods.Fits(Twist.Wave4Elite, StepKind.Uplink, f));
        }

        [Test]
        public void WithinARun_AMissionNeverRepeatsTheContractBeforeIt()
        {
            foreach (var op in Ops.All)
                for (int seed = 1; seed <= 100; seed++)
                {
                    LevelPlan prev = null;
                    for (int step = 0; step < op.Route.Length; step++)
                    {
                        var p = MissionMods.ForStep(seed, 2, 0, op, step, Bare, P);
                        if (p == null) continue;
                        if (prev != null) Assert.AreNotEqual(prev.Contract, p.Contract, $"op {op.Id} seed {seed} step {step} contract");   // GDD-D215: no condition drawn now
                        prev = p;
                    }
                }
        }

        [Test]
        public void ANewRun_RollsAnew_MostOfTheTime()
        {
            var op = Ops.Get(2); int differ = 0, n = 0;
            for (int seed = 1; seed <= 200; seed++)
                for (int step = 0; step < op.Route.Length; step++)
                {
                    var a = MissionMods.ForStep(seed, 1, 0, op, step, Bare, P); if (a == null) continue;
                    var b = MissionMods.ForStep(seed, 2, 0, op, step, Bare, P);
                    n++; if (!Same(a, b)) differ++;
                }
            Assert.Greater(differ, n / 3, $"{differ} of {n} missions differ between two runs (GDD-D215: by contract alone)");
        }

        [Test]
        public void ALostMission_RollsAnew_MostOfTheTime()
        {
            int differ = 0;
            for (int seed = 1; seed <= 100; seed++)
            {
                var c = Op2(seed); Assert.IsNull(c.StartOp(2, seed));
                var before = MissionMods.ForOp(c.Save, 2, 0, 0, Bare, P);
                c.BeginRaid(); c.LoseOp();   // GDD-D158
                if (!Same(before, MissionMods.ForOp(c.Save, 2, 0, 0, Bare, P))) differ++;
            }
            Assert.Greater(differ, 33, "a lost mission is a lost op: its retry draws anew (GDD-D215: by contract alone)");
        }

        [Test]
        public void AResumeOrACodeLoad_KeepsTheRoll()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var c = Op2(seed); Assert.IsNull(c.StartOp(2, seed));
                var a = MissionMods.ForOp(c.Save, 2, 0, 0, Bare, P);
                Assert.IsNull(c.StartOp(2, seed), "resume");
                Assert.IsTrue(Same(a, MissionMods.ForOp(c.Save, 2, 0, 0, Bare, P)), "a resume shows the same draw");
                Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), P, out var back));
                Assert.IsTrue(Same(a, MissionMods.ForOp(back, 2, 0, 0, Bare, P)), "the resume code carries the draw");
            }
        }

        [Test]
        public void ASweep_RollsAnew()
        {
            int differ = 0;
            for (int seed = 1; seed <= 100; seed++)
            {
                var c = Op2(seed); Assert.IsNull(c.StartOp(2, seed));
                var first = MissionMods.ForOp(c.Save, 2, 0, 0, Bare, P);
                c.Save.OpState.Take(2); Assert.IsNull(c.LeaveOp()); Assert.IsNull(c.StartOp(2, seed));
                Assert.IsTrue(c.Save.OpState.Sweep);
                if (!Same(first, MissionMods.ForOp(c.Save, 2, 0, 0, Bare, P))) differ++;
            }
            Assert.Greater(differ, 33, "each Sweep is a new run (GDD-D215: by contract alone)");
        }

        [Test]
        public void TheRoll_MovesNoSeedAndNoStop()
        {
            var c = Op2(11); Assert.IsNull(c.StartOp(2, 11));
            var p = c.Save.OpState; int opSeed = p.OpSeed, run = p.Run, step = p.Step, seedBase = p.SeedBase;
            var stop = Stops.TypeAt(opSeed, run, Ops.Get(2).Route, 1);
            for (int s = 0; s < 5; s++) MissionMods.ForOp(c.Save, 2, s, 0, Bare, P);
            MissionMods.Preview(c.Save, 2, 0, Bare, P);
            Assert.AreEqual(opSeed, p.OpSeed); Assert.AreEqual(run, p.Run); Assert.AreEqual(step, p.Step); Assert.AreEqual(seedBase, p.SeedBase);
            Assert.AreEqual(stop, Stops.TypeAt(p.OpSeed, p.Run, Ops.Get(2).Route, 1), "the stop draw is untouched");
        }

        [Test]
        public void ThePreview_IsTheRollTheDropPlays()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var c = Op2(seed);
                var pv = MissionMods.Preview(c.Save, 2, seed, Bare, P);
                Assert.IsTrue(pv.HasValue); Assert.AreEqual(0, pv.Value.Step); Assert.AreEqual(StepKind.Convoy, pv.Value.Kind);
                Assert.IsNull(c.StartOp(2, seed));
                Assert.IsTrue(Same(pv.Value.Plan, MissionMods.ForOp(c.Save, 2, 0, seed, Bare, P)), $"seed {seed}: the map's panel shows what drops");
            }
        }

        [Test]
        public void ThePreview_AtAnUnknownStop_ShowsTheNextMission()
        {
            var c = Op2(5); Assert.IsNull(c.StartOp(2, 5));
            c.Save.OpState.Step = 1;   // the Unknown stop after the Convoy
            var pv = MissionMods.Preview(c.Save, 2, 0, Bare, P);
            Assert.AreEqual(2, pv.Value.Step); Assert.AreEqual(StepKind.Strike, pv.Value.Kind);
            Assert.IsTrue(Same(pv.Value.Plan, MissionMods.ForOp(c.Save, 2, 2, 0, Bare, P)));
        }

        [Test]
        public void TheRoll_IsDeterministic_AndItsLevelIsTheOpsAlert()
        {
            var op = Ops.Get(2);
            for (int seed = 1; seed <= 50; seed++)
            {
                var a = MissionMods.ForStep(seed, 3, 1, op, 4, Bare, P); var b = MissionMods.ForStep(seed, 3, 1, op, 4, Bare, P);
                Assert.IsTrue(Same(a, b)); Assert.AreEqual(op.Alert, a.Level);
            }
        }

        [Test]
        public void ScrapStorm_WithNoWaves_SaysOnlyItsScrap()
        {
            Assert.AreEqual("Scrap drops +30%", LevelPlan.Desc(Condition.ScrapStorm, MissionMods.HasWaves(StepKind.Convoy)));
            Assert.AreEqual(LevelPlan.Desc(Condition.ScrapStorm), LevelPlan.Desc(Condition.ScrapStorm, MissionMods.HasWaves(StepKind.Uplink)));
        }

        [Test]
        public void TwistNone_IsAppended_SoTheWireValuesOfTheOthersStay()
        {
            Assert.AreEqual(0, (int)Condition.Reinforced); Assert.AreEqual(1, (int)Condition.HeatWave); Assert.AreEqual(2, (int)Condition.ScrapStorm);
            Assert.AreEqual(3, (int)Condition.None);   // GDD-D215, appended the same way
            Assert.AreEqual(0, (int)Twist.DeeperInsertion); Assert.AreEqual(1, (int)Twist.Wave5Elsewhere); Assert.AreEqual(2, (int)Twist.Wave4Elite);
            Assert.AreEqual(3, (int)Twist.None);
        }
    }
}
