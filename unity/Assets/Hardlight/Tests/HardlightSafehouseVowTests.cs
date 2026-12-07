using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // GDD-D144 / TDD-D49 (Proposed), GDD-D153: the Chapel stop screen (SafehouseScreen), the vow cards, and a raid built under a vow. EditMode, no scene, one rule per test.
    public sealed class HardlightSafehouseVowTests
    {
        GameObject root; HlGame g;

        [TearDown] public void Drop() { Ops.ResetBuilt(); Stops.ResetBuilt(); OpFlow.ResetViewsBuilt(); if (root != null) Object.DestroyImmediate(root); root = null; }

        // Op 2 at its first Safehouse (route step 1), views built, a bank to pay for repairs.
        Campaign AtSafehouse()
        {
            Stops.ChapelOnly();   // the Chapel's screen: every stop a Chapel
            Ops.SetBuilt(StepKind.Convoy, true); Ops.SetBuilt(StepKind.Strike, true);
            OpFlow.SetViewsBuilt(StepKind.Convoy, true); OpFlow.SetViewsBuilt(StepKind.Strike, true);
            var c = new Campaign(CampaignSave.NewCampaign(11)); c.Progress.Take(1);
            Assert.IsNull(c.StartOp(2, 77));
            Assert.AreEqual(OpFlow.Drop.Raid, OpFlow.SoloDrop(c, 77, out var s));
            c.BeginRaid(OpFlow.RaidSeed(c.Progress.OpSeed, s.Step));
            var res = new RaidResult { Scrap = 30, MaxArmor = RulesProfile.Default.MechArmor, ArmorEnd = 50, OpId = s.OpId, OpStep = s.Step, Kind = s.Kind, Present = true };
            OpFlow.Extracted(c, s, res, true, out _);
            Assert.IsTrue(c.AtRestStop); c.Save.Bank = 500; return c;
        }

        SafehouseScreen Open(Campaign c)
        {
            root = new GameObject("game"); g = root.AddComponent<HlGame>(); g.Campaign = c;
            var sh = SafehouseScreen.Create(g); sh.Show(true); return sh;
        }

        static bool Active(Component c) => c.gameObject.activeSelf;

        // GDD-D233 (4): every kept vow's face (name, lore, stat rows) fits the Chapel's tall card (kr0 report 77e888aa: SafehouseScreen.CardW x CardH)
        [Test]
        public void EveryVowFace_FitsItsCard()
        {
            var c = AtSafehouse(); var sh = Open(c);
            var card = (RectTransform)sh.Cards[0].transform; var f = sh.Faces[0];
            foreach (var v in Vows.All)
            {
                if (!Vows.Kept(v.Id)) continue;
                f.Collapsed = false; f.Show(v); Canvas.ForceUpdateCanvases();   // 77e888aa: closed, a card shows only its name; the fit holds for the open card
                foreach (var t in new[] { f.Name, f.Lore, f.Stats[0], f.Stats[1] })
                {
                    if (!t.gameObject.activeSelf) continue;
                    Assert.LessOrEqual(t.preferredHeight, t.rectTransform.rect.height + 0.5f, v.Name + ": '" + t.text + "' overflows its box");
                    var r = t.rectTransform; float half = r.rect.height / 2f;
                    Assert.LessOrEqual(Mathf.Abs(r.anchoredPosition.x) + r.rect.width / 2f, card.rect.width / 2f, v.Name + " spills off the card's side");
                    Assert.LessOrEqual(Mathf.Abs(r.anchoredPosition.y) + half, card.rect.height / 2f + 0.5f, v.Name + " spills off the card's edge");
                }
            }
        }

        // review must-fix 2: a stat row shrinks to fit (best fit, min 14 pt) and at that size every kept vow's row is at most two lines inside its box
        [Test]
        public void EveryKeptVowStatRow_FitsItsBoxAtTheMinimumSize_InTwoLines()
        {
            var c = AtSafehouse(); var sh = Open(c); var f = sh.Faces[0];
            foreach (var v in Vows.All)
            {
                if (!Vows.Kept(v.Id)) continue;
                f.Show(v);
                for (int i = 0; i < v.Stats.Length; i++)
                {
                    var t = f.Stats[i]; Assert.IsTrue(t.resizeTextForBestFit); Assert.AreEqual(VowCardFace.StatMinSize, t.resizeTextMinSize);
                    var g = t.cachedTextGeneratorForLayout; var set = t.GetGenerationSettings(t.rectTransform.rect.size);
                    set.resizeTextForBestFit = false; set.fontSize = VowCardFace.StatMinSize;
                    float h = g.GetPreferredHeight(v.Stats[i].Text, set);
                    Assert.LessOrEqual(h, VowCardFace.StatBoxH + 0.5f, v.Name + ": '" + v.Stats[i].Text + "' needs " + h + " px at " + VowCardFace.StatMinSize + " pt");
                    Assert.LessOrEqual(g.lineCount, 2, v.Name + ": '" + v.Stats[i].Text + "' wraps past two lines");
                }
            }
        }

        // GDD-D233 (4): a stat row shows its icon (a code-drawn glyph for its key, tinted) and its text
        [Test]
        public void AVowFace_DrawsOneIconPerStatRow()
        {
            var c = AtSafehouse(); var sh = Open(c); var v = c.VowOffer()[0]; var f = sh.Faces[0];
            for (int i = 0; i < v.Stats.Length; i++)
            {
                Assert.AreEqual(v.Stats[i].Icon, f.IconKeys[i]); Assert.AreEqual(v.Stats[i].Text, f.Stats[i].text);
                Assert.AreSame(VowGlyphs.Get(v.Stats[i].Icon), f.Icons[i].sprite); Assert.AreEqual(VowGlyphs.Tint(v.Stats[i].Icon), f.Icons[i].color);
            }
        }

        // GDD-D233 (4): every icon key has its own glyph, each one covering some of its square and never all of it
        [Test]
        public void EveryIconKey_HasItsOwnGlyph()
        {
            var seen = new System.Collections.Generic.HashSet<Sprite>();
            foreach (var key in Vows.Icons)
            {
                var sp = VowGlyphs.Get(key); Assert.IsNotNull(sp, key); Assert.IsTrue(seen.Add(sp), key + " shares a glyph");
                var px = sp.texture.GetPixels32(); int on = 0; foreach (var p in px) if (p.a > 127) on++;
                Assert.Greater(on, px.Length / 12, key + " is nearly empty"); Assert.Less(on, px.Length * 3 / 4, key + " is a blob");
            }
        }

        // kr0 report 77e888aa (2026-12-07): once the vow is answered the Repair card stands alone in the middle of the row, CONTINUE under it
        [Test]
        public void AfterAnswering_TheRepairCardTakesTheMiddleOfTheRow_AndContinueShows()
        {
            var c = AtSafehouse(); var sh = Open(c);
            Assert.IsNull(sh.DoWalkOn());
            Assert.IsTrue(Active(sh.VowsLine)); Assert.IsTrue(Active(sh.Repair)); Assert.IsTrue(Active(sh.Continue)); Assert.IsTrue(Active(sh.Quit));
            var r = (RectTransform)sh.Repair.transform;
            Assert.AreEqual(new Vector2(SafehouseScreen.CardXFor(0, 1), SafehouseScreen.CardRowY), r.anchoredPosition, "one card, centred");
            Assert.AreEqual(0f, SafehouseScreen.CardXFor(0, 1), 1e-3f);
            Assert.Less(sh.Continue.GetComponent<RectTransform>().anchoredPosition.y, SafehouseScreen.CardRowY - SafehouseScreen.CardH / 2f, "CONTINUE sits under the row");
        }

        [Test]
        public void OnArrival_ThreeVowCardsAndWalkOnShow_EachWithNameKindLoreAndStats()   // GDD-D233: 3 of the 5 kept
        {
            var c = AtSafehouse(); var sh = Open(c); var offer = c.VowOffer();
            Assert.AreEqual(3, offer.Length);
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(Active(sh.Cards[i])); Assert.IsTrue(sh.Faces[i].Root.gameObject.activeSelf);
                var f = sh.Faces[i];
                StringAssert.Contains(offer[i].Name.ToUpperInvariant(), f.Name.text);
                StringAssert.Contains(offer[i].Kind == VowKind.Buff ? "BUFF" : offer[i].Kind == VowKind.Price ? "PRICE" : "MIX", f.Name.text);
                Assert.AreEqual(offer[i].Lore, f.Lore.text); Assert.AreEqual(FontStyle.Italic, f.Lore.fontStyle, "the lore reads quieter");
                for (int j = 0; j < offer[i].Stats.Length; j++) Assert.AreEqual(offer[i].Stats[j].Text, f.Stats[j].text);
            }
            Assert.IsTrue(Active(sh.WalkOn)); Assert.IsTrue(Active(sh.Prompt)); Assert.IsFalse(Active(sh.VowsLine));
            StringAssert.Contains("campaign", sh.Prompt.text);
        }

        // kr0 report 77e888aa (2026-12-07, "have less buttons"): while the vow waits the three vows and WALK ON are the only choices; Repair,
        // CONTINUE and SAVE & QUIT are not drawn greyed, they are not drawn (the vow comes first, GDD Chapel)
        [Test]
        public void UntilTheOfferIsAnswered_RepairContinueAndQuitAreHidden()
        {
            var sh = Open(AtSafehouse());
            Assert.IsFalse(sh.Repair.interactable); Assert.IsFalse(sh.Continue.interactable); Assert.IsFalse(sh.Quit.interactable);
            Assert.IsFalse(Active(sh.Repair)); Assert.IsFalse(Active(sh.Continue)); Assert.IsFalse(Active(sh.Quit));
            Assert.IsTrue(Active(sh.WalkOn));
            Assert.AreSame(sh.Cards[0].gameObject, sh.Default, "focus lands on the first vow, not on a hidden CONTINUE");
        }

        // kr0 77e888aa (2026-12-02, 2026-12-07): "keep it simple like slay the spire. use on hover. have less buttons." CONTINUE is the one
        // button; SAVE & QUIT and WALK ON are text links; Repair is a card like the choices (GDD: Repair as an option card)
        [Test]
        public void OnlyContinueIsAButton_RepairIsACard_QuitAndWalkOnAreTextLinks()
        {
            var sh = Open(AtSafehouse());
            Assert.AreEqual(0f, sh.WalkOn.GetComponent<Image>().color.a, "WALK ON is a text link, no panel");
            Assert.IsNull(sh.DoWalkOn());
            Assert.AreEqual(0f, sh.Quit.GetComponent<Image>().color.a, "SAVE & QUIT is a text link, no panel");
            Assert.AreEqual(1f, sh.Continue.GetComponent<Image>().color.a);
            Assert.AreEqual(new Vector2(SafehouseScreen.CardW, SafehouseScreen.CardH), ((RectTransform)sh.Repair.transform).sizeDelta, "Repair is a card of the row");
            Assert.IsFalse(sh.RouteText.gameObject.activeSelf, "less text: the route line is not drawn");
        }

        // kr0 report 77e888aa: hover (or focus) raises one card and grows it; the others stay in the row; off the card it settles back
        [Test]
        public void HoveringACard_RaisesAndGrowsIt_LeavingTheOthers()
        {
            var sh = Open(AtSafehouse());
            sh.HoverCard(1);
            var a = (RectTransform)sh.Cards[0].transform; var b = (RectTransform)sh.Cards[1].transform;
            Assert.AreEqual(SafehouseScreen.CardRowY + SafehouseScreen.CardLift, b.anchoredPosition.y, 1e-3f); Assert.AreEqual(SafehouseScreen.CardGrow, b.localScale.x, 1e-4f);
            Assert.AreEqual(SafehouseScreen.CardRowY, a.anchoredPosition.y, 1e-3f); Assert.AreEqual(1f, a.localScale.x, 1e-4f);
            Assert.AreEqual(SafehouseScreen.CardXFor(1, 3), b.anchoredPosition.x, 1e-3f, "it rises, it does not slide");
            sh.HoverCard(-1);
            Assert.AreEqual(SafehouseScreen.CardRowY, b.anchoredPosition.y, 1e-3f); Assert.AreEqual(1f, b.localScale.x, 1e-4f);
        }

        // kr0 report 77e888aa: the grown card keeps its bottom edge under the pointer (no flicker between enter and exit at the edge)
        [Test]
        public void ARaisedCard_KeepsItsBottomEdgeUnderThePointer()
        {
            float restBottom = -SafehouseScreen.CardH / 2f, raisedBottom = SafehouseScreen.CardLift - SafehouseScreen.CardH * SafehouseScreen.CardGrow / 2f;
            Assert.LessOrEqual(raisedBottom, restBottom);
            Assert.Less(SafehouseScreen.CardXFor(3, 4) + SafehouseScreen.CardW * SafehouseScreen.CardGrow / 2f, 960f, "four cards, one raised, stay on screen");
        }

        [Test]
        public void AVowCard_ShowsItsEffectWithoutHover()   // QA 2026-12-02: the effect is on the card, not behind a hover
        {
            var c = AtSafehouse(); var sh = Open(c); var offer = c.VowOffer();
            for (int i = 0; i < offer.Length; i++)
            {
                Assert.IsTrue(sh.Faces[i].Lore.gameObject.activeSelf, "open: lore"); Assert.IsTrue(sh.Faces[i].Stats[0].gameObject.activeSelf, "open: stat rows");
                StringAssert.Contains(offer[i].Name.ToUpperInvariant(), sh.Faces[i].Name.text);
            }
            sh.HoverCard(1); Assert.IsTrue(sh.Faces[0].Stats[0].gameObject.activeSelf, "hovering one leaves the others open");
        }

        [Test]
        public void APick_ListsItUnderYourVows_AndOpensTheRest()
        {
            var c = AtSafehouse(); var sh = Open(c); var picked = c.VowOffer()[1];
            Assert.IsNull(sh.DoTake(1));
            Assert.IsTrue(Vows.Holds(c.Save.Vows, picked.Id));
            Assert.IsTrue(Active(sh.VowsLine)); StringAssert.Contains(picked.Name, sh.VowsLine.text); StringAssert.StartsWith("YOUR VOWS", sh.VowsLine.text);
            Assert.IsFalse(Active(sh.Cards[0])); Assert.IsFalse(Active(sh.WalkOn));
            Assert.IsTrue(sh.Continue.interactable); Assert.IsTrue(sh.Quit.interactable); Assert.IsTrue(sh.Repair.interactable);
        }

        // review 2026-11-30 (2): YOUR VOWS never names a cut vow a save still carries
        [Test]
        public void TheHeldLine_NamesOnlyKeptVows()
        {
            Assert.AreEqual("YOUR VOWS: Glass", SafehouseScreen.HeldText((1 << 3) | (1 << 8)));
            Assert.AreEqual("YOUR VOWS: none", SafehouseScreen.HeldText(1 << 4));
        }

        // kr0 report 77e888aa: the cards sit side by side in one row, centred on the screen (review 2026-11-30 (5): no empty slot)
        [Test]
        public void TheVowCards_SitInOneRow_CentredOnTheScreen()
        {
            var sh = Open(AtSafehouse());
            for (int i = 0; i < 3; i++)
            {
                var at = ((RectTransform)sh.Cards[i].transform).anchoredPosition;
                Assert.AreEqual(SafehouseScreen.CardXFor(i, 3), at.x, 1e-3f); Assert.AreEqual(SafehouseScreen.CardRowY, at.y, 1e-3f);
            }
            Assert.AreEqual(0f, SafehouseScreen.CardXFor(1, 3), 1e-3f, "three: the middle one on the centre line");
            Assert.AreEqual(-SafehouseScreen.CardXFor(1, 2), SafehouseScreen.CardXFor(0, 2), 1e-3f, "two straddle it");
            Assert.AreEqual(SafehouseScreen.CardW + SafehouseScreen.CardGap, SafehouseScreen.CardXFor(1, 3) - SafehouseScreen.CardXFor(0, 3), 1e-3f);
        }

        // kr0 report 77e888aa: a closed card says its first two lines (name and price, one line of effect); the rest opens on hover
        [Test]
        public void ACardsBrief_IsItsFirstTwoLines()
        {
            Assert.AreEqual("A\nB", SafehouseScreen.Brief("A\nB\nC\nD"));
            Assert.AreEqual("A\nB", SafehouseScreen.Brief("A\nB"));
            Assert.AreEqual("A", SafehouseScreen.Brief("A"));
            Assert.AreEqual("", SafehouseScreen.Brief(null));
        }

        // kr0 report 77e888aa: the op and the step are a small corner tag, with the armour under it (the armour bar is gone)
        [Test]
        public void TheCornerTag_NamesTheOpTheStepAndTheArmour()
        {
            Assert.AreEqual("OP 1 · UNDERCITY · STEP 2 OF 3\nARMOUR 40 / 100", SafehouseScreen.CornerTag(1, "Undercity", 1, 3, 40, 100));
        }

        // kr0 report 77e888aa, GDD-D153 (5): the Repair card says its price (FREE at a Chapel, the stall's scrap at the Bazaar, FULL when nothing to mend)
        // and the armour in its brief; how it mends (or that a short bank pays for part) is its hover detail
        [Test]
        public void TheRepairCard_SaysItsPriceAndTheArmour_AndHowItMendsOnHover()
        {
            string chapel = StopText.RepairCard(40, 100, 60, 0, false, 2, false);
            StringAssert.Contains("FREE", SafehouseScreen.Head(chapel)); StringAssert.Contains("Armour 40 / 100", SafehouseScreen.Brief(chapel));
            StringAssert.Contains("free", chapel.Substring(SafehouseScreen.Brief(chapel).Length));
            string stall = StopText.RepairCard(40, 100, 60, 30, true, 2, false);
            StringAssert.Contains("30 scrap", SafehouseScreen.Head(stall)); StringAssert.Contains("2 armour a scrap", stall);
            StringAssert.Contains("pays for part", StopText.RepairCard(40, 100, 60, 30, true, 2, true));
            StringAssert.Contains("FULL", SafehouseScreen.Head(StopText.RepairCard(100, 100, 0, 0, true, 2, false)));
        }

        // GDD-D233 (4): a card that holds a deal or a weapon shows no vow face (the face is a vow's only)
        [Test]
        public void AfterAPick_NoVowFaceStaysOnScreen()
        {
            var c = AtSafehouse(); var sh = Open(c);
            Assert.IsNull(sh.DoTake(0));
            foreach (var f in sh.Faces) Assert.IsFalse(f.Root.gameObject.activeInHierarchy);
        }

        [Test]
        public void WalkingOn_TakesNothing_ButOpensTheRest()
        {
            var c = AtSafehouse(); var sh = Open(c);
            Assert.IsNull(sh.DoWalkOn());
            Assert.AreEqual(0, c.Save.Vows); Assert.IsTrue(sh.Continue.interactable);
            StringAssert.Contains("none", sh.VowsLine.text);
        }

        [Test]
        public void ASecondVisit_ShowsNoOffer()
        {
            var c = AtSafehouse(); var sh = Open(c); sh.DoWalkOn();
            sh.Show(false); sh.Show(true);
            Assert.IsFalse(Active(sh.Cards[0])); Assert.IsFalse(Active(sh.WalkOn)); Assert.IsTrue(sh.Continue.interactable);
        }

        [Test]
        public void ACoopSession_ShowsTheSleepingLine_ASoloOneDoesNot()
        {
            var sh = Open(AtSafehouse());
            Assert.IsFalse(Active(sh.CoopLine), "solo");
            Assert.AreEqual("Vows sleep in co-op in this build", VowText.CoopSleeps);
        }

        [Test]
        public void TheChapelArt_FitsThePanelsAndTheScreen_At1920x1080()
        {
            var sh = Open(AtSafehouse());
            foreach (var rt in sh.GetComponentsInChildren<RectTransform>(true))
            {
                if (rt.transform == sh.transform || rt.anchorMin != rt.anchorMax || rt.name == "Dim") continue;
                Vector2 pos = Vector2.zero; for (Transform t = rt; t != sh.transform; t = t.parent) pos += ((RectTransform)t).anchoredPosition;
                var r = new Rect(pos - rt.sizeDelta * 0.5f, rt.sizeDelta);
                Assert.GreaterOrEqual(r.xMin, -960f, rt.name); Assert.LessOrEqual(r.xMax, 960f, rt.name);
                Assert.GreaterOrEqual(r.yMin, -540f, rt.name); Assert.LessOrEqual(r.yMax, 540f, rt.name);
            }
        }

        // ---- a raid under a vow

        static void Step(Raid r, int ticks) { for (int t = 0; t < ticks; t++) r.Step(new[] { RaidFixtures.Idle(r.Mechs[0]) }); }

        static float HealOfOnePod(RulesProfile rules)
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, null, null, 1, null, rules); var m = r.Mechs[0]; m.Armor = 20;
            r.Pods.Add(new Pod { Id = 77, Type = PodType.Repair, X = m.X + 1, Y = m.Y, Z = m.Z, Landed = true });
            float before = m.Armor; r.Step(new[] { RaidFixtures.Idle(m) });
            return (m.Armor - before) / m.MaxArmor;
        }

        [Test]
        public void ARaidBuiltWithTheCutGardenerBit_StillHealsFortyPercentFromARepairPod()   // GDD-D224: Gardener is cut
        {
            var c = new Campaign(CampaignSave.NewCampaign(11)); c.Save.Vows = 1 << 0;
            Assert.AreEqual(0.40f, HealOfOnePod(c.VowedRules), 1e-3f);
            Assert.AreEqual(0.40f, HealOfOnePod(null), 1e-3f);
        }

        [Test]
        public void ARaidBuiltWithNoVows_HashesEqualToTodaysRaidAtTick600()
        {
            var c = new Campaign(CampaignSave.NewCampaign(11));
            var today = new Raid(77, 1); var vowed = new Raid(77, 1, true, HlTune.Seed, null, null, 1, null, c.VowedRules);
            Step(today, 600); Step(vowed, 600);
            Assert.AreEqual(today.StateHash(), vowed.StateHash());
        }

        [Test]
        public void Glass_MakesTheRaidsMaxArmourSmaller()
        {
            var c = new Campaign(CampaignSave.NewCampaign(11)); c.Save.Vows = 1 << 3;
            var plain = new Raid(77, 1); var vowed = new Raid(77, 1, true, HlTune.Seed, null, new[] { c.ToLoadout() }, 1, null, c.VowedRules);
            Assert.AreEqual(plain.Mechs[0].MaxArmor * 0.75f, vowed.Mechs[0].MaxArmor, 1f);
        }

        [Test]
        public void ARepairPodTakenByAnEnemy_HealsFortyPercent_UnderGardenerToo()
        {
            var c = new Campaign(CampaignSave.NewCampaign(11)); c.Save.Vows = 1 << 0;
            foreach (var rules in new RulesProfile[] { null, c.VowedRules })
            {
                var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, null, null, 1, null, rules); var m = r.Mechs[0];
                float x = m.X + 60f, z = m.Z;
                r.Pods.Add(new Pod { Id = 77, Type = PodType.Repair, X = x, Y = m.Y, Z = z, Landed = true });
                var d = new Enemy { Id = 5, Kind = EnemyKind.Drone, X = x, Y = m.Y + HlTune.DroneHover, Z = z, Hp = 10, MaxHp = 60, R = 1.6f, H = 2, Cd = 99, Stag = 99, PodId = 77 };
                r.Enemies.Add(d); r.Step(new[] { RaidFixtures.Idle(m) });
                Assert.AreEqual(1, r.PodsStolen, "the drone took it");
                Assert.AreEqual(10 + 60 * HlTune.EnemyPodHeal, d.Hp, 1e-3f);
            }
        }

        [Test]
        public void AVowedMaxArmour_NeverExceedsTheUnvowedOne_SoACoopRaidAtDefaultMaxCannotBeFed()
        {
            var plain = new Campaign(CampaignSave.NewCampaign(11)); int unvowed = plain.MaxArmorNow();
            for (int bit = 0; bit < 10; bit++)
            {
                var c = new Campaign(CampaignSave.NewCampaign(11)); c.Save.Vows = 1 << bit;
                Assert.LessOrEqual(c.MaxArmorNow(), unvowed, "vow bit " + bit);
                Assert.LessOrEqual(c.ArmorNow(), unvowed, "vow bit " + bit + ": the armour a co-op raid starts with");
            }
        }
    }
}
