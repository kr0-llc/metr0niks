using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // Garage rework plan, commit 2: the ink pause shows the live contract. One rule per test.
    public class HardlightPauseTests
    {
        PauseScreen p;
        [SetUp] public void Make() { p = PauseScreen.Create(null); }
        [TearDown] public void Drop() { Object.DestroyImmediate(p.gameObject); }

        static Raid With(Contract c, int level = 2) =>
            new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, null, level, new LevelPlan { Level = level, Contract = c, Condition = Condition.HeatWave, Twist = Twist.Wave4Elite });

        [Test]
        public void ThePause_ShowsTheLiveContractNameTextAndProgress()
        {
            var r = With(Contract.BringItDown); r.ContractProgress = 1;
            p.Fill(r, 0);
            Assert.AreEqual(LevelPlan.Name(Contract.BringItDown), p.ContractName.text);
            Assert.AreEqual(LevelPlan.Desc(r.Rules, Contract.BringItDown), p.ContractDesc.text);
            StringAssert.Contains($"1 of {LevelPlan.Goal(r.Rules, Contract.BringItDown)}", p.Progress.Value.text);
            Assert.AreEqual("", p.ContractStatus.text);
        }

        [Test]
        public void ThePause_SaysDoneOnceTheContractIsPaid()
        {
            var r = With(Contract.FullCombo); r.ContractDone = true;
            p.Fill(r, 0);
            Assert.AreEqual("DONE", p.ContractStatus.text);
            StringAssert.Contains("Paid", p.Reward.text);
        }

        [Test]
        public void ThePause_ShowsLevelConditionAndSeed()
        {
            var r = With(Contract.WreckingCrew, 3);
            p.Fill(r, 0);
            StringAssert.Contains("LEVEL 3", p.LevelLine.text);
            StringAssert.Contains(LevelPlan.Name(Condition.HeatWave), p.LevelLine.text);
            StringAssert.Contains("seed " + r.Seed, p.LevelLine.text);
        }

        [Test]
        public void TheControlsLine_NamesTheFittedParts_AndDropsDashForTreads()
        {
            var l = Loadout.Starter(); l.Fitted[(int)Slot.Shoulder] = "mortar"; l.Fitted[(int)Slot.Legs] = "treads";
            var s = PauseScreen.ControlsLine(l);
            StringAssert.Contains("Minigun", s); StringAssert.Contains("Pile-bunker", s); StringAssert.Contains("<b>Q</b> Twin-pod siege mortar", s);
            StringAssert.Contains("no dash or jets", s); StringAssert.DoesNotContain("Shift", s);
            StringAssert.Contains("Shift", PauseScreen.ControlsLine(Loadout.Starter()));
        }
    }
}
