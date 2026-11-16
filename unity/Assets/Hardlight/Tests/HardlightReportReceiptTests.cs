using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hardlight.Tests
{
    // UI S4 (BOARD plan 2026-11-16, kr0's 11-16 canon ASSET-061): the report is a receipt (extracted, climb complete) or the destroyed card
    // (a death). One rule per test.
    public class HardlightReportReceiptTests
    {
        HlGame g;

        [SetUp] public void Make() { g = new GameObject("game").AddComponent<HlGame>(); g.Campaign = new Campaign(CampaignSave.NewCampaign(7)); g.Campaign.Save.Level = 2; }
        [TearDown] public void Drop() { Object.DestroyImmediate(g.gameObject); }

        static Raid MakeRaid(int players = 1, int level = 2) =>
            new Raid(HlTune.Seed, players, false, HlTune.Seed, HlTune.MechSpeed, null, level, new LevelPlan { Level = level, Contract = Contract.BringItDown, Condition = Condition.HeatWave, Twist = Twist.Wave4Elite });

        static ReportScreen.Snap Snap(int kills = 24, int scrapKills = 31, int spans = 0, int scrapSpans = 0, bool done = false, int pay = 0, int revives = 0, int spent = 0)
            => new ReportScreen.Snap
            {
                Total = new WaveStats { KillsWalker = kills, ScrapKills = scrapKills, Spans = spans, ScrapCollapse = scrapSpans, ScrapContract = pay, Revives = revives, ReviveSpent = spent },
                ContractDone = done, ContractName = "Bring it down", Wave = 4, Carried = scrapKills + scrapSpans + pay - spent,
            };

        static void SetSnap(HlGame g, ReportScreen.Snap s) => typeof(HlGame).GetProperty("LastReport").SetValue(g, s);

        ReportScreen Open(ReportScreen.Snap s, bool died = false, bool climbComplete = false, int bankBefore = 100, int bankAfter = 139)
        {
            g.LastWasDeath = died; g.LastClimbComplete = climbComplete; g.BankBefore = bankBefore; g.Campaign.Save.Bank = bankAfter; g.LevelBefore = 3; g.LevelAfter = 1;
            SetSnap(g, s);
            var rep = ReportScreen.Create(g); rep.Show(true); rep.Open(MakeRaid());
            return rep;
        }

        static IEnumerable<Text> Texts(Component c) => c.GetComponentsInChildren<Text>(true);

        [Test]
        public void Receipt_LinesSumToBanked()
        {
            var s = Snap(kills: 24, scrapKills: 31, spans: 2, scrapSpans: 6, done: true, pay: 18);
            var r = ReportScreen.Receipt(s, 55, 19, 0);
            Assert.AreEqual(55, ReportScreen.Sum(r)); Assert.AreEqual(55, r.Total);
            // the co-op guest slot: slot 1's own numbers, revives paid out of its pocket
            var raid = MakeRaid(2);
            var w = raid.Stats.At(1, 1); w.KillsWalker = 5; w.ScrapKills = 20; w.ScrapContract = 12; w.Revives = 1; w.ReviveSpent = 8;
            raid.ContractDone = true;
            var guest = ReportScreen.Snapshot(raid, 1);
            var gr = ReportScreen.Receipt(guest, 24, 0, 0);
            Assert.AreEqual(24, ReportScreen.Sum(gr), "20 + 12 - 8");
            StringAssert.Contains("×5", gr.Lines[0].Label);
        }

        [Test]
        public void Receipt_ContractLine_PaidOrFailed()
        {
            Assert.AreEqual("+18", ReportScreen.Receipt(Snap(done: true, pay: 18), 49, 0, 0).Lines.Single(l => l.Label.StartsWith("Contract")).Value);
            var failed = ReportScreen.Receipt(Snap(done: false), 31, 0, 0).Lines.Single(l => l.Label.StartsWith("Contract"));
            Assert.AreEqual(PlayerWords.Failed, failed.Value); Assert.AreEqual(0, failed.Signed);
            Assert.AreEqual("Contract: Bring it down", failed.Label);
            var none = Snap(); none.ContractName = null;
            Assert.IsFalse(ReportScreen.Receipt(none, 31, 0, 0).Lines.Any(l => l.Label.StartsWith("Contract")), "no contract, no line");
        }

        [Test]
        public void Receipt_FloorLine_LostNotSubtracted()
        {
            var r = ReportScreen.Receipt(Snap(), 31, 19, 0);
            var floor = r.Lines.Single(l => l.Label == PlayerWords.FloorLine);
            Assert.AreEqual("19 LOST", floor.Value); Assert.IsFalse(floor.Summed);
            Assert.AreEqual(31, ReportScreen.Sum(r), "the floor cubes were never carried: BANKED is not cut by them");
            Assert.IsFalse(ReportScreen.Receipt(Snap(), 31, 0, 0).Lines.Any(l => l.Label == PlayerWords.FloorLine));
        }

        [Test]
        public void Receipt_RevivesLine_OnlyWhenPaid()
        {
            Assert.IsFalse(ReportScreen.Receipt(Snap(), 31, 0, 0).Lines.Any(l => l.Label.StartsWith("Revive")), "solo, or nobody paid: no line");
            var paid = ReportScreen.Receipt(Snap(revives: 2, spent: 16), 15, 0, 0).Lines.Single(l => l.Label.StartsWith("Revive"));
            Assert.AreEqual("−16", paid.Value); Assert.AreEqual(-16, paid.Signed);
            StringAssert.Contains("×2", paid.Label);
        }

        [Test]
        public void Receipt_CrateLine_OnlyWithCrate()
        {
            Assert.IsFalse(ReportScreen.Receipt(Snap(), 31, 0, 0).Lines.Any(l => l.Label.StartsWith("Salvage")));
            var line = ReportScreen.Receipt(Snap(), 31, 0, SalvageRules.PartItem("rail")).Lines.Single(l => l.Label.StartsWith("Salvage"));
            Assert.AreEqual("Salvage crate: Rail rifle", line.Label); Assert.AreEqual(PlayerWords.Kept, line.Value); Assert.IsFalse(line.Summed);
        }

        [Test]
        public void Receipt_AtMostSixLines_OneTotal()
        {
            var all = ReportScreen.Receipt(Snap(spans: 1, scrapSpans: 3, done: true, pay: 18, revives: 1, spent: 8), 44, 5, SalvageRules.PartItem("rail"));
            Assert.LessOrEqual(all.Lines.Count, ReportScreen.MaxLines); Assert.AreEqual(6, ReportScreen.MaxLines);
            var rep = Open(Snap(spans: 1, scrapSpans: 3, done: true, pay: 18, revives: 1, spent: 8));
            Assert.LessOrEqual(rep.Shown.Count, 6);
            Assert.AreEqual(1, Texts(rep).Count(t => t.text == PlayerWords.Banked && t.gameObject.activeInHierarchy), "one total");
            Assert.AreEqual(1, rep.GetComponentsInChildren<Button>(true).Count(b => b.gameObject.activeInHierarchy && b.name == PlayerWords.BackToGarage), "one way on");
        }

        [Test]
        public void Receipt_SaveCodeCopies()
        {
            var rep = Open(Snap());
            Assert.IsTrue(rep.SaveCode.gameObject.activeInHierarchy);
            HlGame.LastCopied = null;
            rep.SaveCode.onClick.Invoke();
            Assert.IsNotNull(g.ResumeCode()); Assert.AreEqual(g.ResumeCode(), HlGame.LastCopied);
        }

        internal static readonly Regex ChopShop = new Regex(@"(?i)chop\s*shop");

        [Test]
        public void Receipt_NoChopShop()
        {
            Assert.IsTrue(ChopShop.IsMatch("KREW CHOP SHOP · UNDER THE VIADUCT"), "self-test: the scan sees the retired name");
            Assert.IsFalse(ChopShop.IsMatch(PlayerWords.ReceiptFrom));
            var lit = new Regex("\"((?:[^\"\\\\]|\\\\.)*)\"");
            var bad = new List<string>();
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "Hardlight", "Runtime"), "*.cs", SearchOption.AllDirectories))
                foreach (var line in File.ReadAllLines(f))
                    foreach (Match m in lit.Matches(HardlightBandwidthGainTests.StripComment(line)))
                        if (ChopShop.IsMatch(m.Groups[1].Value)) bad.Add(Path.GetFileName(f) + ": " + m.Groups[1].Value);
            Assert.IsEmpty(bad, "LORE-D7: the garage, never Chop Shop\n" + string.Join("\n", bad));
            var rep = Open(Snap());
            Assert.IsTrue(Texts(rep).Any(t => t.text == PlayerWords.ReceiptFrom));
        }

        [Test]
        public void Destroyed_LostKeptReached_FromSnapshot()
        {
            var s = Snap(scrapKills: 62); s.Wave = 4;
            var d = ReportScreen.DestroyedLines(s, 3, s.Wave, 142, 1);
            Assert.AreEqual("<b>LOST:</b> 62 raid scrap · the climb goes back to level 1", d.lost);
            Assert.AreEqual("<b>KEPT:</b> every part you owned, every upgrade and unlock, 142 banked scrap", d.kept, "NC-4");
            Assert.AreEqual("YOU REACHED LEVEL 3 · WAVE 4", d.reached);
            s.CrateItem = SalvageRules.PartItem("rail");
            Assert.AreEqual("<b>LOST:</b> 62 raid scrap and the salvage crate's Rail rifle · the climb goes back to level 1", ReportScreen.DestroyedLines(s, 3, 4, 142).lost, "NC-4: the crate item named on the LOST line");
            // from a real raid's end snapshot
            var raid = MakeRaid(); raid.Mechs[0].Scrap = 40; raid.Wave = 2;
            var snap = ReportScreen.Snapshot(raid, 0);
            Assert.AreEqual(40, snap.Carried); Assert.AreEqual(2, snap.Wave);
        }

        [Test]
        public void Destroyed_NoCountUp_NoCode_NewClimbToGarage()
        {
            var rep = Open(Snap(scrapKills: 62), died: true, bankBefore: 142, bankAfter: 142);
            Assert.IsFalse(rep.ShowsReceipt); Assert.IsTrue(rep.DestroyedCard.gameObject.activeInHierarchy);
            Assert.AreEqual(142, rep.ShownBank, "no count-up");
            Assert.IsFalse(rep.SaveCode.gameObject.activeInHierarchy, "no code button");
            Assert.IsTrue(Texts(rep).Any(t => t.text == PlayerWords.MechDestroyed && t.gameObject.activeInHierarchy));
            Assert.AreEqual(Hardlight.Runtime.Feel.HlPalette.GovRed, rep.DestroyedStamp.GetComponent<Image>().color, "the stamp is State red (kr0's default)");
            Assert.AreSame(rep.NewClimbButton.gameObject, rep.Default);
            bool went = false; rep.Leave = () => went = true;
            rep.NewClimbButton.onClick.Invoke();
            Assert.IsTrue(went, "NEW CLIMB goes to the garage");
        }

        [Test]
        public void ClimbComplete_IsAReceipt()
        {
            var rep = Open(Snap(), climbComplete: true);
            Assert.IsTrue(rep.ShowsReceipt); Assert.IsFalse(rep.DestroyedCard.gameObject.activeInHierarchy);
            Assert.IsTrue(Texts(rep).Any(t => t.text == PlayerWords.ClimbComplete && t.gameObject.activeInHierarchy));
            Assert.IsTrue(rep.StampBox.gameObject.activeInHierarchy); Assert.AreEqual(PlayerWords.Paid, rep.Stamp.text);
        }

        [Test]
        public void Report_PartnerLineInCoop()
        {
            var raid = MakeRaid(2); raid.Mechs[0].Scrap = 40; raid.State = RaidState.Extracted;
            var snap = ReportScreen.Snapshot(raid, 1);
            var rep = Open(snap);
            StringAssert.Contains("made it out", rep.Partner.text); StringAssert.Contains("40 scrap", rep.Partner.text);
            var solo = Open(ReportScreen.Snapshot(MakeRaid(1), 0));
            Assert.AreEqual("", solo.Partner.text, "solo: no partner line");
        }

        [Test]
        public void Report_Text22px()
        {
            foreach (bool died in new[] { false, true })
            {
                var rep = Open(Snap(spans: 1, scrapSpans: 3, done: true, pay: 18), died);
                foreach (var t in Texts(rep)) Assert.GreaterOrEqual(t.fontSize, 22, $"{t.transform.parent.name}/{t.name} '{t.text}'");
            }
        }
    }
}
