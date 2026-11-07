using System;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // Garage rework plan, commits 3a and 3b: the contract plan and its pay. One rule per test.
    public class ContractPlanTests
    {
        static readonly RulesProfile P = RulesProfile.Default;

        [Test]
        public void Pay_Is15TimesTheGddLevelScale_RoundedHalfUp()
        {
            int[] want = { 15, 17, 18, 20, 21 };
            for (int lv = 1; lv <= 5; lv++) Assert.AreEqual(want[lv - 1], LevelPlan.Pay(P, lv), "level " + lv);
        }

        [Test]
        public void ThePlan_IsDeterministic()
        {
            for (int seed = 1; seed <= 200; seed++)
                for (int lv = 1; lv <= 5; lv++)
                {
                    var a = LevelPlan.For(seed, lv); var b = LevelPlan.For(seed, lv);
                    Assert.AreEqual(a.Contract, b.Contract); Assert.AreEqual(a.Condition, b.Condition); Assert.AreEqual(a.Twist, b.Twist);
                }
        }

        [Test]
        public void AnInfeasibleContract_IsNeverDrawn()
        {
            Func<int, Contract, bool> can = (lv, c) => !(c == Contract.BringItDown && lv % 2 == 1);   // no spans on odd levels
            for (int seed = 1; seed <= 200; seed++)
                for (int lv = 1; lv <= 5; lv++)
                    if (lv % 2 == 1) Assert.AreNotEqual(Contract.BringItDown, LevelPlan.For(seed, lv, can).Contract, $"seed {seed} level {lv}");
        }

        [Test]
        public void EveryDrawnContract_IsFeasibleUnderTheDefaultRules()
        {
            for (int seed = 1; seed <= 200; seed++)
                for (int lv = 1; lv <= 5; lv++)
                    Assert.IsTrue(LevelPlan.Feasible(P, lv, LevelPlan.For(seed, lv).Contract));
        }

        [Test]
        public void WreckingCrew_AsksForTheGdds400Blocks()
        {
            Assert.AreEqual(400, LevelPlan.Goal(P, Contract.WreckingCrew));
            StringAssert.Contains("400 blocks", LevelPlan.Desc(P, Contract.WreckingCrew));
        }

        [Test]
        public void TheProgressLine_ReadsNOfGoalWithAUnit()
        {
            Assert.AreEqual("Bring it down: 1 of 2 spans", LevelPlan.Progress(Contract.BringItDown, 1, 2));
        }
    }
}
