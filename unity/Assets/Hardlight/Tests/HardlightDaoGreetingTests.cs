using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D222 (kr0 2026-11-30, "Simplify Krew and Garage"): Dao greets on the first city map, the garage's button goes TO METR0NIKS. EditMode,
    // one rule per test.
    public sealed class HardlightDaoGreetingTests
    {
        GameObject root; HlGame g;
        [TearDown] public void Drop() { if (root != null) Object.DestroyImmediate(root); root = null; }

        static Campaign WithOpening(int bits) { var s = CampaignSave.NewCampaign(11); s.Opening = bits; return new Campaign(s); }
        HlGame Game(Campaign c) { root = new GameObject("game"); g = root.AddComponent<HlGame>(); g.Campaign = c; return g; }

        [Test] public void DaosLine_IsKr0sExactWords()
        {
            Assert.AreEqual("This is the city map, where we plan our operations against the oppress1ve State.", HlGame.OpeningLines.Dao);
        }

        [Test] public void TheGreeting_IsDue_OnTheFirstCityMap_AfterDz33sContact_BeforeAnyGarageVisit()
        {
            Assert.IsTrue(HlGame.DaoGreetDue(true, false, Opening.Intro, false, false), "contact done, nothing else: the first city map");
            Assert.IsFalse(HlGame.DaoGreetDue(true, false, 0, true, false), "not while Dz33's contact runs");
            Assert.IsFalse(HlGame.DaoGreetDue(false, false, Opening.Intro, false, false), "only on the city map");
        }

        [Test] public void TheGreeting_IsDue_AfterATabSkipToo()
        {
            Assert.IsTrue(HlGame.DaoGreetDue(true, false, Opening.SkipBits, false, false));
        }

        [Test] public void TheGreeting_NeverPlaysInCoop()
        {
            Assert.IsFalse(HlGame.DaoGreetDue(true, true, Opening.Intro, false, false));
        }

        [Test] public void TheGreeting_NeverReplays_OnContinue_OnceDaoHasMetThePilot()
        {
            Assert.IsFalse(HlGame.DaoGreetDue(true, false, Opening.All, false, false), "a continued campaign that met Dao");
            Assert.IsFalse(HlGame.DaoGreetDue(true, false, Opening.Intro | Opening.DaoMet, false, false));
        }

        [Test] public void TheGreeting_WaitsForAnotherTransmissionToClose()
        {
            Assert.IsFalse(HlGame.DaoGreetDue(true, false, Opening.Intro, false, true));
        }

        [Test] public void TheGreeting_SaysTheLineOnce_AndGivesNoScrap()
        {
            var game = Game(WithOpening(Opening.Intro));
            Assert.IsTrue(game.TryGreetDao(true));
            Assert.AreEqual(KrewSpeaker.Dao, game.Transmission.Speaker);
            game.Transmission.Advance(); Assert.AreEqual(HlGame.OpeningLines.Dao, game.Transmission.ShownText, "the exact line");
            Assert.IsFalse(game.TryGreetDao(true), "not twice while it is up");
            game.Transmission.Advance();
            Assert.IsFalse(game.Transmission.Busy);
            Assert.AreEqual(0, game.Campaign.Save.Bank, "kr0 2026-11-30: no scrap with the greeting");
            Assert.IsTrue(game.Campaign.OpeningHas(Opening.DaoMet));
            Assert.IsFalse(game.TryGreetDao(true), "once a campaign");
            game.ReplayDao(); game.Transmission.Skip();
            Assert.AreEqual(0, game.Campaign.Save.Bank, "a replay from his feed pays nothing");
        }

        [Test] public void DaosFeed_HidesInCoop()
        {
            root = new GameObject("feed root", typeof(RectTransform));
            bool solo = false; int replays = 0;
            var feed = DaoFeed.Build((RectTransform)root.transform, () => solo, () => replays++);
            Assert.IsFalse(feed.Shown, "co-op: hidden"); feed.Press(); Assert.AreEqual(0, replays, "and a click does nothing");
            solo = true; feed.Apply();
            Assert.IsTrue(feed.Shown); feed.Press(); Assert.AreEqual(1, replays);
        }

        [Test] public void ToMetr0niks_OpensTheCityMap_WithAndWithoutAnOpInProgress()
        {
            var c = WithOpening(Opening.All);
            Assert.IsTrue(GarageScreen.OpensMap(c), "no op in progress");
            Assert.IsNull(c.StartOp(Ops.FirstLight, 7)); Assert.IsTrue(c.Progress.InOp);
            Assert.IsTrue(GarageScreen.OpensMap(c), "an op in progress: START or RESUME is on the map");
        }
    }
}
