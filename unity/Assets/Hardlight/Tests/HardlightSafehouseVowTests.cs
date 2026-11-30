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

        [Test]
        public void EveryVowCardText_FitsItsCard()
        {
            var c = AtSafehouse(); var sh = Open(c);
            Canvas.ForceUpdateCanvases();
            foreach (var v in Vows.All)
            {
                var t = sh.Cards[0].GetComponentInChildren<Text>();
                t.text = SafehouseScreen.CardText(v);
                Assert.LessOrEqual(t.preferredHeight, t.rectTransform.rect.height, v.Name + " overflows its card");
                Assert.LessOrEqual(t.rectTransform.rect.height, ((RectTransform)sh.Cards[0].transform).rect.height);
            }
        }

        [Test]
        public void AfterAnswering_NoGapIsLeftBelowTheVowsLine()
        {
            var c = AtSafehouse(); var sh = Open(c);
            Assert.IsNull(sh.DoWalkOn());
            Assert.IsTrue(Active(sh.VowsLine));
            float gap = sh.VowsLine.rectTransform.anchoredPosition.y - sh.Info.rectTransform.anchoredPosition.y;
            Assert.LessOrEqual(gap, 140f, "a gap is left where the vow cards were");
            Assert.Greater(sh.Continue.GetComponent<RectTransform>().anchoredPosition.y, -200f);
        }

        [Test]
        public void OnArrival_BothVowCardsAndWalkOnShow_AndEachCardHasNameKindAndNumbers()   // GDD-D224: Still Water and Glass
        {
            var c = AtSafehouse(); var sh = Open(c); var offer = c.VowOffer();
            Assert.AreEqual(2, offer.Length); Assert.IsFalse(Active(sh.Cards[2]));
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(Active(sh.Cards[i]));
                var t = sh.Cards[i].GetComponentInChildren<Text>().text;
                StringAssert.Contains(offer[i].Name.ToUpperInvariant(), t); StringAssert.Contains(offer[i].Text, t);
                StringAssert.Contains(offer[i].Kind == VowKind.Buff ? "BUFF" : offer[i].Kind == VowKind.Price ? "PRICE" : "MIX", t);
            }
            Assert.IsTrue(Active(sh.WalkOn)); Assert.IsTrue(Active(sh.Prompt)); Assert.IsFalse(Active(sh.VowsLine));
            StringAssert.Contains("campaign", sh.Prompt.text);
        }

        [Test]
        public void UntilTheOfferIsAnswered_RepairContinueAndQuitAreDisabled()
        {
            var sh = Open(AtSafehouse());
            Assert.IsFalse(sh.Repair.interactable); Assert.IsFalse(sh.Continue.interactable); Assert.IsFalse(sh.Quit.interactable);
            foreach (var b in new[] { sh.Repair, sh.Continue, sh.Quit })
                Assert.Less(b.GetComponent<Image>().color.r, 0.3f, b.name + " is drawn flat grey while it cannot be pressed");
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

        // review 2026-11-30 (5): two vow cards sit centred in the three-card band
        [Test]
        public void TheTwoVowCards_SitCentred()
        {
            var sh = Open(AtSafehouse());
            Assert.AreEqual(SafehouseScreen.CardYFor(0, 2), ((RectTransform)sh.Cards[0].transform).anchoredPosition.y, 1e-3f);
            Assert.AreEqual(SafehouseScreen.CardYFor(1, 2), ((RectTransform)sh.Cards[1].transform).anchoredPosition.y, 1e-3f);
            Assert.AreEqual(SafehouseScreen.CardYFor(1, 3), (SafehouseScreen.CardYFor(0, 2) + SafehouseScreen.CardYFor(1, 2)) * 0.5f, 1e-3f, "centred on the middle card's place");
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
