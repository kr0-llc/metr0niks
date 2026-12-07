using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Garage;
using Hardlight.Runtime.Ui;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // Garage rework (BOARD.md "Hardlight garage rework and contracts in pause: plan"), the garage mech: one rule per test.
    public class HardlightGarageViewTests
    {
        GarageMech gm; GameObject root;

        [SetUp] public void Make() { root = new GameObject("garage"); gm = GarageMech.Create(root.transform); }
        [TearDown] public void Drop() { Object.DestroyImmediate(root); }

        static int Renderers(GarageMech g) => g.Mech.GetComponentsInChildren<Renderer>(true).Length;

        [Test]
        public void ShownLoadout_PutsTheSelectedPartInItsSlot_AndKeepsTheRest()
        {
            var fitted = Loadout.Starter(); fitted.Fitted[(int)Slot.Legs] = "strider";
            var l = GarageMech.Shown(fitted, Slot.ArmL, "plasma");
            Assert.AreEqual("plasma", l.Fitted[(int)Slot.ArmL]);
            Assert.AreEqual("strider", l.Fitted[(int)Slot.Legs]);
            Assert.AreEqual("pile", fitted.Fitted[(int)Slot.ArmL], "the fitted set is not changed");
        }

        [Test]
        public void APreview_ChangesTheGarageMech_AndSaysItIsAPreview()
        {
            gm.Show(Loadout.Starter(), Slot.ArmL, false);
            var starter = gm.Mech; int before = Renderers(gm);
            Assert.IsTrue(gm.Show(GarageMech.Shown(Loadout.Starter(), Slot.ArmL, "plasma"), Slot.ArmL, true));
            Assert.AreNotSame(starter, gm.Mech);
            Assert.Greater(Renderers(gm), before);
            Assert.IsTrue(gm.Previewing);
            Assert.IsFalse(starter.gameObject.activeSelf, "only one mech is on show");
        }

        [Test]
        public void FittingThePreviewedPart_KeepsTheSameMech_AndClearsPreviewing()
        {
            var l = GarageMech.Shown(Loadout.Starter(), Slot.ArmR, "shotgun");
            gm.Show(l, Slot.ArmR, true); var shown = gm.Mech; int builds = gm.Builds;
            Assert.IsFalse(gm.Show(l, Slot.ArmR, false));
            Assert.AreSame(shown, gm.Mech); Assert.AreEqual(builds, gm.Builds); Assert.IsFalse(gm.Previewing);
        }

        [Test]
        public void ClickingBackToAPartShownBefore_UsesTheCachedMech()
        {
            gm.Show(Loadout.Starter(), Slot.ArmR, false); var starter = gm.Mech;
            gm.Show(GarageMech.Shown(Loadout.Starter(), Slot.ArmR, "rail"), Slot.ArmR, true);
            int builds = gm.Builds;
            gm.Show(Loadout.Starter(), Slot.ArmR, false);
            Assert.AreSame(starter, gm.Mech); Assert.AreEqual(builds, gm.Builds);
            Debug.Log($"[GarageMech] last rebuild {gm.LastBuildMs:0.0} ms (cache budget {GarageMech.CacheAboveMs} ms)");
        }

        static IEnumerable<Loadout> Distinct(int skip, int n)
        {
            string[] r = { "minigun", "shotgun", "rail" }, l = { "pile", "plasma", "buster", "winch" }, g = { "jets", "strider", "treads" }, re = { "mk1", "mk2", "mk3", "fusion" };
            int k = 0;
            foreach (var a in r) foreach (var b in l) foreach (var c in g) foreach (var d in re)
                    {
                        if (k++ < skip) continue;
                        if (n-- <= 0) yield break;
                        var o = Loadout.Starter();
                        o.Fitted[(int)Slot.ArmR] = a; o.Fitted[(int)Slot.ArmL] = b; o.Fitted[(int)Slot.Legs] = c; o.Fitted[(int)Slot.Reactor] = d;
                        yield return o;
                    }
        }

        [Test]
        public void TwentyRebuilds_LeakNoMechsAndNoMaterials()
        {
            foreach (var l in Distinct(0, 20)) gm.Show(l, Slot.ArmR, true);
            int before = PrivateMaterials();                  // six cached mechs' worth (the shared ink materials are cached by colour, once)
            foreach (var l in Distinct(20, 20)) gm.Show(l, Slot.ArmR, true);
            Assert.LessOrEqual(gm.CachedCount, GarageMech.MaxCached);
            int mechs = 0; foreach (Transform c in gm.Turntable) if (c.GetComponent<Hardlight.InkKit.Breaker>() != null) mechs++;   // the chest lamp also hangs on the turntable
            Assert.LessOrEqual(mechs, GarageMech.MaxCached);
            Assert.LessOrEqual(PrivateMaterials(), before, "an evicted mech takes its own materials with it");
        }

        static int PrivateMaterials()
        {
            int n = 0;
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) if (GarageMech.IsPrivate(m)) n++;
            return n;
        }

        // ---- commit 4: the garage screen after concept ASSET-044 r1 #1

        [Test]
        public void TheGarage_ShowsThreeBars_ArmourSpeedHeat()
        {
            CollectionAssert.AreEqual(new[] { GarageScreen.StatBar.Armour, GarageScreen.StatBar.Speed, GarageScreen.StatBar.Heat }, GarageScreen.Bars);
        }

        [Test]
        public void TheBarSign_IsPlusWhenTheChangeHelps()
        {
            Assert.AreEqual(1, GarageScreen.Change(100, 160, true));
            Assert.AreEqual(-1, GarageScreen.Change(100, 160, false), "more heat is worse");
            Assert.AreEqual(0, GarageScreen.Change(100, 100.2f, true));
        }

        [Test]
        public void TheOneButton_SaysWhatItDoes()
        {
            var c = new Campaign(CampaignSave.NewCampaign(7));
            Assert.AreEqual("FITTED", GarageScreen.ActionLabel(c, Slot.ArmR, "minigun"));
            int shotgun = Parts.Price(Parts.Get("shotgun"), c.Rules), rail = Parts.Price(Parts.Get("rail"), c.Rules);
            c.Save.Bank = shotgun; Assert.AreEqual(PlayerWords.BuyFor(shotgun), GarageScreen.ActionLabel(c, Slot.ArmR, "shotgun"), "GDD-D222 (4): not owned, for sale: BUY · n");
            Assert.AreEqual(PlayerWords.NeedMore(rail - shotgun), GarageScreen.ActionLabel(c, Slot.ArmR, "rail"), "short of scrap: NEED n MORE");
            c.Buy("shotgun"); Assert.AreEqual(PlayerWords.Fit, GarageScreen.ActionLabel(c, Slot.ArmR, "shotgun"), "owned: FIT");
            Assert.AreEqual(PlayerWords.EmptySlot, GarageScreen.ActionLabel(c, Slot.Shoulder, null), "an empty shoulder at the start says so (r4: not FITTED)");
            c.Save.Fitted[(int)Slot.Shoulder] = "cryo"; Assert.AreEqual("FIT", GarageScreen.ActionLabel(c, Slot.Shoulder, null), "emptying is free");
        }

        [Test]
        public void TheEmptyTile_HasNoStatePill_EvenWhenTheSlotIsEmpty()
        {
            var c = new Campaign(CampaignSave.NewCampaign(7));
            Assert.IsNull(c.FittedIn(Slot.Shoulder), "the shoulder starts empty");
            Assert.AreEqual("", GarageScreen.CardState(c, Slot.Shoulder, null), "kr0 2026-11-21: the empty row showed a FITTED pill");
            c.Save.Fitted[(int)Slot.Shoulder] = "cryo"; Assert.AreEqual("", GarageScreen.CardState(c, Slot.Shoulder, null));
            Assert.AreEqual(PlayerWords.Fitted, GarageScreen.CardState(c, Slot.Shoulder, Parts.Get("cryo")));
        }

        [Test]
        public void EveryListedPartOfASlot_IsARow_AndToMetr0niksSitsBottomRight()
        {
            var g = new GameObject("game").AddComponent<HlGame>();
            try
            {
                g.Campaign = new Campaign(CampaignSave.NewCampaign(7));
                var s = GarageScreen.Create(g); s.Refresh();
                Assert.AreEqual(GarageScreen.ListParts(g.Campaign, Slot.ArmR).Count, s.Rows.Count);
                var d = (RectTransform)s.DropButton.transform;
                Assert.Greater(d.anchoredPosition.x, 0); Assert.Less(d.anchoredPosition.y, 0);
            }
            finally { Object.DestroyImmediate(g.gameObject); }
        }

        // ---- Spooky J's list sells (GDD-D222 (4)): one rule per test

        static void WithGarage(System.Action<HlGame, GarageScreen> body, int bank = 0)
        {
            var g = new GameObject("game").AddComponent<HlGame>();
            try
            {
                g.Campaign = new Campaign(CampaignSave.NewCampaign(7)); g.Campaign.Save.Bank = bank;
                var s = GarageScreen.Create(g); s.Refresh();
                body(g, s);
            }
            finally { Object.DestroyImmediate(g.gameObject); }
        }

        // ---- Spooky J's PARTS tab (GDD-D184 (5), slice D): the mech's slots left, stats and the owned parts right

        [Test]
        public void ThePartsTab_PutsTheSlotsLeft_AndTheStatsAndListRight()
        {
            WithGarage((g, s) =>
            {
                for (int i = 0; i < 6; i++) Assert.Less(((RectTransform)s.SlotTile((Slot)i).transform).anchoredPosition.x, 0f, "slot " + i + " on the left");
                Assert.Greater(s.Panel.anchoredPosition.x, 0f, "the stats and the list on the right");
                Assert.AreEqual(GarageScreen.Bars.Length, 3);
                foreach (var b in new[] { s.ActionButton, s.UpgradeButton, s.RepairButton }) Assert.AreSame(s.Panel, b.transform.parent, "the buttons are in the right column");
            }, 200);
        }

        [Test]
        public void TheSlotTiles_ShowTheFittedPartsMkAndWear()
        {
            WithGarage((g, s) =>
            {
                var c = g.Campaign; Assert.AreEqual("", s.TileMk(Slot.ArmR)); Assert.AreEqual("", s.TileWorn(Slot.ArmR));
                c.Buy("shotgun"); c.Fit(Slot.ArmR, "shotgun"); c.Owned("shotgun").Mk = 2; c.Owned("shotgun").Wear = 0.4f; s.Refresh();
                Assert.AreEqual(PlayerWords.MkTag(2), s.TileMk(Slot.ArmR)); Assert.AreEqual(PlayerWords.WornTag(40), s.TileWorn(Slot.ArmR));
                Assert.AreEqual("SHOTGUN", GarageScreen.TileWord(c, Slot.ArmR));
            }, 200);
        }

        [Test]
        public void TheList_ShowsOwnedPartsAndEveryPartForSale_WithItsPrice()
        {
            WithGarage((g, s) =>
            {
                var c = g.Campaign;
                var want = new List<string>(); foreach (var p in Parts.All) if (p.Slot == Slot.ArmR && (c.Owns(p.Id) || p.Cost > 0)) want.Add(p.Id);
                CollectionAssert.AreEqual(want, GarageScreen.ListParts(c, Slot.ArmR).ConvertAll(p => p.Id));
                CollectionAssert.Contains(want, "shotgun"); CollectionAssert.Contains(want, "rail");
                Assert.AreEqual(want.Count, s.Rows.Count);
                int i = want.IndexOf("rail"), rail = Parts.Price(Parts.Get("rail"), c.Rules);
                StringAssert.Contains(rail.ToString(), s.CardStateText(i).text, "an unowned card names its price");
            }, 200);
        }

        [Test]
        public void BuyOnTheList_BuysAndFitsInOnePress_AndChargesOnce()
        {
            WithGarage((g, s) =>
            {
                var c = g.Campaign; int price = Parts.Price(Parts.Get("shotgun"), c.Rules), bank = c.Save.Bank;
                System.Linq.Enumerable.First(s.Rows, r => r.name == "Row shotgun").onClick.Invoke();
                Assert.AreEqual(PlayerWords.BuyFor(price), s.ActionButton.GetComponentInChildren<UnityEngine.UI.Text>().text); Assert.IsTrue(s.ActionButton.interactable);
                s.ActionButton.onClick.Invoke();
                Assert.IsTrue(c.Owns("shotgun")); Assert.AreEqual("shotgun", c.FittedIn(Slot.ArmR), "bought and fitted");
                Assert.AreEqual(bank - price, c.Save.Bank, "charged the garage price");
                Assert.AreEqual(PlayerWords.Fitted, s.ActionButton.GetComponentInChildren<UnityEngine.UI.Text>().text);
                Assert.IsFalse(s.ActionButton.interactable, "a second press does nothing");
                s.ActionButton.onClick.Invoke(); Assert.AreEqual(bank - price, c.Save.Bank, "charged once");
                Assert.IsFalse(SalvageRules.IsNew(c.Save, "shotgun"), "looked at: no NEW chip");
            }, 200);
        }

        [Test]
        public void BuyOnTheList_IsShut_WhenTheBankIsShort()
        {
            WithGarage((g, s) =>
            {
                var c = g.Campaign; System.Linq.Enumerable.First(s.Rows, r => r.name == "Row rail").onClick.Invoke();
                Assert.IsFalse(s.ActionButton.interactable);
                Assert.AreEqual(PlayerWords.NeedMore(Parts.Price(Parts.Get("rail"), c.Rules) - 10), s.ActionButton.GetComponentInChildren<UnityEngine.UI.Text>().text);
                Assert.IsFalse(c.Owns("rail"));
            }, 10);
        }

        [Test]
        public void TheOnlyButton_Fits_AndUpgradeAndRepairSitUnderIt()
        {
            WithGarage((g, s) =>
            {
                var c = g.Campaign; c.Buy("shotgun"); s.Refresh();
                System.Linq.Enumerable.First(s.Rows, r => r.name == "Row shotgun").onClick.Invoke();
                Assert.AreEqual(PlayerWords.Fit, s.ActionButton.GetComponentInChildren<UnityEngine.UI.Text>().text); Assert.IsTrue(s.ActionButton.interactable);
                s.ActionButton.onClick.Invoke();
                Assert.AreEqual("shotgun", c.FittedIn(Slot.ArmR));
                Assert.AreEqual(PlayerWords.Fitted, s.ActionButton.GetComponentInChildren<UnityEngine.UI.Text>().text);
                Assert.IsTrue(s.UpgradeButton.gameObject.activeSelf, "UPGRADE · n on a fitted weapon");
                StringAssert.StartsWith("UPGRADE", s.UpgradeButton.GetComponentInChildren<UnityEngine.UI.Text>().text);
                float aBottom = ((RectTransform)s.ActionButton.transform).anchoredPosition.y - GarageScreen.ActionH / 2f;
                Assert.Less(((RectTransform)s.UpgradeButton.transform).anchoredPosition.y + GarageScreen.SubH / 2f, aBottom, "under the button");
                Assert.Less(((RectTransform)s.RepairButton.transform).anchoredPosition.y + GarageScreen.SubH / 2f, aBottom, "under the button");
                c.Owned("shotgun").Wear = 0.5f; c.Save.Bank = 500; s.Refresh();
                Assert.IsTrue(s.RepairButton.gameObject.activeSelf); StringAssert.StartsWith("Repair", s.RepairButton.GetComponentInChildren<UnityEngine.UI.Text>().text);
                s.RepairButton.onClick.Invoke(); Assert.AreEqual(0f, c.Owned("shotgun").Wear, 1e-4f, "REPAIR works from PARTS");
                int bank = c.Save.Bank; s.UpgradeButton.onClick.Invoke(); Assert.AreEqual(2, c.Owned("shotgun").Mk); Assert.Less(c.Save.Bank, bank);
            }, 200);
        }

        // ---- garage polish (game-feel 2026-11-21 sign-off build, GF-3/5/7)

        [Test]
        public void GF3_ThePickedCard_RestsAt103_WithAThickerRim_AndTheOthersArtDims()
        {
            WithGarage((g, s) =>
            {
                System.Linq.Enumerable.First(s.Rows, r => r.name == "Row shotgun").onClick.Invoke();
                for (int i = 0; i < s.CardCount; i++)
                {
                    bool picked = s.CardId(i) == "shotgun";
                    Assert.AreEqual(picked ? GarageScreen.PickedScale : 1f, s.CardRim(i).transform.localScale.x, 1e-4f, s.CardId(i));
                    var rim = s.CardRim(i).GetComponents<UnityEngine.UI.Outline>(); bool thick = System.Array.Exists(rim, o => o.enabled && o.effectColor == Hardlight.InkKit.Ink.Pink);
                    Assert.AreEqual(picked, thick, s.CardId(i) + ": the thicker pink rim");
                }
                Assert.Greater(GarageScreen.PickedRim, 0f); Assert.Less(GarageScreen.ArtDimmed.r, 1f, "the other tiles' art dims");
            }, 200);
        }

        [Test]
        public void GF5_TheCta_ScalesAndRims_OnHover()
        {
            WithGarage((g, s) =>
            {
                var h = s.DropButton.GetComponent<CtaHover>(); Assert.IsNotNull(h);
                h.Set(true); Assert.AreEqual(CtaHover.Scale, s.DropButton.transform.localScale.x, 1e-4f);
                h.Set(false); Assert.AreEqual(1f, s.DropButton.transform.localScale.x, 1e-4f);
            }, 200);
        }

        [Test]
        public void GF7_FittedIsOutlineOnly_AndTheKeyLineFollowsTheAction()
        {
            WithGarage((g, s) =>
            {
                Assert.AreEqual(PlayerWords.Fitted, s.ActionButton.GetComponentInChildren<UnityEngine.UI.Text>().text);
                Assert.AreSame(HlUi.Border, s.ActionButton.GetComponent<UnityEngine.UI.Image>().sprite, "FITTED: an outline, not a button");
                System.Linq.Enumerable.First(s.Rows, r => r.name == "Row shotgun").onClick.Invoke();
                Assert.AreSame(HlUi.Panel, s.ActionButton.GetComponent<UnityEngine.UI.Image>().sprite, "BUY · n: a filled button");
            }, 200);
            const string keys = "Q E  CREW   ·   A D  SLOT   ·   W S  PART   ·   ENTER  FIT   ·   DRAG  TURN";
            Assert.AreEqual(keys, GarageScreen.PartsKeys(keys, "FIT", true));
            StringAssert.Contains("ENTER  BUY", GarageScreen.PartsKeys(keys, PlayerWords.BuyFor(40), true));
            StringAssert.DoesNotContain("ENTER", GarageScreen.PartsKeys(keys, PlayerWords.Fitted, false), "nothing to press: no Enter");
        }

        [Test]
        public void TheKeys_StepTheListedParts()
        {
            var ids = GarageScreen.ListParts(new Campaign(CampaignSave.NewCampaign(7)), Slot.ArmR).ConvertAll(p => p?.Id);
            Assert.AreEqual(ids[(ids.IndexOf("minigun") + 1) % ids.Count], ids[GarageScreen.StepPart(ids, "minigun", 1)], "S steps to the next card, owned or for sale");
        }

        [Test]
        public void MidOp_BuyIsRefused_AndNothingIsSpent()
        {
            WithGarage((g, s) =>
            {
                var c = g.Campaign;
                c.Save.OpState.InOp = true; c.Save.OpState.Op = 2; c.Save.OpState.Step = 2;   // op 2's Strike: an op that has moved on (any route length)
                Assert.IsFalse(c.CanRefit(), "an op that has moved on");
                s.Refresh(); int bank = c.Save.Bank;
                System.Linq.Enumerable.First(s.Rows, r => r.name == "Row rail").onClick.Invoke();
                Assert.IsFalse(s.ActionButton.interactable, "the refit rule shuts BUY too");
                Assert.AreEqual(Campaign.RefitRefused, GarageScreen.BuyAndFit(c, Slot.ArmR, "rail"));
                Assert.AreEqual(bank, c.Save.Bank); Assert.IsFalse(c.Owns("rail"));
            }, 400);
        }

        [Test]
        public void TheUpgradeButton_SaysNeedMore_WhenTheBankIsShort()
        {
            Assert.AreEqual("NEED 35 MORE", GarageScreen.UpgradeLabel(1, 35, 0), "release pass: never a live UPGRADE at 0 scrap");
            Assert.AreEqual("UPGRADE · 35", GarageScreen.UpgradeLabel(1, 35, 40));
            Assert.AreEqual("MK III (MAX)", GarageScreen.UpgradeLabel(3, 0, 0));
        }

        [Test]
        public void OnAFirstVisit_NoTipBarShows()
        {
            var g = new GameObject("game").AddComponent<HlGame>();
            try
            {
                g.Campaign = new Campaign(CampaignSave.NewCampaign(7));
                var s = GarageScreen.Create(g); s.Refresh(); s.RefreshStatus();
                Assert.IsFalse(s.HintUp, "0 scrap, no extract: no tip bar (feedback e7c09bdd)");
            }
            finally { Object.DestroyImmediate(g.gameObject); }
        }

        [Test]
        public void TheStatLine_ShowsTheRealPowerAndWeight_WithTheChangeVersusTheFittedPart()
        {
            var now = Loadout.Starter().Derive(RulesProfile.Default);
            Assert.AreEqual($"POWER {now.Power:0}   WEIGHT {now.Weight:0}", GarageScreen.StatLine(now, now), "no change, no sign");
            var shotgun = Loadout.Starter(); shotgun.Fitted[(int)Slot.ArmR] = "shotgun";
            var after = shotgun.Derive(RulesProfile.Default);
            Assert.AreEqual($"POWER {after.Power:0} +10   WEIGHT {after.Weight:0} +4", GarageScreen.StatLine(now, after));
            var empty = Loadout.Starter(); empty.Fitted[(int)Slot.ArmR] = null;
            StringAssert.Contains(" -14", GarageScreen.StatLine(now, empty.Derive(RulesProfile.Default)), "an EMPTY slot sheds the minigun's weight");
        }

        [Test]
        public void ThePartsTab_ShowsTheStatLineForTheSelectedPart()
        {
            WithGarage((g, s) =>
            {
                Assert.IsTrue(s.Chips.text.StartsWith("POWER ") && s.Chips.text.Contains("WEIGHT "), s.Chips.text);
            }, 200);
        }

        [Test]
        public void ThePowerAndWeightChips_ShowOnlyWhatThePartChanges()
        {
            var now = Loadout.Starter().Derive(RulesProfile.Default);
            var shotgun = Loadout.Starter(); shotgun.Fitted[(int)Slot.ArmR] = "shotgun";
            Assert.AreEqual("+10 POWER   +4 WEIGHT", GarageScreen.ChipText(now, shotgun.Derive(RulesProfile.Default)));
            var cryo = Loadout.Starter(); cryo.Fitted[(int)Slot.Shoulder] = "cryo";
            Assert.AreEqual("+8 WEIGHT", GarageScreen.ChipText(now, cryo.Derive(RulesProfile.Default)));
            Assert.AreEqual("", GarageScreen.ChipText(now, now));
        }

        [Test]
        public void EverySlotIcon_IsDrawn()
        {
            foreach (Slot sl in System.Enum.GetValues(typeof(Slot))) Assert.IsNotNull(SlotIcons.For(sl), sl.ToString());
        }

        [Test]
        public void ACrewWalker_StaysOnItsLine_AndPausesAtTheEnds()
        {
            var a = new Vector3(-7, 0, 6.2f); var b = new Vector3(4.4f, 0, 6.2f);
            for (float t = 0; t < 60; t += 0.37f)
            {
                var p = GarageCrew.WalkAt(a, b, 1.6f, 1.8f, t, out _, out _);
                Assert.AreEqual(6.2f, p.z, 1e-4f, "never steps off the line (it runs behind the mech)");
                Assert.That(p.x, Is.InRange(-7f, 4.4f));
            }
            GarageCrew.WalkAt(a, b, 1.6f, 1.8f, 11.4f / 1.6f + 0.5f, out _, out bool moving);
            Assert.IsFalse(moving, "it pauses at the far end");
        }

        [Test]
        public void TheGarageBay_HasMovingCrew_TwoWalkersAndThreeWorkers()
        {
            var root = new GameObject("bay");
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;   // GarageKit uses Destroy, which complains in edit mode
            try
            {
                var st = GarageStage.Build(root.transform);
                Assert.AreEqual(GarageCrew.HasStandees ? 0 : 2, st.CrewMotion.Walkers, "round 3: no block walkers beside the canon standees"); Assert.AreEqual(3, st.CrewMotion.Workers);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ---- Garage finish (BOARD.md "Garage finish: plan" (a) and (c)): one rule per test

        [Test]
        public void TheFrameStrip_ListsBreakerThenLongshot_AndOnlyTheBreakerIsAvailable()
        {
            var cards = GarageFrames.Cards();
            Assert.AreEqual(3, cards.Count);
            Assert.AreEqual(GarageFrames.Breaker, cards[0].Id); Assert.AreEqual(GarageFrames.Longshot, cards[1].Id); Assert.AreEqual(GarageFrames.BellE, cards[2].Id);
            Assert.IsFalse(GarageFrames.Available(GarageFrames.BellE), "Bell-E is a tease too (kr0 2026-12-07)");
            Assert.IsTrue(GarageFrames.Available(GarageFrames.Breaker));
            Assert.IsFalse(GarageFrames.Available(GarageFrames.Longshot), "frames are unbuilt: the Longshot is a tease");
            foreach (var c in cards)
            {
                StringAssert.StartsWith(GarageFrames.Folder, c.ArtPath);
                Assert.That(c.Uv.width, Is.InRange(0.2f, 0.3f), c.Id + ": one pose of the five");
                Assert.IsNotNull(GarageFrames.Art(c), c.Id + ": art in Resources");
            }
        }

        [Test]
        public void QAndE_CycleTheCrewTabs_AndOneOrTwoPickOne()
        {
            Assert.AreEqual(GarageScreen.Tab.Powers, GarageScreen.KeyTab(GarageScreen.Tab.Parts, false, true, 0));
            Assert.AreEqual(GarageScreen.Tab.Powers, GarageScreen.KeyTab(GarageScreen.Tab.Parts, true, false, 0), "Q wraps left");
            Assert.AreEqual(GarageScreen.Tab.Parts, GarageScreen.KeyTab(GarageScreen.Tab.Powers, false, true, 0), "E wraps right");
            Assert.AreEqual(GarageScreen.Tab.Powers, GarageScreen.KeyTab(GarageScreen.Tab.Parts, false, false, 2));
            Assert.IsNull(GarageScreen.KeyTab(GarageScreen.Tab.Parts, false, false, 3), "GDD-D222: no third tab");
            Assert.IsNull(GarageScreen.KeyTab(GarageScreen.Tab.Parts, false, false, 0));
        }

        [Test]
        public void TheScrollArrows_ShowOnlyWhenTheCardsOverflow()
        {
            Assert.AreEqual((false, false), GarageScreen.Arrows(4, 0f), "layout A: two rows of two tiles fit"); Assert.AreEqual((false, true), GarageScreen.Arrows(5, 0f), "a fifth scrolls");
            int sh = GarageScreen.SlotParts(Slot.Shoulder).Count; Assert.AreEqual((false, sh > 4), GarageScreen.Arrows(sh, 0f), "the shoulder scrolls only past four tiles");
            Assert.AreEqual(2, GarageScreen.GridRows(3)); Assert.AreEqual(GarageScreen.GridPos(0).y, GarageScreen.GridPos(1).y, "two across"); Assert.Less(GarageScreen.GridPos(0).x, 0f);
            Assert.AreEqual((true, false), GarageScreen.Arrows(6, 1f));
            Assert.AreEqual((true, true), GarageScreen.Arrows(6, 0.5f));
        }

        [Test]
        public void TheDropButton_SaysWhereItGoes()
        {
            Assert.AreEqual(PlayerWords.ToMetr0niks, GarageScreen.DropLabel(false, true, false), "GDD-D222 (1): with an op in progress");
            Assert.AreEqual(PlayerWords.ToMetr0niks, GarageScreen.DropLabel(false, false, false), "and with none");
            Assert.AreEqual("TO METR" + Brand.PinkZero + "NIKS", PlayerWords.ToMetr0niks, "the styled wordmark (pink 0)");
            Assert.AreEqual(PlayerWords.UnknownStopCaps, GarageScreen.DropLabel(false, false, true), "an Unknown stop keeps its route (its button reads UNKNOWN STOP, not the retired REST STOP)");
            Assert.AreEqual("UNKNOWN STOP", PlayerWords.UnknownStopCaps);
            Assert.AreEqual("DROP IN", GarageScreen.DropLabel(false, true, true));
            Assert.AreEqual(PlayerWords.ToMetr0niks, GarageScreen.DropLabel(true, true, false), "GDD-D232: the co-op garage goes to the room's shared map");
        }

        [Test]
        public void TheSuccessLines_NameWhatHappened_AndStayShort()
        {
            Assert.AreEqual("BOUGHT · Shotgun", PlayerWords.Bought("Shotgun"));
            Assert.AreEqual("FITTED · Rail rifle", PlayerWords.FittedLine("Rail rifle"));
            Assert.AreEqual("UPGRADED · Mk III", PlayerWords.Upgraded(3));
            Assert.AreEqual("REPAIRED · Shotgun", PlayerWords.Repaired(new List<string> { "Shotgun" }));
            Assert.AreEqual("REPAIRED · 3 PARTS", PlayerWords.Repaired(new List<string> { "a", "b", "c" }));
            foreach (var p in Parts.All) Assert.LessOrEqual(PlayerWords.Bought(p.Name).Length, 32, p.Id + ": one line under the button");
        }

        [Test]
        public void TheCardWords_SayRarityAndWear()
        {
            Assert.AreEqual("COMMON", PlayerWords.RarityWord(Rarity.Common)); Assert.AreEqual("RARE", PlayerWords.RarityWord(Rarity.Rare)); Assert.AreEqual("EPIC", PlayerWords.RarityWord(Rarity.Epic));
            Assert.AreEqual("WORN 40%", PlayerWords.WornTag(40));
            var c = new Campaign(CampaignSave.NewCampaign(7));
            Assert.AreEqual(0, GarageScreen.WearPct(c, "minigun"), "a starter never wears");
            Assert.AreEqual(0, GarageScreen.WearPct(c, "rail"), "not owned");
        }

        [Test]
        public void TheCameraNudge_PointsAtTheChosenSlotsSide()
        {
            Assert.Less(GarageMech.SlotPoint(Slot.ArmR).x, 0f, "the light gun is on the rig's left arm");
            Assert.Greater(GarageMech.SlotPoint(Slot.ArmL).x, 0f, "the heavy is on the rig's right arm");
            Assert.Less(GarageMech.SlotPoint(Slot.Legs).y, GarageMech.SlotPoint(Slot.Shoulder).y);
        }
    
        // ---- garage round 3 (2026-11-20): standees, card crop, the UI after the push, the frame on the pad

        [Test]
        public void TheGarageUi_WaitsForThePush_ThenFadesIn_AndIsThereAtOnceWhenReduced()
        {
            Assert.AreEqual(0f, Hardlight.Runtime.Feel.GarageMotion.UiAlpha(0f, false));
            Assert.AreEqual(0f, Hardlight.Runtime.Feel.GarageMotion.UiAlpha(Hardlight.Runtime.Feel.GarageMotion.UiDelay, false));
            Assert.AreEqual(1f, Hardlight.Runtime.Feel.GarageMotion.UiAlpha(Hardlight.Runtime.Feel.GarageMotion.UiDelay + Hardlight.Runtime.Feel.GarageMotion.UiFade, false), 1e-5f);
            Assert.LessOrEqual(Hardlight.Runtime.Feel.GarageMotion.UiDelay + Hardlight.Runtime.Feel.GarageMotion.UiFade, Hardlight.Runtime.Feel.GarageMotion.IntroTime, "in before the push ends");
            Assert.AreEqual(1f, Hardlight.Runtime.Feel.GarageMotion.UiAlpha(0f, true));
        }

        [Test]
        public void ACardsArt_IsCroppedToABandRoundThePart_InsideTheImage()
        {
            var r = GarageScreen.CardCrop(336, 450);
            Assert.AreEqual(336f, r.width); Assert.GreaterOrEqual(r.y, 0f); Assert.LessOrEqual(r.yMax, 450f);
            Assert.Less(r.height, 450f * 0.75f, "a band, so the part shows bigger than the whole 3:4 card");
            Assert.GreaterOrEqual(r.height, 336f / GarageScreen.CardBoxAspect - 0.01f, "never narrower than the art box");
        }

        [Test]
        public void APointOnAStandee_SitsOnItsCard_FromTheFeetUp()
        {
            var foot = new Vector3(5f, 0f, 6f);
            var p = GarageCrew.OnStandee(foot, 4.8f, 2f, 0.5f, GarageCrew.StandeeFootV, Vector3.forward);
            Assert.Less((p - foot).magnitude, 1e-4f, "the foot point is the foot");
            var left = GarageCrew.OnStandee(foot, 4.8f, 2f, 0f, 0.5f, Vector3.forward);
            Assert.Less(left.x, foot.x, "u 0 is the lens's left"); Assert.Greater(left.y, 2f);
            Assert.Greater(new Vector2(GarageStage.SpookyJAt.x, GarageStage.SpookyJAt.z).magnitude, 8f, "the welder stays out of the frame's reach");
        }

        [Test]
        public void TheFrameStandsOnThePad_NotInIt()
        {
            Assert.GreaterOrEqual(GarageMech.PadLift - 0.44f, 0.15f, "the soles (0.44 m under the origin) clear the turntable's top (0.19 m) within a few cm");
        }
    
        // ---- garage round 4 (game-feel verdict 2026-11-20): the deny, the wipe, the line pop

        [Test]
        public void TheLongshotDeny_ShakesAQuarterSecond_AndNotWithReducedEffects()
        {
            Assert.AreEqual(0f, GarageFrames.ShakeAt(-0.01f, false)); Assert.AreEqual(0f, GarageFrames.ShakeAt(GarageFrames.DenyTime, false));
            float peak = 0f; for (float t = 0f; t < GarageFrames.DenyTime; t += 0.005f) peak = Mathf.Max(peak, Mathf.Abs(GarageFrames.ShakeAt(t, false)));
            Assert.Greater(peak, 3f); Assert.LessOrEqual(peak, GarageFrames.DenyShake + 1e-4f);
            Assert.AreEqual(0f, GarageFrames.ShakeAt(0.05f, true));
        }

        [Test]
        public void TheTitleWipe_CoversThenUncovers_AndEnds()
        {
            Hardlight.Runtime.Feel.GarageMotion.WipeEdges(Hardlight.Runtime.Feel.GarageMotion.WipeIn, out float a0, out float a1);
            Assert.AreEqual(0f, a0); Assert.AreEqual(1f, a1, 1e-5f, "covered");
            Assert.IsTrue(Hardlight.Runtime.Feel.GarageMotion.WipeCovered(Hardlight.Runtime.Feel.GarageMotion.WipeIn));
            Hardlight.Runtime.Feel.GarageMotion.WipeEdges(Hardlight.Runtime.Feel.GarageMotion.WipeTime - 0.001f, out a0, out a1);
            Assert.Greater(a0, 0.95f, "nearly uncovered");
            Hardlight.Runtime.Feel.GarageMotion.WipeEdges(Hardlight.Runtime.Feel.GarageMotion.WipeTime, out a0, out a1);
            Assert.AreEqual(a0, a1, "no ink after");
            Assert.Less(Hardlight.Runtime.Feel.GarageMotion.WipeTime, Hardlight.Runtime.Feel.GarageMotion.IntroTime);
        }

        [Test]
        public void TheBoughtLine_Pops_AndSettles()
        {
            Assert.Greater(Hardlight.Runtime.Feel.GarageFx.LineScale(0f, false), 1.15f); Assert.LessOrEqual(Hardlight.Runtime.Feel.GarageFx.LinePopTime, 0.25f, "inside the 0.25 s cap (game-feel GF-4)");
            Assert.AreEqual(1f, Hardlight.Runtime.Feel.GarageFx.LineScale(Hardlight.Runtime.Feel.GarageFx.LinePopTime, false));
            Assert.AreEqual(1f, Hardlight.Runtime.Feel.GarageFx.LineScale(0f, true));
            Assert.LessOrEqual(Hardlight.Runtime.Feel.GarageCues.For(Hardlight.Runtime.Feel.GarageHook.Buy).ThenAfter, 0.1f, "the clamp inside 0.1 s");
        }
    
        // ---- garage rework (kr0 2026-11-20: "C with elements of A ... turnstile hero by dragging recenter on item selection or change")

        [Test]
        public void TheTurntable_HasNoIdleSway_AndHoldsWhileDragged()
        {
            Assert.AreEqual(0f, GarageMech.SwayDeg, "kr0 2026-11-23: no sway by default");
            Assert.AreEqual(GarageMech.BaseYaw, gm.TurnYaw(12.3f), 1e-4f, "idle, the frame faces the lens whatever the time");
            Assert.AreEqual(0f, GarageMech.SwayWeight(100f, true), "no sway while dragging");
            Assert.AreEqual(0f, GarageMech.RecenterYaw(Slot.Core));
            Assert.Less(GarageMech.RecenterYaw(Slot.ArmR) * GarageMech.RecenterYaw(Slot.ArmL), 0f, "the two arms turn opposite ways");
            Assert.LessOrEqual(Mathf.Abs(GarageMech.RecenterYaw(Slot.ArmR)), 45f, "never more than a quarter turn off the lens");
        }

        [Test]
        public void ATurnedFrame_KeepsItsFacingOnAPickAndASlotChange()
        {
            gm.Show(Loadout.Starter(), Slot.Core, false);
            gm.Drag(90f); Assert.AreEqual(90f, gm.DragYaw, 1e-4f); Assert.IsTrue(gm.Dragging);
            gm.EndDrag(); Assert.IsFalse(gm.Dragging);
            gm.Show(GarageMech.Shown(Loadout.Starter(), Slot.ArmR, "shotgun"), Slot.ArmR, true);
            Assert.AreEqual(90f, gm.DragYaw, 1e-4f, "a pick and a slot change leave the facing where the player turned it (17921464)");
            Assert.AreEqual(GarageMech.BaseYaw + 90f, gm.TurnYaw(50f), 1e-3f);
        }

        [Test]
        public void TheSlotTiles_AreAThreeByTwoGrid()
        {
            // kr0's ASSET-082 r2 P2 tiles: CORE | ARM R, ARM L | SHOULDER, LEGS | REACTOR; no two touch
            for (int i = 0; i < 6; i++) for (int j = i + 1; j < 6; j++)
            {
                var a = GarageScreen.TilePos(i); var b = GarageScreen.TilePos(j);
                Assert.IsTrue(Mathf.Abs(a.x - b.x) >= GarageScreen.TileW || Mathf.Abs(a.y - b.y) >= GarageScreen.TileH, GarageScreen.SlotNames[i] + " clear of " + GarageScreen.SlotNames[j]);
            }
            Assert.AreEqual(GarageScreen.TilePos(0).y, GarageScreen.TilePos(1).y, "CORE and ARM R share a row");
            Assert.AreEqual(GarageScreen.TilePos(4).y, GarageScreen.TilePos(5).y, "P2: LEGS beside REACTOR");
            Assert.AreEqual(GarageScreen.TilePos(0).x, GarageScreen.TilePos(4).x, "P2: a 3 x 2 grid");
        }

        [Test]
        public void LoadoutKeys_StepAndWrap_AndOnlyWhatCanBePressedIsPink()
        {
            var ids = new System.Collections.Generic.List<string> { null, "a", "b" };
            Assert.AreEqual(2, GarageScreen.StepPart(ids, "a", 1)); Assert.AreEqual(0, GarageScreen.StepPart(ids, "b", 1), "wraps");
            Assert.AreEqual(2, GarageScreen.StepPart(ids, null, -1), "wraps back"); Assert.AreEqual(0, GarageScreen.StepPart(ids, "zz", 1), "an unknown pick starts at the top");
            Assert.AreEqual(Hardlight.InkKit.Ink.Pink, GarageScreen.ActionColour(false, true));
            Assert.AreEqual(HlUi.Done, GarageScreen.ActionColour(true, false), "FITTED is the crew's teal");
            Assert.AreEqual(GarageScreen.ActionGrey, GarageScreen.ActionColour(false, false), "NEED MORE is grey");
        }

        [Test]
        public void ALongPartName_ShrinksToOneLineInsideItsTile()
        {
            var go = new GameObject("tile"); 
            try
            {
                var t = HlUi.Label(go.transform, "", GarageScreen.MinText, Color.white, Vector2.zero, new Vector2(GarageScreen.TileW - 12, 28), TextAnchor.MiddleCenter, true);
                GarageScreen.FitTileWord(t, "CRYO-VENT HEATSINK");
                Assert.GreaterOrEqual(t.fontSize, GarageScreen.TileNameMin, "never below the readable size (GF-1)");
                StringAssert.StartsWith("CRYO-VENT", t.text, "a name too long for the tile keeps its leading words");
                Assert.AreEqual(HorizontalWrapMode.Overflow, t.horizontalOverflow, "one line, never a second that spills out of the tile");
                Assert.LessOrEqual(t.preferredWidth, t.rectTransform.sizeDelta.x - 16f, "it fits the tile, with room for the outline and slant");
                GarageScreen.FitTileWord(t, "EMPTY");
                Assert.AreEqual(GarageScreen.MinText, t.fontSize, "a short name keeps the full size");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void LoadoutEnter_ActsFromACardOrNoFocus_NeverWhenAnotherButtonHasIt()
        {
            var card = new GameObject("card").AddComponent<UnityEngine.UI.Button>(); var drop = new GameObject("drop").AddComponent<UnityEngine.UI.Button>();
            try
            {
                var rows = new List<UnityEngine.UI.Button> { null, card };
                Assert.IsTrue(GarageScreen.EnterActs(null, rows), "no focus: Enter buys or fits");
                Assert.IsTrue(GarageScreen.EnterActs(card.gameObject, rows), "a focused card: Enter buys or fits it");
                Assert.IsFalse(GarageScreen.EnterActs(drop.gameObject, rows), "DROP IN, COLLECTION or the action itself: the EventSystem's submit presses it, once");
            }
            finally { Object.DestroyImmediate(card.gameObject); Object.DestroyImmediate(drop.gameObject); }
        }

        [Test]
        public void TheKeyLine_StaysPut_UpTo16x9Width_AndSlidesLeftOnWideScreens()
        {
            Assert.AreEqual(-290f, GarageScreen.KeyLineX(1920f)); Assert.AreEqual(-290f, GarageScreen.KeyLineX(1728f), "16:10 is no wider than 16:9 on the canvas");
            Assert.AreEqual(-590f, GarageScreen.KeyLineX(2520f), "21:9: under the slot tiles, clear of the kr0 tag");
        }

        [Test]
        public void TheBayPlate_CoversTheView_NeverStretched()
        {
            float pa = 2752f / 1536f;
            foreach (var aspect in new[] { 16f / 9f, 16f / 10f, 21f / 9f })
            {
                var sz = Hardlight.Runtime.Garage.GarageBayPlate.Cover(46f, aspect, pa, 60f);
                float h = 2f * 60f * Mathf.Tan(23f * Mathf.Deg2Rad), w = h * aspect;
                Assert.GreaterOrEqual(sz.x, w - 1e-3f, aspect + ": covers the width"); Assert.GreaterOrEqual(sz.y, h - 1e-3f, aspect + ": covers the height");
                Assert.AreEqual(pa, sz.x / sz.y, 1e-4f, aspect + ": the plate's own aspect");
                Hardlight.Runtime.Garage.GarageBayPlate.Layout(46f, aspect, pa, 60f, out var ls, out var off);   // r4: slid left for the wider column
                Assert.Less(off.x, 0f, aspect + ": slid left");
                Assert.LessOrEqual(off.x - ls.x / 2f, -w / 2f + 1e-3f, aspect + ": still covers the left edge"); Assert.GreaterOrEqual(off.x + ls.x / 2f, w / 2f - 1e-3f, aspect + ": and the right");
                Assert.LessOrEqual(off.y - ls.y / 2f, -h / 2f + 1e-3f, aspect + ": the foot"); Assert.GreaterOrEqual(off.y + ls.y / 2f, h / 2f - 1e-3f, aspect + ": the top");
                Assert.AreEqual(pa, ls.x / ls.y, 1e-4f, aspect + ": never stretched");
                var pad = Hardlight.Runtime.Garage.GarageBayPlate.PadLocal(ls, off, 60f);
                Assert.AreEqual((Hardlight.Runtime.Garage.GarageBayPlate.PadV - 0.5f) * h, pad.y, h * 0.02f, aspect + ": the pad sits at its 16:9 height, so the frame keeps its size and its feet stay on screen (GF-2)");
            }
        }

        [Test]
        public void AFeed_ShowsThePortraitUnstretched_AndBreathesALittle()
        {
            float box = (GarageScreen.FeedW - 10) / (GarageScreen.FeedVideoH - 10);
            for (float t = 0f; t < 30f; t += 0.7f)
            {
                var r = GarageScreen.FeedUv(4f / 3f, box, t, 1);
                Assert.AreEqual(box, (r.width * 4f / 3f) / r.height, 1e-3f, "the crop keeps the box's shape: no stretch");
                Assert.GreaterOrEqual(r.xMin, 0f); Assert.LessOrEqual(r.xMax, 1f); Assert.GreaterOrEqual(r.yMin, 0f); Assert.LessOrEqual(r.yMax, 1f);
                Assert.GreaterOrEqual(r.width, 1f / (1f + GarageScreen.FeedBreathe) - 1e-4f, "a slow breathe, never a zoom");
            }
        }

        [Test]
        public void AFeedCamera_StandsBackTowardTheLens_AtEyeHeight()
        {
            var foot = new Vector3(-6.6f, 0f, 6.8f);
            Hardlight.Runtime.Garage.GarageFeeds.Pose(foot, GarageStage.FrontPos, out var pos, out var look);
            Assert.AreEqual(Hardlight.Runtime.Garage.GarageFeeds.EyeY, pos.y, 1e-4f);
            Assert.Less(pos.z, foot.z, "toward the lens (the lens is in front of the bay)");
            Assert.AreEqual(Hardlight.Runtime.Garage.GarageFeeds.Back, new Vector2(pos.x - foot.x, pos.z - foot.z).magnitude, 1e-3f);
            Assert.AreEqual(foot.x, look.x, 1e-4f);
        }
            // kr0 2026-12-07: clicking Bell-E shows its model in the centre of the garage, turned by the same drag; equip stays off.
        [Test]
        public void AComingSoonFrame_TakesTheBay_TurnsWithTheDrag_AndGivesItBack()
        {
            gm.Show(Loadout.Starter(), Slot.ArmR, false);
            var breaker = gm.Mech; string key = gm.Key;
            gm.ShowFrame(GarageFrames.BellE);
            Assert.IsNotNull(gm.Frame, "the model is in the bay");
            Assert.AreSame(gm.Turntable, gm.Frame.transform.parent, "on the turntable, so the drag turns it");
            Assert.IsFalse(breaker.gameObject.activeSelf, "the Breaker steps aside");
            Assert.AreEqual(FrameModels.For(GarageFrames.BellE) != null, gm.FrameFromPack, "the pack's model when linked, else the stand-in");
            var b = GarageFramePreview.Bounds(gm.Frame);
            Assert.AreEqual(gm.Turntable.position.x, b.center.x, 0.05f, "centred"); Assert.AreEqual(gm.Turntable.position.z, b.center.z, 0.05f);
            Assert.Greater(b.size.y, 2f, "Breaker-sized, not a toy");
            gm.Show(GarageMech.Shown(Loadout.Starter(), Slot.ArmR, "shotgun"), Slot.ArmR, true);
            Assert.IsFalse(gm.Mech.gameObject.activeSelf, "a part preview behind it stays hidden while the frame shows");
            gm.Show(Loadout.Starter(), Slot.ArmR, false);
            gm.ShowFrame(null);
            Assert.IsNull(gm.Frame); Assert.IsTrue(gm.Mech.gameObject.activeSelf, "the Breaker is back"); Assert.AreEqual(key, gm.Key, "the loadout never changed");
        }
    }
}
