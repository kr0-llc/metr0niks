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

        ReportScreen Open(ReportScreen.Snap s, bool died = false, bool climbComplete = false, int bankBefore = 100, int bankAfter = 131)   // the default Snap carries 31
        {
            g.LastWasDeath = died; g.LastClimbComplete = climbComplete; g.BankBefore = bankBefore; g.Campaign.Save.Bank = bankAfter; g.LevelBefore = 3; g.LevelAfter = 1;
            SetSnap(g, s);
            var rep = ReportScreen.Create(g); rep.Show(true); rep.Open(MakeRaid());
            return rep;
        }

        static IEnumerable<Text> Texts(Component c) => c.GetComponentsInChildren<Text>(true);

        // Review M2: the rule end to end, through the Sim's own scrap paths (the cube pickup, the contract pay, the revive), for both co-op slots;
        // then the bank (Campaign.Advance) and what BANKED prints on screen.
        [Test]
        public void Receipt_LinesSumToBanked()
        {
            var plan = new LevelPlan { Level = 2, Contract = Contract.FullCombo, Condition = Condition.HeatWave, Twist = Twist.Wave4Elite };
            var r = new Raid(HlTune.Seed, 2, false, HlTune.Seed, HlTune.MechSpeed, null, 2, plan, RaidFixtures.ReviveOn);   // GDD-D152: the revive rule path, on
            r.Enemies.Clear();
            var a = r.Mechs[0]; var b = r.Mechs[1];
            void Step(int n) { for (int i = 0; i < n; i++) r.Step(new[] { RaidFixtures.Idle(r.Mechs[0]), RaidFixtures.Idle(r.Mechs[1]) }); }
            int price = Revive.Price(r.Rules, r.LevelNo);
            r.Scraps.Add(new ScrapCube { X = a.X, Y = a.Y + 0.5f, Z = a.Z, Worth = 7, Settled = true });
            r.Scraps.Add(new ScrapCube { X = a.X, Y = a.Y + 0.5f, Z = a.Z, Worth = 4, Settled = true, Source = RaidStats.SrcCollapse });
            r.Scraps.Add(new ScrapCube { X = b.X, Y = b.Y + 0.5f, Z = b.Z, Worth = price + 9, Settled = true });
            r.Scraps.Add(new ScrapCube { X = b.X, Y = b.Y + 0.5f, Z = b.Z, Worth = 3, Settled = true, Source = RaidStats.SrcCollapse });
            Step(90);
            Assert.AreEqual(0, r.Scraps.Count, "every cube picked up");
            r.Stats.At(0, 1).BestCombo = LevelPlan.Goal(r.Rules, Contract.FullCombo); Step(1);
            Assert.IsTrue(r.ContractDone, "the contract paid");
            a.Dead = true; a.Armor = 0; a.Ring = -1; r.reviveCheck();
            Assert.IsFalse(a.Dead, "revived"); Assert.Greater(r.Stats.Total(1).ReviveSpent, 0, "the partner paid");
            for (int slot = 0; slot < 2; slot++)
            {
                var snap = ReportScreen.Snapshot(r, slot);
                Assert.AreEqual(r.Mechs[slot].Scrap, ReportScreen.Sum(ReportScreen.Receipt(snap, r.Mechs[slot].Scrap, 0, 0)), "slot " + slot + ": the lines add up to what the Sim carried");
                Assert.IsFalse(ReportScreen.Receipt(snap, r.Mechs[slot].Scrap, 0, 0).NotBanked);
            }
            // the guest banks: the screen's BANKED is the take, equal to the lines
            var guest = ReportScreen.Snapshot(r, 1);
            g.Campaign.Save.Bank = 100; int before = g.Campaign.Save.Bank;
            g.Campaign.Advance(r, 1);
            var rep = Open(guest, bankBefore: before, bankAfter: g.Campaign.Save.Bank);
            rep.Skip();
            Assert.AreEqual(r.Mechs[1].Scrap.ToString(), rep.BankText.text, "BANKED is the raid's take, not the bank");
            Assert.AreEqual(ReportScreen.Sum(ReportScreen.Receipt(guest, g.Campaign.Save.Bank - before, 0, 0)).ToString(), rep.BankText.text);
        }

        // Review M1: BANKED counts from 0 to the raid's take; the bank before the raid never shows.
        [Test]
        public void Banked_ShowsTheTake_NotTheBank()
        {
            var rep = Open(Snap(kills: 24, scrapKills: 31, spans: 2, scrapSpans: 6, done: true, pay: 2), bankBefore: 100, bankAfter: 139);
            Assert.AreEqual("0", rep.BankText.text, "the count starts at 0");
            rep.Skip();
            Assert.AreEqual("39", rep.BankText.text);
            int sum = 0; foreach (var l in rep.Shown) if (int.TryParse(l.value.Replace("+", ""), out int v)) sum += v;
            Assert.AreEqual(39, sum, "the shown lines add up to BANKED");
            Assert.AreEqual(1.5f, ReportScreen.CountTime, "review S7: BANKED settles inside the 3 s read");
        }

        // Review S3: a dev raid banks nothing; the receipt says so in one line (so it still adds up) and drops PAID.
        [Test]
        public void DevRaid_SaysNotBanked_NoPaid()
        {
            g.MarkDevCampaign();   // a dev mission: the campaign (or the raid) carries the dev mark
            var rep = Open(Snap(scrapKills: 31), bankBefore: 100, bankAfter: 100);
            rep.Skip();
            Assert.AreEqual("0", rep.BankText.text);
            var dev = rep.Shown.Single(l => l.label == PlayerWords.NotBanked);
            Assert.AreEqual("−31", dev.value);
            Assert.IsFalse(rep.StampBox.gameObject.activeInHierarchy, "no PAID");
            Assert.AreEqual(0, ReportScreen.Sum(ReportScreen.Receipt(Snap(scrapKills: 31), 0, 0, 0)), "it still adds up");
            g.Campaign.Save.Dev = false;
            var normal = Open(Snap(scrapKills: 31), bankBefore: 100, bankAfter: 131);
            Assert.IsTrue(normal.StampBox.gameObject.activeInHierarchy); Assert.IsFalse(normal.Shown.Any(l => l.label == PlayerWords.NotBanked));
        }

        // ---- P2 (DP-12): the bounty, the untouched contract, the Liberation's floor line, the sub line

        [Test]
        public void Receipt_ContractNeverTouched_PrintsNoFailedLine()
        {
            Assert.IsFalse(ReportScreen.Receipt(Snap(done: false), 31, 0, 0).Lines.Any(l => l.Label.StartsWith("Contract")));
        }

        [Test]
        public void Receipt_LiberationBounty_HasItsOwnLine_AndTheSumHolds()
        {
            var s = Snap(done: false, pay: 30); s.Bounty = 30; s.Liberation = true;
            var r = ReportScreen.Receipt(s, 61, 0, 0);
            var line = r.Lines.Single(l => l.Label == ReportScreen.BountyLine);
            Assert.AreEqual("+30", line.Value);
            Assert.AreEqual(61, ReportScreen.Sum(r)); Assert.IsFalse(r.NotBanked);
        }

        [Test]
        public void Receipt_ContractPay_LeavesTheBountyOut()
        {
            var s = Snap(done: true, pay: 48); s.Bounty = 30; s.ContractProgress = 1;
            Assert.AreEqual("+18", ReportScreen.Receipt(s, 79, 0, 0).Lines.Single(l => l.Label.StartsWith("Contract")).Value);
        }

        [Test]
        public void Receipt_Liberation_HasNoFloorLine()
        {
            var s = Snap(); s.Liberation = true;
            Assert.IsFalse(ReportScreen.Receipt(s, 31, 2, 0).Lines.Any(l => l.Label == PlayerWords.FloorLine));
        }

        [Test]
        public void Receipt_SubLine_OnlyBackToTheGarage()
        {
            Assert.IsTrue(ReportScreen.SubLineShown(false)); Assert.IsFalse(ReportScreen.SubLineShown(true));
        }

        [Test]
        public void Receipt_ContractLine_PaidOrFailed()
        {
            Assert.AreEqual("+18", ReportScreen.Receipt(Snap(done: true, pay: 18), 49, 0, 0).Lines.Single(l => l.Label.StartsWith("Contract")).Value);
            var met = Snap(done: false); met.ContractProgress = 1;   // P2 (DP-12): a contract the pilot made a step on
            var failed = ReportScreen.Receipt(met, 31, 0, 0).Lines.Single(l => l.Label.StartsWith("Contract"));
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
            Assert.AreEqual(1, Texts(rep).Count(t => t.text == PlayerWords.Banked && t != rep.Stamp && t.gameObject.activeInHierarchy), "one total (the stamp says BANKED too)");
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

        // pass 3: a short receipt closes up, so BANKED sits under the last line as it does under the sixth
        [Test]
        public void ShortReceipt_BankedFollowsTheLastLine()
        {
            var full = Open(Snap(spans: 1, scrapSpans: 3, done: true, pay: 18, revives: 1, spent: 8));
            float gap = Gap(full); float h = full.ReceiptCard.sizeDelta.y;
            var rep = Open(Snap(kills: 3, scrapKills: 5));
            Assert.Less(rep.Shown.Count, full.Shown.Count, "self-test: fewer lines");
            Assert.AreEqual(gap, Gap(rep), 0.5f, "BANKED is as close to the last line as on a full receipt");
            Assert.AreEqual(h - ReportScreen.CloseBy(rep.Shown.Count) + ReportScreen.CloseBy(full.Shown.Count), rep.ReceiptCard.sizeDelta.y, 0.5f, "the paper is shorter");
        }

        static float Gap(ReportScreen r)
        {
            var last = r.ReceiptCard.Find("Line" + (r.Shown.Count - 1)) as RectTransform; var bank = r.ReceiptCard.Find("Bank") as RectTransform;
            return last.anchoredPosition.y - bank.anchoredPosition.y;
        }

        // kr0 2026-11-17: the receipt's stamp says BANKED, not PAID
        [Test]
        public void ReceiptStamp_SaysBanked()
        {
            Assert.AreEqual("BANKED", PlayerWords.ReceiptStamp);
            var rep = Open(Snap());
            Assert.AreEqual("BANKED", rep.Stamp.text);
            Assert.IsFalse(Texts(rep).Any(t => t.text.Contains("PAID")), "no PAID on the receipt");
            Assert.LessOrEqual(rep.Stamp.preferredWidth, ((RectTransform)rep.Stamp.transform).sizeDelta.x + 1f, "BANKED fits its stamp");
        }

        // kr0 2026-11-17: the receipt's header is KREW GARAGE, nothing after it
        [Test]
        public void ReceiptHeader_IsKrewGarage()
        {
            Assert.AreEqual("KREW GARAGE", PlayerWords.ReceiptFrom);
            var rep = Open(Snap());
            Assert.IsTrue(Texts(rep).Any(t => t.text == "KREW GARAGE" && t.gameObject.activeInHierarchy));
            Assert.IsFalse(Texts(rep).Any(t => t.text.Contains("VIADUCT")));
        }

        // kr0 2026-11-17: the MECH DESTROYED stamp is ink black, not State red
        [Test]
        public void DestroyedStamp_IsInkBlack()
        {
            var rep = Open(Snap(scrapKills: 62), died: true, bankBefore: 142, bankAfter: 142);
            Assert.AreEqual(HlUi.Ink0, rep.DestroyedStamp.GetComponent<Image>().color, "the stamp's border");
            var word = rep.DestroyedStamp.GetComponentsInChildren<Text>(true).First(t => t.text == PlayerWords.MechDestroyed);
            Assert.AreEqual(HlUi.Ink0, word.color, "the stamp's words");
            Assert.AreNotEqual(Hardlight.Runtime.Feel.HlPalette.GovRed, word.color);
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
            Assert.AreEqual("<b>LOST:</b> 62 mission scrap · the climb starts over", d.lost);
            Assert.AreEqual("<b>KEPT:</b> every part you owned, every upgrade and unlock, 142 banked scrap", d.kept, "NC-4");
            Assert.AreEqual("YOU REACHED WAVE 4", d.reached);
            s.CrateItem = SalvageRules.PartItem("rail");
            Assert.AreEqual("<b>LOST:</b> 62 mission scrap and the salvage crate's Rail rifle · the climb starts over", ReportScreen.DestroyedLines(s, 3, 4, 142).lost, "NC-4: the crate item named on the LOST line");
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
            Assert.AreEqual(0, rep.ShownTake);
            Assert.IsFalse(rep.SaveCode.gameObject.activeInHierarchy, "no code button");
            Assert.IsTrue(Texts(rep).Any(t => t.text == PlayerWords.MechDestroyed && t.gameObject.activeInHierarchy));
            Assert.AreSame(rep.NewClimbButton.gameObject, rep.Default);
            bool went = false; rep.Leave = () => went = true;
            rep.NewClimbButton.onClick.Invoke();
            Assert.IsTrue(went, "NEW CLIMB goes to the garage");
        }

        // Review S4: YOU REACHED names the raid's level (a co-op guest can play below its own level).
        [Test]
        public void Destroyed_ReachedLevel_IsTheRaids()
        {
            var raid = MakeRaid(2, 2); raid.Wave = 3;
            var snap = ReportScreen.Snapshot(raid, 1);
            Assert.AreEqual(2, snap.Level);
            var rep = Open(snap, died: true, bankBefore: 50, bankAfter: 50);   // LevelBefore is 3 (Open)
            Assert.AreEqual("YOU REACHED WAVE 3", rep.ReachedText.text);
        }

        // Review S2: LOST and KEPT fit their boxes at the worst case (a five-digit bank, a named crate item).
        [Test]
        public void Destroyed_LostAndKept_FitTheirBoxes()
        {
            var s = Snap(scrapKills: 6200); s.CrateItem = SalvageRules.PartItem("rail");
            var rep = Open(s, died: true, bankBefore: 12345, bankAfter: 12345);
            foreach (var t in new[] { rep.LostText, rep.KeptText, rep.ReachedText })
            {
                var settings = t.GetGenerationSettings(t.rectTransform.rect.size);
                float h = t.cachedTextGeneratorForLayout.GetPreferredHeight(t.text, settings) / t.pixelsPerUnit;
                Assert.LessOrEqual(h, t.rectTransform.rect.height + 0.5f, $"'{t.text}' needs {h} px in a {t.rectTransform.rect.height} px box");
            }
            StringAssert.Contains("Rail rifle", rep.LostText.text); StringAssert.Contains("12345", rep.KeptText.text);
            var lost = rep.LostText.rectTransform; var kept = rep.KeptText.rectTransform; var reached = rep.ReachedText.rectTransform;
            Assert.LessOrEqual(kept.anchoredPosition.y + kept.rect.height / 2, lost.anchoredPosition.y - lost.rect.height / 2 + 0.5f, "KEPT under LOST");
            Assert.LessOrEqual(reached.anchoredPosition.y + reached.rect.height / 2, kept.anchoredPosition.y - kept.rect.height / 2 + 0.5f, "REACHED under KEPT");
        }

        [Test]
        public void ClimbComplete_IsAReceipt()
        {
            var rep = Open(Snap(), climbComplete: true);
            Assert.IsTrue(rep.ShowsReceipt); Assert.IsFalse(rep.DestroyedCard.gameObject.activeInHierarchy);
            Assert.IsTrue(Texts(rep).Any(t => t.text == PlayerWords.ClimbComplete && t.gameObject.activeInHierarchy));
            Assert.IsTrue(rep.StampBox.gameObject.activeInHierarchy); Assert.AreEqual(PlayerWords.ReceiptStamp, rep.Stamp.text);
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

        // ---- release pass 2026-11-18 (playtester run 2, finding 2): an op raid's death is not the climb's

        [Test]
        public void AnOpRaidDeath_SaysOpLost_AndTheStepItGoesBackTo_NotTheClimb()
        {
            g.Campaign.Progress.Take(1); Assert.IsNull(g.Campaign.StartOp(2, 7));
            typeof(HlGame).GetProperty("RaidOp").SetValue(g, new OpStamp { OpId = 2, Step = 0, Kind = StepKind.Convoy, Alert = 2 });
            var rep = Open(Snap(), died: true, bankBefore: 100, bankAfter: 100);
            StringAssert.StartsWith("OP LOST · BACK TO STEP 1 CONVOY", rep.ReachedText.text);   // GDD-D158
            StringAssert.DoesNotContain("ALERT", rep.ReachedText.text); StringAssert.DoesNotContain("WAVE", rep.ReachedText.text);
            StringAssert.DoesNotContain("climb", rep.LostText.text); StringAssert.DoesNotContain("wave", rep.LostText.text, "a Convoy has no waves");
            Assert.AreEqual(PlayerWords.BackToGarage, rep.NewClimbButton.GetComponentInChildren<Text>().text, "no NEW CLIMB on an op");
        }

        // Deep playtest 2026-11-23: a lost op of this pilot's own goes on to the city map (OpFlow.Lost), so the button must not say BACK TO THE GARAGE.
        [Test]
        public void AnOpRaidDeath_ThatGoesToTheCityMap_SaysSo()
        {
            g.Campaign.Progress.Take(1); Assert.IsNull(g.Campaign.StartOp(2, 7));
            typeof(HlGame).GetProperty("RaidOp").SetValue(g, new OpStamp { OpId = 2, Step = 0, Kind = StepKind.Convoy, Alert = 2 });
            typeof(HlGame).GetProperty("NextAfterReport").SetValue(g, OpAfter.CityMap);
            var rep = Open(Snap(), died: true, bankBefore: 100, bankAfter: 100);
            Assert.AreEqual(PlayerWords.ToCityMap, rep.NewClimbButton.GetComponentInChildren<Text>().text);
        }

        [Test]
        public void AnOpUplinkDeath_KeepsTheWaveInTheLostLine()
        {
            var d = ReportScreen.OpDestroyedLines(Snap(), new OpStamp { OpId = 2, Step = 4, Kind = StepKind.Uplink, Alert = 2 }, 0, 50);   // GDD-D210: op 1 starts with First Light, so op 2's Uplink
            StringAssert.Contains("(wave 4)", d.lost); StringAssert.StartsWith("OP LOST · BACK TO STEP 1 CONVOY", d.reached);   // GDD-D158
        }

        // GDD-D208 (EX-5/GF-5), game-feel 2026-11-30 GF-3: a LIBERATED extract's Crackdown reset reads as a reward on the report
        [Test]
        public void ALiberationExtract_StampsCrackdownReset_FromItsTierToZero()
        {
            Assert.AreEqual("ALERT LEVEL RESET", ReportScreen.CrackResetWords);
            Assert.AreEqual("LEVEL " + HlTune.CrackTierOf(3000) + " -> 0", ReportScreen.CrackResetTierLine(3000));
            Assert.AreEqual("LEVEL 0 -> 0", ReportScreen.CrackResetTierLine(0));
        }

        [Test]
        public void TheResetStamp_ShowsOnlyForABankedLivingResettingExtract()
        {
            Assert.IsTrue(ReportScreen.CrackResetShown(true, true));
            Assert.IsFalse(ReportScreen.CrackResetShown(false, true), "a dev raid banks nothing");
            Assert.IsFalse(ReportScreen.CrackResetShown(true, false), "this pilot's meter took no reset (another op, any other end)");
        }

        // kr0 2026-11-30 ("Losing a mission means you lose the OP run"): a lost op 1 Uplink raid reads as every lost op, OP LOST back to step 1
        [Test]
        public void ALostOp1Uplink_ReadsAsALostOp_BackToTheLiberation()
        {
            var d = ReportScreen.OpDestroyedLines(Snap(), new OpStamp { OpId = 1, Step = 2, Kind = StepKind.Uplink, Alert = 1 }, 0, 50, HlTune.CrackTierAt(2) + 5);
            StringAssert.StartsWith("OP LOST · BACK TO STEP 1 LIBERATION", d.reached); StringAssert.DoesNotContain("RETRY", d.reached);
            StringAssert.Contains("the op's route", d.lost); StringAssert.Contains("(wave 4)", d.lost); StringAssert.Contains("Alert Level 2", d.lost);
            StringAssert.DoesNotContain("the op's route", d.kept);
        }

        // QA 2026-11-30 (shot 47): "...and the salvage crate's the third Netsight slot, the op's route..." read as a broken sentence
        [Test]
        public void TheOpLostLine_ReadsAsOneCleanList()
        {
            Assert.AreEqual("<b>LOST:</b> 102 mission scrap, the salvage crate's item (the third Netsight slot), the op's route (at the hack), its Alert Level 1 and its Stolen plans",
                ReportScreen.OpLostLine(102, "the third Netsight slot", " (at the hack)", 1, true));
            Assert.AreEqual("<b>LOST:</b> 40 mission scrap and the op's route", ReportScreen.OpLostLine(40, null, "", 0, false));
            var s = Snap(); s.Carried = 102; s.CrateItem = 1;
            var d = ReportScreen.OpDestroyedLines(s, new OpStamp { OpId = 1, Step = 2, Kind = StepKind.Uplink, Alert = 1 }, 0, 50);
            StringAssert.Contains("the salvage crate's item (", d.lost); StringAssert.DoesNotContain("crate's the", d.lost);
        }

        // QA 2026-11-30 (shot 26): the ALERT LEVEL RESET stamp sat on the NEW poster cards and lost its first letters
        [Test]
        public void TheCrackStamp_StaysOffTheReceiptAndEveryPosterCard()
        {
            var stamp = new Rect(ReportScreen.CrackPos - ReportScreen.CrackSize * 0.5f, ReportScreen.CrackSize);
            stamp.xMin -= 20f; stamp.xMax += 20f; stamp.yMin -= 20f; stamp.yMax += 20f;   // the -4 degree tilt
            Assert.Less(stamp.xMax, -310f, "left of the receipt");
            for (int j = 0; j < ReportScreen.StripMax; j++)
            {
                var c = ReportScreen.StripPos(j);
                Assert.IsFalse(stamp.Overlaps(new Rect(c.x - ReportScreen.StripW / 2, c.y - ReportScreen.StripH / 2, ReportScreen.StripW, ReportScreen.StripH)), "poster card " + j);
            }
            Assert.Greater(stamp.xMin, -960f, "on the screen");
        }

        [Test]
        public void AClimbDeath_KeepsTheClimbWords()
        {
            var rep = Open(Snap(), died: true);
            StringAssert.Contains("WAVE", rep.ReachedText.text); StringAssert.DoesNotContain("ALERT", rep.ReachedText.text);
            Assert.AreEqual(PlayerWords.NewClimb, rep.NewClimbButton.GetComponentInChildren<Text>().text);
        }
    }
}
