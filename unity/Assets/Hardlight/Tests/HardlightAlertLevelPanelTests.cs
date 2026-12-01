using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    /// <summary>GDD-D234: the Alert Level panel (top right, the RoR2-style read of the State's per-op clock) and its words. View only: every
    /// test reads a raid and checks what the panel shows; the layout against the scrap count and the objective strip is in
    /// HardlightHudLayoutTests (TheAlertLevelPanel_SitsAboveTheScrapCount_InItsKeepOutBox_ClearOfTheObjectiveStrip).</summary>
    public class HardlightAlertLevelPanelTests
    {
        GameObject go;
        [TearDown] public void Down() { if (go != null) Object.DestroyImmediate(go); }

        AlertLevelPanel Panel()
        {
            go = new GameObject("hud", typeof(RectTransform));
            var scrap = new GameObject("scrap", typeof(RectTransform)); scrap.transform.SetParent(go.transform, false);
            return AlertLevelPanel.Build((RectTransform)scrap.transform, null);
        }
        static Raid StartingAt(int pts) => new Raid(HlTune.Seed, 1, waves: false, rules: RulesProfile.Default.With(q => q.CrackStart = pts));
        static Raid Lib() { var r = new Raid(RaidSpec.Liberation(1), 77, 1); r.Dev.God = true; r.Dev.Freeze = true; return r; }

        [Test]
        public void TheLabel_SaysAlertLevelN_WithNoTop()
        {
            Assert.AreEqual("ALERT LEVEL 0", AlertWords.Label(0));
            Assert.AreEqual("ALERT LEVEL 9", AlertWords.Label(9));
            Assert.AreEqual("ALERT LEVEL 40", AlertWords.Label(40));
        }

        [Test]
        public void TheTimer_SplitsMinutesSeconds_FromTheHundredths()
        {
            Assert.AreEqual("12:34", AlertWords.Timer(754.79f)); Assert.AreEqual(".79", AlertWords.TimerHundredths(754.79f));
            Assert.AreEqual("00:00", AlertWords.Timer(0f)); Assert.AreEqual(".00", AlertWords.TimerHundredths(0f));
            Assert.AreEqual("01:00", AlertWords.Timer(60f)); Assert.AreEqual("100:00", AlertWords.Timer(6000f), "minutes grow, no hours");
        }

        [Test]
        public void TheTimer_IsTheSimsMissionClock_PlusAtMostOneTick()
        {
            var meter = Panel(); var r = StartingAt(0);
            r.Tick = 754 * FixedClock.Hz; meter.Tick(r, 0f);
            Assert.AreEqual("12:34.00", meter.TimerShown);
            meter.Tick(r, 1f);   // a long frame with no sim tick: the view never runs ahead of the sim by more than a tick
            StringAssert.StartsWith("12:34.0", meter.TimerShown);
        }

        // ---- GDD-D234, kr0 2026-12-01 00:05Z: "whole op timer": the banked op time (RulesProfile.OpTicksStart) plus the live raid clock

        [Test]
        public void TheTimer_IsTheBankedOpTime_PlusTheLiveRaidClock()
        {
            var meter = Panel();
            var r = new Raid(HlTune.Seed, 1, waves: false, rules: RulesProfile.Default.With(q => q.OpTicksStart = 600 * FixedClock.Hz));   // 10:00 banked
            r.Tick = 34 * FixedClock.Hz + 30; meter.Tick(r, 0f);   // 00:34.50 into this mission
            Assert.AreEqual("10:34.50", meter.TimerShown, "the op timer, not the mission's own 00:34.50");
            Assert.AreEqual(634.5f, AlertWords.OpClock(r), 1e-3f);
            Assert.Greater(AlertWords.OpClock(r), r.Clock, "past a mission change the panel runs ahead of the raid's own clock");
        }

        [Test]
        public void WithNothingBanked_TheTimerIsTheRaidsOwnClock()   // the first mission of an op, a climb raid
        {
            var r = StartingAt(0); r.Tick = 123;
            Assert.AreEqual(r.Clock, AlertWords.OpClock(r), 1e-6f);
            Assert.AreEqual(0f, AlertWords.OpClock(null));
        }

        [Test]
        public void TheLevelNames_AreKr0sPicks_NotDrafts()   // kr0 2026-12-01 ("sure"): lore slots L1 to L8, levels 0 to 7
        {
            Assert.IsFalse(AlertWords.NamesAreDraft);
            var want = new[] { "SMILE, YOU'RE SAFE", "STAMP PENDING", "FILE FLAGGED", "UNITS DISPATCHED", "CURFEW IN FORCE", "NO APPEALS", "NAMES STRUCK", "KEEP SMILING" };
            for (int n = 0; n < want.Length; n++) Assert.AreEqual(want[n], AlertWords.EnglishName(n), "level " + n);
            Assert.AreEqual("KEEP SMILING", AlertWords.EnglishName(12), "held past level 7");
        }

        [Test]
        public void TheLevelNames_ReadFromTheLanguageTables_EnglishIsTheSource()
        {
            var en = Hardlight.Runtime.Loc.Table(Hardlight.Runtime.Lang.En); var es = Hardlight.Runtime.Loc.Table(Hardlight.Runtime.Lang.Es);
            for (int n = 0; n < AlertWords.NameCount; n++)
            {
                Assert.AreEqual(AlertWords.EnglishName(n), en[AlertWords.Key(n)], "en.json holds kr0's pick for level " + n);
                Assert.IsTrue(es.ContainsKey(AlertWords.Key(n)), "es.json has level " + n);
                Assert.AreNotEqual(AlertWords.EnglishName(n), es[AlertWords.Key(n)], "level " + n + " is translated");
                Assert.LessOrEqual(es[AlertWords.Key(n)].Split(' ').Length, 3, "the Spanish name is at most 3 words too: " + es[AlertWords.Key(n)]);
            }
            Assert.AreEqual(AlertWords.Key(7), AlertWords.Key(40));
        }

        [Test]
        public void TheNameUnderThePointer_IsTheLevels_AndTheLastHoldsPastTheList()
        {
            Assert.AreEqual(8, AlertWords.NameCount);
            for (int n = 0; n < 8; n++) Assert.IsFalse(string.IsNullOrEmpty(AlertWords.LevelName(n)), "level " + n);
            Assert.AreEqual(AlertWords.LevelName(7), AlertWords.LevelName(8)); Assert.AreEqual(AlertWords.LevelName(7), AlertWords.LevelName(40));
            foreach (int pts in new[] { 0, 1500, HlTune.CrackTierAt(12) })
            {
                var meter = Panel(); var r = StartingAt(pts); meter.Tick(r, 0.016f);
                int lvl = HlTune.CrackTierOf(pts);
                Assert.AreEqual(lvl, meter.LevelShown);
                Assert.AreEqual(AlertWords.LevelName(lvl), meter.NameUnderPointer, "level " + lvl);
                Assert.AreEqual(AlertWords.LevelName(lvl + 1), meter.NextName);
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void LoreSlotLnPlusOne_NamesLevelN_AndL8HoldsPastTheList()
        {
            Assert.AreEqual("L1", AlertWords.SlotOf(0), "every op starts at level 0: the YAML's L1");
            Assert.AreEqual("L5", AlertWords.SlotOf(4));
            Assert.AreEqual("L8", AlertWords.SlotOf(7)); Assert.AreEqual("L8", AlertWords.SlotOf(40), "L8 is level 7 and every level past it");
            Assert.AreEqual(8, AlertWords.NameCount, "one name per YAML slot L1 to L8");
        }

        [Test]
        public void TheTitle_ReadsAt4Point5To1_OnTheLevel5RedPlate()
        {
            var hard = CrackdownStrip.HardPlate; hard.a = 1f;
            Assert.GreaterOrEqual(AlertLevelPanel.Contrast(AlertLevelPanel.TitleColour(5), hard), 4.5f);
            Assert.GreaterOrEqual(AlertLevelPanel.Contrast(AlertLevelPanel.TitleColour(12), hard), 4.5f);
            Assert.AreEqual(CrackdownStrip.Red, AlertLevelPanel.TitleColour(4), "State red below level 5");
            var meter = Panel(); meter.Tick(StartingAt(HlTune.CrackTierAt(5)), 0.016f);
            Assert.AreEqual(AlertLevelPanel.TitleColour(5), meter.TitleText.color, "the panel uses it");
        }

        [Test]
        public void TheNames_AreAtMostThreeWords()
        {
            for (int n = 0; n < AlertWords.NameCount; n++) Assert.LessOrEqual(AlertWords.LevelName(n).Split(' ').Length, 3, AlertWords.LevelName(n));
        }

        [Test]
        public void TheBar_IsTheShareToTheNextLevel()
        {
            var meter = Panel(); var r = StartingAt(1500); meter.Tick(r, 0.016f);
            Assert.AreEqual(r.CrackdownTierShare, meter.FillShown, 1e-4f);
            Assert.Greater(meter.FillShown, 0f); Assert.Less(meter.FillShown, 1f);
        }

        [Test]
        public void TheX2Tag_ShowsOnlyWhileTheClockCountsDouble()
        {
            var meter = Panel(); var r = Lib(); meter.Tick(r, 0.016f);
            Assert.IsFalse(r.CrackdownLate); Assert.IsFalse(meter.LateTagShown, "wave 1: single time");
            r.DevLibJump(5); meter.Tick(r, 0.016f);
            Assert.IsTrue(r.CrackdownLate, "self-test"); Assert.IsTrue(meter.LateTagShown, "after wave 4: x2");
            Assert.AreEqual("x2", meter.LateText.text);
        }

        [Test]
        public void ThePanel_HidesWhenTheRaidEnds()
        {
            var meter = Panel(); var r = StartingAt(0); meter.Tick(r, 0.016f);
            Assert.AreEqual(HlTune.CrackdownOn, meter.Visible);
            r.State = RaidState.Lost; meter.Tick(r, 0.016f); Assert.IsFalse(meter.Visible, "lost");
            r.State = RaidState.Extracted; meter.Tick(r, 0.016f); Assert.IsFalse(meter.Visible, "extracted");
            meter.Tick(null, 0.016f); Assert.IsFalse(meter.Visible, "no raid");
        }

        [Test]
        public void ThePanel_KeepsTheColumnWidth_AndReadableText()
        {
            var meter = Panel();
            Assert.AreEqual(CrackdownStrip.W, meter.Root.sizeDelta.x, 1e-3f, "the scrap column's width, so HudKeepOut, PodWatch and MissionHud follow untouched");
            Assert.AreEqual(CrackdownStrip.PlateH, meter.Root.sizeDelta.y, 1e-3f);
            foreach (var t in meter.Root.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                Assert.GreaterOrEqual(t.resizeTextForBestFit ? t.resizeTextMaxSize : t.fontSize, 22, t.name + " " + t.text + ": at least 22 px at 1080");
        }
    }
}
