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

        [Test] public void TheGreeting_IsDue_OnTheFirstToMetr0niksMap_AfterTheGarageBeats()
        {
            Assert.IsFalse(HlGame.DaoGreetDue(true, false, Opening.Intro, false, false), "the opening's cinematic map: no Dao yet (kr0 2026-12-01)");
            Assert.IsTrue(HlGame.DaoGreetDue(true, false, Opening.SkipBits, false, false), "garage beats done: the first map from TO METR0NIKS");
            Assert.IsFalse(HlGame.DaoGreetDue(true, false, Opening.SkipBits, true, false), "not while Dz33's contact runs");
            Assert.IsFalse(HlGame.DaoGreetDue(false, false, Opening.SkipBits, false, false), "only on the city map");
        }

        [Test] public void TheGreeting_IsDue_AfterATabSkipToo()
        {
            Assert.IsTrue(HlGame.DaoGreetDue(true, false, Opening.SkipBits, false, false));
        }

        [Test] public void TheGreeting_NeverPlaysInCoop()
        {
            Assert.IsFalse(HlGame.DaoGreetDue(true, true, Opening.SkipBits, false, false));
        }

        [Test] public void TheGreeting_NeverReplays_OnContinue_OnceDaoHasMetThePilot()
        {
            Assert.IsFalse(HlGame.DaoGreetDue(true, false, Opening.All, false, false), "a continued campaign that met Dao");
            Assert.IsFalse(HlGame.DaoGreetDue(true, false, Opening.SkipBits | Opening.DaoMet, false, false));
        }

        [Test] public void TheGreeting_WaitsForAnotherTransmissionToClose()
        {
            Assert.IsFalse(HlGame.DaoGreetDue(true, false, Opening.SkipBits, false, true));
        }

        [Test] public void TheGreeting_SaysTheLineOnce_AndGivesNoScrap()
        {
            var game = Game(WithOpening(Opening.SkipBits));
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

        // ---- GDD-D231: briefings from his feed

        static DaoLines FileLines() { var l = DaoMapLines.Load(); Assert.IsNotNull(l, "Resources/Text/dao-map.json loads"); return l; }
        static System.Collections.Generic.IEnumerable<string> AllLines(DaoLines l) { foreach (var k in l.Keys) foreach (var x in l.Get(k)) yield return x; foreach (var j in l.Jokes) yield return j; }

        [Test] public void TheLineFile_GivesEverySelectableCard_ThreeUsefulLines()
        {
            var l = FileLines();
            var cards = new System.Collections.Generic.List<string[]> { new[] { "garage" } };
            for (int id = 1; id <= Ops.Count; id++)
            {
                cards.Add(DaoBriefing.KeysFor(new CityMapState { Phase = MapPhase.Orbit, District = id }));
                for (int i = 0; i < Ops.Get(id).Route.Length; i++)
                    if (Ops.Get(id).Route[i] != StepKind.Hold) cards.Add(DaoBriefing.KeysFor(new CityMapState { Phase = MapPhase.District, District = id, Viewed = i }));
            }
            foreach (var keys in cards) Assert.GreaterOrEqual(DaoBriefing.Useful(l, keys).Count, 3, string.Join(",", keys));
        }

        [Test] public void TheLineFile_HasFiveJokesOrMore()
        {
            Assert.GreaterOrEqual(FileLines().Jokes.Length, 5);
        }

        [Test] public void NoUplinkLine_SaysWave()   // GDD-D228: waves are the Liberation's only
        {
            var l = FileLines();
            foreach (var k in new[] { "uplink", "uplink.1", "uplink.2" }) foreach (var x in l.Get(k)) StringAssert.DoesNotContain("wave", x.ToLowerInvariant(), k);
        }

        [Test] public void NoDaoMapLine_SaysAlertOrCrackdown()   // GDD-D191, D234
        {
            foreach (var x in AllLines(FileLines())) { var t = x.ToLowerInvariant(); StringAssert.DoesNotContain("alert", t); StringAssert.DoesNotContain("crackdown", t); }
        }

        [Test] public void EveryDaoMapLine_FitsTwoLinesOfTheTransmission()
        {
            foreach (var x in AllLines(FileLines())) Assert.LessOrEqual(Transmission.StripDraft(x).Length, 100, x);
        }

        [Test] public void AClickOnTheFeed_BriefsAsDao_AndPaysNothing()
        {
            var game = Game(WithOpening(Opening.All));
            var line = game.DaoBrief(0f);
            Assert.IsNotNull(line); Assert.AreEqual(KrewSpeaker.Dao, game.Transmission.Speaker);
            Assert.AreEqual(Transmission.StripDraft(line), Strip(game));
            Assert.AreEqual(0, game.Campaign.Save.Bank);
        }

        static string Strip(HlGame game) { game.Transmission.Advance(); var t = game.Transmission.ShownText; game.Transmission.Advance(); return t; }

        [Test] public void TheFourthQuickClick_IsAJoke()
        {
            var game = Game(WithOpening(Opening.All)); var jokes = FileLines().Jokes;
            for (int i = 0; i < 3; i++) { var x = game.DaoBrief(i * 4f); CollectionAssert.DoesNotContain(jokes, x, "click " + (i + 1)); game.Transmission.Skip(); }
            CollectionAssert.Contains(jokes, game.DaoBrief(15f));
        }

        [Test] public void AClick_WhileATransmissionIsUp_SaysNothing()
        {
            var game = Game(WithOpening(Opening.SkipBits));
            Assert.IsTrue(game.TryGreetDao(true));
            Assert.IsNull(game.DaoBrief(0f));
            Assert.AreEqual(HlGame.OpeningLines.Dao, Strip(game), "the greeting is the line up, untouched");
        }

        [Test] public void AClick_BeforeTheGreeting_LeavesTheGreetingDue()
        {
            var game = Game(WithOpening(Opening.SkipBits));
            game.DaoBrief(0f); game.Transmission.Skip();
            Assert.IsFalse(game.Campaign.OpeningHas(Opening.DaoMet), "only the greeting marks Dao met");
            Assert.IsTrue(game.TryGreetDao(true));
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
