using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // Garage rework plan, commit 2: the ink pause (the mission note, the modifiers, the save code; contracts gone, GDD-D236). One rule per test.
    public class HardlightPauseTests
    {
        PauseScreen p;
        [SetUp] public void Make() { p = PauseScreen.Create(null); }
        [TearDown] public void Drop() { Object.DestroyImmediate(p.gameObject); }

        static Raid With(int level = 2) =>
            new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, null, level, new LevelPlan { Level = level, Condition = Condition.HeatWave, Twist = Twist.Wave4Elite });

        [Test]
        public void ThePause_HasNoContractNote_ItsMiddleIsTheMissionNote()   // GDD-D236: contracts are gone
        {
            p.Fill(With(), 0);
            foreach (var t in p.GetComponentsInChildren<Transform>(true)) StringAssert.DoesNotContain("Contract", t.name);
            foreach (var t in p.GetComponentsInChildren<UnityEngine.UI.Text>(true)) StringAssert.DoesNotContain("CONTRACT", t.text.ToUpperInvariant());
            Assert.IsNotEmpty(p.LevelLine.text, "the note names where the mission is");
        }

        [Test]
        public void ThePause_ShowsTheConditionAndTheTwist_EachWithItsLine()
        {
            var r = With(3);   // Heat wave, Elite on wave 4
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
            var r = With();
            p.Fill(r, 0, false, null, StepKind.Convoy); Assert.IsFalse(p.TwistRowShown, "Convoy");
            p.Fill(r, 0, false, null, StepKind.Strike); Assert.IsFalse(p.TwistRowShown, "Sabotage");
            p.Fill(r, 0, false, null, StepKind.Uplink); Assert.IsTrue(p.TwistRowShown, "Uplink");
            Assert.AreEqual("Heat wave", p.ConditionName.text, "the condition shows on every kind");
        }

        // Slice A review item 1: the row follows the raid's own spec, not the op stamp (a dev Convoy outside an op hides it too)
        [Test]
        public void ThePause_ReadsTheKindFromTheRaidsOwnSpec()
        {
            var plan = new LevelPlan { Level = 2, Condition = Condition.ScrapStorm, Twist = Twist.Wave4Elite };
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

        // Slice A review items 2 and 8: the mission note, the Modifiers panel and the Code panel never overlap, with the twist row or without
        [Test]
        public void ThePausePanels_CardModifiersAndCode_NeverOverlap()
        {
            foreach (var kind in new[] { StepKind.Uplink, StepKind.Convoy })
            {
                p.Fill(With(), 0, false, null, kind);
                Rect card = Box(p.Card), mods = Box(p.Modifiers), code = Box(p.CodePanel);
                Assert.Greater(card.yMin - mods.yMax, 5f, kind + ": a gap between the note and Modifiers");
                Assert.Greater(mods.yMin - code.yMax, 5f, kind + ": a gap between Modifiers and Code");
                Assert.IsFalse(card.Overlaps(mods) || mods.Overlaps(code) || card.Overlaps(code), kind.ToString());
            }
            p.Fill(With(), 0, false, null, StepKind.Convoy);
            Assert.AreEqual(PauseScreen.ModRow1, p.Modifiers.sizeDelta.y, "one row tall without the twist");
        }

        static Rect Box(RectTransform t) { var c = t.anchoredPosition; var z = t.sizeDelta; return new Rect(c.x - z.x * t.pivot.x, c.y - z.y * t.pivot.y, z.x, z.y); }

        [Test]
        public void InNetPlay_ThePauseSaysTheRaidKeepsRunning_UnderALighterDim()
        {
            var r = With();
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
            var n = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, null, 2, new LevelPlan { Level = 2, Condition = Condition.None, Twist = Twist.None });
            p.Fill(n, 0, false, null, StepKind.Uplink);
            Assert.IsFalse(p.ConditionRowShown); Assert.IsFalse(p.TwistRowShown); Assert.IsFalse(p.ModifiersShown, "no empty panel");
        }

        [Test]
        public void ThePause_ShowsLevelAndCondition_ButNoSeed()
        {
            var r = With(3);
            p.Fill(r, 0);
            StringAssert.DoesNotContain("ALERT", p.LevelLine.text);
            StringAssert.DoesNotContain("seed", p.LevelLine.text, "canon pause-v1: no seed");
            Assert.IsFalse(p.LevelLine.text.Contains("\n"), "one short line");
        }

        // GDD-D236: no contract card or strip on the raid HUD; GDD-D185 (6): no condition chip
        [Test]
        public void TheRaidHud_HasNoContractCardOrStrip_AndNoConditionChip()
        {
            var hud = LoopHud.Create(null, null);
            try
            {
                foreach (var t in hud.GetComponentsInChildren<Transform>(true)) StringAssert.DoesNotContain("Contract", t.name);
                foreach (var t in hud.GetComponentsInChildren<Transform>(true)) Assert.AreNotEqual("ConditionChip", t.name, "GDD-D185 (6): the condition chip is gone from the HUD");
            }
            finally { Object.DestroyImmediate(hud.gameObject); }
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

        // kr0 2026-12-01 (25f8d50f, 93f5bd1f): the host's join code in the pause menu; the F2 reminder is in the menu.
        [Test]
        public void ThePauseMenu_ShowsTheHostsRoomCode_NotSoloAndNotAGuest_AndTheF2Hint()
        {
            Assert.AreEqual("", PauseScreen.RoomLineFor(null), "solo: no room line");
            Assert.AreEqual("F2 · send feedback", Hardlight.Runtime.Loc.T("pz.f2hint"));
            Assert.AreEqual("Room code ABCD 1234", Hardlight.Runtime.Loc.T("pz.roomcode", "ABCD 1234"));
        }
    }
}
