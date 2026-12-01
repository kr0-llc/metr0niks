using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Tests
{
    // The new campaign's opening (GDD-D181): the beats in the save, the garage gate, Dao's gift, the city map's garage node. EditMode, one rule per test.
    public sealed class HardlightOpeningTests
    {
        GameObject root; HlGame g;
        [TearDown] public void Drop() { if (root != null) Object.DestroyImmediate(root); root = null; }

        static bool map0(Campaign c) => !c.OpeningGarageDone;
        static Campaign Opening0() { var s = CampaignSave.NewCampaign(11); s.Opening = 0; return new Campaign(s); }

        [Test] public void ASaveMadeByTheRules_HasPlayedTheOpening_AndAPlayersNewCampaignHasNot()
        {
            Assert.AreEqual(Opening.All, CampaignSave.NewCampaign(3).Opening, "tests, dev and co-op stand-ins skip it");
            var c = Opening0(); Assert.IsFalse(c.OpeningGarageDone);
            Assert.IsTrue(map0(c), "the views gate op 1 (the city map locks every district); Core does not, so a co-op join still moves");
        }

        [Test] public void EquipThenCalibrateEveryPower_OpensTheGarageGate()
        {
            var c = Opening0();
            c.EquipFirstFrame(); Assert.IsTrue(c.OpeningHas(Opening.FrameEquipped)); Assert.IsFalse(c.OpeningGarageDone);
            for (int i = 0; i < Parts.SlotCount; i++) Assert.AreEqual(Parts.Starter[i], c.Save.Fitted[i], "every default part is fitted");
            c.MarkOpening(Opening.CalBit(0)); c.MarkOpening(Opening.CalBit(1)); Assert.IsFalse(c.OpeningGarageDone, "Trace still to calibrate");
            c.MarkOpening(Opening.CalBit(2)); Assert.IsTrue(c.OpeningGarageDone);
            Assert.IsNull(c.StartOp(Ops.FirstLight));
        }

        [Test] public void Dao_Gives30ScrapOnce()
        {
            var c = Opening0(); Assert.AreEqual(0, c.Save.Bank);
            Assert.IsTrue(c.MeetDao()); Assert.AreEqual(Opening.DaoGift, c.Save.Bank);
            Assert.IsFalse(c.MeetDao()); Assert.AreEqual(30, c.Save.Bank, "once a campaign");
        }

        // GDD-D249: CO-OP and a web join link open only once the onboarding is done; nothing a player does skips it
        [Test] public void Coop_IsShut_ForNoCampaign_AFreshOne_AndOneTrainedInTheGarageOnly()
        {
            Assert.IsFalse(HlGame.CoopOpen(null), "no save: NEW CAMPAIGN first");
            var c = Opening0(); Assert.IsFalse(HlGame.CoopOpen(c));
            c.SkipOpening(); c.MarkOpening(Opening.DaoMet); Assert.IsFalse(HlGame.CoopOpen(c), "the garage done, First Light's training not");
            c.MarkOpening(Opening.Trained); Assert.IsTrue(HlGame.CoopOpen(c));
        }

        [Test] public void Resume_ReplaysTheIntro_OnlyWhileDz33sContactNeverClosed()
        {
            var c = Opening0(); Assert.IsTrue(HlGame.ResumePlaysIntro(c), "quit during the contact: CONTINUE plays it again");
            c.MarkOpening(Opening.Intro); Assert.IsFalse(HlGame.ResumePlaysIntro(c), "past it: the garage beats pick up where they were");
            Assert.IsFalse(HlGame.ResumePlaysIntro(new Campaign(CampaignSave.NewCampaign(2))));
        }

        [Test] public void TheTestSkip_EquipsAndCalibrates_ButLeavesDaosGreeting()
        {
            var c = Opening0(); c.SkipOpening();
            Assert.IsTrue(c.OpeningGarageDone); Assert.IsFalse(c.OpeningHas(Opening.DaoMet));
        }

        [Test] public void TheCodeAndTheJsonSave_CarryTheOpening_AndAnOlderSaveCountsAsPlayed()
        {
            var c = Opening0(); c.EquipFirstFrame();
            Assert.IsNull(CampaignCode.Decode(CampaignCode.Encode(c.Save), RulesProfile.Default, out var back));
            Assert.AreEqual(Opening.FrameEquipped, back.Opening);
            var old = CampaignSave.NewCampaign(4); old.Opening = 0; old.Version = 10; old.Migrate();
            Assert.AreEqual(Opening.All, old.Opening);
            var bad = CampaignSave.NewCampaign(4); bad.Opening = 1 << 12; Assert.IsNotNull(bad.Validate(RulesProfile.Default));
        }

        [Test] public void TheCityMap_DuringTheOpening_LocksEveryDistrict_AndOpensOnTheGarage()
        {
            root = new GameObject("game"); g = root.AddComponent<HlGame>(); g.Campaign = Opening0();
            var map = CityMapScreen.Create(g); map.Show(true);
            Assert.IsTrue(map.Opening); Assert.AreEqual(CityMapScreen.Garage, map.Selected);
            for (int id = 1; id <= Ops.Count; id++) Assert.AreEqual(CityMapScreen.NodeState.Locked, map.State(id), "district " + id);
            Assert.AreEqual("GO TO GARAGE", map.StartButton.GetComponentInChildren<Text>().text); Assert.IsTrue(map.StartEnabled);
            Assert.AreEqual(CityMapScreen.GarageName, map.Title.text);
            Assert.IsFalse(map.Select(1), "a locked district picks nothing");
            g.Campaign.SkipOpening(); map.Refresh();
            Assert.IsFalse(map.Opening); Assert.AreEqual(CityMapScreen.NodeState.Open, map.State(1), "the Undercity opens");
            Assert.IsTrue(map.Select(1)); Assert.IsTrue(map.Select(CityMapScreen.Garage), "the garage stays open all campaign");
        }

        [Test] public void ATransmission_TypesItsLine_FinishesOnAClick_ThenClosesAndRunsItsDone()
        {
            root = new GameObject("game"); var t = Transmission.Create(root.transform);
            bool done = false; t.Say(KrewSpeaker.Dz33, "yo?", () => done = true);
            Assert.IsTrue(t.Busy); Assert.AreEqual(KrewSpeaker.Dz33, t.Speaker);
            t.Advance(); Assert.AreEqual("yo?", t.ShownText, "the first click finishes the typing");
            t.Advance(); Assert.IsFalse(t.Busy); Assert.IsTrue(done);
            t.Say(KrewSpeaker.Dao, "one"); t.Say(KrewSpeaker.SpookyJ, "two");
            t.Skip(); Assert.AreEqual(KrewSpeaker.SpookyJ, t.Speaker, "lines queue; Esc skips one");
        }
    }
}
