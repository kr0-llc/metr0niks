using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Tests
{
    // GDD-D223 (kr0 2026-11-30): the first Undercity take rolls short credits, then a card that invites the pilot on and asks for feedback.
    // EditMode, one rule per test.
    public sealed class HardlightCreditsTests
    {
        GameObject root; HlGame g;
        [TearDown] public void Drop() { if (root != null) Object.DestroyImmediate(root); root = null; CreditsScreen.TakeDue(null); }

        HlGame Game(Campaign c) { root = new GameObject("game"); g = root.AddComponent<HlGame>(); g.Campaign = c; return g; }

        // A campaign standing on op 1's own step, and the stamp of the raid it is playing.
        static Campaign OnOp1(out OpStamp s)
        {
            var c = new Campaign(CampaignSave.NewCampaign(11));
            Assert.IsNull(c.StartOp(Ops.FirstLight, 7));
            s = new OpStamp { OpId = Ops.FirstLight, Step = c.Progress.Step, Kind = c.CurrentStep.Value };
            Assert.IsTrue(OpFlow.OwnStep(c, s));
            return c;
        }

        [Test] public void TheRule_RollsOnlyOnTheFirstOwnSoloTakeOfOp1()
        {
            Assert.IsTrue(CreditsScreen.DueAfter(Ops.FirstLight, false, true, true, false, false));
            Assert.IsFalse(CreditsScreen.DueAfter(Ops.FirstLight, true, true, true, false, false), "already taken: never again");
            Assert.IsFalse(CreditsScreen.DueAfter(Ops.FirstLight, false, false, true, false, false), "not taken by this raid");
        }

        [Test] public void TheRule_NeverOnASweep() { Assert.IsFalse(CreditsScreen.DueAfter(Ops.FirstLight, false, true, true, false, true)); }

        [Test] public void TheRule_NeverInCoopOrForAGuestsStep()
        {
            Assert.IsFalse(CreditsScreen.DueAfter(Ops.FirstLight, false, true, true, true, false), "co-op");
            Assert.IsFalse(CreditsScreen.DueAfter(Ops.FirstLight, false, true, false, false, false), "not the pilot's own step");
        }

        [Test] public void TheRule_NeverForOp2() { Assert.IsFalse(CreditsScreen.DueAfter(Ops.FirstLight + 1, false, true, true, false, false)); }

        [Test] public void AnArmedExtract_ThatTakesOp1_IsDueOnce()
        {
            var c = OnOp1(out var s); var game = Game(c);
            CreditsScreen.Arm(game, c, s, false);
            c.Progress.Take(Ops.FirstLight);
            Assert.IsTrue(CreditsScreen.TakeDue(game));
            Assert.IsFalse(CreditsScreen.TakeDue(game), "once");
        }

        [Test] public void AnArmedExtract_ThatDoesNotTakeOp1_IsNotDue()
        {
            var c = OnOp1(out var s); var game = Game(c);
            CreditsScreen.Arm(game, c, s, false);
            Assert.IsFalse(CreditsScreen.TakeDue(game));
        }

        [Test] public void ACoopExtract_NeverArms()
        {
            var c = OnOp1(out var s); var game = Game(c);
            CreditsScreen.Arm(game, c, s, true); c.Progress.Take(Ops.FirstLight);
            Assert.IsFalse(CreditsScreen.TakeDue(game));
        }

        // kr0 2026-12-07: the roll matches the website's credits page (landing/build_about.py): each person under their role, in the page's order
        [Test] public void TheRoll_MatchesTheWebsiteCredits_PeopleUnderTheirRoles()
        {
            var lines = new System.Collections.Generic.List<string>(CreditsScreen.Lines);
            void Under(string head, params string[] names)
            {
                int at = lines.IndexOf("#" + head); Assert.Greater(at, 0, head);
                CollectionAssert.AreEqual(names, lines.GetRange(at + 1, names.Length), head);
            }
            Under("CONCEPT AND PRODUCTION", "kr" + Brand.PinkZero);
            Under("PLAY TESTING, SPANISH LANGUAGE REGIONALIZATION", "mushislove");
            Under("MUSIC AND SFX, INCLUDING FINDER KEEPS", "My Love Mhz");
            Under("3D MODELING AND ANIMATION", "Stumoya");
            Under("LENT THEIR LIKENESS OR PSEUDONYM", "Dz33", "Y-hat", "Spooky Johnson");
            Assert.Less(lines.IndexOf("#CONCEPT AND PRODUCTION"), lines.IndexOf("#PLAY TESTING, SPANISH LANGUAGE REGIONALIZATION"));
            Assert.Less(lines.IndexOf("#3D MODELING AND ANIMATION"), lines.IndexOf("#LENT THEIR LIKENESS OR PSEUDONYM"));
            Assert.Less(lines.IndexOf("#LENT THEIR LIKENESS OR PSEUDONYM"), lines.IndexOf("#UNITY ASSETS"));
            Assert.Less(lines.IndexOf("#UNITY ASSETS"), lines.IndexOf("#FONTS"));
            Assert.AreEqual("#THANK YOU FOR PLAYING", lines[lines.Count - 1]);
        }

        [Test] public void TheRoll_TakesAbout40Seconds_AndRisesThroughTheScreen()
        {
            Assert.AreEqual(40f, CreditsScreen.RollTime, 2f);
            Assert.Less((1080f + CreditsScreen.RollHeight) / CreditsScreen.RollTime, 140f, "about the old scroll speed");
            Assert.Less(CreditsScreen.RollY(0f) + CreditsScreen.RollHeight / 2f, -539f, "starts under the foot");
            Assert.Greater(CreditsScreen.RollY(CreditsScreen.RollTime) - CreditsScreen.RollHeight / 2f, 539f, "ends above the top");
        }

        [Test] public void TheRollEnd_LandsOnTheCard_WithTheContinuePrompt()
        {
            var s = CreditsScreen.Roll(Game(new Campaign(CampaignSave.NewCampaign(11))));
            Assert.IsFalse(s.OnCard); Assert.IsFalse(s.Card.gameObject.activeSelf);
            Assert.IsTrue(CreditsScreen.Up(g), "HlGame's Esc leaves the map alone");
            s.Finish();
            Assert.IsTrue(s.OnCard); Assert.IsTrue(s.Card.gameObject.activeSelf); Assert.IsFalse(s.Scroll.gameObject.activeSelf);
            var words = new System.Collections.Generic.List<string>(); foreach (var t in s.Card.GetComponentsInChildren<Text>(true)) words.Add(t.text);
            CollectionAssert.Contains(words, CreditsScreen.ContinuePrompt); CollectionAssert.Contains(words, CreditsScreen.TakenHead); CollectionAssert.Contains(words, CreditsScreen.FeedbackAsk);
            StringAssert.Contains("?", CreditsScreen.FeedbackAsk);
        }

        // kr0 report 7f3a5738: no skipping the credits, a solid dark ground, the continue prompt is the only way out
        [Test] public void TheRoll_CannotBeSkipped_NorLeftEarly_AndHasASolidDarkGround()
        {
            var s = CreditsScreen.Roll(Game(new Campaign(CampaignSave.NewCampaign(11))));
            s.PressContinue();
            Assert.IsTrue(s.gameObject.activeSelf, "CONTINUE does nothing while the roll rolls");
            Assert.IsFalse(s.OnCard);
            var dim = s.transform.Find("Credits/Dim").GetComponent<Image>();
            Assert.AreEqual(1f, dim.color.a, "solid");
            Assert.Less(dim.color.r + dim.color.g + dim.color.b, 0.3f, "dark");
            Assert.AreEqual(0, dim.GetComponent<Button>().onClick.GetPersistentEventCount());
            Assert.AreEqual("PRESS ENTER TO CONTINUE", CreditsScreen.ContinuePrompt);
        }

        // kr0 report e698ea92: a click or a hold speeds the roll up; it still ends on the card, never skips it
        [Test] public void AClickOrHold_SpeedsTheRollUp_ButNeverSkipsIt()
        {
            Assert.AreEqual(1f, CreditsScreen.Rate(false, 99f));
            Assert.AreEqual(CreditsScreen.SpeedUp, CreditsScreen.Rate(true, 99f), "held");
            Assert.AreEqual(CreditsScreen.SpeedUp, CreditsScreen.Rate(false, 0.1f), "just clicked");
            Assert.AreEqual(1f, CreditsScreen.Rate(false, CreditsScreen.FastHold + 0.01f), "the click's burst runs out");
            Assert.Greater(CreditsScreen.SpeedUp, 1f);
            var s = CreditsScreen.Roll(Game(new Campaign(CampaignSave.NewCampaign(11))));
            s.Advance(CreditsScreen.RollTime * 0.5f);
            Assert.IsFalse(s.OnCard, "half the roll is still the roll");
            s.Advance(CreditsScreen.RollTime);
            Assert.IsTrue(s.OnCard, "the end of the roll is the card");
            Assert.IsTrue(s.gameObject.activeSelf, "the card waits for CONTINUE");
        }

        [Test] public void Continue_ClosesTheCard_AndSelectsTheFoundryBelt()
        {
            var game = Game(new Campaign(CampaignSave.NewCampaign(11))); game.Campaign.Progress.Take(Ops.FirstLight);
            var map = CityMapScreen.Create(game); map.Show(true);
            map.Select(Ops.FirstLight);
            var s = CreditsScreen.Roll(game); s.Finish(); s.ContinueButton.onClick.Invoke();
            Assert.IsFalse(s.gameObject.activeSelf);
            Assert.AreEqual(Ops.FirstLight + 1, map.Selected, "CONTINUE selects the Foundry Belt");
        }

        [Test] public void Feedback_OpensTheForm()
        {
            var was = CreditsScreen.OpenForm; HlGame opened = null;
            try
            {
                CreditsScreen.OpenForm = x => opened = x;
                var s = CreditsScreen.Roll(Game(new Campaign(CampaignSave.NewCampaign(11)))); s.Finish();
                s.FeedbackButton.onClick.Invoke();
                Assert.AreSame(g, opened);
                Assert.IsTrue(s.gameObject.activeSelf, "the card stays under the form");
            }
            finally { CreditsScreen.OpenForm = was; }
        }

        [Test] public void TheQuestionKey_IsNotSwallowed_TheFeedbackHotkeyStillTakesIt()
        {
            Assert.IsTrue(Metr0niks.Feedback.FeedbackHotkey.Wants('?', false, false, false), "the credits read no ? key: the hotkey opens the form as everywhere");
        }
    }
}
