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
    // GDD-D90 "Teaching": the Show tips setting, the garage range
    // chip, the Mk label, the Bandwidth line, the solo note and the splash (which replaced the briefing line). One rule per test.
    public class HardlightTipTests
    {
        [SetUp, TearDown] public void Clean() { TipSettings.ResetAll(); }

        // ---- the setting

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
        public void TheArmRParts_ShowTheirRange_InTheDetailPanel()
        {
            var g = new GameObject("game").AddComponent<HlGame>();
            try
            {
                g.Campaign = new Campaign(CampaignSave.NewCampaign(7)); g.Campaign.Save.Owned.Add(new OwnedPart { Id = "shotgun" });   // GDD-D184 (5): the list shows owned parts only
                var s = GarageScreen.Create(g); s.Refresh();
                // layout A (kr0 2026-11-21): the tile is a picture; the picked part's range sits in the detail panel
                s.Rows.First(b => b.name == "Row shotgun").onClick.Invoke();
                var chip = s.GetComponentsInChildren<Text>(true).First(t => t.name == "DetailRange");
                StringAssert.Contains("30 M", chip.text.ToUpperInvariant());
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
                // 3fcfcd51: the powers panel now gives each power a description row; the standalone Bandwidth line was dropped to make room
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

        // The drop splash replaced the briefing (ASSET-055): the level, the district, the contract and the condition as stickers, and
        // the one-line job (TipText.BriefingLine) under them (reviewer S1, round 2: nothing else told a rookie the objective).
        [Test]
        public void TheSplash_ShowsContractConditionAndTheOneLineJob()
        {
            var g = new GameObject("game").AddComponent<HlGame>();
            try
            {
                g.Campaign = new Campaign(CampaignSave.NewCampaign(7));
                var b = DropSplash.Create(g); b.Show(true);
                var next = g.NextRaidPreview();   // a new save drops into First Light: the splash letters that raid's plan (stale since the op rule)
                Assert.IsTrue(next.HasValue); Assert.AreEqual(1, next.Value.level, "op 1, alert 1"); Assert.AreEqual("OP 1 · FIRST LIGHT · LIBERATION", b.Level.text);
                var p = g.NextRaidPlan() ?? LevelPlan.For(next.Value.seed, next.Value.level);   // GDD-D185: the splash shows the op step's own roll
                Assert.AreEqual(LevelPlan.Name(p.Contract), b.Contract.text);
                Assert.AreEqual(LevelPlan.Name(p.Condition), b.Condition.text);
                Assert.IsTrue(b.GetComponentsInChildren<Text>(true).Any(t => t.text == SplashWords.Liberation), "GDD-D210: First Light's job line is the Liberation's");
                Assert.AreEqual("Splice the relays, hack the Uplink, drop the Juggernaut, hold the zone.", TipText.BriefingLine, "kr0: never \"boss\" on screen");
            }
            finally { Object.DestroyImmediate(g.gameObject); }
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
