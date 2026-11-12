using System.Collections.Generic;
using System.Linq;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Tests
{
    // GDD-D90 "Teaching" (workstream C1 and tips): the staged first-raid cards, the moment tips, the Show tips setting, the garage range
    // chip, the Mk label, the Bandwidth line, the solo note and the briefing line. One rule per test.
    public class HardlightTipTests
    {
        static HlEvent Ev(HlEv t, int a = 0, int b = 0) => new HlEvent { Type = t, A = a, B = b };
        static TipSequence Seq(Loadout l = null, bool enabled = true, bool done = false, ICollection<string> seen = null, System.Action<string> mark = null) =>
            new TipSequence(l ?? Loadout.Starter(), 0, enabled, done, seen, mark);
        static void Feed(TipSequence s, HlEv t, int a = 0, int b = 0) { var e = Ev(t, a, b); s.Feed(e); }
        static void Walk(TipSequence s) { s.Moved(TipSequence.MoveMetres + 1f); Feed(s, HlEv.Dash); }

        [SetUp, TearDown] public void Clean() { TipSettings.ResetAll(); FirstRaidTip.Reset(); }

        // ---- the six first-raid cards

        [Test]
        public void TheFirstCard_IsMoveAndDash_AtDropIn_AndEndsAfterTenMetresAndADash()
        {
            var s = Seq();
            StringAssert.Contains("WASD", s.Current); StringAssert.Contains("SHIFT", s.Current);
            s.Moved(12f); Assert.AreEqual(TipId.Move, s.CurrentId, "walking alone is not enough");
            Feed(s, HlEv.Dash); Assert.IsNull(s.CurrentId);
        }

        [Test]
        public void OnSiegeTreads_TheMoveCardSaysNothingAboutDash_AndNeedsNoDash()
        {
            var l = Loadout.Starter(); l.Fitted[(int)Slot.Legs] = "treads";
            var s = Seq(l);
            StringAssert.DoesNotContain("SHIFT", s.Current);
            s.Moved(11f); Assert.IsNull(s.CurrentId);
        }

        [Test]
        public void TheFireCard_ComesWithTheFirstDroneTell_AndGoesOnTheFirstShot()
        {
            var s = Seq(); Walk(s);
            Feed(s, HlEv.DroneTell); StringAssert.StartsWith("LMB: fire", s.Current);
            Feed(s, HlEv.Shot, 1); Assert.AreEqual(TipId.Fire, s.CurrentId, "a partner's shot is not mine");
            Feed(s, HlEv.Shot, 0); Assert.IsNull(s.CurrentId);
        }

        [Test]
        public void TheHeavyCard_ComesWithTheSecondDrone_AndGoesOnTheRing()
        {
            var s = Seq(); Walk(s);
            Feed(s, HlEv.EnemySpawn, 1, (int)EnemyKind.Drone); Assert.IsNull(s.CurrentId, "one drone: no heavy card yet");
            Feed(s, HlEv.EnemySpawn, 2, (int)EnemyKind.Drone); StringAssert.StartsWith("RMB", s.Current);
            Feed(s, HlEv.RingStart); Assert.IsNull(s.CurrentId);
        }

        [Test]
        public void TheNetsightCard_ComesAtTheFirstClear_AndGoesWhenTheMapOpens()
        {
            var s = Seq(); Walk(s);
            Feed(s, HlEv.WaveCleared, 1); StringAssert.Contains("TAB", s.Current); StringAssert.Contains("cast", s.Current); StringAssert.DoesNotContain("Blackout", s.Current);
            s.NetsightOpened(); Assert.IsNull(s.CurrentId);
        }

        [Test]
        public void ThePodCard_ComesWithTheFirstPodMarker()
        {
            var s = Seq(); Walk(s);
            Feed(s, HlEv.PodMarker); Assert.AreEqual("A pod: get it before they do", s.Current);
            Feed(s, HlEv.PodTaken); Assert.IsNull(s.CurrentId);
        }

        [Test]
        public void TheExtractCard_ComesWhenThePointLights_AndReadsGetToTheExtractionPoint()
        {
            var s = Seq(); Walk(s);
            Feed(s, HlEv.WaveCleared, 4); Assert.IsNull(s.CurrentId, "the wave-4 clear alone says nothing; the point lighting does");
            Feed(s, HlEv.ExtractOpen); Assert.AreEqual("GET TO THE EXTRACTION POINT", s.Current);
        }

        [Test]
        public void TheExtractCard_AtThePoint_ReadsHoldEStartTheBoss()
        {
            var s = Seq(); Walk(s); Feed(s, HlEv.ExtractOpen);
            s.AtPoint(true); Assert.AreEqual("HOLD E · START THE BOSS", s.Current);
            s.AtPoint(false); Assert.AreEqual("GET TO THE EXTRACTION POINT", s.Current);
        }

        [Test]
        public void TheExtractCard_GoesWhenTheBossIsStarted()
        {
            var s = Seq(); Walk(s); Feed(s, HlEv.ExtractOpen);
            Feed(s, HlEv.Activated); Assert.IsNull(s.CurrentId);
        }

        [Test]
        public void TheTipsFollowTheExtractionZone()
        {
            Assert.IsTrue(TipText.ExtractionZone, "workstream D has landed");
            Assert.AreEqual(TipText.ExtractCardZone, TipText.ExtractCard);
        }

        [Test]
        public void TwoCardsNeverShowTogether_TheSecondWaitsForTheFirst()
        {
            var s = Seq();
            Feed(s, HlEv.DroneTell);
            Assert.AreEqual(TipId.Move, s.CurrentId);
            Walk(s); Assert.AreEqual(TipId.Fire, s.CurrentId, "queued, then shown when the first is done");
        }

        [Test]
        public void ACard_GoesAfterEightSeconds_WhenNotDone()
        {
            var s = Seq();
            s.Tick(7.9f); Assert.AreEqual(TipId.Move, s.CurrentId);
            s.Tick(0.2f); Assert.IsNull(s.CurrentId);
            Assert.AreEqual(8f, TipSequence.CardSeconds);
        }

        [Test]
        public void AfterTheFirstExtract_NoCardShows()
        {
            var s = Seq(done: true);
            Assert.IsNull(s.CurrentId);
            Feed(s, HlEv.DroneTell); Feed(s, HlEv.WaveCleared, 1); Feed(s, HlEv.PodMarker);
            Assert.IsNull(s.CurrentId);
        }

        [Test]
        public void HHides_TheCardNow_AndEverythingQueued()
        {
            var s = Seq(); Feed(s, HlEv.DroneTell);
            s.Hide(); Assert.IsNull(s.Current);
            s.Moved(20f); Feed(s, HlEv.Dash); s.Tick(1f); Feed(s, HlEv.PodMarker); Feed(s, HlEv.Overheat);
            Assert.IsNull(s.Current);
        }

        // ---- moment tips

        [Test]
        public void TheOverheatTip_ShowsOnTheFirstOverheat_MarksItSeen_AndNeverAgain()
        {
            var marked = new List<string>(); var seen = new HashSet<string>();
            var s = Seq(done: true, seen: seen, mark: marked.Add);
            Feed(s, HlEv.Overheat);
            Assert.AreEqual("Heat 100: locked 3 s. Ease off the trigger", s.Current);
            Assert.IsEmpty(marked, "not seen until the HUD has drawn it");
            s.ConfirmShown(); s.ConfirmShown();
            CollectionAssert.AreEqual(new[] { "overheat" }, marked);
            s.Tick(TipSequence.MomentSeconds + 0.1f); Assert.IsNull(s.CurrentId);
            Feed(s, HlEv.Overheat); Assert.IsNull(s.CurrentId, "once per raid");
            var next = Seq(done: true, seen: marked);
            Feed(next, HlEv.Overheat); Assert.IsNull(next.CurrentId, "once per device");
        }

        [Test]
        public void AnotherPilotsOverheat_IsNotMine()
        {
            var s = Seq(done: true); Feed(s, HlEv.Overheat, 1);
            Assert.IsNull(s.CurrentId);
        }

        [Test]
        public void EachMomentTip_HasItsEvent()
        {
            var s = Seq(done: true);
            s.EliteSeen(); StringAssert.Contains("Elite", s.Current); s.Tick(7f);
            Feed(s, HlEv.CrateDropped); StringAssert.Contains("crate", s.Current); s.Tick(7f);
            Feed(s, HlEv.EnemySpawn, 9, (int)EnemyKind.Boss); StringAssert.Contains("boss", s.Current.ToLowerInvariant()); s.Tick(7f);
            Feed(s, HlEv.ChooseStart); Assert.IsNull(s.CurrentId, "GDD-D102: the prompt has no Overtime tip");
            s.ZoneChargeStarted(); Assert.AreEqual("Stay in the ring to charge it", s.Current);
        }

        [Test]
        public void TwoMomentTipsNeverShowTogether_TheSecondWaits()
        {
            var s = Seq(done: true);
            Feed(s, HlEv.Overheat); s.EliteSeen();
            Assert.AreEqual(TipId.Overheat, s.CurrentId);
            s.Tick(TipSequence.MomentSeconds + 0.1f); Assert.AreEqual(TipId.Elite, s.CurrentId);
            StringAssert.Contains("may carry", s.Current);
        }

        [Test]
        public void AMomentTip_WaitsBehindAFirstRaidCard()
        {
            var s = Seq();
            Feed(s, HlEv.Overheat);
            Assert.AreEqual(TipId.Move, s.CurrentId, "the card keeps the screen");
            Walk(s); Assert.AreEqual(TipId.Overheat, s.CurrentId);
        }

        [Test]
        public void ACardForSomethingAlreadyDone_IsNeverShown()
        {
            var s = Seq();
            Feed(s, HlEv.Shot, 0);                       // fired before the first drone told
            s.NetsightOpened();                          // opened Tab before the first clear
            Walk(s);
            Feed(s, HlEv.DroneTell); Assert.IsNull(s.CurrentId, "no 'LMB: fire' for a pilot who fired");
            Feed(s, HlEv.WaveCleared, 1); Assert.IsNull(s.CurrentId, "no 'TAB' card for a pilot who opened the map");
            Feed(s, HlEv.PodMarker); Assert.AreEqual(TipId.Pod, s.CurrentId, "the rest still show");
        }

        [Test]
        public void AQueuedCard_ThatTheActionBeatsIsSkippedOnDequeue()
        {
            var s = Seq();
            Feed(s, HlEv.DroneTell);                     // queued behind Move
            Feed(s, HlEv.Shot, 0);                       // fires while Move is up
            Walk(s); Assert.IsNull(s.CurrentId);
        }

        [Test]
        public void TheMoveCardText_IsNotRebuiltEachFrame()
        {
            var s = Seq();
            Assert.AreSame(s.Current, s.Current);
        }

        [Test]
        public void TheEliteTipIsLookedFor_OnlyWhileItCanStillHappen()
        {
            var s = Seq(done: true);
            Assert.IsTrue(s.NeedsElite);
            s.EliteSeen(); Assert.IsFalse(s.NeedsElite);
            Assert.IsFalse(Seq(done: true, seen: new[] { "elite" }).NeedsElite);
            Assert.IsFalse(Seq(done: true, enabled: false).NeedsElite);
        }

        [Test]
        public void ResetSeen_LetsTheTipsOfTheRunningRaidShowAgain()
        {
            var seen = new HashSet<string> { "overheat" };
            var s = Seq(done: true, seen: seen);
            Feed(s, HlEv.Overheat); Assert.IsNull(s.CurrentId);
            s.ResetSeen();
            Feed(s, HlEv.Overheat); Assert.IsNull(s.CurrentId, "this raid already fired it once");
            var s2 = Seq(done: true, seen: seen); s2.ResetSeen();
            Feed(s2, HlEv.Overheat); Assert.IsNotNull(s2.CurrentId);
        }

        [Test]
        public void TipSettings_CountsResets_ForTheRunningHud()
        {
            int n = TipSettings.ResetCount; TipSettings.ResetSeen();
            Assert.AreEqual(n + 1, TipSettings.ResetCount);
        }

        // ---- the setting

        [Test]
        public void WithTipsOff_NoCardAndNoMomentTipShows_AndNothingIsMarkedSeen()
        {
            var marked = new List<string>();
            var s = Seq(enabled: false, mark: marked.Add);
            Feed(s, HlEv.DroneTell); Feed(s, HlEv.Overheat); s.EliteSeen(); s.Tick(1f);
            Assert.IsNull(s.Current); Assert.IsEmpty(marked);
        }

        [Test]
        public void TurningTipsBackOn_ShowsOnlyTheUnseenOnes()
        {
            var s = Seq(done: true, seen: new[] { "overheat" });
            s.Enabled = false; Feed(s, HlEv.Overheat); s.Enabled = true;
            Assert.IsNull(s.CurrentId, "seen before: stays quiet");
            s.EliteSeen(); StringAssert.Contains("Elite", s.Current);
        }

        [Test]
        public void TipSettings_DefaultToOn_SaveTheSwitch_AndKeepASeenSetPerId()
        {
            Assert.IsTrue(TipSettings.Show);
            TipSettings.Show = false; Assert.IsFalse(TipSettings.Show); TipSettings.Show = true;
            Assert.IsFalse(TipSettings.Seen("elite"));
            TipSettings.MarkSeen("elite"); TipSettings.MarkSeen("elite"); TipSettings.MarkSeen("boss");
            Assert.IsTrue(TipSettings.Seen("elite")); Assert.IsTrue(TipSettings.Seen("boss")); Assert.IsFalse(TipSettings.Seen("crate"));
            TipSettings.ResetSeen(); Assert.IsFalse(TipSettings.Seen("elite"));
            Assert.IsTrue(TipSettings.Show, "reset tips leaves the switch alone");
        }

        [Test]
        public void ThePauseRow_SwitchesTips_AndResetsTheSeenOnes()
        {
            var p = PauseScreen.Create(null);
            try
            {
                p.Show(true);
                Assert.AreEqual("SHOW TIPS: ON", p.TipsToggle.GetComponentInChildren<Text>().text);
                p.TipsToggle.onClick.Invoke();
                Assert.IsFalse(TipSettings.Show);
                Assert.AreEqual("SHOW TIPS: OFF", p.TipsToggle.GetComponentInChildren<Text>().text);
                TipSettings.MarkSeen("elite"); p.TipsReset.onClick.Invoke();
                Assert.IsFalse(TipSettings.Seen("elite"));
            }
            finally { Object.DestroyImmediate(p.gameObject); }
        }

        // ---- garage and briefing

        [Test]
        public void TheShotgunChip_Reads30m_AndIsWeakVsDrones_TheMinigunAndRailAreNot()
        {
            var sg = GarageScreen.RangeChip(Parts.Get("shotgun")).Value;
            StringAssert.StartsWith("30 m", sg.text); StringAssert.Contains("weak vs drones", sg.text); Assert.IsTrue(sg.weak);
            Assert.Less(HlTune.ShotgunRange, HlTune.DroneRange);
            Assert.IsFalse(GarageScreen.RangeChip(Parts.Get("minigun")).Value.weak);
            Assert.IsFalse(GarageScreen.RangeChip(Parts.Get("rail")).Value.weak);
            Assert.IsNull(GarageScreen.RangeChip(Parts.Get("pile")), "arm-R cards only");
        }

        [Test]
        public void TheArmRRows_CarryTheirRangeChip()
        {
            var g = new GameObject("game").AddComponent<HlGame>();
            try
            {
                g.Campaign = new Campaign(CampaignSave.NewCampaign(7));
                var s = GarageScreen.Create(g); s.Refresh();
                var row = s.Rows.First(b => b.name == "Row shotgun");
                var chip = row.GetComponentsInChildren<Text>(true).First(t => t.name == "Range");
                StringAssert.Contains("30 m", chip.text);
            }
            finally { Object.DestroyImmediate(g.gameObject); }
        }

        [Test]
        public void TheHandPanel_ShowsMkBesideTheCosts_AndAOneLineSayingWhatBandwidthIs()
        {
            var g = new GameObject("game").AddComponent<HlGame>();
            try
            {
                g.Campaign = new Campaign(CampaignSave.NewCampaign(7));
                var s = GarageScreen.Create(g); s.Refresh(); s.RefreshHand();
                var texts = s.GetComponentsInChildren<Text>(true).Select(t => t.text).ToList();
                Assert.IsTrue(texts.Any(t => t.Contains("Mk II: ") && t.Contains(" > ") && t.Contains("Bandwidth")), "the next Mk beside the cost change");
                Assert.IsTrue(texts.Contains(GarageScreen.BandwidthLine));
            }
            finally { Object.DestroyImmediate(g.gameObject); }
        }

        [Test]
        public void TheSoloContractNote_DoesNotSayBothPilots()
        {
            var g = new GameObject("game").AddComponent<HlGame>();
            try
            {
                g.Campaign = new Campaign(CampaignSave.NewCampaign(7));
                var s = GarageScreen.Create(g); s.Refresh();
                Assert.IsFalse(s.GetComponentsInChildren<Text>(true).Any(t => t.text.Contains("Both pilots")));
            }
            finally { Object.DestroyImmediate(g.gameObject); }
        }

        [Test]
        public void TheBriefing_SaysClearFourWavesStartTheBossHoldTheZone()
        {
            var g = new GameObject("game").AddComponent<HlGame>();
            try
            {
                g.Campaign = new Campaign(CampaignSave.NewCampaign(7));
                var b = BriefingScreen.Create(g); b.Show(true);
                Assert.IsTrue(b.GetComponentsInChildren<Text>(true).Any(t => t.text.Contains("Clear four waves, start the boss at the far point, hold the zone to extract.")));
            }
            finally { Object.DestroyImmediate(g.gameObject); }
        }

        // ---- the cards stop after three raids on the device

        [Test]
        public void TheCards_ShowInRaidsOneToThree_NotInRaidFour()
        {
            for (int n = 1; n <= 3; n++)
            {
                var s = Seq(done: !FirstRaidTip.RaidStarted());
                Assert.AreEqual(TipId.Move, s.CurrentId, "raid " + n + " shows the cards");
            }
            var four = Seq(done: !FirstRaidTip.RaidStarted());
            Assert.IsNull(four.CurrentId, "raid 4 shows no card"); Assert.AreEqual(4, FirstRaidTip.Raids);
        }

        [Test]
        public void ResetTips_BringsTheCardsBack_AfterTheThirdRaid()
        {
            for (int n = 0; n < 4; n++) FirstRaidTip.RaidStarted();
            TipSettings.ResetSeen();
            Assert.AreEqual(0, FirstRaidTip.Raids);
            Assert.IsTrue(FirstRaidTip.RaidStarted(), "raid 1 again shows the cards");
        }

        [Test]
        public void AfterTheFirstExtract_TheCardsStayOff_EvenInRaidOne()
        {
            FirstRaidTip.MarkDone();
            Assert.IsFalse(FirstRaidTip.RaidStarted());
        }

        [Test]
        public void TheStillLabel_HidesWhileHoldingE_ButTheDrainStaysFast()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1, null);
            var m = r.Mechs[0]; m.Combo = 3; m.Still = true; m.ActivateT = 0f;
            Assert.IsTrue(ExtractHud.StillLabel(m), "standing still with a combo: label");
            m.ActivateT = 0.5f;
            Assert.IsTrue(ExtractHud.ComboDrainFast(m), "the bar still drains fast"); Assert.IsFalse(ExtractHud.StillLabel(m), "no label while holding E");
        }
    }
}
