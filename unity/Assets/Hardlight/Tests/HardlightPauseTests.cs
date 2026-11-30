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
        public void ThePause_ShowsTheConditionAndTheTwist_EachWithItsLine()
        {
            var r = With(Contract.WreckingCrew, 3);   // Heat wave, Elite on wave 4
            p.Fill(r, 0);
            Assert.AreEqual("Heat wave", p.ConditionName.text); Assert.AreEqual(LevelPlan.Desc(Condition.HeatWave), p.ConditionDesc.text);
            Assert.AreEqual("Elite on wave 4", p.TwistName.text); Assert.AreEqual(LevelPlan.Desc(Twist.Wave4Elite), p.TwistDesc.text);
            Assert.IsTrue(p.TwistRowShown, "an Uplink raid rolls a twist");
        }

        [Test]
        public void ThePause_EveryConditionAndTwist_HasANonEmptyLine()
        {
            foreach (Condition c in MissionMods.Conditions) Assert.IsNotEmpty(LevelPlan.Desc(c), c.ToString());
            foreach (Twist t in MissionMods.Twists) Assert.IsNotEmpty(LevelPlan.Desc(t), t.ToString());   // Twist.None (GDD-D185) is never shown
        }

        [Test]
        public void ThePause_HidesTheTwistRow_OnAConvoyAndASabotage()
        {
            var r = With(Contract.FullCombo);
            p.Fill(r, 0, false, null, StepKind.Convoy); Assert.IsFalse(p.TwistRowShown, "Convoy");
            p.Fill(r, 0, false, null, StepKind.Strike); Assert.IsFalse(p.TwistRowShown, "Sabotage");
            p.Fill(r, 0, false, null, StepKind.Uplink); Assert.IsTrue(p.TwistRowShown, "Uplink");
            Assert.AreEqual("Heat wave", p.ConditionName.text, "the condition shows on every kind");
        }

        // Slice A review item 1: the row follows the raid's own spec, not the op stamp (a dev Convoy outside an op hides it too)
        [Test]
        public void ThePause_ReadsTheKindFromTheRaidsOwnSpec()
        {
            var plan = new LevelPlan { Level = 2, Contract = Contract.FullCombo, Condition = Condition.ScrapStorm, Twist = Twist.Wave4Elite };
            var r = new Raid(RaidSpec.Convoy(2), HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, null, plan);
            p.Fill(r, 0);
            Assert.IsFalse(p.TwistRowShown, "a Convoy shows no twist row, op or not");
            Assert.AreEqual(LevelPlan.Desc(Condition.ScrapStorm, false), p.ConditionDesc.text, "Scrap storm on a Convoy is only its scrap");
        }

        // Slice A review items 5 and 6: no plan, or a plan that drew no twist, shows no twist row
        [Test]
        public void ThePause_HidesTheTwistRow_WithNoPlanOrTwistNone()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, null, 2, null);
            p.Fill(r, 0); Assert.IsFalse(p.TwistRowShown, "no plan");
            var n = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, null, 2, new LevelPlan { Level = 2, Twist = Twist.None });
            p.Fill(n, 0); Assert.IsFalse(p.TwistRowShown, "Twist.None");
        }

        // Slice A review items 2 and 8: the contract note, the Modifiers panel and the Code panel never overlap, with the twist row or without
        [Test]
        public void ThePausePanels_CardModifiersAndCode_NeverOverlap()
        {
            foreach (var kind in new[] { StepKind.Uplink, StepKind.Convoy })
            {
                p.Fill(With(Contract.FullCombo), 0, false, null, kind);
                Rect card = Box(p.Card), mods = Box(p.Modifiers), code = Box(p.CodePanel);
                Assert.Greater(card.yMin - mods.yMax, 5f, kind + ": a gap between the note and Modifiers");
                Assert.Greater(mods.yMin - code.yMax, 5f, kind + ": a gap between Modifiers and Code");
                Assert.IsFalse(card.Overlaps(mods) || mods.Overlaps(code) || card.Overlaps(code), kind.ToString());
            }
            p.Fill(With(Contract.FullCombo), 0, false, null, StepKind.Convoy);
            Assert.AreEqual(PauseScreen.ModRow1, p.Modifiers.sizeDelta.y, "one row tall without the twist");
        }

        static Rect Box(RectTransform t) { var c = t.anchoredPosition; var z = t.sizeDelta; return new Rect(c.x - z.x * t.pivot.x, c.y - z.y * t.pivot.y, z.x, z.y); }

        [Test]
        public void ThePause_SaysDoneOnceTheContractIsPaid()
        {
            var r = With(Contract.FullCombo); r.ContractDone = true; r.Stats.At(0, 1).ScrapContract = 17;
            p.Fill(r, 0);
            Assert.AreEqual("DONE", p.ContractStatus.text);
            StringAssert.Contains("Paid: +17", p.Reward.text);
        }

        [Test]
        public void APilotWhoWasDownWhenItPaid_IsNotToldPaid()
        {
            var r = new Raid(HlTune.Seed, 2, false, HlTune.Seed, HlTune.MechSpeed, null, 1, new LevelPlan { Level = 1, Contract = Contract.FullCombo });
            r.ContractDone = true; r.Stats.At(0, 1).ScrapContract = 15; r.Mechs[1].Dead = true;
            p.Fill(r, 1, true);
            StringAssert.DoesNotContain("Paid", p.Reward.text);
        }

        [Test]
        public void InNetPlay_ThePauseSaysTheRaidKeepsRunning_UnderALighterDim()
        {
            var r = With(Contract.BringItDown);
            p.Fill(r, 0, true);
            StringAssert.Contains("The mission keeps running", p.NetLine.text);
            Assert.AreEqual(PauseScreen.ShadeNet, p.Shade.color.a, 1e-4f);
            p.Fill(r, 0, false);
            Assert.AreEqual("", p.NetLine.text); Assert.AreEqual(PauseScreen.ShadeSolo, p.Shade.color.a, 1e-4f);
        }

        // GDD-D215 (kr0 2026-11-30): with no condition and no twist the Modifiers panel is hidden, never an empty card
        [Test]
        public void ThePause_HidesTheModifiers_WhenThePlanHasNoConditionAndNoTwist()
        {
            var n = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, null, 2, new LevelPlan { Level = 2, Contract = Contract.FullCombo, Condition = Condition.None, Twist = Twist.None });
            p.Fill(n, 0, false, null, StepKind.Uplink);
            Assert.IsFalse(p.ConditionRowShown); Assert.IsFalse(p.TwistRowShown); Assert.IsFalse(p.ModifiersShown, "no empty panel");
            Assert.AreEqual(LevelPlan.Name(Contract.FullCombo), p.ContractName.text, "the contract stays");
        }

        [Test]
        public void ThePause_ShowsLevelAndCondition_ButNoSeed()
        {
            var r = With(Contract.WreckingCrew, 3);
            p.Fill(r, 0);
            StringAssert.DoesNotContain("ALERT", p.LevelLine.text);
            StringAssert.DoesNotContain("seed", p.LevelLine.text, "canon pause-v1: no seed");
            Assert.IsFalse(p.LevelLine.text.Contains("\n"), "one short line");
        }

        // commit 2b (GDD-D86, built at kr0's word): the contract card is off the HUD; a strip shows at each step
        [Test]
        public void TheRaidHud_HasNoContractCard_AndNoConditionChip_OnlyTheStrip()
        {
            var hud = LoopHud.Create(null, null);
            try
            {
                foreach (var t in hud.GetComponentsInChildren<Transform>(true)) Assert.AreNotEqual("ContractCard", t.name);
                foreach (var t in hud.GetComponentsInChildren<Transform>(true)) Assert.AreNotEqual("ConditionChip", t.name, "GDD-D185 (6): the condition chip is gone from the HUD");
                Assert.IsFalse(hud.ContractStrip.transform.parent.gameObject.activeSelf, "the strip starts hidden");
            }
            finally { Object.DestroyImmediate(hud.gameObject); }
        }

        [Test]
        public void TheContractStrip_IsOffTheRaidHud_ProgressLivesInThePause()
        {
            Assert.IsFalse(LoopHud.ShowContractStrip, "kr0 2026-11-23: the contract is out of the HUD, Esc shows its progress");
        }

        [Test]
        public void TheContractStripText_ShowsAStepAndTheDone_ButNotOtherEvents()
        {
            var plan = new LevelPlan { Contract = Contract.BringItDown };
            StringAssert.Contains("1 of 2", LoopHud.StripText(new HlEvent { Type = HlEv.ContractStep, A = 1, B = 2 }, plan, RulesProfile.Default));
            StringAssert.Contains("DONE", LoopHud.StripText(new HlEvent { Type = HlEv.ContractDone, A = 17 }, plan, RulesProfile.Default));
            Assert.IsNull(LoopHud.StripText(new HlEvent { Type = HlEv.WaveStart, A = 1 }, plan, RulesProfile.Default));
            Assert.IsNull(LoopHud.StripText(new HlEvent { Type = HlEv.ContractStep, A = 1, B = 2 }, null, RulesProfile.Default));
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
